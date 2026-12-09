---
title: Fejlfinding
description: De mest almindelige fejl under build og kørsel af CVR WASM-scripts med symptomer, årsager og løsninger.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Fejlene på denne side er blandt dem, der oftest opstår under udvikling af CVR WASM-scripts. For hver fejl står der, hvordan den viser sig, hvad den skyldes, og hvad der skal ændres. Afsnittene dækker fejl under build i Unity og ved publicering med CCK, fejl under kørsel i CVR og fejl i scriptets håndtering af tilladelser, serialisering, netværk og lagring.

[Kompileringsfejl og fejlfinding](errors-and-debugging.md) gennemgår alle validatorens id'er og de årsager, C#-kompileringsfejl kan have i ChilloutVR. Siden viser også, hvor spillets log ligger, og hvilke linjer du skal søge efter.

## Fejl under build [#build-time]

### Hvorfor bliver det første CCK-build stående ved »Installing...«? [#first-cck-build-hangs-at-installing]

Ved det første build kan statusbjælken blive stående ved »Installing .NET SDK« eller »Installing WASI SDK« i mere end et par minutter. CCK henter .NET SDK, WASI SDK og CCK's WASM-modul til `ChilloutVR/CVRBuildTools/` i den lokale mappe til programdata, så en vis ventetid er normal. Lad det første build køre færdigt, så de næste builds kan genbruge filerne fra cachen. Hvis hentningen faktisk er gået i stå, så slet de ufuldstændige mapper `local-dotnet/` og `wasi-sdk/`, og byg igen. Så henter `WasmBuildUtility.EnsureDotnetInstalled` filerne på ny.

### Hvorfor opstår `error CS0103` i en underklasse af WasmBehaviour? [#error-cs0103-inside-a-wasmbehaviour-subclass]

I Console viser Unity `The name 'Foo' does not exist in the current context` for en type, selv om den er importeret. WASM-publiceringen bruger `Microsoft.NET.Sdk` og kompilerer mod adapterbibliotekerne i CCK's WASM-modul. Hvis koden bruger en type, der kun findes i den fulde `UnityEngine`-DLL, f.eks. `UnityEngine.Application`, kan Unity-editoren derfor godt kompilere den, selv om dotnet publish melder fejl. Fjern brugen af typen, eller erstat den med en type, der har en binding. [API'er uden bindinger](api/not-exposed.md) viser, hvilke bindinger der mangler.

### Hvorfor finder dotnet publish ikke målframeworket (`error NETSDK1005`)? [#error-netsdk1005-no-matching-frameworks]

Når dotnet publish melder fejl om målframeworket, skyldes det, at den installerede .NET-version afviger fra den faste version i `WasmBuildUtility.DotnetVersion` (`10.0.100-preview.5.25277.114` i den nuværende CCK). Slet mappen `local-dotnet` under `CVRBuildTools`, og lad buildet installere den angivne version på ny.

### `WasmCompilationException: Failed To Compile Wasm` [#wasmcompilationexception-failed-to-compile-wasm]

Når CCK-buildet afbrydes med denne undtagelse, står der en eller flere linjer med `error` umiddelbart ovenover, som regel med `error CS*`. Undtagelsesteksten angiver også afslutningskoden fra `dotnet publish` og gengiver hele outputtet bortset fra advarslerne. Undtagelsen betyder, at scriptet ikke kan kompileres til WASM, så rul op til fejllinjerne i Console, og ret fejlene. Typiske årsager er et API uden binding (se ovenfor), en generisk metode, der kræver refleksion og derfor ikke kan opløses med `IlcDisableReflection=true`, eller en `async void`-metode, hvor en `Task` fortsætter, efter at `Update` eller en hændelsesmetode er afsluttet.

### Hvorfor melder ILC fejl om refleksion? [#ilc-complains-about-reflection]

Hvis ILC behandler advarslerne `IL2026`, `IL3050` eller `IL3002` om »Using dynamic code« som fejl, kræver noget af koden refleksion under kørsel, og standardprojektfilen csproj slår refleksion fra med `<IlcDisableReflection>true</IlcDisableReflection>`. Fjern helst den kode, der kræver refleksion, da Unity-bindingerne næsten aldrig har brug for den. Du kan også sætte `CCKWasmProjectDescriptor.enableReflection = true`, men det gør modulet betydeligt større.

## Kørselsfejl i spillets log [#runtime-errors-visible-in-the-cvr-log]

Når en binding sender en undtagelse videre til scriptet, skriver værten også `<import> threw <Type>, dispatching to the wasm module to handle.` til spillets log. Loglinjen angiver dermed navnet på importen, f.eks. `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.` [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Scriptet forsøger at skrive til et objekt uden for indholdets eget rodobjekt, f.eks. til en anden spillers avatar eller fra et propscript til et objekt i verdenen. Scriptet kan læse fra eksterne objekter, men for at skrive skal det have en reference til et underobjekt af sit eget rodobjekt. Hvis målets adgangsområde er `None`, er objektet en del af et prefabasset. Brug i så fald en instans i scenen.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.` [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Kald som `Prop.Destroy` virker kun på ejerens klient. For en prop er ejeren den spiller, der spawnede proppen. Kontrollér `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` før kaldet, eller send en netværksbesked til ejeren, så ejerens klient kan foretage kaldet.

### Hvorfor kaster alle Unity-kald i et avatarscript en undtagelse? [#every-unity-call-throws-in-an-avatar-script]

Avatarscriptet kaster `WasmAccessDeniedException` med teksten »this script runs as None«, også ved læsning af værdier som `transform.position`, selv om scriptet virker i CCK's testtilstand og i props. Klienten tildeler avatarens rodobjekt `None` som både objektkontekst og ejerkontekst, og ingen adgangsmaske accepterer `None` (se [Tilladelser og adgangskontrol](permissions.md#layer-2-the-script-context)). I det nuværende klientbuild kan problemet ikke løses fra scriptet. Begræns avatarens logik til kald uden adgangskontrol, eller flyt logikken til en prop eller en verden.

### Hvorfor har scriptet ingen virkning, og hvorfor logges der intet om kaldet? [#the-script-silently-does-nothing]

Kaldet har ingen virkning og efterlader ingen besked i loggen. Tabellen viser de typiske årsager.

| Årsag | Kontrol |
| --- | --- |
| Funktionen er forbeholdt verdener, men scriptet kører på en prop eller en avatar. Proplinkeren mangler funktionen, så importen er erstattet af en tom stub. | Se [Bindingskataloget](api/bindings-surface.mdx) og [Arkitektur](architecture.md#what-only-the-world-linker-has). |
| Funktionen har slet ingen binding i det nuværende klientbuild. | Søg efter typens bindingsklasse i spillet, f.eks. `WasmScripting.Bindings.UnityEngine.TransformLinks`. Se også i kompatibilitetsklassen `WasmScripting.Bindings.Legacy2022.Legacy2022Links` og i CVR's bindingsklasser, f.eks. `PlayerBindings`. |
| Kun nogle af metodens overbelastninger har bindinger til props og avatarer, og scriptet kalder en anden. I det nuværende klientbuild gælder det `new Texture2D(...)` og `Graphics.DrawMeshInstanced`. For hver af dem har props kun adgang til den overbelastning, som kompatibilitetsimporterne til Unity 2022 tilføjer. | Statusmærket for medlemmet i [typereferencen](api/types/) angiver, hvilken overbelastning der virker. |
| CCK-modulet erklærer API'et, men spillet har ingen binding til det (`CVR.CVRClone`). | Se [API'er uden bindinger](api/not-exposed.md#in-the-module-but-not-callable). |
| Et kald til en stub med et objekt som returtype giver referencen `0`, som ikke er null. Kontrollen for null accepterer derfor referencen, og næste kald på den kan fejle eller ramme et andet objekt. | Kontrollér indholdstypen før kaldet, da en kontrol af returværdien ikke fanger problemet. |
| Navnet på en hændelsesmetode stemmer ikke nøjagtigt overens med et navn i `UnityEvents` eller `GameEvents`. | Brug `OnWorldPermissionsChanged` frem for `OnPermissionsResult`. |
| CCK har ikke omlagt et kald til en fast hændelseslytter i en UnityEvent. | Kontrollér, at målet er en underklasse af `WasmBehaviour`, og byg igen. |
| En ekstra kontrol har begrænset værdien. For eksempel udelader `Light.cullingMask` lag 13 til 15, og skyggeafstanden holdes inden for en fast grænse. | Se [Grænser](limits.md#guards). |

Kontrollér hændelsesnavnene mod enumtyperne `WasmScripting.Enums.UnityEvents` og `GameEvents` og kaldene mod bindingslisterne. Omslut kode, der kun må køre i verdener, med `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Hvorfor vises `TrapException` i loggen? [#trapexception-in-the-log]

Enten har kaldet overskredet sit beregningsbudget, eller også har gæsten udløst en WASM-trap ved at tilgå hukommelse uden for de tilladte grænser, nå en unreachable-instruktion eller kaste en ubehandlet undtagelse. Hvis det sker under indlæsning eller oprettelse af en scriptkomponent, markerer værten VM'en som gået ned, og den kører ingen flere hændelsesmetoder. Sker det under en senere hændelse, skriver værten fejlen til loggen, mens VM'en fortsætter. En budgetoverskridelse i `Update` gentager sig derfor for hvert billede.

Fordel krævende beregninger over flere billeder, undgå lange løkker over spillere eller objekter i scenen, og fang forventede undtagelser i hændelsesmetoderne. Props og avatarer har et budget på højst 50 ms pr. kald og 50 ms beregningstid pr. sekund, mens verdener har 200 ms pr. kald og 200 ms pr. sekund (se [Grænser](limits.md#compute-budget)).

### Hvorfor giver et tekstur-, shader- eller fysikkald `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

En ekstra kontrol har afvist argumenterne. Kontrollerne afviser teksturer over 16384 pixels eller 1 GiB, teksturer, der ikke er initialiseret, globale shaderegenskaber uden præfikset `_CCK`, `_AudioTexture` eller `_Udon`, tyngdekraft over 1000 eller værdier, der ikke er endelige. Brug værdier inden for de grænser, der står på siden [Grænser](limits.md#guards).

### Hvorfor bliver `OnWorldPermissionsChanged` aldrig kaldt? [#onworldpermissionschanged-never-fires]

Hvis scriptet ikke reagerer, når brugeren slår en tilladelse til eller fra i CVR's brugerflade, stemmer metodenavnet enten ikke nøjagtigt overens med navnet i enumtypen, eller også er metoden statisk eller har parametre. Metoden må gerne være privat, da søgningen bruger `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, men den må ikke have parametre. Kontrollér, at signaturen er præcis `void OnWorldPermissionsChanged()`.

## Ændret adfærd under kørsel uden fejlmelding efter nyt build [#runtime-silent-behaviour-changes-after-rebuild]

### Hvorfor vender et offentligt felt tilbage til standardværdien efter et nyt build? [#public-field-reset-after-rebuild]

En værdi, du har angivet i Inspector, vender tilbage til standardværdien efter et CCK-build, selv om feltet er `public`. Enten understøttes feltets type ikke, eller også mangler klassen, der indeholder feltet, attributten `[WasmSerialized]`. Skift til en understøttet type (se [Serialisering](serialization.md)), eller tilføj `[WasmSerialized]` til klassen, hvis det er en type, du selv har defineret.

### Hvorfor nulstilles et privat felt, hver gang scriptet indlæses? [#private-field-resets-on-every-load]

En privat tæller eller cache, der skulle bevare sin værdi mellem indlæsninger, starter igen ved 0, fordi private felter som standard ikke serialiseres. Tilføj `[WasmSerialized]` til feltet.

### Hvorfor bevarer et offentligt felt uventet sin værdi? [#public-field-unexpectedly-persists]

En værdi, der angiver brugerfladens tilstand, eller en tæller til fejlfinding bevarer sin værdi, fordi offentlige felter serialiseres som standard. Tilføj `[NonWasmSerialized]` til feltet.

## Netværk [#networking]

### Hvorfor fejler `Networking.SendMessage` uden en fejlmeddelelse? [#networkingsendmessage-silently-fails]

Når du kalder `Networking.SendMessage(...)`, modtager ingen af de andre klienter beskeden. Det kan skyldes, at nyttedataene fylder mere end 8113 byte, eller at køen overstiger 256 KB. I begge tilfælde returnerer `Networking.WillMessageBeDropped(size)` værdien true. Budgettet for kortvarig spidsbelastning kan også være opbrugt. Kontrollér procenten med `Networking.NetworkCloggedPercentage()`, og begræns afsendelsen, så længe tallet er højt. Det kan også være, at alle id'er i `playerIds` tilhører spillere, der har forladt instansen, eller at listen kun indeholder dit eget id. Hvis afsenderen selv skal modtage en besked, der sendes til alle, kræver det `loopback: true`.

Alt efter årsagen kan du dele nyttedataene op, sende sjældnere eller opdatere spillerlisten. Alle regler for, hvornår beskeder kasseres, står under [Netværk](networking.md).

### Hvorfor kører hændelsesmetoderne på de forkerte klienter eller slet ikke? [#handlers-fire-on-the-wrong-client]

Logik, der kun skulle køre på én klient, kører på alle klienter eller slet ingen. Klienterne kører det samme script, så det er scriptets kode, der afgør, hvilken spiller der styrer tilstanden. Hvis koden kun kører, når `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, er betingelsen falsk på alle klienter, fordi `GetInstanceOwner()` i det nuværende klientbuild er en pladsholder, som ikke returnerer en gyldig reference til en spiller.

Lad hver klient vælge spilleren med lavest netværks-id fra `Player.GetAllPlayers()`, så alle vælger den samme styrende spiller, og afslut metoden med det samme, hvis den valgte spiller ikke er `LocalPlayer.PlayerObject`. Når klienten modtager tilstand over netværket, skal den kun acceptere den fra den styrende spiller. Hjælpemetoden og håndteringen af spillere, der tilslutter sig eller forlader instansen, er beskrevet under [Netværk](networking.md#authority-patterns). Brug i et propscript betingelsen `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, så spilleren, der spawnede proppen, får styringen.

## Fillager [#file-storage]

### Hvorfor kan kald til `FileStorage` kaste en undtagelse eller være uden virkning? [#filestorage-calls-throw-or-do-nothing]

I et script på en prop eller en avatar er funktionerne kun til stede som tomme stubbe, så kaldene hverken har nogen virkning eller kaster en undtagelse. I et verdensscript kaster funktionerne en undtagelse med teksten »File Storage API is currently not permitted.«, indtil brugeren giver tilladelsen `FileStorageApiAllowed`.

Flyt den kode, der bruger fillageret, fra avatar- eller propscriptet til et verdensscript, og lad verdensscriptet afgøre, hvilken klient der gemmer. Kald `WorldPermissions.Request(...)` én gang i `Start` i verdensscriptet, og foretag kun kald til `FileStorage`, hvis `CurrentPermissions.FileStorageApiAllowed` er sand.

### Hvorfor kaster fillageret `ArgumentNullException`, første gang det gemmer en fil? [#the-first-save-throws-argumentnullexception]

Selv om brugeren har givet adgang til fillageret, kaster et forsøg på at skrive til en fil, der endnu ikke findes, `ArgumentNullException`. Det samme gælder `ReadFile`, `GetFileSize` og `DeleteFile`, hvis filen med det angivne navn mangler. I det nuværende klientbuild giver et opslag efter en fil, der endnu ikke findes, et tomt resultat, medmindre brugeren også har givet tilladelsen `FileStorageReadRawFiles`. Anmod om `FileStorageReadRawFiles = true` sammen med `FileStorageApiAllowed`, og kontrollér `FileExists`, før scriptet læser filen. Fejlen opstår ikke i CCK's testtilstand i editoren, fordi CCK 4.0.3-Preview.2-WASM indeholder nyere kode til fillageret end klientbuildet. Alle forskellene er beskrevet under [Fillager](file-storage.md#differences-in-the-current-game-build).

### Hvorfor afviser fillageret skrivning, når verdenen nærmer sig sin kvote? [#quota-exceeded]

Når verdenen nærmer sig sin lagerkvote, afviser fillageret skrivning, hvis den ville bringe det samlede antal byte i mappen `LocalStorage` over `FileStorageStorageLimit`, eller hvis verdenen allerede har 1000 filer. Slet filer, før scriptet skriver igen, eller anmod om en højere kvote ved at kalde `WorldPermissions.Request` igen med en større værdi for `FileStorageStorageLimit`.

## Omlægning af Unity-hændelser [#unityevent-rewiring]

### Hvorfor når kaldet til en fast hændelseslytter ikke frem til scriptet? [#persistent-call-doesnt-reach-the-script]

Knappen i Unity udløser hændelsen, uden at metoden kører i WASM. Tabellen viser de mest almindelige årsager.

| Årsag | Løsning |
| --- | --- |
| Kaldet til den faste hændelseslytter peger stadig på typen `WasmBehaviour` og ikke på den type, der erstatter den under kørsel. Kontrollér målet i Inspector efter build. Der skal stå `WasmRuntimeBehaviour`. | Byg igen med CCK, så kaldet bliver lagt om på ny. |
| Metoden i scriptet er ikke `public`, men omlægningen forudsætter, at metoden er offentlig. | Gør metoden offentlig. |
| Metoden har flere parametre, og CCK kan kun lægge kald om til metoder med én parameter eller uden parametre. | Pak argumenterne i en struct, og send den som ét argument i form af en streng eller en række byte. |

## Fejlrapporter [#asking-for-help]

Når du rapporterer en fejl, skal du angive versionerne af CCK og Unity, de indstillinger, du har slået til eller fra i `CCKWasmProjectDescriptor`, og den nøjagtige fejllinje. Hent linjen i Console ved fejl under build og i `Player.log` ved fejl under kørsel. [Kompileringsfejl og fejlfinding](errors-and-debugging.md#where-the-log-is) viser, hvor loggen ligger. Et minimalt script, der genskaber fejlen, letter undersøgelsen. Vedlæg det gerne som en diff mod et af [eksemplerne](/wasm/examples/).

## Relaterede sider [#related]

[Tilladelser og adgangskontrol](permissions.md) beskriver opdelingen mellem de to linkere og de tilhørende adgangskontroller. Læs under [Verdenstilladelser](world-permissions.md), hvordan et script anmoder om tilladelser, og hvordan brugeren godkender dem. [Omlægning af Unity-hændelser](unity-events-rewiring.md) gennemgår, hvordan CCK lægger kald til faste hændelseslyttere om.
