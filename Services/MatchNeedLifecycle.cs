using H_st_2026_Gruppe_1.Models;
using H_st_2026_Gruppe_1.Data;
using Microsoft.EntityFrameworkCore;

namespace H_st_2026_Gruppe_1.Services;

// Keeps the status of needs, resources and matches in step with each other.
public class MatchNeedLifecycle
{
    private readonly AppDbContext _db;
   
    public MatchNeedLifecycle(AppDbContext db)
    {
        _db = db;
    }

    //Trying to lock a resource top a need. Return false if someone else already assign it.
    public bool TryReserveResource(int resourceId)
    {
        // The check and the update happen in one query, so two needs cannot get the same resource.
        var rows = _db.Resources
            .Where(r => r.Id == resourceId && r.Status == ResourceStatus.Available)
            .ExecuteUpdate(s => s.SetProperty(r => r.Status, ResourceStatus.Unavailable));

        return rows == 1;
    }

    //Makes it so the resource becomes availible again, unless another "Need" still has it assigned.
    public void ReleaseResource(int resourceId)
    {
        var stillAssigned = _db.MatchRecords
            .Any(m => m.ResourceId == resourceId && m.Status == MatchStatus.Accepted);

        if (stillAssigned)
        {
            return;
        }

        _db.Resources
            .Where(r => r.Id == resourceId && r.Status == ResourceStatus.Unavailable)
            .ExecuteUpdate(s => s.SetProperty(r => r.Status, ResourceStatus.Available));
            
    } 

    //Sets a need-status based on the matches: assigned > under_review > new.
    public void RefreshNeedStatus(int needId)
    {
        var need = _db.Needs.Find(needId);
        if (need == null || !NeedStatus.Open.Contains(need.Status))
        {
            return;
        }

        var statuses = _db.MatchRecords
            .Where(m => m.NeedId == needId)
            .Select(m => m.Status)
            .ToList();

        need.Status = statuses.Contains(MatchStatus.Accepted) ? NeedStatus.Assigned
            : statuses.Contains(MatchStatus.Proposed) ? NeedStatus.UnderReview
            : NeedStatus.New;
        _db.SaveChanges();
    }


    //Will mark a need as resolved, and close and free a need
    public void CloseNeed(int needId, string needStatus = NeedStatus.Resolved)
    {
        var need= _db.Needs.Find(needId);
        if (need == null)
        {
            return;
        }

        need.Status = needStatus;
        _db.SaveChanges();

        CompleteAcceptedMatches(_db.MatchRecords.Where(m => m.NeedId == needId && m.Status == MatchStatus.Accepted));
    }

    //A withdrawn resource can no longer be assigned or requested
    public void WithdrawMatches(int resourceId)
    {
        var records = _db.MatchRecords
            .Where(m => m.ResourceId == resourceId
                    && (m.Status == MatchStatus.Accepted || m.Status == MatchStatus.Proposed))
            .ToList();
        foreach (var record in records)
        {
            record.Status = MatchStatus.Declined;
        }
        _db.SaveChanges();

        foreach (var record in records)
        {
            RefreshNeedStatus(record.NeedId);
        }
    }

    //Will close assigned needs marked as resolved/cncelled or passed deadline
    public int ReleaseFinishedAssignments()
    {
        var now = DateTime.Now;
        var today = DateTime.Today;

        //A deadline without a time (00:00) lasts the whole day
        var expiredNeeds = _db.Needs
            .Where(n => n.Deadline != null && n.Deadline < now && n.Deadline != today
                    && NeedStatus.Open.Contains(n.Status))
            .ToList();
        foreach (var need in expiredNeeds)
        {
            need.Status = NeedStatus.Resolved;
        }
        _db.SaveChanges();

        var finished = _db.MatchRecords
            .Where(m => m.Status == MatchStatus.Accepted)
            .Join(_db.Needs, m => m.NeedId, n => n.Id, (m, n) => new { Match = m, Need = n })
            .Where(x => NeedStatus.Closed.Contains(x.Need.Status))
            .Select(x => x.Match);

        return CompleteAcceptedMatches(finished);
    }

    //Accepted -> completed (memory remains), then the resource is "released"
    private int CompleteAcceptedMatches(IQueryable<MatchRecord> query)
    {
        var records = query.ToList();
        foreach (var record in records)
        {
            record.Status = MatchStatus.Completed;
        }
        _db.SaveChanges();

        foreach (var resourceId in records.Select(r => r.ResourceId).Distinct())
        {
            ReleaseResource(resourceId);
        }

        return records.Count;
    }

}

//Runs a "clean-up" every minute, so that a resource can be "released".
public class MatchLifecycleWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<MatchLifecycleWorker> _logger;

    public MatchLifecycleWorker(IServiceScopeFactory scopeFactory, ILogger<MatchLifecycleWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));

        do
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                scope.ServiceProvider.GetRequiredService<MatchNeedLifecycle>().ReleaseFinishedAssignments();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not release finished assigned resources");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
}