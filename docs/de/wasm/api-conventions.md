---
title: API-Konventionen
description: Warum CVR-Typen Get- und Set-Methoden verwenden, Unity-Typen ihre Eigenschaften behalten und welche Teile der WASM-API sich geändert haben.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

Die APIs von CVR verwenden ausdrücklich die Methoden `Get*()` und `Set*()`. So erkennst du, dass jeder Aufruf Daten zwischen Gast und Host umwandelt und überträgt. UnityEngine und Bibliotheks-APIs behalten den gewohnten Zugriff über Eigenschaften. Während der geschlossenen Testphase ändert sich der Umfang der API noch, gelegentlich auch auf inkompatible Weise. Hier kannst du nachschlagen, wenn eine bisherige Eigenschaft plötzlich als Methode verfügbar ist.

## API für Skripte in CCK 4.0.3-Preview.2-WASM

### CVR-Typen verwenden Methoden für Hostzugriffe

Die API verwendet Methoden für alle Aufrufe, die ein gekapseltes Hostobjekt zurückgeben oder die VM-Grenze überschreiten.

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

Bei jedem Aufruf müssen die Daten für die Übergabe zwischen Host und Gast aufbereitet werden. Ein Methodenaufruf macht den Aufwand sichtbar. Bei einem Zugriff auf eine Eigenschaft wie `player.Username` übersiehst du in einer engen Schleife leicht, dass jeder Lesezugriff zum Host und wieder zurück führt.

### Verbleibende Eigenschaften

Die Umstellung läuft noch. Auf `CVR.Portal` findest du weiterhin einige Eigenschaften.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Auch `CVR.World` bietet `Name` und `ContentId` weiterhin als Eigenschaften an. In einer späteren Preview könnten daraus `Get*()`-Methoden werden. Im Spielbuild public-scripting vom 28.11.2026 (Build 27001621) lösen alle drei Hostfunktionen von `World` eine `NotImplementedException` aus.

### Eigenschaften in UnityEngine und TMPro

Die Bindungen übernehmen die Eigenschaften aus Unity unverändert.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Der Binder prüft bei Settern für Eigenschaften mit Zugriffsbeschränkung den Geltungsbereich. Schreibzugriffe erfordern meist `CVRScriptScopeContext.Self`. Details findest du in den [Faustregeln zu Berechtigungen](permissions.md#rules-of-thumb).

## Statische Typen in `WasmScripting`

Die Hilfsfunktionen sind als statische Klassen im Namensraum `WasmScripting` organisiert. Sie liegen als CCK-Stubs vor und werden in `Assembly-CSharp.dll` kompiliert.

| Typ | Member |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (Platzhalter, der im aktuellen Spielbuild keinen echten Spieler zurückgibt, siehe [Netzwerk](networking.md#authority-patterns)), `Ping` (Eigenschaft), `GetServerStartTime()`, `GetServerUptime()`, Delegat `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Die Hilfsfunktionen `CanUseFileStorage` und `RequestUseFileStorage` fehlen. Ruf direkt `WorldPermissions.Request` auf. |
| `WasmScripting.WorldPermissions` | `Request(WorldPermissions)`, statische Eigenschaft `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` (liefert das Ergebnis direkt im Gastmodul), `GetScopeContext(UnityEngine.Object)` und `GetOwnerContext()` (beide rufen den Host auf). |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Binärdaten für Netzwerknachrichten packen. Siehe [BufferReader und BufferWriter](api/buffer-reader-writer.md). |

Der Namensraum `CVR` hat eigene statische Typen.

| Typ | Member |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Bewegung, Schwerkraft, Sprünge, Teleportation und Geschwindigkeit des lokalen Spielers. Methoden für die Bewegung wie `TeleportTo`, `SetPosition` und `SetVelocity` findest du jetzt hier. Siehe [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Nur für Welten. |
| `CVR.CVRInput` | Eingabewerte und Möglichkeiten zum Überschreiben. Siehe [CVRInput](api/cvr-input.md). |

## Listen und Arrays sind Kopien

Wenn eine gebundene Eigenschaft oder Methode eine Liste oder ein Array zurückgibt, etwa `Dropdown.options`, `Mesh.vertices` oder `Renderer.materials`, bekommt dein Skript bei jedem Aufruf eine neue Kopie. Änderungen an der Kopie (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) wirken sich im Spiel nicht aus. Wenn du gewöhnlichen Unity-Code gewohnt bist, kannst du das leicht übersehen. Lies den Wert in eine Variable ein, ändere ihn und weise ihn wieder zu (`renderer.materials = mats;`). Alternativ kannst du die Methode des Typs verwenden, die die Änderung direkt vornimmt (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Die Objekte in der Liste kannst du direkt ändern. Ein Element vom Typ `Dropdown.OptionData` ist ein Handle auf das tatsächliche Objekt.

## Entfernte APIs

`BufferReaderWriter` ist entfallen. Verwende `BufferWriter` zum Schreiben und `BufferReader` zum Lesen. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` und ähnliche Methoden für die Bewegung sind zu `LocalPlayer.CharacterController` umgezogen.

Den Benutzernamen kannst du ohne `AccessUserIdentity` lesen. Nur `GetUserId()` braucht diese Weltberechtigung.

## Geänderte Aufrufe finden

Wenn ein Aufruf bisher kompiliert hat und jetzt mit `error CS1061: 'Player' does not contain a definition for 'Username'` fehlschlägt, geh diese Schritte der Reihe nach durch.

1. Such auf dieser Seite nach dem neuen Namen (`GetUsername()`).
2. Schau in die CCK-Stubs (`CVR.Player`, `WasmScripting.Networking` und die anderen Stubklassen in `Assembly-CSharp.dll`). Dort siehst du, was im Gast verfügbar ist.
3. Wenn der Aufruf noch unklar ist, such den Hostimport in den CVR-Binderklassen des Spiels (`PlayerBindings`, `PropBindings`, ...). Die Importnamen folgen der Gast-API. Zu `player.GetUsername()` gehört `Player_fn_GetUsername_1`.

## Verwandte Seiten

Unter [CVR-Hostfunktionen](api/cvr-bindings.md) stehen die Namen, die das WASM-Modul importiert. [Ein WASM-Skript schreiben](authoring.md) führt dich durch die Einrichtung. Unter [Berechtigungen](permissions.md) erfährst du, warum das Lesen einer Eigenschaft eine Ausnahme auslösen kann.
