---
title: Hendelser
description: Unity-, fysikk-, gjengivelses- og spillhendelser som WasmBehaviour kan håndtere, hvilke hendelser som aldri utløses, og hva som bestemmer kjørerekkefølgen.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

En WasmBehaviour mottar en hendelse når den har en instansmetode med samme navn som en verdi i enumen `UnityEvents` eller `GameEvents`. Under byggingen finner CCK metodene ved refleksjon. Skriptet mottar bare hendelsene du har definert en metode for. Seks Unity-hendelser er stubber og utløses aldri. CVR legger til hendelsene `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate`, som kjøres etter at alle Unity- og CVR-skript er ferdige med den tilsvarende fasen.

## Slik finner CCK hendelsesmetodene

Når CCK bygger, går `WasmBuildProcessor.ScanForUnityEvents` og `ScanForGameEvents` gjennom enumene `UnityEvents` og `GameEvents` og ser etter en metode med hvert av navnene.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Koden er fra `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). CCK ser bare på metodenavnet. Dette er merket som TODO i kildekoden. Både offentlige og private metoder blir funnet. CCK sjekker ikke parametertypene, så en metode med riktig navn og feil parametere kan få argumenter av feil type når den kjøres. Bruk signaturene nedenfor nøyaktig som de står.

Bitmasken for hendelsene som ble funnet, lagres i `WasmBehaviourInfo.definedEvents` for hver skriptkomponent. `definedGameEvents` fra alle skriptkomponentene på innholdsroten samles i `WasmVMAnchor.definedGameEvents`. Når VM-en settes opp, abonnerer `WasmVM.InitializeEvents` bare på `WasmGameEvents`-delegatene i den samlede mengden. `WasmRuntimeBehaviour` legger bare til `BaseEventForwarder`-komponenter (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) for Unity-hendelsene skriptkomponenten implementerer. Hendelser du ikke bruker, koster ingenting mens skriptet kjører.

## Livssyklushendelser i Unity

| Hendelse | Signatur | Merknader |
| --- | --- | --- |
| `Awake` | `void Awake()` | Før `Start`. |
| `Start` | `void Start()` | Etter at den serialiserte tilstanden er gjenopprettet. |
| `Update` | `void Update()` | Hvert bilde. |
| `LateUpdate` | `void LateUpdate()` | Etter animasjonene. |
| `FixedUpdate` | `void FixedUpdate()` | Fysikksteg. I CVR skaleres `Time.fixedDeltaTime` med skjermens oppdateringsfrekvens (30 til 144 Hz). Frekvensen kan dermed variere, mens tidssteget er fast ved en gitt frekvens. |
| `OnEnable` | `void OnEnable()` | Skriptkomponenten aktiveres. |
| `OnDisable` | `void OnDisable()` | Skriptkomponenten deaktiveres. |
| `OnDestroy` | `void OnDestroy()` | Før skriptkomponenten fjernes. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Før det tas et øyeblikksbilde av tilstanden. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Etter at tilstanden er gjenopprettet. |

### Hendelser etter hver fase

| Hendelse | Signatur | Beskrivelse |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Kjøres etter at alle `Update`-kall i Unity og scenen er ferdige. |
| `PostLateUpdate` | `void PostLateUpdate()` | Kjøres etter alle `LateUpdate`-kall, inkludert lokal Avatar IK og Network IK. Her bør du lese spillerens endelige positur. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Kjøres etter alle `FixedUpdate`-kall. |

Dette er egne CVR-hendelser som lar et WASM-skript kjøre etter at resten av fasen er ferdig. Se [Kjørerekkefølge](#execution-order) for hvordan dette fungerer når flere scener er lastet inn samtidig.

## Fysikkhendelser

| Hendelse | Signatur | Merknader |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D-trigger. `other` er kollidereren som kommer inn. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Hvert bilde så lenge kollidereren er innenfor. |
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
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character Controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Gjengivelseshendelser

| Hendelse | Signatur |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Musehendelser

| Hendelse | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK kjenner igjen navnene, men gjeldende spillbygg sender ingen av disse hendelsene i noen innholdstype, verken i skrivebordsmodus eller i VR. Unity leverer bare `OnMouse*`-meldinger til komponenter som implementerer dem. Spillets `WasmScripting.WasmRuntimeBehaviour` (i `Assembly-CSharp.dll`) implementerer ingen av dem og har heller ingen komponent som videresender dem. For å håndtere klikk kan du lese `CVRInput.InteractRight` og `CVRInput.GripRight` og kaste en stråle fra synspunktet (se [skripting for rekvisitter](prop-scripting.md#raycasting-from-a-prop)). Du kan også bruke en `CVRInteractable` eller en `Button` i brukergrensesnittet som kaller en metode merket med `[ExternallyVisible]` (se [omkobling av Unity-hendelser](unity-events-rewiring.md)).

## Animasjons-, lyd- og Transform-hendelser

| Hendelse | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spillerhendelser

Hendelsene utløses for alle spillere som passerer gjennom triggervolumer eller kolliderer med objekter under skriptets innholdsrot. De tar bare ett argument, så hendelsen forteller deg ikke hvilket triggervolum eller hvilken kolliderer det gjaldt. Hvis du trenger å vite det, bruker du Unitys `OnTriggerEnter(Collider)` på det aktuelle triggerobjektet og filtrerer på spillerens kolliderer der.

| Hendelse | Signatur |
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

## Rekvisitthendelser

Rekvisitthendelser sender både `Prop`-håndtaket og Unitys `Collider` eller `Collision`. Dermed kan du skille mellom de ulike triggervolumene en rekvisitt kan komme inn i.

| Hendelse | Signatur |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Portalhendelser

| Hendelse | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Nettverkshendelser

| Hendelse | Signatur | Merknader |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Utløses når en oppdatering fra spillserveren melder om et eierskifte (`GSInfoHandler.OnGSInfoUpdate`). Sendes via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Den utløses bare ved eierskifte, og i gjeldende spillbygg gir `Networking.GetInstanceOwner()` ingen faktisk spiller. Skriptet kan dermed ikke vite hvem eieren er før det første eierskiftet. Unngå å bruke hendelsen til å velge eller overføre myndighet. [Nettverk](networking.md#authority-patterns) viser hvordan du bruker den laveste nettverks-ID-en. |
| `OnInputReady` | `void OnInputReady()` | Utløses for hvert inndatabilde. Sendes via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Før kallet kopierer verten gjeldende `CVRInputStruct` til gjesteminnet. Overstyringer som settes med `CVRInput.Set*` i hendelsen, leses bare tilbake i spillet for verdens VM. Se [Inndata i CVR](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Utløses bare i verdens-VM-er (`gameObject.scene.buildIndex == -1`). Sendes via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` med ett argument. De andre hendelsene bruker en liste over skriptkomponenter. Gjesten videresender hendelsen til alle skriptkomponenter som har definert metoden. |

CCK finner ingen hendelsesmetode for `OnReceiveMessage` ut fra navnet. Du må abonnere på hendelsen selv.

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

Verten sender innkommende meldingsdata til gjesteeksporten `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), og mellomlaget gjør det om til et kall til delegaten ovenfor. Se [Nettverk](networking.md) for resten av mekanismen.

## Hendelser som er sperret

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)` er tomme stubber i `WasmScripting.WasmBehaviour`, innenfor `#if !CVR_SCRIPTING_ENVIRONMENT`. De kompilerer i Unity, men sendes aldri mens skriptet kjører. Bruk `OnEnable`, `OnDisable` og `OnDestroy` for å reagere på endringer i livssyklusen.

## Kjørerekkefølge

### `[DefaultExecutionOrder]`

Attributtet påvirker aldri når skriptene dine kjøres i forhold til Unity eller andre CVR-systemer. Verten sender hver oppdateringsfase og hver spillhendelse som gjelder hele VM-en, i ett kall med håndtakene til alle aktive skriptkomponenter. Håndtakene hentes fra en uordnet mengde. Gjestens kjøremiljø avgjør dermed rekkefølgen mellom skriptkomponentene i samme VM, og dette er ikke en del av referansekildene. Hvis én skriptkomponent må kjøre før en annen, lar du den første kalle den andre.

### Hendelser etter hver fase ved additiv scenelasting

Unity håndterer kjørerekkefølgen per scene. Når du laster scener additivt, gjør hver scene ferdig hele fasen før neste scene begynner på den.

| Rekkefølge | Scene | Hva kjøres |
| --- | --- | --- |
| 1 | Verdensscenen (aktiv) | `FixedUpdate`, deretter `Update`, så `LateUpdate` |
| 2 | Scenen for andre spilleres avatarer, rekvisitter og portaler (additiv) | `FixedUpdate`, deretter `Update`, så `LateUpdate` |
| 3 | Lokal avatar og `CVRFrameDriver` | `FixedUpdate` utløser `PostFixedUpdate` for hver abonnent i abonnementsrekkefølge, `Update` utløser `PostUpdate`, og `LateUpdate` utløser `PostLateUpdate` |

Dette er viktig når du skal lese en spillers endelige positur, fordi `PostLateUpdate` er det eneste stedet der både lokal Avatar IK og Network IK er ferdige. Hendelsene etter hver fase egner seg også når du skriver til en delt tilstand som en av de andre scenene leser i neste bilde.

De fleste skript trenger ikke å ta hensyn til dette. Hvis ditt skript gjør det, kan du lese [Unitys dokumentasjon om kjørerekkefølge](https://docs.unity3d.com/Manual/ExecutionOrder.html) sammen med denne delen.

## Skriptdefinerte hendelser du kan koble til med UnityEvent

Enhver offentlig metode i en `WasmBehaviour` kan være målet for et vedvarende kall fra en `UnityEvent` i Unity, for eksempel `Button.onClick` eller `Slider.onValueChanged`. Under byggingen skrives det vedvarende kallet om til `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, som kaller en `scripting_call_trigger_script_event*`-eksport (se [omkobling av Unity-hendelser](unity-events-rewiring.md)). Tabellen viser hvilke argumenttyper som støttes.

| Type | Setter | Utløser |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Et vedvarende kall uten argument blir til `TriggerScriptEvent("Method")`.

## Kilder

| Kilde | Innhold |
| --- | --- |
| `UnityEvents` | Enum av typen long med 47 `[Flags]`-flagg, én bit per Unity-hendelse. |
| `GameEvents` | Enum av typen long med 22 `[Flags]`-flagg, én bit per CVR-spillhendelse. |
| `ScriptEvent` | Enum av typen `int` uten flagg, med verdiene som sendes til `scripting_call_event`. Unity-hendelser bruker ID-ene 0 til 49 og spillhendelser 200 til 221. |
| `WasmRuntimeBehaviour` | Tilbakekall fra Unitys `MonoBehaviour` som videresendes til VM-en. |
| `WasmVM` | `InitializeEvents`, `Call*`-metoder for hver hendelse, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

`*Forwarder`-klassene i `WasmScripting.Proxies` videresender ni Unity-hendelser fra spillmotoren (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` legger dem til etter behov.

## Se også

[Livsløp ved kjøring](runtime-lifecycle.md) viser hvor VM-en slår opp eksporten for hver hendelse. [Tillatelser](permissions.md) forklarer hvorfor et bindingskall i en hendelsesmetode kan gi `WasmAccessDeniedException`. Se [omkobling av Unity-hendelser](unity-events-rewiring.md) for hvordan du kobler elementer i brukergrensesnittet til skriptmetoder, og [ytelse](performance.md) for hva kall i hendelsesmetoder koster.
