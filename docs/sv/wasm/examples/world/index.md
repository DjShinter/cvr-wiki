---
title: WASM-exempel för världar
description: "Funktioner som WASM-skript får tillgång till i en värld utöver propkontexten, vilka begränsningar som gäller och en lista över alla spelexempel."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Världsskript har tillgång till hela uppsättningen bindningar. Utöver bindningarna för props finns `FileStorage` när behörighet har beviljats samt `WorldPermissions`, `WorldSettings`, `World` och de Unity-typer som bara är tillgängliga i världar.

Åtkomstkontrollen tillåter att skriptet ändrar scenobjekt som tillhör den inlästa världsscenen. De flesta spel lämpar sig bäst för världar eftersom de behöver lagra data mellan sessioner och låta en spelare ha skrivrätt till det gemensamma tillståndet.

## Tillgängliga funktioner för världsskript [#what-world-scripts-can-do]

Ett världsskript har samma möjligheter som ett propskript och kan dessutom flytta den lokala spelaren och styra spelarens rörelser via `LocalPlayer.CharacterController`. Där finns bland annat `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` och `IgnoreCollision`. Med `LocalPlayer.Respawn()` spawnas spelaren igen.

Spardata för varje värld hanteras med `FileStorage`, som kräver `FileStorageApiAllowed`. I den aktuella spelbuilden behövs också `FileStorageReadRawFiles` för att skapa filer. Med `WorldPermissions.Request(...)` kan skriptet be användaren om åtkomst till identitetsuppgifter, HTTP eller lagring.

`WorldSettings.SetPropVisibility` och `WorldSettings.SetPlayerVisibility` fungerar, medan övriga `WorldSettings`-metoder bland CCK:s stubbar (`SetPropUsability`, `SetPenVisibility` och `SetPenUsability`) ännu saknar värdbindningar och därför saknar effekt. Skriptet kan också läsa den aktuella världens `World.GetCurrentWorld().Name` och `ContentId`.

Med åtkomstomfånget `Self` kan skriptet läsa och ändra Transform-komponenter i världsscenen. Det går också att ändra portalers position och rotation med `Portal.SetPosition` och `SetRotation` och att använda `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` och `RenderParams`.

Insignaler kan skrivas med `CVRInput.Set*` i metoden `OnInputReady()`. Världens virtuella maskin för över värdena till spelet direkt efter händelsen, och det sker bara om metoden finns.

## Begränsningar för världsskript [#what-world-scripts-still-cannot-do]

Eftersom avatarer räknas som externt innehåll spärrar åtkomstkontrollen försök att ändra hierarkin för en annan spelares avatar. Varje klient kan också bara flytta sin lokala spelare. För att få en annan spelare att förflyttas behöver skriptet skicka ett meddelande och låta den spelarens klient utföra förflyttningen.

Världsskript kan varken skapa portaler eller spawna props, och åtkomsten till filsystemet och nätverket är begränsad till `FileStorage`, `Networking` och HTTP-behörigheten. Körordningen i förhållande till Unitys och CVR:s system går heller inte att ändra, eftersom `[DefaultExecutionOrder]` bara ordnar skriptkomponenter inom samma virtuella maskin.

## Behörigheter, synkronisering och uppdateringar [#patterns-that-work]

Behörigheter begärs en gång i `Start` och kontrolleras på nytt i `OnWorldPermissionsChanged`.

En spelare bör ha skrivrätt till det gemensamma tillståndet, till exempel poäng, vems tur det är eller spelets aktuella fas. Eftersom `Networking.GetInstanceOwner()` inte returnerar en faktisk spelare i den aktuella spelbuilden väljer varje klient spelaren med lägst nätverks-ID från `Player.GetAllPlayers()`. Då kommer alla klienter fram till samma spelare. Sidan om [nätverk](/wasm/networking#authority-patterns) har en hjälpfunktion för det.

För varje inkommande meddelande behöver klienten kontrollera att avsändaren är spelaren med skrivrätt, vare sig spelaren har valts med den metoden eller angetts särskilt. Meddelanden packas med `BufferWriter` och läses med `BufferReader`. En byte som anger meddelandetypen och några värden av primitiv typ ger mindre meddelanden och ett mer förutsägbart format än JSON.

Eftersom `FileStorage.WriteFile` skriver om hela filen ska sparning bara ske vid betydelsefulla händelser eller när en timer som startas om vid varje ändring löper ut. Samma princip gäller TMP-texten i HUD, som bara skrivs om när tillståndet ändras. När spelet är över återställs ändringarna på spelaren med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`.

## Vanliga misstag [#common-mistakes]

Undvik att i varje bildruta utföra arbete vars omfattning saknar en övre gräns, till exempel att gå igenom spelarlistor eller skapa tillfälliga objekt. Varje anrop från värden till modulen har en epokbudget på 50 ms för världarnas virtuella maskiner i den aktuella spelbuilden. Om budgeten överskrids avbryter den virtuella maskinen körningen med en WASM-trap. Sidan om [prestanda](/wasm/performance/) beskriver hur skript kan hålla sig inom budgeten.

`OnApplicationQuit` och andra spärrade händelser når aldrig skriptet, och Unity kör heller ingen skriptkod via `[RuntimeInitializeOnLoadMethod]`. För kod som ska köras vid start finns `Start` och CCK:s `[WasmRuntimeInitializeOnLoadMethod]`.

Eftersom `Time.time` nollställs när scenen läses in används `DateTimeOffset.UtcNow` för att mäta hur mycket tid som har gått mellan sessionerna.

## Spelexempel [#included-in-this-book]

| Exempel | Innehåll |
|---------|---------------|
| [Klickspel](/wasm/examples/world/clicker/) | Varje tryck på samma knapp ökar räknaren, och objekt låses upp vid givna tröskelvärden. |
| [Idle-spel](/wasm/examples/world/idle/) | Resursmängden ökar över tid, även när spelaren är borta. |
| [Visuell roman](/wasm/examples/world/visual-novel/) | Ett förgrenat dialogträd där texten visas efter hand. |
| [Turbaserat spel](/wasm/examples/world/turn-based/) | Två spelare gör drag på ett rutnät, och spelaren med skrivrätt validerar varje drag. |
| [Rollspel](/wasm/examples/world/rpg/) | Ett spel för en spelare med spelvärden för rollfiguren, nivåhöjning och funktioner för att spara och läsa in. |
| [Nätverkssynkroniserat rollspel](/wasm/examples/world/networked-rpg/) | En version för flera spelare där spelaren med skrivrätt ansvarar för gruppen. |

## Vidare läsning [#related]

Åtkomstmodellen beskrivs på sidan om [behörigheter](/wasm/permissions/), medan sidan om [världsbehörigheter](/wasm/world-permissions/) går igenom vad användaren kan godkänna. Sidorna om [fillagring](/wasm/file-storage/) och [nätverk](/wasm/networking/) beskriver hur skript kan spara data respektive skicka meddelanden mellan klienter.
