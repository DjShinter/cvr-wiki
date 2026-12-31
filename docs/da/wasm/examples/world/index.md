---
title: WASM-eksempler i verdenskontekst
description: "Hvilke yderligere muligheder et WASM-script i en verden har i forhold til en prop, hvilke begrænsninger der stadig gælder, og alle spileksemplerne."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Verdensscripts har flest muligheder. Ud over alt det, der er tilgængeligt i props, har de adgang til `FileStorage` (med spillerens tilladelse), `WorldPermissions`, `WorldSettings`, oprettelse af objekter under kørsel og de Unity-typer, der er forbeholdt verdener. De kan ændre ethvert objekt i verdenens egen scene. De fleste spil hører hjemme i en verden, fordi de har brug for at gemme fremskridt og dele tilstanden mellem alle spillere.

## Muligheder for verdensscripts [#what-world-scripts-can-do]

Et verdensscript kan alt det, som et propscript kan. Det omfatter allerede at flytte den lokale spiller og justere spillerens bevægelsesindstillinger via `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` m.fl.), at få spilleren til at respawne med `LocalPlayer.Respawn()` og at flytte portaler med `Portal.SetPosition` og `SetRotation`. Følgende muligheder er forbeholdt verdener.

Med `FileStorage` kan scriptet gemme data for hver spiller i den enkelte verden. Spilleren skal give tilladelsen `FileStorageApiAllowed`, og i det aktuelle klientbuild kræves desuden `FileStorageReadRawFiles` for at oprette en ny fil. `WorldPermissions.Request(...)` beder spilleren om adgang til identitetsoplysninger, fillager eller HTTPS, og `OnWorldPermissionsChanged` oplyser om spillerens valg. `WorldSettings.SetPropVisibility` og `WorldSettings.SetPlayerVisibility` fungerer. I CCK's udgave af `WorldSettings` står `SetPropUsability`, `SetPenVisibility` og `SetPenUsability` kun i en kommentar. De er derfor hverken tilgængelige i Unity eller i scriptmodulet, og et script, der kalder dem, kan ikke kompileres. `World.GetCurrentWorld()` findes, men i det aktuelle klientbuild udløser metoden en undtagelse (spillets log viser `NotImplementedException`). Det samme gælder `Name` og `ContentId`.

Et verdensscript kan læse og ændre ethvert objekt i verdensscenen, oprette objekter med `Instantiate`, `AddComponent`, `new GameObject()` og `new Material(...)` samt bruge `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` og `RenderParams`.

Et verdensscript kan også ændre spillerens input. I en metode med navnet `OnInputReady()` erstatter de værdier, du angiver med `CVRInput.Set*`, spillerens input for det pågældende billede. Uden for `OnInputReady` og i props og avatarer har ændringerne ingen virkning.

## Begrænsninger for verdensscripts [#what-world-scripts-still-cannot-do]

Et verdensscript kan ikke ændre props eller avatarer, selv om de befinder sig i verdenen. De tilhører andre spillere, og et forsøg på at ændre dem udløser en undtagelse med en besked om, at objektet ikke er dit eget indhold. Fjernelse af props er en undtagelse. `prop.Destroy()` sletter en prop, som den lokale spiller har spawnet, og skjuler andre spilleres props udelukkende på den lokale klient, ligesom ved valg af Hide i menuen. Et verdensscript kører på alle klienter, så hvis alle klienter foretager kaldet, fjernes proppen for alle ([CVR-API](/wasm/api/cvr-bindings/#prop)). Scriptet kan heller ikke flytte en anden spiller. Hver klient kan kun flytte sin egen lokale spiller, så send en besked, og lad den anden spillers klient selv flytte spilleren.

Scriptet kan hverken oprette portaler eller spawne props, og det har kun adgang til filsystem og netværk gennem `FileStorage` og `Networking`. Blandt verdenstilladelserne findes HTTPS Requests, men det aktuelle CCK-modul har intet API, som scripts kan bruge til at sende disse anmodninger. `[DefaultExecutionOrder]` kan kompileres, men har ingen virkning i det aktuelle CCK og bestemmer derfor ingen kørselsrækkefølge, heller ikke for dine egne scripts. Kald det ene script fra det andet, hvis rækkefølgen har betydning.

## Anbefalede fremgangsmåder [#patterns-that-work]

Bed om tilladelser én gang i `Start`, og håndtér dem i `OnWorldPermissionsChanged`, som kører med de gemte valg, når verdenen indlæses, og igen, hver gang spilleren anvender nye valg.

Lad én spiller styre den fælles tilstand for f.eks. point, tur eller spilfase. `Networking.GetInstanceOwner()` egner sig ikke til det i det aktuelle klientbuild, da metoden ikke returnerer en reel spiller. Lad derfor hver klient vælge spilleren med det laveste netværks-id fra `Player.GetAllPlayers()`, så alle vælger den samme spiller (se hjælpefunktionen under [Netværk](/wasm/networking#authority-patterns)). Kontrollér for hver modtaget besked, at afsenderen er den forventede styrende spiller. Pak beskeder med `BufferWriter`, og læs dem med `BufferReader`. Én mærkebyte efterfulgt af nogle få værdier fylder mindre end JSON og giver mere forudsigelige data.

`FileStorage.WriteFile` skriver hele filen om, så gem kun ved væsentlige hændelser eller efter et tidsinterval og aldrig for hvert billede. Opdatér på samme måde kun teksten i HUD'en, når tilstanden ændrer sig. Nulstil ændringerne på spilleren med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`, når spillet slutter.

## Typiske fejl [#common-mistakes]

Undgå arbejde uden en fast øvre grænse i en enkelt hændelse, f.eks. at gennemgå lange spillerlister eller oprette store midlertidige objekter for hvert billede. Hvert kald til scriptet har et tidsbudget på mellem 10 og 200 ms i en verden. Overskrider kaldet budgettet, bliver det afbrudt, og spillet skriver en fejl i loggen. Siden om [grænser](/wasm/limits/) angiver værdierne, og [ydeevne](/wasm/performance/) forklarer, hvordan scriptet kan holde sig inden for dem.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` og `OnGUI` kaldes aldrig. Unitys `[RuntimeInitializeOnLoadMethod]` og CCK's `[WasmRuntimeInitializeOnLoadMethod]` er ikke tilgængelige for scripts og kan ikke kompileres, så placér opstartskoden i `Awake` eller `Start`.

`Time.time` tæller sekunder siden spillets start og kan derfor ikke bruges til tidsmåling på tværs af sessioner eller til sammenligning mellem klienter. Brug `DateTimeOffset.UtcNow`, som giver scripts den aktuelle UTC-tid.

## Test af verdensscripts [#testing-world-scripts]

Build & Test i CCK's builder indlæser verdenen på din egen klient. Det er tilstrækkeligt til at teste logik for én spiller, gemmefiler og anmodningen om tilladelser. Upload verdenen, og tilslut en anden klient til samme instans (en anden spiller eller en ekstra konto) for at teste netværksfunktioner. Slet verdenens mappe under `%LOCALAPPDATA%\ChilloutVR\WorldData\` for at nulstille gemmefiler og valg af tilladelser som beskrevet i [05: Notesblok med fillager](../05-file-storage-notepad.md). Build & Test bruger sit eget verdens-id og har derfor en anden mappe end den uploadede verden.

## Spileksempler i dette afsnit [#examples-in-this-section]

| Eksempel | Indhold |
|---------|---------------|
| [Klikspil](/wasm/examples/world/clicker/) | Spil med én knap og løbende optjening med oplåsningsgrænser. |
| [Passivt spil](/wasm/examples/world/idle/) | Tidsbaseret optjening af ressourcer med fremskridt offline. |
| [Visuel roman](/wasm/examples/world/visual-novel/) | Forgrenet dialogtræ med gradvis visning af teksten. |
| [Turbaseret spil](/wasm/examples/world/turn-based/) | Spil på et gitter for to spillere, hvor én styrende spiller kontrollerer hvert træk. |
| [Rollespil](/wasm/examples/world/rpg/) | Spilværdier, niveaustigning, lagring og indlæsning for én spiller. |
| [Netværksbaseret rollespil](/wasm/examples/world/networked-rpg/) | Version for flere spillere, hvor én spiller styrer gruppen. |

## Relaterede sider [#related]

Siden om [tilladelser](/wasm/permissions/) gennemgår adgangsmodellen, og [verdenstilladelser](/wasm/world-permissions/) beskriver de valg, spilleren foretager. Læs om gemte data under [fillager](/wasm/file-storage/) og om beskeder mellem klienter under [netværk](/wasm/networking/).
