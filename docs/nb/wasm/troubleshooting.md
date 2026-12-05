---
title: Feilsøking
description: Slik kjenner du igjen og retter de vanligste byggefeilene og kjøretidsfeilene i WASM-skript for ChilloutVR.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Når et WASM-skript i ChilloutVR svikter, kan du bruke symptomene her til å finne årsaken og rette feilen. Noen feil viser seg når du bygger i Unity og CCK publiserer modulen, andre når skriptet kjører i spillet. Du finner også logikkfeil knyttet til tillatelser, serialisering, nettverk og lagring.

I [Kompileringsfeil og feilsøking](errors-and-debugging.md) finner du alle validatorens feilkoder, årsakene til C#-kompileringsfeil i ChilloutVR, og hvor du finner spilloggen og hvilke linjer du skal se etter.

## Under bygging

### Det første CCK-bygget blir stående på «Installing...»

Fremdriftslinjen blir stående på «Installing .NET SDK» eller «Installing WASI SDK» i mer enn noen minutter første gang du bygger. Da lastes .NET SDK, WASI SDK og CCKs WASM-modul ned til `ChilloutVR/CVRBuildTools/` i mappen for lokale programdata, så litt ventetid er normalt. La nedlastingen bli ferdig første gang. Senere bygg bruker filene som allerede er lastet ned. Hvis nedlastingen har stoppet opp, slett de ufullstendige mappene `local-dotnet/` og `wasi-sdk/` og prøv igjen. Da laster `WasmBuildUtility.EnsureDotnetInstalled` dem ned på nytt.

### `error CS0103` i en underklasse av WasmBehaviour

Console i Unity viser `The name 'Foo' does not exist in the current context` for en type du har importert. Ved publisering av WASM-modulen bruker `Microsoft.NET.Sdk` mellomlagene fra CCKs WASM-modul. Kompileringen i Unity bruker den fullstendige `UnityEngine`-DLL-en. Derfor kan en type som `UnityEngine.Application` fungere i Unity og likevel gi feil når dotnet publish kjøres. Fjern bruken av typen eller velg en type som har en binding. [API-er som ikke er tilgjengelige](api/not-exposed.md) viser hva som mangler.

### `error NETSDK1005`: No matching frameworks

Hvis dotnet publish melder feil om målrammeverket, avviker den installerte dotnet-versjonen fra den som er fastsatt i `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` i gjeldende CCK). Slett mappen `local-dotnet` i `CVRBuildTools` og la byggeprosessen installere den riktige versjonen på nytt.

### `WasmCompilationException: Failed To Compile Wasm`

CCK-bygget stopper med dette unntaket, og rett over står det én eller flere linjer med `error`, som regel `error CS*`. Unntaksteksten oppgir også avslutningskoden fra `dotnet publish` og gjentar alle utdatalinjene unntatt advarslene. Skriptet har kompileringsfeil på WASM-siden. Bla opp til feillinjene i Console i Unity og rett dem. Vanlige årsaker er et API uten binding (se over), en generisk metode kompilatoren ikke kan løse uten refleksjon når `IlcDisableReflection=true`, og `async void`-metoder som returnerer `Task` utenfor virkeområdet til `Update` eller en hendelsesbehandler.

### ILC klager på refleksjon

Advarslene `IL2026` / `IL3050` / `IL3002` om «Using dynamic code» behandles som feil. Noe i koden din trenger refleksjon under kjøring, og csproj-filen som brukes som standard har `<IlcDisableReflection>true</IlcDisableReflection>`. Fjern helst refleksjonen, siden Unity-bindingene nesten aldri trenger den. Du kan også sette `CCKWasmProjectDescriptor.enableReflection = true`, men da blir modulen betydelig større.

## Under kjøring: feil som vises i CVR-loggen

Verten logger hvert unntak en binding sender videre til skriptet ditt, med linjen `<import> threw <Type>, dispatching to the wasm module to handle.`. Der ser du navnet på vertsimporten, for eksempel `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Du prøvde å skrive til et objekt utenfor din egen innholdsrot, for eksempel en annen spillers avatar eller et verdensobjekt fra en rekvisitt. Du kan lese fra eksterne objekter, men for å skrive trenger du en referanse til et underobjekt av din egen innholdsrot. Hvis tilgangsområdet til målobjektet er `None`, er objektet en del av en prefab-ressurs. Bruk en instans i scenen.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

Kallet virker bare på klienten som eier innholdet. For en rekvisitt er det klienten til spilleren som satte den ut. `Prop.Destroy` er et eksempel. Sjekk `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` før du kaller metoden, eller send en nettverksmelding til eieren og la den klienten gjøre kallet.

### Alle Unity-kall i et avatarskript kaster unntak

Et avatarskript kaster `WasmAccessDeniedException` med meldingen «this script runs as None», selv når det bare leser verdier som `transform.position`. Det samme skriptet virker i CCKs testmodus og i rekvisitter. Klienten gir avatarroten `None` som både objektkontekst og eierkontekst, og ingen tilgangsmaske godtar `None` (se [Tillatelser og tilgangskontroll](permissions.md#layer-2-the-script-context)). I dette spillbygget kan du ikke rette det fra skriptet. Bruk bare kall uten tilgangskontroll i avatarskriptet, eller flytt logikken til en rekvisitt eller verden.

### Skriptet gjør ingenting og skriver ingen feilmelding

Et kall har ingen virkning, og loggen viser ingenting. Dette er de vanligste årsakene.

| Årsak | Hva du kan sjekke |
| --- | --- |
| Du kaller en funksjon som bare finnes for verdener, fra en rekvisitt eller avatar. Rekvisittlenkeren mangler funksjonen, så importen er fylt ut med en tom stub. | Se [Bindingsoversikt](api/bindings-surface.mdx) og [Arkitektur](architecture.md#what-only-the-world-linker-has). |
| Funksjonen har ingen binding i denne klienten. | Se etter bindingskoden for typen i spillet (for eksempel `WasmScripting.Bindings.UnityEngine.TransformLinks`) eller i CVRs bindingsklasser (`PlayerBindings` og de andre). |
| Bare enkelte overlastinger har bindinger for rekvisitter og avatarer, og du kalte en annen (ingen medlemmer har dette skillet i gjeldende spillbygg, så det gjelder bare hvis det innføres i et senere bygg). | Merket for medlemmet i [Typereferansen](api/types/) viser hvilken overlasting som virker. |
| CCK-modulen deklarerer API-et, men spillet har ingen binding for det (`CVR.CVRClone`). | Se [API-er som ikke er tilgjengelige](api/not-exposed.md#in-the-module-but-not-callable). |
| Et kall til en stub returnerte et objekt. Stubben returnerer håndtaket `0`, som ikke er null. Nullsjekken slipper derfor verdien gjennom, og neste kall på objektet feiler eller treffer et annet objekt. | Sjekk innholdstypen før kallet, så slipper du å basere deg på returverdien. |
| Navnet på en hendelsesmetode stemmer ikke nøyaktig med navnet i `UnityEvents` eller `GameEvents`. | Bruk `OnWorldPermissionsChanged` der du har skrevet `OnPermissionsResult`. |
| Et vedvarende kall fra en UnityEvent ble ikke koblet om. | Sjekk at målet er en underklasse av `WasmBehaviour` og bygg på nytt. |
| En grensekontroll begrenset verdien. For eksempel fjerner `Light.cullingMask` lag 13 til 15, og skyggeavstanden har en øvre grense. | Se [Grenser](limits.md#guards). |

Sammenlign navnene på hendelsene dine med enumene `WasmScripting.Enums.UnityEvents` og `GameEvents`, og sjekk kallene mot bindingsoversiktene. Legg kode som bare skal kjøre i verdener, innenfor `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` i loggen

Kallet overskred beregningsbudsjettet, eller gjesten fikk et WASM-avbrudd (minnetilgang utenfor grensene, kjøring av en utilgjengelig instruksjon eller et uhåndtert unntak i gjesten). Tidspunktet avgjør hva som skjer videre. Ved avbrudd under innlasting eller oppretting av en skriptkomponent merkes VM-en som krasjet, og ingen flere hendelser kjøres. Ved avbrudd i en senere hendelse fortsetter VM-en å kjøre og skriver avbruddet i loggen. En overskridelse i `Update` gjentar seg derfor for hvert bilde.

Fordel tungt arbeid over flere bilder, unngå lange løkker over spillere eller sceneobjekter, og fang opp forventede unntak i hendelsesbehandlerne. Rekvisitter og avatarer har maksimalt 50 ms per kall og 50 ms beregningstid per sekund. For verdener er grensene 200 ms per kall og 200 ms per sekund (se [Grenser](limits.md#compute-budget)).

### `InvalidOperationException` fra et tekstur-, shader- eller fysikkall

En grensekontroll avviste argumentene. Grensekontrollene avviser teksturer over 16384 piksler eller 1 GiB, uinitialiserte teksturer, globale shaderegenskaper uten prefiksene `_CCK`, `_AudioTexture` eller `_Udon`, tyngdekraft over 1000 og verdier som ikke er endelige. Hold deg innenfor verdiene på siden [Grenser](limits.md#guards).

### `OnWorldPermissionsChanged` utløses aldri

Spilleren endrer en tillatelse i CVR-grensesnittet, men skriptet ditt reagerer ikke. Enten avviker metodenavnet fra navnet i enumen, eller så er metoden statisk eller tar parametere. Metoden kan være privat fordi oppslaget bruker `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`. Hendelsen krever en metode uten parametere. Sjekk at signaturen er nøyaktig `void OnWorldPermissionsChanged()`.

## Under kjøring: skriptet oppfører seg annerledes etter et nytt bygg

### Et offentlig felt tilbakestilles etter et nytt bygg

En verdi du satte i Inspector i Unity, går tilbake til standardverdien etter et CCK-bygg. Feltet er `public`, men typen støttes ikke, eller klassen feltet ligger i, mangler `[WasmSerialized]`. Bytt til en type som støttes (se [Serialisering](serialization.md)), eller legg til `[WasmSerialized]` på klassen hvis det er en egendefinert type.

### Et privat felt tilbakestilles hver gang skriptet lastes

En privat teller eller buffer som skulle beholdt verdien når skriptet lastes på nytt, starter på 0 igjen. Private felt utelates som standard ved serialisering. Legg til `[WasmSerialized]` på feltet.

### Et offentlig felt beholder verdien uventet

En verdi for grensesnittets tilstand eller en feilsøkingsteller nekter å tilbakestilles. Offentlige felt serialiseres som standard. Legg til `[NonWasmSerialized]` på feltet.

## Nettverk

### `Networking.SendMessage` feiler uten å melde fra

Du kaller `Networking.SendMessage(...)`, men ingen andre klienter får meldingen. Meldingsinnholdet kan være større enn 8113 byte, eller meldingskøen kan ha passert 256 KB. I begge tilfeller returnerer `Networking.WillMessageBeDropped(size)` true. Budsjettet for sendetopper kan også være brukt opp. Sjekk `Networking.NetworkCloggedPercentage()` og send sjeldnere mens verdien er høy. ID-ene i `playerIds` kan alle tilhøre spillere som har forlatt instansen, eller peke bare på deg selv. Hvis du forventer å motta din egen kringkastede melding, trenger du `loopback: true`.

Del opp meldingsinnholdet, send sjeldnere eller oppdater spillerlisten, avhengig av årsaken. I [Nettverk](networking.md) finner du alle reglene for når meldinger forkastes.

### Hendelsesbehandlerne kjører på feil klient

Logikk du vil kjøre på én klient, kjører på alle eller på ingen. Alle klientene kjører det samme skriptet, og koden din avgjør hvem som har autoritet. Med vilkåret `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` kjører logikken aldri. I gjeldende spillbygg er `GetInstanceOwner()` en plassholder som ikke returnerer noen faktisk spiller, så sammenligningen er usann på alle klienter.

Velg spilleren med autoritet i skriptet. La hver klient finne spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Alle får samme svar. Avslutt tidlig med mindre den spilleren er `LocalPlayer.PlayerObject`. På mottakersiden godtar du bare tilstand fra den spilleren. [Nettverk](networking.md#authority-patterns) viser hjelpefunksjonen og hvordan du håndterer spillere som kommer og går. I en rekvisitt bruker du vilkåret `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` for å gi spilleren som satte den ut, autoritet.

## Fillagring

### `FileStorage`-kall kaster unntak eller gjør ingenting

I en rekvisitt eller avatar er funksjonene tomme stubber som ikke kaster unntak. I en verden kaster de unntak med meldingen «File Storage API is currently not permitted.» frem til brukeren godkjenner `FileStorageApiAllowed`.

Hvis du har fillagring i et avatar- eller rekvisittskript, flytt den til et verdensskript og la det avgjøre hvilken klient som lagrer. I et verdensskript kaller du `WorldPermissions.Request(...)` én gang i `Start` og kjører bare `FileStorage`-kall hvis `CurrentPermissions.FileStorageApiAllowed` er sann.

### Første lagring kaster `ArgumentNullException`

Brukeren har gitt tillatelse til fillagring, men forsøk på å skrive en fil som ennå ikke finnes, kaster `ArgumentNullException`. Det samme gjør `ReadFile`, `GetFileSize` og `DeleteFile` hvis det ikke finnes en fil med navnet. I gjeldende spillbygg gir oppslag på et slikt navn tomt resultat med mindre `FileStorageReadRawFiles` også er godkjent. Be om `FileStorageReadRawFiles = true` sammen med `FileStorageApiAllowed`, og sjekk `FileExists` før du leser. Problemet dukker ikke opp i CCKs testmodus i Unity, fordi CCK 4.0.3-Preview.2-WASM har nyere lagringskode enn spillbygget. [Fillagring](file-storage.md#differences-in-the-current-game-build) beskriver alle forskjellene.

### Lagringskvoten er overskredet

Skriving begynner å feile når verdenen nærmer seg lagringskvoten. En ny skriving ville ført til at det samlede antallet byte i verdenens `LocalStorage`-mappe overskred `FileStorageStorageLimit`, eller det er allerede 1000 filer der. Slett filer før du skriver, eller be om en høyere kvote ved å kalle `WorldPermissions.Request` på nytt med en større verdi for `FileStorageStorageLimit`.

## Omkobling av Unity-hendelser

### Et vedvarende kall når ikke skriptet

Knappen i Unity utløser hendelsen, men metoden kjører ikke i WASM. Dette er de vanligste årsakene.

| Årsak | Løsning |
| --- | --- |
| Målet for det vedvarende kallet har fortsatt typen `WasmBehaviour`. Etter bygging skal det stå `WasmRuntimeBehaviour` på målet i Inspector. | Bygg på nytt med CCK for å kjøre omkoblingen igjen. |
| Metoden i skriptet mangler `public`. Omkoblingen forutsetter offentlige metoder. | Gjør metoden offentlig. |
| Metoden har flere parametere. Omkoblingen støtter bare metoder med ett argument (eller uten argumenter). | Pakk flere argumenter i en struktur og send den som ett argument med en streng eller en bytesekvens. |

## Be om hjelp

Når du melder fra om et problem, oppgi versjonene av CCK og Unity, hvilke valg du satte i `CCKWasmProjectDescriptor`, og den nøyaktige feillinjen fra Console i Unity ved byggefeil eller fra `Player.log` ved kjøretidsfeil. I [Kompileringsfeil og feilsøking](errors-and-debugging.md#where-the-log-is) ser du hvor loggen ligger. Legg gjerne ved et minimalt skript som gjenskaper feilen, helst som en diff mot ett av [eksemplene](/wasm/examples/).

## Se også

[Tillatelser og tilgangskontroll](permissions.md) forklarer hva som skiller lenkerne og hvordan tilgangen sjekkes. [Verdenstillatelser](world-permissions.md) viser hvordan du ber om tillatelser og hvordan spilleren godkjenner dem. [Omkobling av Unity-hendelser](unity-events-rewiring.md) viser hvordan vedvarende kall kobles om.
