---
title: Hændelser
description: De hændelser fra Unity, fysik, rendering og CVR-spillet, som en WasmBehaviour kan håndtere, hvilke hændelser der aldrig udløses, og hvordan kørselsrækkefølgen fungerer.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

En WasmBehaviour modtager en hændelse, når scriptkomponenten har en instansmetode med samme navn som en værdi i enumtypen `UnityEvents` eller `GameEvents`. CCK finder metoderne ved hjælp af refleksion under build, så dit script modtager kun de hændelser, du har defineret metoder til. Seks Unity-hændelser er tomme stubber og udløses aldrig. CVR tilføjer hændelserne `PostUpdate`, `PostLateUpdate` og `PostFixedUpdate`, som kører, når alle Unity- og CVR-scripts har afsluttet den tilsvarende fase.

## Sådan finder CCK hændelsesmetoderne

Når CCK bygger, gennemgår `WasmBuildProcessor.ScanForUnityEvents` og `ScanForGameEvents` enumtyperne `UnityEvents` og `GameEvents` og leder efter en metode med hvert af navnene.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Koden kommer fra `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Opslaget sker kun efter navn, og det er markeret i kildekoden som noget, der mangler at blive løst. CCK finder både offentlige og private metoder, men tjekker ikke parametertyperne. En metode med det rigtige navn og forkerte parametre kan derfor få argumenter af forkerte typer under kørsel. Brug præcis de signaturer, der står nedenfor.

Bitmasken for de fundne hændelser gemmes i `WasmBehaviourInfo.definedEvents` for hver scriptkomponent. `WasmVMAnchor.definedGameEvents` samler alle værdierne fra `definedGameEvents` for scriptkomponenterne på indholdets rodobjekt. Når den virtuelle maskine sættes op, abonnerer `WasmVM.InitializeEvents` kun på de `WasmGameEvents`-delegater, der indgår i den samlede maske. `WasmRuntimeBehaviour` tilføjer kun komponenter af typen `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) for de Unity-hændelser, scriptkomponenten implementerer. Ubrugte hændelser koster intet under kørsel.

## Livscyklushændelser i Unity

| Hændelse | Signatur | Bemærkninger |
| --- | --- | --- |
| `Awake` | `void Awake()` | Før `Start`. |
| `Start` | `void Start()` | Efter den serialiserede tilstand er gendannet. |
| `Update` | `void Update()` | For hvert billede. |
| `LateUpdate` | `void LateUpdate()` | Efter animationerne. |
| `FixedUpdate` | `void FixedUpdate()` | Fysiktrin. I CVR tilpasses `Time.fixedDeltaTime` skærmens opdateringsfrekvens (30 til 144 Hz), så antallet af trin pr. sekund kan variere, mens hvert trin har samme varighed ved en given frekvens. |
| `OnEnable` | `void OnEnable()` | Når scriptkomponenten aktiveres. |
| `OnDisable` | `void OnDisable()` | Når scriptkomponenten deaktiveres. |
| `OnDestroy` | `void OnDestroy()` | Før scriptkomponenten fjernes. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Før tilstanden gemmes. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Efter tilstanden er gendannet. |

### Hændelser efter en opdateringsfase

| Hændelse | Signatur | Beskrivelse |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Kører, når alle `Update`-kald fra Unity og scenen er afsluttet. |
| `PostLateUpdate` | `void PostLateUpdate()` | Kører efter alle `LateUpdate`-kald, herunder lokal Avatar IK og Network IK. Det er det bedste tidspunkt at aflæse en spillers endelige positur. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Kører efter alle `FixedUpdate`-kald. |

CVR har tilføjet de tre hændelser, så et WASM-script kan reagere, når alt andet i fasen er kørt. Når du indlæser flere scener additivt, skal du være opmærksom på den rækkefølge, der er beskrevet under [Kørselsrækkefølge](#execution-order).

## Fysikhændelser

| Hændelse | Signatur | Bemærkninger |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D-trigger. `other` er den collider, der bevæger sig ind i triggerzonen. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | For hvert billede, mens collideren er i triggerzonen. |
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

## Renderingshændelser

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

## Musehændelser

| Hændelse | Signatur |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

CCK genkender navnene, men det nuværende spilbuild sender aldrig disse hændelser i nogen indholdstype, hverken på desktop eller i VR. Unity sender kun `OnMouse*`-beskeder til komponenter, der implementerer dem. Spillets `WasmScripting.WasmRuntimeBehaviour` (i `Assembly-CSharp.dll`) hverken implementerer eller videresender dem. Vil du håndtere klik, kan du læse `CVRInput.InteractRight` og `CVRInput.GripRight` og lave et raycast fra synspunktet (se [Guiden til prop-scripts](prop-scripting.md#raycasting-from-a-prop)). Du kan også bruge en `CVRInteractable` eller en `Button` i brugerfladen, der kalder en metode med `[ExternallyVisible]` (se [Omlægning af Unity-hændelser](unity-events-rewiring.md)).

## Hændelser for animation, lyd og transform

| Hændelse | Signatur |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Spillerhændelser

Disse hændelser udløses for alle spillere, der passerer en trigger eller kolliderer med et objekt under scriptets rodobjekt. Hændelsen får ét argument, så den fortæller dig ikke, hvilken trigger eller collider der var involveret. Hvis du har brug for at vide det, så brug Unitys `OnTriggerEnter(Collider)` på det pågældende triggerobjekt, og filtrer efter spillerens collider dér.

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

## Prop-hændelser

Prop-hændelser giver dig både en `Prop`-reference og Unitys `Collider` eller `Collision`. Det gør det muligt at skelne mellem flere triggere, som en prop kan bevæge sig ind i.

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

## Portalhændelser

| Hændelse | Signatur |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Netværkshændelser

| Hændelse | Signatur | Bemærkninger |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Udløses, når en opdatering fra spilserveren melder om et ejerskifte (`GSInfoHandler.OnGSInfoUpdate`). Sendes via `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Hændelsen kommer kun ved et ejerskifte, og i det nuværende spilbuild returnerer `Networking.GetInstanceOwner()` ingen reel spiller. Scriptet kan derfor først finde ejeren efter det første skifte. Brug ikke hændelsen til at vælge eller overdrage autoritet. [Netværk](networking.md#authority-patterns) viser, hvordan du kan bruge det laveste netværks-id til at vælge den autoritative klient. |
| `OnInputReady` | `void OnInputReady()` | Udløses ved hver inputopdatering. Sendes via `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Før kaldet kopierer værten den aktuelle `CVRInputStruct` til gæstens hukommelse. Spillet læser kun de tilsidesættelser, du laver med `CVRInput.Set*` i hændelsen, tilbage fra verdens virtuelle maskine. Se [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Udløses kun i virtuelle maskiner for verdener (`gameObject.scene.buildIndex == -1`). Sendes via `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)` med ét argument i stedet for listen over scriptkomponenter, som de andre bruger. Gæstens hændelsesfordeler kalder metoden på hver scriptkomponent, der har defineret den. |

CCK finder ikke `OnReceiveMessage` ud fra navnet. Du skal selv abonnere på den.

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

Værten sender indgående datapakker til gæstens eksport `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). Adapteren omsætter det til et kald til delegaten ovenfor. [Netværk](networking.md) gennemgår resten.

## Hændelser, der er slået fra

`OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` og `OnApplicationPause(bool)` er tomme stubber i `WasmScripting.WasmBehaviour` under `#if !CVR_SCRIPTING_ENVIRONMENT`. De kan kompileres i Unity, men kaldes aldrig under kørsel. Brug `OnEnable`, `OnDisable` og `OnDestroy` til at reagere på ændringer i livscyklussen.

## Kørselsrækkefølge

### `[DefaultExecutionOrder]`

Attributten ændrer ikke, hvornår dine scripts kører i forhold til Unity eller andre CVR-systemer. Værten sender hver opdateringsfase og hver spilhændelse, der gælder hele den virtuelle maskine, som ét kald med referencer til alle aktive scriptkomponenter fra en uordnet mængde. Rækkefølgen mellem scriptkomponenter i samme virtuelle maskine bestemmes derfor af gæstens kørselsmiljø, som ikke indgår i referencekoden. Hvis én scriptkomponent skal køre før en anden, så lad den første kalde den anden direkte.

### Hændelser efter en fase ved additivt indlæste scener

Unity håndterer kørselsrækkefølgen for hver scene for sig. Når du indlæser scener additivt, kører hver scene sin fase færdig, før den næste begynder.

| Rækkefølge | Scene | Hvad kører |
| --- | --- | --- |
| 1 | Verdensscenen (aktiv) | `FixedUpdate`, derefter `Update` og til sidst `LateUpdate` |
| 2 | Scenen med andre spilleres avatarer, props og portaler (additivt indlæst) | `FixedUpdate`, derefter `Update` og til sidst `LateUpdate` |
| 3 | Den lokale avatar og `CVRFrameDriver` | `FixedUpdate` udløser `PostFixedUpdate` for hver abonnent (i den rækkefølge, de abonnerede), `Update` udløser `PostUpdate`, og `LateUpdate` udløser `PostLateUpdate` |

Det har betydning, når du aflæser en spillers endelige positur. Først i `PostLateUpdate` er både lokal Avatar IK og Network IK anvendt. Brug også hændelserne efter fasen, hvis du skriver til en fælles tilstand, som en af de andre scener læser ved næste billede.

De fleste scripts behøver ikke tage højde for rækkefølgen. Hvis dit script har brug for det, kan du læse dette afsnit sammen med [Unitys dokumentation om kørselsrækkefølge](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Hændelser, som brugerfladen kan kalde i scriptet via UnityEvent

Enhver offentlig metode på en `WasmBehaviour` kan være mål for et kald til en fast hændelseslytter på en `UnityEvent` i Unity, f.eks. `Button.onClick` eller `Slider.onValueChanged`. Under build omskriver CCK kaldet til `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, som kalder en `scripting_call_trigger_script_event*`-eksport (se [Omlægning af Unity-hændelser](unity-events-rewiring.md)). Tabellen viser de understøttede argumenttyper.

| Type | Skrivemetode | Udløsende kald |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Et kald til en fast hændelseslytter uden argument bliver til `TriggerScriptEvent("Method")`.

## Kilde

| Kilde | Indhold |
| --- | --- |
| `UnityEvents` | Enumtype med `[Flags]`, baseret på long, med 47 flag og én bit pr. Unity-hændelse. |
| `GameEvents` | Enumtype med `[Flags]`, baseret på long, med 22 flag og én bit pr. CVR-spilhændelse. |
| `ScriptEvent` | Enumtype baseret på `int` uden flag. Værdierne sendes til `scripting_call_event`. Unity-hændelser bruger id 0 til 49, og spilhændelser bruger id 200 til 221. |
| `WasmRuntimeBehaviour` | Tilbagekald på Unitys `MonoBehaviour`, som videresender hændelser til den virtuelle maskine. |
| `WasmVM` | `InitializeEvents`, særskilte `Call*`-metoder for hver hændelse, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Klasserne `*Forwarder` i `WasmScripting.Proxies` videresender de ni Unity-hændelser fra spilmotoren (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). `WasmRuntimeBehaviour` tilføjer dem efter behov.

## Se også

[Livscyklus under kørsel](runtime-lifecycle.md) viser, hvor den virtuelle maskine slår hver hændelseseksport op. [Tilladelser](permissions.md) forklarer, hvorfor et bindingskald i en hændelsesmetode kan kaste `WasmAccessDeniedException`. Se [Omlægning af Unity-hændelser](unity-events-rewiring.md), hvis du vil knytte et element i brugerfladen til en scriptmetode, og [Ydeevne](performance.md), hvis du vil vide, hvad kald i hændelsesmetoder koster.
