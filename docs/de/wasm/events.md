---
title: Ereignisse
description: Welche Unity-, Physik-, Rendering- und CVR-Spielereignisse ein WasmBehaviour verarbeiten kann, welche nie ausgelöst werden und wie die Ausführungsreihenfolge funktioniert.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Ein WasmBehaviour empfängt ein Ereignis, wenn es eine Instanzmethode mit dem Namen eines Werts aus dem Enum `UnityEvents` oder `GameEvents` hat. Beim Build werden diese Methoden per Reflection gefunden. Dein Skript empfängt nur Ereignisse, für die du eine Methode definiert hast. Sechs Unity-Ereignisse sind nur als Stubs vorhanden und werden nie ausgelöst. CVR ergänzt eigene Ereignisse nach den Update-Phasen (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`). Sie laufen, sobald alle Unity- und CVR-Skripte mit der jeweiligen Phase fertig sind.

## Wie der Build Ereignismethoden findet

Beim CCK-Build gehen `WasmBuildProcessor.ScanForUnityEvents` und `ScanForGameEvents` die Enums `UnityEvents` und `GameEvents` durch und suchen zu jedem Namen eine gleichnamige Methode.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Der Code stammt aus `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Bei der Suche zählt nur der Name. Im Quellcode ist das als offene Aufgabe vermerkt. Die Suche findet sowohl öffentliche als auch private Methoden. Da sie die Parametertypen nicht prüft, kann eine gleichnamige Methode mit falschen Parametern zur Laufzeit unpassende Argumente bekommen. Verwende genau die unten aufgeführten Signaturen.

Die Bitmaske der gefundenen Ereignisse steht für jedes Behaviour in `WasmBehaviourInfo.definedEvents`. Die vereinigte Bitmaske aus `definedGameEvents` aller Behaviours am Wurzelobjekt des Inhalts steht in `WasmVMAnchor.definedGameEvents`. Beim Einrichten der VM abonniert `WasmVM.InitializeEvents` nur die `WasmGameEvents`-Delegaten aus dieser Zusammenfassung. `WasmRuntimeBehaviour` hängt `BaseEventForwarder`-Komponenten (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) nur für die Unity-Ereignisse an, die das Behaviour implementiert. Ungenutzte Ereignisse verursachen zur Laufzeit keinen Aufwand.

## Ereignisse im Unity-Lebenszyklus

| Ereignis | Signatur | Hinweise |
| --- | --- | --- |
| `Awake` | `void Awake()` | Vor `Start`. |
| `Start` | `void Start()` | Nach dem Wiederherstellen des serialisierten Zustands. |
| `Update` | `void Update()` | In jedem Frame. |
| `LateUpdate` | `void LateUpdate()` | Nach den Animationen. |
| `FixedUpdate` | `void FixedUpdate()` | Physikschritt. In CVR richtet sich `Time.fixedDeltaTime` nach der Bildwiederholrate des Displays (30 bis 144 Hz). Die Rate kann also variieren, die Schrittweite bleibt bei einer gegebenen Rate gleich. |
| `OnEnable` | `void OnEnable()` | Beim Aktivieren des Behaviours. |
| `OnDisable` | `void OnDisable()` | Beim Deaktivieren des Behaviours. |
| `OnDestroy` | `void OnDestroy()` | Vor dem Abbau der Instanz. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Bevor der Zustand festgehalten wird. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Nach dem Wiederherstellen des Zustands. |

### Ereignisse nach den Update-Phasen

| Ereignis | Signatur | Beschreibung |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Läuft, sobald alle `Update`-Aufrufe von Unity und der Szene abgeschlossen sind. |
| `PostLateUpdate` | `void PostLateUpdate()` | Läuft nach allen `LateUpdate`-Aufrufen, einschließlich lokaler Avatar-IK und Netzwerk-IK. Hier kannst du die endgültige Pose eines Spielers am besten abfragen. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Läuft nach allen `FixedUpdate`-Aufrufen. |

Diese Ereignisse stammen von CVR. Damit kann ein WASM-Skript am Ende einer Phase laufen, wenn alle anderen Aufrufe dieser Phase abgeschlossen sind. Bei additiv geladenen Szenen gibt es eine Besonderheit, die unter [Ausführungsreihenfolge](#execution-order) beschrieben ist.

## Physikereignisse

| Ereignis | Signatur | Hinweise |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D-Trigger. `other` ist der Collider, der den Triggerbereich betritt. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | In jedem Frame, solange der Collider im Triggerbereich ist. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D-Variante. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Kontakt zwischen soliden Collidern in 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D-Variante. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character Controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Rendering-Ereignisse

| Ereignis | Signatur |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Mausereignisse

| Ereignis | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Das CCK erkennt diese Namen. Der aktuelle Spielbuild löst die Ereignisse aber bei keinem Inhaltstyp aus, weder auf dem Desktop noch in VR. Unity schickt `OnMouse*`-Nachrichten nur an Komponenten, die sie implementieren. `WasmScripting.WasmRuntimeBehaviour` in `Assembly-CSharp.dll` implementiert keine davon und hat dafür auch keine Ereignisweiterleitung. Um Klicks zu verarbeiten, lies `CVRInput.InteractRight` und `CVRInput.GripRight` und führe einen Raycast aus der Blickrichtung aus. Unter [Prop-Skripting](prop-scripting.md#raycasting-from-a-prop) siehst du, wie das geht. Du kannst auch ein `CVRInteractable` oder einen UI-`Button` verwenden, um eine Methode mit `[ExternallyVisible]` aufzurufen. Siehe [Umleitung von Unity-Ereignissen](unity-events-rewiring.md).

## Animations-, Audio- und Transform-Ereignisse

| Ereignis | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spielerereignisse

Diese Ereignisse können von jedem Spieler ausgelöst werden, der im Inhalt des Skripts einen Triggerbereich durchquert oder mit einem Objekt kollidiert. Das Ereignis übergibt nur ein Argument und verrät dir daher nicht, welcher Trigger oder Collider beteiligt war. Wenn du das wissen musst, verwende Unitys `OnTriggerEnter(Collider)` direkt am GameObject des Triggers und filtere dort nach Spieler-Collidern.

| Ereignis | Signatur |
| --- | --- |
| `OnPlayerJoined` | `void OnPlayerJoined(Player player)` |
| `OnPlayerLeft` | `void OnPlayerLeft(Player player)` |
| `OnPlayerRespawned` | `void OnPlayerRespawned(Player player)` |
| `OnPlayerTriggerEnter` | `void OnPlayerTriggerEnter(Player player)` |
| `OnPlayerTriggerStay` | `void OnPlayerTriggerStay(Player player)` |
| `OnPlayerTriggerExit` | `void OnPlayerTriggerExit(Player player)` |
| `OnPlayerCollisionEnter` | `void OnPlayerCollisionEnter(Player player)` |
| `OnPlayerCollisionStay` | `void OnPlayerCollisionStay(Player player)` |
| `OnPlayerCollisionExit` | `void OnPlayerCollisionExit(Player player)` |

## Prop-Ereignisse

Prop-Ereignisse übergeben sowohl das `Prop`-Handle als auch den Unity-`Collider` oder die `Collision`. Das ist praktisch, wenn ein Prop mehrere Trigger in deinem Inhalt durchquert.

| Ereignis | Signatur |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Portalereignisse

| Ereignis | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Netzwerkereignisse

| Ereignis | Signatur | Hinweise |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Wird ausgelöst, wenn eine Aktualisierung der Spielserver-Infos einen Besitzerwechsel meldet (`GSInfoHandler.OnGSInfoUpdate`). Der Aufruf läuft über `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Das Ereignis wird nur bei einem Wechsel ausgelöst. Im aktuellen Spielbuild liefert `Networking.GetInstanceOwner()` keinen echten Spieler. Ein Skript kann den Besitzer also erst beim ersten Wechsel ermitteln. Verwende das Ereignis nicht, um festzulegen oder zu wechseln, wer im Netzwerk den maßgeblichen Zustand verwaltet. Unter [Netzwerk](networking.md#authority-patterns) findest du ein Verfahren, das die niedrigste Netzwerk-ID verwendet. |
| `OnInputReady` | `void OnInputReady()` | Wird in jedem Eingabeframe ausgelöst. Der Aufruf läuft über `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Vor dem Aufruf kopiert der Host die aktuelle `CVRInputStruct` in den Gastspeicher. Änderungen, die du in diesem Ereignis mit `CVRInput.Set*` setzt, übernimmt das Spiel nur aus der Welt-VM. Siehe [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Wird nur in Welt-VMs ausgelöst (`gameObject.scene.buildIndex == -1`). Der Aufruf läuft über `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` und übergibt ein einzelnes Argument. Die anderen Aufrufe verwenden eine Liste von Behaviours. Der Dispatcher im Gast gibt das Ereignis an jedes Behaviour weiter, das die Methode definiert hat. |

`OnReceiveMessage` musst du selbst abonnieren. Die Suche anhand des Namens erfasst es nicht.

```csharp
void Start()
{
    Networking.OnReceiveMessage += HandleNetMessage;
}

void OnDestroy()
{
    Networking.OnReceiveMessage -= HandleNetMessage;
}

private void HandleNetMessage(Player sender, Span<byte> message)
{
    // parse and act
}
```

Der Host übergibt eingehende Nutzdaten an den Gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). Der Shim ruft damit den oben gezeigten Delegaten auf. Mehr dazu findest du unter [Netzwerk](networking.md).

## Explizit ausgeschlossene Ereignisse

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` und `OnApplicationPause(bool)` sind leere Stubs in `WasmScripting.WasmBehaviour` innerhalb von `#if !CVR_SCRIPTING_ENVIRONMENT`. Die Methoden lassen sich in Unity kompilieren, werden aber zur Laufzeit nie aufgerufen. Verwende für den Lebenszyklus `OnEnable`, `OnDisable` und `OnDestroy`.

## Ausführungsreihenfolge

### `[DefaultExecutionOrder]`

Das Attribut beeinflusst nicht, wann deine Skripte im Verhältnis zu Unity oder anderen CVR-Systemen laufen. Der Host sendet jede Update-Phase und jedes VM-weite Spielereignis als einzelnen Aufruf mit den Handles aller aktiven Behaviours. Die Handles stammen aus einer ungeordneten Menge. Die Reihenfolge der Behaviours innerhalb der VM bestimmt daher die Gastlaufzeit, die in den vorliegenden Quellen fehlt. Wenn ein Behaviour vor einem anderen laufen muss, lass das erste das zweite direkt aufrufen.

### Ereignisse nach den Update-Phasen bei additiv geladenen Szenen

Unity verarbeitet die Ausführungsreihenfolge pro Szene. Bei additiv geladenen Szenen führt jede Szene die gesamte Phase aus, bevor die nächste an der Reihe ist.

| Reihenfolge | Szene | Aufrufe |
| --- | --- | --- |
| 1 | Weltszene (aktiv) | `FixedUpdate`, dann `Update`, dann `LateUpdate` |
| 2 | Szene der anderen Avatare, Props und Portale (additiv) | `FixedUpdate`, dann `Update`, dann `LateUpdate` |
| 3 | Lokaler Avatar und `CVRFrameDriver` | `FixedUpdate` löst `PostFixedUpdate` für alle Abonnenten in der Reihenfolge ihrer Anmeldung aus. `Update` löst `PostUpdate` aus und `LateUpdate` löst `PostLateUpdate` aus. |

Wenn du die endgültige Pose eines Spielers abfragst, verwende `PostLateUpdate`. Nur dort sind sowohl die lokale Avatar-IK als auch die Netzwerk-IK bereits angewendet. Die Ereignisse nach den Update-Phasen eignen sich auch, wenn du einen gemeinsamen Zustand änderst, den eine andere Szene im nächsten Frame liest.

Die meisten Skripte brauchen diese Reihenfolge nicht zu berücksichtigen. Wenn sie für dein Skript eine Rolle spielt, lies zu diesem Abschnitt auch die [Unity-Dokumentation zur Ausführungsreihenfolge](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Skriptmethoden über UnityEvent in der UI aufrufen

Jede öffentliche Methode eines `WasmBehaviour` kann das Ziel eines persistenten Aufrufs über ein `UnityEvent` sein, etwa bei `Button.onClick` oder `Slider.onValueChanged`. Beim Build wird der persistente Aufruf auf `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` umgeleitet. Diese Methode ruft einen `scripting_call_trigger_script_event*`-Export auf. Den Ablauf findest du unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md). Du kannst folgende Argumenttypen verwenden.

| Typ | Setter | Auslöser |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Ein persistenter Aufruf ohne Argument wird zu `TriggerScriptEvent("Method")`.

## Quelle

| Quelle | Inhalt |
| --- | --- |
| `UnityEvents` | `[Flags]`-Enum vom Typ long mit 47 Flags, ein Bit pro Unity-Ereignis. |
| `GameEvents` | `[Flags]`-Enum vom Typ long mit 22 Flags, ein Bit pro CVR-Spielereignis. |
| `ScriptEvent` | `int`-Enum ohne Flags. Die Werte werden an `scripting_call_event` übergeben. Unity-Ereignisse verwenden die IDs 0 bis 49 und Spielereignisse die IDs 200 bis 221. |
| `WasmRuntimeBehaviour` | Rückrufe von Unitys `MonoBehaviour`, die Aufrufe an die VM weiterleiten. |
| `WasmVM` | `InitializeEvents`, `Call*`-Methoden für einzelne Ereignisse, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Die Klassen `*Forwarder` in `WasmScripting.Proxies` leiten die neun Unity-Ereignisse `OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay` und `OnWillRenderObject` von der Engine weiter. `WasmRuntimeBehaviour` hängt die Klassen bei Bedarf an.

## Weiterführende Seiten

Unter [Laufzeitzyklus](runtime-lifecycle.md) siehst du, wo die VM nach den Ereignisexporten sucht. Unter [Berechtigungen](permissions.md) erfährst du, warum der Aufruf einer Bindung in einer Ereignismethode `WasmAccessDeniedException` auslösen kann. [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) zeigt dir, wie du UI-Elemente mit Skriptmethoden verbindest. Was Aufrufe in Ereignismethoden kosten, steht unter [Performance](performance.md).
