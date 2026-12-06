---
title: Händelser
description: Händelser från Unity, fysiken, renderingen och CVR som en WasmBehaviour kan hantera, händelser som aldrig utlöses och körordningen för skript.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

En skriptkomponent av typen WasmBehaviour tar emot en händelse om en av dess instansmetoder har samma namn som ett värde i uppräkningstypen `UnityEvents` eller `GameEvents`. CCK hittar metoderna med reflektion vid bygget, så skriptet får bara de händelser som det har en motsvarande metod för. Sex Unity-händelser har tomma stubbar och utlöses aldrig. CVR lägger till egna händelser efter uppdateringsfaserna (`PostUpdate`, `PostLateUpdate` och `PostFixedUpdate`). De körs först när samtliga Unity- och CVR-skript har slutfört motsvarande fas.

## Identifiering av händelsemetoder [#how-detection-works]

Vid bygget går CCK:s `WasmBuildProcessor.ScanForUnityEvents` och `ScanForGameEvents` igenom uppräkningstyperna `UnityEvents` och `GameEvents`. För varje värde söker de efter en metod med motsvarande namn.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Koden kommer från `WasmBuildProcessor` (`ScanForUnityEvents` och `ScanForGameEvents`). Både publika och privata metoder hittas, men sökningen jämför bara namnen. Källkoden markerar det som en känd TODO. Eftersom sökningen inte kontrollerar parametertyperna kan en metod med rätt namn och fel parametrar få argument av fel typ när den anropas. Signaturerna måste därför överensstämma exakt med tabellerna nedan.

För varje skriptkomponent sparas en bitmask med de identifierade händelserna i `WasmBehaviourInfo.definedEvents`. I `WasmVMAnchor.definedGameEvents` lagras den kombinerade bitmasken av `definedGameEvents` från samtliga skriptkomponenter på innehållets rotobjekt. När den virtuella maskinen (VM) initieras prenumererar `WasmVM.InitializeEvents` bara på de delegater i `WasmGameEvents` som ingår i den kombinerade bitmasken. På motsvarande sätt lägger `WasmRuntimeBehaviour` bara till `BaseEventForwarder`-komponenter (`OnAnimatorIKForwarder`, `OnRenderImageForwarder` med flera) för de Unity-händelser som skriptkomponenten implementerar. Oanvända händelser medför därför ingen belastning när skriptet körs.

## Unitys livscykelhändelser [#unity-lifecycle-events]

| Händelse | Signatur | Tidpunkt |
| --- | --- | --- |
| `Awake` | `void Awake()` | Körs innan `Start` anropas. |
| `Start` | `void Start()` | Efter återställning av det serialiserade tillståndet. |
| `Update` | `void Update()` | En gång per bildruta. |
| `LateUpdate` | `void LateUpdate()` | När animationerna har uppdaterats. |
| `FixedUpdate` | `void FixedUpdate()` | Vid varje fysiksteg. CVR anpassar `Time.fixedDeltaTime` efter skärmens uppdateringsfrekvens (30 till 144 Hz), så fysikstegen kan köras olika ofta men tidssteget är jämnt. |
| `OnEnable` | `void OnEnable()` | Vid aktivering av skriptkomponenten. |
| `OnDisable` | `void OnDisable()` | Vid inaktivering av skriptkomponenten. |
| `OnDestroy` | `void OnDestroy()` | Före avvecklingen. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Innan en ögonblicksbild tas av tillståndet. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Efter återställning av tillståndet. |

### Händelser efter uppdateringsfaserna [#post-phase-events]

| Händelse | Signatur | Beskrivning |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Körs när alla anrop till `Update` i Unity och i scenen är klara. |
| `PostLateUpdate` | `void PostLateUpdate()` | Körs när alla anrop till `LateUpdate` är klara, även de för lokal Avatar IK och Network IK. Händelsen lämpar sig bäst för att läsa av spelarens slutliga pose. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Körs när alla anrop till `FixedUpdate` är klara. |

Med de här CVR-specifika händelserna kan ett WASM-skript agera efter allt annat i en uppdateringsfas. Avsnittet [Körordning](#execution-order) beskriver vad som gäller för additiva scener.

## Fysikhändelser [#physics-events]

| Händelse | Signatur | Beskrivning |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Utlösare i 3D, där `other` är collidern som kommer in i utlösarens volym. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | En gång per bildruta så länge collidern befinner sig i volymen. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Motsvarande händelse för utlösare i 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Fysisk kontakt mellan colliders i 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Motsvarande händelse för fysisk kontakt i 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Gäller Unity-komponenten Character Controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Renderingshändelser [#rendering-events]

| Händelse | Signatur |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Mushändelser [#mouse-events]

| Händelse | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK känner igen namnen, men i den aktuella spelbuilden skickas mushändelserna aldrig, oavsett innehållstyp och oavsett om spelet körs i skrivbordsläge eller VR. Unity skickar `OnMouse*` bara till komponenter som implementerar metoderna. Spelets `WasmScripting.WasmRuntimeBehaviour` i `Assembly-CSharp.dll` saknar både metoderna och komponenter som vidarebefordrar de här händelserna. Klick kan i stället hanteras genom att skriptet läser av `CVRInput.InteractRight` och `CVRInput.GripRight` och gör ett stråltest från vyn, enligt [Guide till propskript](prop-scripting.md#raycasting-from-a-prop). En `CVRInteractable` eller en `Button` i gränssnittet kan också anropa en metod märkt med `[ExternallyVisible]`. Den kopplingen beskrivs i [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Händelser för animation, ljud och Transform [#animation-audio-and-transform-events]

| Händelse | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spelarhändelser [#player-events]

Händelserna utlöses när vilken spelare som helst passerar en utlösare eller kolliderar med ett objekt under rotobjektet för skriptets innehåll. Eftersom händelserna bara tar ett argument framgår det inte vilken utlösare eller collider som berörs. För att skilja dem åt kan skriptet använda Unitys `OnTriggerEnter(Collider)` på utlösarens eget GameObject och där filtrera fram spelarens collider.

| Händelse | Signatur |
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

## Prophändelser [#prop-events]

Prophändelser skickar både handtaget till `Prop` och Unitys `Collider` eller `Collision` som argument. Det gör det möjligt att skilja utlösarna åt när samma prop passerar flera av dem i innehållet.

| Händelse | Signatur |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Portalhändelser [#portal-events]

| Händelse | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Nätverkshändelser [#networking-events]

| Händelse | Signatur | Beskrivning |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Utlöses när en informationsuppdatering från spelservern anger att instansen har bytt ägare (`GSInfoHandler.OnGSInfoUpdate`) och skickas via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Händelsen utlöses bara vid ägarbyte, och i den aktuella spelbuilden returnerar `Networking.GetInstanceOwner()` ingen faktisk spelare. Skriptet kan därför inte avgöra vem som äger instansen före det första ägarbytet. För att tilldela eller överlåta skrivrätt används i stället mönstret med lägst nätverks-ID i [Nätverk](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Utlöses vid varje uppdatering av insignalerna och skickas via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Först kopierar värden den aktuella `CVRInputStruct` till modulens minne. Värden som händelsehanteraren åsidosätter med `CVRInput.Set*` läses bara tillbaka till spelet från världens VM. Se [CVR:s insignaler](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Utlöses bara för virtuella maskiner i världar (`gameObject.scene.buildIndex == -1`). Värden skickar händelsen via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` med ett enda argument, medan de andra händelserna använder en lista över skriptkomponenter. Modulen skickar sedan händelsen vidare till varje skriptkomponent som definierar metoden. |

Skriptet måste prenumerera uttryckligen på `OnReceiveMessage`, eftersom CCK inte hittar händelsen via namnet.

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

Värden skickar inkommande meddelandedata till modulens export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), varefter adaptern anropar delegaten i exemplet. Övriga delar beskrivs i [Nätverk](networking.md).

## Spärrade händelser [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` och `OnApplicationPause(bool)` är tomma stubbar i `WasmScripting.WasmBehaviour` under `#if !CVR_SCRIPTING_ENVIRONMENT`. De går att kompilera i Unity, men eftersom händelserna aldrig skickas när spelet körs har det ingen effekt att definiera metoderna. Skriptet kan i stället reagera på ändringar i livscykeln med `OnEnable`, `OnDisable` och `OnDestroy`.

## Körordning [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Attributet ändrar aldrig när skripten körs i förhållande till Unity eller andra CVR-system. För varje uppdateringsfas och varje spelhändelse som gäller hela den virtuella maskinen gör värden ett enda anrop med handtagen till alla aktiva skriptkomponenter. Eftersom handtagen kommer från en oordnad mängd avgör modulens körmiljö i vilken ordning komponenterna körs inom samma VM. Källorna som referensen bygger på omfattar inte körmiljön. Om en skriptkomponent behöver köras före en annan får den första anropa den andra direkt, så att logiken inte blir beroende av körordningen.

### Additiva scener och händelser efter uppdateringsfaserna [#post-phase-events-and-additive-scenes]

Unity tillämpar körordningen separat för varje scen. När scener läses in additivt slutför varje scen hela fasen innan nästa scen påbörjar den.

| Ordning | Scen | Anrop |
| --- | --- | --- |
| 1 | Världens scen (aktiv) | `FixedUpdate`, följt av `Update` och därefter `LateUpdate` |
| 2 | Scenen för andra spelares avatarer, props och portaler (additiv) | `FixedUpdate`, följt av `Update` och därefter `LateUpdate` |
| 3 | Den lokala avataren och `CVRFrameDriver` | `FixedUpdate` utlöser `PostFixedUpdate` för alla prenumeranter i den ordning de började prenumerera. `Update` utlöser `PostUpdate` och `LateUpdate` utlöser `PostLateUpdate`. |

`PostLateUpdate` är den enda händelsen där spelarens slutliga pose kan läsas av efter att både lokal Avatar IK och Network IK har tillämpats. Händelserna efter uppdateringsfaserna lämpar sig även för att skriva till ett delat tillstånd som en annan scen läser i nästa bildruta.

De flesta skript behöver inte ta hänsyn till ordningen mellan scenerna. För skript där den spelar roll kompletterar [Unitys dokumentation om körordning](https://docs.unity3d.com/Manual/ExecutionOrder.html) det här avsnittet.

## Skriptdefinierade händelser via gränssnittet [#script-defined-events-reachable-from-unityevent-ui-bindings]

Vilken publik metod som helst på en `WasmBehaviour` kan vara mål för ett beständigt anrop från en händelse av typen `UnityEvent`, till exempel `Button.onClick` eller `Slider.onValueChanged`. Vid bygget kopplas anropet om till `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, som i sin tur anropar en export med namnet `scripting_call_trigger_script_event*`. Mer om kopplingen finns i [Omkoppling av Unity-händelser](unity-events-rewiring.md). Tabellen anger vilka argumenttyper som stöds.

| Typ | Skrivmetod | Utlösarmetod |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

När det beständiga anropet saknar argument kopplas det om till `TriggerScriptEvent("Method")`.

## Källa [#source]

| Källa | Innehåll |
| --- | --- |
| `UnityEvents` | Uppräkningstyp med bastypen long och attributet `[Flags]`. De 47 flaggorna upptar en bit per Unity-händelse. |
| `GameEvents` | Uppräkningstyp med bastypen long och attributet `[Flags]`. De 22 flaggorna upptar en bit per spelhändelse i CVR. |
| `ScriptEvent` | Uppräkningstyp utan flaggor med bastypen `int`. Värdena som skickas till `scripting_call_event` ligger i intervallen 0 till 49 för Unity-händelser och 200 till 221 för spelhändelser. |
| `WasmRuntimeBehaviour` | Återanrop i Unitys `MonoBehaviour` som leder vidare till den virtuella maskinen. |
| `WasmVM` | `InitializeEvents`, en `Call*`-metod per händelse samt `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` och `CallOnWorldPermissionsChanged`. |

På spelsidan vidarebefordrar klasserna `*Forwarder` i `WasmScripting.Proxies` nio Unity-händelser (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay` och `OnWillRenderObject`). `WasmRuntimeBehaviour` lägger till de komponenterna vid behov.

## Vidare läsning [#related]

[Modulens livscykel](runtime-lifecycle.md) visar var den virtuella maskinen slår upp respektive händelseexport, och [Behörigheter](permissions.md) förklarar varför ett bindningsanrop i en händelsehanterare kan kasta `WasmAccessDeniedException`. Kopplingen mellan gränssnittselement och skriptmetoder beskrivs i [Omkoppling av Unity-händelser](unity-events-rewiring.md), medan [Prestanda](performance.md) tar upp kostnaden för anrop från händelsehanterare.
