---
title: "Ereignisse"
description: "Funktionen, die ChilloutVR in Lua-Skripten aufruft: Unity-Ereignisse und Spielereignisse, ihre Ausführungszeitpunkte, Zeitlimits und das Verhalten bei Fehlern."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Zur Verarbeitung eines Ereignisses wird eine globale Funktion mit dem Namen des Ereignisses definiert, die das Spiel beim Auftreten des Ereignisses aufruft. Es gibt zwei Gruppen: Unity-Ereignisse wie `Start`, `Update` und die Kollisions- und Trigger-Callbacks stammen von der Komponente `CVR Lua ClientBehaviour` selbst. Die Spielereignisse betreffen Spieler, Avatare, Props, die Verbindung zur Instanz und den Wechsel des VR-Modus.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Erkennung der Ereignisfunktionen [#how-the-game-finds-your-functions]

Das Spiel ermittelt die globalen Funktionen des Skripts einmalig, unmittelbar nachdem der Code auf oberster Ebene ausgeführt wurde. Nur die zu diesem Zeitpunkt bereits vorhandenen Ereignisfunktionen werden später aufgerufen. Sie müssen daher auf oberster Ebene der Datei definiert werden. Eine Ereignisfunktion, die erst nach Abschluss dieser Ausführung definiert wird, etwa innerhalb von `Start`, wird nie aufgerufen. Ereignisfunktionen müssen global sein. Eine Deklaration wie `local function Update()` wird nicht als Ereignisfunktion aufgerufen.

Die meisten Ereignisse werden nur ausgeführt, solange die Komponente aktiv und aktiviert ist. Für `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` und `OnApplicationQuit` gelten dagegen die üblichen Regeln von Unity. Ist das GameObject anfänglich inaktiv, wird das Skript einschließlich des Codes auf oberster Ebene erst bei der ersten Aktivierung des Objekts ausgeführt.

Viele Unity-Ereignisse übergeben Unity-Objekte, etwa den `Collider` in `OnTriggerEnter` oder die `Collision` in `OnCollisionEnter`. Damit die Funktion diese Objekte empfangen kann, muss das Modul mit den entsprechenden Typen geladen werden, üblicherweise mit `UnityEngine = require("UnityEngine")` am Anfang des Skripts.

Ab der Ausführung von `Start` empfängt die Komponente auch Spielereignisse. Spieler, die sich zu diesem Zeitpunkt bereits in der Instanz befinden, lösen kein `OnPlayerJoined` aus. Für eine vollständige Spielerliste lässt sich daher die Eigenschaft `PlayerAPI.RemotePlayers` in `Start` auslesen.

Andere Skripte können Ereignisfunktionen nicht über `CallGlobalFunction` aufrufen. Ein solcher Versuch beendet das Zielskript mit einem Fehler, wie unter [Lua Behaviour](./lua-behaviour#methods) beschrieben.

Auch ein CVR Interactable in einer Welt oder einem Prop kann Skriptfunktionen aufrufen. Dazu wird eine Aktion vom Typ Lua Function Call hinzugefügt, das GameObject mit der Komponente `CVR Lua ClientBehaviour` in das Feld Lua Behaviour gezogen und der Funktionsname in Global Function Name eingetragen. Das Spiel ruft die globale Funktion ohne Argumente auf. Dabei gilt dasselbe Zeitlimit von einer Sekunde wie bei einem Ereignis. Ist keine Funktion mit dem angegebenen Namen definiert, bleibt die Aktion ohne Wirkung. Ist der Name einer definierten Ereignisfunktion angegeben, wird das Skript mit der Fehlermeldung `... is a Game Event function, and can't be manually called!` beendet. Unter [CVR Interactable](/cck/components/cvr-interactable) sind die Trigger aufgeführt, die diese Aktion auslösen können.

## Startreihenfolge [#startup-order]

1. Der Code auf oberster Ebene des Skripts wird unmittelbar vor dem ersten empfangenen Ereignis ausgeführt, normalerweise vor `Awake` bei der Aktivierung des Objekts. Hier die `require`-Aufrufe, Konstanten und Funktionsdefinitionen unterbringen.
2. Zuerst wird `Awake` ausgeführt, danach `OnEnable` und anschließend `Start`.
3. Solange die Komponente aktiviert ist, werden `Update`, `LateUpdate` und `FixedUpdate` in jedem Frame bzw. Physik-Tick ausgeführt. Die übrigen Ereignisse werden bei ihrem Auftreten verarbeitet.
4. `OnDisable` und `OnDestroy` werden bei der Deaktivierung des Objekts bzw. beim Entladen des Inhalts ausgeführt.

## Zeitlimits [#time-limits]

| Code | Zeitlimit |
| --- | --- |
| Code auf oberster Ebene des Skripts | 5 Sekunden |
| Einzelner Ereignisaufruf, etwa ein `Update` | 1 Sekunde |
| Jeder Aufruf von `CallGlobalFunction` | 1 Sekunde |

Bei Überschreitung des Zeitlimits wird die Ausführung mit dem Fehler `Method <name> took too long to execute.` abgebrochen (für Code auf oberster Ebene lautet der Name `RunScript`). Es gelten die Regeln im folgenden Abschnitt. Bei üblichen Skripten ist das Zeitlimit großzügig bemessen. Erreicht wird es nur durch eine Endlosschleife oder sehr aufwendige Berechnungen innerhalb eines Frames. Umfangreiche Aufgaben sollten auf mehrere Frames verteilt werden.

## Fehlerverhalten [#when-something-goes-wrong]

Ein Lua-Fehler innerhalb einer Ereignisfunktion beendet das Skript dauerhaft. Dazu zählen ein verweigerter Aufruf, der Aufruf eines `nil`-Werts, `error(...)`, ein fehlgeschlagenes `assert` und eine Zeitüberschreitung. Das Spiel protokolliert `Script Runtime Exception (Deferred): `, gefolgt von der Meldung und der Zeilennummer, deaktiviert die Komponente und führt keine weiteren Aufrufe im Skript aus. Da `pcall` und `xpcall` fehlen, lassen sich Fehler im Skript nicht abfangen. Das Skript bleibt beendet, bis der Inhalt erneut geladen wird. Dazu lässt sich das Prop erneut spawnen, der Avatar neu laden oder die Welt erneut betreten.

Ein Fehler im Code auf oberster Ebene wird als `Script Runtime Exception: ...` protokolliert. Lässt sich der Code syntaktisch nicht auswerten, erscheint `Syntax Error: ...`. Nach einem Syntaxfehler wird kein Teil des Skripts ausgeführt. Bei einem Laufzeitfehler bricht die Ausführung des Codes auf oberster Ebene an der betreffenden Zeile ab. Oberhalb dieser Zeile definierte Funktionen werden weiterhin bei Ereignissen aufgerufen, unterhalb davon liegende Definitionen fehlen.

Spieler sehen beim Beenden des Skripts keine Meldung. Der Fehler erscheint in `Player.log` in einer mit `[Lua]` beginnenden Zeile und in der Lua-Konsole im Main Menu des Spiels. Beide Stellen eignen sich zur Fehlersuche, wenn ein Skript ohne erkennbare Wirkung bleibt.

## Spielereignisse [#game]

### Spielerereignisse [#player-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (Argumente: [Spieler](player-api#player)) | Beim Beitritt eines anderen Spielers zur Instanz. |
| `OnPlayerLeft(remotePlayer)` (Argumente: [Spieler](player-api#player)) | Beim Verlassen der Instanz durch einen anderen Spieler. |

### Avatar-Ereignisse [#avatar-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Laden des Avatars des lokalen Spielers. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Entfernen des Avatars des lokalen Spielers. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Laden des Avatars eines anderen Spielers. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Entfernen des Avatars eines anderen Spielers. |

Diese vier Ereignisse werden ausschließlich für die eigentlichen Avatare ausgelöst. Ein [Lookalike](/avatars/lookalikes) oder eine Ersatzfigur, die einen Spieler während des Ladens oder bei einem blockierten bzw. nicht erfolgreich geladenen Avatar darstellt, löst sie nie aus. Wird ein Avatar auf einem Client nie geladen, erhält dieser folglich auch kein Ereignis über das Laden. Vor 2026.6.0 löste auch der Platzhalter für blockierte oder nicht erfolgreich geladene Avatare diese Ereignisse aus. Ist der Avatar eines anderen Spielers aufgrund der Entfernung oder der eingestellten Höchstzahl sichtbarer Avatare ausgeblendet, gilt er zunächst weiterhin als geladen. Nach 60 Sekunden ununterbrochener Ausblendung (Standardwert) entlädt ihn das Spiel und löst `OnRemotePlayerAvatarClear` aus. Sobald der Avatar wieder angezeigt und geladen wird, folgt erneut `OnRemotePlayerAvatarLoaded`.

Wartet der Avatar eines anderen Spielers auf die erste Pose und die Avatar-Einstellungen des Avatarträgers, bleibt er währenddessen inaktiv. Erst nach Abschluss dieser Wartezeit wird `OnRemotePlayerAvatarLoaded` ausgelöst. Geht währenddessen ein vollständiger Satz synchronisierter Parameter ein, prüft das Spiel vor dem Ereignis, ob er zum Synchronisierungslayout des Avatars passt, und übernimmt die Parameter nur bei Übereinstimmung. Das Ereignis gibt daher keinen Aufschluss darüber, ob die Parameter synchronisiert wurden.

### Instanzereignisse [#instances-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnInstanceConnected()` | Beim Verbindungsaufbau zu einer Online-Instanz. |
| `OnInstanceDisconnected()` | Beim Trennen der Verbindung zu einer Online-Instanz. |
| `OnInstanceConnectionLost()` | Bei einem Verbindungsabbruch zu einer Online-Instanz. |
| `OnInstanceConnectionRecovered()` | Bei Wiederherstellung der Verbindung zur Instanz. |

### Spawnable-Ereignisse [#spawnable-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (Argumente: [Spawnable](spawnable-api#spawnable), [Spieler](player-api#player)) | Beim Spawnen eines Props. |
| `OnSpawnableDestroyed(spawnable, spawner)` (Argumente: [Spawnable](spawnable-api#spawnable), [Spieler](player-api#player)) | Beim Löschen eines Props. |

### Ereignisse beim Wechsel des VR-Modus [#vr-mode-switch-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Im Frame vor Beginn des Wechsels zwischen Desktop- und VR-Modus. Der Wechsel kann noch fehlschlagen. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Im Frame nach einem erfolgreichen Wechsel. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Im Frame nach einem fehlgeschlagenen Wechsel. |

## Unity-Ereignisse [#unity]

Diese Nachrichten von Unitys `MonoBehaviour` werden unter denselben Namen an das Skript weitergeleitet.

### Allgemeine Ereignisse [#general-events]

| Ereignis | Beschreibung |
| --- | --- |
| `Awake()` | Einmal beim Laden der Skriptinstanz. |
| `Start()` | Einmal vor dem ersten `Update`. |
| `Update()` | In jedem Frame. |
| `FixedUpdate()` | Bei jedem Physik-Tick. |
| `LateUpdate()` | In jedem Frame nach allen `Update`-Aufrufen. |
| `OnEnable()` | Sobald die Komponente aktiviert und aktiv ist. |
| `OnDisable()` | Bei der Deaktivierung der Komponente. |
| `OnDestroy()` | Bei der Zerstörung der Komponente, etwa beim Entladen des Inhalts. |

:::note
ChilloutVR bestimmt die Physikrate im VR-Modus anhand der Bildwiederholrate des Headsets und im Desktop-Modus anhand der Zielbildrate. Sie liegt zwischen 30 und 144 Hz und wird bei längeren Frame-Zeiten gesenkt. Da `FixedUpdate` folglich bei verschiedenen Spielern unterschiedlich häufig ausgeführt wird, sollten Berechnungen mit `UnityEngine.Time.fixedDeltaTime` multipliziert werden, statt eine konstante Schrittdauer vorauszusetzen.
:::

### Ereignisse mit besonderer Ausführungsreihenfolge [#special-execution-order-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnPostFixedUpdate()` | Entspricht `FixedUpdate()`, wird aber erst nach allen anderen Aufrufen von `FixedUpdate()` im Frame ausgeführt. |
| `OnPostUpdate()` | Entspricht `Update()`, wird aber erst nach allen anderen Aufrufen von `Update()` im Frame ausgeführt. |
| `OnPostLateUpdate()` | Entspricht `LateUpdate()`, wird aber erst nach allen anderen Aufrufen von `LateUpdate()` im Frame ausgeführt. |

### Kollisionsereignisse [#collision-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnCollisionEnter(collision)` | Sobald dieser Collider oder Rigidbody mit einem anderen in Kontakt kommt. |
| `OnCollisionStay(collision)` | Bei jedem Physik-Tick, solange der Kontakt besteht. |
| `OnCollisionExit(collision)` | Sobald der Kontakt endet. |
| `OnCollisionEnter2D(collision)` | Die 2D-Variante von `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | Die 2D-Variante von `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | Die 2D-Variante von `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | Im aktuellen Spiel-Build nicht in Lua nutzbar. Da das Spiel die Kollisionsdaten nicht an Lua übergeben kann, beendet eine Definition dieser Funktion das Skript, sobald ein `CharacterController` an diesem Objekt erstmals auf einen Collider trifft. |

### Trigger-Ereignisse [#trigger-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnTriggerEnter(other)` | Beim Eintritt eines Colliders in diesen Triggerbereich. |
| `OnTriggerStay(other)` | Bei jedem Physik-Tick für jeden Collider innerhalb des Triggerbereichs. |
| `OnTriggerExit(other)` | Beim Verlassen dieses Triggerbereichs durch einen Collider. |
| `OnTriggerEnter2D(collision)` | Die 2D-Variante von `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | Die 2D-Variante von `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | Die 2D-Variante von `OnTriggerExit`. |

### Mausereignisse [#mouse-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnMouseDown()` | Beim Drücken der Maustaste über dem Collider. |
| `OnMouseDrag()` | Solange die Maustaste nach dem Drücken über dem Collider gehalten wird. |
| `OnMouseEnter()` | Sobald der Mauszeiger auf den Collider bewegt wird. |
| `OnMouseExit()` | Sobald der Mauszeiger den Collider verlässt. |
| `OnMouseOver()` | In jedem Frame, in dem sich der Mauszeiger über dem Collider befindet. |
| `OnMouseUp()` | Beim Loslassen der Maustaste. |
| `OnMouseUpAsButton()` | Beim Loslassen der Maustaste über demselben Collider wie beim Drücken. |

### Anwendungsereignisse [#application-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnApplicationQuit()` | Vor dem Beenden des Spiels. |
| `OnApplicationPause(pause)` | Wenn das Spiel pausiert oder fortgesetzt wird. |
| `OnApplicationFocus(focus)` | Wenn das Spielfenster den Fokus erhält oder verliert. |

### Animator-Ereignisse [#animator-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnAnimatorMove()` | Bei einer Bewegung durch den `Animator`. |
| `OnAnimatorIK(layerIndex)` | Wenn der `Animator` die inverse Kinematik (IK) einrichtet. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Beim Eintritt in einen Animator-Zustand mit dem CCK-Behaviour `StateMachineCallbackSender`, das auf dieses Skript verweist. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Beim Verlassen dieses Zustands. |

`StateMachineCallbackSender` ermittelt das empfangende Skript anhand eines Pfads relativ zum Animator. Auf Avataren anderer Spieler und auf Props, die andere Spieler gespawnt haben, wird der Callback nur bei deaktivierter Option `localOnly` weitergeleitet.

### Partikelereignisse [#particle-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnParticleCollision(other)` | Beim Auftreffen eines Partikels auf einen Collider. |
| `OnParticleSystemStopped()` | Sobald die Lebensdauer aller Partikel des Systems abgelaufen ist und keine neuen mehr erzeugt werden. |
| `OnParticleTrigger()` | Wenn Partikel die Bedingungen des Trigger-Moduls erfüllen. |
| `OnParticleUpdateJobScheduled()` | Sobald der Update-Job des Partikelsystems zur Ausführung eingeplant wurde. |

### Transform-Ereignisse [#transform-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnTransformParentChanged()` | Bei einer Änderung des direkt oder indirekt übergeordneten Transforms. |
| `OnTransformChildrenChanged()` | Bei einer Änderung der Liste der untergeordneten Transforms. |
| `OnBeforeTransformParentChanged()` | Vor einer Änderung des übergeordneten Transforms. |

### Rendering-Ereignisse [#rendering-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnBecameVisible()` | Sobald der Renderer für mindestens eine Kamera sichtbar wird. |
| `OnBecameInvisible()` | Sobald der Renderer für keine Kamera mehr sichtbar ist. |
| `OnWillRenderObject()` | Für jede Kamera, die das Objekt rendert. |
| `OnRenderObject()` | Nachdem eine Kamera die Szene gerendert hat. |
| `OnPreCull()` | Bevor eine Kamera das Culling der Szene durchführt. |
| `OnPreRender()` | Bevor eine Kamera die Szene rendert. |
| `OnPostRender()` | Nachdem eine Kamera den Render-Vorgang abgeschlossen hat. |
| `OnRenderImage(source, destination)` | Nach Abschluss des Render-Vorgangs einer Kamera, mit deren Quell- und Ziel-Render-Textur. |
| `OnDrawRuntimeGizmos()` | Beim Zeichnen der Laufzeit-Gizmos durch das Spiel. Zeichenaufrufe von [DebugAPI](./debug-api) funktionieren nur innerhalb dieses Callbacks. |

### Canvas-Ereignisse [#canvas-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnCanvasGroupChanged()` | Bei einer Änderung der `CanvasGroup`. |
| `OnRectTransformRemoved()` | Beim Entfernen des `RectTransform`. |
| `OnRectTransformDimensionsChange()` | Bei einer Änderung der Abmessungen des `RectTransform`. |

### Gelenkereignisse [#joint-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnJointBreak(breakForce)` | Wenn ein Gelenk am selben GameObject bricht. |
| `OnJointBreak2D(joint)` | Wenn ein `Joint2D` am selben GameObject bricht. |
