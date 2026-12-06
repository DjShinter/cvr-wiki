---
title: Mga Event
description: Mga event ng Unity, physics, pag-render at CVR na maaaring tugunan ng WasmBehaviour, kasama ang mga event na hindi ipinapadala at ang pagkakasunod ng pagpapatakbo.
tags: [wasm, events]
source: "WasmScripting.Enums (Assembly-CSharp.dll)"
sourceHash: "144d11c680da"
---

Tumatanggap ng event ang WasmBehaviour kung may instance method itong kapangalan ng isang value sa enum na `UnityEvents` o `GameEvents`. Sa build, hinahanap ang mga method na ito gamit ang reflection, kaya mga event lamang na may katumbas na method ang ipinapadala sa script. Mga stub ang anim na event ng Unity kaya hindi kailanman ipinapadala ang mga ito. May mga event din ang CVR pagkatapos ng phase (`PostUpdate`, `PostLateUpdate` at `PostFixedUpdate`), na tumatakbo kapag natapos na ng lahat ng script ng Unity at CVR ang katumbas na phase.

## Pagtukoy sa mga method ng event [#how-detection-works]

Sa pag-build ng CCK, sinusuri ng `WasmBuildProcessor.ScanForUnityEvents` at `ScanForGameEvents` ang bawat value sa enum na `UnityEvents` at `GameEvents` upang maghanap ng method na kapangalan nito.

```csharp
foreach (UnityEvents flag in Enum.GetValues(typeof(UnityEvents))) {
    MethodInfo method = scriptType.GetMethod(flag.ToString(),
        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
    unityEvents = WasmEventUtils.SetEvent(unityEvents, flag, method != null);
}
```

Mula sa `WasmBuildProcessor` (`ScanForUnityEvents` at `ScanForGameEvents`) ang code sa itaas. Gaya ng nakasaad sa TODO sa source, pangalan lamang ang batayan ng pagtutugma. Natutukoy ng scanner ang mga public at private na method, pero hindi nito sinusuri ang mga type ng parameter. Dahil dito, puwedeng makatanggap ang isang method ng mga argument na hindi tugma sa mga parameter nito kahit tama ang pangalan. Gamitin nang eksakto ang mga signature sa ibaba.

Iniimbak ang bitmask ng mga natukoy na event sa bawat `WasmBehaviourInfo.definedEvents`. Pinagsasama naman ang mga `definedGameEvents` ng lahat ng behaviour sa root ng content sa `WasmVMAnchor.definedGameEvents`. Kapag sine-set up ang VM, nagsu-subscribe ang `WasmVM.InitializeEvents` sa mga delegate lamang ng `WasmGameEvents` na kabilang sa pinagsamang set. Nagkakabit naman ang `WasmRuntimeBehaviour` ng mga component na `BaseEventForwarder` (`OnAnimatorIKForwarder`, `OnRenderImageForwarder`, ...) para lamang sa mga event ng Unity na sinusuportahan ng behaviour. Sa ganitong paraan, walang dagdag na trabaho sa runtime para sa mga event na hindi ginagamit.

## Mga event sa lifecycle ng Unity [#unity-lifecycle-events]

| Event | Signature | Mga tala |
| --- | --- | --- |
| `Awake` | `void Awake()` | Tinatawag bago ang `Start`. |
| `Start` | `void Start()` | Tinatawag kapag naibalik na ang na-serialize na state. |
| `Update` | `void Update()` | Tinatawag sa bawat frame. |
| `LateUpdate` | `void LateUpdate()` | Tinatawag pagkalipas ng mga animation. |
| `FixedUpdate` | `void FixedUpdate()` | Tinatawag sa physics step. Inaayon ng CVR ang `Time.fixedDeltaTime` sa refresh rate ng display (30 hanggang 144 Hz), kaya nag-iiba ang rate pero pare-pareho ang time step. |
| `OnEnable` | `void OnEnable()` | Tinatawag sa pag-enable ng behaviour. |
| `OnDisable` | `void OnDisable()` | Tinatawag sa pag-disable ng behaviour. |
| `OnDestroy` | `void OnDestroy()` | Tinatawag bago alisin ang behaviour. |
| `OnBeforeSerialize` | `void OnBeforeSerialize()` | Tinatawag bago kunin ang snapshot ng state. |
| `OnAfterDeserialize` | `void OnAfterDeserialize()` | Tinatawag kapag naibalik na ang state. |

### Mga event pagkatapos ng phase [#post-phase-events]

| Event | Signature | Paglalarawan |
| --- | --- | --- |
| `PostUpdate` | `void PostUpdate()` | Tumatakbo kapag natapos na ang lahat ng tawag sa `Update` sa Unity at sa scene. |
| `PostLateUpdate` | `void PostLateUpdate()` | Tumatakbo kapag tapos na ang lahat ng tawag sa `LateUpdate`, kasama ang lokal na Avatar IK at Network IK, kaya dito pinakamainam kunin ang huling pose ng manlalaro. |
| `PostFixedUpdate` | `void PostFixedUpdate()` | Tumatakbo kapag tapos na ang lahat ng tawag sa `FixedUpdate`. |

Idinagdag ng CVR ang mga event na ito para makakilos ang WASM script kapag tapos na ang lahat ng iba pang gawain sa phase. May isang pagbubukod para sa mga additive na scene na ipinaliliwanag sa [Pagkakasunod ng pagpapatakbo](#execution-order).

## Mga event sa physics [#physics-events]

| Event | Signature | Mga tala |
| --- | --- | --- |
| `OnTriggerEnter` | `void OnTriggerEnter(Collider other)` | Pagpasok sa isang 3D trigger, kung saan `other` ang pumapasok na collider. |
| `OnTriggerStay` | `void OnTriggerStay(Collider other)` | Tinatawag sa bawat frame habang nasa loob ng trigger ang collider. |
| `OnTriggerExit` | `void OnTriggerExit(Collider other)` | |
| `OnTriggerEnter2D` | `void OnTriggerEnter2D(Collider2D other)` | Katumbas na event para sa 2D. |
| `OnTriggerStay2D` | `void OnTriggerStay2D(Collider2D other)` | |
| `OnTriggerExit2D` | `void OnTriggerExit2D(Collider2D other)` | |
| `OnCollisionEnter` | `void OnCollisionEnter(Collision c)` | Pagdikit ng mga solid na collider sa 3D. |
| `OnCollisionStay` | `void OnCollisionStay(Collision c)` | |
| `OnCollisionExit` | `void OnCollisionExit(Collision c)` | |
| `OnCollisionEnter2D` | `void OnCollisionEnter2D(Collision2D c)` | Katumbas na event para sa 2D. |
| `OnCollisionStay2D` | `void OnCollisionStay2D(Collision2D c)` | |
| `OnCollisionExit2D` | `void OnCollisionExit2D(Collision2D c)` | |
| `OnParticleTrigger` | `void OnParticleTrigger()` | |
| `OnParticleCollision` | `void OnParticleCollision(GameObject other)` | |
| `OnControllerColliderHit` | `void OnControllerColliderHit(ControllerColliderHit hit)` | Para sa character controller. |
| `OnJointBreak` | `void OnJointBreak(float breakForce)` | |
| `OnJointBreak2D` | `void OnJointBreak2D(Joint2D brokenJoint)` | |

## Mga event sa pag-render [#rendering-events]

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

## Mga event ng mouse [#mouse-events]

| Event | Signature |
| --- | --- |
| `OnMouseEnter` | `void OnMouseEnter()` |
| `OnMouseOver` | `void OnMouseOver()` |
| `OnMouseExit` | `void OnMouseExit()` |
| `OnMouseDown` | `void OnMouseDown()` |
| `OnMouseUp` | `void OnMouseUp()` |
| `OnMouseUpAsButton` | `void OnMouseUpAsButton()` |
| `OnMouseDrag` | `void OnMouseDrag()` |

Kinikilala ng CCK ang mga pangalang ito, pero hindi ipinapadala ng kasalukuyang build ng laro ang mga event na ito sa anumang uri ng content, sa desktop man o sa VR. Sa component lamang na may katumbas na method ipinapadala ng Unity ang mga mensaheng `OnMouse*`, samantalang walang ganoong method o event forwarder ang `WasmScripting.WasmRuntimeBehaviour` ng laro (nasa `Assembly-CSharp.dll`). Para tumugon sa pag-click, basahin ang `CVRInput.InteractRight` at `CVRInput.GripRight` at mag-raycast mula sa view (tingnan ang [Gabay sa pag-script para sa mga prop](prop-scripting.md#raycasting-from-a-prop)). Puwede ring gumamit ng `CVRInteractable` o ng `Button` sa UI na tumatawag sa isang method na may `[ExternallyVisible]`. Tingnan ang [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md).

## Mga event ng animation, audio at transform [#animation-audio-and-transform-events]

| Event | Signature |
| --- | --- |
| `OnAnimatorMove` | `void OnAnimatorMove()` |
| `OnAnimatorIK` | `void OnAnimatorIK(int layerIndex)` |
| `OnAudioFilterRead` | `void OnAudioFilterRead(float[] data, int channels)` |
| `OnTransformChildrenChanged` | `void OnTransformChildrenChanged()` |
| `OnTransformParentChanged` | `void OnTransformParentChanged()` |

## Mga event ng manlalaro [#player-events]

Ipinapadala ang mga event na ito para sa sinumang manlalarong dumaraan sa mga trigger o bumabangga sa mga object sa loob ng root ng content ng script. Iisang argument lamang ang ipinapasa, kaya hindi matutukoy mula sa event kung aling trigger o collider ang sangkot. Kung kailangan ang detalyeng iyon, gamitin ang `OnTriggerEnter(Collider)` ng Unity sa mismong GameObject ng trigger at i-filter doon ang mga collider upang makuha ang sa manlalaro.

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

## Mga event ng prop [#prop-events]

Sa mga event ng prop, ipinapasa ang handle na `Prop` kasama ang `Collider` o `Collision` ng Unity. Mahalaga ang impormasyong iyon dahil maaaring pumasok ang isang prop sa ilang trigger sa loob ng content.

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

## Mga event ng portal [#portal-events]

| Event | Signature |
| --- | --- |
| `OnPortalCreated` | `void OnPortalCreated(Portal portal)` |
| `OnPortalDestroyed` | `void OnPortalDestroyed(Portal portal)` |

## Mga event sa networking [#networking-events]

| Event | Signature | Mga tala |
| --- | --- | --- |
| `OnInstanceOwnerChange` | `void OnInstanceOwnerChange(Player newOwner)` | Tinatawag kapag nag-ulat ng pagbabago ng may-ari ang isang update mula sa server ng laro (`GSInfoHandler.OnGSInfoUpdate`). Dini-dispatch ang event sa pamamagitan ng `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)`. Sa pagbabago lamang ng may-ari nangyayari ang event, at dahil walang aktuwal na manlalarong ibinabalik ang `Networking.GetInstanceOwner()` sa kasalukuyang build ng laro, hindi matutukoy ng script ang may-ari bago ang unang pagbabago. Para sa pagpili o pagpapalit ng client na may awtoridad, huwag gamitin ang event na ito. Gamitin ang pattern na nakabatay sa pinakamababang network ID sa [Networking](networking.md#authority-patterns). |
| `OnInputReady` | `void OnInputReady()` | Nauulit ang event sa bawat input frame. Dini-dispatch ito sa pamamagitan ng `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)`, at bago iyon ay kinokopya ng host ang kasalukuyang `CVRInputStruct` sa guest memory. Mula lamang sa VM ng world binabasa pabalik ng laro ang mga override na itinakda gamit ang `CVRInput.Set*` sa loob ng event. Tingnan ang [CVR Input](api/cvr-input.md). |
| `OnWorldPermissionsChanged` | `void OnWorldPermissionsChanged()` | Sa mga VM ng world lamang ipinapadala ang event (`gameObject.scene.buildIndex == -1`). Dini-dispatch ito sa pamamagitan ng `CVR_WorldPermissions_OnWorldPermissionsChanged(marshalStructPtr)`, na tumatanggap ng iisang argument sa halip na listahan ng mga behaviour gaya ng sa iba. Mula roon, ipinapasa ng dispatcher sa guest ang event sa bawat behaviour na nagdeklara ng method. |

Kailangang mag-subscribe ang script sa `OnReceiveMessage` dahil hindi hinahanap ang event na ito ayon sa pangalan ng method.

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

Ipinapasa ng host ang mga dumarating na payload sa guest export na `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` (`WasmVM.CallOnReceiveMessage`), saka ito ginagawang tawag ng shim sa delegate na nasa halimbawa sa itaas. Nasa [Networking](networking.md) ang iba pang detalye.

## Mga event na tahasang hindi pinapayagan [#explicitly-disallowed-events]

Mga stub na walang ginagawa ang `OnServerInitialized()`, `OnConnectedToServer()`, `OnGUI()`, `OnApplicationQuit()`, `OnApplicationFocus(bool)` at `OnApplicationPause(bool)` sa `WasmScripting.WasmBehaviour`, sa loob ng `#if !CVR_SCRIPTING_ENVIRONMENT`. Bagaman nako-compile ang mga ito sa Unity, walang epekto ang pagdeklara sa mga ito dahil hindi kailanman dini-dispatch ang mga event na ito sa runtime. Gamitin ang `OnEnable`, `OnDisable` at `OnDestroy` bilang mga hook sa lifecycle.

## Pagkakasunod ng pagpapatakbo [#execution-order]

### `[DefaultExecutionOrder]` [#defaultexecutionorder]

Hindi binabago ng attribute ang kung kailan tatakbo ang mga script kaugnay ng Unity o ng iba pang system ng CVR. Sa bawat update phase at bawat event sa laro na para sa buong VM, iisang tawag ang ipinapadala ng host, dala ang mga handle ng lahat ng aktibong behaviour mula sa set na walang takdang ayos. Sa guest runtime nakasalalay ang pagkakasunod ng mga behaviour sa loob ng iisang VM, at hindi kasama ang runtime na iyon sa source code na pinagbabatayan ng pahinang ito. Kung kailangang mauna ang isang behaviour sa isa pa, ipatawag sa unang behaviour ang pangalawa sa halip na umasa sa pagkakasunod ng pagpapatakbo.

### Mga event pagkatapos ng phase sa mga additive na scene [#post-phase-events-and-additive-scenes]

Itinatakda ng Unity ang pagkakasunod ng pagpapatakbo sa bawat scene. Kapag additive ang pag-load ng mga scene, tinatapos muna ng bawat scene ang buong phase bago magsimula ang kasunod na scene.

| Pagkakasunod | Scene | Mga tawag |
| --- | --- | --- |
| 1 | Aktibong scene ng world | `FixedUpdate`, kasunod ang `Update`, at pagkatapos ay `LateUpdate` |
| 2 | Additive na scene ng mga remote na avatar, prop at portal | `FixedUpdate`, kasunod ang `Update`, at pagkatapos ay `LateUpdate` |
| 3 | Lokal na avatar at `CVRFrameDriver` | Tiniti-trigger ng `FixedUpdate` ang `PostFixedUpdate` para sa bawat subscriber ayon sa pagkakasunod ng pag-subscribe. Tiniti-trigger naman ng `Update` ang `PostUpdate` at ng `LateUpdate` ang `PostLateUpdate`. |

Kapag kinukuha ang huling pose ng manlalaro, mahalaga ang ayos na ito dahil sa `PostLateUpdate` lamang parehong nailapat na ang lokal na Avatar IK at Network IK. Dapat ding gamitin ang mga event pagkatapos ng phase kapag may isusulat sa shared na state na babasahin ng isa sa ibang scene sa susunod na frame.

Sa karamihan ng mga script, hindi na kailangang isaalang-alang ang ayos na ito. Kung mahalaga ito sa script, basahin ang seksiyong ito kasama ng [dokumentasyon ng Unity tungkol sa pagkakasunod ng pagpapatakbo](https://docs.unity3d.com/Manual/ExecutionOrder.html).

## Mga event ng script na tinatawag mula sa UI sa pamamagitan ng UnityEvent [#script-defined-events-reachable-from-unityevent-ui-bindings]

Anumang public na method sa `WasmBehaviour` ay puwedeng maging target ng persistent call ng `UnityEvent` sa Unity, gaya ng tawag mula sa `Button.onClick` o `Slider.onValueChanged`. Sa mismong build, binabago ang persistent call upang dumaan sa `WasmRuntimeBehaviour.TriggerScriptEvent*(...)`, na tumatawag sa export na `scripting_call_trigger_script_event*`. Nasa [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md) ang mga detalye. Sinusuportahan ang mga sumusunod na type ng argument.

| Uri | Setter | Trigger |
| --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject("Method")` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt("Method")` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat("Method")` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString("Method")` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool("Method")` |

Kapag walang argument ang persistent call, nagiging tawag ito sa `TriggerScriptEvent("Method")`.

## Pinagmulan [#source]

| Pinagmulan | Nilalaman |
| --- | --- |
| `UnityEvents` | Enum na long na may 47 flag at `[Flags]`, na naglalaan ng isang bit sa bawat event ng Unity. |
| `GameEvents` | Enum na long na may 22 flag at `[Flags]`, na naglalaan ng isang bit sa bawat event ng laro ng CVR. |
| `ScriptEvent` | Enum na `int` na walang mga flag. Ipinapasa ang mga value nito sa `scripting_call_event`. Nasa ID 0 hanggang 49 ang mga event ng Unity, at nasa 200 hanggang 221 ang mga event ng laro. |
| `WasmRuntimeBehaviour` | Mga callback ng `MonoBehaviour` ng Unity na nagpapasa ng mga tawag sa VM. |
| `WasmVM` | `InitializeEvents`, mga method na `Call*` na nakalaan sa bawat event, `CallGlobalOnPlayerEvent`, `CallOnReceiveMessage` at `CallOnWorldPermissionsChanged`. |

Ang mga class na `*Forwarder` sa `WasmScripting.Proxies` ang mga event forwarder sa panig ng engine para sa siyam na event ng Unity (`OnAnimatorIK`, `OnAnimatorMove`, `OnAudioFilterRead`, `OnCollisionStay`, `OnParticleCollision`, `OnRenderImage`, `OnRenderObject`, `OnTriggerStay` at `OnWillRenderObject`). Ikinakabit ng `WasmRuntimeBehaviour` ang mga ito kapag kailangan.

## Mga kaugnay na pahina [#related]

Inilalarawan sa [Lifecycle ng runtime](runtime-lifecycle.md) kung saan hinahanap ng VM ang export ng bawat event, habang ipinapaliwanag sa [Mga Pahintulot at Pagkontrol sa Access](permissions.md) kung bakit maaaring maglabas ng `WasmAccessDeniedException` ang tawag sa binding sa loob ng anumang event. Para ikonekta ang mga UI widget sa mga method ng script, tingnan ang [Pag-redirect ng mga UnityEvent](unity-events-rewiring.md). Para naman sa epekto sa performance ng mga tawag sa loob ng event, basahin ang [Bilis ng mga WASM script](performance.md).
