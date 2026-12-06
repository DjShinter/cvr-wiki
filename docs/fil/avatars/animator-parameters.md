---
title: "Mga Parameter ng Animator"
description: "Lahat ng parameter ng Animator ng avatar na binabasa o sinusulatan ng build ng ChilloutVR, kasama ang 25 core parameter, ang pagpasa ng mga value sa ibang manlalaro, ang prefix na # para sa mga lokal na parameter at ang pagbasa mula sa mga script."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Nakalista sa `AvatarDefinitions.CoreParameter` ang 25 parameter ng Animator ng avatar na kinokontrol ng laro. Kapag naka-declare ang isang core parameter na may tugmang pangalan at type, ang laro ang nagsusulat ng value. Hindi makasusulat dito ang mga script, OSC o ang menu ng AAS. Sa client ng ibang manlalaro, maaaring mula sa movement packet ng gumagamit ng avatar ang mga value o kalkulahin mismo ng tumatanggap na client. Sa [Advanced Avatar Settings](/avatars/aas-bookkeeping/) naman dumadaan ang pag-sync ng iba pang parameter.

## Mga core parameter [#core-parameters]

Read-only ang lahat ng 25 core parameter sa anumang external na setter (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters/)). Ang laro mismo ang nagsusulat ng mga value gamit ang mga property sa `AvatarAnimatorManager` na may nakatakdang type.

| Pangalan | Uri | Pinagmulan ng value sa mga remote na client | Mga detalye |
| --- | --- | --- | --- |
| `MovementX` | `float` | movement packet | Input sa paggalaw pakaliwa o pakanan. Para sa lokal na manlalaro, minumultiply ang input sa sprint multiplier at hinahati ang resulta sa sprint multiplier ng world, kaya mas mababa sa `1.0` ang value kapag naglalakad at umaabot ito sa `1.0` kapag nag-i-sprint. |
| `MovementY` | `float` | movement packet | Input sa paggalaw pasulong, na may parehong pag-scale. |
| `Grounded` | `bool` | movement flag | True habang nakasayad sa lupa, lumalangoy, nakaupo o naka-pause ang manlalaro. |
| `Crouching` | `bool` | movement flag | Kung naka-crouch ang avatar. |
| `Prone` | `bool` | movement flag | Kung nakadapa ang avatar. |
| `Flying` | `bool` | movement flag | True habang lumilipad ang manlalaro o gumagamit ng mga kontrol para sa zero gravity. |
| `Sitting` | `bool` | movement flag | True habang nakaupo ang manlalaro sa isang upuan. |
| `Swimming` | `bool` | movement flag | True habang ginagamit ng controller ang animation ng paglangoy. |
| `GestureLeft` | `float` | movement packet | Galaw ng kaliwang kamay (tingnan ang [Mga Galaw ng Kamay](/avatars/hand-gestures/)). |
| `GestureRight` | `float` | movement packet | Galaw ng kanang kamay. |
| `GestureLeftIdx` | `int` | kinakalkula | `Mathf.RoundToInt(GestureLeft)`, na isinusulat sa tuwing may isinusulat na value sa `GestureLeft`. |
| `GestureRightIdx` | `int` | kinakalkula | Parehong pagkalkula para sa kanang kamay. |
| `Toggle` | `int` | movement packet (byte) | State ng napiling toggle, mula `0` hanggang `7`. |
| `Emote` | `int` | movement packet (byte) | Walang emote kapag `0` ang value, habang pinapatakbo ng `1` hanggang `8` ang `Emote1` hanggang `Emote8`. Para sa lokal na manlalaro, bumabalik ang value sa `0` pagkalipas ng 0.1 segundo. |
| `CancelEmote` | `bool` | movement flag | Itinatakda kapag kailangang ihinto ang emote, at sa remote na avatar, tuwing gumagalaw ang manlalaro. |
| `AFK` | `bool` | movement flag | True kapag naka-enable ang VR AFK detection at hindi suot ang headset, o kapag ginamit ang AFK toggle. |
| `IsLocal` | `bool` | kinakalkula | `true` sa lokal na avatar, `false` sa bawat remote na kopya. |
| `IsFriend` | `bool` | kinakalkula | Kung magkaibigan ang gumagamit ng avatar at ang manlalarong nakakakita rito. Laging `false` sa lokal na avatar. |
| `DistanceTo` | `float` | kinakalkula | Distansiya sa metro mula sa lokal na manlalaro hanggang sa avatar. `0` ang value para sa lokal na avatar. |
| `VisemeIdx` | `int` | kinakalkula | Kasalukuyang viseme, mula `0` hanggang `14`, batay sa lip sync ng tumatanggap na client. |
| `VisemeLoudness` | `float` | kinakalkula | Lakas ng viseme. Sa viseme lip sync mode, `1 - peak` ang value habang `0` ang viseme (walang tunog), kaya kailangang baligtarin ang value para makabuo ng curve na sumusunod sa pagsasalita. Sa single-blendshape at jaw-bone mode, ginagamit ang weight nang walang pagbabago. |
| `VelocityX` | `float` | kinakalkula | Velocity sa X axis ng world space, mula sa controller para sa lokal na avatar at sa network root para sa remote na avatar. |
| `VelocityY` | `float` | kinakalkula | Patayong velocity sa Y axis ng world space. |
| `VelocityZ` | `float` | kinakalkula | Velocity sa Z axis ng world space. |
| `IsAnimatorEnabled` | `bool` | kinakalkula | Itinatakda sa `true` kapag nag-load ang remote na avatar, at sa `false` habang naka-cull ito dahil wala sa view, masyadong malayo o dahil sa rank. Walang isinusulat na value para sa lokal na avatar, kaya itakda sa `true` ang default na value. |

:::note[Darating sa public-nightly]
Simula sa build 27075534 (2026-12-02), may sariling kopya ang laro ng mga value ng bawat core parameter. Isinusulat ng laro ang kopyang ito sa Animator sa setup ng avatar, pagkatapos mailapat ang isang clip override (animation ng pag-upo o pagkamatay), kapag pinalitan ang humanoid avatar na ginagamit ng isang remote na avatar, at kapag nakikita na ulit ang isang nakatagong remote na avatar. Sa mga pagkakataong iyon, napapalitan ang mga default na value ng controller para sa mga core parameter. Nagsisimula ang kopya sa `true` para sa `IsAnimatorEnabled` at sa `-1` para sa `DistanceTo`, kaya sa setup pa lamang ng lokal na avatar ay isinusulat na ang `true` para sa `IsAnimatorEnabled` at hindi na kailangan ang default na value ng controller na iminumungkahi sa talahanayan sa itaas.
:::

:::note[Darating sa public-nightly]
Simula sa build 27075534 (2026-12-02), sinusubaybayan ng laro ang `GestureLeftIdx` at `GestureRightIdx` kahit hindi naka-declare ang mga ito sa controller, kaya palaging makukuha ang mga value sa `Player.Core` sa Lua. Para sa remote na avatar, itinatakda na ang `CancelEmote` sa regular na update ng bawat frame sa halip na ilapat ang flag mula sa gumagamit ng avatar. Itinatakda ito sa `true` kung may tumatakbong emote at may input sa paggalaw ang manlalaro, maliban habang tumatakbo ang animation ng pagkamatay sa combat. `false` ang value sa iba pang pagkakataon. Itinatakda pa rin mismo ng laro ang flag sa `true` kapag muling ipinakita ang nakatagong remote na avatar at sa simula at pagtatapos ng animation ng pagkamatay, hanggang sa susunod na regular na update.
:::

### Mga pagbabago sa mga core parameter [#what-changed]

Core parameter na ang `Swimming`, `AFK` at `IsAnimatorEnabled`. Sa mga naunang build ng laro, nasusulatan pa ang `Swimming` at `AFK` at lokal lamang ang mga value. Read-only na ngayon ang dalawa at naipapasa na sa ibang manlalaro ang mga value sa pamamagitan ng mga movement flag. Bagong parameter ang `IsAnimatorEnabled`.

## Mga value ng core parameter sa mga remote na client [#how-core-values-reach-other-players]

Nasa movement packet ng gumagamit ng avatar ang `MovementX`, `MovementY`, `GestureLeft` at `GestureRight` bilang mga float, ang `Emote` at `Toggle` bilang mga byte, at ang `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` at `AFK` bilang mga flag bit. Sa bawat frame, isinusulat ng bawat remote na client ang mga value na ito sa sarili nitong kopya ng avatar.

Sariling state naman ang batayan ng bawat tumatanggap na client sa pagkalkula ng natitirang mga value, kabilang ang `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` at `IsAnimatorEnabled`.

May isang pagbubukod. Habang tumatakbo ang animation ng pagkamatay sa combat, hindi muna inilalapat sa mga remote na avatar ang `Grounded` at `Emote` mula sa packet hanggang matapos ang animation.

:::note[Darating sa public-nightly]
Simula sa build 27075534 (2026-12-02), kasama pa rin ang bit ng `CancelEmote` sa movement packet ng gumagamit ng avatar, pero hindi na ito inilalapat ng mga tumatanggap na client. Kinakalkula na mismo ng bawat client ang `CancelEmote` batay sa kung may tumatakbong emote at kung gumagalaw ang gumagamit ng avatar, kaya kasama na ito sa mga value na kinakalkula ng client.
:::

## Prefix na `#` para sa mga lokal na parameter [#local-only--prefix]

Itinuturing na lokal ang anumang parameter na nagsisimula sa `#` ang pangalan.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Walang konsumo sa budget ng AAS ang mga lokal na parameter at mga `Trigger` dahil hindi sila sini-sync. Lagyan ng prefix na `#` ang pangalan ng mga parameter para sa state ng menu, mga debug toggle o iba pang value na dapat manatili sa lokal na client.

## Pag-sync ng iba pang parameter sa AAS [#everything-else-aas-sync]

Sini-sync sa Advanced Avatar Settings ang parameter kung hindi ito lokal, trigger o core parameter at walang animation curve na kumokontrol dito. Kailangan ding naka-enable ang Advanced Avatar Settings sa `CVRAvatar` (`avatarUsesAdvancedSettings`) at may puwang pa para sa parameter sa budget na 3200 bits. Nasa [Pamamahala ng mga parameter ng AAS](/avatars/aas-bookkeeping/) ang mga detalye.

## Pagbasa mula sa mga script [#scripting-view]

Ilan lamang sa mga parameter ang mababasa ng mga Lua script gamit ang `Player.Core` (tingnan ang [PlayerAPI](/lua/api/player-api#core-parameters)). Kabilang dito ang `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` at `AFK`.

Wala sa `Player.Core` ang `IsLocal`, `IsFriend`, `IsAnimatorEnabled` at `VelocityX/Y/Z`. Kung naka-declare ang mga ito, maaaring basahin ang mga value mula mismo sa avatar gamit ang `Avatar.GetParameterAsBool` o `GetParameterAsFloat`.
