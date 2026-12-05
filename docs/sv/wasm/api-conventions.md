---
title: API-konventioner
description: Varför CVR-typer använder Get- och Set-metoder medan Unity-typer behåller sina egenskaper, och vilka delar av WASM-API:t som har flyttats.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

CVR:s API:er använder uttryckliga `Get*()`- och `Set*()`-metoder för att signalera att varje anrop innebär att data måste överföras mellan körmiljöerna. API:erna i UnityEngine och övriga bibliotek behåller sin vanliga egenskapsåtkomst. API:t ändras fortfarande under den slutna testningen och ibland kommer ändringar som bryter kompatibiliteten. Här kan du se var du ska leta om en egenskap du använde har blivit en metod.

## API:t för skript i CCK 4.0.3-Preview.2-WASM

### Metoder på CVR-typer

Allt som returnerar ett värdobjekt i ett omslag eller passerar gränsen till den virtuella maskinen är en metod.

```csharp
// Player
string   userId    = player.GetUserId();
string   name      = player.GetUsername();
short    netId     = player.GetNetworkId();
GameObject rootGO  = player.GetGameObject();
AvatarPoint view   = player.GetViewPoint();
AvatarPoint voice  = player.GetVoicePoint();
Avatar   avatar    = player.GetWornAvatar();
Prop[]   spawned   = player.GetSpawnedProps();

// Avatar
Player   wearer    = avatar.GetWearer();
string   aName     = avatar.GetName();
string   aId       = avatar.GetContentId();
GameObject aRoot   = avatar.GetRootObject();
Transform  aT      = avatar.GetRootTransform();
avatar.SetCollisionExcludeLayers(someLayerMask);
LayerMask exclude  = avatar.GetCollisionExcludeLayers();
avatar.ResetCollisionExcludeLayers();

// Prop
Player   spawner   = prop.GetSpawner();
string   pName     = prop.GetName();
string   pId       = prop.GetContentId();
GameObject pRoot   = prop.GetRootObject();
Transform  pT      = prop.GetRootTransform();
prop.Destroy();

// World
World world = World.GetCurrentWorld();
string wName = world.Name;          // one of the few remaining property accessors
string wId   = world.ContentId;
```

Varje sådant anrop måste överföra data mellan värden och WASM-modulen. Med ett uttryckligt metodanrop är det lättare att se kostnaden och undvika att till exempel läsa `player.Username` i en tät loop, där varje läsning innebär en tur till värden och tillbaka.

### Äldre egenskaper som finns kvar

Migreringen pågår fortfarande och `CVR.Portal` har kvar några egenskaper.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Även `CVR.World` har kvar `Name` och `ContentId` som egenskaper. De kan bli `Get*()`-metoder i en kommande förhandsversion. I spelbygget public-scripting från 2026-11-28 (bygge 27001621) kastar alla tre värdfunktionerna för `World` undantaget `NotImplementedException`.

### Oförändrad egenskapsåtkomst i UnityEngine och TMPro

Unity-kod använder egenskaper, och bindningarna behåller dem som de är.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Bindningsklassen kontrollerar åtkomstomfånget för sättmetoder på Unity-egenskaper där det spelar roll. För att skriva krävs vanligtvis `CVRScriptScopeContext.Self`. Se [tumreglerna i Behörigheter](permissions.md#rules-of-thumb).

## Statiska typer i `WasmScripting`

Hjälpfunktionerna ligger i statiska klasser i namnrymden `WasmScripting`. Klasserna är CCK-stubbar som kompileras till `Assembly-CSharp.dll`.

| Typ | Medlemmar |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (en platshållare som inte returnerar någon riktig spelare i det aktuella spelbygget, se [Nätverk](networking.md#authority-patterns)), egenskapen `Ping`, `GetServerStartTime()`, `GetServerUptime()` och delegaten `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Hjälpmetoderna `CanUseFileStorage` och `RequestUseFileStorage` saknas. Anropa `WorldPermissions.Request` direkt. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` och den statiska egenskapen `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (hanteras i WASM-modulen utan värdimport), `GetScopeContext(UnityEngine.Object)` och `GetOwnerContext()` (båda anropar värden). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Binär packning av nätverksmeddelanden. Se [BufferReader och BufferWriter](api/buffer-reader-writer.md). |

Namnrymden `CVR` har egna statiska typer.

| Typ | Medlemmar |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Rörelse, gravitation, hopp, teleportering och hastighet för den lokala spelaren. Anrop som `TeleportTo`, `SetPosition` och `SetVelocity` finns numera här. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Fungerar bara i världar. |
| `CVR.CVRInput` | Läser och åsidosätter insignaler. Se [CVRInput](api/cvr-input.md). |

## Listor och arrayer returneras som kopior

En bunden egenskap eller metod som returnerar en lista eller en array, till exempel `Dropdown.options`, `Mesh.vertices` eller `Renderer.materials`, ger ditt skript en ny kopia varje gång. Ändringar i kopian (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) påverkar inte spelet. Det är lätt att missa om du är van vid vanlig Unity-kod. Läs in värdet i en variabel, ändra det och tilldela det igen (`renderer.materials = mats;`). Du kan också använda typens egen metod för ändringen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Objekten i listan behåller sina handtag. Du kan alltså ändra en `Dropdown.OptionData` direkt.

## Delar av API:t som har försvunnit

`BufferReaderWriter` har tagits bort. Använd `BufferWriter` för att skriva och `BufferReader` för att läsa. Rörelseanrop som `LocalPlayer.SetPosition`, `SetVelocity` och `SetRotation` har flyttats till `LocalPlayer.CharacterController`.

Du kan läsa användarnamnet utan `AccessUserIdentity`. Den världsbehörigheten krävs bara för `GetUserId()`.

## Så hittar du API:er som har flyttats

När ett anrop som brukade gå att kompilera ger `error CS1061: 'Player' does not contain a definition for 'Username'`, följ stegen i den här ordningen.

1. Leta upp det nya namnet på den här sidan (`GetUsername()`).
2. Kontrollera CCK:s stubbar (`CVR.Player`, `WasmScripting.Networking` och de övriga stubbklasserna i `Assembly-CSharp.dll`). De visar exakt vad WASM-modulen har tillgång till.
3. Om det fortfarande är oklart, slå upp värdimporten i spelets CVR-bindningsklasser (`PlayerBindings`, `PropBindings`, ...). Importnamnen följer WASM-modulens API, så `player.GetUsername()` motsvarar `Player_fn_GetUsername_1`.

## Relaterat

[CVR:s värdfunktioner](api/cvr-bindings.md) listar de exakta namn som WASM-modulen importerar. [Arbeta med skript](authoring.md) går igenom arbetsflödet, och [Behörigheter](permissions.md) förklarar varför läsning av en egenskap kan kasta ett undantag.
