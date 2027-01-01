---
title: Feilsøking
description: "Når et skript ikke virker: de vanligste byggefeilene og kjøretidsfeilene i WASM-skript for ChilloutVR, med symptomer og løsninger."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Her finner du vanlige feil som oppstår når du skriver WASM-skript for ChilloutVR, med symptomer, årsaker og løsninger. Feilene er ordnet etter når og hvor de viser seg, fra bygging i Unity til kjøring i spillet med eller uten feilmeldinger i loggen, samt problemer med tillatelser, lagring, nettverk og UnityEvents.

[Kompileringsfeil og feilsøking](errors-and-debugging.md) gir en oversikt over alle validatorens ID-er og årsakene til C#-kompileringsfeil i ChilloutVR. Der står det også hvor spilloggen ligger, og hvilke linjer du bør søke etter.

## Byggefeil [#build-time]

### Hvorfor blir den første CCK-builden stående på «Installing...»? [#first-cck-build-hangs-at-installing]

Ved første bygging blir fremdriftslinjen stående på «Installing .NET SDK» eller «Installing WASI SDK» i mer enn noen minutter. Det tar tid fordi byggeprosessen laster ned .NET SDK, WASI SDK og CCKs WASM-modul til `ChilloutVR/CVRBuildTools/` under mappen for lokale programdata. La prosessen fullføre, så bruker den de nedlastede filene ved senere bygging. Hvis nedlastingen faktisk har stoppet, slett den ufullstendige mappen `local-dotnet` eller `wasi-sdk` og bygg på nytt. Da lastes filene ned igjen.

### Hvorfor får en importert type feilen `error CS0103`? [#error-cs0103-for-a-type-that-is-clearly-imported]

Console i Unity viser `The name 'Foo' does not exist in the current context`, selv om Unitys egen kompilering gikk gjennom. CCK kompilerer skriptene på nytt mot CCKs WASM-modul, som bare inneholder de delene av Unity skriptene kan bruke. Andre typer, for eksempel `UnityEngine.Application`, gir derfor kompileringsfeil. Fjern bruken av typen eller bytt til et tilgjengelig alternativ. [API-er som ikke er tilgjengelige](api/not-exposed.md) viser hva som mangler.

### Hvorfor vises `error CS0104`: 'Object' is an ambiguous reference? [#error-cs0104-object-is-an-ambiguous-reference]

CCK legger til `using System;` og noen andre navnerom i hvert skript under kompileringen, slik at `Object` alene kan bety både `System.Object` og `UnityEngine.Object`. Skriv hele typenavnet `UnityEngine.Object`.

### Hvorfor vises `error NETSDK1005`: No matching frameworks? [#error-netsdk1005-no-matching-frameworks]

Den installerte versjonen av .NET SDK avviker fra den faste versjonen CCK bruker (`10.0.100-preview.5.25277.114` i gjeldende CCK). Slett mappen `local-dotnet` i `CVRBuildTools`, slik at byggeprosessen installerer riktig versjon på nytt.

### Hvorfor stopper byggingen med `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Når CCK avbryter byggingen med dette unntaket, står det én eller flere linjer med `error` rett over det, vanligvis `error CS`. Unntaksteksten inneholder også avslutningskoden fra `dotnet publish` og gjentar alle utdatalinjene med unntak av advarslene. Bla opp til feillinjene i Console i Unity og rett feilene der. Vanlige årsaker er bruk av et medlem som ikke er tilgjengelig for skript, kode som krever refleksjon når refleksjon er slått av (standardinnstillingen), eller at `partial` mangler på en `WasmBehaviour` (`CS0260`).

### Hvorfor vises advarsler eller feil om refleksjon? [#reflection-warnings-or-errors]

Du får `IL2026`, `IL3050` eller `IL3002` om refleksjon eller «Using dynamic code». Noe i koden krever refleksjon under kjøring, noe byggeprosessen som standard slår av. Fjern helst bruken av refleksjon, siden skriptene nesten aldri trenger den. Du kan også slå på `enableReflection` på `CCKWasmProjectDescriptor`, men da blir modulen betydelig større.

## Kjøretidsfeil med feilmelding i loggen [#runtime-an-error-in-the-log]

Når spillet avviser et kall, viser loggen hvilket kall det gjelder og typen unntak. Skriptet mottar unntaket med samme melding (se [Unntak i skriptet](errors-and-debugging.md#exceptions-in-your-script)).

### Hvorfor kjører ikke en `catch` for en bestemt unntakstype, eller hvorfor kan den ikke kompileres? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

I en Release-build (som standard ved Build & Test og opplasting) mottar skriptet alle unntak spillet kaster som `WasmScripting.WasmRemoteException`, uansett hvilken type som står i loggen. I en Debug-build (testmodus i CCK, eller Enable Debugging på `CCKWasmProjectDescriptor`) pakkes alle unntak inn før de når `catch`. Det hjelper heller ikke å angi de konkrete typene. `WasmRemoteException` mangler i CCK-kopien som Unity kompilerer skriptene mot, og `catch (WasmAccessDeniedException)` gir feilen `CS0246` under bygging med CCK. Fang opp `Exception` og les `e.GetBaseException().Message` (se [Unntak i skriptet](errors-and-debugging.md#exceptions-in-your-script)).

### Hvorfor vises `requires Self scope, the target object is ExternalContent.`? [#requires-self-scope-the-target-object-is-externalcontent]

Skriptet forsøker å skrive til et objekt utenfor sitt eget innhold, for eksempel en annen spillers avatar eller et objekt i verdenen fra en prop. Skriptet kan lese fra annet innhold, men skriving krever et objekt i skriptets egen verden, prop eller avatar. Hvis målobjektet rapporteres som `None`, er det en prefab-ressurs. Bruk i så fall en instans i scenen.

### Hvorfor vises `requires Self owner context, this script runs as Other.`? [#requires-self-owner-context-this-script-runs-as-other]

Kallet virker bare på klienten som eier innholdet, det vil si klienten til spilleren som satte ut proppen hvis det gjelder en prop. `Prop.Destroy` er et eksempel. Sjekk `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` før kallet, eller send en nettverksmelding til spilleren som satte ut proppen, og la den spillerens klient gjøre kallet.

### Hvorfor kaster alle Unity-kall i et avatarskript unntak? [#every-unity-call-throws-in-an-avatar-script]

Et avatarskript kaster unntak med meldingen «this script runs as None», selv ved lesing av verdier som `transform.position`, mens samme skript virker i CCKs testmodus og i propper. I gjeldende spillbuild har avatarskript ingen eier, slik at alle kall som kontrollerer skriptets tilgang, avvises. Dette kan ikke rettes i skriptet (se [Tillatelser og tilgangskontroll](permissions.md#avatar-scripts)). Begrens avatarlogikken til kall som virker der (CVRs lesemetoder, `Networking`, `Debug.Log`), eller flytt den til en prop eller en verden.

### Hvorfor vises `TrapException` i loggen? [#trapexception-in-the-log]

Spillet har stoppet et kall fordi det overskred beregningsbudsjettet eller skriptet traff en fatal feil. Hvis spillet stopper kallet mens det oppretter innholdets skriptkomponenter, merker det skriptene som krasjet, og ingen av dem kjører videre. Hvis budsjettet overskrides midt i koden under en senere hendelse, får det samme endelige utfall. Spillet fortsetter å gjøre kall, men alle senere kall til skriptene i innholdet mislykkes umiddelbart. Loggen viser da en `TrapException` for hvert bilde, og ingen av skriptene kjører før innholdet lastes inn på nytt. Et unntak som forplanter seg ut av `OnWorldPermissionsChanged`, gir også en `TrapException` i loggen, men i dette tilfellet fortsetter skriptene å kjøre.

Fordel krevende arbeid over flere bilder og unngå lange løkker over spillere eller sceneobjekter. Propper og avatarer har et beregningsbudsjett på høyst 50 ms per kall og omtrent 50 ms per sekund, mens verdener har 200 ms per kall og omtrent 200 ms per sekund (se [Grenser](limits.md#compute-budget)).

### Hvorfor gir et tekstur-, shader- eller fysikkall et unntak? [#an-exception-from-a-texture-shader-or-physics-call]

En grensekontroll har avvist argumentene til kallet. Grensekontrollene avviser teksturer på over 16384 piksler per side eller 1 GiB, teksturer som ikke er initialisert, globale shaderegenskaper uten et av prefiksene `_CCK`, `_AudioTexture` eller `_Udon`, tyngdekraft over 1000 og verdier som ikke er endelige tall. Hold verdiene innenfor grensene på siden [Grenser](limits.md#guards).

### Hvorfor stopper en feil i ett skript `Update` i de andre skriptene? [#one-scripts-error-stops-other-scripts-update]

Alle aktiverte skriptkomponenter i samme innhold mottar `Update` (og de andre hendelsene per bilde) i én gjennomgang, etter hverandre i en rekkefølge du ikke kan styre (`[DefaultExecutionOrder]` har ingen virkning, se [Kjørerekkefølge](events.md#execution-order)). Et unntak som forplanter seg ut av `Update` i én skriptkomponent, avslutter gjennomgangen for det aktuelle bildet. Dermed hopper spillet også over `Update` for skriptkomponentene som ennå ikke har fått sin tur, og unntaket vises i loggen for hvert bilde. Rett feilen eller fang opp unntaket i den aktuelle `Update`-metoden.

## Kjøretidsfeil uten feilmelding i loggen [#runtime-nothing-in-the-log]

### Hvorfor gjør skriptet tilsynelatende ingenting? [#the-script-silently-does-nothing]

Et kall har ingen synlig virkning, og loggen viser ingenting. Dette er de vanligste årsakene.

| Årsak | Kontroll |
| --- | --- |
| Kallet virker bare i verdener, og skriptet ligger i en prop eller avatar, der kallet kompileres, men ikke har noen virkning. | Medlemmets merke på siden i [Typereferansen](api/types/) eller [Bindingsoversikten](api/bindings-surface.mdx). |
| CCK-modulen inneholder API-et, men spillet utfører ingenting ved kall til det (`CVR.CVRClone`). | [API-er som ikke er tilgjengelige](api/not-exposed.md#in-the-module-but-not-callable). |
| Et kall som bare virker i verdener, returnerte et objekt. Objektet er ikke `null`, så det passerer nullsjekken, og neste kall på det mislykkes eller påvirker et annet objekt. | Sjekk innholdstypen før kallet, uten å basere deg på returverdien etterpå. |
| Navnet på en hendelsesmetode er feilstavet, slik at spillet aldri kaller den. | Sammenlign med [Hendelser](events.md). Tillatelseshendelsen heter `OnWorldPermissionsChanged`. CCKs egne kodekommentarer nevner fortsatt et eldre navn, `OnPermissionsResult`, som aldri kalles. |
| Målmetoden til en UnityEvent mangler `[ExternallyVisible]`. | Se [Hvorfor når UnityEvent-kall ikke frem til skriptet?](#unityevent-calls-do-not-reach-the-script). |
| En grensekontroll har justert verdien. For eksempel fjerner `Light.cullingMask` lagene fra 13 til 15, og skyggeavstanden begrenses. | [Grenser](limits.md#guards). |
| Koden kjører på en kopi der eierkontrollen avslutter kallet tidlig. | Logg `WasmUtils.GetOwnerContext()` på hver klient. |

Omslutt kode som bare skal kjøre i verdener, med `#if CVR_SCRIPTING_CONTEXT_WORLD`, slik at en build for en prop eller avatar utelater koden og dermed unngår kall uten virkning.

### Hvorfor slutter en prop å svare når spilleren som satte den ut, forlater instansen? [#a-prop-stops-responding-after-its-spawner-leaves]

Eieren av en prop fastsettes når hver kopi lastes inn. Hvis proppen fortsatt finnes etter at spilleren som satte den ut, har forlatt instansen, kjører alle gjenværende kopier som `Other`. Kode som krever `Self`, kjører dermed ingen steder, og `Prop.GetCurrentProp().GetSpawner()` regnes som lik `null` ved sammenligning. Håndter `OnPlayerLeft` for spilleren som satte ut proppen, og frys proppen som vist på siden [Propskripting](prop-scripting.md#when-the-spawner-leaves).

## Serialisering etter ny bygging [#serialization-after-a-rebuild]

### Hvorfor tilbakestilles et offentlig felt etter ny bygging? [#public-field-reset-after-rebuild]

En verdi du angir i Inspector i Unity, går tilbake til standardverdien etter bygging med CCK. Feltet er `public`, men har enten en type som ikke støttes, eller det er en egendefinert klasse eller struktur med et felt som ikke støttes. Ett privat felt uten `[SerializeField]`, én automatisk implementert egenskap eller ett felt med en type som ikke støttes, er nok til at hele typen utelates. Bytt til en type som støttes, merk den egendefinerte typen med `[Serializable]` og `partial`, og rett feltene i den (se [Serialisering](serialization.md#your-own-classes-and-structs)).

### Hvorfor mister et privat felt verdien fra Inspector? [#private-field-loses-its-inspector-value]

Et privat felt starter med standardverdien i spillet, selv om du har angitt en annen verdi i Inspector. Bruk `[SerializeField]`, som i Unity. Da vises feltet i Inspector, og verdien blir med i builden. `[WasmSerialized]` alene gjør ikke feltet synlig i Inspector, men tar med verdien feltet har i editoren når du bygger. Ingen av attributtene lagrer verdier som skriptet endrer under kjøring. Feltet går tilbake til verdien fra builden hver gang innholdet lastes inn. Bruk derfor [Fillagring](file-storage.md) for data som skal bevares til neste besøk.

### Hvorfor beholder et offentlig felt en verdi uventet? [#public-field-unexpectedly-keeps-a-value]

Et offentlig felt som du har tenkt å bruke til tilstand under kjøring, kan beholde verdien fra editoren fordi offentlige felt serialiseres som standard. Merk feltet med `[NonWasmSerialized]`.

## Verdenstillatelser [#world-permissions]

### Hvorfor vises aldri dialogboksen for tillatelser? [#the-permission-prompt-never-appears]

Spillet viser dialogboksen høyst én gang per innlasting av verdenen, og lar den være lukket hvis forespørselen samsvarer med det spilleren allerede har lagret for denne verdenen. Sjekk følgende i denne rekkefølgen.

1. Kontroller at skriptet er et verdensskript. I en prop eller avatar har `WorldPermissions.Request` ingen virkning.
2. Sjekk at forespørselen gjøres i `Start` eller senere. Spillet kan forkaste en forespørsel fra `Awake` eller fra `OnWorldPermissionsChanged`-kallet verdenen mottar under innlasting.
3. Kontroller at ingen andre forespørsler er gjort tidligere under samme besøk. Bare den første forespørselen som åpner dialogboksen, teller.
4. Sjekk at spilleren ikke allerede har gitt et svar som samsvarer nøyaktig med forespørselen. Slett `WasmPermissions.json` i verdenens datamappe for å teste dialogboksen på nytt (se [Verdenstillatelser](world-permissions.md#testing) for plasseringen).
5. Sjekk at `Request` ikke kastet et unntak. Et domene i `HttpAllowedDomains` som ikke begynner med `https://`, gir unntaket `only https protocol is allowed in http api`.

### Hvorfor vises dialogboksen ved hvert besøk? [#the-prompt-appears-on-every-visit]

Spillerens lagrede svar avviker fra forespørselen, så spillet spør på nytt ved hvert besøk. Enten har spilleren slått av noe, eller så tilsvarer ikke `FileStorageStorageLimit` et av trinnene på glidebryteren, slik at den lagrede verdien aldri kan samsvare med forespørselen. Be om en verdi som tilsvarer et trinn, for eksempel 64 KB, 1 MB eller 4 MB. Se [Verdenstillatelser](world-permissions.md#asking) hvis du bare vil spørre én gang.

### Hvorfor utløses aldri `OnWorldPermissionsChanged`? [#onworldpermissionschanged-never-fires]

Enten er metodenavnet feilstavet (det heter `OnWorldPermissionsChanged`), eller så ligger skriptet i en prop eller i en annen spillers kopi av en avatar, der metoden ikke kjører (avatarkopien på klienten til spilleren som bruker avataren, mottar hendelsen fra verdenen, se [Verdenstillatelser](world-permissions.md#props-and-avatars)). Den kjører heller ikke når spilleren trykker på Ignore i dialogboksen. Både `void OnWorldPermissionsChanged()` og `void OnWorldPermissionsChanged(WorldPermissions granted)` virker, uansett om metoden er privat eller offentlig, og metoden kjører én gang under innlasting av verdenen selv om ingen tillatelser er etterspurt. Bruk en metode uten parametere eller med nøyaktig én parameter av typen `WorldPermissions`. Med en annen parametertype lykkes byggingen fortsatt, men kallet mislykkes med en ugyldig typekonvertering hver gang hendelsen kommer.

### Hvorfor returnerer `Player.GetUserId()` verdien `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Spilleren har ikke tillatt User Identity for verdenen, eller skriptet leser verdien i `OnWorldPermissionsChanged`-kallet rett etter at spilleren har trykket på Apply. Da returnerer metoden fortsatt verdien fra det forrige valget. Les verdien ett bilde senere.

## Fillagring [#file-storage]

### Hvorfor gir `FileStorage`-kall et unntak eller ingen virkning? [#filestorage-calls-throw-or-do-nothing]

I en prop eller avatar har kallene ingen virkning og returnerer tomme verdier uten feilmelding. I en verden kaster de unntak med meldingen «File Storage API is currently not permitted.» frem til spilleren godkjenner File Storage.

Flytt lagringen til et verdensskript som avgjør hvilken klient som skal lagre. Kall `WorldPermissions.Request(...)` i `Start` i verdensskriptet, og bruk bare `FileStorage` når `OnWorldPermissionsChanged` rapporterer `FileStorageApiAllowed`.

### Hvorfor gir første lagringsforsøk `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Selv om spilleren har tillatt File Storage, kaster et skrivekall `ArgumentNullException` hvis filen ennå ikke finnes. Det samme gjelder `ReadFile`, `GetFileSize` og `DeleteFile` for et filnavn som ikke finnes. I gjeldende spillbuild skjer dette med mindre spilleren også har tillatt Read User Files (`FileStorageReadRawFiles`). Be om begge tillatelsene, og kall `FileExists` før du leser. Problemet oppstår ikke i CCKs testmodus i editoren fordi CCK 4.0.3-Preview.2-WASM har nyere lagringskode enn spillet. [Fillagring](file-storage.md#differences-in-the-current-game-build) beskriver alle forskjellene.

### Hvorfor slutter lagringen å virke etter en stund? [#saves-stop-working-after-a-while]

Skrivekallet kaster et unntak med meldingen «The directory size limit was reach...» eller «The max file limit was reached...». De lagrede filene i verdenen, filhodene og spillets egen indeksfil ville til sammen overskride lagringskvoten spilleren valgte, eller verdenen har allerede 1000 filer. Overskriv filer du ikke lenger trenger, med mindre data og gjenbruk filnavn (ved overskriving teller bare størrelsesforskjellen, og `DeleteFile` kan ikke fjerne en lagret fil i gjeldende spillbuild), hold dataene kompakte eller be om en større lagringskvote med `WorldPermissions.Request`. Spilleren kan også ha redusert kvoten på verdenens Permissions-side.

### Hvorfor finner ikke skriptet igjen en lagret fil? [#a-saved-file-cannot-be-found-again]

Filnavnet inneholder tegn utenfor ASCII, som gjeldende spillbuild lagrer, men ikke finner igjen. To navn kan også bare skille seg fra hverandre i tegn som Windows ikke tillater i filnavn (for eksempel `/`). Disse tegnene fjernes, slik at begge navnene viser til samme fil. Bruk korte filnavn med bare ASCII-tegn.

## Nettverk [#networking]

### Hvorfor virker ikke `Networking.SendMessage` selv om ingen feil vises? [#networkingsendmessage-silently-fails]

Du sender en melding, men ingen andre klienter mottar den. Meldingsinnholdet kan være større enn 8113 byte eller køen kan ha passert 256 KB. I begge tilfeller returnerer `Networking.WillMessageBeDropped(size)` verdien true (mål med `BufferWriter.Position`, ikke `Length`). Meldinger kan stå i kø fordi budsjettet for sendetopper er brukt opp, noe `Networking.NetworkCloggedPercentage()` viser. Alle ID-ene i `playerIds` kan tilhøre spillere som har forlatt instansen, eller bare den lokale spilleren. Hvis du forventer å motta meldingen på avsenderklienten, må du angi `loopback: true`. Det kan også hende mottakerens kopi av innholdet ennå ikke var lastet inn da meldingen kom.

Avhengig av årsaken kan du dele meldingsinnholdet i mindre deler, sende sjeldnere, oppdatere spillerlisten eller la kopier som lastes inn senere, be om tilstanden. [Nettverk](networking.md) beskriver alle reglene.

### Hvorfor kommer meldinger fra en avatar aldri frem? [#messages-from-an-avatar-never-arrive]

I gjeldende spillbuild kan avatarkopien på klienten til spilleren som bruker avataren, ikke utveksle meldinger med de andre kopiene fordi den får en annen nettverksadresse. Legg den nettverkssynkroniserte logikken i en prop som avataren setter ut. [Nettverk](networking.md#avatar-scripts) forklarer årsaken.

### Hvorfor kjører hendelsesbehandlerne på feil klient? [#handlers-run-on-the-wrong-client]

Logikk som skal kjøre på én klient, kjører på alle eller ingen. Alle klienter kjører det samme skriptet, og koden avgjør hvilken klient som skal ha styringsrett. Hvis du bruker vilkåret `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, kjører koden ingen steder. I gjeldende spillbuild returnerer `GetInstanceOwner()` et objekt som ikke er en faktisk spiller, slik at sammenligningen er usann på alle klienter.

Velg selv hvilken klient som skal ha styringsrett. La hver klient velge spilleren med lavest nettverks-ID fra `Player.GetAllPlayers()`, slik at alle får samme resultat, og avslutte kallet tidlig hvis den valgte spilleren ikke er `LocalPlayer.PlayerObject`. Godta bare tilstandsmeldinger fra den valgte spilleren. [Nettverk](networking.md#authority-patterns) viser hjelpefunksjonen og hvordan skriptet håndterer spillere som blir med i eller forlater instansen. Bruk vilkåret `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` i en prop, slik at spilleren som satte den ut, har styringsrett.

## UnityEvents [#unityevents]

### Hvorfor når UnityEvent-kall ikke frem til skriptet? [#unityevent-calls-do-not-reach-the-script]

En knapp utløser hendelsen, men metoden i skriptet kjører ikke. Årsaken er vanligvis en av følgende.

| Årsak | Løsning |
| --- | --- |
| Metoden mangler `[ExternallyVisible]`. | Legg til attributtet. Uten det kobler byggeprosessen fortsatt om kallet, men skriptet finner aldri metoden. |
| Metoden er ikke `public`. | Gjør metoden offentlig. |
| Metoden tar flere enn én parameter. Vedvarende kall overfører ingen eller ett argument. | Bruk ett argument av typen `int`, `float`, `string`, `bool` eller `Object`, eller ingen argumenter. |
| Byggeprosessen koblet ikke om kallet. | Bygg på nytt med CCK og se etter målet i linjene med `[RewireUnityEvents]` i Console. |

[Omkobling av Unity-hendelser](unity-events-rewiring.md) forklarer hvordan kallene kobles om, og hva linjene i Console betyr.

## Opplysninger ved feilrapportering [#asking-for-help]

Oppgi versjonene av CCK og Unity, hvilke innstillinger du endret i `CCKWasmProjectDescriptor`, og den nøyaktige feillinjen fra Console i Unity (ved byggefeil) eller `Player.log` (ved kjøretidsfeil). [Kompileringsfeil og feilsøking](errors-and-debugging.md#where-the-log-is) viser hvor spilloggen ligger. Legg gjerne ved et så kort skript som mulig som gjenskaper problemet, helst sammenlignet med ett av [eksemplene](/wasm/examples/).

## Relatert dokumentasjon [#related]

[Tillatelser og tilgangskontroll](permissions.md) beskriver hva skriptet har tilgang til, [Verdenstillatelser](world-permissions.md) dialogboksen for tillatelser og svarene på forespørselen, [Fillagring](file-storage.md) særegenhetene ved lagring og [Omkobling av Unity-hendelser](unity-events-rewiring.md) hvordan vedvarende kall når frem til skriptet.
