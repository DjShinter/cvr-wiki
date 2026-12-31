---
title: Exempel
description: Sex WASM-exempel som bygger vidare på varandra, från loggning till nätverkssynkroniserat tillstånd, samt exempel per kontext för avatarer, props och världar och porteringar från UdonSharp.
tags: [wasm, examples]
sourceHash: "3527be6aa954"
---

Här finns sex kompletta skript som visar vanliga användningsområden för CVR WASM, från enkel loggning till tillstånd som delas av alla spelare i en instans. Dessutom finns exempel per kontext för avatarer, props och världar samt [porteringar från UdonSharp](/wasm/examples/ports/) för skapare som tidigare arbetat med VRChat. Alla exempel är avsedda för CCK 4.0.3-Preview.2-WASM och har kontrollerats mot spelbuilden public-scripting 27800895.

## Användning av exemplen [#how-to-use-an-example]

1. Importera CCK med paketet `CVR.CCK.Wasm` i Unity-projektet.
2. Kopiera exempelskriptet till projektets mapp `Assets/`. Varje skript finns också under `/assets/examples/` och kan hämtas via länken på respektive sida.
3. Lägg till komponenten på ett GameObject i världen, propen eller avataren enligt sidans scenkonfiguration.
4. Fyll i fälten i Inspector (etiketter, knappar, transformkomponenter och arrayer med kontrollpunkter) och koppla eventuella knappar till skriptets metoder.
5. Bygg med CCK och testa i spelet enligt sidans testavsnitt.

Exemplen behöver ingen `CCK Wasm Project Descriptor`. När CCK bygger innehållet kompileras varje `WasmBehaviour` som finns i innehållet till en gemensam modul. Lägg bara till projektbeskrivaren på innehållets rotobjekt när ytterligare skriptfiler ska kompileras, preprocessorsymboler ska anges eller Enable Debugging eller Enable Reflection ska aktiveras.

## Exempelöversikt [#the-examples]

Varje exempel bygger vidare på föregående exempel. För nybörjare inom WASM-skript är det därför lämpligt att gå igenom dem i ordning.

| # | Exempel | Innehållstyp | Teknik |
| --- | --- | --- | --- |
| 01 | [Hej världen](/wasm/examples/01-hello-world/) | värld, prop | `Start`, `Update`, `OnDestroy`, `Debug.Log`, `Time.time`, `[WasmSerialized]` |
| 02 | [Klickräknare](/wasm/examples/02-click-counter/) | värld | Anrop av skriptmetoder från en knapp i gränssnittet, `[ExternallyVisible]`, `TextMeshProUGUI` |
| 03 | [Tidsstyrd rörelse](/wasm/examples/03-timed-animator/) | värld, prop | Transformanimering via `Update`, metoder som kan anropas från knappar och skrivning till objekt inom skriptets eget innehåll |
| 04 | [Tävlingssystem med varvräkning](/wasm/examples/04-racing-system/) | värld | Samverkan mellan två skript, `OnPlayerTriggerEnter`, `LocalPlayer.PlayerObject`, validering av varv och HUD |
| 05 | [Anteckningsblock med fillagring](/wasm/examples/05-file-storage-notepad/) | värld | `WorldPermissions.Request`, `FileStorage`, `TMP_InputField` och fortsatt funktion när spelaren nekar behörighet |
| 06 | [Nätverkssynkroniserad räknare](/wasm/examples/06-networked-counter/) | värld | `Networking.SendMessage` och `OnReceiveMessage`, `BufferWriter` och `BufferReader`, skrivrätt för spelaren med lägst nätverks-ID och överlåtelse av skrivrätten i `OnPlayerJoined` och `OnPlayerLeft` |

## Exempel per kontext [#context-packs]

De mindre exempelskripten är grupperade efter innehållstypen de körs på: [avatar](/wasm/examples/avatar/), [prop](/wasm/examples/prop/) och [värld](/wasm/examples/world/).

## Porteringar från UdonSharp [#udonsharp-ports]

För projekt som ska flyttas från VRChat finns en [översikt över porteringarna](/wasm/examples/ports/) med fem paket från communityn (AAChair, OpenFlight, HnFClimbing, PlayerPicker och UdonChat) och [sex kodexempel från VRChat-dokumentationen](/wasm/examples/ports/snippets/) som har porterats till CVR WASM. Där framgår vad som går att återanvända och vad som behöver ändras.

## Förberedelser inför en build [#before-you-build]

Vid den första builden på en dator hämtas byggverktygen till `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, vilket tar en stund. Verktygen återanvänds vid senare builds.

Vilka anrop ett skript kan göra beror på var det körs. Världsskript har flest möjligheter. `FileStorage`, `WorldPermissions`, `WorldSettings`, `World`, skapande av objekt (`Instantiate`, `AddComponent`, `new GameObject()`, `new Material()`) och Unity-typer som `Graphics`, `ComputeShader` och `Input` fungerar bara i världar. Anropen kompileras även på props och avatarer, men får ingen effekt och returnerar standardvärden, vilket kan dölja ett fel. Avatarer är betydligt mer begränsade i den aktuella spelbuilden. Läs mer i [WASM-exempel för avatarer](/wasm/examples/avatar/).

Skrivning kan bara ske till objekt inom skriptets eget innehåll. Ett världsskript kan ändra objekt i världens scen och ett propskript kan ändra objekt under den egna propen. Försök att ändra andra objekt kastar ett undantag som anger orsaken. Reglerna beskrivs i [Behörigheter](/wasm/permissions/).

## Testning [#testing]

Build & Test i CCK:s byggverktyg bygger en värld eller avatar och öppnar den lokalt i ChilloutVR. Om spelet inte redan körs startas det. Det är det snabbaste sättet att testa de flesta exemplen. Props är undantaget. I den aktuella spelbuilden spawnar Build & Test inga props (ChilloutVR visar "Loading local test prop" utan att något objekt visas), så ladda upp propen och spawna den. Nätverkssynkroniserade exempel kräver en andra klient i samma instans (en annan spelare eller ett andra konto). Ladda därför upp innehållet och anslut till samma instans från båda klienterna. För props gäller att den andra spelaren måste vara vän med spelaren som spawnade propen eller ha innehållsfiltret Scripts för props inställt på Show. Annars körs skriptet inte på den andra spelarens klient. Utdata från `Debug.Log` och undantag från skript skrivs till spelloggen, som beskrivs i [Spelloggar](/logs/).

## Vidare läsning [#related]

Arbetsgången beskrivs i [Skriptarbete i WASM](/wasm/authoring/). I [Händelser](/wasm/events/) finns metodnamnen som kan definieras i skript, och [API-översikten](/wasm/api/) visar var typerna i exemplen finns dokumenterade.
