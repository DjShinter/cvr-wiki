---
title: "Mga Event"
description: "Mga callback sa Lua para sa mga event na ipinapasa mula sa Unity MonoBehaviour at sa laro ng CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Para humawak ng event, gumawa ka ng global function na kapangalan ng event at tatawagin iyon ng laro. May dalawang grupo. Saklaw ng mga event ng laro ang mga manlalaro, avatar, koneksiyon sa instance, prop at paglipat ng VR mode. Ang mga event ng Unity ay ipinapasa mula sa component na `CVRLuaClientBehaviour` at nagti-trigger lang habang aktibo at naka-enable ito.

Kailangang global ang mga event function. Hindi sila matatawag ng ibang script gamit ang `CallGlobalFunction`.

## Laro

### Player events

| Event | Paglalarawan |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Mga argument: [Player](player-api#player)) | Tinatawag kapag sumali sa instance ang isang remote na manlalaro. |
| `OnPlayerLeft(remotePlayer)` <br>(Mga argument: [Player](player-api#player)) | Tinatawag kapag umalis sa instance ang isang remote na manlalaro. |

### Avatar events

| Event | Paglalarawan |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag nag-load ang avatar ng lokal na manlalaro. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag na-clear ang avatar ng lokal na manlalaro. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag nag-load ang avatar ng remote na manlalaro. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag na-clear ang avatar ng remote na manlalaro. |

:::note[Coming in public-nightly]
Simula sa build 27128313 (2026-12-03), mananatiling inactive ang remote na avatar habang hinihintay ng laro ang unang pose at mga setting ng avatar mula sa nagsusuot nito. Saka lang magti-trigger ang `OnRemotePlayerAvatarLoaded` kapag tapos na ang paghihintay. Kung may dumating na buong set ng mga naka-sync na parameter habang naghihintay, susuriin muna ito ng laro laban sa layout ng avatar bago tumakbo ang event. Ia-apply lang ang mga parameter kung tugma ang layout, kaya hindi mo malalaman sa event kung na-sync ang mga ito.
:::

### Instances events

| Event | Paglalarawan |
| --- | --- |
| `OnInstanceConnected()` | Tinatawag kapag kumonekta ka sa isang online na instance. |
| `OnInstanceDisconnected()` | Tinatawag kapag nag-disconnect ka sa isang online na instance. |
| `OnInstanceConnectionLost()` | Tinatawag kapag naputol ang koneksiyon mo sa isang online na instance. |
| `OnInstanceConnectionRecovered()` | Tinatawag kapag bumalik ang koneksiyon sa instance. |

### Spawnable events

| Event | Paglalarawan |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Mga argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Tinatawag kapag may nag-spawn ng spawnable. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Mga argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Tinatawag kapag may nag-delete ng spawnable. |

### VR mode switch events

| Event | Paglalarawan |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Tinatawag sa frame bago mag-initialize ang mga XR loader. Puwede pang pumalya ang paglipat ng mode. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Tinatawag sa frame pagkatapos mag-initialize ang mga XR loader, na ibig sabihing matagumpay ang paglipat. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Tinatawag sa frame kasunod ng pagpalya ng paglipat. |

## Unity

Karamihan sa mga event ng MonoBehaviour ng Unity ay ipinapasa sa Lua script mo. Para humawak ng event, gumawa ng function na kapangalan nito.

### Mga pangkalahatang event

| Event | Paglalarawan |
| --- | --- |
| `Awake()` | Tinatawag habang nilo-load ang isang naka-enable na instance ng script. |
| `Start()` | Tinatawag sa frame kung kailan na-enable ang script, bago ang unang tawag sa alinmang method na `Update`. |
| `Update()` | Tinatawag kada frame kung naka-enable ang script. |
| `FixedUpdate()` | Tinatawag para sa mga kalkulasyon ng physics. |
| `LateUpdate()` | Tinatawag kada frame kung naka-enable ang script. |
| `OnEnable()` | Tinatawag kapag na-enable at naging aktibo ang object. |
| `OnDisable()` | Tinatawag kapag na-disable ang script. |
| `OnDestroy()` | Tinatawag kapag na-destroy ang script. |

:::note
Ibinabatay ng ChilloutVR ang `UnityEngine.Time.fixedDeltaTime` sa target na refresh rate, na nililimitahan sa range na 30 Hz hanggang 144 Hz. Sa OpenXR, refresh rate ng headset ang batayan. Sa ibang mode, target na frame rate ang ginagamit. Kaya nakadepende sa setup ng manlalaro ang bilis ng mga physics update.
:::

### Special execution order events

| Event | Paglalarawan |
| --- | --- |
| `OnPostFixedUpdate()` | Katulad ng `FixedUpdate()`. Tumatakbo ito pagkatapos ng lahat ng ibang Unity event na `FixedUpdate()` sa execution order. |
| `OnPostUpdate()` | Katulad ng `Update()`. Tumatakbo ito pagkatapos ng lahat ng ibang Unity event na `Update()` sa execution order. |
| `OnPostLateUpdate()` | Katulad ng `LateUpdate()`. Tumatakbo ito pagkatapos ng lahat ng ibang Unity event na `LateUpdate()` sa execution order. |

### Mga collision event

| Event | Paglalarawan |
| --- | --- |
| `OnCollisionEnter(collision)` | Tinatawag sa unang pagdikit ng collider o Rigidbody na ito sa isa pang Rigidbody o collider. |
| `OnCollisionStay(collision)` | Tinatawag nang isang beses kada frame para sa bawat collider o Rigidbody na nakadikit sa isa pang collider o Rigidbody. |
| `OnCollisionExit(collision)` | Tinatawag kapag humiwalay ang collider o Rigidbody na ito sa isa pang Rigidbody o collider. |
| `OnCollisionEnter2D(collision)` | Tinatawag kapag dumampi ang papalapit na collider sa collider ng object na ito (2D physics lang). |
| `OnCollisionStay2D(collision)` | Tinatawag kada frame habang nakadikit ang collider ng ibang object sa collider nito (2D physics lang). |
| `OnCollisionExit2D(collision)` | Tinatawag kapag humiwalay ang collider ng ibang object sa collider nito (2D physics lang). |
| `OnControllerColliderHit(hit)` | Tinatawag kapag tumama sa collider ang `CharacterController` ng object na ito habang gumagalaw. |

### Mga trigger event

| Event | Paglalarawan |
| --- | --- |
| `OnTriggerEnter(other)` | Tinatawag kapag bumangga ang isang GameObject sa isa pang GameObject. |
| `OnTriggerStay(other)` | Tinatawag nang isang beses kada physics update para sa bawat ibang collider na nakadikit sa trigger. |
| `OnTriggerExit(other)` | Tinatawag kapag humiwalay ang kabilang collider sa trigger. |
| `OnTriggerEnter2D(collision)` | Tinatawag kapag pumasok ang ibang object sa trigger collider na nakakabit sa object na ito (2D physics lang). |
| `OnTriggerStay2D(collision)` | Tinatawag kada frame habang nasa loob ang ibang object ng trigger collider na nakakabit sa object na ito (2D physics lang). |
| `OnTriggerExit2D(collision)` | Tinatawag kapag lumabas ang ibang object mula sa trigger collider na nakakabit sa object na ito (2D physics lang). |

### Mga event ng mouse

| Event | Paglalarawan |
| --- | --- |
| `OnMouseDown()` | Tinatawag kapag pinindot mo ang mouse button habang nakatapat ang pointer sa Collider. |
| `OnMouseDrag()` | Tinatawag kapag nag-click ka sa Collider at nakapindot pa rin ang mouse button. |
| `OnMouseEnter()` | Tinatawag kapag pumasok ang pointer sa sakop ng Collider. |
| `OnMouseExit()` | Tinatawag kapag umalis ang pointer sa sakop ng Collider. |
| `OnMouseOver()` | Tinatawag kada frame habang nakatapat ang pointer sa Collider. |
| `OnMouseUp()` | Tinatawag kapag binitawan mo ang mouse button. |
| `OnMouseUpAsButton()` | Tinatawag kapag binitawan mo ang mouse button habang nakatapat pa rin ang pointer sa Collider kung saan mo ito pinindot. |

### Mga event ng application

| Event | Paglalarawan |
| --- | --- |
| `OnApplicationQuit()` | Tinatawag bago magsara ang application. |
| `OnApplicationPause(pause)` | Tinatawag kapag nag-pause ang application dahil nawala ang focus nito, o nagpatuloy dahil bumalik ang focus nito. |
| `OnApplicationFocus(focus)` | Tinatawag kapag nakuha o nawalan ng focus ang player. |

### Mga event ng Animator

| Event | Paglalarawan |
| --- | --- |
| `OnAnimatorMove()` | Tinatawag kapag gumalaw ang `Animator`. |
| `OnAnimatorIK(layerIndex)` | Tinatawag para i-set up ang IK (inverse kinematics) ng animation. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Tinatawag kapag pumasok ang Animator sa state na may CCK behaviour na `StateMachineCallbackSender` at nakaturo sa script na ito ang sender. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Tinatawag kapag lumabas ang Animator sa state na iyon. |

Hinahanap ng `StateMachineCallbackSender` ang tatanggap na script gamit ang path na relative sa Animator. Sa mga remote na avatar at mga prop na ibang tao ang nag-spawn, ipinapasa lang nito ang callback kapag naka-off ang option na `localOnly`.

### Mga event ng particle

| Event | Paglalarawan |
| --- | --- |
| `OnParticleCollision(other)` | Tinatawag kapag tumama ang isang particle sa Collider. |
| `OnParticleSystemStopped()` | Tinatawag kapag ubos na ang mga particle sa system at wala nang bagong lalabas. |
| `OnParticleTrigger()` | Tinatawag kapag may mga particle sa Particle System na pasok sa mga kondisyon ng trigger module. |
| `OnParticleUpdateJobScheduled()` | Tinatawag kapag na-schedule na ang built-in na update job ng Particle System. |

### Mga event ng transform

| Event | Paglalarawan |
| --- | --- |
| `OnTransformParentChanged()` | Tinatawag kapag nagbago ang direktang parent ng transform o ang alinmang parent sa itaas nito. |
| `OnTransformChildrenChanged()` | Tinatawag kapag nagbago ang listahan ng mga child ng transform. |
| `OnBeforeTransformParentChanged()` | Tinatawag bago magbago ang parent ng transform. |

### Mga event sa pag-render

| Event | Paglalarawan |
| --- | --- |
| `OnBecameVisible()` | Tinatawag kapag nakita na ng kahit isang camera ang renderer. |
| `OnBecameInvisible()` | Tinatawag kapag wala nang camera na nakakakita sa renderer. |
| `OnWillRenderObject()` | Tinatawag para sa bawat camera kung nakikita ang object at hindi ito UI element. |
| `OnRenderObject()` | Tinatawag pagkatapos i-render ng camera ang scene. |
| `OnPreCull()` | Tinatawag bago mag-cull ang camera sa scene. |
| `OnPreRender()` | Tinatawag bago i-render ng camera ang scene. |
| `OnPostRender()` | Tinatawag kapag tapos nang i-render ng camera ang scene. |
| `OnRenderImage(source, destination)` | Tinatawag kapag tapos nang mag-render ang camera. Dito mo puwedeng baguhin ang huling larawang inilabas ng Camera. |
| `OnDrawRuntimeGizmos()` | Tinatawag kapag gumuguhit ang laro ng mga runtime gizmo. Dito lang gumagana ang mga draw call ng [DebugAPI](./debug-api). |

### Mga event ng Canvas

| Event | Paglalarawan |
| --- | --- |
| `OnCanvasGroupChanged()` | Tinatawag kapag nagbago ang CanvasGroup. |
| `OnRectTransformRemoved()` | Tinatawag kapag inalis ang RectTransform. |
| `OnRectTransformDimensionsChange()` | Tinatawag kapag nagbago ang mga dimension ng RectTransform. |

### Mga event ng joint

| Event | Paglalarawan |
| --- | --- |
| `OnJointBreak(breakForce)` | Tinatawag kapag naputol ang joint na nakakabit sa parehong game object. |
| `OnJointBreak2D(joint)` | Tinatawag kapag naputol ang `Joint2D` na nakakabit sa parehong game object. |