---
title: Ereignisse
description: Unity-, Physik-, Rendering- und CVR-Spielereignisse für WasmBehaviour mit Angaben zur Ausführungsreihenfolge und zu Ereignissen, die nie ausgelöst werden.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Damit ein WasmBehaviour ein Ereignis empfangen kann, muss es eine Instanzmethode mit dem Namen des entsprechenden Enum-Werts aus `UnityEvents` oder `GameEvents` definieren. Der Build ermittelt diese Methoden per Reflection, sodass nur die implementierten Ereignisse an das Skript zugestellt werden. Sechs Unity-Ereignisse sind lediglich als Stubs vorhanden und werden nie ausgelöst. Die von CVR ergänzten Ereignisse `PostUpdate`, `PostLateUpdate` und `PostFixedUpdate` werden ausgelöst, sobald alle Unity- und CVR-Skripte die jeweilige Update-Phase abgeschlossen haben.

## Erkennung der Ereignishandler beim Build [#how-detection-works]

Beim CCK-Build durchsuchen `WasmBuildProcessor.ScanForUnityEvents` und `ScanForGameEvents` die Enums `UnityEvents` und `GameEvents` und suchen für jeden Eintrag nach einer Methode mit demselben Namen.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Der Ausschnitt stammt aus `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Die Suche erkennt öffentliche wie private Methoden allein anhand ihres Namens. Der Quellcode vermerkt die fehlende Signaturprüfung als offene Aufgabe. Da die Suche die Parametertypen nicht prüft, kann eine Methode mit passendem Namen und abweichender Signatur zur Laufzeit Argumente des falschen Typs erhalten. Deshalb müssen die Ereignishandler genau den unten aufgeführten Signaturen entsprechen.

Für jedes Behaviour wird die Bitmaske der erkannten Ereignisse in `WasmBehaviourInfo.definedEvents` gespeichert. Die Masken aus `definedGameEvents` aller Behaviours am Wurzelobjekt des Inhalts werden in `WasmVMAnchor.definedGameEvents` zusammengeführt. Bei der Initialisierung der VM abonniert `WasmVM.InitializeEvents` nur die in dieser gemeinsamen Maske erfassten `WasmGameEvents`-Delegaten. Entsprechend fügt `WasmRuntimeBehaviour` nur für die implementierten Unity-Ereignisse Komponenten vom Typ `BaseEventForwarder` hinzu, etwa `OnAnimatorIKForwarder` und `OnRenderImageForwarder`. Dadurch entsteht für ungenutzte Ereignisse kein Laufzeitaufwand.

## Ereignisse im Unity-Lebenszyklus [#unity-lifecycle-events]

| Ereignis | Signatur | Hinweise |
| --- | --- | --- |
| `Awake` | `void Awake()` | Vor dem Aufruf von `Start`. |
| `Start` | `void Start()` | Sobald der serialisierte Zustand wiederhergestellt ist. |
| `Update` | `void Update()` | In jedem Frame. |
| `LateUpdate` | `void LateUpdate()` | Nach der Verarbeitung der Animationen. |
| `FixedUpdate` | `void FixedUpdate()` | Physik-Tick. In CVR hängt `Time.fixedDeltaTime` von der Bildwiederholrate des Displays ab (30 bis 144 Hz). Die Physik-Ticks können daher unterschiedlich häufig erfolgen, wobei der Zeitschritt bei gegebener Bildwiederholrate konstant bleibt. |
| `OnEnable` | `void OnEnable()` | Wenn das Behaviour aktiviert wird. |
| `OnDisable` | `void OnDisable()` | Wenn das Behaviour deaktiviert wird. |
| `OnDestroy` | `void OnDestroy()` | Bevor die Instanz abgebaut wird. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Bevor ein Abbild des Zustands erstellt wird. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Sobald der Zustand wiederhergestellt ist. |

### Ereignisse nach den Update-Phasen [#post-phase-events]

| Ereignis | Signatur | Beschreibung |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Nach Abschluss aller `Update`-Aufrufe von Unity und den Skripten der Szene. |
| `PostLateUpdate` | `void PostLateUpdate()` | Nach Abschluss aller `LateUpdate`-Aufrufe einschließlich der lokalen Avatar-IK und der Netzwerk-IK. Zu diesem Zeitpunkt lässt sich die endgültige Pose eines Spielers am besten abfragen. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Nach Abschluss aller `FixedUpdate`-Aufrufe. |

CVR stellt diese Ereignisse bereit, damit ein WASM-Skript erst nach allen anderen Aufrufen derselben Phase ausgeführt werden kann. Welche Besonderheit dabei für additiv geladene Szenen gilt, ist unter [Ausführungsreihenfolge](#execution-order) beschrieben.

## Physikereignisse [#physics-events]

| Ereignis | Signatur | Hinweise |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Beim Eintritt in einen 3D-Triggerbereich. `other` bezeichnet den eintretenden Collider. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | In jedem Frame, solange sich der Collider im Triggerbereich befindet. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D-Variante. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Beim Kontakt zwischen festen 3D-Collidern. |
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

## Rendering-Ereignisse [#rendering-events]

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

## Mausereignisse [#mouse-events]

| Ereignis | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Das CCK erkennt die Namen dieser Ereignisse, doch im aktuellen Spiel-Build werden sie für keinen Inhaltstyp ausgelöst, weder im Desktop-Modus noch in VR. Unity stellt `OnMouse*`-Nachrichten nur Komponenten zu, die die entsprechenden Methoden implementieren. `WasmScripting.WasmRuntimeBehaviour` in `Assembly-CSharp.dll` hat weder diese Methoden noch eine Ereignisweiterleitung dafür. Klicks lassen sich erfassen, indem `CVRInput.InteractRight` und `CVRInput.GripRight` ausgelesen werden und ein Raycast entlang der Blickrichtung erfolgt. Der Ablauf ist unter [Prop-Skripting](prop-scripting.md#raycasting-from-a-prop) beschrieben. Eine weitere Möglichkeit ist, über ein `CVRInteractable` oder eine Schaltfläche vom Typ `Button` eine mit `[ExternallyVisible]` gekennzeichnete Methode aufzurufen. Die Einrichtung ist unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) beschrieben.

## Animations-, Audio- und Transform-Ereignisse [#animation-audio-and-transform-events]

| Ereignis | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spielerereignisse [#player-events]

Diese Ereignisse beziehen sich auf Triggerbereiche und Objekte unter dem Wurzelobjekt des Skriptinhalts. Sie werden ausgelöst, wenn ein Spieler einen solchen Triggerbereich durchquert oder mit einem der Objekte kollidiert. Da jeweils nur ein Argument übergeben wird, lässt sich dem Ereignis nicht entnehmen, welcher Trigger oder Collider beteiligt war. Wird diese Zuordnung benötigt, lässt sich Unitys `OnTriggerEnter(Collider)` direkt am GameObject des jeweiligen Triggers auswerten. Dort kann nach Spieler-Collidern gefiltert werden.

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

## Prop-Ereignisse [#prop-events]

Prop-Ereignisse liefern neben dem `Prop`-Handle auch den Unity-`Collider` oder die `Collision`. Diese zusätzliche Angabe ist hilfreich, wenn ein Prop im selben Inhalt mehrere Triggerbereiche durchquert.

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

## Portalereignisse [#portal-events]

| Ereignis | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Netzwerkereignisse [#networking-events]

| Ereignis | Signatur | Hinweise |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Meldet der Spielserver bei einer Aktualisierung seiner Daten einen Besitzerwechsel (`GSInfoHandler.OnGSInfoUpdate`), wird das Ereignis über `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` zugestellt. Da es nur bei einem Wechsel auftritt und `Networking.GetInstanceOwner()` im aktuellen Spiel-Build keinen tatsächlichen Spieler zurückgibt, kann ein Skript den Besitzer erst beim ersten Wechsel ermitteln. Das Ereignis eignet sich daher weder zur Festlegung noch zum Wechsel der Zuständigkeit im Netzwerk. Das unter [Netzwerk](networking.md#authority-patterns) beschriebene Verfahren verwendet dafür die niedrigste Netzwerk-ID. |
| `OnInputReady` | `void OnInputReady()` | Wird bei jedem Eingabeframe erneut über `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` zugestellt. Vor der Zustellung kopiert der Host die aktuelle `CVRInputStruct` in den Gastspeicher. Eingabewerte, die der Ereignishandler mit `CVRInput.Set*` überschreibt, übernimmt das Spiel nur aus der Welt-VM. Die Eingabe-API ist unter [CVRInput](api/cvr-input.md) beschrieben. |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Wird nur in Welt-VMs ausgelöst (`gameObject.scene.buildIndex == -1`). Der Aufruf `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` erhält ein einzelnes Argument, während die anderen Aufrufe eine Liste von Behaviours erhalten. Der Dispatcher im Gast leitet das Ereignis an alle Behaviours weiter, die die Methode definieren. |

Da `OnReceiveMessage` bei der Suche nach Methodennamen nicht erfasst wird, muss das Skript das Ereignis ausdrücklich abonnieren.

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

Der Host übergibt eingehende Nutzdaten an den Gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), woraufhin der Shim den oben gezeigten Delegaten aufruft. Der vollständige Ablauf ist unter [Netzwerk](networking.md) beschrieben.

## Explizit ausgeschlossene Ereignisse [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` und `OnApplicationPause(bool)` sind in `WasmScripting.WasmBehaviour` als leere Stubs unter `#if !CVR_SCRIPTING_ENVIRONMENT` definiert. Unity kann diese Methoden kompilieren, doch ihre Definition bleibt wirkungslos, weil zur Laufzeit keine entsprechenden Ereignisse zugestellt werden. Als Einstiegspunkte für den Lebenszyklus eignen sich `OnEnable`, `OnDisable` und `OnDestroy`.

## Ausführungsreihenfolge [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Das Attribut beeinflusst nicht, wann deine Skripte im Verhältnis Verhältnis zu Unity und anderen CVR-Systemen ausgeführt werden. Für jede Update-Phase und jedes VM-weite Spielereignis übergibt der Host in einem einzigen Aufruf die Handles aller aktiven Behaviours aus einer ungeordneten Menge. Welche Reihenfolge sich daraus innerhalb einer VM ergibt, bestimmt die Gastlaufzeit, die in den Referenzquellen nicht enthalten ist. Muss ein Behaviour vor einem anderen ausgeführt werden, sollte das erste das zweite direkt aufrufen.

### Ereignisse nach den Update-Phasen bei additiv geladenen Szenen [#post-phase-events-and-additive-scenes]

Unity legt die Ausführungsreihenfolge für jede Szene getrennt fest. Bei additiv geladenen Szenen wird eine Phase in einer Szene vollständig abgearbeitet, bevor sie in der nächsten beginnt.

| Reihenfolge | Szene | Aufrufe |
| --- | --- | --- |
| 1 | Weltszene (aktiv) | `FixedUpdate`, dann `Update`, dann `LateUpdate` |
| 2 | Szene für Avatare anderer Spieler, Props und Portale (additiv) | `FixedUpdate`, dann `Update`, dann `LateUpdate` |
| 3 | Lokaler Avatar und `CVRFrameDriver` | `FixedUpdate` löst `PostFixedUpdate` in der Reihenfolge der Anmeldungen für alle Abonnenten aus. Auf `Update` folgt `PostUpdate`, auf `LateUpdate` folgt `PostLateUpdate`. |

Die endgültige Pose eines Spielers lässt sich in `PostLateUpdate` abfragen, weil nur dort sowohl die lokale Avatar-IK als auch die Netzwerk-IK bereits angewendet wurden. Die Ereignisse nach den Update-Phasen eignen sich auch dazu, einen gemeinsamen Zustand zu ändern, den eine andere Szene im nächsten Frame ausliest.

Für die meisten Skripte spielt diese Reihenfolge keine Rolle. Ist die Reihenfolge für ein Skript relevant, ergänzt die [Unity-Dokumentation zur Ausführungsreihenfolge](https://docs.unity3d.com/Manual/ExecutionOrder.html) die Angaben in diesem Abschnitt.

## Aufruf von Skriptmethoden über UnityEvents der Benutzeroberfläche [#script-defined-events-reachable-from-unityevent-ui-bindings]

Jede öffentliche Methode eines `WasmBehaviour` lässt sich als Ziel eines persistenten Aufrufs für ein `UnityEvent` festlegen, etwa für `Button.onClick` oder `Slider.onValueChanged`. Beim Build wird der persistente Aufruf auf die passende Methode `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` umgeleitet, die den zugehörigen Export `scripting_call_trigger_script_event*` aufruft. Der Ablauf ist unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) beschrieben. Die Tabelle führt die unterstützten Argumenttypen auf.

| Typ | Setter | Triggermethode |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Persistente Aufrufe ohne Argument werden auf `TriggerScriptEvent("Method")` umgeleitet.

## Quellen im Code [#source]

| Quelle | Inhalt |
| --- | --- |
| `UnityEvents` | Enum mit `[Flags]` und Basistyp long. Jedes der 47 Bits steht für ein Unity-Ereignis. |
| `GameEvents` | Enum mit `[Flags]` und Basistyp long. Jedes der 22 Bits steht für ein CVR-Spielereignis. |
| `ScriptEvent` | Enum mit Basistyp `int` ohne Flags, dessen Werte an `scripting_call_event` übergeben werden. Die IDs 0 bis 49 stehen für Unity-Ereignisse, 200 bis 221 für Spielereignisse. |
| `WasmRuntimeBehaviour` | Callbacks von Unitys `MonoBehaviour`, die Ereignisse an die VM weiterleiten. |
| `WasmVM` | `InitializeEvents` und die `Call*`-Methoden für einzelne Ereignisse, außerdem `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` und `CallOnWorldPermissionsChanged`. |

Die Klassen `*Forwarder` in `WasmScripting.Proxies` übernehmen die Weiterleitung der neun Unity-Ereignisse `OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay` und `OnWillRenderObject` auf der Engine-Seite. `WasmRuntimeBehaviour` fügt die zugehörigen Komponenten bei Bedarf hinzu.

## Verwandte Themen [#related]

Unter [Laufzeitzyklus](runtime-lifecycle.md) ist beschrieben, wo die VM die Ereignisexporte sucht. Das Kapitel [Berechtigungen](permissions.md) erläutert, warum der Aufruf einer Bindung in einem Ereignishandler die Ausnahme `WasmAccessDeniedException` auslösen kann. Wie sich Elemente der Benutzeroberfläche mit Skriptmethoden verbinden lassen, steht unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md). Der Laufzeitaufwand von Aufrufen innerhalb eines Ereignishandlers ist unter [Performance](performance.md) beschrieben.
