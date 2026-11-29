# Sikkerhetsgjennomgang

## Testinformasjon

- **Sist oppdatert:** 29. november 2026
- **Utført av:** AI-assistent using Copilot SDK in Riderq
- **Testmetode:** Statisk gjennomgang av kildekode, konfigurasjon, Docker-oppsett
  og relevant Git-historikk. Det er ikke gjennomført en full dynamisk
  penetrasjonstest.
- **Prompt:** «Act as a Senior Application Security Engineer reviewing an
  ASP.NET Core MVC application. Analyze the codebase for security
  vulnerabilities, configuration flaws, and bad practices. Categorize
  feedback into what is good, acceptable for a local student project, and
  must fix for production. Specifically check SQL injection, XSS, CSRF,
  broken access control/IDOR, over-posting/mass assignment and leaked
  secrets. Reference files and provide ASP.NET Core fix snippets.»

Denne gjennomgangen gjelder ASP.NET Core MVC-applikasjonen slik den er
implementert for lokal utvikling i Docker. Den er laget som et arbeidsdokument
for gruppen og er ikke en produksjonssertifisering.

## 1. Det som er bra

- `Program.cs` legger inn global `AuthorizeFilter` og
  `AutoValidateAntiforgeryTokenAttribute`. State-changing POST-kall har derfor
  en antiforgery-kontroll som standard.
- Kontrollere bruker også eksplisitt `[Authorize]` og
  `[ValidateAntiForgeryToken]` på relevante handlinger.
- EF Core/LINQ brukes til databaseoppslag. Det ble ikke funnet dynamisk rå-SQL
  eller SQL-konstruksjon fra brukerinput, og dermed ingen identifisert SQL
  injection-sink.
- Razor-output blir normalt HTML-encodet. Det ble ikke funnet
  `Html.Raw`-bruk eller annen identifisert lagret eller reflektert XSS-sink.
- Ressurser, behov og incidents har eierskaps- eller
  organisasjonskontroller ved endring. Match-funksjonene filtrerer behov på
  innlogget aktørs organisasjon før `needId` brukes.
- Ved oppdatering av behov kopieres tillatte felter eksplisitt til entiteten,
  i stedet for å stole på at alle bindede felter kan oppdateres.
- Passord håndteres gjennom ASP.NET Core Identity med hashing, unike
  brukernavn/e-post og lockout. Login-feil er generiske.
- Det finnes flere nyttige HTTP-sikkerhetstiltak: CSP med nonce,
  `HttpOnly`-cookie, `X-Content-Type-Options`, frame-denial,
  referrer-policy, HTTPS-redirection og HSTS utenfor Development.

## 2. Akseptabelt foreløpig

Følgende er akseptabelt for en isolert studentdemo på en lokal utviklermaskin,
men må ikke tolkes som produksjonskonfigurasjon:

- `docker-compose.yml` kjører webapplikasjonen i `Development` og bruker HTTP
  mellom lokale Docker-tjenester. Dette forenkler debugging, men kan eksponere
  detaljerte feilsider og mangler transportkryptering mot eksterne klienter.
- Demo-brukere, seed-data og utviklingsforbindelsen i
  `appsettings.Development.json` er greit for lokal testing, men skal ikke
  følge med i en produksjonsdeploy.
- MariaDB-porten er publisert til vertsmaskinen for lokale verktøy som
  DBeaver. Det er kun akseptabelt på en betrodd, isolert utviklermaskin; den
  nåværende bindingen er ikke begrenset til localhost.
- Root-passordet i compose-oppsettet kan brukes i en isolert lokal demo, men
  kombinasjonen av kjent passord, root-bruker for appen og publisert port må
  endres før delt eller ekstern drift.
- Tofaktorsteget er en demosimulering der koden vises i nettleseren. Det kan
  brukes for undervisning og lokal testing, men er ikke reell 2FA.

## 3. Må rettes før produksjon / anbefalt praksis

| # | Severity | File | Lines | Vulnerability | Confidence |
|---|----------|------|-------|---------------|------------|
| 1 | 🟡 MEDIUM | Historisk `.env` (commit `ac59d3a`; slettet i `8cee4e2`) | 1 i historisk versjon | En Geoapify-lignende API-nøkkel finnes i Git-historikken. Det er ikke bekreftet om nøkkelen fortsatt er gyldig; behandle den som eksponert og roter den. | 9/10 |
| 2 | 🟠 HIGH | [Controllers/RegisterController.cs](Controllers/RegisterController.cs#L32-L50), [docker-compose.yml](docker-compose.yml#L31-L34) | 32-50; 31-34 | Anonym registrering tillater `PublicActor` i Development. Compose setter Development og eksponerer webappen, slik at en tilgjengelig instans lar uvedkommende registrere seg med privilegert rolle. | 9/10 |
| 3 | 🟠 HIGH | [Controllers/AuthController.cs](Controllers/AuthController.cs#L91-L95), [Controllers/AuthController.cs](Controllers/AuthController.cs#L139-L144), [Views/Auth/TwoFactor.cshtml](Views/Auth/TwoFactor.cshtml#L23-L35) | 91-95, 139-144; 23-35 | Demo-engangskoden sendes tilbake til samme nettleser og vises i siden. Den gir dermed ikke en uavhengig andre faktor. | 10/10 |
| 4 | 🟠 HIGH | [docker-compose.yml](docker-compose.yml#L8-L14), [docker-compose.yml](docker-compose.yml#L38) | 8-14, 38 | Root-passordet er hardkodet, webappen bruker root, og databaseporten publiseres uten localhost-begrensning. | 9/10 |
| 5 | 🟠 HIGH | [Controllers/ReportsController.cs](Controllers/ReportsController.cs#L20-L39), [Controllers/ReportsController.cs](Controllers/ReportsController.cs#L80-L96), [Controllers/ReportsController.cs](Controllers/ReportsController.cs#L103-L171), [Controllers/ReportsController.cs](Controllers/ReportsController.cs#L176-L259) | 20-39, 80-96, 103-171, 176-259 | Rapporthandlingene krever `PublicActor`, men avgrenser ikke data til brukerens organisasjon. Regionfilteret er valgfritt og er ikke tilgangskontroll; rapporter kan vise data, kontaktinformasjon og hendelseskoordinater på tvers av organisasjoner. | 8/10 |
| 6 | 🟡 MEDIUM | [Controllers/ReportsController.cs](Controllers/ReportsController.cs#L43-L59), [Controllers/ReportsController.cs](Controllers/ReportsController.cs#L116-L137), [Controllers/ReportsController.cs](Controllers/ReportsController.cs#L189-L208) | 43-59, 116-137, 189-208 | CSV-feltene quotes og anførselstegn escapes, men formel-prefikser i brukerinnhold nøytraliseres ikke. Regneark kan tolke slike celler som formler når eksporten åpnes. | 8/10 |

### 1. Flytt og roter API-nøkkelen

`.env` er slettet i nåværende versjon, men hemmeligheten finnes fortsatt i
historikken. Roter eller tilbakekall nøkkelen hos leverandøren og bruk en ny
nøkkel fra deployment secrets:

```powershell
git log --all -- .env
```

```yaml
# docker-compose.yml
environment:
  Geoapify__ApiKey: ${GEOAPIFY_API_KEY}
```

Ikke legg den nye verdien i Git. Historieomskriving kan vurderes for å fjerne
den gamle verdien, men erstatter ikke rotasjon: behandle den gamle nøkkelen
som kompromittert.

### 2. Ikke tillat offentlig oppretting av privilegerte roller

Rollevalget må ikke bare begrenses når miljøet ikke er Development. Opprett
administratorer og Public Actors gjennom en autentisert admin-/invitasjonsflyt:

```csharp
if (model.Role != IdentityUserRole.CivilianProvider)
{
    ModelState.AddModelError(
        nameof(model.Role),
        "Administrator- og Public Actor-kontoer må opprettes av administrator.");
}
```

I tillegg bør privilegerte kontoer opprettes via en egen autorisert handling
med eksplisitt rolle- og organisasjonskontroll. Ikke baser denne kontrollen
bare på at produksjon ikke bruker `Development`.

### 3. Ikke vis engangskoden i login-responsen

Returner bare en referanse til den ventende utfordringen, og lever koden via
en separat kanal eller bruk ASP.NET Identity sin innebygde 2FA:

```csharp
return View("TwoFactor", new TwoFactorViewModel
{
    PendingId = pendingId
});
```

Fjern også `model.DemoCode = pending.Code` ved feil forsøk. Demo-visning må
eventuelt ligge bak en eksplisitt utviklingsflagg som aldri er aktivert i
produksjon.

### 4. Bruk secrets, minste privilegium og lokal databasebinding

Bruk en egen MariaDB-bruker for applikasjonen, hent passord fra secrets, og
bind utviklingsporten kun til localhost. I produksjon bør databaseporten
vanligvis ikke publiseres i det hele tatt:

```yaml
environment:
  MARIADB_ROOT_PASSWORD: ${MARIADB_ROOT_PASSWORD}
  MARIADB_DATABASE: heimevernet
  MARIADB_USER: resq_app
  MARIADB_PASSWORD: ${MARIADB_APP_PASSWORD}
ports:
  - "127.0.0.1:3307:3306"
```

Connection string skal bruke `resq_app`, ikke `root`. Før ekstern drift må
webapplikasjonen også kjøre med `ASPNETCORE_ENVIRONMENT=Production`, HTTPS og
sikre produksjonssecrets.

### 5. Avgrens rapporter til riktig organisasjon

Utled organisasjonstilhørighet fra den autentiserte brukeren på serversiden,
og håndhev tilgangsregelen i hver rapportspørring før data materialiseres
eller eksporteres. Valider også at et eventuelt regionfilter er innenfor
brukerens tilgang. For eksempel kan behov avgrenses med organisasjonens
aktør-ID-er:

```csharp
var organizationId = _db.GetOrganizationId(User.GetUserId());
if (organizationId is null)
{
    return Forbid();
}

var organizationActorIds = _db.GetOrganizationMemberIds(organizationId);
var needs = await _db.Needs
    .Where(need => organizationActorIds.Contains(need.PublicActorId))
    .ToListAsync();
```

Bruk den tilhørende, eksplisitte delingsregelen for ressurser og hendelser;
ikke anta at alle rader skal være synlige for alle Public Actors.

### 6. Nøytraliser regnearkformler i CSV

CSV-escaping av anførselstegn hindrer ikke at regneark tolker celleverdier som
formler. Nøytraliser verdier med `=`, `+`, `-` eller `@` som første tegn etter
whitespace/kontrolltegn før de quotes:

```csharp
static string Csv(string? value)
{
    var cell = value ?? string.Empty;
    var firstMeaningfulCharacter = cell.FirstOrDefault(
        character => !char.IsWhiteSpace(character) && !char.IsControl(character));

    if (firstMeaningfulCharacter is '=' or '+' or '-' or '@')
    {
        cell = "'" + cell;
    }

    return "\"" + cell.Replace("\"", "\"\"") + "\"";
}
```

Bruk samme håndtering i alle CSV-eksportene, og test verdier som begynner med
formeltegn både direkte og etter innledende whitespace.

### Kontroller uten identifisert kritisk funn

Gjennomgangen fant ikke en identifisert SQLi-, XSS-, CSRF- eller
over-posting-sårbarhet i dagens kode. Dette bør likevel verifiseres på nytt
med tester som manipulerer ID-er, roller, skjemaer og tekstfelter før
produksjonssetting.

## Anbefalte tilleggstester

Følgende områder bør testes i tillegg før applikasjonen deles eller settes i
produksjonslignende drift:

### Autentisering og sesjoner

- Test rate limiting og lockout ved mange login-, registrerings- og
  tofaktor-forsøk.
- Kontroller session fixation, cookie-attributter (`Secure`, `HttpOnly` og
  `SameSite`) og at logout ugyldiggjør sesjonen.
- Test utløp, gjenbruk og binding av tofaktorutfordringer til riktig
  innlogging.
- Kontroller passordreset, e-postverifisering og eventuelle
  kontogjenopprettingsflyter.

### Autorisasjon og datalekkasjer

- Test alle GET- og POST-endepunkter med andre bruker-, organisasjons- og
  ressurs-ID-er, ikke bare de viktigste match-endepunktene.
- Kontroller at API-nøkler, kontaktinformasjon, lokasjon, interne ID-er og
  stack traces ikke lekkes i HTML, JSON, logger eller feilmeldinger.
- Test rolleendring, organisasjonstilhørighet og tilgang etter at en konto
  har fått eller mistet en rolle.

### Input, filhåndtering og nettleser

- Test validering av lengde, tallgrenser, negative verdier, datoer,
  koordinater, enum-verdier og uventede Unicode-tegn.
- Test HTML-attributter, URL-felter og eventuelle JSON-/JavaScript-kontekster
  særskilt for XSS.
- Dersom filopplasting legges til: test filtype, innhold, størrelse,
  filnavn, lagringssted og tilgangskontroll.
- Verifiser CSP i en faktisk nettleser, inkludert nonce-håndtering og alle
  eksterne ressurser.

### Infrastruktur og avhengigheter

- Kjør en sårbarhetsskanning av NuGet-pakker, Docker-images og
  JavaScript-avhengigheter.
- Kontroller at databasebrukeren har minste nødvendige privilegier, at
  databaseporten ikke eksponeres eksternt, og at Docker-containere ikke
  kjører med unødvendige privilegier.
- Test produksjonskonfigurasjon separat: HTTPS, HSTS, secrets, logging,
  backup, restore og håndtering av database-/tjenestefeil.
- Kontroller at secrets ikke finnes i git-historikk, CI/CD-logger,
  container-lag eller build-artifacts.

### Robusthet og misbruk

- Test CSRF på alle muterende handlinger fra en fremmed origin.
- Test concurrency ved samtidig matching, oppdatering og sletting.
- Test ressursgrenser og misbruk av radius-, søke- og listeparametere for å
  avdekke denial-of-service eller uforholdsmessig tunge databasekall.
- Kontroller sikker logging: ingen passord, tofaktorkoder, tokens eller
  secrets i logger, og tilstrekkelig logging av privilegerte endringer.
