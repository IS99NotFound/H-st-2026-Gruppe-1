# System arkitektur

For denne webapplikasjonen har vi tatt i bruk MVC rammeverket (Model, View og Controllers). Webapplikasjonen er bygget som en monolittisk løsning, hvor kjernefunksjonaliteten er samlet i en webapplikasjon og kjører som en enhet. Dette gjør at de ulike delene av systemet er samlet i samme prosess, samtidig som webapplikasjonen kan kommunisere med og benytte eksterne tjenester ved behov (Microsoft Learn, 2023).

## Drift og Kjøring

Webapplikasjonen er en ASP.NET Core MVC-applikasjon som kjøres i en Docker-container.

### Forutsetninger

- Docker Desktop må være installert og kjøre.
- Lokal kopi av repository: `git clone https://github.com/IS99NotFound/H-st-2026-Gruppe-1.git`
- .NET 10 SDK (kun hvis man kjører fra IDE eller med dotnet run)
- Maskinen må ha tilgang til internett første gang prosjektet bygges, fordi Docker
    henter .NET-images og NuGet-pakker.
- Nettleseren må i tillegg ha internettilgang for å laste data fra blant annet Leaflet, OpenStreetMap, Overpass API og Nominatim.

### Starte applikasjonen

Med docker kjørende og repository nedlastet er du klar for å kjøre applikasjonen. Det er flere måter å starte applikasjonen på, men vi velger her å forklare hvordan å kjøre fra IDE. 

1. Ha docker kjørende, og i IDE terminal skriv:
   ```bash
   docker compose up -d db
   ```

2. Debug applikasjonen i din IDE, eller ved å kjøre følgende i terminal:
    ```bash
   dotnet run --launch-profile http
   ```

Applikasjonen skal nå ha startet og være tilgjengelig i nettleser på http://localhost:5220/ hvis du kjørte kommando i terminal, eller https://localhost:7169/ hvis du trykket på debug.
Ressurser, behov, brukere og tilhørende informasjon lagres i MariaDB-databasen din i docker. Webapplikasjonen kommuniserer med databasen for å hente og lagre data. Dataene blir bevart selv om webcontaineren starter på nytt, så lenge databasen og dataen ikke slettes.

Det enkleste er å starte alt i Docker med `docker compose up --build`. Applikasjonen åpnes da på http://localhost:8081/. Denne veien trenger ikke .NET SDK.

### Oppdatere etter database endringer i Github

Hvis en endring pushes til databasen på github, så må en kjøre to kommandoer i terminal etter du har kjørt en pull fra repository. Disse må kjøres i sekvens:

1. For å slette gammel database:
```bash
docker compose down -v
```

2. For å bygge databasen opp igjen:
```bash
docker compose up --build
```

### Feilsøking

Se status og logger med:

```bash
docker compose ps
docker compose logs web
```


## MVC rammeverket og hvordan det henger sammen

MVC rammeverket består av Models, Views og Controllers, hvor hver del har sitt eget ansvarsområde. Controller fungerer som et bindeledd mellom brukeren og webapplikasjonen. Den mottar forespørsler fra nettleseren, behandler forespørselen og bestemmer hva som skal returneres tilbake til brukeren. Controlleren kan hente eller lagre data gjennom webapplikasjonens datakomponenter før den returnerer et View.
Et view er det brukeren ser og samhandler med i nettleseren. Det består av HTML markup og dynamisk innhold som sendes til nettleseren. En controller kan returnere en view som viser informasjon til brukeren.
Til sist har vi Model som representerer dataen som brukes i webapplikasjonen. Den kan blant annet inneholde egenskaper for dataene og regler for validering. I webapplikasjonen brukes modeller og viewmodeller til å overføre og håndtere data mellom ulike deler av systemet. I webapplikasjonen brukes modeller til å representere informasjonen som systemet jobber med. 

ResourceEntry representerer en ressurs som registreres i systemet. Når informasjonen skal lagres eller hentes, går det via AppDbContext til MariaDB-databasen. 
Sammen gjør disse komponentene at webapplikasjonen får en tydelig struktur, hvor presentasjon, håndtering av forespørsler og data er delt opp i separate deler (Walther, 2022).

## Hvordan data flyter gjennom systemet (eksempel fra koden)

Data flyter gjennom systemet ved at brukeren sender en forespørsel fra nettleseren til webapplikasjonen. Forespørselen mottas av en Controller, som behandler informasjon og vil da eventuelt kommunisere med databasen gjennom AppDbContext om dette er relevant. Controlleren returnerer deretter en View som presenterer resultatet for brukeren.

Et eksempel på dette er når en bruker registrerer en ny ressurs. Brukeren fyller ut registreringsskjemaet på nettsiden og trykker på "Registrer ressurs". Skjemaet sender informasjonen til HomeController gjennom en POST-forespørsel til metoden RegisterResource.
Dataene sendes til controlleren som et ResourceEntry-objekt. Dette objektet inneholder informasjon brukeren har fylt inn om ressursen. 

Før ressursen lagres, kontrollerer systemet om informasjonen er gyldig ved hjelp av ModelState.IsValid. Dersom informasjonen ikke består valideringen, sendes brukeren tilbake til registreringsskjemaet med en eller flere feilmeldinger som forklarer hva som "feilet". Hvis informasjonen er gyldig, kontrollerer systemet hvilken rolle brukeren har, og knytter deretter ressursen til riktig bruker ved å sette blant annet ProviderId, RegionId og registreringspunktet.

Til slutt legges ressursen inn i databasen gjennom AppDbContext ved hjelp av _db.Resources.Add(resource). Og endringer lagres med _db.SaveChanges(), da vil Entity Framework Core håndtere kommunikasjonen med MariaDB-databasen. 

## Hvordan bruker, webapplikasjon og eventuelle andre komponenter henger sammen

Systemet består av en bruker som kommuniserer med webapplikasjonen gjennom en nettleser. Webapplikasjonen er utviklet med ASP.NET Core og MVC og håndterer forespørsler, data og visning. Webapplikasjonen har også mulighet til å kommunisere med andre komponenter, som karttjenesten, for å hente og lagre nødvendig informasjon. 

Ressurser, behov, brukere og annen informasjon lagres i MariaDB-databasen. Webapplikasjonen bruker AppDbContext og Entity Framework Core for å hente og lagre informasjon. Databasen kjører i egen Docker-container, adskilt fra selve webapplikasjonen.

Docker brukes til å pakke webapplikasjonen og dens avhengigheter inn i et isolert miljø, dette gjør at webapplikasjonen kan kjøres på samme måte på ulike maskiner og miljøer (dockerdocs, u.d.). I prosjektet bruker vi Docker Compose til å starte og administrere webapplikasjonen lokalt. ASP.NET Core-webapplikasjonen bygges ved hjelp av en Dockerfile.

### Systemarkitektur

Slik henger komponentene sammen:

```mermaid
flowchart TD
    Bruker["Bruker"] --> Nettleser["Nettleser"]

    subgraph Docker["Docker-miljø"]
        App["ASP.NET Core MVC-webapplikasjon"]

        subgraph MVC["MVC"]
            Controller["Controllers"]
            Model["Model / ViewModels"]
            View["Views"]
        end

        DbContext["AppDbContext / Entity Framework Core"]
        Database[("MariaDB Database")]

        App --> Controller
        Controller --> Model
        Controller --> View
        Controller --> DbContext
        DbContext <--> Database
    end

    Nettleser <--> App

    App --> KartAPI["Overpass/Nominatim/Leaflet"]
```

## Database

Applikasjonen bruker en MariaDB 11-database som heter `heimevernet`. Den kjører i en egen Docker-container, og webapplikasjonen leser og lagrer data med Entity Framework Core gjennom `AppDbContext`. Tabellene lages av `database/schema.sql` og Testdata ligger i `database/seed-demo.sql`.

### Oppsett og tilkobling

Databasen settes opp automatisk når applikasjonen startes med `docker compose up --build`. SQL-filene kjøres bare når databasen er tom. Etter endringer i en av filene må databasen derfor slettes med `docker compose down -v` før ny oppstart. Dette sletter alle lagrede data.

For å koble til med for eksempel DBeaver eller Rider brukes:

| Felt | Verdi |
|---|---|
| Server | `localhost` |
| Port | `3307` |
| Database | `heimevernet` |
| Bruker | `root` |
| Passord | `root` |

Inne i Docker kobler webapplikasjonen seg til `db` på port `3306`.

Tabellene kan vises fra terminalen slik:

```bash
docker exec -it hv-mariadb mariadb -uroot -proot heimevernet -e "SHOW TABLES;"
```

### ER-diagram

![ER-diagram for databasen](database/er-diagram.png)

### Tabeller

| Tabell | Innhold |
|---|---|
| `Region` | Fylkene. Brukes blant annet til ressurslister per region. |
| `Category` | Typer behov og ressurser. Begge bruker samme liste, slik at de kan sammenlignes. |
| `Organization` | Offentlige organisasjoner, for eksempel kommune, politi og brann. |
| `User` | Alle brukere, med navn, rolle og kolonnene ASP.NET Core Identity trenger. Passord lagres som hash. |
| `PublicActor` | Brukere som er offentlige aktører, og hvilken organisasjon de tilhører. |
| `CivilianProvider` | Brukere som er ressursleverandører, og hvilken type leverandør de er. |
| `Incident` | Hendelser, for eksempel storm eller strømbrudd. |
| `ResourceNeed` | Behov som er registrert på en hendelse. |
| `Resource` | Ressurser som ressursleverandører tilbyr. |
| `ResourceMatch` | Kobling mellom et behov og en ressurs. |

### Status og sletting

| Tabell | Statuser som brukes |
|---|---|
| `Incident` | `active`, `resolved` |
| `ResourceNeed` | `new`, `under_review`, `assigned`, `resolved`, `cancelled` |
| `Resource` | `available`, `unavailable`, `withdrawn` |
| `ResourceMatch` | `proposed`, `accepted`, `declined`, `completed` |

Når en offentlig aktør foreslår en ressurs, får matchen status `proposed`, og behovet blir satt til vurderes (`under_review`). Godtar leverandøren forslaget, blir matchen `accepted`, behovet `assigned` og ressursen `unavailable`. Når behovet lukkes, blir godtatte matcher `completed`, og ressursen blir ledig igjen. Behov med utløpt frist settes automatisk til `resolved`.

Ressurser og behov slettes ikke fra databasen. En slettet ressurs får status `withdrawn`, og et slettet behov får status `cancelled`. Da beholdes historikken, og fremmednøklene i `ResourceMatch` blir ikke brutt.

### Testdata

| Tabell | Antall rader ved oppstart |
|---|---|
| `Region` | 15 |
| `Category` | 13 |
| `Organization` | 10 |
| `User` | 20 |
| `PublicActor` | 10 |
| `CivilianProvider` | 10 |
| `Incident` | 14 |
| `ResourceNeed` | 13 |
| `Resource` | 27 |
| `ResourceMatch` | 11 |

`Region` og `Category` fylles av `schema.sql`, resten av `seed-demo.sql`.

## Responsivt design

Vi har tilpasset webapplikasjonen slik at den fungerer på både store og små skjermer. På større skjermer vises en oversikt over alle objekter i et sidepanel ved siden av kartet. På mindre skjermer får kartet mest mulig plass, mens navigasjonen blir endret til ikoner og oversikten over objekter havner på bunnen av skjermen i komprimert form. Skjemaer er designet slik at de skal dukke opp i en pop-up over resten av skjermen, noe som sørger for at brukererfaringen blir mer lik uavhengig av skjermstørrelse.

Det responsive oppsettet er laget med CSS media queries og fleksible høyder og bredder. Vi har også beholdt koblingen mellom kartet og objektregistreringen, slik at et valgt punkt i kartet fyller inn koordinater i skjemaet.  På denne måten kan brukeren registrere ressurser uavhengig av hvilken skjermstørrelse som brukes (MDN, u.d.).

Navigasjonen bruker Bootstrap Icons for å gjøre knappene og sidene lettere å kjenne igjen.

## Oversikt over funksjoner, navigasjon og roller

ResQ kobler ressurser fra ressursleverandører med behov fra offentlige aktører. Systemet har to brukerroller. I tillegg kan man åpne et begrenset kart som gjest.

### Roller

| Rolle | Beskrivelse | Startside |
|---|---|---|
| Gjest | Ikke innlogget. Ser type og fylke for aktive hendelser, men kan ikke se beskrivelsen eller den nøyaktige posisjonen. | `/Guest` |
| Ressursleverandør (`CivilianProvider`) | Registrerer ressurser og svarer på forslagene til en offentlig aktør. | `/Home/Index` |
| Offentlig aktør (`PublicActor`) | Tilhører en organisasjon. Registrerer behov og hendelser, og kan sende forslag om å matche ressurser som passer. | `/PublicActor/DashboardIndex` |

Rollen velges når kontoen opprettes i det nåværende systemet. Offentlige aktører må også velge organisasjonen de tilhører. Dette er en del av demo løsningen, i det endelige systemet vil default-rollen være ressursleverandør.

### Navigasjon

| Menyvalg | Gjest | Ressursleverandør | Offentlig aktør | Innhold |
|---|---|---|---|---|
| Kart | Ja | Ja |Ja | Kart og oversikt, tilpasset pr rolle |
| Hendelser | Nei | Ja |Ja | Aktive og løste hendelser, med søk / filtrering |
| Ressurser | Nei | Ja | Nei | Egne ressurser, forespørsler om matching |
| Behov | Nei | Nei | Ja | Åpne behov, med filtrering |
| Matching | Nei | Nei | Ja | Ressurser som passer til et valgt behov |
| Rapporter | Nei | Nei | Ja | Oversikt og eksport |

Innloggede brukere har en Registrer-knapp i toppmenyen. Ressursleverandør kan registrere ressurser, mens offentlige aktører kan registrere behov og hendelser. Det er også mulig å registrere ved å trykke på kartet.

I brukermenyen kan alle bytte mellom Light/Dark mode for å endre utseende til nettsiden. Innloggede brukere har en knapp for å logge ut, og gjester kan logge inn eller registrere en ny bruker. I mobil-layout ligger menyen fortsatt øverst, men menyvalgene blir redusert til ikoner.

### Funksjoner og tilgang

Tabellen viser hva hver rolle kan gjøre i applikasjonen.

| Funksjon | Gjest | Ressursleverandør | Offentlig aktør |
|---|---|---|---|
| Se hendelser | ser type og fylket | Ja | Ja |
| Registrere hendelser | Nei | Nei | Ja |
| Redigere / løse / reaktivere hendelser | Nei | Nei | Hendelser for egen organisasjon |
| Se ressurser på kartet | Nei | Egne | Tilgjengelig, og utilgjengelige gjennom filtrering |
| Registrere ressurser | Nei | Ja | Nei |
| Redigere / trekke tilbake ressurser | Nei | Egne | Nei |
| Se behov | Nei | Behov knyttet til egne forespørsler | Kan se alle behov på kartet, og organisasjonens behov under Behov |
| Registrere behov | Nei | Nei | Ja |
| Redigere / slette / markere behov som løst | Nei | Nei | Egne |
| Sende / trekke matching forslag | Nei | Nei | Behov i organisasjonen |
| Godta / avslå forslag | Nei | Egne ressurser | Nei |
| Se rapporter og eksport til CSV / JSON / PDF | Nei | Nei | Ja |

Et behov må knyttes til en hendelse når det opprettes. Behov og ressurser blir beholdt i databasen for historikk når de blir slettet. For å markere et behov som løst må det ha en tildelt ressurs som har blitt akseptert av ressursleverandøren. Rapportene kan filtreres etter region.

### Kart og oversikt

- Alle rollene kan bytte mellom standardkart, topografisk kart og flyfoto, vise egen posisjon og måle avstanden mellom to punkter. Egen posisjon krever at nettleseren får tilgang til posisjon.
- Gjester og ressursleverandører kan filtrere survival locations på kartet.
- Offentlige aktører kan filtrere ressurser etter kategori.
- Innloggede brukere kan søke og filtrere etter type og avstand i operativ oversikt menyen til venstre for kartet. På mobil-layout finnes den nederst på skjermen.
- Innloggede brukere får en forklaring for fargekodene nederst til høyre i kartet. Rød er akutt behov, gul er planlagt behov, grønn er tilgjengelig ressurs og blå er offentlig aktør. Hendelser vises som blå.

### Behov til matching

1. Offentlig aktør registrerer et behov. Status er **Ny**.
2. Under matching vises tilgjengelige ressurser i samme kategori, sortert etter avstand. Søkeradiusen kan endres.
3. Offentlig aktør sender et forslag. Behovet får da statusen **Vurderes**.
4. Ressursleverandøren velger **Godta** eller **Avslå** på ressursen. Når forslaget er godtat blir behovet **Tildelt** og ressursen utilgjengelig. Hvis forslaget blir avslått blir behovet **Ny** igjen.
5. Når behovet løses, slettes eller fristen går ut, avsluttes matchingen og ressursen blir tilgjengelig igjen.

### Innlogging og tilgangskontroll

Innlogging blir gjort med brukernavn, passord og en sekssifret 2FA kode. Koden vises på skjermen i demoen. Den varer i 5 minutter, kan brukes en gang og tillater kun 3 forsøk. Kontoen blir midlertidig låst etter 10 innloggingsforsøk. Innlogging varer i åtte timer, og fornyes ved bruk.

Alle sidene med unntak av innlogging, registrering og gjestekart, krever innlogging. Tilgang kontrolleres av serveren med roller, eierskap og organisasjon. Hvis en bruker åpner en side som krever en annen rolle, sendes de tilbake til sin egen startsiden.

## Brukerregistrering, innlogging og sikkerhet

ResQ har gjestetilgang og to brukerroller: `PublicActor` og `CivilianProvider`. MVC-handlinger krever innlogging som standard. Login, registrering og gjestesiden er åpne uten innlogging, mens utvalgte handlinger krever en bestemt rolle.

Registrering oppretter en bruker gjennom ASP.NET Core Identity, som lagrer passordet som en hash. Appen oppretter også en profil for rollen og sender brukeren tilbake til login; registrering logger ikke inn brukeren automatisk. Ved innlogging kontrolleres passordet før et sekssifret kodesteg. Koden lagres i minnet i opptil fem minutter og kan prøves tre ganger. Den vises i samme nettleser, så dette er en demo av et ekstra steg – ikke reell tofaktorautentisering. Godkjent innlogging oppretter en `HttpOnly`-cookie med bruker- og rolleopplysninger. `PublicActor` sendes til sitt dashboard, mens `CivilianProvider` sendes til Home-siden.

POST-forespørsler valideres også med antiforgery-token. I Compose-oppsettet kjører appen i `Development`, der selvregistrering som `PublicActor` er tillatt; utenfor dette miljøet kan brukere bare registrere seg som `CivilianProvider`. 

En gjennomgang av sikkerheten ligger i [SECURITY-REVIEW.md](SECURITY-REVIEW.md).

## Midlertidige demokontoer – kun lokal testing

Kontoene under kommer fra `database/seed-demo.sql` og er ment for lokal testing og presentasjon, ikke som personlige kontoer eller passord som bør gjenbrukes. MariaDB starter seed-scriptet når en tom datavolum initialiseres. Fordi datavolumet er persistent, vil vanlige omstarter beholde kontoene, og endringer i seed-scriptet oppdaterer ikke en eksisterende database automatisk. Verdiene i tabellen er offentlige demoverdier, ikke hemmeligheter.

| Brukernavn | Rolle | Organisasjon | Passord |
|---|---|---|---|
| `hv07` | Offentlig aktør | 1 | `hv07` |
| `hv072` | Offentlig aktør | 1 (samme som hv07) | `hv072` |
| `hv08` | Offentlig aktør | 2 | `hv08` |
| `person1` | Ressursleverandør | Privat person | `person1` |
| `person2` | Ressursleverandør | Privat person | `person2` |

Alle testbrukere har 2FA, kode for dette kommer opp på skjermen når du prøver å logge inn.

Passordene er bevisst enkle og kun ment for lokal testing og demo. De skal ikke brukes for reelle kontoer eller i et produksjonsmiljø. Tabellen må oppdateres dersom det gjøres endringer i demobrukerne eller seed-dataene.

## Enhetstester
Enhetstestene ligger i prosjektet `H-st-2026-Gruppe-1.Tests`. Testprosjektet bruker:
- xUnit som testrammeverk.
- Moq til å simulere avhengigheter.
- SQLite i minnet for tester som trenger database.
Testene bruker ikke den kjørende MariaDB-databasen og krever derfor ikke at Docker er startet.

Med .NET SDK 10 installert så kan du kjøre følgende kommando i hvilken som helst mappe.
```bash
dotnet test H-st-2026-Gruppe-1.Tests/H-st-2026-Gruppe-1.Tests.csproj
```
Eller denne hvis du er i riktig mappe "H-st-2026-Gruppe-1.Tests"
```bash
cd H-st-2026-Gruppe-1.Tests
dotnet test
```
### Hva testes?
Enhetstestene er organisert i 15 testklasser som dekker sentrale deler av applikasjonen. Testene kontrollerer blant annet innlogging, brukerregistrering, tilgangskontroll, håndtering av ressurser og behov, matching, databaseoperasjoner, modellvalidering og sikkerhet. Tabellen nedenfor gir en oversikt over testklassene og hvilke funksjoner de dekker.
| Testklasse | Hva som testes |
| --- | --- |
| AuthControllerTests | Innlogging, ugyldig passord, låste kontoer, tofaktorsteg og utlogging. |
| RegisterControllerTests | Registrering og rollebegrensninger |
| HomeControllerTests | Ressursregistrering, redigering, sletting |
| PublicActorControllerTests | Behov, organisjonstilgang og matching |
| ResourcesControllerTests | Ressursoversikt, filtrering og tildeling |
| IncidentsControllerTests | Opprettelse, redigering og avslutning av hendelser |
| MatchNeedLifecycleTests | Matching, reservasjon og frigivelse | 
| RadiusMatcherTests | Avstandsberegning og søkeradius |
| ReportsControllerTests | CSV-/JSON-rapporter og regionsfiltrering
| GuestControllerTests | Gjestevisning av aktive hendelser |
| AppDbContextTests | Databaseoperasjoner |
| ModelValidationTests | Validering av modeller og skjemaer |
| ModelDefaultsTests | Standardverdier og brukerroller |
| DisplayNameFormatterTests | Formatering av navn |
| SecurityHeadersMiddlewareTests | Sikkerhetsheadere og CSP |


### Test dokumentering
Enhetstestene ble sist kjørt lokalt på Windows med PowerShell og .NET SDK 10 den 30.11.2026. Den inneholder 156 testmetoder. I tillegg har 17 av testmetodene flere datasett(Theory/InlineData), som gir totalt 169 individuelle testkjøringer. Resultatet fra siste dokumenterte kjøring, kan du se i tabellen nedenfor.
| Dato for kjøring | Kjøremiljø | Bestått | Feilet |
|---|---|---:|---:|
| 30.11.2026 | Lokal maskin / Windows (Powershell, .NET 10) | 169 | 0 |

### GitHub Actions
Prosjektet har en GitHub Actions-workflow i `.github/workflows/tester.yml` som kjører automatiske tester på `ubuntu-latest` ved `push` og `pull_request` mot grenene `main` og `Prøve-Main`.

Workflowen består av følgende steg:
1. **Hent koden:** Henter kildekoden fra repositoryet (`actions/checkout@v4`).
2. **Installer .NET:** Setter opp .NET `10.0.x` (`actions/setup-dotnet@v4`).
3. **Bygg:** Bygger testprosjektet `H-st-2026-Gruppe-1.Tests/H-st-2026-Gruppe-1.Tests.csproj`.
4. **Kjør tester:** Kjører testene med `--no-build`.

Workflowen verifiserer at testprosjektet bygger og at testene passerer uten behov for Docker eller en kjørende MariaDB-database, men den bygger ikke Docker-image eller deployer applikasjonen. Status og testlogger kan sjekkes under **Actions**-fanen i GitHub samt direkte på pull requests.
![alt text](image.png)
![alt text](image-1.png)


### Brukervennlighetstest

#### Test 1

Testere:
- Tester 1: IT-bakgrunn, 22
- Tester 2: Musikkstudent, 16
- Tester 3: Vaskehjelp, 43

**Oppgave 1 (ressursleverandør):** Du har en generator du kan låne ut hvis noen trenger den. Logg inn og registrer den i systemet. Sett den på kartet der du bor.

| Tester | Tid | Alene? | Stopp/feil | Høyt tenkt |
|---|---|---|---|---|
| 1 | 02.22 | Ja | Ingen | Ingenting bemerkelsesverdig |
| 2 | 03.22 | Ja | Knotet med å finne ressursregistrering | "Skjønner ikke helt hvor man registrerer" |
| 3 | 08.03 | Ja | Slet med å finne ressursregistrering og hva som skulle fylles ut | "Det er jo ingen registrerings-side?" og "Hva skal jeg fylle inn her?" |

**Oppgave 2 (offentlig aktør):** Du jobber i kommunen, og dere trenger strøm til et sted der det er strømbrudd. Logg inn og registrer at dere trenger det. Det haster veldig.

| Tester | Tid | Alene? | Stopp/feil | Høyt tenkt |
|---|---|---|---|---|
| 1 | 02.56 | Ja | Å registrere behov via kartet og ikke behov siden | "Er det under Behov? Nei, der er det bare en liste." |
| 2 | 03.45 | Ja | Å registrere behov via kartet og ikke behov siden og tok planlagt istedenfor akutt. | Ingenting bemerkelsesverdig |
| 3 | 04.23 | Ja | Å registrere behov via kartet og ikke behov siden | "Nå ble jeg veldig forvirret" |

**Oppgave 3 (offentlig aktør):** Finn en ressurs som passer til behovet du la inn, og gi den til behovet. Når strømmen er på igjen, marker behovet som løst.

| Tester | Tid | Alene? | Stopp/feil | Høyt tenkt |
|---|---|---|---|---|
| 1 | 00.45 | Ja | Ingen | Ingenting bemerkelsesverdig |
| 2 | 01.37 | Ja | Usikker på hva «Vurder» betyr | Ingenting bemerkelsesverdig |
| 3 | 02.30 | Ja | Usikker på hva «Matching» betyr | Ingenting bemerkelsesverdig |

**Spørsmål:**

| Spørsmål | Tester 1 | Tester 2 | Tester 3 |
|---|---|---|---|
| Hva var vanskeligst? | Å skjønne at man må klikke på kartet for å registrere | Å finne hvor man registrerer ressursen | Å finne ressursregistreringen og vite hva som skulle fylles ut |
| Hva var lettest å forstå? | Kartet og menyen | Å fylle ut skjemaene | Matching og «Tildel» |
| Hvor lett var det å bruke, fra 1 (veldig vanskelig) til 5 (veldig lett)? | 4 | 4 | 3 |

**Funn i Test 1**

Alle tre greide oppgavene alene. Snitt-tid ble 4:36(registrere ressurs), 3:41(registrere behov) og 1:37(matching). Snittet på letthetsgraden ble: 3,7 av 5.

Vanskeligst var å finne hvor man registrerer. Ved ressurs ble to av tre forvirret, og én brukte over åtte minutter. Ved behov gikk alle tre først til Behov-siden, som bare viser en liste, i stedet for kartet. Under matching var to usikre på «Vurder» og «Matching». Skjemaene var enkle å fylle ut.

Det brukerne hadde til felles var at alle slet med å finne ut hvor man registrerte ressurser og behov, men skjemaene var enkle å fylle ut når de først fant dem.

**Hva vi vil endre**

- Tydelig knapp for å registrere ressurs og behov på listesidene.
- Enklere navn på de forskjellige knappene, selv om case-beskrivelsen bruker dem. 

#### Test 2

Testere:
- Tester 4: IT-løsningsarkitekt, 51 år
- Tester 5: IT-systemutvikler, 49 år

Testerne gjennomførte de samme oppgavene som i Test 1. Begge vurderte hvor lett systemet var å bruke til **4 av 5**. De syntes hjemmesiden var oversiktlig, responsivt, fargene behagelige og at løsningen ga en god brukeropplevelse. Begge opplevde at menyvalgene øverst og forklaringen av fargekodene nederst var lettest å forstå. De beskrev også opplevelsen som litt «Airbnb-aktig».

**Funn i Test 2**

Det vanskeligste var å registrere ressurser og behov, og å forstå hva selve testoppgaven var. Ved registrering, lette begge testerne først etter registrering på sidene for Ressurser og Behov, men måtte gå tilbake til kartet for å finne registreringsfunksjonen. IT-løsningsarkitekt brukte et par minutter på å finne frem til løsningen her i første omgang, men synes den fungerte fint. Likevel ble det tydeliggjort at det også burde finnes en knapp for registrering inne på siden i tillegg, gjerne med samme/liknende popup-registrering skjema. Ved registrering av behov opplevdes det også som unødvendig vanskelig at en hendelse måtte opprettes først.

Tilbakemeldingene fra testerne var:

- «Registrer ressurs» og tilsvarende registrering for behov bør også være tilgjengelig direkte fra de respektive menyvalgene.
- Nye ressurser og behov bør vises øverst i listene, gjerne med tidspunkt for registrering (som for eksempel "just now").
- Dropdown-listene bør ha norsk tekst og sorteres alfabetisk. Det bør også vurderes om alternativer som f.eks. «observasjon» hører hjemme blant ressursene.
- Stedsnavn, e-postadresse og telefonnummer bør kunne fylles ut automatisk. Brukeren må fortsatt kunne endre kontaktinformasjonen ved behov med tanke på at brukeren selv ikke nødvendigvis alltid er kontaktpersonen.
- Feilmeldinger bør være på norsk, slik at språket er konsistent i hele løsningen.
- Søkeknappen på Ressurser-siden åpner redigeringsskjema for en eksisterende ressurs, dette må fikses.
- Det bør være tydeligere hvor brukeren selv befinner seg på kartet, og tilfluktsted gjorde kartet litt rotete. IT-systemutvikler påpeker at vi kan bruke Leaflet sin funksjon for å vise slike ting i layers knappen som allerede eksisterer slik at man selv "velger" når dette skal vises.
- Tilgjengelige ressurser bør kunne vises med adresse, og ikke koordinater.
- «Eksporter»-knappen tar mye plass i feeden og bør flyttes til Rapporter. Feeden er allerede "liten" som den er. Løsningsarkitekt, 51, påpeker i denne sammenheng at en filterknapp for å minske filtreringen under søkefeltet ville gjort det litt ryddigere.

**Hva testerne mente fungerte godt**

- Oversiktlig hjemmeside og behagelige farger.
- Menyvalgene øverst var enkle å forstå.
- Fargekodene nederst var godt forklart.
- Likte layers-knapp, ønsker likevel at kartvalget skal huskes og ikke fjernes etter at man går inn og ut av en underside.
- Registreringsskjemaene var i hovedsak enkle å fylle ut når testerne først fant dem.
- Begge testerne opplevde løsningen som brukervennlig og vurderte den til kategori 4 av 5.

# Test scenarioer
En essensiell del av utviklingsprosessen er å teste produktet både underveis og etterpå. Det er viktig at en både avgrenser hva en skal teste, samtidig som at det holdes relevant til hva brukerne skal gjøre i applikasjonen. Ved å lage test scenarier kan en sette spesifikke deler av applikasjonen i rampelyset og fokusere på det som fungerer eller ikke fungerer. Det er også mulig at en avslører flere problemstillinger enn en originalt hadde forestilt seg, noe som kan være enklere å fikse i de tidligere fasene enn ved slutten av produksjonen. Hvis en kun tester avsluttende kan konsekvensene bli mye større da det kan oppstå en domino-effekt der en feil leder til flere feil videre i systemet.

##	Scenario - Forventninger - Resultat - Status
| # |	Test type | Scenario                                                                                | Forventet resultat                                   | Faktisk resultat                                                           | Status                                   |
|---|------------|-----------------------------------------------------------------------------------------|------------------------------------------------------|----------------------------------------------------------------------------|------------------------------------------|
| 1	| Systemtest | Data eksisterer fortsatt etter omstart                                                  | Data er der etter omstart                            | Opprettet ressurs dukket opp etter å lukket og startet applikasjon på nytt | Ok                                       |
| 2	| Systemtest | Brukerkonto opprettes og lagres                                                         | Brukerkonto kan sees i bruker tabellen               | Tabell tilhørende MariaDB viser ny bruker                                  | Ok                                       |
| 3	| Systemtest | Bruker kan opprette ressurs                                                             | Ressurs kommer i oversikt etter skjema er fylt ut    | Ressurs ble opprettet og er synlig i oversikt og på kart                   | Ok                                       |
| 4	| Systemtest | Hendelse kan opprettes                                                                  | Hendelse er synlig for alle                          | Hendelse var synlig for alle brukergrupper                                 | Ok                                       |
| 5	| Systemtest | Mobil versjon kan gjøre det samme som PC versjon                                        | Alle knapper fungerer likt på mobilversjon           | Mobilversjon gjør det samme som webløsning                                 | Ok                                       |
| 6 | Sikkerhetstest | Brukersider er ikke tilgjengelig uten å logge på                                        | Brukeren skal ikke få tilgang til beskyttede sider uten å være innlogget, og skal omdirigeres til innlogging | Brukeren blir omdirigert til påloggingssiden             | Ok |
| 7 | Sikkerhetstest | Offentlig aktør side er ikke tilgjengelig når du ikke er logget inn som offentlig aktør | Brukere som ikke har rollen offentlig aktør, skal ikke få tilgang til offentlig aktør-sidene.                          | Brukeren blir omdirigert til standard hjemmesiden (HTTP 302)          | Ok                                      |

# Bruk av kunstig intelligens (KI/AI) under prosjektet
I utviklingen av dette prosjektet har vi benyttet KI som verktøy, og deler av koden og dokumentasjonen er basert på KI-genererte forslag (se under). Vi har gått gjennom og testet dette før det ble tatt i bruk. Vi har i tillegg brukt KI som læringsverktøy, til å skjønne hva oppgaven spør om, feilsøking og forklaring av feilmeldinger, men også om vi mangler noe i teksten, eller dokumentasjon.

## KI-Verktøy ##
Disse har hovedsakelig blitt brukt til å forklare tekniske konsepter innenfor programmering, forstå feilmeldinger, videreutvikle ideer til systemets funksjonalitet.
•	Claude, Sonnet 5/5.5
•	GitHub Copilot
Claude ble i tillegg brukt til å skrive enhetstestene og oversetting av frontend. Vi leste gjennom, kjørte og rettet testene og ordvalg før de ble tatt i bruk.

GitHub Copilot er brukt i utviklingsmiljøet og til security-review, og noen commits har Copilot som medforfatter.

Disse ble brukt for å vise til skrivefeil i tekst og omstrukturering, slik at alt blir grammatisk riktig.
•	ChatGPT
•	Microsoft Copilot
### Noen prompts vi har brukt aktivt gjennom innleveringen er:

•	Kan du hjelpe oss med å forstå denne feilmeldingen?

•	Hvorfor sliter docker/mariaDB med å starte?

•	Kan du forklare denne kodeblokken?

•	Hva er MVC komponenter?

•	Hvorfor vil ikke webapplikasjonen kjøre?

•   Gi meg tilbakemelding på besvarelse ifht. oppgavetekst

•	Legg til enhetstesting

•	Reduser antall tester til et antall vi kan lese og forstå

•   Kan du oversette frontenden fra Engelsk til Norsk?

## Refleksjon ##
Alle forslag fra KI ble vurdert og testet før det ble tatt i bruk. KI ble brukt som støtte for læring og problemløsning. Gruppen hadde selv ansvaret for implementasjon og endelige beslutninger.

# Gruppemedlemmer

| Fullt navn | GitHub-navn |
|---|---|
| Sondre Charman | Ludolf0508 |
| Steinar Alan Solberg Juhl | IS99NotFound |
| Rohab Rehmani Khan | rohabr |
| Tuva Wagtskjold Groos | tuvagroos |
| Lars Torgeir Engesæth | LarsUIA / Scarpion-bit |
| Sylvia Mari Birkeland Sundby | SylviaBoss / SylviaMari |

# Bibliografi

dockerdocs. (u.d.). What is Docker? Hentet fra https://docs.docker.com/get-started/docker-overview/

Microsoft Learn. (2023, Juli 3). Common web application architectures . Hentet fra https://learn.microsoft.com/en-us/dotnet/architecture/modern-web-apps-azure/common-web-application-architectures

Walther, S. (2022, November 7). Understanding Models, Views, and Controllers (C#) . Hentet fra https://learn.microsoft.com/en-us/aspnet/mvc/overview/older-versions-1/overview/understanding-models-views-and-controllers-cs

MDN. (u.d.). Responsive web design. Hentet fra https://developer.mozilla.org/en-US/docs/Learn_web_development/Core/CSS_layout/Responsive_Design

I denne oppgaven brukte vi ChatGPT-5.6 Luna til å identifisere og rette opp grammatiske feil, forbedre språkstrukturen, finne synonymer, forkorte teksten og hjelp med generering av diagrammet i GitHub. Vi brukte ikke ChatGPT-5.6 Luna til å skrive hele avsnitt, men heller til å forbedre egen tekst, der vi korrekturleste og kvalitetssikret teksten. Vi har brukt ChatGPT i tråd med UiAs retningslinjer for bruk av kunstig intelligens.
