---
title: CVR-Hostfunktionen
description: Alle Importe im CVR-WASM-Modul (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) samt Verfügbarkeit in den Linkern und Zugriffsprüfungen.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Alle CVR-spezifischen Aufrufe deines Skripts laufen über das Importmodul `CVR`, vom Zugriff auf Spieler und Props bis zu Netzwerk und Dateispeicher. Das Modul enthält 226 von Hand geschriebene Hostfunktionen mit Namen wie `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions und FileStorage sind nur für Weltskripte gebunden. Alle anderen Bindungen stehen für Welten, Props und Avatare bereit. Die meisten Getter überspringen `CheckAccess`. Ändernde Funktionen prüfen Besitzer und Geltungsbereich.

Die folgenden Tabellen beziehen sich auf CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86) mit dem Spielbuild public-scripting vom 28.11.2026 (Build 27001621). Das CCK-Modul importiert alle 226 Spielfunktionen unter demselben Namen. Es deklariert außerdem 12 `CVRClone_*`-Importe, die im Spiel fehlen. Code mit `CVR.CVRClone` lässt sich deshalb kompilieren, verwendet aber überall nur einen Stub (siehe [Nicht verfügbare APIs](not-exposed.md#in-the-module-but-not-callable)).

## Konventionen

Alle Importe liegen im Modul `CVR`. Ihre Namen folgen dem Schema `<Type>_fn_<Method>_<n>` oder `<Type>_get_<Property>_<n>` (siehe [API-Referenz](index.md#import-naming)).

Die Spalte „C#-API“ zeigt den Member, den du im Skript verwendest. Er stammt aus den CCK-Stubs in den Namensräumen `CVR` und `WasmScripting` (`Assembly-CSharp.dll`). Die Spalten „Besitzer“ und „Geltungsbereich“ zeigen die Masken, die an `CheckAccess(owner, scope, targetScope)` gehen. `none` bedeutet, dass die Funktion `CheckAccess` überspringt. Wird die Maske für den Geltungsbereich am Handle eines Arguments geprüft, steht das Argument in der Zelle, etwa `Self (target)`. Unter jeder Überschrift steht, welche Linker die Funktionen binden. Wenn beide Linker eine Funktion binden, steht sie in Welten, Props und Avataren zur Verfügung. Bindet nur der Welt-Linker einen Import, steht er nur in Weltskripten zur Verfügung. In einem Prop- oder Avatarskript liefert ein Stub für solche Importe einen Standardwert.

Rufst du eine dieser Funktionen außerhalb des Unity-Hauptthreads auf, löst sie außerdem eine `InvalidOperationException` aus.

Beachte die Einschränkung für Avatare in der [API-Referenz](index.md#world-linker-versus-prop-linker). In diesem Spielbuild ist der Besitzerkontext eines Avatarskripts `None`. Damit löst jeder Eintrag mit einer Besitzermaske im Avatarskript eine `WasmAccessDeniedException` aus, selbst bei `Any`. In Avatarskripten funktionieren nur die mit `none` gekennzeichneten Einträge.

## Player

Beide Linker binden den C#-Typ `CVR.Player`.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Schließt den lokalen Spieler ein |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Gibt `Guid.Empty` zurück, sofern die Welt `AccessUserIdentity` nicht erteilt hat |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Unabhängig von den Weltberechtigungen |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Netzwerk-ID vom Typ `short`, mit der du Netzwerknachrichten adressierst |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Gibt einen `AvatarPoint` zurück |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Gibt einen `AvatarPoint` zurück |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Löst eine `NotImplementedException` aus |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Löst eine `NotImplementedException` aus |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Gibt einen `CVR.Avatar` zurück |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Gibt `CVR.Prop[]` zurück |

Um den lokalen Spieler zu bewegen, verwende [LocalPlayer.CharacterController](character-controller.md), etwa `TeleportTo` oder `SetPosition`. Die oben genannten `SetOrigin*`-Funktionen lösen beim Aufruf eine Ausnahme aus.

## LocalPlayer

Beide Linker binden den C#-Typ `CVR.LocalPlayer`. Bewegung und Physik des lokalen Spielers steuerst du über die verschachtelte Klasse `LocalPlayer.CharacterController`. Die Details findest du unter [LocalPlayer.CharacterController](character-controller.md).

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player`-Handle für dich selbst |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Blendet den Kopf des lokalen Avatars für diese Kamera aus. Die Kamera muss zu deinem Inhalt gehören |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Wenn du ein älteres Skript portierst, findest du den Ersatz für Funktionen wie `LocalPlayer.SetPosition` / `SetVelocity` / `SetRotation` / `SetImmobilized` / `IgnoreCollision` jetzt in `LocalPlayer.CharacterController`. Die bisherigen Funktionen in `LocalPlayer` sind entfallen.

## Avatar

Beide Linker binden den C#-Typ `CVR.Avatar`.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Der Avatar, auf dem das Skript läuft. Außerhalb eines Avatars ist der Wert `null` |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Ein Welt- oder Prop-Skript kann die Einstellung für jeden Avatar ändern |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Beide Linker binden den C#-Typ `CVR.AvatarPoint`. Du erhältst ihn von `Player.GetViewPoint()` und `GetVoicePoint()`. Alle diese Funktionen kommen ohne `CheckAccess` aus.

| Import | C#-API |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (Weltkoordinatensystem) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (Weltkoordinatensystem) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Das CCK-Modul deklariert die folgenden Signaturen.

| C#-API | Rückgabe | Rückgabewert im Spiel |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Der Referenz-Transform oder `null`, falls der Avatar keinen hat (siehe unten) |
| `Vector3 GetPointPosition()` | Position im Weltkoordinatensystem | Position des Referenz-Transforms oder des Ersatzpunkts |
| `Vector3 GetLocalPointPosition()` | Lokale Position | Relativ zum Kopfknochen für die Blickposition oder zum übergeordneten Knochen der Sprachposition |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Position des Punkts abzüglich der Position des Avatar-Wurzelobjekts |
| `Quaternion GetPointRotation()` | Rotation im Weltkoordinatensystem | |
| `Quaternion GetLocalPointRotation()` | Lokale Rotation | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotation des Punkts relativ zur Rotation des Avatar-Wurzelobjekts |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Richtungen im Weltkoordinatensystem | Achsen des Referenz-Transforms oder des Ersatzpunkts |

`ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` und `AvatarHeadPoint` in `Assembly-CSharp.dll` erzeugen diese Punkte. Beim Laden eines Avatars erstellt das Spiel für die Blickposition einen Referenz-Transform als Kindobjekt des Kopfknochens. Für die Sprachposition hängt der Transform an dem Knochen, den die Avatar-Einstellung dafür vorgibt. Der Transform sitzt an der Blick- oder Sprachposition des Avatars. Seine Vorwärtsrichtung entspricht in der Ruhepose der Vorwärtsrichtung des Avatars. Die Blickposition bewegt und dreht sich daher mit dem Kopfknochen und folgt auch seiner Neigung. Wenn die Zielrichtung genau zum Fadenkreuz passen muss, verwende `Camera.main` (siehe [CVR-Kameras](cvr-camera.md#the-players-view-cameramain)).

Bei einem Avatar, der nicht als Humanoid eingerichtet ist, oder einem als ausgeblendet markierten Punkt verwenden alle Getter einen Ersatzpunkt. Er liegt 1,6 m über dem Spielerobjekt und übernimmt dessen Rotation. Sein Vorwärtsvektor hat daher keine vertikale Neigung. Im aktuellen Spielbuild setzt nichts das Flag zum Ausblenden. Die Transforms der Referenz- und Ersatzpunkte sind Spielobjekte mit dem Tag `ABI_INTERNAL_OBJECT`. Ihre Handles haben den Geltungsbereich `ExternalContent`. Du kannst ihre Werte lesen, aber die Objekte nicht verschieben.

## Prop

Beide Linker binden den C#-Typ `CVR.Prop`, der ein `CVRSpawnable` kapselt.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Das Prop, auf dem das Skript läuft. Außerhalb eines Props ist der Wert `null` |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Ruft `CVRSpawnable.Delete()` auf. Funktioniert in Welten und in Prop-Skripten auf dem Client des Spielers, der das Prop gespawnt hat |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Auch „Any (target)“ lehnt ein Handle mit dem Geltungsbereich `None` ab, wie es ein Prefab-Asset hat.

## Portal

Beide Linker binden den C#-Typ `CVR.Portal`.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Der Aufruf bleibt wirkungslos, wenn das Portal nicht mehr gültig ist |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Beide Linker binden den C#-Typ `WasmScripting.Networking`. Alle diese Funktionen kommen ohne `CheckAccess` aus. Wie Nachrichten übertragen werden und welche Limits gelten, steht unter [Netzwerk](../networking.md).

| Import | C#-API | Hinweise |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` oder `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Der Host erhält `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Die Gastlaufzeit verarbeitet den Loopback. Der Host reiht keine Nachricht für den lokalen Client in die Warteschlange ein |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Gibt true zurück, wenn die Warteschlange über 262144 Bytes anwachsen würde oder die Nachricht samt 15 Bytes Headerdaten allein das Limit von 8128 Bytes pro Nachrichtenpaket überschreitet |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Aktuell belegte Bytes im kurzfristigen Sendebudget geteilt durch 32768. Der Wert wird nicht begrenzt |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Im aktuellen Spielbuild liefert der Platzhalter das rohe Handle `0`. Der Gast erhält dadurch einen `Player`-Wrapper, der auf keinen echten Spieler verweist, und `GetInstanceOwner() == LocalPlayer.PlayerObject` ist immer falsch. Verwende die niedrigste Netzwerk-ID, wie unter [Netzwerk](../networking.md#authority-patterns) beschrieben |
| `Networking_get_Ping_1` | `Ping` | Millisekunden |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Gibt in diesem Spielbuild `0` zurück |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Aktuelle Unix-Zeit in Millisekunden abzüglich der Startzeit. In diesem Spielbuild entspricht das der aktuellen Unix-Zeit |

Eingehende Nachrichten kommen über den Gastexport `CVR_Networking_OnReceiveMessage` an. Im Skript verwendest du dafür den Delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Beide Linker binden den C#-Typ `WasmScripting.WasmUtils`. Für `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` und `WasmUtils_fn_CrashVM_1` gibt es keine öffentlichen CCK-Stubs in `CVR.CCK.Wasm`. Das WASM-Modul des CCK ruft diese Funktionen nur intern auf. Auf dem Host verteilen sie sich auf `WasmScripting.UtilBindings` und `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Geltungsbereich des Handles aus Sicht des Hosts |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Besitzerkontext dieser VM |
| `WasmUtils_fn_IsDestroyed_1` | Laufzeit | none | none | Gibt true zurück, wenn das gekapselte Objekt nicht mehr existiert. Im Editor führt `ProxyExtensions.IsDestroyed()` dieselbe Prüfung in C# aus |
| `WasmUtils_fn_AddWasmBehaviour_1` | Laufzeit | Any | Self (GameObject) | Fügt ein `WasmRuntimeBehaviour` hinzu und ruft `LateInitialize` mit der Behaviour-ID auf |
| `WasmUtils_fn_CrashVM_1` | Laufzeit | none | none | Markiert die VM als abgestürzt und löst eine Ausnahme aus |

`WasmUtils.GetObjectContext()` braucht keinen Hostimport, weil die Gastlaufzeit die Anfrage selbst beantwortet.

## World

Nur der Welt-Linker bindet den C#-Typ `CVR.World`.

| Import | C#-API | Hinweise |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Löst in diesem Spielbuild eine `NotImplementedException` aus |
| `World_get_Name_1` | `Name` | Löst eine `NotImplementedException` aus |
| `World_get_ContentId_1` | `ContentId` | Löst eine `NotImplementedException` aus |

## WorldSettings

Nur der Welt-Linker bindet den C#-Typ `CVR.WorldSettings`. Siehe [Welteinstellungen](world-settings.md).

| Import | C#-API | Besitzer | Geltungsbereich | Ruft auf |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Nur der Welt-Linker bindet den C#-Typ `WasmScripting.WorldPermissions`. Die Hostbindung ist im CCK und im Spiel `WasmScripting.WorldPermissionsBindings`. Siehe [Weltberechtigungen](../world-permissions.md).

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Liest die angeforderten Berechtigungen aus dem Gastspeicher und kann den Berechtigungsdialog öffnen |

Die erteilten Berechtigungen kommen über den Gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged` zurück. Du liest sie über `WorldPermissions.CurrentPermissions`.

## FileStorage

Nur der Welt-Linker bindet den C#-Typ `WasmScripting.FileStorage`. Jede Funktion prüft `(Any, Any)`. Danach löst `FileStorageManager` eine Ausnahme aus, wenn der Welt die Berechtigung `FileStorageApiAllowed` fehlt. Siehe [Dateispeicher](../file-storage.md).

| Import | C#-API |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## APIs außerhalb des CVR-Moduls

Einige APIs für CVR liegen außerhalb dieses Moduls. `CVR.CVRInput` liest ein Struct, das der Host in den Gastspeicher schreibt, und braucht deshalb keine Hostfunktionen (siehe [CVR-Eingabe](cvr-input.md)). Für `CVR.CVRCamera` gibt es Stubs im CCK. Hostfunktionen fehlen in diesem Spielbuild (siehe [CVR-Kameras](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` und `GameObject.GetComponent*` / `AddComponent` sind manuelle Bindungen im Importmodul `UnityEngine`. Sie sind im Namensraum `WasmScripting.Bindings.Manual` in `Assembly-CSharp.dll` implementiert (siehe [Bindungsübersicht](bindings-surface.mdx)).

## Quellcode

| Code | Aufgabe |
| --- | --- |
| Namensraum `WasmScripting` in `Assembly-CSharp.dll` | Kopien der Hostbindungen im CCK. |
| Die CCK-Stubs in den Namensräumen `CVR` und `WasmScripting` (`Assembly-CSharp.dll`) | C#-API, gegen die du kompilierst. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Kopien im Spiel. |
| `BindingManager` | Legt fest, welche Gruppen jeder Linker bindet. |
| `WasmNetworkManager` | Verwaltet die Netzwerkwarteschlange und ihre Limits. |

## Siehe auch

In der [API-Referenz](index.md) findest du die Aufteilung nach Linkern und die Regeln für Zugriffsprüfungen. Siehe auch [LocalPlayer.CharacterController](character-controller.md) und [Berechtigungen](../permissions.md).
