---
title: Beispiele im Avatarkontext
description: "Verfügbare WASM-Aufrufe für Avatare im aktuellen Spiel-Build, Einschränkungen und alternative Ansätze."
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Ein Avatarskript läuft sowohl auf dem Client des Trägers als auch auf jedem anderen Client, der den Avatar lädt. Da Avatar-Module dieselben Bindungen nutzen wie Props, sind `FileStorage`, `WorldPermissions`, `WorldSettings` und `World` dort leere Stubs. Im aktuellen Spiel-Build erhält das Wurzelobjekt eines Avatars zudem überhaupt keinen Skriptkontext, sodass jeder Aufruf mit Zugriffsprüfung eine Ausnahme auslöst. Für die Entwicklung von Avatarskripten gelten die im folgenden Abschnitt beschriebenen Einschränkungen.

## Stand in 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

Im aktuellen Spiel-Build (public-scripting vom 8. Dezember 2026, Build 27217775, stabile Version 2026.4.0 mit Skripting) vergibt `CVRScriptContext` einen Kontext nur an Wurzelobjekte mit `CVRSpawnable` für Props oder `CVRWorld` für Welten. Am Wurzelobjekt eines Avatars (`CVRAvatar`) erhalten sowohl der Objektkontext als auch der Besitzerkontext den Wert `None`. Deshalb löst jede Bindung mit Zugriffsprüfung eine `WasmAccessDeniedException` aus. Der Wert `None` erfüllt keine der Anforderungen an den Besitzerkontext, selbst bei `Any` nicht.

Bei den Unity-APIs sind nur `Debug.Log*`, `Object.ToString` und `Object.GetHashCode` von der Prüfung ausgenommen. Zugriffe auf `transform.position`, `Time.time` und `GetComponent` lösen daher ebenso eine Ausnahme aus wie CVR-Aufrufe mit Zugriffsprüfung, etwa `Player.GetUsername`, `LocalPlayer.Respawn` und `Avatar.SetCollisionExcludeLayers`. Objekte innerhalb des Avatars werden dem Geltungsbereich `Self` nicht zugerechnet, weshalb Schreibzugriffe mit `GameObject.SetActive` selbst auf untergeordnete GameObjects des Avatars abgewiesen werden. Auch `WasmUtils.GetOwnerContext()` liefert stets `None` anstelle von `Self` oder `Other`.

Aufrufe ohne Zugriffsprüfung funktionieren weiterhin. Dazu gehören `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()` und `Avatar.GetWearer()` sowie die übrigen Getter von `Player`, `Avatar`, `AvatarPoint`, `Prop` und `Portal`. Auch `LocalPlayer.PlayerObject`, die Getter von `LocalPlayer.CharacterController` und Lesezugriffe auf `CVRInput` sind verfügbar. Ob der lokale Spieler den Avatar trägt, lässt sich durch einen Vergleich von `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` feststellen, da beide Zugriffe ohne Prüfung auskommen.

Aufrufe von `Networking` lassen sich ausführen, der Nachrichtenaustausch bleibt jedoch eingeschränkt. Die Netzwerk-ID wird aus dem Namen des Wurzelobjekts abgeleitet. Da das Spielerobjekt des Trägers auf seinem Client `_PLAYERLOCAL` heißt und auf allen anderen Clients nach seiner Benutzer-ID benannt ist, hat seine Kopie eine andere Netzwerk-ID als alle übrigen Kopien. Nachrichten des Trägers erreichen daher die übrigen Kopien nicht, und Nachrichten an seine Kopie kommen nicht an. Wie die Netzwerk-ID verwendet wird, steht unter [Netzwerk](/wasm/networking/#batching-and-flushing).

Die Seiten der [Typreferenz](/wasm/api/types/) kennzeichnen die auf Avataren verfügbaren API-Elemente. Bevor ein Avatarskript eingesetzt wird, sollte es im aktuellen Client geprüft werden. Die folgenden Abschnitte und Beispiele beschreiben den vorgesehenen Einsatz für den Zeitpunkt, an dem Avatare einen Skriptkontext erhalten.

## Vorgesehene Funktionen von Avatarskripten [#what-avatar-scripts-are-meant-to-do]

Die folgenden Funktionen sind für Avatarskripte vorgesehen. Im aktuellen Spiel-Build lösen die beschriebenen Zugriffe auf die Hierarchie noch eine Ausnahme aus, und `WasmUtils.GetOwnerContext()` liefert auf jedem Client `None`.

Ein Avatarskript kann die eigene Hierarchie lesen und ändern. Dazu gehören `transform`, die untergeordneten Objekte vom Typ `GameObject` und deren Komponenten. Das Skript reagiert auf Unity-Lebenszyklusereignisse (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) sowie auf Trigger- und Kollisionsereignisse der eigenen Collider. Außerdem kann es Spielereignisse in CVR verarbeiten, darunter `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (beim Wechsel des Instanzbesitzers, wobei `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler liefert) und `OnInputReady`.

Das Skript soll den Avatarträger anhand von `WasmUtils.GetOwnerContext()` erkennen können. Der Aufruf soll auf dem Client des Trägers `Self` und auf allen anderen Clients `Other` liefern. Netzwerknachrichten sendet und empfängt das Skript über `WasmScripting.Networking`, wobei die Kopie auf dem Client des Trägers im aktuellen Spiel-Build keine Nachrichten mit den übrigen Kopien austauschen kann. Das Skript liest über `CVR.CVRInput` stets die Eingaben des jeweiligen lokalen Spielers. Schreibzugriffe über `CVRInput.Set*` wirken sich nur in Welt-VMs aus.

## Grenzen von Avatarskripten [#what-avatar-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` und `World` sind für Avatare nicht gebunden, sodass entsprechende Aufrufe ohne Meldung und ohne Wirkung bleiben. Auch die Welten vorbehaltenen Unity-Typen sind auf Avataren nicht verfügbar (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Für die eine im Prop-Linker gebundene Überladung von `Graphics.DrawMeshInstanced` und für `RenderParams.lightProbeProxyVolume` gilt eine Zugriffsprüfung. Daher lösen Aufrufe in Avatarskripten eine Ausnahme aus, ebenso wie Aufrufe über die Namen aus Unity 2022 (`Rigidbody.velocity`, `PhysicMaterial` und weitere), die jetzt in Props funktionieren.

Die Prüfung des Geltungsbereichs verhindert, dass ein Avatarskript Objekte außerhalb der eigenen Hierarchie ändert. Auch `OnWorldPermissionsChanged` erreicht Avatarskripte nicht, da das Ereignis ausschließlich in Welt-VMs ausgelöst wird.

## Umsetzung unter den aktuellen Einschränkungen [#working-with-these-limits]

Da `WasmUtils.GetOwnerContext()` auf einem Avatar im aktuellen Spiel-Build stets `None` liefert, schlägt die Prüfung mit `== Self` immer fehl. Ob der lokale Spieler den Avatar trägt, lässt sich durch einen Vergleich von `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` feststellen. Der Vergleich wird einmal in `Start` ausgeführt und das Ergebnis zwischengespeichert.

Für sichtbare Änderungen und Zustände, die über das Netzwerk synchronisiert werden sollen, eignet sich ein Prop. Ist es mit der Komponente `CVR Attachment` am Avatar befestigt, kann sein Skript `SetActive` für die untergeordneten GameObjects des Props aufrufen und ihren Zustand zwischen den Clients synchronisieren. Toggles ohne zusätzliche Logik lassen sich direkt in den Advanced Settings des Avatars einrichten.

Code für sichtbare Änderungen läuft auf jedem Client, während Logik, die nur einmal ausgeführt werden soll, auf den Client des Trägers gehört. Rechenintensive Vorgänge und Änderungen am maßgeblichen Zustand sollten deshalb nur ausgeführt werden, wenn die oben beschriebene Prüfung ergibt, dass der lokale Spieler den Avatar trägt. Dasselbe gilt für Eingaben. Da `CVRInput` auf jedem Client die Eingaben des jeweiligen lokalen Spielers liefert, sollte nur der Client des Trägers darauf reagieren.

Die Benutzeroberfläche lässt sich über persistente UnityEvent-Aufrufe an Methoden anbinden, die als `public` deklariert und mit `[ExternallyVisible]` markiert sind. Private Felder erhalten `[WasmSerialized]`, wenn sie einen im Inspector festgelegten Toggle-Zustand, den Index eines Zubehörteils oder einen vergleichbaren Wert speichern.

## Häufige Fehler [#common-mistakes]

Versuche, den Zustand der Welt aus einem Avatarskript zu ändern, scheitern an der Prüfung des Geltungsbereichs. Deshalb bleiben auch Schreibzugriffe auf Transforms fremder Inhalte unzulässig, selbst wenn Referenzen darauf vorliegen. Auch bei Lesezugriffen muss die Maske der jeweiligen Bindung den Geltungsbereich zulassen.

Da für Avatare keine API zur dauerhaften Speicherung verfügbar ist, bleibt der Zustand nur so lange erhalten, wie der Avatar geladen ist. Auch `OnApplicationQuit`, `OnGUI` und `OnApplicationFocus` werden auf Avataren nicht ausgelöst. Die Seite [Ereignisse](/wasm/events/) führt auf, welche Ereignisse Avatarskripte verarbeiten können.

## Beispiel zum Umschalten von Avatar-Zubehör [#included-in-this-book]

Das Beispiel [Umschalten von Avatar-Zubehör](/wasm/examples/avatar/accessory-toggle/) zeigt zwei Möglichkeiten für den aktuellen Spiel-Build. Ein Toggle in den Advanced Settings kommt ohne Skript aus. Bei der zweiten Variante synchronisiert ein am Avatar befestigtes Prop die Auswahl per Skript auf allen Clients.

## Verwandte Themen [#related]

Die Seite [Berechtigungen](/wasm/permissions/) erläutert das Zugriffsmodell. Unter [Netzwerk](/wasm/networking/) ist der Nachrichtenaustausch zwischen Clients beschrieben, unter [CVR-Eingabe](/wasm/api/cvr-input/) der Lese- und Schreibzugriff auf Eingaben.
