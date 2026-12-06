---
title: "Mga Event"
description: "Mga callback sa Lua para sa mga event na nagmumula sa Unity MonoBehaviour at sa mismong laro ng CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Upang makatugon ang Lua script sa isang event, kailangang may global na function itong kapangalan ng event, dahil iyon ang tatawagin ng laro. Saklaw ng mga event ng laro ang mga manlalaro, avatar, koneksiyon sa instance, prop at pagpapalit ng VR mode. Mula naman sa component na `CVRLuaClientBehaviour` ang mga event ng Unity, na ipinapasa lamang habang aktibo at naka-enable ang component.

Kailangang global ang mga function ng event at hindi maaaring tawagin ng ibang script ang mga ito sa pamamagitan ng `CallGlobalFunction`.

## Mga event ng laro [#game]

### Mga event ng manlalaro [#player-events]

| Event | Paglalarawan |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Mga argument: [Player](player-api#player)) | Tinatawag sa pagsali ng isang remote na manlalaro sa instance. |
| `OnPlayerLeft(remotePlayer)` <br>(Mga argument: [Player](player-api#player)) | Tinatawag sa pag-alis ng isang remote na manlalaro sa instance. |

### Mga event ng avatar [#avatar-events]

| Event | Paglalarawan |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag na-load na ang avatar ng lokal na manlalaro. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag naalis ang avatar ng lokal na manlalaro. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag na-load na ang avatar ng isang remote na manlalaro. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag naalis ang avatar ng isang remote na manlalaro. |

:::note[Mga paparating na pagbabago sa public-nightly]
Mula sa build 27128313 (2026-12-03), kung hinihintay pa ng laro ang unang pose ng gumagamit ng remote na avatar at ang mga setting ng avatar, mananatiling inactive ang avatar at saka lamang magti-trigger ang `OnRemotePlayerAvatarLoaded` kapag tapos na ang paghihintay. Kung may dumating na kumpletong set ng mga naka-sync na parameter sa panahong iyon, susuriin muna ng laro kung tugma ito sa layout ng avatar bago tumakbo ang event. Ilalapat lamang ang mga parameter kung tugma ang mga ito, kaya hindi matitiyak mula sa event kung na-sync ang mga parameter.
:::

### Mga event ng instance [#instances-events]

| Event | Paglalarawan |
| --- | --- |
| `OnInstanceConnected()` | Tinatawag kapag nakakonekta na ang lokal na manlalaro sa isang online na instance. |
| `OnInstanceDisconnected()` | Tinatawag kapag nag-disconnect ang lokal na manlalaro sa isang online na instance. |
| `OnInstanceConnectionLost()` | Tinatawag kapag naputol ang koneksiyon ng lokal na manlalaro sa isang online na instance. |
| `OnInstanceConnectionRecovered()` | Tinatawag kapag naibalik ang koneksiyon sa instance. |

### Mga event ng spawnable [#spawnable-events]

| Event | Paglalarawan |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Mga argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Tinatawag kapag na-spawn ang isang spawnable. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Mga argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Tinatawag kapag nabura ang isang spawnable. |

### Mga event sa pagpapalit ng VR mode [#vr-mode-switch-events]

| Event | Paglalarawan |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Tinatawag sa frame bago simulan ang pag-initialize sa mga XR loader. Posible pang mabigo ang paglipat ng mode. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Tinatawag sa frame kasunod ng pag-initialize sa mga XR loader, na hudyat na matagumpay ang paglipat ng mode. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Tinatawag sa frame kasunod ng nabigong paglipat ng mode. |

## Mga event ng Unity [#unity]

Ipinapasa sa Lua script ang karamihan sa mga event ng MonoBehaviour ng Unity. Upang makatugon ang script, kailangan nito ng mga function na may mga pangalang nakalista sa ibaba.

### Mga pangkalahatang event [#general-events]

| Event | Paglalarawan |
| --- | --- |
| `Awake()` | Tinatawag habang naglo-load ang isang naka-enable na instance ng script. |
| `Start()` | Tinatawag sa mismong frame na na-enable ang script, bago ang unang tawag sa anumang method na `Update`. |
| `Update()` | Tinatawag sa bawat frame habang naka-enable ang script. |
| `FixedUpdate()` | Tinatawag kapag isinasagawa ang mga kalkulasyon para sa physics. |
| `LateUpdate()` | Tumatakbo sa bawat frame habang naka-enable ang script. |
| `OnEnable()` | Tinatawag kapag naging aktibo at naka-enable ang object. |
| `OnDisable()` | Tinatawag sa sandaling ma-disable ang script. |
| `OnDestroy()` | Tinatawag sa pag-destroy ng script. |

:::note
Itinatakda ng ChilloutVR ang `UnityEngine.Time.fixedDeltaTime` ayon sa target na refresh rate. Sa OpenXR, refresh rate ng headset ang batayan, at sa ibang kaso naman, target na frame rate. Nililimitahan ang rate na ito sa pagitan ng 30 Hz at 144 Hz, kaya nakadepende sa setup ng manlalaro ang dalas ng mga update sa physics.
:::

### Mga event na may natatanging pagkakasunod ng pagpapatakbo [#special-execution-order-events]

| Event | Paglalarawan |
| --- | --- |
| `OnPostFixedUpdate()` | Kapareho ng `FixedUpdate()` ang kilos nito, pero nauuna rito ang lahat ng iba pang `FixedUpdate()` event ng Unity sa pagkakasunod ng pagpapatakbo. |
| `OnPostUpdate()` | Kapareho ng `Update()` ang kilos nito, pero nauuna rito ang lahat ng iba pang `Update()` event ng Unity sa pagkakasunod ng pagpapatakbo. |
| `OnPostLateUpdate()` | Kapareho ng `LateUpdate()` ang kilos nito, pero nauuna rito ang lahat ng iba pang `LateUpdate()` event ng Unity sa pagkakasunod ng pagpapatakbo. |

### Mga collision event [#collision-events]

| Event | Paglalarawan |
| --- | --- |
| `OnCollisionEnter(collision)` | Tinatawag sa simula ng pagdikit ng collider o Rigidbody na ito sa isa pang Rigidbody o collider. |
| `OnCollisionStay(collision)` | Tinatawag nang minsan sa bawat frame para sa bawat collider o Rigidbody habang nakadikit ito sa isa pang collider o Rigidbody. |
| `OnCollisionExit(collision)` | Tinatawag kapag hindi na magkadikit ang collider o Rigidbody na ito at ang kabilang Rigidbody o collider. |
| `OnCollisionEnter2D(collision)` | Tinatawag sa unang pagdikit ng papalapit na collider sa collider ng object na ito (sa 2D physics lamang). |
| `OnCollisionStay2D(collision)` | Tinatawag sa bawat frame habang magkadikit ang collider ng ibang object at ang collider ng object na ito (sa 2D physics lamang). |
| `OnCollisionExit2D(collision)` | Tinatawag sa sandaling humiwalay ang collider ng ibang object sa collider ng object na ito (sa 2D physics lamang). |
| `OnControllerColliderHit(hit)` | Tinatawag kapag ang gumagalaw na `CharacterController` ng object na ito ay tumama sa isang collider. |

### Mga trigger event [#trigger-events]

| Event | Paglalarawan |
| --- | --- |
| `OnTriggerEnter(other)` | Tinatawag sa pagbangga ng dalawang GameObject. |
| `OnTriggerStay(other)` | Tinatawag nang minsan sa bawat update sa physics para sa bawat collider na nakadikit sa trigger. |
| `OnTriggerExit(other)` | Tinatawag sa paghihiwalay ng kabilang collider at ng trigger. |
| `OnTriggerEnter2D(collision)` | Tinatawag sa pagpasok ng ibang object sa trigger collider na nakakabit sa object na ito (sa 2D physics lamang). |
| `OnTriggerStay2D(collision)` | Tinatawag sa bawat frame na may ibang object sa loob ng trigger collider na nakakabit sa object na ito (sa 2D physics lamang). |
| `OnTriggerExit2D(collision)` | Tinatawag sa paglabas ng ibang object sa trigger collider na nakakabit sa object na ito (sa 2D physics lamang). |

### Mga event ng mouse [#mouse-events]

| Event | Paglalarawan |
| --- | --- |
| `OnMouseDown()` | Tinatawag sa pagpindot sa button ng mouse habang nakatapat ang pointer sa Collider. |
| `OnMouseDrag()` | Tinatawag kapag nag-click sa Collider ang user at patuloy na nakapindot ang button ng mouse. |
| `OnMouseEnter()` | Tinatawag sa pagpasok ng pointer sa sakop ng Collider. |
| `OnMouseExit()` | Tinatawag kapag hindi na nakatapat sa Collider ang pointer. |
| `OnMouseOver()` | Tinatawag sa bawat frame na nakatapat sa Collider ang pointer. |
| `OnMouseUp()` | Tinatawag sa pagbitaw sa button ng mouse. |
| `OnMouseUpAsButton()` | Tinatawag kapag binitawan ang button ng mouse habang nakatapat ang pointer sa Collider kung saan pinindot ang button. |

### Mga event ng application [#application-events]

| Event | Paglalarawan |
| --- | --- |
| `OnApplicationQuit()` | Tinatawag bago tuluyang magsara ang application. |
| `OnApplicationPause(pause)` | Tinatawag kapag nag-pause ang application dahil nawalan ito ng focus o nagpatuloy dahil bumalik ang focus. |
| `OnApplicationFocus(focus)` | Tinatawag kapag napunta sa application ng laro ang focus o nawala ito roon. |

### Mga event ng Animator [#animator-events]

| Event | Paglalarawan |
| --- | --- |
| `OnAnimatorMove()` | Tinatawag sa paggalaw ng `Animator`. |
| `OnAnimatorIK(layerIndex)` | Tinatawag upang ihanda ang IK (inverse kinematics) ng animation. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Tinatawag kapag pumasok ang Animator sa state na may behaviour ng CCK na `StateMachineCallbackSender` at nakaturo sa script na ito ang sender. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Tinatawag sa paglabas ng Animator sa state na iyon. |

Hinahanap ng `StateMachineCallbackSender` ang script na tatanggap ng callback gamit ang path na nagsisimula sa Animator. Sa mga remote na avatar at mga prop na ibang manlalaro ang nag-spawn, ipinapasa lamang ng sender ang callback kung naka-off ang opsyong `localOnly`.

### Mga event ng particle [#particle-events]

| Event | Paglalarawan |
| --- | --- |
| `OnParticleCollision(other)` | Tinatawag sa pagtama ng particle sa isang Collider. |
| `OnParticleSystemStopped()` | Tinatawag kapag wala nang natitirang particle sa system at wala nang bubuuing bago. |
| `OnParticleTrigger()` | Tinatawag kapag may particle sa Particle System na tumutugon sa mga kondisyon ng trigger module. |
| `OnParticleUpdateJobScheduled()` | Tinatawag pagkatapos i-schedule ang built-in na update job ng Particle System. |

### Mga event ng Transform [#transform-events]

| Event | Paglalarawan |
| --- | --- |
| `OnTransformParentChanged()` | Tinatawag kapag nagbago ang parent ng transform, direkta man o nasa mas mataas na antas ng hierarchy. |
| `OnTransformChildrenChanged()` | Tinatawag kapag may pagbabago sa listahan ng mga child ng transform. |
| `OnBeforeTransformParentChanged()` | Tinatawag bago mapalitan ang parent ng transform. |

### Mga event sa pag-render [#rendering-events]

| Event | Paglalarawan |
| --- | --- |
| `OnBecameVisible()` | Tinatawag kapag naging visible ang renderer sa kahit isang camera. |
| `OnBecameInvisible()` | Tinatawag kapag hindi na visible ang renderer sa anumang camera. |
| `OnWillRenderObject()` | Kung visible ang object at hindi ito UI element, tinatawag ang function para sa bawat camera. |
| `OnRenderObject()` | Tinatawag kapag nai-render na ng camera ang scene. |
| `OnPreCull()` | Tinatawag bago mag-cull ng scene ang camera. |
| `OnPreRender()` | Tinatawag bago magsimulang mag-render ng scene ang camera. |
| `OnPostRender()` | Tinatawag pagkaraang matapos ng camera ang pag-render ng scene. |
| `OnRenderImage(source, destination)` | Tinatawag pagkaraang mag-render ang camera upang mabago ng script ang huling larawang inilalabas ng Camera. |
| `OnDrawRuntimeGizmos()` | Tinatawag tuwing gumuguhit ang laro ng mga runtime gizmo. Sa function na ito lamang gumagana ang mga draw call ng [DebugAPI](./debug-api). |

### Mga event ng Canvas [#canvas-events]

| Event | Paglalarawan |
| --- | --- |
| `OnCanvasGroupChanged()` | Tinatawag sa pagbabago ng CanvasGroup. |
| `OnRectTransformRemoved()` | Tinatawag sa pag-alis ng RectTransform. |
| `OnRectTransformDimensionsChange()` | Tinatawag kapag nagbago ang sukat ng RectTransform. |

### Mga event ng joint [#joint-events]

| Event | Paglalarawan |
| --- | --- |
| `OnJointBreak(breakForce)` | Tinatawag sa pagkaputol ng joint na nakakabit sa mismong GameObject. |
| `OnJointBreak2D(joint)` | Tinatawag sa pagkaputol ng `Joint2D` na nakakabit sa mismong GameObject. |
