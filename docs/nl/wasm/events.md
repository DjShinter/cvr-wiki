---
title: Gebeurtenissen
description: Welke gebeurtenissen van Unity, de fysica, de rendering en het CVR-spel een WasmBehaviour kan afhandelen, welke nooit afgaan en in welke volgorde ze worden uitgevoerd.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Een WasmBehaviour ontvangt een gebeurtenis als het een instantiemethode heeft met dezelfde naam als een waarde in de enum `UnityEvents` of `GameEvents`. Tijdens de build vindt de CCK die methoden via reflectie. Je script krijgt alleen de gebeurtenissen waarvoor je een methode definieert. Zes Unity-gebeurtenissen hebben lege stubs en gaan nooit af. CVR voegt gebeurtenissen na een updatefase toe (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`). Die worden uitgevoerd zodra alle Unity- en CVR-scripts klaar zijn met de bijbehorende fase.

## Hoe de CCK gebeurtenissen herkent

Tijdens de build lopen `WasmBuildProcessor.ScanForUnityEvents` en `ScanForGameEvents` de enums `UnityEvents` en `GameEvents` langs en zoeken ze voor elke naam een methode.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Deze code komt uit `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Alleen de naam telt, zoals de TODO in de broncode aangeeft. De scanner vindt zowel openbare als privémethoden. De scanner controleert daarbij geen parametertypen, dus een methode met de juiste naam maar verkeerde parameters kan tijdens het uitvoeren argumenten van het verkeerde type krijgen. Gebruik precies de signaturen hieronder.

Het bitmasker met gevonden gebeurtenissen komt in `WasmBehaviourInfo.definedEvents` van elke behaviour. De samenvoeging van `definedGameEvents` van alle behaviours op het hoofdobject van de content komt in `WasmVMAnchor.definedGameEvents`. Bij het opzetten van de VM abonneert `WasmVM.InitializeEvents` zich alleen op de `WasmGameEvents`-delegates in die verzameling. `WasmRuntimeBehaviour` voegt alleen `BaseEventForwarder`-componenten (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) toe voor de Unity-gebeurtenissen die de behaviour implementeert. Ongebruikte gebeurtenissen kosten tijdens het uitvoeren niets.

## Levenscyclusgebeurtenissen van Unity

| Gebeurtenis | Signatuur | Opmerkingen |
| --- | --- | --- |
| `Awake` | `void Awake()` | Vóór `Start`. |
| `Start` | `void Start()` | Nadat de geserialiseerde toestand is hersteld. |
| `Update` | `void Update()` | Elk frame. |
| `LateUpdate` | `void LateUpdate()` | Na de animaties. |
| `FixedUpdate` | `void FixedUpdate()` | Simulatiestap. In CVR hangt `Time.fixedDeltaTime` af van de verversingsfrequentie van het scherm (30 tot 144 Hz). Het tempo kan daardoor verschillen, maar de tijdstap blijft bij dezelfde verversingsfrequentie constant. |
| `OnEnable` | `void OnEnable()` | Wanneer de behaviour wordt ingeschakeld. |
| `OnDisable` | `void OnDisable()` | Wanneer de behaviour wordt uitgeschakeld. |
| `OnDestroy` | `void OnDestroy()` | Vóór het opruimen. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Voordat de toestand wordt vastgelegd. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Nadat de toestand is hersteld. |

### Gebeurtenissen na een updatefase

| Gebeurtenis | Signatuur | Beschrijving |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Nadat alle `Update`-aanroepen van Unity en de scène klaar zijn. |
| `PostLateUpdate` | `void PostLateUpdate()` | Na alle `LateUpdate`-aanroepen, inclusief lokale Avatar IK en Network IK. Hier lees je de uiteindelijke pose van een speler uit. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Na alle `FixedUpdate`-aanroepen. |

Met deze CVR-gebeurtenissen kan je WASM-script iets doen zodra de rest van de fase klaar is. Bij scènes die je additief laadt, moet je rekening houden met de [Uitvoeringsvolgorde](#execution-order).

## Fysicagebeurtenissen

| Gebeurtenis | Signatuur | Opmerkingen |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D-trigger. `other` is de collider die het triggergebied binnenkomt. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Elk frame zolang de collider in het triggergebied blijft. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D-variant. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Fysiek contact in 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D-variant. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character Controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Rendergebeurtenissen

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Muisgebeurtenissen

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

De CCK herkent deze namen, maar in de huidige build krijgt geen enkel contenttype deze gebeurtenissen, op desktop noch in VR. Unity stuurt `OnMouse*`-berichten alleen naar componenten die ze implementeren. In het spel heeft `WasmScripting.WasmRuntimeBehaviour` (in `Assembly-CSharp.dll`) daar geen implementatie of doorstuurcomponent voor. Om klikken af te handelen, lees je `CVRInput.InteractRight` en `CVRInput.GripRight` uit en voer je vanuit het kijkpunt een raycast uit. De [Handleiding voor propscripts](prop-scripting.md#raycasting-from-a-prop) laat zien hoe. Je kunt ook een `CVRInteractable` of een UI-`Button` gebruiken die een methode met `[ExternallyVisible]` aanroept. Zie [Unity-gebeurtenissen omleiden](unity-events-rewiring.md).

## Gebeurtenissen voor animatie, audio en transforms

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spelergebeurtenissen

Deze gebeurtenissen gaan af voor elke speler die door triggers gaat of botst met objecten onder het hoofdobject van de content van dit script. Ze krijgen één argument, dus je kunt aan dat argument niet zien om welke trigger of collider het gaat. Heb je die informatie nodig, gebruik dan Unity's `OnTriggerEnter(Collider)` op het GameObject van de betreffende trigger en filter daar op een spelercollider.

| Gebeurtenis | Signatuur |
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

## Propgebeurtenissen

Propgebeurtenissen geven zowel de `Prop`-referentie als de `Collider` of `Collision` van Unity door. Zo kun je onderscheid maken als een prop door meerdere triggers in je content gaat.

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Portaalgebeurtenissen

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Netwerkgebeurtenissen

| Gebeurtenis | Signatuur | Opmerkingen |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Gaat af als een update van de spelserver een nieuwe eigenaar meldt (`GSInfoHandler.OnGSInfoUpdate`). De aanroep loopt via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. De gebeurtenis gaat alleen af bij een wissel. In de huidige build geeft `Networking.GetInstanceOwner()` geen echte speler terug, dus vóór de eerste wissel kan een script niet achterhalen wie de eigenaar is. Wil je bepalen welke client beslist of die rol overdragen, volg dan het patroon met de laagste netwerk-ID uit [Netwerkcommunicatie](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Gaat bij elk invoerframe af. De aanroep loopt via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Vóór die aanroep kopieert de host de huidige `CVRInputStruct` naar het gastgeheugen. Het spel leest waarden die je in deze gebeurtenis met `CVRInput.Set*` overschrijft alleen terug uit de VM van de wereld. Zie [CVR-invoer](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Gaat alleen af in VM's van werelden (`gameObject.scene.buildIndex == -1`). De aanroep loopt via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` en krijgt één argument waar de andere aanroepen een lijst met behaviours krijgen. De dispatcher in de gastmodule roept de methode aan op elke behaviour waarin die is gedefinieerd. |

Je moet je zelf abonneren op `OnReceiveMessage`. De CCK herkent deze gebeurtenis niet op naam.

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

De host geeft binnenkomende payloads door aan de gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). De shim roept daarmee de delegate hierboven aan. Meer hierover lees je bij [Netwerkcommunicatie](networking.md).

## Expliciet uitgesloten gebeurtenissen

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` en `OnApplicationPause(bool)` zijn lege stubs in `WasmScripting.WasmBehaviour`, binnen `#if !CVR_SCRIPTING_ENVIRONMENT`. Ze compileren in Unity, maar worden tijdens het uitvoeren nooit aangeroepen. Gebruik voor de levenscyclus `OnEnable`, `OnDisable` en `OnDestroy`.

## Uitvoeringsvolgorde

### `[DefaultExecutionOrder]`

Dit attribuut verandert niets aan het moment waarop je scripts draaien ten opzichte van Unity of andere CVR-systemen. Per updatefase en per spelgebeurtenis die voor de hele VM geldt, doet de host één aanroep met de handles van alle actieve behaviours uit een ongeordende verzameling. De runtime van de gastmodule bepaalt dus de onderlinge volgorde van behaviours binnen één VM. Die runtime staat niet in de beschikbare broncode. Als een behaviour vóór een andere moet draaien, laat je de eerste de tweede aanroepen.

### Gebeurtenissen na een updatefase bij additief geladen scènes

Unity past de uitvoeringsvolgorde per scène toe. Als je scènes additief laadt, doorloopt elke scène de hele fase voordat de volgende begint.

| Volgorde | Scène | Wat er draait |
| --- | --- | --- |
| 1 | Wereldscène (actief) | `FixedUpdate`, daarna `Update`, daarna `LateUpdate` |
| 2 | Scène met avatars van andere spelers, props en portalen (additief) | `FixedUpdate`, daarna `Update`, daarna `LateUpdate` |
| 3 | Lokale avatar en `CVRFrameDriver` | `FixedUpdate` activeert `PostFixedUpdate` voor alle abonnees (in abonnementsvolgorde), `Update` activeert `PostUpdate` en `LateUpdate` activeert `PostLateUpdate` |

Wil je de uiteindelijke pose van een speler uitlezen, gebruik dan `PostLateUpdate`. Alleen daar zijn zowel lokale Avatar IK als Network IK toegepast. Gebruik de gebeurtenissen na de updatefase ook wanneer je naar een gedeelde toestand schrijft die een andere scène in het volgende frame uitleest.

Voor de meeste scripts speelt dit geen rol. Als de volgorde voor jouw script van belang is, lees dan ook [de Unity-documentatie over uitvoeringsvolgorde](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Scriptgebeurtenissen aanroepen via UnityEvent-koppelingen in de UI

Elke openbare methode op een `WasmBehaviour` kan het doel zijn van een opgeslagen Unity-aanroep via een `UnityEvent`, zoals `Button.onClick` of `Slider.onValueChanged`. Tijdens de build wordt de opgeslagen aanroep herschreven naar `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`. Die roept op zijn beurt een `scripting_call_trigger_script_event*`-export aan. Zie [Unity-gebeurtenissen omleiden](unity-events-rewiring.md) voor de details. Je kunt de volgende argumenttypen gebruiken.

| Type | Setter | Trigger |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Een opgeslagen aanroep zonder argument wordt `TriggerScriptEvent("Method")`.

## Bron

| Bron | Inhoud |
| --- | --- |
| `UnityEvents` | Enum van het type long met `[Flags]` en 47 vlaggen, één bit per Unity-gebeurtenis. |
| `GameEvents` | Enum van het type long met `[Flags]` en 22 vlaggen, één bit per CVR-spelgebeurtenis. |
| `ScriptEvent` | Enum van het type `int` zonder vlaggen, met de waarden die naar `scripting_call_event` gaan. Unity-gebeurtenissen gebruiken ID's 0 tot en met 49, spelgebeurtenissen 200 tot en met 221. |
| `WasmRuntimeBehaviour` | Unity-callbacks van `MonoBehaviour` die aanroepen doorsturen naar de VM. |
| `WasmVM` | `InitializeEvents`, `Call*`-methoden per gebeurtenis, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

De `*Forwarder`-klassen in `WasmScripting.Proxies` sturen vanuit de engine negen Unity-gebeurtenissen door (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` voegt die componenten toe als ze nodig zijn.

## Zie ook

Bij [Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) lees je waar de VM de export voor elke gebeurtenis opzoekt. [Rechten](permissions.md) legt uit waarom een aanroep via een binding vanuit elke gebeurtenisfunctie een `WasmAccessDeniedException` kan opleveren. In [Unity-gebeurtenissen omleiden](unity-events-rewiring.md) lees je hoe je UI-elementen aan scriptmethoden koppelt. Bij [Prestaties](performance.md) lees je wat aanroepen vanuit gebeurtenisfuncties kosten.
