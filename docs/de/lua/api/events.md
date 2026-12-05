---
title: "Ereignisse"
description: "Rückrufe in Lua für Ereignisse von Unity MonoBehaviour und für Spielereignisse von CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Wenn du auf ein Ereignis reagieren willst, definiere eine globale Funktion mit dem Namen des Ereignisses. Das Spiel ruft sie dann auf. Spielereignisse betreffen Spieler, Avatare, die Verbindung zur Instanz, Props und den Wechsel des VR-Modus. Die Komponente `CVRLuaClientBehaviour` leitet Unity-Ereignisse weiter, solange sie aktiv und aktiviert ist.

Ereignisfunktionen müssen global sein. Andere Skripte können sie über `CallGlobalFunction` nicht aufrufen.

## Spiel

### Spielerereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumente: [Spieler](player-api#player)) | Wird aufgerufen, wenn ein anderer Spieler der Instanz beitritt. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumente: [Spieler](player-api#player)) | Wird aufgerufen, wenn ein anderer Spieler die Instanz verlässt. |

### Avatar-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Wird aufgerufen, wenn der Avatar des lokalen Spielers geladen wird. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Wird aufgerufen, wenn der Avatar des lokalen Spielers entfernt wird. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Wird aufgerufen, wenn der Avatar eines anderen Spielers geladen wird. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumente: [Avatar](avatar-api#avatar), [Spieler](player-api#player)) | Wird aufgerufen, wenn der Avatar eines anderen Spielers entfernt wird. |

:::note[Coming in public-nightly]
Seit Build 27128313 (2026-12-03) bleibt ein Avatar eines anderen Spielers inaktiv, wenn das Spiel noch auf die erste Pose und die Avatar-Einstellungen des Trägers wartet. `OnRemotePlayerAvatarLoaded` wird erst ausgelöst, wenn diese Wartephase vorbei ist. Geht währenddessen ein vollständiger Satz synchronisierter Parameter ein, prüft das Spiel vor dem Ereignis, ob er zum Layout des Avatars passt. Es übernimmt die Parameter nur bei Übereinstimmung. Das Ereignis allein sagt dir daher nichts über die Synchronisierung der Parameter.
:::

### Instanzereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnInstanceConnected()` | Wird aufgerufen, wenn du dich mit einer Online-Instanz verbindest. |
| `OnInstanceDisconnected()` | Wird aufgerufen, wenn du die Verbindung zu einer Online-Instanz trennst. |
| `OnInstanceConnectionLost()` | Wird aufgerufen, wenn du die Verbindung zu einer Online-Instanz verlierst. |
| `OnInstanceConnectionRecovered()` | Wird aufgerufen, wenn die Verbindung zur Instanz wiederhergestellt ist. |

### Spawnable-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumente: [Spawnable](spawnable-api#spawnable), [Spieler](player-api#player)) | Wird aufgerufen, wenn ein Spawnable gespawnt wird. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumente: [Spawnable](spawnable-api#spawnable), [Spieler](player-api#player)) | Wird aufgerufen, wenn ein Spawnable gelöscht wird. |

### Ereignisse beim Wechsel des VR-Modus

| Ereignis | Beschreibung |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Wird im Frame vor dem Initialisieren der XR-Loader aufgerufen. Der Wechsel kann noch fehlschlagen. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Wird im Frame nach dem Initialisieren der XR-Loader aufgerufen und zeigt an, dass der Wechsel erfolgreich war. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Wird im Frame nach einem fehlgeschlagenen Wechsel aufgerufen. |

## Unity

Unity leitet die meisten MonoBehaviour-Ereignisse an dein Lua-Skript weiter. Definiere Funktionen mit den folgenden Namen, um auf sie zu reagieren.

### Allgemeine Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `Awake()` | Wird aufgerufen, wenn eine aktivierte Skriptinstanz geladen wird. |
| `Start()` | Wird im Frame aufgerufen, in dem das Skript aktiviert wird, noch vor dem ersten Aufruf einer `Update`-Methode. |
| `Update()` | Wird in jedem Frame aufgerufen, solange das Skript aktiviert ist. |
| `FixedUpdate()` | Wird für Physikberechnungen aufgerufen. |
| `LateUpdate()` | Wird in jedem Frame aufgerufen, solange das Skript aktiviert ist. |
| `OnEnable()` | Wird aufgerufen, sobald das Objekt aktiviert und aktiv ist. |
| `OnDisable()` | Wird aufgerufen, wenn das Skript deaktiviert wird. |
| `OnDestroy()` | Wird aufgerufen, wenn das Skript zerstört wird. |

:::note
ChilloutVR setzt `UnityEngine.Time.fixedDeltaTime` anhand der angestrebten Bildwiederholrate. Bei OpenXR ist das die Bildwiederholrate des Headsets, sonst die Ziel-Framerate. Das Spiel begrenzt die Rate auf 30 bis 144 Hz. Wie oft es die Physik aktualisiert, hängt daher von der Konfiguration des Spielers ab.
:::

### Ereignisse mit besonderer Ausführungsreihenfolge

| Ereignis | Beschreibung |
| --- | --- |
| `OnPostFixedUpdate()` | Entspricht `FixedUpdate()`, läuft aber erst nach allen anderen Unity-Ereignissen vom Typ `FixedUpdate()`. |
| `OnPostUpdate()` | Entspricht `Update()`, läuft aber erst nach allen anderen Unity-Ereignissen vom Typ `Update()`. |
| `OnPostLateUpdate()` | Entspricht `LateUpdate()`, läuft aber erst nach allen anderen Unity-Ereignissen vom Typ `LateUpdate()`. |

### Kollisionsereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnCollisionEnter(collision)` | Wird aufgerufen, wenn dieser Collider oder Rigidbody erstmals einen anderen Rigidbody oder Collider berührt. |
| `OnCollisionStay(collision)` | Wird einmal pro Frame für jeden Collider oder Rigidbody aufgerufen, der einen anderen Collider oder Rigidbody berührt. |
| `OnCollisionExit(collision)` | Wird aufgerufen, wenn dieser Collider oder Rigidbody den Kontakt zu einem anderen Rigidbody oder Collider verliert. |
| `OnCollisionEnter2D(collision)` | Wird aufgerufen, wenn ein anderer Collider den Collider dieses Objekts berührt (nur 2D-Physik). |
| `OnCollisionStay2D(collision)` | Wird in jedem Frame aufgerufen, in dem ein Collider an einem anderen Objekt den Collider dieses Objekts berührt (nur 2D-Physik). |
| `OnCollisionExit2D(collision)` | Wird aufgerufen, wenn ein Collider an einem anderen Objekt den Kontakt zum Collider dieses Objekts verliert (nur 2D-Physik). |
| `OnControllerColliderHit(hit)` | Wird aufgerufen, wenn ein `CharacterController` an diesem Objekt bei der Bewegung auf einen Collider trifft. |

### Trigger-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnTriggerEnter(other)` | Wird aufgerufen, wenn ein GameObject mit einem anderen GameObject kollidiert. |
| `OnTriggerStay(other)` | Wird pro Physik-Update einmal für jeden anderen Collider aufgerufen, der den Trigger berührt. |
| `OnTriggerExit(other)` | Wird aufgerufen, wenn der andere Collider den Trigger nicht mehr berührt. |
| `OnTriggerEnter2D(collision)` | Wird aufgerufen, wenn ein anderes Objekt den Trigger-Collider an diesem Objekt betritt (nur 2D-Physik). |
| `OnTriggerStay2D(collision)` | Wird in jedem Frame aufgerufen, in dem sich ein anderes Objekt im Trigger-Collider an diesem Objekt befindet (nur 2D-Physik). |
| `OnTriggerExit2D(collision)` | Wird aufgerufen, wenn ein anderes Objekt den Trigger-Collider an diesem Objekt verlässt (nur 2D-Physik). |

### Mausereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnMouseDown()` | Wird aufgerufen, wenn du die Maustaste drückst, während der Mauszeiger über dem Collider steht. |
| `OnMouseDrag()` | Wird aufgerufen, wenn du auf einen Collider geklickt hast und die Maustaste weiterhin gedrückt hältst. |
| `OnMouseEnter()` | Wird aufgerufen, wenn sich der Mauszeiger auf den Collider bewegt. |
| `OnMouseExit()` | Wird aufgerufen, wenn der Mauszeiger den Collider verlässt. |
| `OnMouseOver()` | Wird in jedem Frame aufgerufen, solange sich der Mauszeiger über dem Collider befindet. |
| `OnMouseUp()` | Wird aufgerufen, wenn du die Maustaste loslässt. |
| `OnMouseUpAsButton()` | Wird aufgerufen, wenn sich der Mauszeiger beim Loslassen über demselben Collider befindet wie beim Drücken der Maustaste. |

### Anwendungsereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnApplicationQuit()` | Wird aufgerufen, bevor sich die Anwendung beendet. |
| `OnApplicationPause(pause)` | Wird aufgerufen, wenn die Anwendung beim Verlust des Fokus pausiert oder beim erneuten Fokussieren weiterläuft. |
| `OnApplicationFocus(focus)` | Wird aufgerufen, wenn das Spielfenster den Fokus erhält oder verliert. |

### Animator-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnAnimatorMove()` | Wird bei einer Bewegung durch den `Animator` aufgerufen. |
| `OnAnimatorIK(layerIndex)` | Wird zum Einrichten der inversen Kinematik (IK) für die Animation aufgerufen. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Wird aufgerufen, wenn der Animator in einen Zustand mit dem CCK-Behaviour `StateMachineCallbackSender` wechselt und der Sender auf dieses Skript verweist. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Wird aufgerufen, wenn der Animator diesen Zustand verlässt. |

`StateMachineCallbackSender` findet das empfangende Skript anhand eines Pfads relativ zum Animator. Bei Avataren anderer Spieler und bei Props, die jemand anderes gespawnt hat, leitet er den Rückruf nur weiter, wenn seine Option `localOnly` deaktiviert ist.

### Partikelereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnParticleCollision(other)` | Wird aufgerufen, wenn ein Partikel auf einen Collider trifft. |
| `OnParticleSystemStopped()` | Wird aufgerufen, wenn alle Partikel im System verschwunden sind und keine neuen mehr entstehen. |
| `OnParticleTrigger()` | Wird aufgerufen, wenn Partikel in einem Particle System die Bedingungen im Trigger-Modul erfüllen. |
| `OnParticleUpdateJobScheduled()` | Wird aufgerufen, sobald der eingebaute Update-Job der Komponente Particle System eingeplant ist. |

### Transform-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnTransformParentChanged()` | Wird aufgerufen, wenn sich ein direktes oder weiter oben liegendes übergeordnetes Objekt des Transforms ändert. |
| `OnTransformChildrenChanged()` | Wird aufgerufen, wenn sich die Liste der direkt untergeordneten Objekte des Transforms ändert. |
| `OnBeforeTransformParentChanged()` | Wird aufgerufen, bevor sich das übergeordnete Objekt des Transforms ändert. |

### Rendering-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnBecameVisible()` | Wird aufgerufen, sobald der Renderer für mindestens eine Kamera sichtbar wird. |
| `OnBecameInvisible()` | Wird aufgerufen, sobald der Renderer für keine Kamera mehr sichtbar ist. |
| `OnWillRenderObject()` | Wird für jede Kamera aufgerufen, für die das Objekt sichtbar ist, sofern es kein UI-Element ist. |
| `OnRenderObject()` | Wird aufgerufen, nachdem die Kamera die Szene gerendert hat. |
| `OnPreCull()` | Wird aufgerufen, bevor eine Kamera beim Culling die Objekte für das Rendering auswählt. |
| `OnPreRender()` | Wird aufgerufen, bevor eine Kamera die Szene rendert. |
| `OnPostRender()` | Wird aufgerufen, nachdem eine Kamera die Szene fertig gerendert hat. |
| `OnRenderImage(source, destination)` | Wird aufgerufen, nachdem eine Kamera mit dem Rendering fertig ist. Hier kannst du ihr fertiges Bild ändern. |
| `OnDrawRuntimeGizmos()` | Wird aufgerufen, wenn das Spiel Laufzeit-Gizmos zeichnet. Zeichenaufrufe von [DebugAPI](./debug-api) funktionieren nur hier. |

### Canvas-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnCanvasGroupChanged()` | Wird aufgerufen, wenn sich die CanvasGroup ändert. |
| `OnRectTransformRemoved()` | Wird aufgerufen, wenn der RectTransform entfernt wird. |
| `OnRectTransformDimensionsChange()` | Wird aufgerufen, wenn sich die Abmessungen des RectTransform ändern. |

### Joint-Ereignisse

| Ereignis | Beschreibung |
| --- | --- |
| `OnJointBreak(breakForce)` | Wird aufgerufen, wenn ein Joint am selben Spielobjekt bricht. |
| `OnJointBreak2D(joint)` | Wird aufgerufen, wenn ein `Joint2D` am selben Spielobjekt bricht. |
