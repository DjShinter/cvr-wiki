---
title: Exempel för världskontexten
description: "Vad WASM-skript kan göra i en värld utöver det som går på en prop, vilka gränser som finns kvar och alla spelexempel."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

Världsskript har tillgång till alla bindningar för props och dessutom till `FileStorage` (med behörighet), `WorldPermissions`, `WorldSettings`, `World` och de Unity-typer som bara fungerar i världar. Åtkomstkontrollen tillåter ändringar av scenobjekt så länge målobjektet tillhör den inlästa världsscenen. De flesta spel hör hemma i världar eftersom de behöver beständig lagring och ett gemensamt tillstånd som bara en spelare har skrivrätt till.

## Vad världsskript kan göra

Ett världsskript kan göra allt som ett propskript kan. Via `LocalPlayer.CharacterController` kan du dessutom flytta den lokala spelaren och ändra dess rörelseinställningar med bland annat `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity` och `IgnoreCollision`. `LocalPlayer.Respawn()` låter spelaren spawna igen.

Du sparar data per värld med `FileStorage`. Det kräver `FileStorageApiAllowed` och i det aktuella spelbygget även `FileStorageReadRawFiles` för att skapa filer. Med `WorldPermissions.Request(...)` ber du användaren om åtkomst till identitet, HTTP eller lagring. `WorldSettings.SetPropVisibility` och `WorldSettings.SetPlayerVisibility` fungerar. De övriga `WorldSettings`-metoderna bland CCK:s stubbar (`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`) saknar ännu värdbindningar och gör ingenting. Ett världsskript kan också läsa `World.GetCurrentWorld().Name` och `ContentId`.

Skriptet kan läsa och ändra transformkomponenter i världsscenen (åtkomstomfång `Self`), flytta portaler med `Portal.SetPosition` / `SetRotation` och använda `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader` och `RenderParams`.

Du kan skriva insignaler med `CVRInput.Set*` i en `OnInputReady()`-metod. Virtuella maskiner för världar kopierar värdena tillbaka till spelet direkt efter den händelsen. Utan metoden kopieras ingenting.

## Vad världsskript fortfarande inte kan göra

Ett världsskript kan inte ändra en fjärrspelares avatarhierarki eftersom avatarer är externt innehåll och åtkomstkontrollen stoppar ändringen. Varje klient kan bara flytta sin egen lokala spelare. Om du vill flytta en annan spelare skickar du ett meddelande och låter den spelarens klient sköta förflyttningen.

Världsskript kan inte skapa portaler eller spawna props. Åtkomst till filsystem och nätverk går via `FileStorage`, `Networking` och HTTP-behörigheten. `[DefaultExecutionOrder]` styr bara ordningen mellan skriptkomponenter inom en och samma virtuella maskin, så du kan inte ändra när dina skript körs i förhållande till Unity- eller CVR-system.

## Lösningar som fungerar

Begär behörigheter en gång i `Start` och kontrollera dem igen i `OnWorldPermissionsChanged`.

Ge en spelare skrivrätt till gemensamt tillstånd som poäng, vems tur det är eller spelets fas. I det aktuella spelbygget ger `Networking.GetInstanceOwner()` ingen faktisk spelare. Låt varje klient välja spelaren med lägst nätverks-ID från `Player.GetAllPlayers()` så att alla väljer samma spelare ([Nätverk](/wasm/networking#authority-patterns) har en hjälpfunktion). Kontrollera för varje inkommande meddelande att avsändaren är spelaren du räknar med, antingen den ni valt eller en spelare du har angett. Packa meddelandena med `BufferWriter` och läs dem med `BufferReader`. Med en byte för meddelandetypen och några primitiva värden blir meddelandet mindre och överföringsformatet mer förutsägbart än med JSON.

`FileStorage.WriteFile` skriver om hela filen. Spara därför vid händelser som ändrar något viktigt eller med en timer som startas om vid varje ändring. Undvik att spara varje bildruta. Uppdatera också TMP-texten i HUD först när tillståndet ändras. När spelet tar slut återställer du spelarens ändrade inställningar med `LocalPlayer.CharacterController.Reset()` eller `ResetOverrideGravity()`.

## Vanliga misstag

Undvik arbete utan fast gräns varje bildruta, till exempel att söka igenom spelarlistor eller skapa tillfälliga objekt. Varje anrop från värden till modulen har en epokbudget (50 ms för världars virtuella maskiner i det aktuella spelbygget). När budgeten tar slut avbryts körningen med en WASM-trap. [Prestanda](/wasm/performance/) beskriver hur du håller dig inom budgeten.

`OnApplicationQuit` och andra spärrade händelser skickas aldrig till skriptet. Unitys `[RuntimeInitializeOnLoadMethod]` kör inte heller din kod. Använd `Start` eller CCK:s `[WasmRuntimeInitializeOnLoadMethod]`.

`Time.time` nollställs när scenen läses in, så det fungerar inte för att mäta faktisk förfluten tid mellan sessioner. Använd `DateTimeOffset.UtcNow` för det.

## Exempel

| Exempel | Vad det visar |
|---------|---------------|
| [Klickspel](/wasm/examples/world/clicker/) | En knapp som ökar räknaren och låser upp objekt vid olika tröskelvärden. |
| [Idle-spel](/wasm/examples/world/idle/) | Resurser som samlas in över tid, även när spelaren är borta. |
| [Visuell roman](/wasm/examples/world/visual-novel/) | Ett förgrenat dialogträd där texten visas stegvis. |
| [Turbaserat spel](/wasm/examples/world/turn-based/) | Ett rutnätsspel för två spelare där spelaren med skrivrätt kontrollerar varje drag. |
| [Rollspel](/wasm/examples/world/rpg/) | Ett spel för en spelare med rollfigurens värden, nivåhöjning, sparning och inläsning. |
| [Nätverkssynkroniserat rollspel](/wasm/examples/world/networked-rpg/) | Ett flerspelarspel där spelaren med skrivrätt sköter gruppen. |

## Se även

[Behörigheter](/wasm/permissions/) förklarar åtkomstmodellen och [Världsbehörigheter](/wasm/world-permissions/) beskriver vad användaren kan godkänna. Läs [Fillagring](/wasm/file-storage/) om du vill spara data och [Nätverk](/wasm/networking/) om du vill skicka meddelanden mellan klienter.
