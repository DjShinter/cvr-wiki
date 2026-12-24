---
title: CVR-Hostfunktionen
description: Referenz aller Importe im CVR-WASM-Modul (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage) mit den zuständigen Linkern und den jeweiligen Zugriffsprüfungen.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

WASM-Skripte greifen über das Importmodul `CVR` auf die CVR-spezifischen Funktionen zu, von Spielern und Props bis hin zu Netzwerknachrichten und Dateispeicher. Das Modul enthält 226 manuell implementierte Hostfunktionen mit Namen wie `Player_fn_GetUserId_1`. Die Bindungen für World, WorldSettings, WorldPermissions und FileStorage stehen nur Weltskripten zur Verfügung, während alle übrigen Bindungen auch in Prop- und Avatarskripten verfügbar sind. Die meisten Getter kommen ohne `CheckAccess` aus. Funktionen, die den Zustand ändern, prüfen dagegen Besitzer und Geltungsbereich.

Die Tabellen gelten für CCK 4.0.3-Preview.2-WASM mit WASM-Modul 0.0.86 und den Spiel-Build 27217775 vom 8. Dezember 2026 aus dem Branch public-scripting. Dieser Build entspricht der stabilen Version 2026.4.0 mit Skripting. Das CCK-Modul importiert jede der 226 Spielfunktionen unter dem Namen, den das Spiel dafür verwendet. Zusätzlich deklariert es 12 `CVRClone_*`-Importe ohne Entsprechung im Spiel. Dadurch lässt sich Code mit `CVR.CVRClone` zwar kompilieren, der Typ bleibt jedoch in allen Skripten ein Stub (siehe [Nicht verfügbare APIs](not-exposed.md#in-the-module-but-not-callable)).

## Konventionen [#conventions]

Die Namen der Importe im Modul `CVR` folgen den Mustern `<Type>_fn_<Method>_<n>` und `<Type>_get_<Property>_<n>` (siehe [API-Referenz](index.md#import-naming)).

Die Spalte „C#-API“ nennt das im Skript verwendete API-Element aus den CCK-Stubs in den Namensräumen `CVR` und `WasmScripting` (`Assembly-CSharp.dll`). Unter „Besitzer“ und „Geltungsbereich“ stehen die Masken für den Aufruf von `CheckAccess(owner, scope, targetScope)`. Der Eintrag `none` kennzeichnet Funktionen, die `CheckAccess` auslassen. Wird der Geltungsbereich anhand des Handles eines Arguments geprüft, steht der Name des Arguments mit in der Zelle, etwa bei `Self (target)`.

Unter jeder Typüberschrift ist angegeben, welche Linker die Funktionen binden. Bindungen beider Linker gelten für Welten über den Welt-Linker sowie für Props und Avatare über den Prop-Linker. Bindungen, die nur der Welt-Linker bereitstellt, sind Weltskripten vorbehalten. In Prop- und Avatarskripten liefert für diese Importe jeweils ein Stub den Standardwert.

Bei einem Aufruf außerhalb des Unity-Hauptthreads löst jede dieser Funktionen außerdem eine `InvalidOperationException` aus.

Für alle folgenden Tabellen gilt die Einschränkung für Avatarskripte aus der [API-Referenz](index.md#world-linker-versus-prop-linker). Da ihr Besitzerkontext in diesem Spiel-Build `None` ist, lösen Aufrufe mit einer Besitzermaske in Avatarskripten eine `WasmAccessDeniedException` aus. Das gilt auch für `Any`, sodass in Avatarskripten nur die mit `none` gekennzeichneten Einträge funktionieren.

## Player [#player]

Der C#-Typ `CVR.Player` ist in beiden Linkern gebunden.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Enthält auch den lokalen Spieler |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Liefert `Guid.Empty`, solange die Welt die Berechtigung `AccessUserIdentity` nicht erteilt hat |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Erfordert keine Weltberechtigung |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | Netzwerk-ID vom Typ `short` zur Adressierung von Netzwerknachrichten |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Rückgabetyp `AvatarPoint` |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Rückgabetyp `AvatarPoint` |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Beim Aufruf wird eine `NotImplementedException` ausgelöst |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Beim Aufruf wird eine `NotImplementedException` ausgelöst |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Rückgabetyp `CVR.Avatar` |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Rückgabetyp `CVR.Prop[]` |

Der lokale Spieler lässt sich über [LocalPlayer.CharacterController](character-controller.md) bewegen, etwa mit `TeleportTo` oder `SetPosition`. Die oben aufgeführten `SetOrigin*`-Funktionen lösen beim Aufruf eine Ausnahme aus.

## LocalPlayer [#localplayer]

Der C#-Typ `CVR.LocalPlayer` ist in beiden Linkern gebunden. Bewegung und Physik des lokalen Spielers steuert die verschachtelte Klasse `LocalPlayer.CharacterController`, deren Methoden in der [Referenz zum Spielercontroller](character-controller.md) beschrieben sind.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | `Player`-Handle des lokalen Spielers |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Blendet den Kopf des lokalen Avatars im Kamerabild aus. Die Kamera muss zum eigenen Inhalt gehören |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Bei der Portierung älterer Skripte werden Aufrufe wie `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` und `IgnoreCollision` durch die entsprechenden Funktionen aus `LocalPlayer.CharacterController` ersetzt, da die bisherigen Funktionen in `LocalPlayer` entfallen sind.

## Avatar [#avatar]

Der C#-Typ `CVR.Avatar` ist in beiden Linkern gebunden.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Avatar, auf dem das Skript ausgeführt wird. In anderen Inhaltstypen lautet der Rückgabewert `null` |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Der Geltungsbereich ist unbeschränkt, sodass Welt- und Prop-Skripte die Einstellung für jeden Avatar ändern können |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint [#avatarpoint]

Der in beiden Linkern gebundene C#-Typ `CVR.AvatarPoint` ist der Rückgabetyp von `Player.GetViewPoint()` und `GetVoicePoint()`. Keine der folgenden Funktionen ruft `CheckAccess` auf.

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

Im CCK-Modul haben die Methoden die folgenden Signaturen.

| C#-API | Art der Rückgabe | Rückgabewert im Spiel |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Referenz-Transform des Avatars, bei fehlendem Transform `null` (siehe unten) |
| `Vector3 GetPointPosition()` | Position im Weltkoordinatensystem | Position des Referenz-Transforms oder, falls dieser fehlt, des Ersatzpunkts |
| `Vector3 GetLocalPointPosition()` | Lokale Position | Blickposition relativ zum Kopfknochen oder Sprachposition relativ zu ihrem übergeordneten Knochen |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Position des Punkts abzüglich der Position des Wurzelobjekts des Avatars |
| `Quaternion GetPointRotation()` | Rotation im Weltkoordinatensystem | |
| `Quaternion GetLocalPointRotation()` | Lokale Rotation | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Rotation des Punkts relativ zur Rotation des Wurzelobjekts des Avatars |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Richtungen im Weltkoordinatensystem | Achsen des Referenz-Transforms oder, falls dieser fehlt, des Ersatzpunkts |

Die Punkte werden von `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` und `AvatarHeadPoint` in `Assembly-CSharp.dll` erzeugt. Beim Laden des Avatars legt das Spiel für die Blickposition einen Referenz-Transform unter dem Kopfknochen an. Bei der Sprachposition bestimmt die entsprechende Avatar-Einstellung, welchem Knochen der Transform untergeordnet wird. Das Spiel platziert den Transform an der Blick- oder Sprachposition des Avatars und richtet ihn so aus, dass seine Vorwärtsrichtung der des Avatars in der Ruhepose entspricht. Damit folgt die Blickposition den Bewegungen und Drehungen des Kopfknochens, einschließlich seiner Neigung. Für eine Zielrichtung, die genau dem Fadenkreuz entspricht, wird die Kamera über `Camera.main` abgefragt (siehe [CVR-Kameras](cvr-camera.md#the-players-view-cameramain)).

Hat der Avatar kein Humanoid-Rig oder ist der Punkt als ausgeblendet markiert, greifen alle Getter auf einen Ersatzpunkt zurück. Da er 1,6 m über dem Spielerobjekt liegt und dessen Rotation übernimmt, hat sein Vorwärtsvektor keine Neigung. Im aktuellen Spiel-Build bleibt das Flag zum Ausblenden ungesetzt. Die GameObjects der Referenz- und Ersatz-Transforms tragen den Tag `ABI_INTERNAL_OBJECT`. Über ihre Handles mit dem Geltungsbereich `ExternalContent` lassen sich die Werte lesen. Die Position der Objekte ist schreibgeschützt.

## Prop [#prop]

Der C#-Typ `CVR.Prop` kapselt ein `CVRSpawnable` und ist in beiden Linkern gebunden.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Prop, auf dem das Skript ausgeführt wird. In anderen Inhaltstypen lautet der Rückgabewert `null` |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Ruft `CVRSpawnable.Delete()` auf. Aufrufbar in Weltskripten sowie in Prop-Skripten auf dem Client des Spielers, der das Prop gespawnt hat |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Ein Handle mit dem Geltungsbereich `None`, wie ihn ein Prefab-Asset hat, wird auch bei „Any (target)“ abgewiesen.

## Portal [#portal]

Der C#-Typ `CVR.Portal` ist in beiden Linkern gebunden.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Ist das Portal nicht mehr gültig, bleibt der Aufruf ohne Wirkung |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking [#networking]

Der C#-Typ `WasmScripting.Networking` ist in beiden Linkern gebunden. Die Funktionen rufen `CheckAccess` nicht auf. Einzelheiten zur Nachrichtenübertragung und den geltenden Grenzwerten stehen unter [Netzwerk](../networking.md).

| Import | C#-API | Hinweise |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` oder `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Der Host erhält `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Die Gastlaufzeit übernimmt den Loopback, sodass beim Host keine Nachricht an den lokalen Client in der Warteschlange landet |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Liefert true, wenn durch die Nachricht mehr als 262144 Byte in der Warteschlange lägen oder wenn die Nachricht bereits für sich genommen mit ihrem 15 Byte großen Header die Grenze von 8128 Byte pro Nachrichtenpaket überschreitet |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Anzahl der Bytes, die derzeit auf das Kurzzeitlimit angerechnet werden, geteilt durch 32768. Der Quotient kann über 1 liegen |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | In diesem Spiel-Build liefert der Platzhalter das unverarbeitete Handle `0`, ohne den Besitzer zu ermitteln. Deshalb erhält die Gastlaufzeit einen `Player`-Wrapper ohne zugehörigen Spieler, und `GetInstanceOwner() == LocalPlayer.PlayerObject` ist immer falsch. Zur Bestimmung der Zuständigkeit dient das Verfahren mit der niedrigsten Netzwerk-ID aus [Netzwerk](../networking.md#authority-patterns) |
| `Networking_get_Ping_1` | `Ping` | Millisekunden |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Rückgabewert `0` in diesem Spiel-Build |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Aktuelle Unix-Zeit in Millisekunden abzüglich der Startzeit. Da die Startzeit in diesem Spiel-Build den Wert null hat, entspricht die Differenz der aktuellen Unix-Zeit |

Eingehende Nachrichten werden über den Gastexport `CVR_Networking_OnReceiveMessage` zugestellt und erreichen das Skript über den Delegaten `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

Der C#-Typ `WasmScripting.WasmUtils` ist in beiden Linkern gebunden. Die Funktionen `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` und `WasmUtils_fn_CrashVM_1` haben in `CVR.CCK.Wasm` keine öffentlichen CCK-Stubs und werden ausschließlich intern vom WASM-Modul des CCK aufgerufen. Auf dem Host liegen ihre Bindungen teils in `WasmScripting.UtilBindings`, teils in `WasmScripting.WasmUtilsBindings`.

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Geltungsbereich, den der Host dem Handle zuordnet |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Besitzerkontext der aufrufenden VM |
| `WasmUtils_fn_IsDestroyed_1` | Laufzeitumgebung | none | none | Liefert true, wenn das gekapselte Objekt nicht mehr existiert. Im Editor übernimmt `ProxyExtensions.IsDestroyed()` dieselbe Prüfung in C# |
| `WasmUtils_fn_AddWasmBehaviour_1` | Laufzeitumgebung | Any | Self (GameObject) | Hängt ein `WasmRuntimeBehaviour` an das GameObject an und übergibt dessen Behaviour-ID an `LateInitialize` |
| `WasmUtils_fn_CrashVM_1` | Laufzeitumgebung | none | none | Kennzeichnet die VM als abgestürzt und löst eine Ausnahme aus |

Da die Gastlaufzeit `WasmUtils.GetObjectContext()` selbst auswertet, gibt es für den Aufruf keinen Hostimport.

## World [#world]

Der C#-Typ `CVR.World` ist nur im Welt-Linker gebunden.

| Import | C#-API | Hinweise |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Löst in diesem Spiel-Build eine `NotImplementedException` aus |
| `World_get_Name_1` | `Name` | Beim Abruf wird eine `NotImplementedException` ausgelöst |
| `World_get_ContentId_1` | `ContentId` | Beim Abruf wird eine `NotImplementedException` ausgelöst |

## WorldSettings [#worldsettings]

Der C#-Typ `CVR.WorldSettings` ist nur im Welt-Linker gebunden. Die zugehörige Referenz steht unter [Welteinstellungen](world-settings.md).

| Import | C#-API | Besitzer | Geltungsbereich | Aufgerufene Methode |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

Der C#-Typ `WasmScripting.WorldPermissions` ist nur im Welt-Linker gebunden. Die Hostbindung heißt im CCK wie im Spiel `WasmScripting.WorldPermissionsBindings`. Einzelheiten stehen unter [Weltberechtigungen](../world-permissions.md).

| Import | C#-API | Besitzer | Geltungsbereich | Hinweise |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Liest aus dem Gastspeicher, welche Berechtigungen angefordert werden, und kann den Berechtigungsdialog öffnen |

Die erteilten Berechtigungen werden über den Gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged` zurückgemeldet und lassen sich über `WorldPermissions.CurrentPermissions` abfragen.

## FileStorage [#filestorage]

Der C#-Typ `WasmScripting.FileStorage` ist nur im Welt-Linker gebunden. Nach der Zugriffsprüfung mit `(Any, Any)`, die jede Funktion durchführt, löst `FileStorageManager` eine Ausnahme aus, falls der Welt die Berechtigung `FileStorageApiAllowed` fehlt. Einzelheiten stehen unter [Dateispeicher](../file-storage.md).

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

## APIs außerhalb des CVR-Moduls [#not-in-the-cvr-module]

Einige CVR-bezogene APIs liegen außerhalb dieses Moduls. `CVR.CVRInput` kommt ohne Hostfunktionen aus, weil es ein Struct liest, das der Host in den Gastspeicher schreibt (siehe [CVR-Eingabe](cvr-input.md)). Für `CVR.CVRCamera` enthält das CCK zwar Stubs, die zugehörigen Hostfunktionen fehlen jedoch in diesem Spiel-Build (siehe [CVR-Kameras](cvr-camera.md)).

Die Bindungen für `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` und `AddComponent` gehören zum Importmodul `UnityEngine` und sind im Namensraum `WasmScripting.Bindings.Manual` in `Assembly-CSharp.dll` manuell implementiert (siehe [Bindungsübersicht](bindings-surface.mdx)).

## Quellcode [#source]

| Code | Funktion |
| --- | --- |
| Namensraum `WasmScripting` in `Assembly-CSharp.dll` | Hostbindungen in der CCK-Fassung |
| CCK-Stubs in den Namensräumen `CVR` und `WasmScripting` (`Assembly-CSharp.dll`) | C#-API für die Skriptkompilierung |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Hostbindungen in der Spielfassung |
| `BindingManager` | Ordnet die Gruppen von Bindungen den Linkern zu |
| `WasmNetworkManager` | Verwaltet die Warteschlange für Netzwerknachrichten und die zugehörigen Grenzwerte |

## Verwandte Themen [#related]

Die Aufteilung nach Linkern und die Regeln für Zugriffsprüfungen sind in der [API-Referenz](index.md) erläutert. Ergänzende Informationen stehen unter [LocalPlayer.CharacterController](character-controller.md) und [Berechtigungen](../permissions.md).
