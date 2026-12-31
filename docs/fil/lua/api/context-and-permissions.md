---
title: "Context at mga Pahintulot"
description: "Mga manlalarong nagpapatakbo ng Lua script sa ChilloutVR, mga puwedeng basahin at baguhin ng script sa avatar, prop at world, at mga error kapag hindi pinapayagan ang isang tawag."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Tumatakbo ang bawat Lua script sa loob ng content kung saan kasama itong na-upload. Tatlong bagay ang sinusuri ng laro sa bawat tawag: kung sa anong uri ng content naka-attach ang script (avatar, prop o world), kung pag-aari ng lokal na manlalaro ang content na iyon, at kung kabilang sa sariling content ng script ang object na ina-access. Halos saanman ay pinapayagan ang pagbasa. Kadalasan, sariling content lamang ng script ang maaaring baguhin, at may ilang tawag na para lamang sa may-ari. Kapag hindi pinapayagan ang isang tawag, naglalabas ito ng error na nagpapatigil sa script, kaya pangunahing tinatalakay rito ang pagsulat ng mga script na nakaiiwas sa ganitong error.

## Mga manlalarong nagpapatakbo ng script [#which-players-run-your-script]

Walang networking ang Lua, kaya nagpapatakbo ang bawat manlalaro ng sariling kopya ng script sa sariling computer. Depende sa uri ng content at sa isang toggle ng component na `CVR Lua ClientBehaviour` kung kaninong client tatakbo ang script.

| Content | Naka-on ang toggle (default) | Naka-off ang toggle |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Sa client lamang ng gumagamit ng avatar tumatakbo ang script. Hindi nagsisimula ang script sa client ng ibang manlalaro. | Nagpapatakbo ng sariling kopya ang bawat client na naglo-load ng avatar. Ang `IsWornByMe` ay `true` sa client lamang ng gumagamit ng avatar. |
| Prop ("Run only for Prop's Spawner") | Sa client lamang ng nag-spawn ng prop tumatakbo ang script. Sa ibang client, inaalis ang component kapag nilo-load ang prop. | Nagpapatakbo ng sariling kopya ang bawat client na naglo-load ng prop. Ang `IsSpawnedByMe` ay `true` sa client lamang ng nag-spawn ng prop. |

Walang ganitong toggle ang mga script sa world. Nagpapatakbo ng sariling kopya ang bawat manlalaro sa world.

Panatilihing naka-on ang toggle maliban kung talagang kailangang patakbuhin ang code sa client ng bawat manlalarong nakakakita sa content, halimbawa upang mag-animate nang lokal ng isang bagay na hindi kayang gawin ng Animator ng avatar. Nagpapakita ng warning ang CCK kapag in-off ang toggle sa avatar.

Maaari ring i-block ng mga manlalaro ang mga script. May filter na Scripts para sa mga avatar at isa pa para sa mga prop sa content filter ng mga setting ng laro. Parehong nakatakda ang mga ito bilang default na magpatakbo lamang ng mga script sa content na ginagamit o na-spawn ng isang kaibigan. Itinuturing din na content ng kaibigan ang sariling avatar at mga prop ng lokal na manlalaro. Kapag piniling sapilitang ipakita ang isang avatar sa self moderation (Force Show sa ilalim ng Avatar Visibility sa listahan ng mga manlalaro sa Quick Menu), tatakbo ang mga script ng avatar kahit naka-block dapat ang mga ito ayon sa filter. Walang ganitong epekto ang Force Show sa prop. Hindi apektado ng mga filter na ito ang mga script sa world. Nakalista sa [Pag-filter ng Content](/cck/content-filtering#filter-settings) ang mga value ng mga filter.

Kapag naka-block ang script, walang makikitang abiso ang manlalaro. Hindi lang talaga nagsisimula ang script. Sa mga Steam branch na public-scripting at public-nightly lamang tumatakbo ang mga script, at kailangang kusang lumipat sa isa sa mga branch na ito. Inaalis ng default na public branch ang mga component ng Lua sa lahat ng content. Siguraduhing katanggap-tanggap pa rin ang hitsura at pag-andar ng avatar o prop kahit hindi tumatakbo ang script nito.

Hindi makapagpapadala ng mga mensahe ang Lua sa pagitan ng mga manlalaro, ngunit puwede pa ring ipakita sa lahat ang parehong resulta. Panatilihing naka-on ang toggle upang sa kopya lamang ng may-ari magmula ang desisyon, at ipabago sa kopyang iyon ang mga bagay na sini-sync na ng laro. Sa prop, nakakarating sa lahat ng manlalaro ang paggalaw ng root (ang object na may `CVR Spawnable`) o ng child na naka-set up bilang sub-sync. Binabago ng `SetValue(index, value)` sa `CVR Spawnable` ng prop ang isa sa mga sync value nito (index `0` ang una sa Inspector, at kailangang i-load ang module na `CVR.CCK` bago hanapin ang component). Nagbabago para sa lahat ng manlalaro ang parameter ng Animator na kinokontrol ng sync value. Sa avatar, binabago ng `SetParameter` sa sariling avatar ng gumagamit ang isang naka-sync na parameter para sa lahat ng manlalaro, gaya ng ginagawa ng menu ([AvatarAPI](./avatar-api#animator-parameters)).

## Pagbasa at pagbabago ng mga object [#reading-and-changing-objects]

Halos anumang naa-access ng script ay mababasa nito, gaya ng avatar ng ibang manlalaro, prop na na-spawn ng iba, mga object sa world at mga resulta ng raycast. Maliban sa ilang method na nakalista sa ibaba ng talahanayan, sariling content lamang ng script ang maaaring baguhin.

| Kinalalagyan ng script | Mga object na maaaring baguhin |
| --- | --- |
| Avatar | Lahat ng nasa ilalim ng root ng avatar. |
| Prop | Lahat ng nasa ilalim ng root ng prop (ang object na may `CVR Spawnable`). |
| World | Mga object sa scene ng world. |

Naglalabas ng error ang bawat setter ng property sa object na nasa labas ng sariling content ng script. Gayundin ang karamihan sa mga method na may binabago, gaya ng `SetActive`, mga method ng `Transform` at mga setter ng `Animator`. May mga method na lumalaktaw sa pagsusuring ito at gumagana sa anumang object na naa-access ng script. Kabilang dito ang `Rigidbody.AddForce` at iba pang method para sa puwersa, ang `AudioSource.Play` at `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` sa teksto ng TextMeshPro, `SetParameter` sa anumang avatar ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, karamihan sa mga method ng `CVRPickupObject`, `CVRAttachment.DeAttach`, at `CallGlobalFunction`, `Crash` at `Destroy` sa `CVR Lua ClientBehaviour` ng ibang script ([Lua Behaviour](./lua-behaviour)). Maaari ring tawagin ng mga script sa ibang content ang mga method na ito sa mga object ng sariling content, kaya tiyaking hindi masisira ang content kapag nangyari iyon. Kasabay ng content ng script inaalis ang mga object na ginawa mula sa code gamit ang `UnityEngine.GameObject("name")`, ngunit nasa pinakataas na antas ng hierarchy ng scene ang mga ito at wala sa ilalim ng root ng content. Kaya para sa script ng avatar o prop, nasa labas din ng sariling content ang mga object na ito.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

Ganito rin ang patakaran sa [Bound Objects](./globals#bound-objects). Kapag tumutukoy sa object sa labas ng sariling content ng script ang isang entry, `nil` ang natatanggap sa script at nasa log ng script ang dahilan. Sa mga script sa world lamang maaaring mag-bind ng mga prefab.

## Mga tawag na para lamang sa may-ari [#calls-that-need-the-owner]

Ang gumagamit ng avatar ang may-ari nito, at ang nag-spawn ng prop ang may-ari ng prop. Laging nasa context ng may-ari ang mga script sa world. Kapag naka-on ang toggle para sa pagpapatakbo, sa may-ari lamang tumatakbo ang script, kaya nagiging mahalaga ang mga limitasyong ito kapag naka-off ang toggle.

| Tawag | Maaaring tumawag |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | May-ari. Tingnan ang [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` at iba pang weight na itinatakda gamit ang `SetBodyControl*` | May-ari. |
| `Storage.Private`, at `Set*` at `Clear()` sa alinmang bin | May-ari. Maaaring basahin ng lahat ang `Storage.Public`. Tingnan ang [Storage](./storage). |

Hindi kailangang may-ari ang tumatawag sa mga method para sa paggalaw gaya ng `TeleportPlayerTo`, `AddForce` at `SetPosition`, ngunit inilalapat lamang ng laro ang mga pagbabago kung pinapayagan ng sariling setting ng manlalaro para sa paggalaw at ng world. Nasa [Mga pinapayagang tawag](./player-api#who-can-call-what) ang mga patakaran.

## Mga tawag na para lamang sa isang uri ng content [#calls-that-only-work-on-one-content-type]

Gumagana ang karamihan sa API sa mga script ng avatar, prop at world. May limitasyon sa uri ng content ang mga sumusunod.

| Saan lamang gumagana | Mga member |
| --- | --- |
| Mga script sa world | Paggawa ng mga mesh (`UnityEngine.Mesh()` o `UnityEngine.NewMesh()`) at bawat member ng `Mesh` at `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` at `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, ang `CVRVideoPlayer` ng CCK kasama ang mga playlist nito, `CVRVariableBuffer`, at ang facade na `RCC`. |
| Mga script ng avatar | `AvatarAPI.CurrentAvatar`, at `UnityEngine.AudioRenderer` (para lamang sa gumagamit ng avatar). |

Kapag tinawag ang isa sa mga ito mula sa maling uri ng content, maglalabas ng error na tumutukoy sa uri ng content, halimbawa `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Mga error kapag hindi pinapayagan ang tawag [#when-a-call-is-denied]

Naglalabas ng Lua error ang tawag na hindi pinapayagan, na may mensaheng tumutukoy kung aling pagsusuri ang hindi napasa:

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

Tinatapos ng error ang event na gumawa ng tawag at tuluyan nitong pinatitigil ang script. Isinusulat ito ng laro sa log bilang `Script Runtime Exception (Deferred): ...` na sinusundan ng mensahe at linya kung saan naganap ang error, at idi-disable ang component. Hindi na tatakbo ang script hanggang sa muling i-load ang content. Hindi maaaring saluhin ng mga script ang mga error dahil hindi magagamit ang `pcall` at `xpcall`, kaya magsuri muna bago tumawag. Bago ang error, nagsusulat din ang laro sa log ng linyang nagsisimula sa `<CVRLuaContext` na nagpapakita ng uri ng content at ng context ng may-ari habang tumatakbo ang script.

| Nasa mensahe | Kahulugan | Solusyon |
| --- | --- | --- |
| `AVATAR`, `PROP` o `WORLD object context` | Hindi gumagana ang member sa ganitong uri ng content. | Gamitin ang naunang talahanayan, o ilipat ang code sa content na may tamang uri. Suriin muna ang `RunningInAvatar`, `RunningInProp` o `RunningInWorld` kung ginagamit ang script sa iba't ibang uri ng content. |
| `OTHER owner context` | Hindi sa gumagamit ng avatar o sa nag-spawn ng prop ang client na ito. | Tapusin agad ang function maliban kung true ang `IsWornByMe` o `IsSpawnedByMe`, o panatilihing naka-on ang toggle para sa pagpapatakbo. |
| `EXTERNAL_CONTENT scope context` | Kabilang ang object sa ibang avatar, prop o sa world. | Basahin lamang ito. Baguhin na lang ang mga object sa sariling content ng script. |
| `INTERNAL scope context` | Kabilang ang object sa mismong laro, gaya ng rig ng manlalaro o mga menu. | Gamitin ang mga API ng laro (`PlayerAPI`, `AvatarAPI`) sa halip na ang mga object. |
| `NONE scope context` | Prefab asset ang object at hindi object sa scene. | Hindi maaaring basahin o baguhin ang prefab asset mula sa Lua. Naglalabas ng ganitong error ang bawat member nito. Maaaring mag-bind ang script sa world ng isang prefab, ipasa ito sa `GameObject.Instantiate` at gamitin ang kopya. |

## Mga pagsusuri sa code na ginagamit sa iba't ibang content [#guarding-shared-code]

Kung posibleng tumakbo ang script sa mga client ng mga manlalarong nakakakita sa content, o ginagamit ang script sa iba't ibang uri ng content, kailangan munang magsuri bago tumawag sa mga member na para lamang sa may-ari o sa partikular na uri ng content:

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Dahil nilo-load ang `UnityEngine`, naipapasa ng laro ang collider sa `OnTriggerEnter` ([Mga Event](./events#how-the-game-finds-your-functions)). Pinipigilan naman ng pagsusuri sa layer na mag-respawn ang lokal na manlalaro dahil sa mga collider ng ibang manlalaro o mga prop.

Sa sariling computer ng bawat manlalaro tumatakbo ang mga pagsusuring ito. Tinutukoy ng mga ito kung ano ang gagawin ng script sa naturang client, at hindi kung sino ang pinapayagang gumawa ng anumang bagay sa instance. Tinatalakay sa [Gabay sa Seguridad para sa mga Creator](../security) ang epekto nito sa mga bagay na kailangang maprotektahan.

## Mga kaugnay na pahina [#related]

Nakalista sa [Mga Global](./globals) ang mga context flag, nasa [Mga Event](./events) ang mga function na tinatawag ng laro, at nasa [Katalogo ng mga Binding](./bindings) ang mga type na naa-access ng Lua. Gumagamit ng kahalintulad na modelo ang mga script ng WASM, gaya ng inilalarawan sa pahinang [Mga Pahintulot at Pagkontrol sa Access](/wasm/permissions) ng WASM.
