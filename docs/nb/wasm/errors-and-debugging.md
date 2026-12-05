---
title: Kompileringsfeil og feilsøking
description: Slik finner du årsaken til feil i WASM-skript for ChilloutVR, enten de vises i validatoren, i konsollen i Unity eller i spilloggen.
tags: [wasm, troubleshooting, validator, debugging, ai]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "bd832f3ae8cf"
---

Et WASM-skript kan feile på tre steder. Validatoren på cvr.wiki viser feilkoder fra C#-kompilatoren (`CS` og `WASM`) og fra ChilloutVR (`CVR`). Konsollen i Unity viser hva som gikk galt da CCK bygde modulen, og spillets `Player.log` viser hva som skjer under kjøring. Rett alle feilene i validatoren først, og se deretter etter byggefeil i konsollen i Unity. Hvis skriptet kompileres, men ikke virker, ta vare på `Player.log` før du starter spillet på nytt.

## Hvor feilene oppstår

Skriptet går gjennom tre kontroller på vei inn i spillet. Hver kontroll rapporterer feil på sitt sted.

| Trinn | Hvor du ser det | Koder eller kjennetegn | Hva som fanges opp |
| --- | --- | --- | --- |
| 1. Validator | [Skriptvalidatoren](validator.mdx), `POST https://cvr.wiki/api/validate` eller MCP-verktøyet `validate_script` | `CS####`, `WASM####` (kilde `roslyn`) og `CVR####` (kilde `cvr`) | Validatoren kompilerer skriptet mot CCKs WASM-modul 0.0.86 med tilhørende kildekodegenerator for å finne C#-feil. Den sjekker også ChilloutVR-reglene og finner blant annet API-er uten binding, kall i rekvisitter og avatarer til API-er som bare er for verdener, komponenter som fjernes, og manglende `partial` eller `[ExternallyVisible]`. |
| 2. Bygging med CCK i Unity | Console i Unity, deretter dialogboksen «Script Compilation Failed» | `error CS`, `error NETSDK`, `error WASM`, `WasmCompilationException` | De samme kompileringsfeilene, men nå for alle skriptene CCK samler inn til bygget. Her ser du også eventuelle feil ved nedlasting og installasjon av verktøykjeden. |
| 3. Kjøring i spillet | `Player.log` i spillets datamappe | `WasmAccessDeniedException`, `TrapException`, `No WasmModuleAsset found` og andre | Tilgangskontroller, overskridelser av beregningsbudsjettet, grensekontroller, manglende moduler, verdenstillatelser, nettverksfeil og dine egne meldinger fra `Debug.Log`. |

Gå gjennom trinnene i denne rekkefølgen. Et skript som feiler i validatoren, feiler også når CCK bygger det. Et skript som lar seg bygge, kan likevel ende opp med å gjøre ingenting i spillet. Når de to første kontrollene går gjennom, må du se i spilloggen.

## Kontroller i ChilloutVR (CVR-koder)

Validatoren rapporterer disse kodene med `source: "cvr"`. Hver kode har fast betydning. I automatisk modus brukes den første alvorlighetsgraden som står oppført. Når du velger en innholdstype (`world`, `prop` eller `avatar`), brukes den andre alvorlighetsgraden for kontrollene som gjelder innholdstype (`CVR0101` til `CVR0104`).

| Kode | Alvorlighetsgrad | Betydning | Slik retter du det |
| --- | --- | --- | --- |
| `CVR0001` | Feil | Ubalanserte parenteser eller klammer (`{` `(` `[`), eller en uavsluttet streng, interpolert streng, tegnliteral eller blokkkommentar. | Lukk parentesen, klammen eller literalen som meldingen peker på. Følgefeil forsvinner ofte samtidig. |
| `CVR0002` | Feil | En `using` for et navnerom som mangler i sandkassen, for eksempel `System.IO`, `System.Net` eller `System.Runtime.InteropServices`. | Fjern `using` og koden som trenger den. Se [API-er som ikke er tilgjengelige](api/not-exposed.md) for alternativer. |
| `CVR0003` | Feil | En type som mangler i sandkassen, for eksempel `UnityEngine.Application` eller `System.IO.File`. | Bruk et alternativ med binding, for eksempel `FileStorage` i en verden i stedet for `File`. |
| `CVR0004` | Feil | `[DllImport]`. Modulen kan ikke laste inn biblioteker med maskinkode. | Fjern attributtet. Modulen har ingen støtte for kall til maskinkode. |
| `CVR0005` | Advarsel | Bruk av refleksjon via `Activator.CreateInstance`, `Type.GetType`, `.GetMethod(`, `Reflection.Emit` eller `dynamic`. Standardbygget setter `IlcDisableReflection`. | Bruk en `switch` eller en tabell med delegater, eller slå på `enableReflection` på `CCKWasmProjectDescriptor` hvis du kan leve med en større modul. |
| `CVR0006` | Feil | En klasse arver fra `MonoBehaviour`. | Arv fra `WasmScripting.WasmBehaviour` i stedet. |
| `CVR0007` | Advarsel | Ingen av klassene i fila arver fra `WasmBehaviour`, så CCK finner ingenting å kjøre når den går gjennom skriptene under byggingen. | Dette er greit for ei fil med hjelpekode. Ellers må skriptklassen arve fra `WasmBehaviour`. |
| `CVR0008` | Advarsel | En `WasmBehaviour`-klasse eller en type med `[WasmSerialized]` mangler `partial`. | Deklarer den med `public partial class`. For en `WasmBehaviour` stopper også kompileringen med `CS0260`. |
| `CVR0009` | Advarsel | En Unity-hendelse som WASM aldri utløser, for eksempel `OnGUI` eller `OnApplicationQuit`. Den ligger som en tom stub på `WasmBehaviour`. | Flytt logikken til en hendelse som faktisk utløses. Se [Hendelser](events.md). |
| `CVR0010` | Info | Lister opp Unity-hendelsene skriptet implementerer. | Sjekk at alle hendelsene du forventer, står på lista. Et feilstavet navn dukker ikke opp her. |
| `CVR0011` | Info | Lister opp spillhendelsene skriptet implementerer. | Samme som for `CVR0010`. |
| `CVR0012` | Feil | Skriptet kaller et medlem av en CVR-API-type, men medlemmet mangler i CCKs stubber. Meldingen lister opp metodene som finnes, og foreslår den som ligner mest. | Bruk en av metodene i lista. Hold deg til hjelpefunksjoner som finnes. |
| `CVR0013` | Advarsel | Et medlem på en Unity-type med binding som spillets bindingskode ikke gjør tilgjengelig. Meldingen foreslår medlemmet som ligner mest. | Rett skrivefeilen, eller velg et medlem med binding fra [bindingsoversikten](api/bindings-surface.mdx). |
| `CVR0014` | Advarsel | En lokal variabel har en type uten binding som verken finnes i CCK eller er deklarert i skriptet. | Legg til den manglende `using`, eller sjekk typen med alle skriptene samlet (se `CS0246` nedenfor). |
| `CVR0015` | Advarsel | Samme problem for et felt. | Samme som for `CVR0014`. |
| `CVR0016` | Info | Et privat felt uten `[WasmSerialized]`. Verdien bevares ikke ved serialisering. | Legg til `[WasmSerialized]` hvis verdien må bevares. Ellers kan du se bort fra meldingen. Se [Serialisering](serialization.md). |
| `CVR0017` | Advarsel | En UI-type uten egen bindingskode, for eksempel `UnityEngine.UI.Button` eller `TMP_InputField`. | Koble grensesnittet til skriptet med vedvarende UnityEvent-kall i Inspector. Unngå å kalle metodene på UI-typen fra skriptet. |
| `CVR0018` | Info | En offentlig, ikke-statisk `void`-metode som tar høyst ett argument, og som ikke er en hendelse. Hvis en UnityEvent kaller metoden, trenger den `[ExternallyVisible]`. | Legg til `[ExternallyVisible]` på alle metoder som kalles fra en knapp, et vekslevalg eller en `CVRInteractable`. |
| `CVR0019` | Advarsel | `[ExternallyVisible]` på en metode som ikke er offentlig. | Gjør metoden `public`. |
| `CVR0020` | Advarsel | `[ExternallyVisible]` på en metode med mer enn ett argument. Vedvarende kall sender null eller ett argument. | La metoden ta ett argument av typen `int`, `float`, `string`, `bool` eller `Object`. |
| `CVR0021` | Advarsel | En metode som er angitt i `TriggerScriptEvent("Name")` eller `SendCustomEvent("Name")`, mangler `[ExternallyVisible]`. Da blir den ikke funnet ved oppslag på navn. | Legg til `[ExternallyVisible]`. |
| `CVR0101` | Advarsel, feil | En rekvisitt eller avatar bruker et API som bare er for verdener. Skriptet lastes inn, men kallet gjør ingenting og returnerer standardverdier. | Pakk inn kallet med `#if CVR_SCRIPTING_CONTEXT_WORLD`, eller flytt logikken til en verden. |
| `CVR0102` | Advarsel, feil | Komponenttypen fjernes fra denne innholdstypen, så `GetComponent` finner den aldri. | Bruk en komponent som står på tillatelseslista for innholdstypen. |
| `CVR0103` | Info, feil | Et API som kaster unntak for denne innholdstypen. I gjeldende spillbygg gjelder det alle medlemmer med tilgangskontroll når de kalles fra avatarskript. | Unngå kallet i den innholdstypen. Se [Tillatelser](permissions.md). |
| `CVR0104` | Info, advarsel | En komponent som bare beholdes på din egen avatar. | Regn med at komponenten mangler i kopiene hos andre spillere. |
| `CVR0105` | Info, advarsel | Et medlem der bare noen av overlastingene har bindinger for rekvisitter og avatarer. Ingen medlemmer har en slik oppdeling i gjeldende spillbygg, så denne meldingen skal ikke dukke opp nå. | Bruk overlastingen som typereferansen oppgir, eller flytt kallet til et verdensskript. |

Feltet `success` i svaret blir false så snart én av kildene rapporterer en melding med alvorlighetsgraden feil. CVR-kontrollene leser én fil om gangen. En type du har deklarert i et annet skript, kan derfor gi `CVR0014` eller `CVR0015` hvis du ikke sender alle filene samlet i `files`.

## Kompileringsfeil i C#

Meldingene fra `roslyn` kommer fra kompilering med CCKs WASM-modul. Det er dermed de samme feilene som Unity viser når CCK bygger. Tabellen viser feilene du oftest støter på, med meldinger fra validatoren og årsaken i ChilloutVR.

| Kode | Melding (forkortet) | Årsak i ChilloutVR | Slik retter du det |
| --- | --- | --- | --- |
| `CS0260` | Missing partial modifier on declaration of type 'Hello'; another partial declaration of this type exists | CCKs kildekodegenerator legger til en ekstra `partial`-deklarasjon for hver `WasmBehaviour` for å håndtere serialisering og hendelser. | Skriv `public partial class Hello : WasmBehaviour`. |
| `CS1061` | 'Transform' does not contain a definition for 'positon' | En skrivefeil eller et medlem som mangler i mellomlagets biblioteker. Vises sammen med `CVR0013` og et forslag. | Bruk det foreslåtte medlemmet, eller sjekk [bindingsoversikten](api/bindings-surface.mdx). |
| `CS0117` | 'Networking' does not contain a definition for 'SendMesage' | Et statisk medlem som mangler på typen i CVR-API-et. Vises sammen med `CVR0012`, som lister opp metodene som finnes. | Velg en metode fra lista. |
| `CS0246` | The type or namespace name 'DoorController' could not be found | En manglende `using`, eller en type som er deklarert i et annet skript som ikke ble kompilert sammen med dette. | Legg til `using`. Send alle skriptene i `files` til validatoren. I Unity må du sjekke at det andre skriptet ligger på en `WasmBehaviour` i hierarkiet eller står oppført i `includedScripts` på `CCKWasmProjectDescriptor`. Hjelpeklasser som ikke er skriptkomponenter, må stå i den lista. |
| `CS0103` | The name 'Application' does not exist in the current context | En variabel som ikke er deklarert, eller en Unity-type som mangler i mellomlaget. Kompileringen i Unity-editoren godtar typen, men WASM-kompileringen stopper. For typer som mangler i sandkassen, vises også `CVR0003`. | Deklarer variabelen, eller bytt til en type med binding. |
| `CS0029` | Cannot implicitly convert type 'string' to 'int' | En typefeil som ofte skyldes at du har antatt feil returtype for en CVR-metode. | Sjekk signaturen under [Vertsfunksjoner i CVR](api/cvr-bindings.md), og konverter eksplisitt. |
| `CS0115` | 'Hello.Update()': no suitable method found to override | På `WasmBehaviour` slås Unity-hendelser opp etter navn. | Fjern `override` og skriv `void Update()`. |
| `CS7036` | There is no argument given that corresponds to the required parameter 'id' of 'MonoBehaviour.MonoBehaviour(long)' | Klassen arver fra `MonoBehaviour`, som ikke har en parameterløs konstruktør i mellomlaget. Vises sammen med `CVR0006`. Feilen oppstår også for en type med `[WasmSerialized]` hvis den eneste konstruktøren tar parametere, fordi den genererte koden kaller `new T()`. | Arv fra `WasmBehaviour`, eller legg til en offentlig parameterløs konstruktør på typen som skal serialiseres. |
| `CS0122` | 'Data.Data()' is inaccessible due to its protection level | En privat parameterløs konstruktør på en type med `[WasmSerialized]`. Vises sammen med `WASM0001`. | Gjør konstruktøren offentlig. |
| `WASM0001` | Class 'Hello' must have an accessible parameterless constructor | CCKs kildekodegenerator rapporterer dette når den parameterløse konstruktøren på en `WasmBehaviour` eller en type med `[WasmSerialized]` er utilgjengelig. Spillet oppretter skriptinstanser med `new T()`. | Fjern konstruktøren eller gjør den offentlig. Legg oppstartskoden i `Awake` eller `Start` i stedet for i en konstruktør. |

Advarsler som `CS0169` (et felt brukes aldri) stopper ikke byggingen. `WASM0001` er den eneste koden som kildekodegeneratoren i CCKs WASM-modul 0.0.86 definerer.

## Byggefeil i Unity

Når du bygger eller laster opp innhold, samler CCK inn skriptene, installerer verktøykjeden ved behov og kjører `dotnet publish`. Under [Byggeprosessen](build-pipeline.md) kan du lese om trinnene og prosjektet som genereres. Her ser du hva som vises hvis noe går galt.

Fremdriftslinja viser hvilket trinn CCK er på. «Installing .NET SDK», «Installing WASI SDK» og «Installing CCK Wasm Module» vises når verktøyene lastes ned første gang til `ChilloutVR/CVRBuildTools/` under mappa for lokale programdata. «Compiling Wasm» sammen med «Compiling Scripts» betyr at kompileringen pågår. Når du ser «Importing Compiled Wasm Module», er kompileringen ferdig.

`WasmBuildUtility` i `Assembly-CSharp-Editor.dll` leser standardutdata og standardfeil fra kompilatoren linje for linje. Linjer med `: warning ` logges som advarsler. Linjer med `: error ` logges som feil uansett kode, så både `error CS`, `error NETSDK` og `error WASM0001` fra kildekodegeneratoren stopper byggingen. Byggingen stopper også hvis `dotnet publish` avsluttes med en annen kode enn 0. Da kaster CCK `WasmCompilationException` med avslutningskoden og alle utdatalinjene unntatt advarslene. Deretter vises dialogboksen «Script Compilation Failed» med meldingen «Check logs for more info.» Du finner årsaken i de røde linjene i konsollen og i teksten til unntaket.

```text
<project>/Assets/Scripts/Door.cs(12,19): error CS1061: 'Transform' does not contain a definition for 'positon' and no accessible extension method 'positon' accepting a first argument of type 'Transform' could be found [<project>/Library/CCKWasmBuilds/<id>/WasmModule.csproj]
WasmCompilationException: Failed To Compile Wasm. dotnet publish exited with code <code>.
<every output line that is not a warning>
```

Slå opp koden i tabellene ovenfor, eller lim inn skriptet i validatoren. Den viser samme feil med linje- og kolonnenummer.

Øvrige utdatalinjer vises bare i konsollen hvis du slår på «Verbose Wasm Build» på fanen Settings i kontrollpanelet til CCK. Hvis byggingen feiler, står de uansett i teksten til unntaket. Hvis kompileringen lykkes, men `Assets/WasmModule.wasm` mangler eller ikke kan importeres, stopper byggingen med et `FileNotFoundException` som oppgir filnavnet.

Før CCK 4.0.3-Preview.2-WASM regnet CCK bare linjer med `error CS` og `error NETSDK` som feil og ignorerte avslutningskoden. Med en `WASM0001`-feil fortsatte derfor byggingen med den utgaven av `Assets/WasmModule.wasm` som allerede lå der. Innhold bygget med en eldre CCK kan dermed ha en utdatert modul eller mangle modulen helt. Hvis en skriptendring ikke har noen effekt i spillet, eller du ser `No WasmModuleAsset found` i spilloggen, bygg på nytt med gjeldende CCK.

Nedlastingsproblemer vises som `Failed to install .NET SDK 10.0.100-preview.5.25277.114`, `Failed to install WASI SDK 25.0` eller `Failed to install latest CCK Wasm Module`. Deretter vises unntaket, som vanligvis skyldes en nettverksfeil under nedlastingen, og den samme dialogboksen dukker opp. Sjekk at editoren når `dot.net`, `github.com` og `files.chilloutvr.net`, og bygg på nytt. CCK sjekker avslutningskoden fra både installasjonsskriptet for .NET og `tar`-kallet som pakker ut WASI SDK. Hvis et av dem feiler, kastes et unntak som viser kommandoen, avslutningskoden og utdataene. Hvis installasjonen etterlater ei ødelagt mappe, slett `local-dotnet` under `CVRBuildTools` og bygg på nytt. Gjør det samme med `wasi-sdk` eller `CCKWasmModule` hvis feilen ligger der. CCK installerer verktøykjeden bare i editoren på Windows og Linux. Hvis den første byggingen henger eller du får `NETSDK1005`, se [avsnittet om byggefeil under Feilsøking](troubleshooting.md#build-time).

Under byggingen logger CCK også én `[RewireUnityEvents]`-linje for hvert vedvarende UnityEvent-kall som peker til et skript, for eksempel `Door.Open() -> TriggerScriptEvent`. Hvis en knapp ikke gjør noe, se etter metoden knappen skal kalle. En linje som ender med `-> no-op (disabled)` eller en advarsel med `Unhandled argument mode` forklarer hva som skjedde. Se [Omkobling av Unity-hendelser](unity-events-rewiring.md) for hvordan omkoblingen fungerer.

I testmodusen i CCK kjører modulen i editoren, og meldinger fra `Debug.Log` vises i Console i Unity. Bruk det til raske sjekker, og prøv så i spillet. Eierskap og tilgangskontroller fungerer annerledes der, særlig for avatarskript. Se [Tillatelser](permissions.md) for hvorfor.

## Feilsøking under kjøring i spillet

Når innholdet er i spillet, havner meldingene fra verten og fra skriptet ditt i spillerloggen til Unity. Under [Spillogger](/logs/) finner du en generell gjennomgang. Her ser du hva WASM-skript skriver til loggen.

### Hvor loggen ligger

Gjeldende spillbygg skriver `Player.log` til Unitys mappe for varige data. For ChilloutVR er det mappa `ChilloutVR\ChilloutVR` under `AppData\LocalLow`. Spillets egne feilmeldinger oppgir stien som `AppData\LocalLow\ChilloutVR\ChilloutVR\player.log`.

| System | Mappe |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux med Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` i Steam-biblioteket der spillet er installert |

Hver gang du starter spillet, lager Unity en ny `Player.log` og gir den forrige loggen navnet `Player-prev.log`. Ta derfor vare på loggen før du starter spillet på nytt. Hvis du allerede har startet på nytt én gang, ligger økta med feilen i `Player-prev.log`. Etter andre omstart er den borte.

### Åpne loggmappa

Åpne hovedmenyen, gå til Settings, velg kategorien Support og trykk på «Open Logs Folder». På Windows åpnes Filutforsker med `Player.log` merket. Under Proton starter knappen Wines egen Explorer, som ikke nødvendigvis åpner filbehandleren på skrivebordet ditt. Da er det enklere å åpne mappa ovenfor direkte.

### Slik ser loggen ut

Linjene fra spillets egen loggfunksjon begynner med et tidsstempel og navnet på metoden som skrev meldingen, for eksempel `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.` Linjene fra Unitys `Debug`-klasse har ikke tidsstempel og etterfølges ofte av noen linjer med stakkspor.

`Debug.Log`, `Debug.LogWarning` og `Debug.LogError` har bindinger i alle innholdstyper og sender teksten din uendret til Unitys `Debug.Log`, `LogWarning` og `LogError`. Linja forteller deg ikke hvilket skript som skrev den, så start hver melding med et merke du kan søke etter, for eksempel `[Door]`. Logg også verdiene som styrer hva koden gjør, for eksempel eierkontekst, spiller-ID-er og resultatet fra `WorldPermissions.CurrentPermissions`. Da får du vite mer enn bare hvor langt skriptet kom.

Når en binding kaster et unntak, logger verten `<import> threw <ExceptionType>, dispatching to the wasm module to handle.` sammen med hele unntaket. Deretter sender verten unntaket videre til skriptet ditt, der du kan fange det opp. Importnavnet (for eksempel `FileStorage_fn_FileExists_1`) forteller deg hvilket API som feilet. Hvis skriptet ikke fanger opp unntaket, vises meldingen som regel en gang til rett etterpå, med en heksadesimal adresse først.

### Logglinjer du kan søke etter

| Søk etter | Betydning | Hva du gjør |
| --- | --- | --- |
| `Scene loaded, setting up Wasm scripting for all objects.` | Modulen for verdenen klargjøres. | Hvis linja mangler i en verden med skript, mangler verdenen en `WasmVMAnchor`. Bygg på nytt. |
| `Registering wasm for` | En rekvisitt eller avatar med en modul klargjøres. | Hvis linja mangler, ble rekvisitten eller avataren lastet opp uten modul. |
| `No WasmModuleAsset found on` | Innholdet har en `WasmVMAnchor`, men mangler en modul. Ingen av skriptene på innholdet kjører. | Bygg på nytt med gjeldende CCK, og rett alle feilene den rapporterer (se ovenfor). |
| `World processing was done late, WASM will not be available for this world.` | Verten hoppet over klargjøringen av WASM for hele verdenen. | Gå inn i verdenen på nytt. Årsaken ligger utenfor skriptet. |
| `requires Self scope, the target object is ExternalContent` | Skriptet forsøkte å skrive til et objekt utenfor sin egen innholdsrot og fikk `WasmAccessDeniedException`. | Endre bare objekter under skriptets egen innholdsrot. Se [Tillatelser](permissions.md). |
| `requires Self owner context, this script runs as Other` | Kallet virker bare på klienten som eier innholdet, for eksempel hos spilleren som satte ut rekvisitten. | Sjekk `WasmUtils.GetOwnerContext()` først, eller send en nettverksmelding til eieren. |
| `this script runs as None` | Et avatarskript traff en tilgangskontroll. I gjeldende spillbygg avvises alle slike kall. | Bruk bare kall uten tilgangskontroll i avataren, eller flytt logikken til en rekvisitt eller verden. |
| `File Storage API is currently not permitted.` | En verden kalte `FileStorage` før brukeren ga tillatelse. | Be om tillatelse med `WorldPermissions.Request` og vent på `OnWorldPermissionsChanged`. Se [Verdenstillatelser](world-permissions.md). |
| `only https protocol is allowed in http api` | En forespørsel om verdenstillatelse oppga en adresse uten HTTPS. | Bruk bare adresser med `https://`. |
| `WasmVM threw a trap exception:` | Kjøringen ble avbrutt da en skriptinstans skulle opprettes eller lastes inn. Den virtuelle maskinen merkes som krasjet og mottar ingen flere hendelser. | Les meldingen. Hold `Awake`, `Start` og initialisering av felt korte, og fang opp unntak der. |
| `TrapException` | Kjøringen ble avbrutt under en hendelse. Kallet overskred [beregningsbudsjettet](limits.md#compute-budget), eller gjesten støtte på et uhåndtert unntak eller ugyldig minnetilgang. Den virtuelle maskinen fortsetter å kjøre, så feilen kan gjenta seg. | Fordel tungt arbeid over flere bilder, og fang opp unntak du forventer. |
| `WasmInvalidHandleException` med `is stale` | Skriptet brukte et objekt som allerede var ødelagt. | Sjekk `obj.IsDestroyed()` før du bruker en lagret referanse. |
| `InvalidOperationException` med `capped at 1000`, `must be a finite number`, `Uninitialized texture creation is not allowed`, `Texture dimensions are out of range` eller `Global shader properties must use an id` | Argumentene ble avvist av en grensekontroll. | Hold deg innenfor [grensene](limits.md#guards). |
| `NotImplementedException` | Bindingen finnes, men er ikke implementert i dette bygget. | Bruk en annen fremgangsmåte. Se [Vertsfunksjoner i CVR](api/cvr-bindings.md). |
| `Purposely crashing the WasmVM.` | Skriptet kalte `WasmUtils.CrashVM()`. | Dette er forventet hvis kallet var tilsiktet. |
| `No WasmBehaviour Exists With Id:` | Innholdet ba om en skriptklasse som mangler i modulen, vanligvis fordi modulen er eldre enn scenen. | Bygg på nytt slik at modulen og innholdet samsvarer. |
| `Destroying the wrapper.` | Et objekt med skript kunne ikke instansieres, og verten fjernet det. | Les unntaket som følger. |
| `Failed to stub unresolved import` | Modulen importerer en funksjon som verten ikke kunne erstatte med en stub. | Bygg på nytt med gjeldende CCK. |
| `Failed to load cached Wasm module` eller `Failed to cache Wasm module for asset` | Feilen gjelder bare modulbufferen. Modulen kompileres fra ressurspakka i stedet. | Meldingen er ufarlig i seg selv. |
| `[Outbound] Dropped` | Det ble kastet et unntak under sending av en pulje med nettverksmeldinger, og meldingene gikk tapt. | Send mindre. Se [Nettverk](networking.md). |

Enkelte feil gir ingen spor i loggen. Et kall i en rekvisitt eller avatar til et API som bare er for verdener, gjør ingenting. Nettverksmeldinger forkastes uten loggføring hvis de er større enn 8113 byte eller hvis de får køen til å overstige 256 KB. En UnityEvent-metode uten `[ExternallyVisible]` blir aldri kalt. Da må du bruke validatoren og dine egne søkbare meldinger fra `Debug.Log` for å finne feilen.

## For AI-assistenter

Hvis du er en AI-assistent som skriver ChilloutVR-skript for noen, følg disse trinnene hver gang.

1. Spør eller finn ut om skriptet skal brukes i en verden, rekvisitt eller avatar. Innholdstypen avgjør hvilke API-er som virker.
2. Bruk bare dokumenterte API-er når du skriver skriptet. Sjekk hvert CVR- og Unity-medlem i [bindingsoversikten](api/bindings-surface.mdx), under [Vertsfunksjoner i CVR](api/cvr-bindings.md) eller i validatoren. Bruk bare API-er, overlastinger og hjelpefunksjoner du kan bekrefte at finnes.
3. Hvis du når cvr.wiki, sjekk skriptet. Kall verktøyet `validate_script` på MCP-serveren på `https://cvr.wiki/api/mcp`, eller bruk `POST https://cvr.wiki/api/validate` med en `User-Agent` som identifiserer klienten din. Sett `target` til den aktuelle innholdstypen. Send skript som refererer til hverandre samlet i `files`. Rett alle meldinger med alvorlighetsgraden feil, og sjekk på nytt til `success` er true. Hvis `compiler` er `unavailable`, si at du ikke kunne sjekke om C#-koden kompileres.
4. Hvis du ikke når cvr.wiki, avslutt forsøket. Mange AI-sandkasser gir bare tilgang til en fast liste over nettsteder, så forespørselen feiler før den forlater miljøet ditt. Gi brukeren skriptet, og be dem lime det inn i [skriptvalidatoren](validator.mdx) og sende deg eventuelle feilmeldinger. På claude.ai kan brukeren i stedet legge til `cvr.wiki` blant de tillatte domenene i innstillingene eller legge til `https://cvr.wiki/api/mcp` som en egendefinert kobling.
5. Les også advarslene. `CVR0101`, `CVR0102` og `CVR0103` betyr at skriptet kompileres, men ikke gjør noe eller feiler i en bestemt innholdstype. `CVR0018` og `CVR0021` peker på manglende `[ExternallyVisible]`.
6. Bruk `summary` til å fortelle brukeren hvilke innholdstyper skriptet fungerer i, og hva som må settes opp i Inspector (UnityEvent-koblinger, `includedScripts` og verdenstillatelser).

Når brukeren sier at skriptet kompileres, men ikke virker i spillet, be om loggen før du trekker en konklusjon.

1. Spør hvilken innholdstype skriptet ligger i (verden, rekvisitt eller avatar), om brukeren eier innholdet (har satt ut rekvisitten eller lastet opp verdenen), hva de forventet skulle skje, og hva som faktisk skjedde.
2. Bruk meldingen nedenfor til å forklare hvordan brukeren finner og sender loggen.
3. Søk i loggen etter linjene i [tabellen ovenfor](#log-lines-to-search-for), merkene i dine egne `Debug.Log`-meldinger og navnene på klassene og metodene dine.
4. Hvis loggen ikke viser noe, legg inn søkbare `Debug.Log`-meldinger rundt koden som feiler, sjekk skriptet i validatoren igjen og be om en ny logg.

```text
Could you send me the game log so I can see what the script is doing?

1. In ChilloutVR, open the main menu, go to Settings, choose Support, and press "Open Logs Folder".
   On Linux with Proton, open this folder in your Steam library instead:
   steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/
   (On Windows it is %USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\)
2. Send me Player.log. If you restarted the game after the problem happened, send Player-prev.log instead.
   Please do this before restarting the game again, because each launch replaces the old log.

Also tell me:
- Is the script on a world, a prop or an avatar, and did you upload or spawn it yourself?
- What did you expect to happen, and what happened instead?
```

En vellykket kompilering sier bare at skriptet kan bygges. Validatoren kan ikke se scenen, koblingene i Inspector eller andre spillere, så bekreft at skriptet fungerer først når det er prøvd i spillet. Anbefal bare API-er du har funnet i bindingsoversikten eller validatoren. Når du svarer brukeren, siter bare linjene fra loggen som har med feilen å gjøre.

## Se også

På siden [Skriptvalidatoren](validator.mdx) finner du editoren og API-referansen. [Feilsøking](troubleshooting.md) tar for seg vanlige feil etter symptom. [Byggeprosessen](build-pipeline.md) forklarer hvordan skriptet bygges. Reglene som ligger bak meldingene i spilloggen, finner du under [Grenser](limits.md), [Tillatelser](permissions.md), [Livssyklus under kjøring](runtime-lifecycle.md) og [Nettverk](networking.md). Under [Skriptskriving med AI](ai-assisted-authoring.md) finner du instruksene for AI-verktøy.
