---
title: "Kontext und Berechtigungen"
description: "Welche Spieler ChilloutVR-Lua-Skripte ausführen, was diese an Avataren, Props und Welten lesen und ändern dürfen und Fehler bei verweigerten Aufrufen."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Jedes Lua-Skript wird innerhalb des Inhalts ausgeführt, mit dem es hochgeladen wurde. Bei jedem Aufruf prüft das Spiel drei Kriterien: den Inhaltstyp (Avatar, Prop oder Welt), ob der lokale Spieler Besitzer des Inhalts ist und ob das angesprochene Objekt zum selben Inhalt wie das Skript gehört. Lesezugriffe sind fast überall zulässig. Änderungen beschränken sich größtenteils auf den eigenen Inhalt, und einige Aufrufe sind dem Besitzer vorbehalten. Da unzulässige Aufrufe einen Fehler auslösen, der das Skript beendet, beschreibt diese Seite, wie sich solche Fehler vermeiden lassen.

## Ausführung von Skripten auf den Clients [#which-players-run-your-script]

Lua bietet keine Netzwerkfunktionen. Jeder Spieler, bei dem ein Skript läuft, führt daher eine eigene Kopie auf seinem Computer aus. Welche Spieler überhaupt eine Kopie ausführen, hängt vom Inhaltstyp und einer Option an der Komponente `CVR Lua ClientBehaviour` ab.

| Inhalt | Option aktiviert (Standard) | Option deaktiviert |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Das Skript läuft ausschließlich auf dem Client des Avatarträgers. Auf allen anderen Clients startet es gar nicht. | Jeder Client, der den Avatar lädt, führt eine eigene Kopie aus. Nur auf dem Client des Avatarträgers ist `IsWornByMe` gleich `true`. |
| Prop ("Run only for Prop's Spawner") | Das Skript läuft ausschließlich auf dem Client des Spielers, der das Prop gespawnt hat. Auf anderen Clients wird die Komponente beim Laden des Props entfernt. | Jeder Client, der das Prop lädt, führt eine eigene Kopie aus. Nur auf dem Client des Spielers, der das Prop gespawnt hat, ist `IsSpawnedByMe` gleich `true`. |

Für Weltskripte gibt es diese Option nicht. Jeder Spieler in der Welt führt eine eigene Kopie aus.

Die Option sollte aktiviert bleiben, sofern die anderen Clients den Code nicht tatsächlich ausführen müssen, etwa für eine lokale Animation, die sich nicht mit dem Animator des Avatars umsetzen lässt. Beim Deaktivieren der Option an einem Avatar gibt das CCK eine Warnung aus.

Spieler können die Ausführung von Skripten auch blockieren. In den Spieleinstellungen gibt es jeweils einen Inhaltsfilter Scripts für Avatare und für Props. Standardmäßig lassen beide Filter Skripte nur in Inhalten zu, die von einem Freund getragen oder gespawnt wurden. Für den eigenen Avatar und die eigenen Props gilt dieselbe Freigabe wie für die eines Freundes. Erzwingt ein Spieler über Self Moderation die Anzeige eines Avatars (Force Show unter Avatar Visibility in der Spielerliste des Quick Menu), werden dessen Skripte auch dann ausgeführt, wenn der Filter sie blockieren würde. Bei erzwungener Anzeige eines Props gilt diese Ausnahme nicht. Weltskripte sind von diesen Filtern ausgenommen. Die möglichen Filterwerte sind unter [Inhaltsfilterung](/cck/content-filtering#filter-settings) aufgeführt.

Wird ein Skript blockiert, erscheint für den Spieler keine Meldung und das Skript startet gar nicht. Skripte laufen außerdem nur auf den optionalen Steam-Branches public-scripting und public-nightly. Der Standardbranch public entfernt Lua-Komponenten aus allen Inhalten. Avatare und Props sollten deshalb auch ohne Skriptausführung ein brauchbares Erscheinungsbild und Verhalten behalten.

Obwohl Lua keine Nachrichten zwischen Spielern senden kann, lässt sich für alle Spieler dasselbe Ergebnis sichtbar machen. Dazu bleibt die Option aktiviert, sodass nur die Skriptkopie des Besitzers Entscheidungen trifft und Änderungen an bereits vom Spiel synchronisierten Werten vornimmt. Bei einem Prop wird die Bewegung des Wurzelobjekts (das Objekt mit `CVR Spawnable`) oder eines für Sub-Sync konfigurierten untergeordneten Objekts an alle Spieler übertragen. Mit `SetValue(index, value)` am `CVR Spawnable` des Props wird einer seiner Synchronisierungswerte gesetzt (Index `0` entspricht dem ersten Wert im Inspector, vor der Komponentensuche muss das Modul `CVR.CCK` geladen werden). Der dadurch gesteuerte Animator-Parameter ändert sich bei allen Spielern. Bei einem Avatar ändert `SetParameter` am Avatar des Trägers einen synchronisierten Parameter für alle Spieler, genauso wie das Menü ([AvatarAPI](./avatar-api#animator-parameters)).

## Lese- und Schreibzugriffe auf Objekte [#reading-and-changing-objects]

Ein Skript kann fast alles lesen, worauf es Zugriff hat, darunter die Avatare anderer Spieler, von anderen Spielern gespawnte Props, Objekte in der Welt und Raycast-Treffer. Abgesehen von den wenigen unter der Tabelle genannten Methoden darf es nur Objekte ändern, die zum selben Inhalt wie das Skript gehören.

| Inhaltstyp des Skripts | Änderbare Objekte |
| --- | --- |
| Avatar | Alle Objekte innerhalb der Hierarchie des Avatar-Wurzelobjekts. |
| Prop | Alle Objekte innerhalb der Hierarchie des Prop-Wurzelobjekts (das Objekt mit `CVR Spawnable`). |
| Welt | Objekte in der Weltszene. |

Jeder Setter einer Eigenschaft an einem Objekt außerhalb des eigenen Inhalts löst einen Fehler aus. Dasselbe gilt für die meisten Methoden, die Änderungen vornehmen, beispielsweise `SetActive`, die Methoden von `Transform` und die Setter von `Animator`. Manche Methoden umgehen diese Prüfung und funktionieren an jedem für das Skript erreichbaren Objekt. Dazu gehören `Rigidbody.AddForce` und die anderen Methoden zur Krafteinwirkung, `AudioSource.Play` und `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` an TextMeshPro-Texten, `SetParameter` an beliebigen Avataren ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, die meisten Methoden von `CVRPickupObject`, `CVRAttachment.DeAttach` sowie `CallGlobalFunction`, `Crash` und `Destroy` am `CVR Lua ClientBehaviour` eines anderen Skripts ([Lua Behaviour](./lua-behaviour)). Da auch Skripte auf fremden Inhalten diese Methoden an Objekten des eigenen Inhalts aufrufen können, sollte dessen Funktion bei solchen Aufrufen erhalten bleiben. Mit `UnityEngine.GameObject("name")` aus dem Code erstellte Objekte werden zusammen mit dem eigenen Inhalt entfernt. Sie liegen jedoch auf der obersten Ebene der Szene außerhalb des eigenen Wurzelobjekts und gelten somit für Avatar- und Prop-Skripte ebenfalls als fremder Inhalt.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

Dieselbe Regel gilt für [Bound Objects](./globals#bound-objects). Ein Eintrag, der auf ein Objekt außerhalb des eigenen Inhalts verweist, liefert `nil`. Die Ursache steht im Skriptlog. Prefabs lassen sich ausschließlich in Weltskripten binden.

## Aufrufe, die dem Besitzer vorbehalten sind [#calls-that-need-the-owner]

Besitzer eines Avatars ist dessen Träger, Besitzer eines Props der Spieler, der es gespawnt hat. Weltskripte werden immer mit Besitzerberechtigungen ausgeführt. Solange die zuvor beschriebene Option aktiviert ist, läuft das Skript ohnehin nur beim Besitzer. Die Einschränkungen dieser Aufrufe werden daher relevant, sobald die Option deaktiviert wird.

| Aufruf | Berechtigte Spieler |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | Der Besitzer. Siehe [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` und die anderen Gewichtungen über `SetBodyControl*` | Der Besitzer. |
| `Storage.Private` sowie `Set*` und `Clear()` an beiden Speicherbereichen | Der Besitzer. Lesezugriffe auf `Storage.Public` sind für alle zulässig. Siehe [Storage](./storage). |

Bewegungsaufrufe wie `TeleportPlayerTo`, `AddForce` und `SetPosition` setzen keine Besitzerberechtigungen voraus. Das Spiel wendet sie jedoch nur an, wenn sowohl die Bewegungseinstellungen des Spielers als auch die Welt dies zulassen. Die Regeln sind unter [Berechtigungen für Aufrufe](./player-api#who-can-call-what) beschrieben.

## Aufrufe für bestimmte Inhaltstypen [#calls-that-only-work-on-one-content-type]

Der größte Teil der API funktioniert gleichermaßen in Avatar-, Prop- und Weltskripten. Für die folgenden API-Elemente gelten Einschränkungen.

| Nur in | API-Elemente |
| --- | --- |
| Weltskripten | Erstellen von Meshes (`UnityEngine.Mesh()` oder `UnityEngine.NewMesh()`) und alle API-Elemente von `Mesh` und `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` und `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, die CCK-Komponenten `CVRVideoPlayer` mit seinen Playlists und `CVRVariableBuffer` sowie die Schnittstelle `RCC`. |
| Avatar-Skripten | `AvatarAPI.CurrentAvatar` und `UnityEngine.AudioRenderer` (nur für den Avatarträger). |

Ein solcher Aufruf aus einem unzulässigen Inhaltstyp löst einen Fehler aus, der den Inhaltstyp nennt, etwa `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Verweigerte Aufrufe [#when-a-call-is-denied]

Ein verweigerter Aufruf löst einen Lua-Fehler aus, dessen Meldung die fehlgeschlagene Prüfung benennt.

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

Der Fehler beendet die Ereignisfunktion, aus der der Aufruf stammt, und stoppt das Skript dauerhaft. Das Spiel protokolliert ihn als `Script Runtime Exception (Deferred): ...` mit anschließender Fehlermeldung und Zeilenangabe und deaktiviert die Komponente. Das Skript bleibt gestoppt, bis der Inhalt erneut geladen wird. Da Fehler im Skript aufgrund der fehlenden Funktionen `pcall` und `xpcall` nicht abgefangen werden können, muss die Prüfung vor dem Aufruf erfolgen. Unmittelbar vor dem Fehler schreibt das Spiel außerdem eine mit `<CVRLuaContext` beginnende Zeile ins Log, aus der der Inhaltstyp und der Besitzerkontext des Skripts hervorgehen.

| Text in der Fehlermeldung | Bedeutung | Abhilfe |
| --- | --- | --- |
| `AVATAR`, `PROP` oder `WORLD object context` | Das API-Element steht für diesen Inhaltstyp nicht zur Verfügung. | Die obige Tabelle beachten oder den Code in einen Inhalt des entsprechenden Typs verlagern. Bei mehrfach verwendeten Skripten zuerst `RunningInAvatar`, `RunningInProp` oder `RunningInWorld` prüfen. |
| `OTHER owner context` | Der lokale Spieler trägt den Avatar nicht oder hat das Prop nicht gespawnt. | Die Funktion vorzeitig verlassen, sofern weder `IsWornByMe` noch `IsSpawnedByMe` wahr ist, oder die Option für die Ausführung nur beim Besitzer aktiviert lassen. |
| `EXTERNAL_CONTENT scope context` | Das Objekt gehört zu einem anderen Avatar, einem anderen Prop oder zur Welt. | Das Objekt nur lesen und Änderungen auf Objekte des eigenen Inhalts beschränken. |
| `INTERNAL scope context` | Das Objekt gehört zum Spiel selbst, etwa zum Spieler-Rig oder zu den Menüs. | Statt der Objekte die Spiel-APIs (`PlayerAPI`, `AvatarAPI`) verwenden. |
| `NONE scope context` | Das Objekt ist ein Prefab-Asset und kein Szenenobjekt. | Ein Prefab-Asset lässt sich aus Lua weder lesen noch ändern, da jedes API-Element daran diesen Fehler auslöst. Ein Weltskript kann es binden, an `GameObject.Instantiate` übergeben und anschließend mit der Kopie arbeiten. |

## Zugriffsprüfungen in wiederverwendbarem Code [#guarding-shared-code]

Kann ein Skript auch auf den Clients anderer Spieler laufen oder wird es für mehrere Inhaltstypen verwendet, sollte es die Zugriffsberechtigung vor dem Aufruf von besitzer- oder inhaltstypspezifischen API-Elementen prüfen.

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Durch das Laden von `UnityEngine` kann das Spiel den Collider an `OnTriggerEnter` übergeben ([Ereignisse](./events#how-the-game-finds-your-functions)). Die Layerprüfung verhindert, dass der lokale Spieler durch Collider anderer Spieler oder durch Props respawnt.

Diese Prüfungen finden auf dem Computer des jeweiligen Spielers statt. Sie bestimmen das Verhalten des Skripts auf dem jeweiligen Client und legen keine Berechtigungen für Aktionen innerhalb der Instanz fest. Welche Folgen dies für sicherheitsrelevante Funktionen hat, erläutert die Seite [Sicherheit](../security).

## Verwandte Themen [#related]

Die Seite [Globale Variablen](./globals) führt die Kontextflags auf, [Ereignisse](./events) die vom Spiel aufgerufenen Funktionen und die [Bindungsübersicht](./bindings) die für Lua zugänglichen Typen. Für WASM-Skripte gilt ein ähnliches Modell, das unter [Berechtigungen](/wasm/permissions) beschrieben ist.
