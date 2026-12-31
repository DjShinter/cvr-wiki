---
title: "Mga Event"
description: "Mga function na tinatawag ng laro sa Lua script ng ChilloutVR para sa mga event ng Unity at ng laro, kung kailan tumatakbo ang mga ito, limitasyon sa oras at kung ano ang nangyayari kapag naglabas ng error ang isa sa mga ito."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Para tumugon sa isang event, magdeklara ng global na function na kapangalan ng event at tatawagin ito ng laro. May dalawang pangkat ng event. Mula sa mismong component na `CVR Lua ClientBehaviour` ang mga event ng Unity gaya ng `Start`, `Update` at mga callback para sa collision at trigger. Saklaw naman ng mga event ng laro ang mga manlalaro, avatar, prop, koneksiyon sa instance at pagpapalit ng VR mode.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Paghahanap ng laro sa mga function ng script [#how-the-game-finds-your-functions]

Isang beses lamang hinahanap ng laro ang mga global na function ng script, kaagad pagkatapos tumakbo ang top-level na code nito. Ang mga function ng event na umiiral na sa sandaling iyon lamang ang tatawagin, kaya ideklara ang mga ito sa top level ng file. Kung wala pa ang function ng event kapag natapos ang top-level na code, halimbawa kung dineklara ito sa loob ng `Start`, hindi ito kailanman tatawagin. Kailangang global ang mga function ng event. Hindi kailanman tinatawag ang `local function Update()`.

Tumatakbo lamang ang karamihan sa mga event habang aktibo at naka-enable ang component. Ang `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` at `OnApplicationQuit` ay sumusunod sa karaniwang mga tuntunin ng Unity. Walang anumang bahagi ng script sa isang GameObject na inactive sa simula ang tatakbo, kahit ang top-level na code nito, hanggang sa unang pag-activate ng object.

Maraming event ng Unity ang nagpapasa ng mga Unity object, gaya ng `Collider` sa `OnTriggerEnter` o `Collision` sa `OnCollisionEnter`. I-load ang module na pinagmumulan ng mga type na iyon, karaniwan gamit ang `UnityEngine = require("UnityEngine")` sa itaas ng script, upang maipasa ang mga object sa function.

Nagsisimulang dumating ang mga event ng laro kapag tumakbo ang `Start` ng component. Hindi nagti-trigger ng `OnPlayerJoined` ang mga manlalarong nasa instance na sa puntong iyon, kaya basahin ang `PlayerAPI.RemotePlayers` sa `Start` kung kailangan ang lahat ng manlalaro.

Hindi puwedeng tawagin ng ibang script ang mga function ng event gamit ang `CallGlobalFunction`. Kapag sinubukan ito, humihinto ang script na tinawagan at naglalabas ng error, gaya ng paliwanag sa [Lua Behaviour](./lua-behaviour#methods).

Puwede ring tawagin ng CVR Interactable sa world o prop ang mga function ng script. Magdagdag ng action na Lua Function Call, i-drag ang GameObject na may `CVR Lua ClientBehaviour` papunta sa Lua Behaviour at ilagay ang pangalan ng function sa Global Function Name. Tinatawag ng laro ang global na function nang walang argument at may parehong limitasyong 1 segundo gaya ng sa event. Kung walang function na may ganoong pangalan sa script, walang mangyayari. Kung pangalan ng function ng event sa script ang ibinigay, humihinto ang script na may error na `... is a Game Event function, and can't be manually called!`. Nakalista sa [CVR Interactable](/cck/components/cvr-interactable) ang mga trigger na puwedeng magpatakbo ng action.

## Pagkakasunod-sunod sa pagsisimula [#startup-order]

1. Tumatakbo ang top-level na code ng script bago mismo ang unang event na natatanggap nito (karaniwang `Awake`, kapag naging aktibo ang object). Dito ilagay ang mga tawag sa `require`, mga constant at mga deklarasyon ng function.
2. Tumatakbo ang `Awake`, kasunod ang `OnEnable`, at pagkatapos ang `Start`.
3. Tumatakbo ang `Update`, `LateUpdate` at `FixedUpdate` sa bawat frame o physics step habang naka-enable ang component, at dumarating ang iba pang event kapag nangyayari ang mga ito.
4. Tumatakbo ang `OnDisable` at `OnDestroy` kapag na-disable ang object o na-unload ang content.

## Mga limitasyon sa oras [#time-limits]

| Code | Limitasyon |
| --- | --- |
| Top-level na code ng script | 5 segundo |
| Bawat tawag sa event, halimbawa isang `Update` | 1 segundo |
| Bawat tawag sa `CallGlobalFunction` | 1 segundo |

Kapag lumampas ang code sa limitasyon nito, inihihinto ito na may error na `Method <name> took too long to execute.` (`RunScript` para sa top-level na code), at umiiral ang mga tuntunin sa susunod na seksiyon. Maluwag ang limitasyon para sa mga karaniwang script dahil naaabot lamang ito kapag walang katapusan ang loop o napakaraming kailangang iproseso sa iisang frame. Hatiin ang malalaking gawain sa ilang frame.

## Mga error sa script [#when-something-goes-wrong]

Tuluyang humihinto ang script kapag nagkaroon ng Lua error sa loob ng event. Saklaw nito ang tinanggihang tawag, pagtawag sa value na `nil`, `error(...)`, nabigong `assert` at timeout. Isinusulat ng laro sa log ang `Script Runtime Exception (Deferred): ` na sinusundan ng mensahe at linya, dini-disable ang component at wala nang tinatawag sa script. Hindi kayang saluhin ng mga script ang mga error dahil hindi magagamit ang `pcall` at `xpcall`. Mananatiling nakahinto ang script hanggang sa muling mag-load ang content. Mag-respawn ng prop, mag-reload ng avatar o muling sumali sa world.

Ang error sa top-level na code ay nakatala bilang `Script Runtime Exception: ...`, o `Syntax Error: ...` kung hindi mabasa ayon sa syntax ang code. Pagkatapos ng syntax error, walang bahagi ng script na tatakbo. Kapag runtime error naman, humihinto ang top-level na code sa linyang iyon. Tumatakbo pa rin bilang mga event ang mga function na idineklara sa itaas nito, at wala ang anumang idineklara sa ibaba nito.

Walang mensaheng nakikita ang mga manlalaro kapag huminto ang script. Nasa `Player.log` ang error sa linyang nagsisimula sa `[Lua]`, at nasa console din ng Lua sa pangunahing menu ng laro. Suriin ang alinman sa dalawa kapag tila walang ginagawa ang isang script.

## Mga event ng laro [#game]

### Mga event ng manlalaro [#player-events]

| Event | Paglalarawan |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (mga argument: [Player](player-api#player)) | Tinatawag kapag sumali sa instance ang isang remote na manlalaro. |
| `OnPlayerLeft(remotePlayer)` (mga argument: [Player](player-api#player)) | Tinatawag kapag umalis sa instance ang isang remote na manlalaro. |

### Mga event ng avatar [#avatar-events]

| Event | Paglalarawan |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag na-load ang avatar ng lokal na manlalaro. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag inalis ang avatar ng lokal na manlalaro. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag na-load ang avatar ng isang remote na manlalaro. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (mga argument: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Tinatawag kapag inalis ang avatar ng isang remote na manlalaro. |

Para lamang sa mga aktuwal na avatar nangyayari ang apat na event na ito. Hindi nagti-trigger ng mga event na ito ang [Lookalike](/avatars/lookalikes) o pamalit na figure na kumakatawan sa manlalaro habang naglo-load ang avatar nito, o kapag naka-block o bigong mag-load ang avatar sa lokal na client. Kaya kung hindi kailanman nag-load ang avatar sa client, wala ring event doon na nagsasaad na na-load na ito. Bago ang 2026.6.0, nagti-trigger din ng mga event ang placeholder na ipinapakita para sa avatar na naka-block o bigong mag-load. Itinuturing pa ring naka-load ang remote na avatar na nakatago dahil sa layo o dahil sa limitasyon ng lokal na manlalaro sa dami ng ipinapakitang avatar, hanggang sa manatili itong nakatago nang 60 segundo (ang default). Pagkatapos, ina-unload ito ng laro at nagti-trigger ang `OnRemotePlayerAvatarClear`. Muling nagti-trigger ang `OnRemotePlayerAvatarLoaded` kapag ipinakita at na-load itong muli.

Nananatiling inactive ang remote na avatar habang hinihintay ng laro ang unang pose ng gumagamit nito at ang mga setting ng avatar. Saka lamang nagti-trigger ang `OnRemotePlayerAvatarLoaded` kapag tapos na ang paghihintay. Kung may dumating na kumpletong set ng mga naka-sync na parameter habang naghihintay, sinusuri muna kung tugma ito sa layout ng avatar bago tumakbo ang event at inilalapat lamang ito kung tugma. Kaya hindi matitiyak mula sa event kung na-sync ang mga parameter.

### Mga event ng instance [#instances-events]

| Event | Paglalarawan |
| --- | --- |
| `OnInstanceConnected()` | Tinatawag kapag kumonekta ang lokal na manlalaro sa online na instance. |
| `OnInstanceDisconnected()` | Tinatawag kapag nag-disconnect ang lokal na manlalaro sa online na instance. |
| `OnInstanceConnectionLost()` | Tinatawag kapag naputol ang koneksiyon sa online na instance. |
| `OnInstanceConnectionRecovered()` | Tinatawag kapag naibalik ang koneksiyon sa instance. |

### Mga event ng spawnable [#spawnable-events]

| Event | Paglalarawan |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (mga argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Tinatawag kapag may prop na na-spawn. |
| `OnSpawnableDestroyed(spawnable, spawner)` (mga argument: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Tinatawag kapag may prop na binura. |

### Mga event sa pagpapalit ng VR mode [#vr-mode-switch-events]

| Event | Paglalarawan |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Tinatawag sa frame bago magsimula ang paglipat sa pagitan ng desktop at VR. Posible pang mabigo ang paglipat. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Tinatawag sa frame pagkatapos magtagumpay ang paglipat. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Tinatawag sa frame pagkatapos mabigo ang paglipat. |

## Mga event ng Unity [#unity]

Ipinapasa sa script ang mga mensaheng ito ng `MonoBehaviour` ng Unity gamit ang parehong mga pangalan.

### Mga pangkalahatang event [#general-events]

| Event | Paglalarawan |
| --- | --- |
| `Awake()` | Tinatawag nang isang beses kapag nag-load ang instance ng script. |
| `Start()` | Tinatawag nang isang beses bago ang unang `Update`. |
| `Update()` | Tinatawag sa bawat frame. |
| `FixedUpdate()` | Tinatawag sa bawat physics step. |
| `LateUpdate()` | Tinatawag sa bawat frame pagkatapos ng lahat ng tawag sa `Update`. |
| `OnEnable()` | Tinatawag kapag naging naka-enable at aktibo ang component. |
| `OnDisable()` | Tinatawag kapag na-disable ang component. |
| `OnDestroy()` | Tinatawag kapag na-destroy ang component, halimbawa kapag na-unload ang content. |

:::note
Itinatakda ng ChilloutVR ang rate ng physics batay sa refresh rate ng headset sa VR at sa target na frame rate sa desktop, sa pagitan ng 30 Hz at 144 Hz, at ibinababa ito kapag bumabagal ang mga frame. Kaya iba-iba ang dalas ng pagpapatakbo ng `FixedUpdate` sa bawat manlalaro. Mag-multiply sa `UnityEngine.Time.fixedDeltaTime` sa halip na ipagpalagay na pare-pareho ang haba ng bawat step.
:::

### Mga event na may natatanging pagkakasunod ng pagpapatakbo [#special-execution-order-events]

| Event | Paglalarawan |
| --- | --- |
| `OnPostFixedUpdate()` | Kapareho ng `FixedUpdate()`, pero tumatakbo pagkatapos ng lahat ng iba pang `FixedUpdate()` sa frame. |
| `OnPostUpdate()` | Kapareho ng `Update()`, pero tumatakbo pagkatapos ng lahat ng iba pang `Update()` sa frame. |
| `OnPostLateUpdate()` | Kapareho ng `LateUpdate()`, pero tumatakbo pagkatapos ng lahat ng iba pang `LateUpdate()` sa frame. |

### Mga collision event [#collision-events]

| Event | Paglalarawan |
| --- | --- |
| `OnCollisionEnter(collision)` | Nagsisimulang dumikit ang collider o Rigidbody na ito sa isa pa. |
| `OnCollisionStay(collision)` | Tinatawag sa bawat physics step habang magkadikit ang dalawa. |
| `OnCollisionExit(collision)` | Hindi na magkadikit ang dalawa. |
| `OnCollisionEnter2D(collision)` | Ang 2D na bersiyon ng `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | Ang 2D na bersiyon ng `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | Ang 2D na bersiyon ng `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | Hindi magagamit mula sa Lua sa kasalukuyang build ng laro. Hindi maipasa ng laro sa Lua ang data ng pagtama, kaya kung idineklara ang function na ito, hihinto ang script sa unang pagtama sa collider ng `CharacterController` na nasa object na ito. |

### Mga trigger event [#trigger-events]

| Event | Paglalarawan |
| --- | --- |
| `OnTriggerEnter(other)` | Pumasok ang isang collider sa trigger na ito. |
| `OnTriggerStay(other)` | Tinatawag sa bawat physics step para sa bawat collider na nasa loob ng trigger. |
| `OnTriggerExit(other)` | Lumabas ang isang collider sa trigger na ito. |
| `OnTriggerEnter2D(collision)` | Ang 2D na bersiyon ng `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | Ang 2D na bersiyon ng `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | Ang 2D na bersiyon ng `OnTriggerExit`. |

### Mga event ng mouse [#mouse-events]

| Event | Paglalarawan |
| --- | --- |
| `OnMouseDown()` | Pinindot ang button ng mouse habang nakatapat ang pointer sa collider. |
| `OnMouseDrag()` | Patuloy na nakapindot ang button ng mouse matapos itong pindutin habang nakatapat sa collider. |
| `OnMouseEnter()` | Pumasok ang pointer ng mouse sa sakop ng collider. |
| `OnMouseExit()` | Umalis ang pointer ng mouse sa sakop ng collider. |
| `OnMouseOver()` | Tinatawag sa bawat frame habang nakatapat sa collider ang pointer ng mouse. |
| `OnMouseUp()` | Binitawan ang button ng mouse. |
| `OnMouseUpAsButton()` | Binitawan ang button ng mouse habang nakatapat ang pointer sa collider kung saan ito pinindot. |

### Mga event ng application [#application-events]

| Event | Paglalarawan |
| --- | --- |
| `OnApplicationQuit()` | Tinatawag bago magsara ang laro. |
| `OnApplicationPause(pause)` | Nag-pause o nagpatuloy ang laro. |
| `OnApplicationFocus(focus)` | Nagkaroon o nawalan ng focus ang window ng laro. |

### Mga event ng Animator [#animator-events]

| Event | Paglalarawan |
| --- | --- |
| `OnAnimatorMove()` | Tinatawag sa paggalaw ng `Animator`. |
| `OnAnimatorIK(layerIndex)` | Tinatawag kapag inihahanda ng `Animator` ang IK. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Pumasok ang Animator sa state na may behaviour ng CCK na `StateMachineCallbackSender` na nakaturo sa script na ito. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Lumabas ang Animator sa state na iyon. |

Hinahanap ng `StateMachineCallbackSender` ang script na tatanggap gamit ang path na relative sa Animator. Sa mga remote na avatar at mga prop na ibang manlalaro ang nag-spawn, ipinapasa lamang nito ang callback kapag naka-off ang opsyon nitong `localOnly`.

### Mga event ng particle [#particle-events]

| Event | Paglalarawan |
| --- | --- |
| `OnParticleCollision(other)` | Tumama ang isang particle sa collider. |
| `OnParticleSystemStopped()` | Ubos na ang lifetime ng lahat ng particle sa system at wala nang bagong particle na mabubuo. |
| `OnParticleTrigger()` | Natugunan ng mga particle ang mga kondisyon ng trigger module. |
| `OnParticleUpdateJobScheduled()` | Naka-schedule na ang update job ng particle system. |

### Mga event ng Transform [#transform-events]

| Event | Paglalarawan |
| --- | --- |
| `OnTransformParentChanged()` | Nagbago ang direkta o hindi direktang parent ng transform. |
| `OnTransformChildrenChanged()` | Nagbago ang listahan ng mga child. |
| `OnBeforeTransformParentChanged()` | Tinatawag bago magbago ang parent. |

### Mga event sa pag-render [#rendering-events]

| Event | Paglalarawan |
| --- | --- |
| `OnBecameVisible()` | Nakikita na ang renderer ng kahit isang camera. |
| `OnBecameInvisible()` | Hindi na nakikita ang renderer ng anumang camera. |
| `OnWillRenderObject()` | Tinatawag para sa bawat camera na nagre-render ng object. |
| `OnRenderObject()` | Tinatawag pagkatapos mag-render ng scene ang camera. |
| `OnPreCull()` | Tinatawag bago mag-cull ng scene ang camera. |
| `OnPreRender()` | Tinatawag bago mag-render ng scene ang camera. |
| `OnPostRender()` | Tinatawag pagkatapos matapos mag-render ang camera. |
| `OnRenderImage(source, destination)` | Tinatawag pagkatapos mag-render ang camera, kasama ang source at destination na mga render texture nito. |
| `OnDrawRuntimeGizmos()` | Tinatawag kapag gumuguhit ang laro ng mga runtime gizmo. Sa loob lamang nito gumagana ang mga draw call ng [DebugAPI](./debug-api). |

### Mga event ng Canvas [#canvas-events]

| Event | Paglalarawan |
| --- | --- |
| `OnCanvasGroupChanged()` | Nagbago ang `CanvasGroup`. |
| `OnRectTransformRemoved()` | Inalis ang `RectTransform`. |
| `OnRectTransformDimensionsChange()` | Nagbago ang sukat ng `RectTransform`. |

### Mga event ng joint [#joint-events]

| Event | Paglalarawan |
| --- | --- |
| `OnJointBreak(breakForce)` | Naputol ang joint sa mismong GameObject. |
| `OnJointBreak2D(joint)` | Naputol ang `Joint2D` sa mismong GameObject. |
