---
title: "Mga Parameter ng Animator"
description: "Lahat ng parameter ng Animator ng avatar na binabasa o sinusulatan ng build ng ChilloutVR, kasama ang 25 core parameter, ang pagpasa ng mga value sa ibang manlalaro, ang prefix na # para sa mga lokal na parameter at ang pagbasa mula sa mga script."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "033705b54b1a"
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
| `CancelEmote` | `bool` | kinakalkula | Itinatakda kapag kailangang ihinto ang emote. Kinakalkula ito sa bawat frame para sa mga remote na kopya, gaya ng inilalarawan sa ibaba. |
| `AFK` | `bool` | movement flag | True kapag naka-enable ang VR AFK detection at hindi suot ang headset, o kapag ginamit ang AFK toggle. |
| `IsLocal` | `bool` | kinakalkula | `true` sa lokal na avatar, `false` sa bawat remote na kopya. |
| `IsFriend` | `bool` | kinakalkula | Kung magkaibigan ang gumagamit ng avatar at ang manlalarong nakakakita rito. Laging `false` sa lokal na avatar. |
| `DistanceTo` | `float` | kinakalkula | Distansiya sa metro mula sa lokal na manlalaro hanggang sa avatar. `0` ang value para sa lokal na avatar. |
| `VisemeIdx` | `int` | kinakalkula | Kasalukuyang viseme, mula `0` hanggang `14`, batay sa lip sync ng tumatanggap na client. |
| `VisemeLoudness` | `float` | kinakalkula | Lakas ng viseme. Sa viseme lip sync mode, `1 - peak` ang value habang `0` ang viseme (walang tunog), kaya kailangang baligtarin ang value para makabuo ng curve na sumusunod sa pagsasalita. Sa single-blendshape at jaw-bone mode, ginagamit ang weight nang walang pagbabago. |
| `VelocityX` | `float` | kinakalkula | Velocity sa X axis ng world space, mula sa controller para sa lokal na avatar at sa network root para sa remote na avatar. |
| `VelocityY` | `float` | kinakalkula | Patayong velocity sa Y axis ng world space. |
| `VelocityZ` | `float` | kinakalkula | Velocity sa Z axis ng world space. |
| `IsAnimatorEnabled` | `bool` | kinakalkula | `true` mula sa setup. Sa remote na avatar, `false` ito habang naka-cull ang avatar dahil wala sa view, masyadong malayo o dahil sa rank. |

May sariling kopya ang laro ng bawat core value at isinusulat nito ang buong kopya sa Animator sa setup ng avatar, pagkatapos mailapat ang clip override (animation ng pag-upo o pagkamatay), kapag pinalitan ang humanoid avatar na ginagamit ng remote na avatar, at kapag nakikita na ulit ang isang nakatagong remote na avatar. Napapalitan sa mga pagkakataong ito ang mga default na value ng controller para sa mga core parameter. Nagsisimula ang kopya sa `true` para sa `IsAnimatorEnabled` at `-1` para sa `DistanceTo`, kaya `true` ang isinusulat para sa `IsAnimatorEnabled` sa setup ng bawat avatar, pati ng lokal na avatar. Sinusubaybayan din sa kopyang ito ang `GestureLeftIdx` at `GestureRightIdx` kahit hindi naka-declare sa controller, kaya palaging makukuha ang mga ito sa `Player.Core` sa Lua.

### Mga pagbabago sa mga core parameter [#what-changed]

Core parameter na ang `Swimming`, `AFK` at `IsAnimatorEnabled`. Sa mga naunang build ng laro, nasusulatan pa ang `Swimming` at `AFK` at lokal lamang ang mga value. Read-only na ngayon ang dalawa at naipapasa na sa ibang manlalaro ang mga value sa pamamagitan ng mga movement flag. Bagong parameter ang `IsAnimatorEnabled`.

## Mga value ng core parameter sa mga remote na client [#how-core-values-reach-other-players]

Nasa movement packet ng gumagamit ng avatar ang `MovementX`, `MovementY`, `GestureLeft` at `GestureRight` bilang mga float, ang `Emote` at `Toggle` bilang mga byte, at ang `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` at `AFK` bilang mga flag bit. Sa bawat frame, isinusulat ng bawat remote na client ang mga value na ito sa sarili nitong kopya ng avatar. Nasa packet pa rin ang bit ng `CancelEmote`, pero hindi ito inilalapat ng mga tumatanggap na client.

May isang pagbubukod. Habang tumatakbo ang animation ng pagkamatay sa combat, hindi muna inilalapat sa mga remote na avatar ang `Grounded` at `Emote` mula sa packet hanggang matapos ang animation.

Sariling state ang batayan ng bawat tumatanggap na client sa pagkalkula ng natitirang mga value na `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` at `IsAnimatorEnabled`.

Sa regular na update ng bawat frame, `true` lamang ang `CancelEmote` sa remote na avatar kung may tumatakbong emote at may input sa paggalaw ang manlalaro, maliban habang tumatakbo ang animation ng pagkamatay sa combat. `false` ito sa ibang pagkakataon. Itinatakda rin ito mismo ng laro sa `true` kapag muling ipinakita ang nakatagong remote na avatar at sa simula at pagtatapos ng animation ng pagkamatay, hanggang sa susunod na regular na update. Bago ang 2026.4.0, inilalapat ng mga tumatanggap na client ang flag na `CancelEmote` ng gumagamit ng avatar mula sa packet.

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
