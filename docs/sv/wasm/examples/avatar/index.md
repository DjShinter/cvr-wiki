---
title: WASM-exempel för avatarer
description: "Vad WASM-skript på avatarer kan göra i den aktuella spelbuilden, vilka begränsningar som finns och vilka alternativa lösningar som fungerar."
tags: [wasm, examples, avatar]
sourceHash: "3f54925fe0f7"
---

Ett avatarskript körs på varje klient som läser in avataren och tillåter dess skript att köras, även utanför klienten för spelaren som bär avataren. Som standard tillåter innehållsfiltret Scripts bara att skriptet körs om avataren bärs av den lokala spelaren eller en vän, såvida spelaren inte väljer att visa avataren trots filtret (se [Vilka klienter kör skriptet](/wasm/runtime-lifecycle#who-runs-your-code)). I den aktuella spelbuilden är avatarskriptens möjligheter mycket begränsade. Nästan alla anrop som använder ett Unity-objekt misslyckas, även för avatarens egna barnobjekt. Läs nästa avsnitt innan skript läggs till på en avatar, eftersom de oftast fungerar bättre på en prop som fästs vid avataren.

## Aktuellt skriptstöd på avatarer [#what-runs-on-an-avatar-today]

I den aktuella spelbuilden (public-scripting 27823568) behandlar spelet avatarskript som ägarlösa och alla objekt som någon annans innehåll, även avatarens egna barnobjekt. Därför kastar varje anrop som läser från eller skriver till ett Unity-objekt ett undantag. Det gäller bland annat `transform.position`, `Time.time`, `GetComponent`, `GameObject.SetActive` och nästan alla andra Unity-medlemmar, samt CVR-anrop som `Player.GetUsername`, `Player.GetUserId`, `LocalPlayer.Respawn` och skrivmetoderna i `LocalPlayer.CharacterController`. Undantagsmeddelandet anger medlemmen och orsaken, exempelvis `requires Any owner context, this script runs as None.` vid läsning eller `requires Self scope, the target object is ExternalContent.` vid skrivning. Samma text visas i spelloggen.

Följande anrop fungerar fortfarande.

| Fungerar på avatarer | Kommentar |
| --- | --- |
| `Debug.Log`, `Debug.LogWarning`, `Debug.LogError` | Skriver till spelloggen. |
| `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()` och övriga läsmetoder i `Player`, `Avatar`, `AvatarPoint`, `Prop` och `Portal` | Inkluderar `Player.GetAllPlayers`, `GetRemotePlayers` och `GetNetworkId`. Undantagen är `GetUsername` och `GetUserId`. |
| `LocalPlayer.PlayerObject` och läsmetoderna i `LocalPlayer.CharacterController` | Skrivmetoderna kastar undantag. |
| Läsning av `CVRInput` | Ger alltid den lokala spelarens insignaler. |
| `Networking.SendMessage` och `Networking.OnReceiveMessage` | Fungerar med den begränsning som beskrivs nedan. |
| `WasmUtils.GetObjectContext()` | Returnerar `Avatar`. Värdet fastställs när CCK bygger skriptet. |
| `WasmUtils.GetOwnerContext()` | Returnerar `None` på alla klienter och kan därför inte skilja spelaren som bär avataren från övriga spelare. |

Jämför `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` för att identifiera spelaren som bär avataren. Båda anropen fungerar på avatarer.

Nätverkskommunikationen är begränsad. Spelet känner inte igen den egna avatarens kopia och kopiorna på andra spelares klienter som samma objekt. Meddelanden från klienten där avataren bärs når därför aldrig de andra kopiorna, och meddelanden till den klientens kopia kommer aldrig fram. Kopior på två betraktande spelares klienter kan däremot kommunicera med varandra. Hur kopiorna matchas beskrivs i [Nätverkskommunikation](/wasm/networking/#batching-and-flushing).

På varje sida i [Typreferensen](/wasm/api/types/) anges vilka medlemmar som fungerar på avatarer. Testa avatarskript i själva spelet också, utöver tester i redigeraren.

## Avsedd funktion för avatarskript [#what-avatar-scripts-are-meant-to-do]

CCK-modulen beskriver avatarskript som kan skilja spelaren som bär avataren (`Self`) från betraktare (`Other`) och ändra objekt på den egna avataren. Den aktuella spelbuilden tilldelar ännu ingen sådan kontext till avatarskript. Använd därför en prop för funktioner som ska synas eller synkroniseras över nätverket och begränsa avatarskript till anropen i tabellen ovan.

## Funktioner som saknas i avatarskript [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` och `World` fungerar bara i världar. På avatarer kompileras anropen men får ingen effekt och returnerar standardvärden. `OnWorldPermissionsChanged` körs aldrig på andra spelares kopior av en avatar. I den aktuella spelbuilden tar kopian på klienten där avataren bärs emot världens behörighetsval, men skriptet kan fortfarande varken begära behörigheter eller använda `FileStorage` (se [Världsbehörigheter](/wasm/world-permissions/#props-and-avatars)). Detsamma gäller skapande av objekt (`Instantiate`, `AddComponent`, `new GameObject()` och liknande) och Unity-typer som bara fungerar i världar, till exempel `Graphics`, `ComputeShader` och `Input`. Alla andra anrop som använder Unity-objekt kastar undantag enligt beskrivningen ovan, så begränsa avatarskript till anropen i tabellen.

Det finns inget API för lagring på avatarer, så tillståndet finns bara kvar så länge avataren är inläst. `OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` och `OnGUI` anropas aldrig på något skript (se [Händelser](/wasm/events/) för tillgängliga händelser).

## Lösningar inom begränsningarna [#working-with-these-limits]

För enkel till- och frånkoppling behövs inget skript. Med avatarens Advanced Settings kan objekt visas och döljas, och spelet synkroniserar inställningarna för alla betraktare.

Funktioner som ska synas eller synkroniseras över nätverket passar bättre på en prop som bärs på avataren med en `CVR Attachment`. På en prop fungerar `SetActive` på propens egna barnobjekt på varje klient som kör skriptet, `WasmUtils.GetOwnerContext()` identifierar spelaren som spawnade propen och meddelanden når alla kopior av skriptet. Exemplet [Växling av tillbehör](/wasm/examples/avatar/accessory-toggle/) visar den lösningen.

Ett skript som ligger kvar på avataren körs på varje klient som tillåter det. Använd kontrollen ovan av vem som bär avataren för åtgärder som bara ska utföras en gång och reagera bara på `CVRInput` på den spelarens klient, eftersom värdet på en annan klients kopia avser den lokala spelarens insignaler där.

## Testning [#test-it]

Ladda upp avataren (eller använd Build & Test i CCK, som bara läser in den på den lokala klienten), ta på avataren och öppna spelloggen enligt [Spelloggar](/logs/). Varje misslyckat anrop lämnar en rad med ett undantag där. Anslut med en andra klient till samma instans för att kontrollera vad andra spelare får se, eftersom skriptet körs separat på varje klient. En väns klient visar hur en betraktares kopia fungerar. En klient som tillhör en spelare utanför vänlistan visar vad de flesta betraktare får se, vilket med standardinställningen för Scripts innebär att skriptet helt saknas.

## Exempel i det här avsnittet [#example-in-this-section]

[Växling av tillbehör](/wasm/examples/avatar/accessory-toggle/) visar hur tillbehör kan växlas i den aktuella spelbuilden, antingen med en Toggle i Advanced Settings utan skript eller med en skriptstyrd prop som fästs på avataren och synkroniserar valet för de betraktare vars klienter kör skriptet.

## Vidare läsning [#related]

Åtkomstreglerna beskrivs i [Behörigheter](/wasm/permissions/), kommunikation med andra klienter i [Nätverkskommunikation](/wasm/networking/) och reglerna för läsning och skrivning av insignaler i [CVR Input](/wasm/api/cvr-input/).
