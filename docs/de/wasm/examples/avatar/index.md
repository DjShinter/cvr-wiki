---
title: Beispiele im Avatarkontext
description: "Was ein WASM-Skript auf einem Avatar im aktuellen Spielbuild tun kann, wo es an Grenzen stößt und welche Alternativen du hast."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Ein Avatarskript läuft auf jedem Client, der den Avatar lädt, auch bei anderen Spielern. Avatar-Module nutzen dieselben Bindungen wie Props. Deshalb sind `FileStorage`, `WorldPermissions`, `WorldSettings` und `World` dort leere Stubs. Im aktuellen Spielbuild erhält das Wurzelobjekt eines Avatars außerdem keinen Skriptkontext. Daher löst jeder Aufruf mit Zugriffsprüfung eine Ausnahme aus. Lies den nächsten Abschnitt, bevor du ein Skript für einen Avatar baust.

## Stand in 4.0.3-Preview.2-WASM

Im aktuellen Spielbuild weist `CVRScriptContext` nur Wurzelobjekten mit `CVRSpawnable` (Prop) oder `CVRWorld` (Welt) einen Kontext zu. Ein Avatar-Wurzelobjekt (`CVRAvatar`) erhält sowohl als Objektkontext als auch als Besitzerkontext `None`. Jede Bindung mit Zugriffsprüfung löst damit eine `WasmAccessDeniedException` aus, weil `None` keinen der geforderten Besitzerkontexte erfüllt, auch `Any` nicht.

Das betrifft alle Unity-Member außer `Debug.Log*`, `Object.ToString` und `Object.GetHashCode`. Aufrufe wie `transform.position`, `Time.time` und `GetComponent` lösen also eine Ausnahme aus. Das gilt auch für CVR-Aufrufe mit Zugriffsprüfung wie `Player.GetUsername`, `LocalPlayer.Respawn` und `Avatar.SetCollisionExcludeLayers`. Objekte innerhalb des Avatars gelten nicht als Teil des Geltungsbereichs `Self`. Dadurch scheitern Schreibzugriffe wie `GameObject.SetActive` auf die eigenen Kindobjekte. `WasmUtils.GetOwnerContext()` liefert `None`, selbst wenn du `Self` oder `Other` erwarten würdest.

Aufrufe ohne Zugriffsprüfung funktionieren weiterhin. Dazu zählen `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, die übrigen Getter von `Player`, `Avatar`, `AvatarPoint`, `Prop` und `Portal`, außerdem `LocalPlayer.PlayerObject`, die Getter von `LocalPlayer.CharacterController` und das Lesen von `CVRInput`. Da die nötigen Aufrufe ohne Zugriffsprüfung auskommen, kannst du `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` vergleichen, um den Träger zu erkennen.

Die Aufrufe von `Networking` funktionieren, erreichen aber nur einen Teil der Clients. Die Netzwerk-ID wird aus dem Namen des Wurzelobjekts abgeleitet. Das Spielerobjekt des Trägers heißt auf seinem Client `_PLAYERLOCAL`. Bei allen anderen ist es nach seiner Benutzer-ID benannt. Deshalb hat die Kopie des Trägers eine andere Netzwerk-ID als alle anderen Kopien. Nachrichten des Trägers erreichen die übrigen Kopien nicht, und Nachrichten an die Kopie des Trägers kommen nie an. Unter [Netzwerk](/wasm/networking/#batching-and-flushing) steht, wie die ID verwendet wird.

Jede Seite der [Typreferenz](/wasm/api/types/) kennzeichnet, welche Member auf Avataren funktionieren. Teste Avatarskripte im aktuellen Client, bevor du dich darauf verlässt. Der Rest dieser Seite und die Beispiele beschreiben den vorgesehenen Einsatz, sobald Avatare einen Skriptkontext erhalten.

## Wofür Avatarskripte gedacht sind

Die folgenden Möglichkeiten sind für Avatare vorgesehen. Im aktuellen Spielbuild lösen die Zugriffe auf die Hierarchie eine Ausnahme aus, und `WasmUtils.GetOwnerContext()` liefert auf jedem Client `None`.

Ein Avatarskript liest und verändert seine eigene Hierarchie. Dazu gehören `transform`, untergeordnete `GameObject`s und deren Komponenten. Es reagiert auf Unity-Lebenszyklusereignisse (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) sowie auf Trigger- und Kollisionsereignisse an den eigenen Collidern. Es kann auch CVR-Spielereignisse verarbeiten, darunter `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (wird beim Wechsel des Instanzbesitzers ausgelöst, wobei `Networking.GetInstanceOwner()` im aktuellen Spielbuild keinen echten Spieler liefert) und `OnInputReady`.

Das Skript erkennt den Träger über `WasmUtils.GetOwnerContext()`. Der Aufruf soll `Self` auf dem Client des Trägers und `Other` auf allen übrigen Clients liefern. Das Skript sendet und empfängt Netzwerknachrichten über `WasmScripting.Networking`. Im aktuellen Spielbuild kann die Kopie des Trägers darüber keine Nachrichten mit den übrigen Kopien austauschen. Das Skript liest Eingaben über `CVR.CVRInput`. Die Werte stammen immer vom lokalen Spieler, und Schreibzugriffe über `CVRInput.Set*` greifen nur in Welt-VMs.

## Grenzen von Avatarskripten

`FileStorage`, `WorldPermissions`, `WorldSettings` und `World` haben auf Avataren keine Bindungen. Aufrufe bleiben daher ohne Meldung und ohne Wirkung. Auch die Unity-Typen, die Welten vorbehalten sind, fehlen (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`).

Ein Avatarskript kann keine Objekte außerhalb des eigenen Wurzelobjekts ändern, weil die Prüfung des Geltungsbereichs fehlschlägt. Es empfängt auch nie `OnWorldPermissionsChanged`, denn das Ereignis wird nur in Welt-VMs ausgelöst.

## Mit den Einschränkungen arbeiten

Im aktuellen Spielbuild liefert `WasmUtils.GetOwnerContext()` auf einem Avatar `None`. Eine Prüfung mit `== Self` schlägt also immer fehl. Um den Träger zu erkennen, vergleiche `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject`. Führe den Vergleich einmal in `Start` aus und speichere das Ergebnis.

Verwende für sichtbare Änderungen und alles, was du über das Netzwerk synchronisieren willst, ein Prop. Wenn du es mit `CVR Attachment` am Avatar befestigst, kann es `SetActive` für seine eigenen Kindobjekte aufrufen und den Zustand zwischen Clients synchronisieren. Einfache Toggles richtest du ohne Skript in den Advanced Settings des Avatars ein.

Code für sichtbare Änderungen läuft auf jedem Client. Code, der nur einmal laufen soll, gehört auf den Client des Trägers. Nutze deshalb die Prüfung oben für rechenintensiven Code oder Logik, die den maßgeblichen Zustand ändert. Prüfe auch bei Eingaben, ob der lokale Spieler den Avatar trägt. `CVRInput` liefert auf jedem Client die Eingaben des jeweiligen lokalen Spielers.

Verbinde die UI über persistente UnityEvent-Aufrufe mit Methoden, die als `public` und `[ExternallyVisible]` deklariert sind. Setze `[WasmSerialized]` auf private Felder, deren Werte du im Inspector festlegst, etwa einen Toggle-Zustand oder den Index eines Zubehörteils.

## Häufige Fehler

Ein Avatarskript kann den Zustand der Welt nicht ändern, weil die Prüfungen des Geltungsbereichs fehlschlagen. Aus demselben Grund kannst du auch dann keine Transforms fremder Inhalte ändern, wenn du Referenzen darauf hast. Selbst für Lesezugriffe muss die jeweilige Bindung den Geltungsbereich erlauben.

Für Avatare gibt es keine API zur dauerhaften Speicherung. Der Zustand bleibt nur erhalten, solange der Avatar geladen ist. `OnApplicationQuit`, `OnGUI` und `OnApplicationFocus` werden ebenfalls nicht ausgelöst. Unter [Ereignisse](/wasm/events/) findest du die Ereignisse, auf die du in einem Avatar reagieren kannst.

## Beispiel auf dieser Seite

Unter [Avatar: Zubehör umschalten](/wasm/examples/avatar/accessory-toggle/) siehst du, wie du Zubehör im aktuellen Spielbuild umschaltest. Das geht ohne Skript über einen Toggle in den Advanced Settings oder mit einem Prop am Avatar, dessen Skript die Auswahl für alle synchronisiert.

## Siehe auch

Unter [Berechtigungen](/wasm/permissions/) findest du das Zugriffsmodell. [Netzwerk](/wasm/networking/) beschreibt, wie du andere Clients erreichst. Unter [CVR-Eingabe](/wasm/api/cvr-input/) stehen die Regeln zum Lesen und Schreiben von Eingaben.
