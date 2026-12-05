---
title: Mga Event
description: Mga event ng Unity, physics, rendering at CVR na puwedeng tugunan ng WasmBehaviour, mga event na hindi nagti-trigger, at ang pagkakasunod ng pagpapatakbo.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Tumatanggap ng event ang WasmBehaviour kapag may instance method ito na kapangalan ng value sa enum na `UnityEvents` o `GameEvents`. Hinahanap ng build ang mga method na ito gamit ang reflection. Ang mga event na dinefine mo lang ang ipinapadala sa script mo. Stub lang ang anim na event ng Unity, kaya hindi sila nagti-trigger. Nagdagdag ang CVR ng mga event pagkatapos ng bawat phase (`PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`). Tumatakbo ang mga ito kapag natapos na ng lahat ng Unity at CVR script ang katumbas na phase.

## Paano hinahanap ang mga method

Kapag nagbi-build ang CCK, iniisa-isa ng `WasmBuildProcessor.ScanForUnityEvents` at `ScanForGameEvents` ang mga value sa enum na `UnityEvents` at `GameEvents` para maghanap ng method na kapangalan ng bawat isa.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Galing ang code sa `WasmBuildProcessor` (`ScanForUnityEvents`, `ScanForGameEvents`). Pangalan lang ang batayan ng pagtutugma, at nakamarka itong TODO sa source. Nakikita ng scanner ang mga public at private na method. Dahil walang check sa mga type ng parameter, puwedeng makatanggap sa runtime ng maling argument ang method na tama ang pangalan pero mali ang parameter. Sundin nang eksakto ang mga signature sa ibaba.

Nasa bawat `WasmBehaviourInfo.definedEvents` ang bitmask ng mga nahanap na event. Pinagsasama ang `definedGameEvents` ng lahat ng behaviour sa root ng content at nilalagay ito sa `WasmVMAnchor.definedGameEvents`. Sa pag-set up ng VM, nag-subscribe lang ang `WasmVM.InitializeEvents` sa mga delegate ng `WasmGameEvents` na nasa pinagsamang set. Nagkakabit lang ang `WasmRuntimeBehaviour` ng mga component na `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) para sa mga event ng Unity na ini-implement ng behaviour. Walang dagdag na trabaho sa runtime para sa mga event na hindi mo ginagamit.

## Mga event sa lifecycle ng Unity

| Event | Signature | Tala |
| --- | --- | --- |
| `Awake` | `void Awake()` | Bago ang `Start`. |
| `Start` | `void Start()` | Pagkatapos ibalik ang na-serialize na state. |
| `Update` | `void Update()` | Bawat frame. |
| `LateUpdate` | `void LateUpdate()` | Pagkatapos ng mga animation. |
| `FixedUpdate` | `void FixedUpdate()` | Physics step. Sa CVR, nakaayon ang `Time.fixedDeltaTime` sa refresh rate ng display (30 hanggang 144 Hz). Kaya puwedeng mag-iba ang rate, pero pare-pareho ang time step. |
| `OnEnable` | `void OnEnable()` | Kapag na-enable ang behaviour. |
| `OnDisable` | `void OnDisable()` | Kapag na-disable ang behaviour. |
| `OnDestroy` | `void OnDestroy()` | Bago alisin ang behaviour. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Bago kunin ang snapshot ng state. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Pagkatapos ibalik ang state. |

### Mga event pagkatapos ng phase

| Event | Signature | Paglalarawan |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Tumatakbo kapag tapos na ang lahat ng tawag sa `Update` sa Unity at sa scene. |
| `PostLateUpdate` | `void PostLateUpdate()` | Tumatakbo pagkatapos ng lahat ng tawag sa `LateUpdate`, kasama ang lokal na Avatar IK at Network IK. Dito pinakamainam kunin ang huling pose ng manlalaro. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Tumatakbo pagkatapos ng lahat ng tawag sa `FixedUpdate`. |

Dagdag ito ng CVR para makatakbo ang WASM script kapag tapos na ang lahat ng iba pang gawain sa phase. May isang dapat tandaan kapag additive ang mga scene. Nasa [Pagkakasunod ng pagpapatakbo](#execution-order) ang paliwanag.

## Mga event ng physics

| Event | Signature | Tala |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | 3D trigger. Ang `other` ang collider na pumasok. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Bawat frame habang nasa loob. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Bersiyong 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Pagbangga ng mga solid na collider sa 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Bersiyong 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Character controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Mga event sa pag-render

| Event | Signature |
| --- | --- |
| `OnBecameVisible` | `void OnBecameVisible()` |
| `OnBecameInvisible` | `void OnBecameInvisible()` |
| `OnPreCull` | `void OnPreCull()` |
| `OnPreRender` | `void OnPreRender()` |
| `OnPostRender` | `void OnPostRender()` |
| `OnRenderObject` | `void OnRenderObject()` |
| `OnWillRenderObject` | `void OnWillRenderObject()` |
| `OnRenderImage` | `void OnRenderImage(RenderTexture src, RenderTexture dst)` |

## Mga event ng mouse

| Event | Signature |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Kilala ng CCK ang mga pangalang ito, pero walang ipinapadalang ganitong event ang kasalukuyang build ng laro sa anumang uri ng content, sa desktop man o sa VR. Sa component lang na nag-i-implement ng `OnMouse*` ipinapadala ng Unity ang mga mensaheng ito. Sa laro, walang ini-implement na ganoong method ang `WasmScripting.WasmRuntimeBehaviour` (nasa `Assembly-CSharp.dll`) at wala rin itong event forwarder para sa mga iyon. Para tumugon sa pag-click, basahin ang `CVRInput.InteractRight` at `CVRInput.GripRight` at mag-raycast mula sa view (may halimbawa sa [Gabay sa Pag-script ng Prop](prop-scripting.md#raycasting-from-a-prop)). Puwede ka ring gumamit ng `CVRInteractable` o UI na `Button` na tumatawag sa method na may `[ExternallyVisible]`. Tingnan ang [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md).

## Mga event ng animation, audio at transform

| Event | Signature |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Mga event ng manlalaro

Nagti-trigger ang mga ito para sa sinumang manlalarong dumaan sa trigger o bumangga sa object sa loob ng root ng content ng script. Iisa ang argument na natatanggap, kaya walang sinasabi ang event kung aling trigger o collider ang kasali. Kung kailangan mong malaman iyon, gamitin ang `OnTriggerEnter(Collider)` ng Unity sa mismong GameObject ng trigger at i-filter doon ang mga collider ng manlalaro.

| Event | Signature |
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

## Mga event ng prop

Ipinapasa ng mga event ng prop ang handle na `Prop` pati ang `Collider` o `Collision` ng Unity. Makakatulong ito kapag puwedeng dumaan ang isang prop sa ilang trigger sa content mo.

| Event | Signature |
| --- | --- |
| `OnPropSpawned` | `void OnPropSpawned(Prop prop)` |
| `OnPropDespawned` | `void OnPropDespawned(Prop prop)` |
| `OnPropTriggerEnter` | `void OnPropTriggerEnter(Prop prop, Collider other)` |
| `OnPropTriggerStay` | `void OnPropTriggerStay(Prop prop, Collider other)` |
| `OnPropTriggerExit` | `void OnPropTriggerExit(Prop prop, Collider other)` |
| `OnPropCollisionEnter` | `void OnPropCollisionEnter(Prop prop, Collision c)` |
| `OnPropCollisionStay` | `void OnPropCollisionStay(Prop prop, Collision c)` |
| `OnPropCollisionExit` | `void OnPropCollisionExit(Prop prop, Collision c)` |

## Mga event ng portal

| Event | Signature |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Mga event ng networking

| Event | Signature | Tala |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Nagti-trigger kapag nag-ulat ang game server na nagbago ang may-ari (`GSInfoHandler.OnGSInfoUpdate`). Dini-dispatch ito sa pamamagitan ng `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Sa pagpapalit lang ng may-ari ito nagti-trigger. Sa kasalukuyang build ng laro, walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()`, kaya malalaman lang ng script kung sino ang may-ari pagkatapos ng unang pagpapalit. Kung pipili ka ng client na may awtoridad o ipapasa mo ito, sundin ang pattern na gumagamit ng pinakamababang network ID sa [Networking](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Nagti-trigger sa bawat input frame. Dini-dispatch ito sa pamamagitan ng `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`. Bago mag-dispatch, kinokopya ng host ang kasalukuyang `CVRInputStruct` sa guest memory. Sa VM ng world lang binabasa pabalik ng laro ang mga override na itinakda gamit ang `CVRInput.Set*` sa loob ng event na ito. Tingnan ang [CVRInput](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Sa mga VM lang ng world ito nagti-trigger (`gameObject.scene.buildIndex == -1`). Dini-dispatch ito sa pamamagitan ng `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`. Iisang argument ang ipinapasa rito, samantalang listahan ng mga behaviour ang gamit ng iba. Ipinapasa ito ng dispatcher sa guest sa bawat behaviour na nagdefine ng method. |

Ikaw mismo ang mag-subscribe sa `OnReceiveMessage` dahil hindi ito hinahanap batay sa pangalan.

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

Ipinapasa ng host ang mga natatanggap na payload sa guest export na `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`). Mula roon, tinatawag ng shim ang delegate sa itaas. Nasa [Networking](networking.md) ang iba pang detalye.

## Mga event na hindi pinapayagan

Mga stub na walang laman ang `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` at `OnApplicationPause(bool)` sa `WasmScripting.WasmBehaviour`, sa loob ng `#if !CVR_SCRIPTING_ENVIRONMENT`. Nagko-compile ang mga ito sa Unity, pero walang epekto ang pagdefine sa mga ito dahil hindi sila dini-dispatch sa runtime. Gamitin ang `OnEnable`, `OnDisable` at `OnDestroy` bilang mga lifecycle hook.

## Pagkakasunod ng pagpapatakbo

### `[DefaultExecutionOrder]`

Walang epekto ang attribute sa kung kailan tatakbo ang mga script mo kaugnay ng Unity o ng iba pang system ng CVR. Para sa bawat update phase at bawat event sa laro na para sa buong VM, gumagawa ang host ng iisang tawag na dala ang mga handle ng lahat ng aktibong behaviour mula sa isang set na walang takdang ayos. Ang guest runtime ang nagtatakda ng pagkakasunod-sunod ng mga behaviour sa loob ng isang VM, at hindi kasama ang runtime na iyon sa reference source. Kung kailangang mauna ang isang behaviour, ipatawag mo rito ang kasunod na behaviour.

### Mga event pagkatapos ng phase at mga additive na scene

Bawat scene ay may sariling pagkakasunod ng pagpapatakbo sa Unity. Kapag additive ang pag-load ng mga scene, tinatapos muna ng bawat scene ang buong phase nito bago magsimula ang kasunod.

| Ayos | Scene | Tumatakbo |
| --- | --- | --- |
| 1 | Scene ng world (aktibo) | `FixedUpdate`, kasunod ang `Update`, tapos `LateUpdate` |
| 2 | Scene ng mga remote na avatar, prop at portal (additive) | `FixedUpdate`, kasunod ang `Update`, tapos `LateUpdate` |
| 3 | Lokal na avatar at `CVRFrameDriver` | Tiniti-trigger ng `FixedUpdate` ang `PostFixedUpdate` para sa bawat subscriber ayon sa pagkakasunod-sunod ng pag-subscribe, ng `Update` ang `PostUpdate`, at ng `LateUpdate` ang `PostLateUpdate` |

Mahalaga ang ayos na ito kapag kinukuha mo ang huling pose ng isang manlalaro. Sa `PostLateUpdate` lang parehong nailapat na ang lokal na Avatar IK at Network IK. Sa mga event pagkatapos ng phase mo rin dapat baguhin ang shared na state na babasahin ng isa pang scene sa susunod na frame.

Bihirang kailanganin ito ng mga script. Kung mahalaga ang ayos na ito sa script mo, basahin din ang [dokumentasyon ng Unity tungkol sa pagkakasunod ng pagpapatakbo](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Mga event na dinefine sa script at puwedeng tawagin mula sa mga UI binding ng UnityEvent

Puwedeng maging target ng persistent call ang anumang public na method sa `WasmBehaviour`. Halimbawa nito ang persistent call ng `UnityEvent` sa `Button.onClick` o `Slider.onValueChanged`. Sa build, pinapalitan ang persistent call ng `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, na tumatawag sa export na `scripting_call_trigger_script_event*`. Nasa [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md) ang mga detalye. Puwede ang mga sumusunod na type ng argument.

| Type | Setter | Trigger |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Nagiging `TriggerScriptEvent("Method")` ang persistent call na walang argument.

## Source

| Source | Laman |
| --- | --- |
| `UnityEvents` | Enum na long na may 47 flag at `[Flags]`, tig-isang bit para sa bawat event ng Unity. |
| `GameEvents` | Enum na long na may 22 flag at `[Flags]`, tig-isang bit para sa bawat event sa laro ng CVR. |
| `ScriptEvent` | Enum na `int` na walang flag. Ang mga value nito ang ipinapasa sa `scripting_call_event`. ID 0 hanggang 49 ang mga event ng Unity, at 200 hanggang 221 ang mga event sa laro. |
| `WasmRuntimeBehaviour` | Mga callback ng `MonoBehaviour` ng Unity na nagpapasa ng event sa VM. |
| `WasmVM` | `InitializeEvents`, mga method na `Call*` para sa bawat event, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage`, `CallOnWorldPermissionsChanged`. |

Ang mga class na `*Forwarder` sa `WasmScripting.Proxies` ang mga forwarder sa engine para sa siyam na event ng Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay`, `OnWillRenderObject`). Ikinakabit ang mga ito ng `WasmRuntimeBehaviour` kapag kailangan.

## Kaugnay na mga pahina

Ipinapakita ng [Lifecycle sa Runtime](runtime-lifecycle.md) kung saan hinahanap ng VM ang bawat event export. Ipinaliliwanag ng [Mga Pahintulot](permissions.md) kung bakit puwedeng mag-throw ng `WasmAccessDeniedException` ang isang tawag sa binding sa loob ng anumang event. Para ikabit ang mga UI widget sa mga method ng script, tingnan ang [Pag-redirect ng mga Event ng Unity](unity-events-rewiring.md). Para sa gastos ng mga tawag sa loob ng event, basahin ang [Performance](performance.md).
