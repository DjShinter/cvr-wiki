---
title: API-konventioner
description: Varför CVR:s API använder Get- och Set-metoder, hur egenskaper fungerar i Unity-bindningarna och vilka delar av WASM-API:t som har flyttats.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

I CVR:s API:er visar de uttryckliga `Get*()`- och `Set*()`-metoderna att varje anrop medför en kostnad för att överföra data mellan värden och WASM-modulen, medan egenskaper i UnityEngine och andra bibliotek läses och skrivs som vanligt. WASM-API:t ändras fortfarande under den slutna testningen, och ibland bryter ändringarna kompatibiliteten. Här framgår bland annat vilka egenskaper som har ersatts av metoder.

## Skript-API:t i CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Metoder i CVR:s typer [#methods-not-properties-on-cvr-types]

CVR:s API använder metoder för anrop som returnerar ett omslag för ett värdobjekt eller går över den virtuella maskinens gräns.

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

Eftersom varje anrop överför data mellan värden och WASM-modulen gör metodsyntaxen kostnaden synlig där en enkel egenskapsläsning lätt hade dolt den. Det minskar risken för att till exempel läsa `player.Username` i en tät loop utan att det märks i koden att varje läsning kräver ett anrop till värden och ett svar tillbaka.

### Kvarvarande äldre egenskaper [#legacy-properties-that-remain]

Övergången till metoder omfattar ännu inte alla CVR-typer, så `CVR.Portal` tillhandahåller fortfarande några egenskaper.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Även i `CVR.World` är `Name` och `ContentId` fortfarande egenskaper, men de kan ersättas av `Get*()`-metoder i en kommande förhandsversion. På grenen public-scripting kastar alla tre värdfunktionerna för `World` undantaget `NotImplementedException` i spelbuilden från 2026-11-28 (build-ID 27001621).

### Oförändrad egenskapsåtkomst i UnityEngine och TMPro [#unityengine--tmpro-unchanged]

Bindningarna behåller de egenskaper som används i vanlig Unity-kod.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

När åtkomsten till en Unity-egenskap beror på objektets åtkomstomfång gör bindningsklassen en kontroll vid skrivning. Vanligtvis krävs då `CVRScriptScopeContext.Self`. Villkoren beskrivs i [tumreglerna i Behörigheter](permissions.md#rules-of-thumb).

## Statiska typer i `WasmScripting` [#static-types-in-wasmscripting]

Stödfunktionerna finns i statiska klasser i namnrymden `WasmScripting`. CCK tillhandahåller dem som stubbar som kompileras in i `Assembly-CSharp.dll`.

| Typ | Medlemmar |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (platshållare som i den aktuella spelbuilden inte returnerar någon faktisk spelare, se [Nätverk](networking.md#authority-patterns)), egenskapen `Ping`, `GetServerStartTime()`, `GetServerUptime()` och delegaten `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Eftersom hjälpmetoderna `CanUseFileStorage` och `RequestUseFileStorage` saknas måste skriptet anropa `WorldPermissions.Request` direkt. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)` och den statiska egenskapen `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (WASM-modulen tar fram svaret utan någon värdimport), `GetScopeContext(UnityEngine.Object)` och `GetOwnerContext()` (båda anropar värden). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Packar data i binärt format för nätverksmeddelanden. Formatet beskrivs i [BufferReader och BufferWriter](api/buffer-reader-writer.md). |

I namnrymden `CVR` finns följande statiska typer.

| Typ | Medlemmar |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Hanterar den lokala spelarens rörelse, gravitation, hopp, teleportering och hastighet. Hit har rörelseanrop som `TeleportTo`, `SetPosition` och `SetVelocity` flyttats. De beskrivs i [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` och `SetPlayerVisibility(bool)`, som bara är tillgängliga för världsskript. |
| `CVR.CVRInput` | Läsning och åsidosättning av insignalernas värden. Anropen beskrivs i [CVRInput](api/cvr-input.md). |

## Kopior av listor och arrayer [#lists-and-arrays-are-copies]

När ett skript hämtar en lista eller array via en bunden egenskap eller metod, exempelvis `Dropdown.options`, `Mesh.vertices` eller `Renderer.materials`, får det en ny kopia varje gång. Ändringar i kopian (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) får därför ingen effekt i spelet, vilket är lätt att förbise i kod som ser ut som vanlig Unity-kod. För att ändringen ska slå igenom behöver skriptet läsa in värdet i en variabel, ändra det och tilldela det till egenskapen igen (`renderer.materials = mats;`) eller använda en av typens egna metoder (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Objekten i listan nås däremot fortfarande via handtag till de faktiska objekten, så en `Dropdown.OptionData` kan ändras direkt.

## Borttagna och flyttade API-medlemmar [#known-removed-surface]

Sedan `BufferReaderWriter` togs bort används `BufferWriter` för att skriva och `BufferReader` för att läsa. Rörelseanropen `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` och andra liknande anrop finns numera i `LocalPlayer.CharacterController`.

Användarnamnet kan läsas utan `AccessUserIdentity`, eftersom den världsbehörigheten bara krävs för `GetUserId()`.

## Felsökning av flyttade API-medlemmar [#how-to-tell-if-a-surface-has-moved]

Följande steg hjälper till att hitta ersättningen när ett anrop som tidigare gick att kompilera ger felet `error CS1061: 'Player' does not contain a definition for 'Username'`.

1. Sök efter ersättningen på den här sidan (`GetUsername()`).
2. Läs CCK:s stubbar (`CVR.Player`, `WasmScripting.Networking` och övriga stubbklasser i `Assembly-CSharp.dll`) för att se exakt vilka medlemmar som är tillgängliga i WASM-modulen.
3. Slå upp värdimporten i spelets CVR-bindningsklasser (`PlayerBindings`, `PropBindings`, ...) om det fortfarande är oklart vilken medlem som ska användas. Eftersom importnamnen följer WASM-modulens API motsvarar `player.GetUsername()` importnamnet `Player_fn_GetUsername_1`.

## Vidare läsning [#related]

[CVR:s värdfunktioner](api/cvr-bindings.md) listar de exakta importnamnen som WASM-modulen använder, och [Skriptarbete i WASM](authoring.md) beskriver arbetsflödet. Reglerna som kan göra att läsning av en egenskap kastar ett undantag beskrivs i [Behörigheter](permissions.md).
