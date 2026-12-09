---
title: Feilsøking av WASM-skript
description: Vanlige byggefeil og kjøretidsfeil i ChilloutVR, med symptomer, årsaker og løsninger.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Denne veiledningen hjelper deg med å kjenne igjen, forstå og rette vanlige feil i WASM-skript for ChilloutVR. Feilene er ordnet etter når de viser seg. Noen oppstår under bygging i Unity eller når CCK publiserer modulen, mens andre viser seg når skriptet kjører i spillet. Veiledningen tar også for seg logikkfeil i håndteringen av tillatelser, serialisering, nettverk og lagring.

[Kompileringsfeil og feilsøking](errors-and-debugging.md) gir en fullstendig oversikt over validatorens feilkoder og forklarer hva som kan utløse C#-kompileringsfeil i ChilloutVR. Der står det også hvor spilloggen ligger, og hvilke linjer du bør lete etter.

## Byggefeil [#build-time]

### Hvorfor blir den første CCK-builden stående på «Installing...»? [#first-cck-build-hangs-at-installing]

Første gang du bygger, kan fremdriftslinjen bli stående på «Installing .NET SDK» eller «Installing WASI SDK» i mer enn noen minutter. Byggeprosessen laster ned .NET SDK, WASI SDK og CCKs WASM-modul til `ChilloutVR/CVRBuildTools/` under mappen for lokale programdata, så det er normalt at det tar litt tid. La nedlastingen fullføres, så bruker byggeprosessen de samme filene neste gang. Hvis nedlastingen faktisk har stoppet, slett de ufullstendige mappene `local-dotnet/` og `wasi-sdk/` og prøv igjen. Da laster `WasmBuildUtility.EnsureDotnetInstalled` ned filene på nytt.

### Hvorfor oppstår `error CS0103` i en underklasse av WasmBehaviour? [#error-cs0103-inside-a-wasmbehaviour-subclass]

Console i Unity viser `The name 'Foo' does not exist in the current context` selv om typen er importert. Når byggeprosessen publiserer WASM-modulen, bruker `Microsoft.NET.Sdk` mellomlagene som følger med CCKs WASM-modul. Unity bruker den fullstendige `UnityEngine`-DLL-en når editoren kompilerer skriptet, så en type som mangler i mellomlagene, for eksempel `UnityEngine.Application`, kan fungere i editoren og likevel gi feil under dotnet publish. Fjern koden som bruker typen, eller bytt til en type med binding. [API-er som ikke er tilgjengelige](api/not-exposed.md) viser hva som mangler.

### Hvorfor melder dotnet publish `error NETSDK1005` («No matching frameworks»)? [#error-netsdk1005-no-matching-frameworks]

Når dotnet publish melder feil om målrammeverket, har byggeprosessen en annen dotnet-versjon enn den `WasmBuildUtility.DotnetVersion` angir (`10.0.100-preview.5.25277.114` i gjeldende CCK). Slett mappen `local-dotnet` i `CVRBuildTools`, slik at byggeprosessen installerer akkurat den versjonen den trenger.

### Hvorfor stopper CCK med `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Rett over unntaket står det én eller flere linjer med `error`, som regel `error CS*`. I selve unntaksteksten står avslutningskoden fra `dotnet publish` og alle utdatalinjene med unntak av advarslene. Disse linjene viser hvor WASM-kompileringen mislyktes. Bla opp til feillinjene i Console i Unity og rett feilene der.

En vanlig årsak er et API uten binding, som beskrevet ovenfor. Feilen kan også oppstå hvis kompilatoren trenger refleksjon for å løse et kall til en generisk metode og `IlcDisableReflection=true` er satt, eller hvis `async void`-metoder returnerer `Task` utenfor virkeområdet til `Update` eller en hendelsesbehandler.

### Hvorfor stopper ILC kompileringen med refleksjonsadvarsler? [#ilc-complains-about-reflection]

Når koden krever refleksjon under kjøring, kan advarslene `IL2026` / `IL3050` / `IL3002` med teksten «Using dynamic code» stoppe kompileringen. Byggeprosessen behandler dem som feil, og csproj-filen som brukes som standard, har innstillingen `<IlcDisableReflection>true</IlcDisableReflection>`. Fjern helst bruken av refleksjon, siden Unity-bindingene nesten aldri trenger den. Du kan også slå på refleksjon med `CCKWasmProjectDescriptor.enableReflection = true`, men da blir modulen betydelig større.

## Kjøretidsfeil i spilloggen [#runtime-errors-visible-in-the-cvr-log]

Når en binding sender et unntak videre til skriptet, skriver verten linjen `<import> threw <Type>, dispatching to the wasm module to handle.` i spilloggen. Der står navnet på vertsimporten som utløste unntaket, for eksempel `Transform_set_position_1`.

### Hvorfor avvises skriving til et eksternt objekt (`WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`)? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Skriptet forsøkte å skrive til et objekt utenfor innholdets eget rotobjekt. Det skjer for eksempel ved skriving til en annen spillers avatar eller fra en prop til et objekt i verdenen. Skriptet kan lese fra eksterne objekter, men skriving krever en referanse til et underordnet objekt i skriptets eget innhold. Hvis målobjektet har tilgangsområdet `None`, tilhører det en prefab-ressurs. Bruk da en instans i scenen.

### Hvorfor krever kallet at klienten eier innholdet (`WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`)? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Et kall som `Prop.Destroy` virker bare på klienten som eier innholdet. For en prop er det klienten til spilleren som satte den ut. Sjekk `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` før kallet, eller send en nettverksmelding til eieren slik at eierens klient kan gjøre kallet.

### Hvorfor kaster alle Unity-kall i et avatarskript unntak? [#every-unity-call-throws-in-an-avatar-script]

Et avatarskript kan virke i CCKs testmodus og i propper, men likevel kaste `WasmAccessDeniedException` med meldingen «this script runs as None» når det kjører på en avatar, selv om det bare leser en verdi som `transform.position`. Klienten gir avatarens rotobjekt `None` som både objektkontekst og eierkontekst, og ingen tilgangsmaske godtar `None` (se [Tillatelser og tilgangskontroll](permissions.md#layer-2-the-script-context)). Dette kan ikke rettes i skriptet i denne spillbuilden. Begrens derfor avatarskriptet til kall uten tilgangskontroll, eller flytt logikken til en prop eller en verden.

### Hvorfor gir kallet verken synlig effekt eller en loggmelding? [#the-script-silently-does-nothing]

Når et kall verken har synlig effekt eller gir en oppføring i loggen, kan du bruke tabellen til å sjekke de vanligste årsakene.

| Årsak | Kontroll |
| --- | --- |
| Et propskript eller avatarskript kaller en funksjon som bare er tilgjengelig i verdener. Proplenkeren mangler funksjonen, så verten bruker en tom stub for importen. | Sjekk [Bindingsoversikten](api/bindings-surface.mdx) og [Arkitektur](architecture.md#what-only-the-world-linker-has). |
| Klienten har ingen binding for funksjonen. | Se etter bindingen for typen i spillet (for eksempel `WasmScripting.Bindings.UnityEngine.TransformLinks`), i kompatibilitetsklassen `WasmScripting.Bindings.Legacy2022.Legacy2022Links` eller i CVRs bindingsklasser (blant annet `PlayerBindings`). |
| Kallet bruker en overlastet variant som mangler binding for propper og avatarer, selv om andre varianter har binding. I gjeldende spillbuild gjelder dette `new Texture2D(...)` og `Graphics.DrawMeshInstanced`. For begge får propper bare den overlastede varianten som kompatibilitetsimportene for Unity 2022 legger til. | Merket for medlemmet i [Typereferansen](api/types/) angir hvilken overlastet variant som virker. |
| CCK-modulen deklarerer API-et (`CVR.CVRClone`), men spillet har ingen binding for det. | Se [API-er som ikke er tilgjengelige](api/not-exposed.md#in-the-module-but-not-callable). |
| Kallet til en stub ga en objektreferanse med håndtaket `0`. Verdien er ikke null, så den passerer nullsjekken, og neste kall kan mislykkes eller treffe et annet objekt. | Sjekk innholdstypen før kallet, slik at du slipper å basere deg på returverdien. |
| Navnet på hendelsesmetoden avviker fra navnet i `UnityEvents` eller `GameEvents`. | Bruk `OnWorldPermissionsChanged` som metodenavn hvis metoden heter `OnPermissionsResult`. |
| Omkoblingen omfattet ikke et vedvarende kall i en UnityEvent. | Kontroller at målet er en underklasse av `WasmBehaviour`, og bygg på nytt. |
| En grensekontroll har justert verdien. For eksempel fjerner `Light.cullingMask` lagene fra 13 til 15, og skyggeavstanden begrenses oppad. | Se [Grenser](limits.md#guards). |

Kontroller at hendelsesnavnene stemmer med enumene `WasmScripting.Enums.UnityEvents` og `GameEvents`, og sjekk kallene mot bindingsoversiktene. Omslutt kode som bare skal kjøre i verdener, med `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Hvorfor vises `TrapException` i spilloggen? [#trapexception-in-the-log]

Enten overskred kallet beregningsbudsjettet, eller så fikk gjesten et WASM-avbrudd på grunn av minnetilgang utenfor grensene, en instruksjon som ikke skal kunne nås, eller et uhåndtert unntak. Ved avbrudd under innlasting eller oppretting av en skriptkomponent merker kjøremiljøet VM-en som krasjet, og da kjører det ingen flere hendelser. Oppstår avbruddet i en senere hendelse, logger kjøremiljøet det og lar VM-en kjøre videre. En budsjettoverskridelse i `Update` gjentar seg derfor for hvert bilde.

Fordel krevende arbeid over flere bilder, unngå lange løkker over spillere eller sceneobjekter, og fang opp forventede unntak i hendelsesbehandlerne. Beregningsbudsjettet for propper og avatarer er på opptil 50 ms per kall og 50 ms per sekund. Verdener har tilsvarende grenser på 200 ms per kall og 200 ms per sekund (se [Grenser](limits.md#compute-budget)).

### Hvorfor gir et tekstur-, shader- eller fysikkall `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

En grensekontroll har avvist argumentene til kallet. Den avviser både teksturer som overskrider 16 384 piksler eller 1 GiB, og teksturer som ikke er initialisert. Den avviser også globale shaderegenskaper uten et av prefiksene `_CCK`, `_AudioTexture` eller `_Udon`, tyngdekraft over 1000 og verdier som ikke er endelige. Bruk verdier innenfor grensene på siden [Grenser](limits.md#guards).

### Hvorfor utløses aldri `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Hvis skriptet ikke reagerer når spilleren endrer en tillatelse i CVR-grensesnittet, kan metoden ha feil navn, være statisk eller ta parametere. Oppslaget bruker `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, så metoden kan være privat, men navnet må stemme nøyaktig med enumen, og hendelsen krever en metode uten parametere. Kontroller at signaturen er nøyaktig `void OnWorldPermissionsChanged()`.

## Uventet skriptatferd etter ny bygging [#runtime-silent-behaviour-changes-after-rebuild]

### Hvorfor går et offentlig felt tilbake til standardverdien etter ny bygging? [#public-field-reset-after-rebuild]

Et felt med `public` kan miste verdien du satte i Inspector i Unity, når CCK bygger innholdet. Hvis feltet går tilbake til standardverdien, har det enten en type som ikke støttes, eller så mangler klassen med feltet `[WasmSerialized]`. Bytt til en type som støttes (se [Serialisering](serialization.md)), eller legg til `[WasmSerialized]` på klassen hvis det er en egendefinert type.

### Hvorfor mister et privat felt verdien hver gang skriptet lastes? [#private-field-resets-on-every-load]

En privat teller eller buffer som skulle beholdt verdien mellom innlastinger, starter på 0 igjen fordi serialiseringen som standard utelater private felt. Merk feltet med `[WasmSerialized]` for å ta det med.

### Hvorfor beholder et offentlig felt verdien når det skulle vært tilbakestilt? [#public-field-unexpectedly-persists]

Offentlige felt serialiseres som standard. Det gjør at for eksempel en verdi for tilstanden i grensesnittet eller en feilsøkingsteller kan beholde verdien når du forventer at den skal tilbakestilles. Merk feltet med `[NonWasmSerialized]` for å utelate det.

## Nettverk [#networking]

### Hvorfor kommer ingen melding frem fra `Networking.SendMessage` selv om kallet ikke gir feil? [#networkingsendmessage-silently-fails]

Hvis ingen andre klienter mottar meldingen du sender med `Networking.SendMessage(...)`, kan meldingsinnholdet være større enn 8113 byte eller meldingskøen ha passert 256 KB. I begge tilfeller returnerer `Networking.WillMessageBeDropped(size)` verdien true. Budsjettet for sendetopper kan også være brukt opp. Bruk `Networking.NetworkCloggedPercentage()` til å sjekke belastningen og send mindre mens verdien er høy. Sjekk også om alle ID-ene i `playerIds` tilhører spillere som har forlatt instansen, eller om listen bare inneholder ID-en til den lokale spilleren. Skal avsenderklienten også motta kringkastingen, må du angi `loopback: true`.

Del meldingsinnholdet i mindre deler, send sjeldnere eller oppdater spillerlisten, alt etter hva som er årsaken. [Nettverk](networking.md) beskriver alle reglene for når meldinger forkastes.

### Hvorfor kjører hendelsesbehandlerne på feil klienter? [#handlers-fire-on-the-wrong-client]

Alle klienter kjører samme skript, så koden avgjør hvilken klient som har styringsrett. Dermed kan kode som er ment for én klient, kjøre på alle eller på ingen. Hvis koden bare kjører når `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` er sant, kjører den ingen steder. I gjeldende spillbuild er `GetInstanceOwner()` en plassholder som ikke returnerer noen faktisk spiller, så vilkåret er usant på alle klienter.

La hver klient velge spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`. Da velger alle den samme spilleren. Avslutt kallet med en gang hvis den valgte spilleren ikke er `LocalPlayer.PlayerObject`, og godta bare tilstandsmeldinger fra spilleren som ble valgt. [Nettverk](networking.md#authority-patterns) viser hjelpefunksjonen og hvordan skriptet håndterer spillere som blir med i eller forlater instansen. Bruk vilkåret `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` i en prop, slik at spilleren som satte den ut, får styringsrett.

## Fillagring [#file-storage]

### Hvorfor gir `FileStorage`-kall enten et unntak eller ingen effekt? [#filestorage-calls-throw-or-do-nothing]

Propper og avatarer har bare tomme stubber for disse funksjonene, så kallene har ingen virkning og kaster ingen unntak. I en verden kaster funksjonene derimot et unntak med meldingen «File Storage API is currently not permitted.» inntil spilleren godkjenner `FileStorageApiAllowed`.

Hvis et avatar- eller propskript trenger fillagring, flytt lagringen til et verdensskript som avgjør hvilken klient som skal lagre. Kall `WorldPermissions.Request(...)` én gang i `Start` i verdensskriptet, og gjør bare `FileStorage`-kall når `CurrentPermissions.FileStorageApiAllowed` er sann.

### Hvorfor gir det første lagringsforsøket `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Selv om spilleren har godkjent fillagring, kaster et skrivekall `ArgumentNullException` hvis filen ennå ikke finnes. Det samme gjelder `ReadFile`, `GetFileSize` og `DeleteFile` når filnavnet ikke finnes. I gjeldende spillbuild gir et oppslag på et slikt filnavn tomt resultat hvis spilleren ikke også har godkjent `FileStorageReadRawFiles`. Be derfor om `FileStorageReadRawFiles = true` sammen med `FileStorageApiAllowed`, og sjekk `FileExists` før du leser filen.

I CCKs testmodus i Unity går det samme kallet gjennom, fordi CCK 4.0.3-Preview.2-WASM har nyere lagringskode enn gjeldende spillbuild. [Fillagring](file-storage.md#differences-in-the-current-game-build) beskriver alle forskjellene.

### Hvorfor avvises skriving når verdenen nærmer seg lagringskvoten? [#quota-exceeded]

Skrivingen mislykkes hvis skrivingen ville fått den samlede størrelsen på verdenens `LocalStorage`-mappe til å overskride `FileStorageStorageLimit`, eller hvis det allerede ligger 1000 filer der. Slett filer før du skriver, eller be om en høyere lagringskvote ved å kalle `WorldPermissions.Request` på nytt med en høyere verdi for `FileStorageStorageLimit`.

## Omkobling av Unity-hendelser [#unityevent-rewiring]

### Hvorfor når et vedvarende kall ikke frem til skriptet? [#persistent-call-doesnt-reach-the-script]

Knappen i Unity utløser hendelsen, men metoden i WASM kjører ikke. Tabellen viser de vanligste årsakene.

| Årsak | Løsning |
| --- | --- |
| Målet for det vedvarende kallet har fortsatt typen `WasmBehaviour`. Sjekk målet i Inspector etter bygging. Der skal `WasmRuntimeBehaviour` stå som måltype. | Bygg innholdet på nytt med CCK, slik at byggeprosessen kobler om kallet på nytt. |
| Skriptmetoden er ikke `public`, slik omkoblingen forutsetter. | Gjør metoden offentlig. |
| Metoden har flere parametere, men omkoblingen støtter bare metoder med høyst én parameter. | Pakk argumentene i en struktur, og overfør den som ett argument i form av en streng eller en bytesekvens. |

## Opplysninger ved feilrapportering [#asking-for-help]

Oppgi versjonene av CCK og Unity og hvilke valg du brukte i `CCKWasmProjectDescriptor` når du melder fra om et problem. Ta med den nøyaktige feillinjen fra Console i Unity hvis feilen oppsto under bygging, eller fra `Player.log` hvis den oppsto under kjøring. [Kompileringsfeil og feilsøking](errors-and-debugging.md#where-the-log-is) viser hvor spilloggen ligger. Legg gjerne ved et så kort skript som mulig som gjenskaper feilen, helst som en diff mot ett av [eksemplene](/wasm/examples/).

## Relatert dokumentasjon [#related]

[Tillatelser og tilgangskontroll](permissions.md) forklarer hvordan lenkerne er delt opp, og hvordan de kontrollerer tilgang. [Verdenstillatelser](world-permissions.md) beskriver hvordan skriptet ber om tillatelser og hvordan spilleren godkjenner dem. Du finner en gjennomgang av hvordan byggeprosessen kobler om vedvarende kall, i [Omkobling av Unity-hendelser](unity-events-rewiring.md).
