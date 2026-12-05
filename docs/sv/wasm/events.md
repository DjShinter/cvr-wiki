---
title: Händelser
description: Vilka händelser från Unity, fysiken, renderingen och CVR som en WasmBehaviour kan hantera, vilka som aldrig skickas och i vilken ordning skripten körs.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

En WasmBehaviour tar emot en händelse om den har en instansmetod med samma namn som ett värde i uppräkningstypen `UnityEvents` eller `GameEvents`. Vid bygget hittar CCK metoderna med reflektion och registrerar bara de händelser du har definierat. Sex Unity-händelser finns som stubbar och skickas aldrig. CVR lägger till händelser efter uppdateringsfaserna (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`). Var och en körs när alla Unity- och CVR-skript är klara med motsvarande fas.

## Så hittar CCK händelsemetoderna

När CCK bygger går `WasmBuildProcessor.ScanForUnityEvents` och `ScanForGameEvents` igenom värdena i `UnityEvents` och `GameEvents` och letar efter en metod med varje namn.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Koden kommer från `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Sökningen går bara på namnet, något som källkoden markerar som en känd TODO. Den hittar både publika och privata metoder och hoppar över kontrollen av parametertyperna. Om metoden har rätt namn och fel parametrar kan den alltså få argument av fel typ vid körtid. Använd exakt de signaturer som visas här.

Bitmasken för de händelser som hittades sparas i `WasmBehaviourInfo.definedEvents` för varje skriptkomponent. I `WasmVMAnchor.definedGameEvents` samlas alla `definedGameEvents` från skriptkomponenterna på innehållsroten. När den virtuella maskinen (VM) startar prenumererar `WasmVM.InitializeEvents` bara på de delegater i `WasmGameEvents` som ingår i den samlade bitmasken. `WasmRuntimeBehaviour` lägger bara till `BaseEventForwarder`-komponenter (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) för de Unity-händelser som skriptkomponenten hanterar. En händelse som du inte använder kostar ingenting vid körtid.

## Unitys livscykelhändelser

| Händelse | Signatur | När den körs |
| --- | --- | --- |
| `Awake` | `void Awake()` | Före `Start`. |
| `Start` | `void Start()` | När det serialiserade tillståndet har återställts. |
| `Update` | `void Update()` | Varje bildruta. |
| `LateUpdate` | `void LateUpdate()` | Efter animationerna. |
| `FixedUpdate` | `void FixedUpdate()` | Vid varje fysiksteg. I CVR anpassas `Time.fixedDeltaTime` till skärmens uppdateringsfrekvens (30 till 144 Hz), så frekvensen varierar medan tidssteget är jämnt. |
| `OnEnable` | `void OnEnable()` | När skriptkomponenten aktiveras. |
| `OnDisable` | `void OnDisable()` | När skriptkomponenten inaktiveras. |
| `OnDestroy` | `void OnDestroy()` | Innan skriptkomponenten städas bort. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Innan en ögonblicksbild av tillståndet sparas. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | När tillståndet har återställts. |

### Händelser efter uppdateringsfaserna

| Händelse | Signatur | Beskrivning |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Körs när alla `Update`-anrop i Unity och scenen har slutförts. |
| `PostLateUpdate` | `void PostLateUpdate()` | Körs efter alla `LateUpdate`-anrop, inklusive lokal Avatar IK och Network IK. Här kan du läsa av spelarens slutliga pose. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Körs efter alla `FixedUpdate`-anrop. |

De här CVR-händelserna låter WASM-skriptet agera när allt annat i fasen är klart. Läs om hur additiva scener påverkar dem under [Körordning](#execution-order).

## Fysikhändelser

| Händelse | Signatur | Anmärkningar |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Utlösare i 3D. `other` är collidern som kommer in i volymen. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Varje bildruta så länge collidern är kvar i volymen. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D-variant. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Fysisk kontakt i 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D-variant. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Unity-komponenten CharacterController. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Renderingshändelser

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

## Mushändelser

| Händelse | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK känner igen de här namnen. Den aktuella spelversionen skickar aldrig händelserna för någon innehållstyp, vare sig i skrivbordsläge eller i VR. Unity skickar `OnMouse*` bara till en komponent som implementerar metoderna. Spelets `WasmScripting.WasmRuntimeBehaviour` (i `Assembly-CSharp.dll`) saknar både metoderna och komponenter som vidarebefordrar de här händelserna. För att hantera klick kan du läsa av `CVRInput.InteractRight` och `CVRInput.GripRight` och göra ett stråltest från vyn. [Guiden till propskript](prop-scripting.md#raycasting-from-a-prop) visar hur. Du kan också använda en `CVRInteractable` eller en `Button` i gränssnittet som anropar en metod märkt med `[ExternallyVisible]`. Se [Omkoppling av Unity-händelser](unity-events-rewiring.md).

## Händelser för animation, ljud och transformkomponenter

| Händelse | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spelarhändelser

De här händelserna skickas när en spelare passerar en utlösare eller kolliderar med ett objekt inom skriptets innehållsrot. De tar bara ett argument, så händelsen anger aldrig vilken utlösare eller collider som var inblandad. Om du behöver veta det använder du Unitys `OnTriggerEnter(Collider)` på själva utlösarens GameObject och filtrerar fram spelarens collider där.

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

## Prophändelser

Prophändelser skickar både handtaget till `Prop` och Unitys `Collider` eller `Collision`. Det gör att du kan skilja mellan utlösarna när en prop går in i flera av dem i ditt innehåll.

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

## Portalhändelser

| Händelse | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Nätverkshändelser

| Händelse | Signatur | Anmärkningar |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Skickas när en uppdatering från spelservern rapporterar att instansägaren har bytts ut (`GSInfoHandler.OnGSInfoUpdate`). Händelsen skickas via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` och bara vid ägarbyte. I den aktuella spelversionen ger `Networking.GetInstanceOwner()` ingen faktisk spelare. Skriptet kan därför få reda på vem som äger instansen först när ägaren byts ut. Om du behöver utse en klient som bestämmer eller lämna över ansvaret, använd metoden med lägst nätverks-ID i [Nätverk](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Skickas varje gång insignalerna uppdateras via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Innan händelsen skickas kopierar värden den aktuella `CVRInputStruct` till modulens minne. Värden som du åsidosätter med `CVRInput.Set*` i händelsen läses bara tillbaka till spelet från världens VM. Se [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Skickas bara för världars VM (`gameObject.scene.buildIndex == -1`). Värden skickar händelsen via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` med ett enda argument. Övriga händelser använder en lista över skriptkomponenter. Modulen skickar sedan händelsen vidare till varje skriptkomponent som definierar metoden. |

Du behöver själv prenumerera på `OnReceiveMessage`, eftersom CCK inte hittar den via namnet.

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

Värden skickar inkommande meddelandedata till modulens export `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). Adaptern anropar sedan delegaten ovan. Läs mer i [Nätverk](networking.md).

## Händelser som uttryckligen är spärrade

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` och `OnApplicationPause(bool)` är tomma stubbar i `WasmScripting.WasmBehaviour` innanför `#if !CVR_SCRIPTING_ENVIRONMENT`. De kompileras i Unity. Eftersom händelserna aldrig skickas vid körtid har det ingen effekt att definiera metoderna. Använd `OnEnable`, `OnDisable` och `OnDestroy` för att reagera på ändringar i livscykeln.

## Körordning

### `[DefaultExecutionOrder]`

Attributet påverkar aldrig när dina skript körs i förhållande till Unity eller andra CVR-system. För varje uppdateringsfas och varje spelhändelse som gäller hela den virtuella maskinen gör värden ett anrop med handtagen till alla aktiva skriptkomponenter. Handtagen hämtas från en oordnad mängd, så körordningen inom en VM bestäms av modulens körmiljö. Källmaterialet beskriver inte den delen. Om en skriptkomponent måste köras före en annan, låt den första anropa den andra direkt.

### Händelser efter uppdateringsfaserna i additiva scener

Unity hanterar körordningen för varje scen för sig. När scener laddas additivt kör varje scen hela fasen innan nästa scen börjar.

| Ordning | Scen | Det här körs |
| --- | --- | --- |
| 1 | Världsscenen (aktiv) | `FixedUpdate`, sedan `Update` och `LateUpdate` |
| 2 | Scenen för fjärrspelares avatarer, props och portaler (additiv) | `FixedUpdate`, sedan `Update` och `LateUpdate` |
| 3 | Den lokala avataren och `CVRFrameDriver` | `FixedUpdate` utlöser `PostFixedUpdate` för varje prenumerant i prenumerationsordning, `Update` utlöser `PostUpdate` och `LateUpdate` utlöser `PostLateUpdate` |

När du läser av en spelares slutliga pose är `PostLateUpdate` den enda händelsen som körs efter att både lokal Avatar IK och Network IK har tillämpats. Händelserna efter uppdateringsfaserna passar också när du ska skriva till ett gemensamt tillstånd som en annan scen läser av i nästa bildruta.

De flesta skript klarar sig utan att ta hänsyn till det här. Om ditt skript behöver göra det kan du läsa [Unitys dokumentation om körordning](https://docs.unity3d.com/Manual/ExecutionOrder.html) tillsammans med det här avsnittet.

## Skriptdefinierade händelser som kan anropas via UnityEvent i gränssnittet

Alla publika metoder på en `WasmBehaviour` kan vara mål för ett beständigt anrop från ett `UnityEvent` i Unity, till exempel `Button.onClick` eller `Slider.onValueChanged`. Vid bygget kopplas det beständiga anropet om till `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, som anropar en export med namnet `scripting_call_trigger_script_event*`. Se [Omkoppling av Unity-händelser](unity-events-rewiring.md) för detaljer. Tabellen visar vilka argumenttyper som stöds.

| Typ | Sättmetod | Utlösande anrop |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Ett beständigt anrop utan argument blir `TriggerScriptEvent("Method")`.

## Källa

| Källa | Innehåll |
| --- | --- |
| `UnityEvents` | En uppräkningstyp med bastypen long och 47 `[Flags]`-flaggor, en bit per Unity-händelse. |
| `GameEvents` | En uppräkningstyp med bastypen long och 22 `[Flags]`-flaggor, en bit per spelhändelse i CVR. |
| `ScriptEvent` | En uppräkningstyp med bastypen `int` utan flaggor. Värdena skickas till `scripting_call_event`. Unity-händelser använder ID 0 till 49 och spelhändelser använder ID 200 till 221. |
| `WasmRuntimeBehaviour` | Återanrop i Unitys `MonoBehaviour` som skickas vidare till den virtuella maskinen. |
| `WasmVM` | `InitializeEvents`, separata `Call*`-metoder för varje händelse, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Klasserna `*Forwarder` i `WasmScripting.Proxies` vidarebefordrar nio händelser från Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` lägger till komponenterna vid behov.

## Läs också

[Modulens livscykel](runtime-lifecycle.md) visar var den virtuella maskinen letar upp exporten för varje händelse. [Behörigheter](permissions.md) förklarar varför ett anrop till en bindning inuti en händelsemetod kan kasta `WasmAccessDeniedException`. I [Omkoppling av Unity-händelser](unity-events-rewiring.md) kan du läsa hur du kopplar gränssnittselement till skriptmetoder. I [Prestanda](performance.md) beskrivs vad anrop inuti händelsemetoder kostar.
