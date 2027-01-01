---
title: "Mga Parameter ng Animator"
description: "Mga parameter ng Animator ng avatar na binabasa o sinusulatan ng ChilloutVR: 25 core parameter, pagpasa sa ibang manlalaro, lokal na prefix #, pag-script."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Kinokontrol ng laro ang 25 parameter ng Animator ng avatar. Mag-declare ng parameter sa controller na may tugmang pangalan at ang laro ang magsusulat ng value nito. Hindi makasusulat sa mga ito ang mga script, OSC at ang menu ng Advanced Settings. Sa mga client ng ibang manlalaro, nagmumula ang mga value sa data ng paggalaw ng gumagamit ng avatar o kinakalkula ng tumatanggap na client. Sa [Advanced Avatar Settings](/avatars/aas-bookkeeping/) naman nagsi-sync ang lahat ng iba pang parameter.

## Mga core parameter [#core-parameters]

Read-only ang lahat ng 25 core parameter sa anumang iba pang paraan ng pagbabago ng parameter (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters/)). Nasa kolum na Uri ang type ng value na isinusulat ng laro. Puwedeng mag-declare ng core parameter na may ibang type at iko-convert ng laro ang value gaya ng sa anumang pagsulat. Nire-round ang Int, nagiging `true` ang Bool kapag `0.5` o higit pa ang value, at itinatakda ang Trigger kapag `0.5` o higit pa at nire-reset kapag mas mababa rito. Sa default na controller na `AvatarAnimator` ng CCK, naka-declare bilang Float ang `Emote` at `Toggle` at bilang Trigger ang `CancelEmote`.

| Pangalan | Uri | Pinagmulan ng value sa mga remote na manlalaro | Mga detalye |
| --- | --- | --- | --- |
| `MovementX` | `float` | data ng paggalaw | Input sa paggalaw pakaliwa o pakanan. Para sa lokal na manlalaro, minumultiply ang input sa sprint multiplier at hinahati sa sprint multiplier ng world, kaya mas mababa sa `1.0` ang value habang naglalakad at umaabot sa `1.0` habang nag-i-sprint. |
| `MovementY` | `float` | data ng paggalaw | Input sa paggalaw pasulong, na may parehong pag-scale. |
| `Grounded` | `bool` | movement flag | True habang nakasayad sa lupa, lumalangoy, nakaupo o naka-pause. |
| `Crouching` | `bool` | movement flag | State ng pag-crouch. |
| `Prone` | `bool` | movement flag | State ng pagkadapa. |
| `Flying` | `bool` | movement flag | True habang lumilipad o gumagamit ng mga kontrol para sa zero gravity. |
| `Sitting` | `bool` | movement flag | True habang nakaupo sa isang upuan. |
| `Swimming` | `bool` | movement flag | True habang ginagamit ng controller ang animation ng paglangoy. |
| `GestureLeft` | `float` | data ng paggalaw | Galaw ng kaliwang kamay, tingnan ang [Mga Galaw ng Kamay](/avatars/hand-gestures/). |
| `GestureRight` | `float` | data ng paggalaw | Galaw ng kanang kamay. |
| `GestureLeftIdx` | `int` | kinakalkula | Value ng `GestureLeft` na ni-round sa pinakamalapit na buong numero, na isinusulat sa tuwing isinusulat ang `GestureLeft`. |
| `GestureRightIdx` | `int` | kinakalkula | Parehong pagkalkula para sa kanang kamay. |
| `Toggle` | `int` | data ng paggalaw (byte) | Napiling toggle state, mula `0` hanggang `7`. |
| `Emote` | `int` | data ng paggalaw (byte) | Walang emote kapag `0`, at pinapatakbo ng `1` hanggang `8` ang `Emote1` hanggang `Emote8`. Para sa lokal na manlalaro, bumabalik ito sa `0` pagkalipas ng 0.1 segundo. |
| `CancelEmote` | `bool` | kinakalkula | Itinatakda kapag kailangang ihinto ang emote. Kinakalkula ito sa bawat frame para sa mga remote na kopya, gaya ng inilalarawan sa ibaba. |
| `AFK` | `bool` | movement flag | True kapag naka-on ang VR AFK detection at hindi suot ang headset, o kapag ginamit ang AFK toggle. |
| `IsLocal` | `bool` | kinakalkula | `true` sa lokal na avatar, `false` sa bawat remote na kopya. |
| `IsFriend` | `bool` | kinakalkula | Kung magkaibigan ang manlalarong nakakakita sa avatar at ang gumagamit nito. Laging `false` sa lokal na avatar. |
| `DistanceTo` | `float` | kinakalkula | Distansiya sa metro mula sa lokal na manlalaro hanggang sa avatar na ito. `0` sa lokal na avatar. |
| `VisemeIdx` | `int` | kinakalkula | Kasalukuyang viseme mula `0` hanggang `14`, batay sa sariling lip sync ng tumatanggap na client. |
| `VisemeLoudness` | `float` | kinakalkula | Lakas ng viseme. Sa viseme lip sync mode, `1 - peak` ang value habang `0` ang viseme (walang tunog), kaya baligtarin ang value para sa curve na sumusunod sa pagsasalita. Sa single-blendshape at jaw-bone mode, ginagamit ang mismong weight. |
| `VelocityX` | `float` | kinakalkula | Velocity sa X axis ng world space, mula sa controller para sa lokal na avatar at mula sa network root para sa mga remote na avatar. |
| `VelocityY` | `float` | kinakalkula | Velocity sa Y axis (patayo) ng world space. |
| `VelocityZ` | `float` | kinakalkula | Velocity sa Z axis ng world space. |
| `IsAnimatorEnabled` | `bool` | kinakalkula | `true` mula sa setup. Sa mga remote na avatar, `false` ito habang kini-cull ng laro ang avatar (dahil wala sa view, sa distansiya o sa rank). |

Huwag umasa sa mga default na value ng core parameter sa controller. Pinapalitan ng laro ang mga ito ng sarili nitong mga value sa setup ng avatar, pagkatapos ipalit ang animation ng pag-upo o pagkamatay sa isang [override slot](/avatars/override-slots-and-layers/), kapag inalis o ibinalik ng setting na Dehumanize Remote Avatars ng tumitinging manlalaro ang humanoid rig ng avatar, at kapag muling ipinakita ang nakatagong remote na avatar. Sa setup, `true` ang `IsAnimatorEnabled` sa bawat avatar, pati sa lokal na avatar, at `-1` ang `DistanceTo` hanggang sa unang update nito. Iniuulat ng `Player.Core` sa Lua ang `GestureLeftIdx` at `GestureRightIdx` kahit hindi naka-declare ang mga ito sa controller.

### Mga pagbabago sa mga core parameter [#what-changed]

Core parameter na ngayon ang `Swimming`, `AFK` at `IsAnimatorEnabled`. Sa mga naunang build ng laro, puwede pang baguhin ang `Swimming` at `AFK` at lokal lamang ang mga ito. Read-only na ngayon ang dalawa at nakararating sa ibang manlalaro sa pamamagitan ng mga movement flag. Bagong parameter ang `IsAnimatorEnabled`.

Hindi isinasama ng CCK 4.0.4 ang `IsAnimatorEnabled` sa pagkalkula ng sync budget ng Advanced Avatar Settings.

## Pagpasa ng mga value ng core parameter sa ibang manlalaro [#how-core-values-reach-other-players]

Kasama sa data ng paggalaw ng gumagamit ng avatar ang `MovementX`, `MovementY`, `GestureLeft` at `GestureRight` bilang mga float, ang `Emote` at `Toggle` bilang mga byte, at ang `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` at `AFK` bilang mga flag bit. Isinusulat ng bawat remote na client ang mga value na iyon sa sarili nitong kopya ng avatar sa bawat frame. Hindi nito inilalapat ang `CancelEmote` ng gumagamit ng avatar dahil kinakalkula mismo ng client ang value nito, gaya ng nasa ibaba.

May isang pagbubukod. Habang tumatakbo ang animation ng pagkamatay sa combat, hindi muna inilalapat sa mga remote na kopya ang `Grounded` at `Emote` mula sa data ng paggalaw hanggang matapos ang animation.

Mula sa sariling state ng tumatanggap na client kinakalkula ang natitira: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` at `IsAnimatorEnabled`.

Sa lokal na avatar, `true` ang `CancelEmote` habang tumatakbo ang isang emote at nagbibigay ng input sa paggalaw ang lokal na manlalaro. Sa mga remote na avatar, itinatakda ng update sa bawat frame ang `CancelEmote` sa `true` kapag may tumatakbong emote at may input sa paggalaw ang manlalaro (maliban habang tumatakbo ang animation ng pagkamatay sa combat), at sa `false` sa ibang pagkakataon. Sapilitan din itong itinatakda ng laro sa `true` kapag muling ipinakita ang nakatagong remote na avatar at sa simula at pagtatapos ng animation ng pagkamatay, hanggang sa susunod na regular na update. Bago ang 2026.4.0, inilalapat ng mga tumatanggap na client ang sariling value ng `CancelEmote` ng gumagamit ng avatar mula sa data ng paggalaw.

## Prefix na `#` para sa mga lokal na parameter [#local-only--prefix]

Lokal ang parameter na nagsisimula sa `#` ang pangalan. Hindi kailanman nagsi-sync ang mga lokal na parameter at mga parameter na `Trigger`, at wala silang konsumo sa budget ng AAS. Gumamit ng pangalang may prefix na `#` para sa state ng menu, mga debug toggle o anumang dapat manatili sa lokal na client.

## Pag-sync ng iba pang parameter sa AAS [#everything-else-aas-sync]

Nagsi-sync sa Advanced Avatar Settings ang parameter na hindi lokal, trigger o core parameter at walang animation curve na kumokontrol dito, basta may check ang checkbox na Advanced Settings sa [CVR Avatar](/cck/components/cvr-avatar) at kasya ang parameter sa budget na 3200 bits. Nasa [Pagsubaybay sa mga parameter ng AAS](/avatars/aas-bookkeeping/) ang mga detalye.

## Pagbasa mula sa mga script [#scripting-view]

Mababasa ng mga Lua script ang ilan sa mga parameter gamit ang `Player.Core` (tingnan ang [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` at `AFK`.

Wala sa `Player.Core` ang `IsLocal`, `IsFriend`, `IsAnimatorEnabled` at `VelocityX/Y/Z`. Kung naka-declare ang mga ito sa avatar, basahin ang mga value mula sa avatar gamit ang `Avatar.GetParameterAsBool` o `GetParameterAsFloat`.

Mababasa ng mga WASM script sa world at prop ang mga core parameter ng sinumang manlalaro sa root na `Animator` ng avatar nito, pero hindi mababago ang mga value. Kunin ang avatar gamit ang `GetWornAvatar()` sa isang `CVR.Player` at ang root nito gamit ang `GetRootObject()`, pagkatapos ay tawagin ang `GetComponent<Animator>()` at `GetFloat`, `GetBool` o `GetInteger`. Suriin kung `null` ang resulta sa bawat hakbang dahil maaaring hindi naka-load ang avatar ng manlalaro sa client na ito. Maaaring naglo-load pa ito, naka-block o naka-filter, sapilitang ipinapakita bilang Lookalike, o na-unload na matapos maitago nang ilang sandali. Ang manlalarong nakatago dahil lamang sa distansiya o sa Max Shown Avatar Limit ng tumitinging manlalaro ay nire-render bilang [Lookalike](/avatars/lookalikes), pero ibinabalik pa rin ng `GetWornAvatar()` ang avatar nito hanggang sa i-unload ng laro (Unload Hidden Avatars After, na 60 segundo ang default). Patuloy din nitong ibinabalik ang avatar ng manlalarong nakatago dahil sa Cull Avatars by View, dahil hindi kailanman nag-a-unload ang view culling. Sa alinmang kaso, inactive ang root at humihinto ang pag-update ng mga core parameter hanggang sa muling ipakita ang avatar (tingnan ang [Pag-scale at Culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Hanapin muli ang animator sa halip na itabi ang reference dito dahil napapalitan ito kapag nagpalit ng avatar ang manlalaro o muling na-load ang nakatagong avatar. `0` ang mababasang value ng parameter na hindi naka-declare sa controller. Naglalabas ng exception ang mga setter dahil external na content ang avatar (`... requires Self scope, the target object is ExternalContent.`), at sa script ng avatar, naglalabas din ng exception ang `GetComponent` at ang mga getter, gaya ng bawat tawag na may pagsusuri ng access (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters/#wasm-scripts)).

Nagsusulat ng linya sa log ang script na ito para sa world o prop sa bawat frame habang nakaturo ang kaliwang kamay ng lokal na manlalaro at true ang `Grounded`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Para masubaybayan ang mga value habang nagsusubok, gumamit ng OSC monitor sa port na ginagamit ng laro sa pagpapadala. Iniuulat ng laro sa OSC ang bawat naka-declare na parameter kapag nagbabago ang value nito, kasama ang mga core parameter (tingnan ang [OSC](/avatars/osc/)).
