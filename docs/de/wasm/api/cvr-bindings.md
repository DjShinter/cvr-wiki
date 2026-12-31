---
title: CVR-API
description: "ChilloutVR-WASM-API nach Typ (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage und weitere), mit Signaturen und Verfügbarkeit."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

Über diese ChilloutVR-Typen können Skripte Spieler, Props, Avatare und Portale finden, den lokalen Spieler bewegen, Netzwerknachrichten senden und Dateien speichern. Die Tabellen führen für jedes API-Element die C#-Signatur, den Rückgabewert oder die Wirkung, die unterstützten Inhaltstypen und die beim Aufruf zu beachtenden Besonderheiten auf.

Die Tabellen gelten für CCK 4.0.3-Preview.2-WASM (CCK-WASM-Modul 0.0.86) mit dem Spiel-Build 27800895 vom 31. Dezember 2026 aus dem Branch public-scripting.

## Aufbau der Tabellen [#reading-the-tables]

Die Spalte „Verfügbar in“ gibt an, in welchen Inhaltstypen ein Aufruf wirksam ist. „Alle“ steht für Welt-, Prop- und Avatarskripte. „Welt, Prop“ kennzeichnet API-Elemente mit Zugriffsprüfung, die in Welten und Props funktionieren und in Avatarskripten eine Ausnahme auslösen, weil der aktuelle Spiel-Build Avatarskripten keinen Besitzer zuordnet und jede Prüfung einen Besitzer voraussetzt (siehe [Eigene Inhalte](index.md#your-own-content)). „Welt“ steht ausschließlich für Weltskripte. In einem Prop oder Avatar lässt sich ein solcher Aufruf kompilieren, bleibt aber ohne Wirkung und liefert einen Standardwert.

Ein Aufruf wirkt auf dem jeweiligen Client. Nur wenn die Tabellenzeile es ausdrücklich angibt, wird etwas an andere Spieler übertragen. Weltskripte laufen jedoch auf jedem Client in der Instanz und Prop-Skripte auf jedem Client, der ihre Ausführung zulässt. Deshalb betrifft eine Anweisung, die den lokalen Spieler verändert (Respawn, Teleportation, Geschwindigkeit), jeden Spieler, dessen Client sie ausführt. Soll nur ein Spieler betroffen sein, lässt sich dies vorab prüfen, beispielsweise mit `player == LocalPlayer.PlayerObject` in einem Triggerereignis oder mit `WasmUtils.GetOwnerContext()` in einem Prop.

`Player`, `Prop`, `Avatar` und die übrigen Objekte sind Referenzen auf Objekte im Spiel. Zwei Referenzen auf denselben Spieler ergeben beim Vergleich mit `==` Gleichheit. Eine Referenz auf ein nicht mehr vorhandenes Objekt (einen Spieler, der die Instanz verlassen hat, oder ein gelöschtes Prop) ergibt beim Vergleich mit `null` ebenfalls Gleichheit. Fehler erreichen das Skript als Ausnahmen mit der Fehlermeldung des Spiels (siehe [Fehlgeschlagene Aufrufe im jeweiligen Kontext](index.md#when-a-call-does-not-work-where-you-are)).

Am Anfang der Skripte werden sowohl `using CVR;` als auch `using WasmScripting;` benötigt. `Networking` und `SendType` liegen bei der Kompilierung in Unity im Namensraum `WasmScripting` und beim Build mit dem CCK in `CVR`. Ein vollqualifizierter Name führt daher in einem der beiden Fälle zu einem Fehler.

## Player [#player]

`CVR.Player` repräsentiert einen Spieler in der Instanz, einschließlich des lokalen Spielers.

| API-Element | Rückgabewert oder Wirkung | Verfügbar in | Hinweise |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Alle Spieler in der Instanz | Alle | Zuerst die anderen Spieler, zuletzt der lokale Spieler |
| `static Player[] GetRemotePlayers()` | Alle außer dem lokalen Spieler | Alle | |
| `string GetUserId()` | Benutzer-ID des Spielers | Welt, Prop | `00000000-0000-0000-0000-000000000000`, sofern der Spieler der aktuellen Welt nicht `AccessUserIdentity` gewährt hat (siehe unten) |
| `string GetUsername()` | Anzeigename des Spielers | Welt, Prop | Keine Berechtigung erforderlich |
| `short GetNetworkId()` | ID zur Adressierung von Netzwerknachrichten | Alle | Zur Identifizierung eines Spielers gegenüber anderen Clients wird diese ID anstelle des `Player`-Objekts übertragen |
| `GameObject GetGameObject()` | Wurzelobjekt des Spielers | Alle | Schreibgeschützt, da es nicht zum Inhalt des Skripts gehört |
| `AvatarPoint GetViewPoint()` | Blickposition des Avatars | Alle | Siehe [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Position, von der die Stimme des Spielers ausgeht | Alle | Kopf, eine Hand oder die Hüfte, je nach Einstellung von Voice Parent am Avatar |
| `float GetInitialHeight()` | Augenhöhe des hochgeladenen Avatars in Metern | Alle | 1,8 bei einem anderen Spieler, dessen Avatar nicht geladen ist |
| `float GetCurrentHeight()` | Aktuelle Augenhöhe über den Füßen des Spielers in Metern | Alle | Ändert sich beim Ducken, Hinlegen und Skalieren des Avatars |
| `Vector3 GetGravity()` | Auf den Spieler wirkende Schwerkraft | Alle | Einschließlich Schwerkraftzonen |
| `Avatar GetWornAvatar()` | Avatar des Spielers | Alle | `null`, solange der Avatar auf dem jeweiligen Client nicht geladen ist: während des Downloads oder der Verarbeitung, beim Warten auf den Avatarträger, wenn der Avatar durch Inhaltsfilter oder Self Moderation blockiert oder ausschließlich als Lookalike angezeigt wird, wenn das Laden fehlgeschlagen ist oder wenn der Avatar nach 60 Sekunden (Standardwert) aufgrund der Entfernung oder der Begrenzung der angezeigten Avatare entladen wurde, weil er so lange ausgeblendet war. Währenddessen erscheint das Lookalike, die Ersatzfigur oder bei einem generischen Avatar das generische Ersatzmodell. Für den lokalen Spieler lautet der Rückgabewert `null`, während der eigene Avatar lädt, nach einem Ladefehler oder einer Blockierung sowie während der Vorschau des eigenen Lookalikes. Vor 2026.6.0 wurde bei einem blockierten Avatar oder einem Ladefehler der Ersatzavatar des Spiels zurückgegeben |
| `Prop[] GetSpawnedProps()` | Vom lokalen Spieler gespawnte Props | Alle | Gibt unabhängig vom Spieler, für den die Methode aufgerufen wird, immer die eigenen Props zurück. Ein Eintrag lautet `null`, solange das jeweilige Prop noch lädt |
| `void SetOriginPosition(Vector3 targetPos)` | Kein Rückgabewert | Welt, Prop | Im aktuellen Spiel-Build nicht implementiert. Der Aufruf löst eine Ausnahme aus und das Skript erhält eine `WasmRemoteException` mit der Meldung „The method or operation is not implemented.“ Stattdessen steht `LocalPlayer.CharacterController.SetPosition` zur Verfügung |
| `void SetOriginRotation(Quaternion targetRot)` | Kein Rückgabewert | Welt, Prop | Im aktuellen Spiel-Build nicht implementiert. Der Aufruf löst eine Ausnahme aus und das Skript erhält eine `WasmRemoteException` mit der Meldung „The method or operation is not implemented.“ Stattdessen steht `LocalPlayer.CharacterController.SetRotation` zur Verfügung |

`GetUserId()` berücksichtigt auch in Prop-Skripten die Berechtigungsentscheidung des Spielers für die aktuelle Welt. Innerhalb von `OnWorldPermissionsChanged` unmittelbar nach der Zustimmung des Spielers liefert die Methode noch die leere ID, weil das Spiel die neue Entscheidung erst nach dem Aufruf der Skripte übernimmt. Die ID lässt sich später abfragen, etwa im nächsten `Update`. Siehe [Weltberechtigungen](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` ist eine statische Klasse für den Spieler am jeweiligen Rechner. Bewegung und Physik werden über `LocalPlayer.CharacterController` gesteuert, siehe die eigene Referenz zu [LocalPlayer.CharacterController](character-controller.md).

| API-Element | Rückgabewert oder Wirkung | Verfügbar in | Hinweise |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Lokaler Spieler als `Player` | Alle | Durch einen Vergleich mit `==` lässt sich der lokale Spieler in Ereignissen und Listen erkennen |
| `static float GetPlaySpaceScale()` | Höhe des eigenen Avatars geteilt durch die reale Körpergröße in VR oder durch 1,6 m im Desktop-Modus | Alle | |
| `static Vector3 GetPlaySpaceOffset()` | Horizontaler Versatz des Headsets zur Mitte des VR-Spielbereichs | Alle | Im Desktop-Modus `Vector3.zero` |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Blendet den Kopf des eigenen Avatars im Bild von `camera` aus | Welt, Prop | Die Kamera muss zum Inhalt des Skripts gehören. Mit `false` wird der Kopf wieder eingeblendet |
| `static void Respawn()` | Versetzt den lokalen Spieler an einen Spawnpunkt der Welt | Welt, Prop | Berücksichtigt die Spawnregel und den Spawnradius der Welt, lässt den Spieler von einem Sitz aufstehen, lässt geöffnete Menüs offen und löst `OnPlayerRespawned` aus |

`Respawn()` und sämtliche Setter von `CharacterController` wirken auf den Spieler, dessen Client die Anweisung ausführt. Bei einem Prop sind das alle Spieler, deren Client das Prop-Skript ausführt (standardmäßig der Spieler, der das Prop gespawnt hat, und seine Freunde). Ruft ein Prop daher `LocalPlayer.Respawn()` in `Start` auf, respawnen alle diese Spieler. Ältere Skripte, die `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` oder `IgnoreCollision` aufrufen, benötigen stattdessen die entsprechenden Methoden von `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` repräsentiert einen in der Instanz geladenen Avatar. Da Unity ebenfalls eine Klasse namens `Avatar` hat, muss in einem Skript mit `using CVR;` und `using UnityEngine;` der Name `CVR.Avatar` verwendet werden. Andernfalls schlägt der Build mit CS0104 fehl.

| API-Element | Rückgabewert oder Wirkung | Verfügbar in | Hinweise |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Alle geladenen Avatare einschließlich des eigenen | Alle | |
| `static Avatar GetCurrentAvatar()` | In einem Avatarskript der Avatar, auf dem es läuft | Alle | `null` in Welt- und Prop-Skripten |
| `Player GetWearer()` | Spieler, der den Avatar trägt | Alle | `null`, wenn niemand den Avatar trägt |
| `string GetName()` | Veröffentlichter Name des Avatars | Alle | |
| `string GetContentId()` | Inhalts-ID des Avatars | Alle | |
| `GameObject GetRootObject()` | Wurzelobjekt des Avatars | Alle | Schreibgeschützt |
| `Transform GetRootTransform()` | Wurzel-Transform des Avatars | Alle | Schreibgeschützt |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Schließt die angegebenen Layer von Kollisionen mit allen Collidern des Avatars aus | Welt, Prop | Beliebiger Avatar, nur auf dem jeweiligen Client. Ersetzt die Exclude Layers jedes Colliders, auch bei inaktiven Collidern |
| `LayerMask GetCollisionExcludeLayers()` | Zuletzt über diese API gesetzte Layermaske | Alle | `0`, bis die Maske gesetzt wird. Liest die Collider nicht aus |
| `void ResetCollisionExcludeLayers()` | Leert die Exclude Layers aller Collider des Avatars | Welt, Prop | Alle Ausschlüsse werden entfernt. Die beim Upload festgelegten Werte werden dabei nicht wiederhergestellt |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` repräsentiert einen Punkt, der den Bewegungen eines Avatars folgt. Er lässt sich mit `Player.GetViewPoint()` oder `Player.GetVoicePoint()` abfragen. Da keines dieser API-Elemente eine Zugriffsprüfung hat, funktionieren alle in Welt-, Prop- und Avatarskripten.

| API-Element | Rückgabewert |
| --- | --- |
| `Transform GetPointTransform()` | Transform des Punkts am Avatar oder `null`, solange kein Avatar geladen ist (siehe unten) |
| `Vector3 GetPointPosition()` | Position im Weltkoordinatensystem |
| `Vector3 GetLocalPointPosition()` | Position relativ zum übergeordneten Objekt des Punkts (Kopfknochen bei der Blickposition, über Voice Parent festgelegter Knochen bei der Sprachposition, Wurzelobjekt bei einem nicht humanoiden Avatar) |
| `Vector3 GetRelativePointPosition()` | Position im Weltkoordinatensystem abzüglich der Position des Wurzelobjekts des Avatars (bzw. des Spielerobjekts, solange kein Avatar geladen ist), ohne Berücksichtigung der Rotation |
| `Quaternion GetPointRotation()` | Rotation im Weltkoordinatensystem |
| `Quaternion GetLocalPointRotation()` | Rotation relativ zum übergeordneten Objekt des Punkts |
| `Quaternion GetRelativePointRotation()` | Rotation relativ zur Rotation des Wurzelobjekts des Avatars (bzw. des Spielerobjekts, solange kein Avatar geladen ist) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Achsen des Punkts im Weltkoordinatensystem |

Beim Laden eines Avatars platziert das Spiel den Blickpunkt am Kopfknochen in der festgelegten Blickposition und richtet ihn so aus, dass seine Vorwärtsrichtung der des Avatars in der Ruhepose entspricht. Der Sprachpunkt liegt an der Sprachposition auf dem durch Voice Parent bestimmten Knochen. Beide Punkte folgen den Bewegungen des jeweiligen Knochens, sodass der Blickpunkt auch die Neigung des Kopfknochens übernimmt. Für eine Zielrichtung, die mit dem Desktop-Fadenkreuz übereinstimmen muss, wird die Kamera über `Camera.main` abgefragt (siehe [CVR-Kameras](cvr-camera.md#the-players-view-cameramain)).

Bei einem nicht humanoiden Avatar fehlt der Kopfknochen, sodass das Spiel beide Punkte dem Wurzelobjekt des Avatars an der jeweiligen Blick- und Sprachposition unterordnet. `GetPointTransform()` liefert weiterhin einen Transform, dessen Rotation jedoch nur der des Wurzelobjekts des Avatars folgt und dessen Vorwärtsvektor deshalb keine Neigung aufweist.

Solange der Client einen anderen Spieler als dessen [Lookalike](/avatars/lookalikes) oder als Ersatzfigur anzeigt (der Avatar lädt, ist aufgrund der Entfernung ausgeblendet, wurde blockiert oder konnte nicht geladen werden), lesen alle Getter außer `GetPointTransform()` die Blick- oder Sprachposition des Ersatzmodells, die dessen Kopf folgt. Die lokalen Werte beziehen sich dann auf den Kopf des Ersatzmodells. `GetPointTransform()` liefert weiterhin den Punkt am eigentlichen Avatar, solange dieser ausgeblendet, aber noch geladen ist, und `null`, sobald kein Avatar mehr geladen ist.

Wird der Avatar eines Spielers über das Netzwerk als generisch übertragen, erscheint er für Betrachter als generisches Ersatzmodell des Spiels anstelle eines humanoiden Lookalikes oder der Ersatzfigur. Bei einem Ladefehler erscheint hingegen auch hier die rote Ersatzfigur. Da das generische Ersatzmodell weder eine Blick- noch eine Sprachposition besitzt, lesen die Getter den Punkt des ausgeblendeten Avatars, solange dieser noch geladen ist. Andernfalls verwenden sie einen Punkt 1,6 m über dem Spielerobjekt mit dessen Rotation. Derselbe Punkt wird bei einem anderen Spieler verwendet, wenn weder ein Avatar geladen ist noch ein Lookalike oder eine Ersatzfigur vorhanden ist.

Beim lokalen Spieler sind die Ersatzfigur während des Ladens des eigenen Avatars, nach einem Ladefehler oder einer Blockierung sowie das Lookalike während seiner Vorschau wie ein Avatar eingerichtet. Deshalb folgen sowohl die Punkte als auch `GetPointTransform()` dem jeweiligen Modell. Die Transforms der Punkte gehören nicht zum Inhalt des Skripts und lassen sich nur lesen.

## Prop [#prop]

`CVR.Prop` repräsentiert ein in der Instanz gespawntes Prop.

| API-Element | Rückgabewert oder Wirkung | Verfügbar in | Hinweise |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Alle Props in der Instanz | Alle | Ein Eintrag lautet `null`, wenn für das Prop auf diesem Client kein Objekt geladen ist, beispielsweise während des Downloads oder nach dem Ausblenden durch den Spieler |
| `static Prop GetCurrentProp()` | In einem Prop-Skript das Prop, auf dem es läuft | Alle | `null` in Welt- und Avatarskripten |
| `Player GetSpawner()` | Spieler, der das Prop gespawnt hat | Alle | `null`, wenn dieser Spieler nicht in der Instanz ist |
| `string GetName()` | Veröffentlichter Name des Props | Alle | |
| `string GetContentId()` | Inhalts-ID des Props | Alle | |
| `GameObject GetRootObject()` | Wurzelobjekt des Props | Alle | Schreibgeschützt, sofern das Prop nicht zum eigenen Inhalt des Skripts gehört |
| `Transform GetRootTransform()` | Wurzel-Transform des Props | Alle | Schreibgeschützt, sofern das Prop nicht zum eigenen Inhalt des Skripts gehört |
| `void Destroy()` | Entfernt das Prop | Welt, Prop | In einem Prop darf nur die Kopie auf dem Client des Spielers, der das Prop gespawnt hat, die Methode aufrufen. Bei jeder anderen Kopie wird eine Ausnahme ausgelöst (siehe unten) |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Schließt die angegebenen Layer von Kollisionen mit allen Collidern des Props aus | Welt, Prop | Beliebiges Prop, nur auf dem jeweiligen Client. Ersetzt die Exclude Layers jedes Colliders |
| `LayerMask GetCollisionExcludeLayers()` | Zuletzt über diese API gesetzte Layermaske | Alle | `0`, bis die Maske gesetzt wird |
| `void ResetCollisionExcludeLayers()` | Leert die Exclude Layers aller Collider des Props | Welt, Prop | Entfernt alle Ausschlüsse |

Die Wirkung von `Destroy()` hängt davon ab, wer das Prop gespawnt hat. Stammt es vom lokalen Spieler, wird es für alle gelöscht. Ein fremdes Prop wird lediglich auf diesem Client ausgeblendet, entsprechend der Menüoption Hide. Props, die Teil der Welt sind oder vom Spiel gespawnt wurden, bleiben unberührt. Da ein Weltskript auf jedem Client läuft, wird das Prop bei einem Aufruf von `Destroy()` auf allen Clients gelöscht. Der Client des Spielers, der es gespawnt hat, entfernt es dabei für alle.

Dieses Prop-Skript entfernt das eigene Prop nach einer Minute. Nur die Kopie auf dem Client des Spielers, der das Prop gespawnt hat, wird aktiv, da nur diese `Destroy()` aufrufen darf.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

`CVR.Portal` repräsentiert ein Portal in der Instanz. Das Skript erhält Portale über `OnPortalCreated(Portal portal)` und `OnPortalDestroyed(Portal portal)`, siehe [Ereignisse](../events.md).

| API-Element | Rückgabewert oder Wirkung | Verfügbar in | Hinweise |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Spieler, der das Portal platziert hat | Alle | `null`, sobald das Portal entfernt wurde oder wenn der Spieler nicht in der Instanz ist |
| `GameObject RootObject { get; }` | Wurzelobjekt des Portals | Alle | `null`, sobald das Portal entfernt wurde |
| `Transform RootTransform { get; }` | Wurzel-Transform des Portals | Alle | `null`, sobald das Portal entfernt wurde |
| `Vector3 GetPosition()` | Position des Portals | Alle | `Vector3.zero`, sobald das Portal entfernt wurde |
| `Quaternion GetRotation()` | Rotation des Portals | Alle | `Quaternion.identity`, sobald das Portal entfernt wurde |
| `void SetPosition(Vector3 position)` | Verschiebt das Portal | Welt, Prop | Beliebiges Portal, nur auf dem jeweiligen Client. Bleibt nach dem Entfernen des Portals ohne Wirkung |
| `void SetRotation(Quaternion rotation)` | Dreht das Portal | Welt, Prop | Wie `SetPosition` |
| `bool IsAnchored()` | Gibt an, ob das Portal einem anderen Objekt untergeordnet ist | Alle | Normalerweise nur bei Portalen wahr, die mit dem CCK in der Welt platziert wurden |

Im Gegensatz zu den anderen Typen ergibt der Vergleich eines `Portal` mit `null` auch nach dem Schließen des Portals keine Gleichheit. Stattdessen lässt sich `portal.RootObject == null` prüfen.

## Networking [#networking]

`Networking` sendet Bytes zwischen den Kopien eines Skripts auf verschiedenen Clients. Unter [Netzwerk](../networking.md) sind die Zustellung, die Übertragungslimits und Verfahren zur Bestimmung des zuständigen Clients beschrieben.

| API-Element | Rückgabewert oder Wirkung | Verfügbar in | Hinweise |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Reiht eine Nachricht an denselben Inhalt auf anderen Clients in die Warteschlange ein | Alle | Bei `playerIds` mit dem Wert `null` oder einem leeren Array geht die Nachricht an alle anderen Spieler. Bei einer Liste werden die eigene ID und IDs nicht anwesender Spieler übersprungen. Bleibt keine ID übrig, wird nichts gesendet |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Gleiche Funktion, sendet `writer.Span` | Alle | Siehe [BufferReader und BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Ereignishandler mit der Signatur `void (Player sender, Span<byte> message)` | Alle | Ein gewöhnliches Delegatenfeld. Der Handler wird mit `+=` hinzugefügt, da `=` die von anderen Behaviours hinzugefügten Handler ersetzt. Der Span ist nur während des Aufrufs gültig, sodass dauerhaft benötigte Daten kopiert werden müssen |
| `static bool WillMessageBeDropped(int messageSize)` | Gibt an, ob eine Nachricht dieser Größe derzeit verworfen würde | Alle | |
| `static float NetworkCloggedPercentage()` | Auslastung des Kurzzeitlimits für das Senden | Alle | Anteil zwischen 0 und 1 statt eines Prozentwerts |
| `static int Ping { get; }` | Laufzeit für Hin- und Rückweg zum Spielserver in Millisekunden | Alle | |
| `static Player GetInstanceOwner()` | Kein tatsächlicher Spieler | Alle | Platzhalter in diesem Build. Der Rückgabewert entspricht keinem Spieler. Zur Bestimmung der Zuständigkeit dient das Verfahren mit der niedrigsten Netzwerk-ID unter [Netzwerk](../networking.md) |
| `static long GetServerStartTime()` | `0` | Alle | Platzhalter in diesem Build |
| `static long GetServerUptime()` | Aktuelle Unix-Zeit in Millisekunden | Alle | Da die Startzeit `0` beträgt |

Nachrichten mit mehr als 8113 Byte oder Nachrichten, durch die die Warteschlange 262144 Byte überschreiten würde, werden ohne Fehlermeldung verworfen. Dasselbe gilt für alle Nachrichten, die gesendet werden, während der Client nicht verbunden ist. `SendType` umfasst `Unreliable`, `UnreliableSequenced` und `Reliable`. Im aktuellen Spiel-Build wird `UnreliableSequenced` genauso behandelt wie `Unreliable`. Mit `loopback: true` wird auch der eigene Handler `OnReceiveMessage` sofort mit dem lokalen Spieler als Absender aufgerufen, ohne das Netzwerk zu durchlaufen.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` liefert Informationen über das Skript selbst und über Objekte. Keines der API-Elemente führt eine Zugriffsprüfung durch.

| API-Element | Rückgabewert | Hinweise |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` oder `Avatar`, je nach Inhaltstyp, für den der Build erstellt wurde | Steht bereits beim Build fest und verursacht daher keinen Laufzeitaufwand |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` für eigene Inhalte, `ExternalContent` für alle anderen und `None` für ein Prefab-Asset | Vor dem Ändern eines Objekts, das nicht vom Skript erstellt wurde, ist dieser Wert zu prüfen. Ein gelöschtes Objekt behält seinen bisherigen Wert, weshalb zuerst `== null` geprüft werden sollte |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` auf dem Client des Spielers, der das Prop gespawnt hat, `Other` auf allen anderen Clients. Welt: `Any`. Avatar: `None` in diesem Build | Eine Welt erhält `Any` anstelle von `Self`, das der Kommentar im CCK angibt. In gemeinsam von Welten und Props genutztem Code lässt sich `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` prüfen |

Die Werte lauten `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4 sowie `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3 und `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` ergänzt `bool IsDestroyed(this object obj)`, das wahr ergibt, sobald das Objekt nicht mehr existiert. Die Prüfung entspricht `obj == null`. Das Hinzufügen einer eigenen `WasmBehaviour`-Klasse mit `GameObject.AddComponent<T>()` scheint möglich, löst im aktuellen Spiel-Build allerdings eine Ausnahme aus (siehe [Nicht verfügbare APIs](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` funktioniert dagegen im Spiel. Der Aufruf stoppt alle Skripte der eigenen Welt oder der jeweiligen Kopie des eigenen Props oder Avatars auf diesem Client, bis der Inhalt erneut geladen wird. Da die Methode nur in der API für den Build vorhanden ist, muss der Aufruf innerhalb von `#if CVR_SCRIPTING_ENVIRONMENT` stehen, damit die Kompilierung in Unity nicht fehlschlägt (siehe [Grenzwerte](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` ist zur Beschreibung der aktuellen Welt vorgesehen. Alle drei API-Elemente sind ausschließlich für Weltskripte gebunden, im aktuellen Spiel-Build jedoch nicht implementiert. Der Aufruf löst eine Ausnahme aus und das Skript erhält eine `WasmRemoteException` mit der Meldung „The method or operation is not implemented.“ Ein `catch (NotImplementedException)` fängt diese Ausnahme nicht ab. Dazu ist `Exception` erforderlich.

| API-Element | Vorgesehener Rückgabewert |
| --- | --- |
| `static World GetCurrentWorld()` | Aktuelle Welt |
| `string Name { get; }` | Name der Welt |
| `string ContentId { get; }` | Inhalts-ID der Welt |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` blendet für den lokalen Spieler Props oder andere Spieler aus. Beide Methoden funktionieren ausschließlich in Weltskripten und bleiben in Props und Avataren ohne Wirkung. Unter [Welteinstellungen](world-settings.md) ist beschrieben, was der Spieler dabei sieht.

| API-Element | Wirkung |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` entfernt eigene Props, blendet alle fremden Props aus und verhindert das Spawnen auf diesem Client |
| `static void SetPlayerVisibility(bool visibility)` | `false` blendet alle anderen Spieler auf diesem Client aus |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` fordert beim Spieler den Zugriff auf Benutzer-IDs und Dateispeicher an. Berechtigungen lassen sich nur in Weltskripten anfordern. Unter [Weltberechtigungen](../world-permissions.md) sind die Berechtigungsabfrage und der Speicherort der Entscheidungen beschrieben.

| API-Element | Typ und Standardwert | Bedeutung |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` liefert die tatsächlichen IDs |
| `FileStorageApiAllowed` | `bool`, `false` | Aufrufe von `FileStorage` funktionieren |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` kann Dateien lesen, die der Spieler im Speicherordner der Welt abgelegt hat. Im aktuellen Spiel-Build wird diese Berechtigung auch zum Anlegen neuer Dateien benötigt (siehe [FileStorage](#filestorage)) |
| `FileStorageStorageLimit` | `long`, `4194304` | Speicherkontingent in Byte (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Reserviert, da der aktuelle Spiel-Build keine HTTP-API besitzt |
| `HttpAllowedDomains` | `string[]`, `null` | Reserviert. Jeder Eintrag muss mit `https://` beginnen, andernfalls löst `Request` eine Ausnahme aus |
| `static WorldPermissions CurrentPermissions { get; }` | | Vom Spieler erteilte Berechtigungen, die vor dem Aufruf von `OnWorldPermissionsChanged` aktualisiert werden |
| `static void Request(WorldPermissions permissions)` | | Zeigt die Berechtigungsabfrage höchstens einmal pro Ladevorgang der Welt an und nur, wenn die Anfrage von der bisherigen Entscheidung des Spielers abweicht |

Die Antwort des Spielers wird über `void OnWorldPermissionsChanged(WorldPermissions permissions)` zurückgemeldet. Das Ereignis wird auf jedem Behaviour der Welt ausgelöst, unabhängig davon, ob es aktiviert ist. Wird das Argument nicht benötigt, funktioniert auch `void OnWorldPermissionsChanged()`.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` liest und schreibt Dateien der aktuellen Welt auf dem Rechner des Spielers. Die API funktioniert ausschließlich in Weltskripten. Bis der Spieler die Berechtigung für den Dateispeicher erteilt hat, lösen alle Aufrufe außer `GetTotalCapacity()` eine Ausnahme mit der Meldung `File Storage API is currently not permitted.` aus. Unter [Dateispeicher](../file-storage.md) sind Dateinamen, Speicherkontingente und Fehler beschrieben.

| API-Element | Rückgabewert oder Wirkung |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Gesamte Datei. Existiert sie nicht, wird eine Ausnahme ausgelöst. Deshalb sollte zuerst `FileExists` geprüft werden |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` Byte ab `offset` oder eine leere Datei, wenn der Bereich über das Dateiende hinausreicht |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Ersetzt die Datei durch `bytes` oder legt sie an (siehe unten) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Vorgesehen zum Schreiben von `bytes` ab `offset` in einer vorhandenen Datei. Im aktuellen Spiel-Build überschreibt `offset` 0 den Dateianfang und erhält den Rest. Bei jedem `offset` größer als 0 werden `bytes` stattdessen am Ende der gesamten Datei angehängt. Existiert unter dem Namen noch keine Datei, wird eine Ausnahme ausgelöst. Um Bytes innerhalb der Datei zu ändern, muss die Datei gelesen, geändert und vollständig mit `WriteFile(string, Span<byte>)` zurückgeschrieben werden (siehe [Dateispeicher](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Löscht die Datei |
| `static void RenameFile(string oldFileName, string newFileName)` | Benennt die Datei um. Bleibt ohne Wirkung, wenn die alte Datei fehlt, und löst eine Ausnahme aus, wenn der neue Name bereits existiert |
| `static bool FileExists(string fileName)` | Gibt an, ob die Datei existiert |
| `static string[] GetFiles()` | Namen der Dateien der Welt |
| `static int GetFileSize(string fileName)` | Dateigröße auf dem Datenträger. Von der Welt geschriebene Dateien enthalten zusätzlich einen kleinen Header, sodass die Dateigröße die Größe der Daten übersteigt |
| `static long GetTotalSize()` | Speicherplatz, den die Dateien der Welt auf dem Datenträger belegen, in Byte |
| `static long GetTotalCapacity()` | Vom Spieler gewährtes Speicherkontingent in Byte |

Im aktuellen Spiel-Build wird ein Name, unter dem noch keine Datei existiert, nur gefunden, wenn der Spieler auch `FileStorageReadRawFiles` gewährt hat. Ohne diese Berechtigung lösen `WriteFile` mit einem neuen Namen, `RenameFile` mit einem neuen Namen sowie `ReadFile`, `GetFileSize` und `DeleteFile` mit einem nicht vorhandenen Namen eine `ArgumentNullException` aus. Daher sollte `FileStorageReadRawFiles` zusammen mit `FileStorageApiAllowed` angefordert und vor dem Lesen `FileExists` geprüft werden. Unter [Dateispeicher](../file-storage.md) sind alle Abweichungen aufgeführt.

`CVRFile` besitzt `int Length` und `Bytes`. `Bytes` ist im Build ein `Span<byte>` und in Unity ein `byte[]`. Die Nutzung als Span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`) lässt sich in beiden Fällen kompilieren.

## CVRInput und weitere Typen [#cvrinput-and-the-rest]

`CVR.CVRInput` liest Bewegungs- und Blickeingaben sowie Tastenzustände des lokalen Spielers und ermöglicht es Weltskripten, diese zu überschreiben. Die eigene Referenz dazu steht unter [CVR-Eingabe](cvr-input.md). `CVR.CVRClone` und `CVR.CVRCamera` erscheinen in einigen Fassungen der API, lassen sich in diesem Build jedoch nicht verwenden (siehe [Nicht verfügbare APIs](not-exposed.md#in-the-module-but-not-callable) und [CVR-Kameras](cvr-camera.md)).

## Verwandte Themen [#related]

Die [API-Referenz](index.md) erläutert die Zugriffsregeln für eigene Inhalte und das Verhalten bei fehlgeschlagenen Aufrufen. Die [Typreferenz](/wasm/api/types/) enthält eine Seite pro Typ mit Kennzeichnungen zur Verfügbarkeit. Unter [Berechtigungen](../permissions.md) werden die Zugriffsprüfungen genauer beschrieben.
