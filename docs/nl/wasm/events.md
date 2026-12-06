---
title: Gebeurtenissen
description: De Unity-, fysica-, render- en spelgebeurtenissen die een WasmBehaviour kan ontvangen, de gebeurtenissen die uitblijven en de volgorde van uitvoering.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Een WasmBehaviour ontvangt een gebeurtenis alleen als het script een instantiemethode definieert waarvan de naam overeenkomt met een waarde in de enum `UnityEvents` of `GameEvents`. De CCK zoekt die methoden tijdens de build via reflectie. Zes Unity-gebeurtenissen hebben alleen een lege stub en worden nooit geactiveerd. CVR voegt gebeurtenissen na een updatefase toe (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`). Die volgen pas als alle Unity- en CVR-scripts de bijbehorende fase hebben afgerond.

## Detectie van gebeurtenissen [#how-detection-works]

Tijdens de build zoeken `WasmBuildProcessor.ScanForUnityEvents` en `ScanForGameEvents` voor elke waarde in de enums `UnityEvents` en `GameEvents` naar een methode met dezelfde naam.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Het fragment komt uit `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Zoals de TODO in de broncode aangeeft, herkent de CCK openbare en privémethoden uitsluitend aan hun naam. De CCK controleert de parametertypen niet, waardoor een methode met de juiste naam maar afwijkende parameters tijdens het uitvoeren argumenten van het verkeerde type kan krijgen. Neem daarom de onderstaande signaturen exact over.

Het bitmasker van de gevonden gebeurtenissen staat per scriptinstantie in `WasmBehaviourInfo.definedEvents`. De CCK voegt de waarden van `definedGameEvents` van alle scriptinstanties op het hoofdobject van de content samen in `WasmVMAnchor.definedGameEvents`. Bij het opzetten van de VM abonneert `WasmVM.InitializeEvents` zich alleen op de `WasmGameEvents`-delegates uit die verzameling. `WasmRuntimeBehaviour` voegt uitsluitend `BaseEventForwarder`-componenten (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, enzovoort) toe voor Unity-gebeurtenissen die de scriptinstantie afhandelt. Ongebruikte gebeurtenissen brengen tijdens het uitvoeren geen kosten met zich mee.

## Levenscyclusgebeurtenissen van Unity [#unity-lifecycle-events]

| Gebeurtenis | Signatuur | Opmerkingen |
| --- | --- | --- |
| `Awake` | `void Awake()` | Vóór `Start`. |
| `Start` | `void Start()` | Na het herstellen van de geserialiseerde toestand. |
| `Update` | `void Update()` | Eenmaal per frame. |
| `LateUpdate` | `void LateUpdate()` | Na de verwerking van de animaties. |
| `FixedUpdate` | `void FixedUpdate()` | Bij elke simulatiestap. In CVR schaalt `Time.fixedDeltaTime` mee met de verversingsfrequentie van het scherm (30 tot 144 Hz), waardoor het aantal stappen per seconde varieert, terwijl de tijdstap bij een gegeven verversingsfrequentie constant blijft. |
| `OnEnable` | `void OnEnable()` | Bij het inschakelen van de scriptinstantie. |
| `OnDisable` | `void OnDisable()` | Bij het uitschakelen van de scriptinstantie. |
| `OnDestroy` | `void OnDestroy()` | Vóór het opruimen van de scriptinstantie. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Vóór het vastleggen van de toestand. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Na het herstellen van de toestand. |

### Gebeurtenissen na een updatefase [#post-phase-events]

| Gebeurtenis | Signatuur | Beschrijving |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Zodra alle `Update`-aanroepen van Unity en de scène zijn afgehandeld. |
| `PostLateUpdate` | `void PostLateUpdate()` | Na alle `LateUpdate`-aanroepen, inclusief lokale Avatar IK en Network IK. Dit is het beste moment om de uiteindelijke pose van een speler uit te lezen. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Na alle `FixedUpdate`-aanroepen. |

Deze gebeurtenissen zijn een uitbreiding van CVR waarmee een WASM-script pas aan de beurt komt als de rest van de fase is afgerond. Bij additief geladen scènes geldt een bijzonderheid die onder [Uitvoeringsvolgorde](#execution-order) wordt toegelicht.

## Fysicagebeurtenissen [#physics-events]

| Gebeurtenis | Signatuur | Opmerkingen |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Bij een 3D-trigger geeft `other` aan welke collider het triggergebied binnenkomt. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Eenmaal per frame zolang de collider zich in het triggergebied bevindt. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D-variant. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Bij fysiek contact tussen colliders in 3D. |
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

## Rendergebeurtenissen [#rendering-events]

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

## Muisgebeurtenissen [#mouse-events]

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Hoewel de CCK deze namen herkent, verstuurt de huidige build van het spel deze gebeurtenissen voor geen enkel contenttype, zowel op desktop als in VR. Unity stuurt `OnMouse*`-berichten alleen naar een component die ze implementeert. De component `WasmScripting.WasmRuntimeBehaviour` in `Assembly-CSharp.dll` implementeert geen van deze berichten en heeft er ook geen doorstuurcomponent voor. Lees voor het afhandelen van klikken `CVRInput.InteractRight` en `CVRInput.GripRight` uit en voer een raycast uit vanuit het kijkpunt, zoals beschreven in de [handleiding voor propscripts](prop-scripting.md#raycasting-from-a-prop). Een `CVRInteractable` of een `Button` in de UI kan ook een methode met `[ExternallyVisible]` aanroepen. Zie [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) voor die aanpak.

## Gebeurtenissen voor animatie, audio en Transforms [#animation-audio-and-transform-events]

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spelergebeurtenissen [#player-events]

Het spel activeert deze gebeurtenissen voor elke speler die een triggergebied doorkruist of met een object botst onder het hoofdobject van de content waartoe het script behoort. De afhandelingsfunctie ontvangt maar één argument, waaruit niet blijkt welke trigger of collider erbij betrokken was. Gebruik voor dat onderscheid `OnTriggerEnter(Collider)` van Unity op het GameObject van de betreffende trigger en filter daar op colliders van spelers.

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

## Propgebeurtenissen [#prop-events]

Bij triggers en botsingen geven propgebeurtenissen zowel de `Prop`-referentie als de `Collider` of `Collision` van Unity door. Die extra informatie helpt om triggergebieden uit elkaar te houden als een prop er meerdere binnen dezelfde content kan doorkruisen.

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

## Portaalgebeurtenissen [#portal-events]

| Gebeurtenis | Signatuur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Netwerkgebeurtenissen [#networking-events]

| Gebeurtenis | Signatuur | Opmerkingen |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Als een update van de spelserver een wisseling van eigenaar meldt (`GSInfoHandler.OnGSInfoUpdate`), stuurt de host de gebeurtenis door via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Omdat de gebeurtenis alleen bij een wissel afgaat en `Networking.GetInstanceOwner()` in de huidige build geen echte speler teruggeeft, kan een script pas na de eerste wissel achterhalen wie de eigenaar is. Gebruik deze gebeurtenis daarom niet om de beslissende client te kiezen of die rol over te dragen. Gebruik daarvoor het patroon met het laagste netwerk-ID uit [Netwerkcommunicatie](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | De host activeert de gebeurtenis in elk invoerframe via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`, nadat de actuele `CVRInputStruct` naar het gastgeheugen is gekopieerd. Het spel neemt invoerwaarden die het script tijdens deze gebeurtenis met `CVRInput.Set*` overschrijft uitsluitend over uit de wereld-VM. Zie [CVR-invoer](api/cvr-input.md) voor de invoerverwerking. |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | De host activeert de gebeurtenis alleen in wereld-VM’s (`gameObject.scene.buildIndex == -1`). Via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` geeft de host één argument door, terwijl de andere aanroepen een lijst met scriptinstanties krijgen. De dispatcher in de gastmodule roept de methode vervolgens aan op elke scriptinstantie die haar definieert. |

Registreer zelf een afhandelingsfunctie voor `OnReceiveMessage`, omdat de CCK deze gebeurtenis niet op naam herkent.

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

De host levert binnenkomende payloads af bij de gastexport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (via `WasmVM.CallOnReceiveMessage`), waarna de shim de delegate uit het voorbeeld aanroept. [Netwerkcommunicatie](networking.md) beschrijft de verdere werking.

## Expliciet uitgesloten gebeurtenissen [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` en `OnApplicationPause(bool)` staan als lege stubs in `WasmScripting.WasmBehaviour`, binnen `#if !CVR_SCRIPTING_ENVIRONMENT`. Unity compileert deze methoden wel, maar het spel roept ze tijdens het uitvoeren nooit aan, zodat het geen effect heeft om ze te definiëren. Gebruik voor callbacks in de levenscyclus `OnEnable`, `OnDisable` en `OnDestroy`.

## Uitvoeringsvolgorde [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Dit attribuut heeft geen invloed op het moment waarop scripts draaien ten opzichte van Unity of andere CVR-systemen. Voor elke updatefase en elke spelgebeurtenis die voor de hele VM geldt, verstuurt de host één aanroep met de handles van alle actieve scriptinstanties, afkomstig uit een ongeordende verzameling. De runtime van de gastmodule bepaalt daardoor zelf de onderlinge volgorde binnen één VM. Die runtime is geen onderdeel van de beschikbare broncode. Vermijd logica die ervan uitgaat dat een scriptinstantie vóór een andere draait. Laat de eerste instantie de tweede rechtstreeks aanroepen als die volgorde vereist is.

### Gebeurtenissen na een updatefase bij additief geladen scènes [#post-phase-events-and-additive-scenes]

Unity hanteert de uitvoeringsvolgorde per scène, zodat bij additief geladen scènes elke scène de hele fase afrondt voordat de volgende eraan begint.

| Volgorde | Scène | Uitgevoerde aanroepen |
| --- | --- | --- |
| 1 | Wereldscène (actief) | `FixedUpdate`, daarna `Update`, daarna `LateUpdate` |
| 2 | Additief geladen scène met avatars van andere spelers, props en portalen | `FixedUpdate`, daarna `Update`, daarna `LateUpdate` |
| 3 | Lokale avatar en `CVRFrameDriver` | `FixedUpdate` activeert `PostFixedUpdate` voor alle abonnees in volgorde van aanmelding. `Update` activeert `PostUpdate` en `LateUpdate` activeert `PostLateUpdate`. |

Bij het uitlezen van de uiteindelijke pose van een speler is die volgorde van belang, omdat alleen bij `PostLateUpdate` zowel lokale Avatar IK als Network IK zijn toegepast. Gebeurtenissen na een updatefase zijn ook het juiste moment om de gedeelde toestand te wijzigen als een andere scène die in het volgende frame uitleest.

Voor de meeste scripts speelt de volgorde tussen scènes geen rol. Raadpleeg wanneer een script ervan afhangt ook de [Unity-documentatie over de uitvoeringsvolgorde](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Scriptgebeurtenissen via UnityEvent-koppelingen in de UI [#script-defined-events-reachable-from-unityevent-ui-bindings]

Elke openbare methode van een `WasmBehaviour` kan als doel dienen voor een opgeslagen aanroep van een `UnityEvent`, zoals `Button.onClick` of `Slider.onValueChanged`. Tijdens de build leidt de CCK de opgeslagen aanroep om naar `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, die op zijn beurt een export van de vorm `scripting_call_trigger_script_event*` aanroept. Zie [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md) voor de werking. De tabel toont de ondersteunde argumenttypen.

| Type | Setter | Trigger |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Voor een opgeslagen aanroep zonder argument gebruikt de CCK `TriggerScriptEvent("Method")`.

## Broncode [#source]

| Bron | Inhoud |
| --- | --- |
| `UnityEvents` | Enum van het type long met `[Flags]` en 47 vlaggen die elk één bit voor een Unity-gebeurtenis innemen. |
| `GameEvents` | Enum van het type long met `[Flags]` en 22 vlaggen die elk één bit voor een CVR-spelgebeurtenis innemen. |
| `ScriptEvent` | Enum van het type `int` zonder vlaggen, waarvan de waarden aan `scripting_call_event` worden doorgegeven. Unity-gebeurtenissen hebben de ID’s 0 tot en met 49 en spelgebeurtenissen de ID’s 200 tot en met 221. |
| `WasmRuntimeBehaviour` | De callbacks van Unity op `MonoBehaviour` sturen aanroepen door naar de VM. |
| `WasmVM` | `InitializeEvents`, de `Call*`-methoden per gebeurtenis en de methoden `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` en `CallOnWorldPermissionsChanged`. |

De `*Forwarder`-klassen in `WasmScripting.Proxies` zorgen dat de engine negen Unity-gebeurtenissen kan doorgeven (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` voegt de betrokken componenten alleen toe wanneer ze nodig zijn.

## Verwante onderwerpen [#related]

[Levenscyclus tijdens het uitvoeren](runtime-lifecycle.md) laat zien waar de VM per gebeurtenis de export opzoekt. [Rechten](permissions.md) legt uit waarom een aanroep via een binding vanuit elke afhandelingsfunctie een `WasmAccessDeniedException` kan opleveren. De koppeling tussen UI-elementen en scriptmethoden staat beschreven bij [Omleiding van UnityEvent-aanroepen](unity-events-rewiring.md). De uitvoeringskosten van aanroepen binnen afhandelingsfuncties komen aan bod bij [Prestaties](performance.md).
