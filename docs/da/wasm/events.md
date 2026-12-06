---
title: Hændelser
description: WASM-scriptkomponentens Unity-, fysik-, renderings- og spilhændelser, herunder hændelser uden understøttelse og kørselsrækkefølgen i ChilloutVR.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

En WasmBehaviour modtager en hændelse, hvis den har en instansmetode med samme navn som en værdi i enumtypen `UnityEvents` eller `GameEvents`. Under build finder CCK metoderne ved hjælp af refleksion, så scriptet kun modtager de hændelser, det har en metode til. Seks Unity-hændelser findes kun som tomme stubbe og udløses aldrig. CVR har desuden hændelserne `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate`, som først udløses, når alle Unity- og CVR-scripts er færdige med den tilsvarende opdateringsfase.

## Opslag af hændelsesmetoder [#how-detection-works]

Under build leder `WasmBuildProcessor.ScanForUnityEvents` og `ScanForGameEvents` efter en metode for hvert navn i henholdsvis `UnityEvents` og `GameEvents`.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Uddraget viser opslaget i `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Navnet alene afgør, om en metode bliver fundet, og kildekoden markerer det som et åbent punkt. CCK finder både offentlige og private metoder uden at kontrollere parametertyperne, så en metode med det rigtige navn og forkerte parametre kan modtage argumenter, der ikke passer til signaturen. Brug derfor signaturerne nedenfor ordret.

For hver scriptkomponent gemmer CCK de fundne hændelser som en bitmaske i `WasmBehaviourInfo.definedEvents`. Feltet `WasmVMAnchor.definedGameEvents` samler værdierne fra `definedGameEvents` for alle scriptkomponenter på indholdets rodobjekt. Under opsætningen af den virtuelle maskine abonnerer `WasmVM.InitializeEvents` kun på de `WasmGameEvents`-delegater, der er omfattet af den samlede bitmaske. Tilsvarende tilføjer `WasmRuntimeBehaviour` kun komponenter af typen `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) til de Unity-hændelser, som scriptkomponenten implementerer. Hændelser uden en hændelsesmetode bruger derfor ingen ressourcer under kørsel.

## Livscyklushændelser i Unity [#unity-lifecycle-events]

| Hændelse | Signatur | Bemærkninger |
| --- | --- | --- |
| `Awake` | `void Awake()` | Før `Start`. |
| `Start` | `void Start()` | Når den serialiserede tilstand er gendannet. |
| `Update` | `void Update()` | Én gang pr. billede. |
| `LateUpdate` | `void LateUpdate()` | Efter opdatering af animationerne. |
| `FixedUpdate` | `void FixedUpdate()` | Ved hvert fysiktrin. CVR tilpasser `Time.fixedDeltaTime` til skærmens opdateringsfrekvens (30 til 144 Hz), så antallet af trin pr. sekund varierer, mens trinnene har fast varighed ved en given frekvens. |
| `OnEnable` | `void OnEnable()` | Når scriptkomponenten aktiveres. |
| `OnDisable` | `void OnDisable()` | Når scriptkomponenten deaktiveres. |
| `OnDestroy` | `void OnDestroy()` | Før oprydningen. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Før der gemmes et øjebliksbillede af tilstanden. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Når tilstanden er gendannet. |

### Hændelser efter en opdateringsfase [#post-phase-events]

| Hændelse | Signatur | Beskrivelse |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Udløses, når Unity og scenen er færdige med alle `Update`-kald. |
| `PostLateUpdate` | `void PostLateUpdate()` | Udløses efter alle `LateUpdate`-kald, herunder lokal Avatar IK og Network IK, og er derfor det bedste tidspunkt at aflæse en spillers endelige positur. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Udløses, når alle `FixedUpdate`-kald er afsluttet. |

De tre hændelser er CVR's egne og lader et WASM-script køre, når resten af opdateringsfasen er afsluttet. Ved additiv indlæsning afhænger tidspunktet dog af scenernes rækkefølge som beskrevet under [Kørselsrækkefølge](#execution-order).

## Fysikhændelser [#physics-events]

| Hændelse | Signatur | Bemærkninger |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Ved indtræden i en 3D-triggerzone, hvor `other` er den collider, der bevæger sig ind i zonen. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Én gang pr. billede, så længe collideren befinder sig i triggerzonen. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Tilsvarende hændelse for en 2D-trigger. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Ved fysisk kontakt mellem collidere i 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Tilsvarende hændelse for kollisioner i 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Kollisionshændelse fra Character Controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Renderingshændelser [#rendering-events]

| Hændelse | Signatur |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Musehændelser [#mouse-events]

| Hændelse | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK genkender navnene, men i det aktuelle klientbuild modtager WASM-scripts aldrig musehændelser, uanset indholdstype og uanset om spillet kører i skrivebordstilstand eller i VR. Unity sender kun `OnMouse*`-beskeder til komponenter, der implementerer dem. Spillets `WasmScripting.WasmRuntimeBehaviour` (i `Assembly-CSharp.dll`) implementerer ingen af beskederne og har heller ingen komponent til at videresende dem. For at håndtere klik kan scriptet aflæse `CVRInput.InteractRight` og `CVRInput.GripRight` og udføre et raycast fra spillerens synspunkt som beskrevet i vejledningen om [WASM-scripts til props](prop-scripting.md#raycasting-from-a-prop). En anden mulighed er at bruge en `CVRInteractable` eller en `Button` i brugerfladen til at kalde en metode med `[ExternallyVisible]`, som beskrevet under [Omlægning af Unity-hændelser](unity-events-rewiring.md).

## Animations-, lyd- og transformhændelser [#animation-audio-and-transform-events]

| Hændelse | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spillerhændelser [#player-events]

Hændelserne omfatter alle spillere, der bevæger sig gennem en triggerzone eller kolliderer med et objekt under indholdets rodobjekt. Hændelsesmetoden får kun spilleren som argument, så det fremgår ikke, hvilken trigger eller collider der var involveret. Hvis den oplysning er nødvendig, kan du bruge Unitys `OnTriggerEnter(Collider)` på det GameObject, hvor triggeren sidder, og filtrere efter collidere, der tilhører en spiller.

| Hændelse | Signatur |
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

## Hændelser for props [#prop-events]

Ved disse hændelser sender spillet både en reference til `Prop` og Unitys `Collider` eller `Collision` som argumenter, så scriptet kan skelne mellem de forskellige triggere, en prop bevæger sig ind i.

| Hændelse | Signatur |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Portalhændelser [#portal-events]

| Hændelse | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Netværkshændelser [#networking-events]

| Hændelse | Signatur | Bemærkninger |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Når en opdatering fra spilserveren melder om et skift af instansejer (`GSInfoHandler.OnGSInfoUpdate`), sendes hændelsen via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Hændelsen udløses kun ved ejerskifte, og i det aktuelle klientbuild returnerer `Networking.GetInstanceOwner()` ingen gyldig spillerreference, så scriptet kan først identificere ejeren ved det første skifte. Brug ikke hændelsen til at vælge, hvilken klient der styrer tilstanden, eller til at overdrage styringen. Siden om [netværk](networking.md#authority-patterns) viser, hvordan det laveste netværks-id kan bruges til at vælge den styrende klient. |
| `OnInputReady` | `void OnInputReady()` | Værten sender hændelsen ved hver inputopdatering via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Inden hvert kald kopierer værten den aktuelle `CVRInputStruct` til gæstens hukommelse. Hvis hændelsesmetoden ændrer input med `CVRInput.Set*`, læser spillet kun ændringerne tilbage fra den virtuelle maskine for verdenen. Se [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Spillet sender kun hændelsen til virtuelle maskiner for verdener (`gameObject.scene.buildIndex == -1`). Kaldet til `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` har ét argument, mens de øvrige kald får en liste over scriptkomponenter. Gæstens hændelsesfordeler kalder derefter metoden på hver scriptkomponent, der har defineret den. |

CCK finder ikke `OnReceiveMessage` ved opslag efter navn, så scriptet skal selv abonnere på hændelsen.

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

Værten sender indgående nyttedata til den eksporterede gæstefunktion `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). Adapteren modtager kaldet og kalder derefter delegaten ovenfor. Læs mere om beskedforløbet under [Netværk](networking.md).

## Unity-hændelser uden understøttelse [#explicitly-disallowed-events]

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)` findes som tomme stubbe i `WasmScripting.WasmBehaviour` under `#if !CVR_SCRIPTING_ENVIRONMENT`. Metoderne kan kompileres i Unity, men bliver aldrig kaldt under kørsel, så det har ingen virkning at definere dem. Brug `OnEnable`, `OnDisable` og `OnDestroy` til at reagere på ændringer i scriptkomponentens livscyklus.

## Kørselsrækkefølge [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Attributten påvirker ikke, hvornår et script kører i forhold til Unity eller andre CVR-systemer. For hver opdateringsfase og hver spilhændelse, der gælder hele den virtuelle maskine, foretager værten ét kald med referencer til alle aktive scriptkomponenter. Referencerne kommer fra en mængde uden fast rækkefølge, så gæstens kørselsmiljø afgør, hvilken rækkefølge komponenterne kører i inden for samme virtuelle maskine. Det kørselsmiljø fremgår ikke af referencekoden. Lad den første komponent kalde den anden direkte, hvis koden kræver, at komponenterne kører i en bestemt rækkefølge.

### Hændelser efter opdateringsfaser i additivt indlæste scener [#post-phase-events-and-additive-scenes]

Unity håndterer kørselsrækkefølgen særskilt for hver scene. Når scener er indlæst additivt, afslutter hver scene hele sin opdateringsfase, før den næste scene begynder på fasen.

| Rækkefølge | Scene | Kald i scenen |
| --- | --- | --- |
| 1 | Verdensscenen (aktiv) | `FixedUpdate`, derefter `Update` og til sidst `LateUpdate` |
| 2 | Scenen med andre spilleres avatarer, props og portaler (additivt indlæst) | `FixedUpdate`, derefter `Update` og til sidst `LateUpdate` |
| 3 | Den lokale avatar og `CVRFrameDriver` | `FixedUpdate` udløser `PostFixedUpdate` for hver abonnent i den rækkefølge, abonnementerne blev oprettet. `Update` udløser `PostUpdate`, og `LateUpdate` udløser `PostLateUpdate`. |

En spillers endelige positur kan først aflæses i `PostLateUpdate`, hvor både lokal Avatar IK og Network IK er færdige. Hændelserne efter en opdateringsfase er også det rette sted at opdatere en fælles tilstand, som en af de andre scener læser ved næste billede.

Rækkefølgen spiller ingen rolle for de fleste scripts. Hvis den har betydning for dit script, så læs dette afsnit sammen med [Unitys dokumentation om kørselsrækkefølge](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Scripthændelser fra brugerfladen via UnityEvent [#script-defined-events-reachable-from-unityevent-ui-bindings]

Enhver offentlig metode på en `WasmBehaviour` kan knyttes som fast hændelseslytter til en `UnityEvent` som `Button.onClick` eller `Slider.onValueChanged`. Under build omskriver CCK dette kald til `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, som igen kalder den eksporterede funktion `scripting_call_trigger_script_event*`. Fremgangsmåden er beskrevet under [Omlægning af Unity-hændelser](unity-events-rewiring.md), og tabellen nedenfor viser de understøttede argumenttyper.

| Type | Skrivemetode | Udløsende kald |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Hvis kaldet til en fast hændelseslytter ikke har et argument, omskriver CCK det til `TriggerScriptEvent("Method")`.

## Kilde [#source]

| Kilde | Indhold |
| --- | --- |
| `UnityEvents` | Enumtype med `[Flags]` og long som underliggende type. Typen rummer 47 flag, én bit pr. Unity-hændelse. |
| `GameEvents` | Enumtype med `[Flags]` og long som underliggende type. Typen rummer 22 flag, én bit pr. CVR-spilhændelse. |
| `ScriptEvent` | Enumtype baseret på `int` uden flag. Typens værdier sendes til `scripting_call_event`, hvor Unity-hændelser har id 0 til 49, og spilhændelser har id 200 til 221. |
| `WasmRuntimeBehaviour` | Callbacks på Unitys `MonoBehaviour`, der videresender hændelser til den virtuelle maskine. |
| `WasmVM` | Metoden `InitializeEvents`, en særskilt `Call*`-metode for hver hændelse samt `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` og `CallOnWorldPermissionsChanged`. |

I spilmotoren står klasserne `*Forwarder` i `WasmScripting.Proxies` for at videresende ni Unity-hændelser (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`), og `WasmRuntimeBehaviour` tilføjer de relevante komponenter efter behov.

## Relaterede sider [#related]

Under [Kørselsforløb](runtime-lifecycle.md) fremgår det, hvor den virtuelle maskine slår hver eksporteret hændelsesfunktion op, og siden om [tilladelser](permissions.md) forklarer, hvorfor et bindingskald i en hændelsesmetode kan kaste `WasmAccessDeniedException`. Siden om [omlægning af Unity-hændelser](unity-events-rewiring.md) beskriver, hvordan et element i brugerfladen knyttes til en scriptmetode, og under [Ydeevne](performance.md) beskrives omkostningerne ved kald fra hændelsesmetoder.
