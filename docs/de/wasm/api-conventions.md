---
title: API-Konventionen
description: Methoden für Hostzugriffe in CVR, Eigenschaften in Unity und Änderungen an der WASM-API.
tags: [wasm, api, conventions]
sourceHash: "a50cd7b5125a"
---

Die CVR-APIs machen den Aufwand für die Datenübergabe zwischen Gast und Host durch explizite Methoden wie `Get*()` und `Set*()` sichtbar. Bei UnityEngine und den Bibliotheks-APIs bleibt der gewohnte Zugriff über Eigenschaften erhalten. In der geschlossenen Testphase ändert sich die API weiterhin. Gelegentlich sind Änderungen mit bestehendem Code inkompatibel. Die folgenden Abschnitte zeigen unter anderem, welche bisherigen Eigenschaften durch Methoden ersetzt wurden.

## API für Skripte in CCK 4.0.3-Preview.2-WASM [#author-facing-surface-as-of-cck-403-preview2-wasm]

### Methoden für Hostzugriffe bei CVR-Typen [#methods-not-properties-on-cvr-types]

CVR stellt jeden Zugriff, der ein gekapseltes Hostobjekt zurückgibt oder die Grenze zwischen der VM und dem Host überschreitet, als Methode bereit.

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

Bei jedem Aufruf müssen die Daten für die Übergabe zwischen Host und Gast aufbereitet werden. Die Schreibweise als Methodenaufruf macht diesen Aufwand sichtbar. Steht in einer häufig durchlaufenen Schleife ein Ausdruck wie `player.Username`, lässt sich dagegen leicht übersehen, dass bei jedem Lesezugriff ein Aufruf an den Host geht und eine Antwort zurückkommt.

### Verbleibende Eigenschaften aus älteren Versionen [#legacy-properties-that-remain]

Da noch nicht alle CVR-Typen umgestellt sind, enthält `CVR.Portal` weiterhin einige Eigenschaften.

```csharp
Player   pSpawner = portal.Spawner;       // still a property
GameObject pRoot  = portal.RootObject;    // still a property
Transform  pT     = portal.RootTransform; // still a property
Vector3  pos      = portal.GetPosition(); // method
portal.SetPosition(newPos);               // method
bool     anchored = portal.IsAnchored();  // method
```

Auch in `CVR.World` sind `Name` und `ContentId` noch Eigenschaften, die in einem späteren Preview-Build durch `Get*()`-Methoden ersetzt werden könnten. Im Spiel-Build public-scripting vom 28. November 2026 (Build 27001621) lösen derzeit alle drei Hostfunktionen von `World` eine `NotImplementedException` aus.

### Eigenschaften in UnityEngine und TMPro [#unityengine--tmpro-unchanged]

Unity verwendet für solche Zugriffe Eigenschaften, die über die Bindungen unverändert zugänglich bleiben.

```csharp
transform.position        // property
transform.localPosition   // property
rigidbody.mass            // property
display.text              // property on TextMeshProUGUI
```

Unterliegt eine Unity-Eigenschaft einer Zugriffsbeschränkung, prüft der Binder beim Aufruf des Setters den Geltungsbereich. Für Schreibzugriffe ist in der Regel `CVRScriptScopeContext.Self` erforderlich. Die Einzelheiten erläutern die [Faustregeln zu Berechtigungen](permissions.md#rules-of-thumb).

## Statische Typen in `WasmScripting` [#static-types-in-wasmscripting]

Die Hilfssysteme bestehen aus statischen Klassen im Namensraum `WasmScripting`. Das CCK liefert sie als Stubs, die in `Assembly-CSharp.dll` kompiliert werden.

| Typ | API-Elemente |
| --- | --- |
| `WasmScripting.Networking` | `SendMessage(Span<byte>, short[], SendType, bool)`, `SendMessage(BufferWriter, ...)`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `GetInstanceOwner()` (liefert im aktuellen Spiel-Build als Platzhalter keinen tatsächlichen Spieler, siehe [Netzwerk](networking.md#authority-patterns)), `Ping` (Eigenschaft), `GetServerStartTime()`, `GetServerUptime()` sowie der Delegat `OnReceiveMessage`. |
| `WasmScripting.FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Da es keine Hilfsfunktionen `CanUseFileStorage` und `RequestUseFileStorage` gibt, wird `WorldPermissions.Request` direkt aufgerufen. |
| `WasmScripting.WorldPermissions` | Methode `Request(WorldPermissions)` und statische Eigenschaft `CurrentPermissions`. |
| `WasmScripting.WasmUtils` | `GetObjectContext()` liefert das Ergebnis ohne Hostimport direkt im Gastmodul, während `GetScopeContext(UnityEngine.Object)` und `GetOwnerContext()` den Host aufrufen. |
| `WasmScripting.BufferWriter`, `WasmScripting.BufferReader` | Binäres Packen von Daten für Netzwerknachrichten, beschrieben unter [BufferReader und BufferWriter](api/buffer-reader-writer.md). |

Auch im Namensraum `CVR` sind statische Typen definiert.

| Typ | API-Elemente |
| --- | --- |
| `CVR.LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `CVR.LocalPlayer.CharacterController` | Bewegung, Schwerkraft, Sprünge, Teleportation und Geschwindigkeit des lokalen Spielers. Methoden wie `TeleportTo`, `SetPosition` und `SetVelocity` gehören inzwischen zu diesem Typ. Einzelheiten unter [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVR.WorldSettings` | `SetPropVisibility(bool)` und `SetPlayerVisibility(bool)`, beide nur in Welten verfügbar. |
| `CVR.CVRInput` | Eingabewerte und Methoden zum Überschreiben dieser Werte, beschrieben unter [CVRInput](api/cvr-input.md). |

## Kopien von Listen und Arrays [#lists-and-arrays-are-copies]

Gibt eine gebundene Eigenschaft oder Methode eine Liste oder ein Array zurück, etwa `Dropdown.options`, `Mesh.vertices` oder `Renderer.materials`, erhält das Skript bei jedem Zugriff eine neue Kopie. Änderungen an dieser Kopie (`dropdown.options.Add(...)`, `mesh.vertices[0] = ...`) bleiben im Spiel wirkungslos. Beim Wechsel von gewöhnlichem Unity-Code zu WASM lässt sich dieser Unterschied leicht übersehen. Damit die Änderung wirksam wird, lässt sich der Wert in eine Variable einlesen, dort ändern und der Eigenschaft wieder zuweisen (`renderer.materials = mats;`). Alternativ lässt sich die Änderung über eine Methode des jeweiligen Typs vornehmen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Die Objekte in einer Liste lassen sich direkt ändern. Ein Element vom Typ `Dropdown.OptionData` dient als Handle auf das tatsächliche Objekt.

## Entfernte APIs [#known-removed-surface]

Nach dem Wegfall von `BufferReaderWriter` übernimmt `BufferWriter` das Schreiben und `BufferReader` das Lesen. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` und ähnliche Methoden zur Bewegungssteuerung gehören jetzt zu `LocalPlayer.CharacterController`.

Der Benutzername lässt sich ohne `AccessUserIdentity` lesen, da diese Weltberechtigung nur für `GetUserId()` erforderlich ist.

## Ermittlung geänderter API-Aufrufe [#how-to-tell-if-a-surface-has-moved]

Wenn ein bisher gültiger Aufruf beim Kompilieren nun mit `error CS1061: 'Player' does not contain a definition for 'Username'` fehlschlägt, lässt sich der neue Aufruf in der folgenden Reihenfolge ermitteln.

1. Auf dieser Seite nach dem neuen Namen suchen (`GetUsername()`).
2. In den CCK-Stubs nachsehen (`CVR.Player`, `WasmScripting.Networking` und die übrigen Stubklassen in `Assembly-CSharp.dll`). Sie sind maßgeblich dafür, welche API dem Gast zur Verfügung steht.
3. Falls der Aufruf weiterhin unklar ist, den Hostimport in den CVR-Binderklassen des Spiels nachschlagen (`PlayerBindings`, `PropBindings`, ...). Die Importnamen richten sich nach der Gast-API, sodass `player.GetUsername()` dem Import `Player_fn_GetUsername_1` entspricht.

## Verwandte Themen [#related]

Die [CVR-Hostfunktionen](api/cvr-bindings.md) führen die Namen auf, unter denen das WASM-Modul die Binderfunktionen importiert. Der allgemeine Arbeitsablauf ist unter [WASM-Skripterstellung](authoring.md) beschrieben. Unter [Berechtigungen](permissions.md) ist erläutert, warum auch das Lesen einer Eigenschaft eine Ausnahme auslösen kann.
