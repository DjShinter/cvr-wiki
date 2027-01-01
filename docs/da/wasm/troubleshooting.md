---
title: Fejlfinding
description: "Når et script ikke virker: de mest almindelige fejl under build og kørsel af CVR WASM-scripts, deres symptomer og løsninger."
tags: [wasm, troubleshooting]
sourceHash: "f00f3ab34b0b"
---

Her finder du de fejl, der ofte opstår ved udvikling af CVR WASM-scripts, med symptomer, årsager og løsninger. Fejlene er opdelt efter, hvornår de viser sig. Nogle opstår under build i Unity, andre under kørsel med eller uden en fejlmeddelelse i loggen. Der er også afsnit om tilladelser, lagring, netværk og UnityEvents.

[Kompileringsfejl og fejlfinding](errors-and-debugging.md) gennemgår alle validatorens id'er og årsagerne til C#-kompileringsfejl i ChilloutVR. Siden viser også, hvor spillets log ligger, og hvilke linjer du skal søge efter.

## Fejl under build [#build-time]

### Hvorfor går det første CCK-build i stå ved "Installing..."? [#first-cck-build-hangs-at-installing]

Statusbjælken bliver stående ved "Installing .NET SDK" eller "Installing WASI SDK" i mere end et par minutter under det første build. CCK henter .NET SDK, WASI SDK og CCK's WASM-modul til `ChilloutVR/CVRBuildTools/` i den lokale mappe til programdata, så en vis ventetid er normal. Lad det første build køre færdigt, så de næste builds kan genbruge de hentede filer. Hvis hentningen faktisk er gået i stå, så slet den ufuldstændige mappe `local-dotnet` eller `wasi-sdk`, og byg igen. Så henter CCK de pågældende filer på ny.

### Hvorfor giver en importeret type `error CS0103`? [#error-cs0103-for-a-type-that-is-clearly-imported]

I Console viser Unity `The name 'Foo' does not exist in the current context`, selv om Unitys egen kompilering af scriptet lykkedes. CCK kompilerer dine scripts endnu en gang mod CCK's WASM-modul, som kun indeholder de dele af Unity, scripts kan bruge. Typer uden for modulet, f.eks. `UnityEngine.Application`, giver derfor fejl ved denne kompilering. Fjern brugen af typen, eller erstat den med et tilgængeligt alternativ. [API'er uden bindinger](api/not-exposed.md) viser, hvad der mangler.

### `error CS0104`: 'Object' is an ambiguous reference [#error-cs0104-object-is-an-ambiguous-reference]

Ved kompilering tilføjer CCK `using System;` og nogle andre navnerum til hvert script. Betegnelsen `Object` kan derfor henvise til enten `System.Object` eller `UnityEngine.Object`. Skriv det fulde typenavn `UnityEngine.Object`.

### `error NETSDK1005`: No matching frameworks [#error-netsdk1005-no-matching-frameworks]

Det installerede .NET SDK svarer ikke til den version, CCK kræver (`10.0.100-preview.5.25277.114` i den nuværende CCK). Slet mappen `local-dotnet` under `CVRBuildTools`, og lad buildet installere den angivne version på ny.

### `WasmCompilationException: Failed To Compile Wasm` [#wasmcompilationexception-failed-to-compile-wasm]

CCK-buildet afbrydes med denne undtagelse, og umiddelbart ovenover står der en eller flere linjer med `error`, som regel `error CS`. Undtagelsesteksten angiver også afslutningskoden fra `dotnet publish` og gengiver alle linjer fra outputtet bortset fra advarslerne. Rul op til fejllinjerne i Unitys Console, og ret fejlene. De typiske årsager er et medlem, som scripts ikke har adgang til, kode, der kræver refleksion, når refleksion er slået fra (standardindstillingen), eller et manglende `partial` på en `WasmBehaviour` (`CS0260`).

### Advarsler eller fejl om refleksion [#reflection-warnings-or-errors]

Du får `IL2026`, `IL3050` eller `IL3002` om refleksion eller "Using dynamic code". Noget af koden kræver refleksion under kørsel, og refleksion er slået fra i standardbuildet. Den bedste løsning er at fjerne brugen af refleksion, da scripts næsten aldrig har brug for den. Alternativt kan du slå `enableReflection` til på `CCKWasmProjectDescriptor`, men det gør modulet betydeligt større.

## Kørselsfejl i spillets log [#runtime-an-error-in-the-log]

Når spillet afviser et kald, skriver det navnet på kaldet og undtagelsestypen til loggen. Scriptet modtager undtagelsen med den samme meddelelse (se [Undtagelser i dit script](errors-and-debugging.md#exceptions-in-your-script)).

### Hvorfor kører en `catch` for en bestemt undtagelsestype aldrig, eller hvorfor kan den ikke kompileres? [#a-catch-for-a-specific-exception-type-never-runs-or-does-not-compile]

I et Release-build (standard for Build & Test og uploads) modtager scriptet alle undtagelser fra spillet som `WasmScripting.WasmRemoteException`, uanset hvilken type der står i loggen. I et Debug-build (CCK's testtilstand eller Enable Debugging på `CCKWasmProjectDescriptor`) er alle undtagelser pakket ind i en wrapper, før de når din `catch`. Det virker heller ikke at angive typerne ved navn. `WasmRemoteException` mangler i den udgave af CCK-biblioteket, Unity kompilerer dine scripts mod, og `catch (WasmAccessDeniedException)` får CCK-buildet til at fejle med `CS0246`. Fang `Exception`, og læs `e.GetBaseException().Message` (se [Undtagelser i dit script](errors-and-debugging.md#exceptions-in-your-script)).

### `requires Self scope, the target object is ExternalContent.` [#requires-self-scope-the-target-object-is-externalcontent]

Scriptet har forsøgt at skrive til et objekt uden for sit eget indhold, f.eks. en anden spillers avatar eller et objekt i en verden fra et propscript. Scriptet kan læse fra andet indhold, men kan kun skrive til objekter i sin egen verden, prop eller avatar. Hvis målets adgangsområde vises som `None`, er objektet et prefabasset, og scriptet skal i stedet bruge en instans i scenen.

### `requires Self owner context, this script runs as Other.` [#requires-self-owner-context-this-script-runs-as-other]

Kaldet virker kun på den klient, der ejer indholdet. For en prop er det klienten hos den spiller, der spawnede proppen. Et eksempel er `Prop.Destroy`. Kontrollér `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` før kaldet, eller send en netværksbesked til spilleren, der spawnede proppen, så dennes klient kan foretage kaldet.

### Hvorfor kaster alle Unity-kald i et avatarscript en undtagelse? [#every-unity-call-throws-in-an-avatar-script]

Avatarscriptet kaster en undtagelse med teksten "this script runs as None", også ved læsning af værdier som `transform.position`, selv om det samme script virker i CCK's testtilstand og i props. Det nuværende klientbuild tildeler ingen ejer til avatarscripts. Derfor afviser spillet alle kald, der kontrollerer, hvilke objekter scriptet har adgang til, og problemet kan ikke løses fra scriptet (se [Tilladelser og adgangskontrol](permissions.md#avatar-scripts)). Begræns avatarens logik til kald, der virker i avatarer (CVR's læsemetoder, `Networking`, `Debug.Log`), eller flyt logikken til en prop eller en verden.

### `TrapException` i loggen [#trapexception-in-the-log]

Spillet har afbrudt et kald, enten fordi det har overskredet sit beregningsbudget, eller fordi scriptet er stødt på en fatal fejl. Sker afbrydelsen, mens spillet opretter indholdets scriptkomponenter, markerer spillet indholdets scripts som gået ned, og ingen af dem kører derefter. En afbrydelse på grund af budgetoverskridelse midt i din kode under en senere hændelse har samme konsekvens. Spillet fortsætter med at forsøge at kalde scriptene, men alle efterfølgende kald i indholdet fejler straks. Loggen viser derfor en `TrapException` for hvert billede, og ingen af indholdets scripts kører, før indholdet indlæses igen. En undtagelse, der forlader `OnWorldPermissionsChanged` uden at blive fanget, giver også en `TrapException` i loggen, men i det tilfælde fortsætter scriptene med at køre.

Fordel krævende beregninger over flere billeder, og undgå lange løkker over spillere eller objekter i scenen. Props og avatarer har højst 50 ms pr. kald og omkring 50 ms beregningstid pr. sekund. Verdener har 200 ms pr. kald og omkring 200 ms pr. sekund (se [Grænser](limits.md#compute-budget)).

### Hvorfor kaster et tekstur-, shader- eller fysikkald en undtagelse? [#an-exception-from-a-texture-shader-or-physics-call]

En ekstra kontrol har afvist argumenterne. Kontrollerne afviser teksturer på over 16384 pixels pr. side eller 1 GiB, teksturer, der ikke er initialiseret, globale shaderværdier uden præfikset `_CCK`, `_AudioTexture` eller `_Udon`, tyngdekraft over 1000 og værdier, der ikke er endelige tal. Brug værdier inden for de grænser, der står under [Grænser](limits.md#guards).

### Hvorfor stopper en fejl i ét script andre scripts' `Update`? [#one-scripts-error-stops-other-scripts-update]

Spillet kalder `Update` (og de andre hændelser pr. billede) på alle aktiverede scriptkomponenter i indholdet i én gennemgang, efter hinanden. Du kan ikke styre rækkefølgen (`[DefaultExecutionOrder]` har ingen virkning, se [Kørselsrækkefølge](events.md#execution-order)). En undtagelse, der forlader en scriptkomponents `Update` uden at blive fanget, afslutter gennemgangen for det pågældende billede. De scriptkomponenter, som spillet endnu ikke er nået til, får derfor heller ikke kaldt deres `Update`, og undtagelsen vises i loggen for hvert billede. Ret fejlen, der udløser undtagelsen, eller fang den i den `Update`, der fejler.

## Kørselsfejl uden meddelelser i loggen [#runtime-nothing-in-the-log]

### Hvorfor har scriptet ingen virkning, når intet skrives til loggen? [#the-script-silently-does-nothing]

Et kald har ingen virkning, og intet skrives til loggen. Tabellen viser de typiske årsager.

| Årsag | Kontrol |
| --- | --- |
| Kaldet er forbeholdt verdener, og scriptet er på en prop eller en avatar, hvor det kan kompileres, men kaldet har ingen virkning. | Se medlemmets statusmærke på siden i [typereferencen](api/types/) eller i [bindingskataloget](api/bindings-surface.mdx). |
| CCK-modulet indeholder API'et, men det har ingen virkning i spillet (`CVR.CVRClone`). | Se [API'er uden bindinger](api/not-exposed.md#in-the-module-but-not-callable). |
| Et kald, der er forbeholdt verdener, har returneret et objekt. Det er ikke `null`, så kontrollen for null accepterer det, og næste kald på objektet fejler eller påvirker et andet objekt. | Kontrollér indholdstypen før kaldet, da en kontrol af returværdien ikke fanger problemet. |
| Navnet på en hændelsesmetode er stavet forkert, så spillet aldrig kalder metoden. | Sammenlign navnet med listen under [Hændelser](events.md). Hændelsen for tilladelser hedder `OnWorldPermissionsChanged`. CCK's egne kommentarer nævner stadig et ældre navn, `OnPermissionsResult`, som aldrig bliver kaldt. |
| Målmetoden for en UnityEvent mangler `[ExternallyVisible]`. | Se [Hvorfor når kald fra UnityEvents ikke frem til scriptet?](#unityevent-calls-do-not-reach-the-script). |
| En ekstra kontrol har begrænset værdien. For eksempel udelader `Light.cullingMask` lag 13 til 15, og skyggeafstanden holdes inden for en fast grænse. | Se [Grænser](limits.md#guards). |
| Koden kører på en kopi, hvor ejerkontrollen afslutter metoden før tid. | Skriv `WasmUtils.GetOwnerContext()` til loggen på hver klient. |

Omslut kode, der kun giver mening i en verden, med `#if CVR_SCRIPTING_CONTEXT_WORLD`, så builds af props og avatarer udelader de kald, der ingen virkning har.

### Hvorfor holder en prop op med at reagere, når spilleren, der spawnede den, forlader instansen? [#a-prop-stops-responding-after-its-spawner-leaves]

Proppens ejer fastlægges, når hver kopi indlæses. Hvis proppen stadig er der, efter at spilleren, der spawnede den, har forladt instansen, kører alle tilbageværende kopier som `Other`. Kode, der kræver `Self`, kører derfor ingen steder, og `Prop.GetCurrentProp().GetSpawner()` er lig med `null` ved sammenligning. Håndtér `OnPlayerLeft` for spilleren, der spawnede proppen, og sæt proppen i bero som vist under [Scriptudvikling til props](prop-scripting.md#when-the-spawner-leaves).

## Serialisering efter et nyt build [#serialization-after-a-rebuild]

### Hvorfor nulstilles et offentligt felt efter et nyt build? [#public-field-reset-after-rebuild]

En værdi, du har angivet i Unitys Inspector, vender tilbage til standardværdien efter et CCK-build. Feltet er `public`, men har en type, som ikke understøttes. Det kan også være, at typen er din egen klasse eller struct, hvor et af felterne ikke understøttes (ét privat felt uden `[SerializeField]`, én automatisk implementeret egenskab eller ét felt af en type, der ikke understøttes, er nok til, at hele typen springes over). Skift til en understøttet type, markér din egen type med `[Serializable]` og `partial`, og ret dens felter (se [Serialisering](serialization.md#your-own-classes-and-structs)).

### Hvorfor mister et privat felt sin værdi fra Inspector? [#private-field-loses-its-inspector-value]

Et privat felt starter med sin standardværdi i spillet i stedet for den værdi, du angav i Inspector. Tilføj `[SerializeField]` ligesom i Unity. Attributten viser feltet i Inspector og overfører feltets værdi til buildet. `[WasmSerialized]` viser ikke i sig selv feltet i Inspector, men overfører blot den værdi, feltet har i editoren, når du bygger. Ingen af attributterne gemmer de værdier, scriptet ændrer under kørsel. Feltet vender tilbage til værdien fra buildet, hver gang indholdet indlæses. Brug derfor [fillageret](file-storage.md) til data, der skal bevares til næste besøg.

### Hvorfor bevarer et offentligt felt uventet sin værdi? [#public-field-unexpectedly-keeps-a-value]

Det omvendte tilfælde opstår, når et offentligt felt, der skulle bruges til tilstand under kørsel, bevarer sin værdi fra editoren, fordi offentlige felter serialiseres som standard. Tilføj `[NonWasmSerialized]` til feltet.

## Verdenstilladelser [#world-permissions]

### Hvorfor vises tilladelsesdialogen aldrig? [#the-permission-prompt-never-appears]

Spillet viser højst én tilladelsesdialog pr. indlæsning af en verden og ingen dialog, hvis anmodningen svarer til det valg, spilleren allerede har gemt for verdenen. Kontrollér følgende i rækkefølge.

1. Kontrollér, at scriptet er et verdensscript. I en prop eller en avatar har `WorldPermissions.Request` ingen virkning.
2. Kontrollér, at anmodningen foretages i `Start` eller senere. Spillet kan se bort fra en anmodning fra `Awake` eller fra det kald til `OnWorldPermissionsChanged`, verdenen modtager under indlæsning.
3. Kontrollér, at intet andet allerede har anmodet om tilladelser under samme besøg. Kun den første anmodning, der åbner dialogen, tæller.
4. Kontrollér, at spillerens tidligere svar ikke svarer nøjagtigt til din anmodning. Slet `WasmPermissions.json` i verdenens datamappe for at teste dialogen igen (se placeringen under [Verdenstilladelser](world-permissions.md#testing)).
5. Kontrollér, at `Request` ikke kastede en undtagelse. Et domæne i `HttpAllowedDomains`, der ikke begynder med `https://`, udløser `only https protocol is allowed in http api`.

### Hvorfor vises tilladelsesdialogen ved hvert besøg? [#the-prompt-appears-on-every-visit]

Spillerens gemte svar afviger fra din anmodning, så spillet spørger igen ved hvert besøg. Enten har spilleren slået noget fra, eller også svarer din `FileStorageStorageLimit` ikke til et af skyderens trin, så den gemte værdi aldrig kan passe. Anmod om et af trinene, f.eks. 64 KB, 1 MB eller 4 MB, og se [Verdenstilladelser](world-permissions.md#asking), hvis du kun vil spørge én gang.

### Hvorfor bliver `OnWorldPermissionsChanged` aldrig kaldt? [#onworldpermissionschanged-never-fires]

Metodens navn er stavet forkert (det hedder `OnWorldPermissionsChanged`), eller scriptet er på en prop eller i en kopi af en avatar hos en anden spiller, hvor metoden ikke bliver kaldt (kopien hos spilleren, der bruger avataren, modtager dog verdenens hændelse, se [Verdenstilladelser](world-permissions.md#props-and-avatars)). Metoden bliver heller ikke kaldt, når spilleren trykker på Ignore i dialogen. Både `void OnWorldPermissionsChanged()` og `void OnWorldPermissionsChanged(WorldPermissions granted)` virker, uanset om metoden er privat eller offentlig. Spillet kalder den én gang under indlæsning af verdenen, selv om intet script har anmodet om tilladelser. Brug enten ingen parametre eller præcis én parameter af typen `WorldPermissions`. Med enhver anden parametertype lykkes buildet stadig, men kaldet fejler med en ugyldig typekonvertering, hver gang hændelsen modtages.

### Hvorfor returnerer `Player.GetUserId()` værdien `00000000-0000-0000-0000-000000000000`? [#playergetuserid-returns-00000000-0000-0000-0000-000000000000]

Spilleren har ikke givet tilladelsen User Identity til denne verden, eller også læser scriptet værdien i det kald til `OnWorldPermissionsChanged`, der følger efter, at spilleren trykker på Apply. Her returnerer metoden stadig en værdi, der svarer til spillerens tidligere valg. Læs værdien ét billede senere.

## Fillager [#file-storage]

### Hvorfor kan kald til `FileStorage` kaste en undtagelse eller være uden virkning? [#filestorage-calls-throw-or-do-nothing]

I en prop eller en avatar har kaldene ingen virkning og returnerer tomme værdier uden en fejlmeddelelse. I en verden kaster de en undtagelse med teksten "File Storage API is currently not permitted.", indtil spilleren giver tilladelsen File Storage.

Flyt lagringen til et verdensscript, og lad scriptet afgøre, hvilken klient der gemmer. Kald `WorldPermissions.Request(...)` i `Start` i verdensscriptet, og brug først `FileStorage`, når `OnWorldPermissionsChanged` angiver `FileStorageApiAllowed`.

### Hvorfor giver det første forsøg på at gemme `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Spilleren har givet tilladelsen File Storage, men et forsøg på at skrive til en fil, der endnu ikke findes, kaster `ArgumentNullException`. Det samme gælder `ReadFile`, `GetFileSize` og `DeleteFile`, hvis filen med det angivne navn mangler. I det nuværende klientbuild sker dette, medmindre spilleren også har givet tilladelsen Read User Files (`FileStorageReadRawFiles`). Anmod om begge tilladelser, og kald `FileExists` før læsning. Fejlen opstår ikke i CCK's testtilstand i editoren, fordi CCK 4.0.3-Preview.2-WASM indeholder nyere kode til fillageret end spillet. [Fillager](file-storage.md#differences-in-the-current-game-build) beskriver alle forskellene.

### Hvorfor holder fillageret op med at gemme efter et stykke tid? [#saves-stop-working-after-a-while]

Et skrivekald kaster en undtagelse med teksten "The directory size limit was reach..." eller "The max file limit was reached...". Verdenens gemte filer ville sammen med deres filhoveder og spillets egen indeksfil overskride den lagerkvote, spilleren har valgt, eller verdenen har allerede 1000 filer. Overskriv filer, der ikke længere er brug for, med mindre data, og genbrug filnavne frem for at oprette nye filer (ved overskrivning tæller kun forskellen i størrelse, og `DeleteFile` kan ikke fjerne en gemt fil i det nuværende klientbuild). Hold dataene kompakte, eller anmod om en større lagerkvote med `WorldPermissions.Request`. Spilleren kan også have sænket lagerkvoten på verdenens Permissions-side.

### Hvorfor kan fillageret ikke finde en gemt fil igen? [#a-saved-file-cannot-be-found-again]

Filnavnet indeholder tegn uden for ASCII, som det nuværende klientbuild kan gemme, men ikke finde igen. En anden mulighed er, at to filnavne kun adskiller sig ved tegn, som Windows ikke tillader i filnavne (f.eks. `/`). Spillet fjerner de tegn, så navnene henviser til den samme fil. Brug korte filnavne med ASCII-tegn.

## Netværk [#networking]

### Hvorfor fejler `Networking.SendMessage` uden en fejlmeddelelse? [#networkingsendmessage-silently-fails]

Du sender en besked, og ingen af de andre klienter modtager den. Nyttedataene kan fylde mere end 8113 byte, eller køen kan overstige 256 KB. I begge tilfælde returnerer `Networking.WillMessageBeDropped(size)` værdien true (mål størrelsen med `BufferWriter.Position`, ikke `Length`). Beskederne kan også vente, fordi budgettet for kortvarig spidsbelastning er opbrugt, hvilket `Networking.NetworkCloggedPercentage()` viser. Alle id'er i `playerIds` kan tilhøre spillere, der har forladt instansen, eller listen kan kun indeholde dit eget id. Hvis du også forventer at modtage din egen besked, kræver det `loopback: true`. En sidste mulighed er, at modtagerens kopi af indholdet endnu ikke var indlæst, da beskeden ankom.

Alt efter årsagen kan du opdele nyttedataene i mindre dele, sende sjældnere, opdatere spillerlisten eller lade kopier, der indlæses senere, anmode om tilstanden. Alle reglerne står under [Netværk](networking.md).

### Hvorfor kommer beskeder fra en avatar aldrig frem? [#messages-from-an-avatar-never-arrive]

I det nuværende klientbuild kan kopien hos spilleren, der bruger avataren, ikke udveksle beskeder med de andre kopier, fordi den får en anden netværksadresse. Placér netværkslogikken i en prop, som avataren spawner. [Netværk](networking.md#avatar-scripts) forklarer årsagen.

### Hvorfor kører hændelsesmetoderne på den forkerte klient? [#handlers-run-on-the-wrong-client]

Logik, der kun skulle køre på én klient, kører på alle klienter eller slet ingen. Alle klienter kører det samme script, og din kode afgør, hvilken spiller der styrer tilstanden. Hvis du bruger betingelsen `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, kører koden ingen steder. I det nuværende klientbuild returnerer `GetInstanceOwner()` et objekt, der ikke repræsenterer en rigtig spiller, så sammenligningen er falsk på alle klienter.

Vælg selv den styrende spiller. Lad hver klient vælge spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`, så alle når frem til samme spiller, og afslut metoden med det samme, medmindre den valgte spiller er `LocalPlayer.PlayerObject`. Når klienten modtager tilstand over netværket, skal den kun acceptere den fra den styrende spiller. [Netværk](networking.md#authority-patterns) viser hjælpemetoden og håndteringen af spillere, der tilslutter sig eller forlader instansen. Brug i et propscript betingelsen `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, så spilleren, der spawnede proppen, får styringen.

## UnityEvents [#unityevents]

### Hvorfor når kald fra UnityEvents ikke frem til scriptet? [#unityevent-calls-do-not-reach-the-script]

En knap udløser hændelsen, uden at metoden i scriptet kører. Tabellen viser de mest almindelige årsager.

| Årsag | Løsning |
| --- | --- |
| Metoden mangler `[ExternallyVisible]`. | Tilføj attributten. CCK lægger stadig kaldet om under build uden attributten, men scriptet finder aldrig metoden. |
| Metoden er ikke `public`. | Gør metoden offentlig. |
| Metoden har flere parametre. Kald til faste hændelseslyttere overfører højst ét argument. | Brug ét argument af typen `int`, `float`, `string`, `bool` eller `Object`, eller ingen argumenter. |
| CCK har ikke lagt kaldet om under build. | Byg igen gennem CCK, og søg efter målet i linjerne med `[RewireUnityEvents]` i Console. |

[Omlægning af Unity-hændelser](unity-events-rewiring.md) forklarer omlægningen, og hvad linjerne i Console betyder.

## Fejlrapporter [#asking-for-help]

Når du rapporterer en fejl, skal du angive versionerne af CCK og Unity, de indstillinger, du har ændret i `CCKWasmProjectDescriptor`, og den nøjagtige fejllinje fra Unitys Console (ved fejl under build) eller `Player.log` (ved kørselsfejl, se loggens placering under [Kompileringsfejl og fejlfinding](errors-and-debugging.md#where-the-log-is)). Et minimalt script, der genskaber fejlen, letter undersøgelsen. Sammenlign det gerne med et af [eksemplerne](/wasm/examples/).

## Relaterede sider [#related]

[Tilladelser og adgangskontrol](permissions.md) beskriver, hvilke objekter et script må tilgå. [Verdenstilladelser](world-permissions.md) gennemgår tilladelsesdialogen og spillerens svar. [Fillager](file-storage.md) beskriver fillagerets særlige forhold, og [Omlægning af Unity-hændelser](unity-events-rewiring.md) forklarer, hvordan kald til faste hændelseslyttere når frem til et script.
