---
title: Hendelser
description: Hendelser en WasmBehaviour kan håndtere fra Unity, fysikken, gjengivelsen og ChilloutVR, med oversikt over hendelser som aldri utløses og reglene for kjørerekkefølge.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

En WasmBehaviour mottar en hendelse hvis den har en instansmetode med samme navn som en verdi i enumen `UnityEvents` eller `GameEvents`. CCK finner metodene ved refleksjon under byggingen, og spillet sender bare hendelser skriptet har en metode for. Seks Unity-hendelser finnes bare som stubber og utløses aldri. ChilloutVR har også egne hendelser, `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate`, som utløses først når alle Unity- og CVR-skript har fullført den tilsvarende fasen.

## Oppslag av hendelsesmetoder under bygging [#how-detection-works]

Under byggingen bruker CCK `WasmBuildProcessor.ScanForUnityEvents` og `ScanForGameEvents` til å lete etter en metode for hvert navn i enumene `UnityEvents` og `GameEvents`.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Utdraget er fra `WasmBuildProcessor` (`ScanForUnityEvents` og `ScanForGameEvents`). Oppslaget bruker bare metodenavnet, noe kildekoden har en TODO-merknad om. CCK finner både offentlige og private metoder, men sjekker ikke parametertypene. En metode med riktig navn og feil signatur kan derfor få argumenter av feil type under kjøring. Bruk signaturene nedenfor nøyaktig som de står.

CCK lagrer bitmasken for hendelsene den fant, i `WasmBehaviourInfo.definedEvents` for hver skriptkomponent og samler `definedGameEvents` fra alle skriptkomponentene på innholdets rotobjekt i `WasmVMAnchor.definedGameEvents`. Når VM-en settes opp, abonnerer `WasmVM.InitializeEvents` bare på `WasmGameEvents`-delegatene i den samlede mengden. Tilsvarende legger `WasmRuntimeBehaviour` bare til `BaseEventForwarder`-komponenter, som `OnAnimatorIKForwarder` og `OnRenderImageForwarder`, for Unity-hendelser skriptkomponenten har en metode for. Hendelser uten metode gir dermed ingen ekstra kostnad under kjøring.

## Livssyklushendelser i Unity [#unity-lifecycle-events]

| Hendelse | Signatur | Merknader |
| --- | --- | --- |
| `Awake` | `void Awake()` | Kjøres før `Start`. |
| `Start` | `void Start()` | Kjøres når den serialiserte tilstanden er gjenopprettet. |
| `Update` | `void Update()` | Kjøres for hvert bilde. |
| `LateUpdate` | `void LateUpdate()` | Kjøres etter at animasjonene er oppdatert. |
| `FixedUpdate` | `void FixedUpdate()` | Kjøres for hvert fysikksteg. ChilloutVR tilpasser `Time.fixedDeltaTime` til skjermens oppdateringsfrekvens (30 til 144 Hz), slik at fysikkfrekvensen kan variere, mens tidssteget er fast ved en gitt frekvens. |
| `OnEnable` | `void OnEnable()` | Ved aktivering av skriptkomponenten. |
| `OnDisable` | `void OnDisable()` | Ved deaktivering av skriptkomponenten. |
| `OnDestroy` | `void OnDestroy()` | Før opprydding. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Før systemet tar et øyeblikksbilde av tilstanden. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Når tilstanden er gjenopprettet. |

### Hendelser etter fullført fase [#post-phase-events]

| Hendelse | Signatur | Beskrivelse |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Kjøres når Unity og alle skriptene i scenen er ferdige med sine `Update`-kall. |
| `PostLateUpdate` | `void PostLateUpdate()` | Kjøres når alle `LateUpdate`-kall er ferdige, inkludert lokal Avatar IK og Network IK. Dette er det beste tidspunktet for å lese spillerens endelige positur. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Kjøres når alle `FixedUpdate`-kall er ferdige. |

Disse hendelsene er spesifikke for ChilloutVR og lar et WASM-skript kjøre når alt annet arbeid i fasen er gjort. Ved additiv scenelasting gjelder en begrensning som er beskrevet under [Kjørerekkefølge](#execution-order).

## Fysikkhendelser [#physics-events]

| Hendelse | Signatur | Merknader |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Triggerhendelse i 3D, der `other` er collideren som kommer inn i triggervolumet. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | For hvert bilde så lenge collideren er inne i triggervolumet. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | 2D-variant. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Fysisk kontakt mellom collidere i 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | 2D-variant. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Treff fra en Character Controller-komponent. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Gjengivelseshendelser [#rendering-events]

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

## Musehendelser [#mouse-events]

| Hendelse | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK kjenner igjen navnene, men i gjeldende spillbuild får ingen innholdstyper disse hendelsene, verken i skrivebordsmodus eller i VR. Unity sender bare `OnMouse*`-meldinger til komponenter som selv implementerer dem. Spillets `WasmScripting.WasmRuntimeBehaviour` i `Assembly-CSharp.dll` implementerer ingen av dem og har ingen videresender for dem. For å håndtere klikk kan du lese `CVRInput.InteractRight` og `CVRInput.GripRight` og gjøre en raycast fra synspunktet, som vist i [Veiledning i propskripting](prop-scripting.md#raycasting-from-a-prop). Du kan også bruke en `CVRInteractable` eller en `Button` i brukergrensesnittet til å kalle en metode merket med `[ExternallyVisible]`, som beskrevet under [Omkobling av Unity-hendelser](unity-events-rewiring.md).

## Animasjons-, lyd- og Transform-hendelser [#animation-audio-and-transform-events]

| Hendelse | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spillerhendelser [#player-events]

Spillet utløser disse hendelsene for enhver spiller som passerer gjennom et triggervolum eller kolliderer med et objekt i hierarkiet under rotobjektet til skriptets innhold. Hendelsen har bare spilleren som argument og oppgir derfor ikke hvilket triggervolum eller hvilken collider det gjelder. Hvis du trenger den opplysningen, bruker du Unitys `OnTriggerEnter(Collider)` på GameObject-et med den aktuelle triggeren og filtrerer på spillerens collider der.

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

## Hendelser for propper [#prop-events]

Skriptet får både `Prop`-håndtaket og Unitys `Collider` eller `Collision`, slik at det kan skille mellom triggervolumene en prop kommer inn i.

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

## Portalhendelser [#portal-events]

| Hendelse | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Nettverkshendelser [#networking-events]

| Hendelse | Signatur | Merknader |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Når en statusoppdatering fra spillserveren melder om et eierskifte (`GSInfoHandler.OnGSInfoUpdate`), sender spillet hendelsen via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Siden hendelsen bare utløses ved eierskifte og `Networking.GetInstanceOwner()` ikke returnerer en faktisk spiller i gjeldende spillbuild, kan skriptet først finne ut hvem som eier instansen ved det første eierskiftet. Unngå å bruke hendelsen til å tildele eller overføre styringsrett. [Nettverk](networking.md#authority-patterns) viser en løsning som bruker den laveste nettverks-ID-en. |
| `OnInputReady` | `void OnInputReady()` | For hvert inndatabilde sender verten hendelsen via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`, etter først å ha kopiert gjeldende `CVRInputStruct` til gjesteminnet. Overstyringer som skriptet setter med `CVRInput.Set*` i denne hendelsen, leser spillet bare tilbake fra verdenens VM. Se [Inndata i CVR](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Gjelder bare VM-er for verdener (`gameObject.scene.buildIndex == -1`). Kallet til `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` tar ett argument og bruker dermed en annen signatur enn de øvrige hendelsene, som får en liste over skriptkomponenter. Gjesten sender hendelsen videre til alle skriptkomponentene som har definert metoden. |

For å motta `OnReceiveMessage` må du abonnere på hendelsen selv, siden den ikke inngår i CCKs oppslag etter metodenavn.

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

Verten leverer innholdet i innkommende meldinger til gjesteeksporten `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` via `WasmVM.CallOnReceiveMessage`, og mellomlaget kaller deretter delegaten i eksemplet. Resten av meldingsflyten er beskrevet under [Nettverk](networking.md).

## Sperrede hendelser [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)` er tomme stubber i `WasmScripting.WasmBehaviour` under `#if !CVR_SCRIPTING_ENVIRONMENT`. Unity kompilerer dem, men spillet sender aldri hendelsene under kjøring, så det har ingen virkning å definere dem. Bruk `OnEnable`, `OnDisable` og `OnDestroy` til å håndtere endringer i skriptkomponentens livssyklus.

## Kjørerekkefølge [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Attributtet kan aldri endre når et skript kjøres i forhold til Unity eller andre systemer i ChilloutVR. For hver oppdateringsfase og hver spillhendelse som gjelder hele VM-en, gjør verten ett kall med håndtakene til alle aktive skriptkomponenter, hentet fra en uordnet mengde. Det er dermed gjestens kjøremiljø som avgjør rekkefølgen i samme VM, og dette kjøremiljøet inngår ikke i kildekoden som ligger til grunn for referansen. Hvis én skriptkomponent må kjøre før en annen, lar du den første kalle den andre direkte.

### Hendelser etter fullført fase ved additiv scenelasting [#post-phase-events-and-additive-scenes]

Unity håndterer kjørerekkefølgen separat for hver scene, så når scener lastes additivt, fullføres hele fasen i én scene før neste scene begynner på den.

| Rekkefølge | Scene | Hva kjøres |
| --- | --- | --- |
| 1 | Verdensscenen (aktiv) | `FixedUpdate` etterfulgt av `Update` og til slutt `LateUpdate` |
| 2 | Scenen for andre spilleres avatarer, propper og portaler (additivt lastet) | `FixedUpdate` etterfulgt av `Update` og til slutt `LateUpdate` |
| 3 | Lokal avatar og `CVRFrameDriver` | `FixedUpdate` utløser `PostFixedUpdate` hos alle abonnentene i den rekkefølgen de abonnerte. `Update` utløser `PostUpdate`, mens `LateUpdate` utløser `PostLateUpdate`. |

Hvis du skal lese en spillers endelige positur, er `PostLateUpdate` det eneste tidspunktet der både lokal Avatar IK og Network IK har virket inn på posituren. Bruk også hendelsene etter fullført fase hvis du skal oppdatere delt tilstand som en annen scene leser i neste bilde.

For de fleste skript spiller denne rekkefølgen ingen rolle. Hvis skriptet ditt avhenger av den, kan du lese dette avsnittet sammen med [Unitys dokumentasjon om kjørerekkefølge](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Skriptdefinerte hendelser med UnityEvent-koblinger [#script-defined-events-reachable-from-unityevent-ui-bindings]

I Unity kan du bruke en hvilken som helst offentlig metode i en `WasmBehaviour` som mål for et vedvarende kall fra en `UnityEvent`, som `Button.onClick` eller `Slider.onValueChanged`. Under byggingen erstatter CCK det vedvarende kallet med `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, som igjen kaller en `scripting_call_trigger_script_event*`-eksport. Fremgangsmåten er beskrevet under [Omkobling av Unity-hendelser](unity-events-rewiring.md). Tabellen viser de støttede argumenttypene.

| Type | Setter | Utløser |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Hvis det vedvarende kallet ikke har noe argument, bruker CCK `TriggerScriptEvent("Method")`.

## Kilder [#source]

| Kilde | Innhold |
| --- | --- |
| `UnityEvents` | Enum med long som underliggende type og `[Flags]`, med 47 flagg og én bit for hver Unity-hendelse. |
| `GameEvents` | Enum med long som underliggende type og `[Flags]`, med 22 flagg og én bit for hver spillhendelse i ChilloutVR. |
| `ScriptEvent` | Enum med `int` som underliggende type, uten flagg. Verdiene sendes til `scripting_call_event`, der ID-ene 0 til 49 gjelder Unity-hendelser og 200 til 221 gjelder spillhendelser. |
| `WasmRuntimeBehaviour` | Callbacker fra Unitys `MonoBehaviour` som formidler hendelser til VM-en. |
| `WasmVM` | `InitializeEvents`, egne `Call*`-metoder for hver hendelse og metodene `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` og `CallOnWorldPermissionsChanged`. |

`*Forwarder`-klassene i `WasmScripting.Proxies` videresender ni hendelser fra Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay` og `OnWillRenderObject`). `WasmRuntimeBehaviour` legger til videresenderne etter behov.

## Se også [#related]

[Livssyklusen til et WASM-skript](runtime-lifecycle.md) viser hvor VM-en slår opp eksporten for hver hendelse, og [Tillatelser](permissions.md) forklarer hvorfor et bindingskall i en hendelsesmetode kan kaste `WasmAccessDeniedException`. Fremgangsmåten for å koble elementer i brukergrensesnittet til skriptmetoder står under [Omkobling av Unity-hendelser](unity-events-rewiring.md), mens [Ytelse](performance.md) beskriver hva kall fra hendelsesmetodene koster.
