---
title: "Ereignisse"
description: "Lua-Callbacks für Ereignisse von Unity MonoBehaviour und für Spielereignisse von ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Ist im Lua-Skript eine globale Funktion mit dem Namen eines Ereignisses definiert, ruft das Spiel sie beim Auftreten dieses Ereignisses auf. Die Spielereignisse betreffen Spieler, Avatare, die Verbindung zur Instanz, Props und den Wechsel des VR-Modus. Unity-Ereignisse leitet die Komponente `CVRLuaClientBehaviour` weiter, sofern sie aktiv und aktiviert ist.

Ereignisfunktionen müssen global definiert sein und lassen sich aus anderen Skripten über `CallGlobalFunction` nicht aufrufen.

## Spielereignisse [#game]

### Spielerereignisse [#player-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumente: [Spieler](player-api#player)) | Beim Beitritt eines anderen Spielers zur Instanz. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumente: [Spieler](player-api#player)) | Beim Verlassen der Instanz durch einen anderen Spieler. |

### Avatar-Ereignisse [#avatar-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Laden des Avatars des lokalen Spielers. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Entfernen des Avatars des lokalen Spielers. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Laden des Avatars eines anderen Spielers. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Beim Entfernen des Avatars eines anderen Spielers. |

:::note[Vorschau in public-nightly]
Seit Build 27128313 (2026-12-03) bleibt der Avatar eines anderen Spielers inaktiv, solange das Spiel auf die erste Pose und die Avatar-Einstellungen des Avatarträgers wartet. Erst nach dieser Wartezeit löst das Spiel `OnRemotePlayerAvatarLoaded` aus. Ist währenddessen ein vollständiger Satz synchronisierter Parameter eingegangen, gleicht das Spiel ihn vor dem Ereignis mit dem Synchronisierungslayout des Avatars ab und wendet die Parameter nur bei Übereinstimmung an. Aus dem Ereignis lässt sich daher nicht ableiten, ob die Parameter synchronisiert wurden.
:::

### Instanzereignisse [#instances-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnInstanceConnected()` | Beim Herstellen einer Verbindung zu einer Online-Instanz. |
| `OnInstanceDisconnected()` | Beim Trennen der Verbindung zu einer Online-Instanz. |
| `OnInstanceConnectionLost()` | Bei einem Verbindungsabbruch zu einer Online-Instanz. |
| `OnInstanceConnectionRecovered()` | Sobald die Verbindung zur Instanz wiederhergestellt ist. |

### Spawnable-Ereignisse [#spawnable-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumente: [Spawnable](spawnable-api#spawnable), [Spieler](player-api#player)) | Beim Spawnen eines Spawnables. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumente: [Spawnable](spawnable-api#spawnable), [Spieler](player-api#player)) | Beim Löschen eines Spawnables. |

### Ereignisse beim Wechsel des VR-Modus [#vr-mode-switch-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Im Frame vor der Initialisierung der XR-Loader. Zu diesem Zeitpunkt kann der Wechsel noch fehlschlagen. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Im Frame nach der Initialisierung der XR-Loader. Das Ereignis signalisiert einen erfolgreichen Wechsel. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Im Frame nach einem fehlgeschlagenen Wechsel. |

## Unity-Ereignisse [#unity]

Die meisten MonoBehaviour-Ereignisse von Unity werden an das Lua-Skript weitergeleitet. Für die Verarbeitung werden Funktionen mit den folgenden Namen definiert.

### Allgemeine Ereignisse [#general-events]

| Ereignis | Beschreibung |
| --- | --- |
| `Awake()` | Beim Laden einer aktivierten Skriptinstanz. |
| `Start()` | Im Frame der Skriptaktivierung, bevor erstmals eine `Update`-Methode aufgerufen wird. |
| `Update()` | In jedem Frame, solange das Skript aktiviert ist. |
| `FixedUpdate()` | Bei Physikberechnungen. |
| `LateUpdate()` | In jedem Frame, solange das Skript aktiviert ist. |
| `OnEnable()` | Sobald das Objekt sowohl aktiviert als auch aktiv ist. |
| `OnDisable()` | Bei der Deaktivierung des Skripts. |
| `OnDestroy()` | Bei der Zerstörung des Skripts. |

:::note
ChilloutVR leitet `UnityEngine.Time.fixedDeltaTime` aus der angestrebten Bildrate ab. Unter OpenXR ist dafür die Bildwiederholrate des Headsets maßgeblich, andernfalls die Zielbildrate. Da das Spiel die Rate auf 30 bis 144 Hz begrenzt, hängt die Frequenz der Physikberechnungen innerhalb dieses Bereichs von der Konfiguration des Spielers ab.
:::

### Ereignisse mit besonderer Ausführungsreihenfolge [#special-execution-order-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnPostFixedUpdate()` | Entspricht `FixedUpdate()`, wird in der Ausführungsreihenfolge jedoch erst nach allen anderen Unity-Ereignissen vom Typ `FixedUpdate()` aufgerufen. |
| `OnPostUpdate()` | Entspricht `Update()`, wird in der Ausführungsreihenfolge jedoch erst nach allen anderen Unity-Ereignissen vom Typ `Update()` aufgerufen. |
| `OnPostLateUpdate()` | Entspricht `LateUpdate()`, wird in der Ausführungsreihenfolge jedoch erst nach allen anderen Unity-Ereignissen vom Typ `LateUpdate()` aufgerufen. |

### Kollisionsereignisse [#collision-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnCollisionEnter(collision)` | Sobald dieser Collider oder Rigidbody mit einem anderen Rigidbody oder Collider in Kontakt kommt. |
| `OnCollisionStay(collision)` | Einmal pro Frame für jeden Collider oder Rigidbody, der einen anderen Collider oder Rigidbody berührt. |
| `OnCollisionExit(collision)` | Sobald der Kontakt dieses Colliders oder Rigidbodys mit einem anderen Rigidbody oder Collider endet. |
| `OnCollisionEnter2D(collision)` | Sobald ein anderer Collider mit dem Collider dieses Objekts in Kontakt kommt (nur 2D-Physik). |
| `OnCollisionStay2D(collision)` | In jedem Frame, in dem der Collider eines anderen Objekts den Collider dieses Objekts berührt (nur 2D-Physik). |
| `OnCollisionExit2D(collision)` | Sobald der Kontakt zwischen dem Collider eines anderen Objekts und dem Collider dieses Objekts endet (nur 2D-Physik). |
| `OnControllerColliderHit(hit)` | Wenn der `CharacterController` dieses Objekts bei der Bewegung auf einen Collider trifft. |

### Trigger-Ereignisse [#trigger-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnTriggerEnter(other)` | Bei einer Kollision zwischen zwei GameObjects. |
| `OnTriggerStay(other)` | Einmal je Physik-Tick für jeden anderen Collider, der den Trigger berührt. |
| `OnTriggerExit(other)` | Sobald der Kontakt des anderen Colliders mit dem Trigger endet. |
| `OnTriggerEnter2D(collision)` | Sobald ein anderes Objekt in den Trigger-Collider dieses Objekts eintritt (nur 2D-Physik). |
| `OnTriggerStay2D(collision)` | In jedem Frame, in dem sich ein anderes Objekt im Trigger-Collider dieses Objekts befindet (nur 2D-Physik). |
| `OnTriggerExit2D(collision)` | Sobald ein anderes Objekt den Trigger-Collider dieses Objekts verlässt (nur 2D-Physik). |

### Mausereignisse [#mouse-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnMouseDown()` | Beim Drücken der Maustaste über dem Collider. |
| `OnMouseDrag()` | Solange die Maustaste nach dem Drücken über einem Collider gehalten wird. |
| `OnMouseEnter()` | Sobald sich der Mauszeiger über den Collider bewegt. |
| `OnMouseExit()` | Sobald sich der Mauszeiger vom Collider wegbewegt. |
| `OnMouseOver()` | In jedem Frame, in dem sich der Mauszeiger über dem Collider befindet. |
| `OnMouseUp()` | Beim Loslassen der Maustaste. |
| `OnMouseUpAsButton()` | Beim Loslassen der Maustaste, sofern sich der Mauszeiger über demselben Collider befindet wie beim Drücken. |

### Anwendungsereignisse [#application-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnApplicationQuit()` | Vor dem Beenden der Anwendung. |
| `OnApplicationPause(pause)` | Wenn die Anwendung nach Verlust des Fokus pausiert oder nach Wiedererlangen des Fokus fortgesetzt wird. |
| `OnApplicationFocus(focus)` | Wenn die Spielanwendung den Fokus erhält oder verliert. |

### Animator-Ereignisse [#animator-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnAnimatorMove()` | Bei einer Bewegung durch den `Animator`. |
| `OnAnimatorIK(layerIndex)` | Beim Einrichten der inversen Kinematik (IK) für die Animation. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Beim Eintritt in einen Animator-Zustand mit dem CCK-Behaviour `StateMachineCallbackSender`, sofern der Sender auf dieses Skript verweist. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Beim Verlassen dieses Animator-Zustands. |

`StateMachineCallbackSender` ermittelt das Zielskript über einen Pfad relativ zum Animator. Auf Avataren anderer Spieler und auf Props, die ein anderer Spieler gespawnt hat, wird der Callback nur weitergeleitet, wenn die Option `localOnly` deaktiviert ist.

### Partikelereignisse [#particle-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnParticleCollision(other)` | Beim Auftreffen eines Partikels auf einen Collider. |
| `OnParticleSystemStopped()` | Sobald im System keine Partikel mehr vorhanden sind und auch keine neuen mehr entstehen. |
| `OnParticleTrigger()` | Wenn Partikel im Particle System die Bedingungen des Trigger-Moduls erfüllen. |
| `OnParticleUpdateJobScheduled()` | Sobald der integrierte Update-Job des Particle System eingeplant wurde. |

### Transform-Ereignisse [#transform-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnTransformParentChanged()` | Bei einer Änderung an einem direkt oder indirekt übergeordneten Transform. |
| `OnTransformChildrenChanged()` | Bei einer Änderung der Liste der direkt untergeordneten Transforms. |
| `OnBeforeTransformParentChanged()` | Bevor sich der direkt übergeordnete Transform ändert. |

### Rendering-Ereignisse [#rendering-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnBecameVisible()` | Sobald der Renderer für mindestens eine Kamera sichtbar ist. |
| `OnBecameInvisible()` | Sobald der Renderer für keine Kamera mehr sichtbar ist. |
| `OnWillRenderObject()` | Für jede Kamera, die das Objekt sieht, sofern es sich um kein Element der Benutzeroberfläche handelt. |
| `OnRenderObject()` | Nach dem Rendern der Szene durch die Kamera. |
| `OnPreCull()` | Bevor eine Kamera per Culling entscheidet, welche Objekte sie rendert. |
| `OnPreRender()` | Bevor eine Kamera die Szene rendert. |
| `OnPostRender()` | Sobald die Kamera das Rendern der Szene abgeschlossen hat. |
| `OnRenderImage(source, destination)` | Nach Abschluss des Renderns durch die Kamera. In diesem Callback lässt sich das fertige Kamerabild ändern. |
| `OnDrawRuntimeGizmos()` | Beim Zeichnen von Laufzeit-Gizmos durch das Spiel. Die Zeichenmethoden von [DebugAPI](./debug-api) lassen sich nur in diesem Callback aufrufen. |

### Canvas-Ereignisse [#canvas-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnCanvasGroupChanged()` | Bei einer Änderung der CanvasGroup. |
| `OnRectTransformRemoved()` | Beim Entfernen des RectTransform. |
| `OnRectTransformDimensionsChange()` | Bei einer Änderung der Abmessungen des RectTransform. |

### Gelenkereignisse [#joint-events]

| Ereignis | Beschreibung |
| --- | --- |
| `OnJointBreak(breakForce)` | Wenn ein Gelenk am selben GameObject bricht. |
| `OnJointBreak2D(joint)` | Wenn ein `Joint2D` am selben GameObject bricht. |
