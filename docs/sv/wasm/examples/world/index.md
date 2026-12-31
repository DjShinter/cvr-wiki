---
title: Exempel för världskontexten
description: "Vad ett WASM-skript i en värld kan göra utöver vad som är möjligt i en prop, vilka begränsningar som finns och samtliga spelexempel."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

Världsskript har flest möjligheter. Förutom allt som propskript har tillgång till finns `FileStorage` (med spelarens tillstånd), `WorldPermissions`, `WorldSettings`, möjligheten att skapa objekt vid körning och Unity-typer som bara är tillgängliga i världar. Världsskript får ändra alla objekt i världens egen scen. De flesta spel lämpar sig bäst för världar, eftersom de behöver sparade framsteg och ett gemensamt tillstånd för alla spelare.

## Tillgängliga funktioner för världsskript [#what-world-scripts-can-do]

Ett världsskript kan göra allt som ett propskript kan. Det omfattar redan att flytta den lokala spelaren och anpassa spelarens rörelser via `LocalPlayer.CharacterController` (`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` med flera), spawna spelaren på nytt med `LocalPlayer.Respawn()` och flytta portaler med `Portal.SetPosition` och `SetRotation`. Följande funktioner är specifika för världar.

För spardata per spelare och värld finns `FileStorage`. Spelaren måste godkänna `FileStorageApiAllowed` och i den aktuella spelbuilden även `FileStorageReadRawFiles` innan en ny fil kan skapas. `WorldPermissions.Request(...)` begär åtkomst till användaridentitet, fillagring eller HTTPS, och `OnWorldPermissionsChanged` meddelar vilket val spelaren gjorde. `WorldSettings.SetPropVisibility` och `WorldSettings.SetPlayerVisibility` fungerar. I CCK:s version av `WorldSettings` förekommer `SetPropUsability`, `SetPenVisibility` och `SetPenUsability` bara i en kommentar. De finns därför varken i Unity eller i skriptmodulen, och skript som anropar dem går inte att kompilera. `World.GetCurrentWorld()` finns, men kastar ett undantag i den aktuella spelbuilden (spelloggen visar `NotImplementedException`). Samma sak gäller `Name` och `ContentId`.

Ett världsskript kan läsa och ändra alla objekt i världens scen, skapa objekt med `Instantiate`, `AddComponent`, `new GameObject()` och `new Material(...)` samt använda `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` och `RenderParams`.

Världsskript kan även ändra spelarens insignaler. I en metod med namnet `OnInputReady()` ersätter värden som anges med `CVRInput.Set*` spelarens insignaler för den aktuella bildrutan. Utanför `OnInputReady` samt i props och avatarer har skrivningarna ingen effekt.

## Begränsningar för världsskript [#what-world-scripts-still-cannot-do]

Ett världsskript får inte ändra props eller avatarer trots att de befinner sig i världen. De tillhör andra spelares innehåll och försök att ändra dem kastar ett undantag som anger att målobjektet inte tillhör det egna innehållet. Ett undantag från regeln är borttagning av props. `prop.Destroy()` tar bort en prop som den lokala spelaren spawnat. Andra spelares props döljs enbart på den aktuella klienten, precis som vid valet Hide i menyn. Världsskript körs på varje klient, så om anropet görs på alla klienter försvinner propen för alla ([CVR-API](/wasm/api/cvr-bindings/#prop)). Skriptet kan heller inte flytta andra spelare. Varje klient kan bara flytta sin lokala spelare, så skicka ett meddelande och låt den andra spelarens klient utföra förflyttningen.

Världsskript kan varken skapa portaler eller spawna props, och åtkomsten till filsystemet och nätverket är begränsad till `FileStorage` och `Networking`. Bland världsbehörigheterna finns HTTPS Requests, men den aktuella CCK-modulen saknar API för att göra sådana förfrågningar från skript. `[DefaultExecutionOrder]` går att kompilera men har ingen effekt i aktuell CCK. Attributet styr varken ordningen mellan egna skript eller något annat. När ordningen spelar roll kan ett skript anropa ett annat.

## Behörigheter, synkronisering och uppdateringar [#patterns-that-work]

Begär behörigheter en gång i `Start` och reagera i `OnWorldPermissionsChanged`, som körs med de sparade valen när världen läses in och sedan varje gång spelaren tillämpar nya val.

Låt en spelare ha skrivrätt till gemensamt tillstånd som poäng, vems tur det är eller spelets aktuella fas. `Networking.GetInstanceOwner()` kan inte användas för det i den aktuella spelbuilden eftersom metoden inte returnerar någon faktisk spelare. Varje klient väljer därför spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`, så att alla väljer samma spelare (en hjälpfunktion finns under [Nätverk](/wasm/networking#authority-patterns)). Kontrollera vid varje inkommande meddelande att avsändaren är den förväntade spelaren med skrivrätt. Packa meddelanden med `BufferWriter` och läs dem med `BufferReader`. En tagg på en byte följd av några värden ger ett mindre och mer förutsägbart meddelandeformat än JSON.

`FileStorage.WriteFile` skriver om hela filen, så spara vid betydelsefulla händelser eller med en timer, aldrig i varje bildruta. Samma princip gäller HUD, där texten bara behöver skrivas när tillståndet ändras. Återställ de ändringar som spelet har gjort på spelaren när spelet är över med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`.

## Vanliga misstag [#common-mistakes]

Undvik arbete utan övre gräns i en enskild händelse, exempelvis att gå igenom långa spelarlistor eller skapa stora tillfälliga objekt i varje bildruta. Varje anrop till skriptet har en tidsbudget på mellan 10 och 200 ms i en värld. Om ett anrop överskrider budgeten avbryts det och ett fel skrivs i spelloggen. [Gränser](/wasm/limits/) anger värdena och [Prestanda](/wasm/performance/) beskriver hur skript håller sig inom dem.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause` och `OnGUI` anropas aldrig. Unitys `[RuntimeInitializeOnLoadMethod]` och CCK:s `[WasmRuntimeInitializeOnLoadMethod]` är inte tillgängliga för skript och går inte att kompilera. Placera därför startkod i `Awake` eller `Start`.

`Time.time` räknar sekunder sedan spelet startade och lämpar sig därför varken för tidsmätning mellan sessioner eller för jämförelser mellan klienter. Använd `DateTimeOffset.UtcNow`, som ger faktisk UTC-tid i skript.

## Testning av världsskript [#testing-world-scripts]

Build & Test i CCK:s byggverktyg läser in världen på den lokala klienten. Det räcker för att testa logik för en spelare, sparfiler och behörighetsförfrågan. För nätverksfunktioner behöver världen laddas upp och samma instans öppnas från en andra klient (en annan spelare eller ett extra konto). Ta bort världens mapp under `%LOCALAPPDATA%\ChilloutVR\WorldData\` för att återställa sparfiler och behörighetsval enligt [05: Anteckningsblock med fillagring](../05-file-storage-notepad.md). Build & Test använder ett eget världs-ID, så dess mapp skiljer sig från den uppladdade världens.

## Spelexempel i avsnittet [#examples-in-this-section]

| Exempel | Innehåll |
|---------|---------------|
| [Klickspel](/wasm/examples/world/clicker/) | En knapp som ökar ett värde, med upplåsningar vid givna tröskelvärden. |
| [Idle-spel](/wasm/examples/world/idle/) | Tidsbaserad resursproduktion, även under spelarens frånvaro. |
| [Visuell roman](/wasm/examples/world/visual-novel/) | Förgrenat dialogträd där texten visas efter hand. |
| [Turbaserat spel](/wasm/examples/world/turn-based/) | Spel för två spelare på ett rutnät där spelaren med skrivrätt validerar varje drag. |
| [Rollspel](/wasm/examples/world/rpg/) | Spelvärden, nivåhöjning, sparning och inläsning för en spelare. |
| [Nätverkssynkroniserat rollspel](/wasm/examples/world/networked-rpg/) | Flerspelarversion där en spelare har skrivrätt och styr gruppen. |

## Vidare läsning [#related]

[Behörigheter](/wasm/permissions/) beskriver åtkomstmodellen och [Världsbehörigheter](/wasm/world-permissions/) de val som spelaren gör. Se [Fillagring](/wasm/file-storage/) för spardata och [Nätverk](/wasm/networking/) för meddelanden mellan klienter.
