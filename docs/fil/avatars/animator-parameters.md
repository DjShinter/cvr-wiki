---
title: "Mga Parameter ng Animator"
description: "Mga parameter na binabasa o sinusulatan ng build ng ChilloutVR sa Animator ng avatar, kasama ang 25 core parameter, kung paano sila nakakarating sa ibang manlalaro, ang lokal na prefix na #, at kung paano sila binabasa sa mga script."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "627de9fda7c4"
---

Kinokontrol ng laro ang 25 parameter sa Animator ng avatar mo na nakalista sa `AvatarDefinitions.CoreParameter`. I-declare ang parameter na may tugmang pangalan at uri at ang laro na ang magsusulat ng value nito. Hindi ito masusulatan ng mga script, OSC o AAS menu. Sa client ng ibang manlalaro, kinukuha ang mga value sa movement packet mo o kinakalkula mismo ng client. Ang iba pang parameter ay dumadaan sa [Advanced Avatar Settings](/avatars/aas-bookkeeping/) para mag-sync.

## Mga core parameter

Read-only ang lahat ng 25 core parameter para sa mga external na setter (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters/)). Ang laro mismo ang nagsusulat ng mga value gamit ang mga property na may nakatakdang uri sa `AvatarAnimatorManager`.

| Pangalan | Uri | Paano nakakarating sa ibang manlalaro | Mga detalye |
| --- | --- | --- | --- |
| `MovementX` | `float` | movement packet | Input sa paggalaw pakaliwa o pakanan. Para sa lokal na manlalaro, minumultiply ang input sa sprint multiplier at hinahati sa sprint multiplier ng world. Kaya mas mababa sa `1.0` ang paglakad at umaabot sa `1.0` ang pag-sprint. |
| `MovementY` | `float` | movement packet | Input sa paggalaw pasulong, pareho ang pag-scale. |
| `Grounded` | `bool` | movement flag | True habang nakalapat sa lupa, lumalangoy, nakaupo o naka-pause. |
| `Crouching` | `bool` | movement flag | Kung nakasquat ang avatar. |
| `Prone` | `bool` | movement flag | Kung nakadapa ang avatar. |
| `Flying` | `bool` | movement flag | True habang lumilipad o gumagamit ng mga control para sa zero gravity. |
| `Sitting` | `bool` | movement flag | True habang nasa upuan. |
| `Swimming` | `bool` | movement flag | True habang ginagamit ng controller ang swimming animation. |
| `GestureLeft` | `float` | movement packet | Galaw ng kaliwang kamay. Tingnan ang [Mga Galaw ng Kamay](/avatars/hand-gestures/). |
| `GestureRight` | `float` | movement packet | Galaw ng kanang kamay. |
| `GestureLeftIdx` | `int` | kinakalkula | `Mathf.RoundToInt(GestureLeft)`. Isinusulat tuwing sinusulatan ang `GestureLeft`. |
| `GestureRightIdx` | `int` | kinakalkula | Ganoon din para sa kanang kamay. |
| `Toggle` | `int` | movement packet (byte) | Napiling toggle state, mula `0` hanggang `7`. |
| `Emote` | `int` | movement packet (byte) | Walang emote sa `0`. Pinapatakbo ng `1` hanggang `8` ang `Emote1` hanggang `Emote8`. Sa lokal na manlalaro, bumabalik ito sa `0` pagkalipas ng 0.1 segundo. |
| `CancelEmote` | `bool` | movement flag | Sine-set kapag kailangang ihinto ang emote. Sine-set din ito sa remote na avatar tuwing gumagalaw ang manlalaro. |
| `AFK` | `bool` | movement flag | True kapag naka-on ang VR AFK detection at hindi suot ang headset, o kapag ginamit ang AFK toggle. |
| `IsLocal` | `bool` | kinakalkula | `true` sa lokal na avatar, `false` sa bawat remote na kopya. |
| `IsFriend` | `bool` | kinakalkula | Kung friend ng tumitingin ang gumagamit ng avatar. Laging `false` sa lokal na avatar. |
| `DistanceTo` | `float` | kinakalkula | Distansiya mula sa lokal na manlalaro hanggang sa avatar na ito, sa metro. `0` sa lokal na avatar. |
| `VisemeIdx` | `int` | kinakalkula | Kasalukuyang viseme mula `0` hanggang `14`, galing sa lip sync ng tumatanggap na client. |
| `VisemeLoudness` | `float` | kinakalkula | Lakas ng viseme. Sa viseme lip sync mode, `1 - peak` ang value habang `0` ang viseme (tahimik), kaya baligtarin ang value kung gusto mo ng curve na sumusunod sa pagsasalita. Sa single-blendshape at jaw-bone mode, direktang ginagamit ang weight. |
| `VelocityX` | `float` | kinakalkula | Velocity sa X axis sa world space. Galing ito sa controller para sa lokal na avatar, at sa network root para sa remote na avatar. |
| `VelocityY` | `float` | kinakalkula | Velocity sa Y axis (patayo) sa world space. |
| `VelocityZ` | `float` | kinakalkula | Velocity sa Z axis sa world space. |
| `IsAnimatorEnabled` | `bool` | kinakalkula | Sine-set sa `true` kapag nag-load ang remote na avatar at sa `false` habang naka-cull ito (wala sa view, masyadong malayo o dahil sa rank). Hindi ito sinusulatan sa lokal na avatar, kaya gawing `true` ang default. |

:::note[Coming in public-nightly]
Mula sa build 27075534 (2026-12-02), may sariling kopya ang laro ng bawat core value. Isinusulat nito ang mga value sa Animator sa setup ng avatar, pagkatapos i-apply ang clip override (animation ng pag-upo o pagkamatay), kapag pinalitan ang humanoid avatar ng isang remote na avatar, at kapag muling lumitaw ang isang nakatagong remote na avatar. Napapalitan ang mga default na value ng controller para sa mga core parameter sa mga pagkakataong iyon. Nagsisimula ang kopya sa `true` para sa `IsAnimatorEnabled` at sa `-1` para sa `DistanceTo`. Kaya sine-set na ngayon sa `true` ang `IsAnimatorEnabled` sa setup ng lokal na avatar at hindi na ito umaasa sa default ng controller na binanggit sa table sa itaas.
:::

:::note[Coming in public-nightly]
Mula sa build 27075534 (2026-12-02), sinusubaybayan ang `GestureLeftIdx` at `GestureRightIdx` kahit hindi sila naka-declare sa controller, kaya laging ibinibigay ng `Player.Core` sa Lua ang mga value nila. Sa remote na avatar, ang regular na update sa bawat frame ang nagse-set ng `CancelEmote` batay sa lokal na kalkulasyon ng client. Sine-set lang ito sa `true` habang may tumatakbong emote at may movement input ang manlalaro, maliban habang tumatakbo ang combat death animation. `false` ito sa ibang pagkakataon. Sapilitan pa ring sine-set ng laro sa `true` kapag muling ipinakita ang nakatagong remote na avatar at sa simula at dulo ng death animation, hanggang sa susunod na regular na update.
:::

### Ano ang nagbago

Core parameter na ngayon ang `Swimming`, `AFK` at `IsAnimatorEnabled`. Sa mga naunang build ng laro, nasusulatan ang `Swimming` at `AFK` at lokal lang ang mga ito. Read-only na sila ngayon at nakakarating sa ibang manlalaro sa pamamagitan ng mga movement flag. Bago ang `IsAnimatorEnabled`.

## Paano nakakarating sa ibang manlalaro ang mga core value

Bitbit ng movement packet mo ang `MovementX`, `MovementY`, `GestureLeft` at `GestureRight` bilang mga float, ang `Emote` at `Toggle` bilang mga byte, at ang `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `CancelEmote`, `Swimming` at `AFK` bilang mga flag bit. Isinusulat ng bawat remote na client ang mga ito sa kopya nito ng avatar mo sa bawat frame.

Kinakalkula ng bawat tumatanggap na client ang iba pa gamit ang sarili nitong state. Kabilang dito ang `GestureLeftIdx`, `GestureRightIdx`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` at `IsAnimatorEnabled`.

Habang tumatakbo ang combat death animation, pansamantalang hindi ina-apply sa mga remote na avatar ang `Grounded` at `Emote` mula sa packet. Itinutuloy ito pagkatapos ng animation.

:::note[Coming in public-nightly]
Mula sa build 27075534 (2026-12-02), ipinapadala pa rin ang bit ng `CancelEmote` sa movement packet mo, pero hindi na ito ina-apply ng mga tumatanggap na client. Kinakalkula na ng bawat isa ang `CancelEmote` batay sa kung may tumatakbo kang emote at kung gumagalaw ka, kaya kasama na ito sa mga kinakalkulang value sa itaas.
:::

## Prefix na `#` para sa mga lokal na parameter

Lokal ang parameter kung nagsisimula sa `#` ang pangalan nito.

```csharp
public static bool IsLocalParameter(string name) => name.StartsWith("#");
```

Hindi sini-sync ang mga lokal na parameter at mga `Trigger`, at wala silang konsumo sa budget ng AAS. Simulan sa `#` ang pangalan ng mga parameter para sa state ng menu, mga debug toggle o anumang gusto mong manatili sa client mo.

## Pag-sync ng iba pang parameter sa AAS

Sini-sync ng Advanced Avatar Settings ang parameter kung hindi ito lokal, trigger, core parameter o kontrolado ng animation curve. Kailangan ding naka-enable ang Advanced Avatar Settings sa `CVRAvatar` (`avatarUsesAdvancedSettings`) at kasya ang parameter sa 3200-bit na budget. Nasa [Pagsubaybay sa mga Parameter ng AAS](/avatars/aas-bookkeeping/) ang mga detalye.

## Pagbasa mula sa mga script

Mababasa ng mga Lua script ang ilan sa mga parameter na ito gamit ang `Player.Core` (tingnan ang [PlayerAPI](/lua/api/player-api#core-parameters)). Kabilang dito ang `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` at `AFK`.

Wala sa `Player.Core` ang `IsLocal`, `IsFriend`, `IsAnimatorEnabled` at `VelocityX/Y/Z`. Kung naka-declare ang mga ito sa avatar, basahin ang mga ito mula roon gamit ang `Avatar.GetParameterAsBool` o `GetParameterAsFloat`.
