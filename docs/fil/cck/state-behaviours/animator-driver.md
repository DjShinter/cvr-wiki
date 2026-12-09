---
title: "Animator Driver (State Behaviour)"
description: "State behaviour na nagtatakda, kumokopya, nagra-randomize o nagkakalkula ng mga parameter ng Animator sa pagpasok o paglabas sa state."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Nagpapatakbo ang state behaviour na Animator Driver ng isang listahan ng mga task sa pagpasok sa state at isa pang listahan sa paglabas. Sumusulat ang bawat task sa isang parameter mula sa constant, ibang parameter, random na numero o simpleng kalkulasyon. Angkop ito para sa mga counter, random na idle, logic ng menu at iba pang dapat tumakbo nang minsan sa bawat pagbabago ng state.

Nasa state ng Animator ang behaviour na ito. Ang component na [CVR Animator Driver](/cck/components/cvr-animator-driver) ay nasa GameObject at kumokopya ng mga animated float slot sa ibang Animator kada frame.

## Mga field [#fields]

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | walang laman | Tumatakbo ang mga task sa pagkakasunod ng listahan sa `OnStateEnter`. Lumalabas bilang On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | walang laman | Tumatakbo ang mga task sa pagkakasunod ng listahan sa `OnStateExit`. Lumalabas bilang On Exit Tasks. |
| `localOnly` | `bool` | `false` | Nilalaktawan ang mga task sa mga remote na kopya ng avatar at sa mga prop na ibang manlalaro ang nag-spawn. Tingnan ang [Mga tuntunin sa sync](#sync-rules). |

Ipinapakita ng inspector ang bawat task bilang formula, gaya ng `Counter = Counter + 1`. May mga opsyon sa menu upang ilipat ang isang task o lahat ng task sa kabilang listahan ng enter o exit. Hindi maaaring i-edit ang driver habang nasa play mode.

## Mga field ng task [#task-fields]

Ang bawat entry ay `ABI.CCK.Components.AnimatorDriverTask`.

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Type ng parameter na susulatan, na maaaring `None`, `Float`, `Int`, `Bool` o `Trigger`. Kinukuha ito ng editor sa controller kapag napili ang parameter. |
| `targetName` | `string` | walang laman | Pangalan ng parameter na susulatan. |
| `op` | `Operator` | `Set` | Operasyon mula sa talahanayan sa ibaba. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Pinagmulan ng bawat operand, na maaaring `Static`, `Parameter` o `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constant para sa `Static` o minimum para sa `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maximum para sa `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Type ng source parameter para sa `Parameter`. |
| `aName`, `bName`, `cName` | `string` | walang laman | Pangalan ng source parameter para sa `Parameter`. |

Ang operand na `Random` ay `Random.Range(min, max)` para sa mga float. Binabasa ng operand na `Parameter` ang Bool bilang `1` o `0`, ang Int gamit ang `GetInteger` at ang Float gamit ang `GetFloat`. `0` ang nababasa sa source na Trigger o `None`.

## Mga operator [#operators]

Palaging binabasa ang operand na A. Binabasa ang B para sa lahat ng operator maliban sa `Set`, `IPart` at `FPart`, at ang C para lamang sa `Conditional`. Float ang bawat resulta hanggang sa isulat ito.

| Operator | Resulta |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (float remainder sa C#, pinananatili ang sign ng A) |
| `Power` | A na itinataas sa power na B |
| `Log` | Logarithm ng A na may base na B |
| `Equal`, `NotEqual` | `1` o `0`, na inihahambing gamit ang `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` o `0` |
| `IPart` | Pinakamalaking integer na hindi lalampas sa A |
| `FPart` | A bawas ang pinakamalaking integer na hindi lalampas sa A |
| `LogicalAnd`, `LogicalOr` | `1` o `0`, itinuturing na true ang `0.5` pataas |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | Tinatanggal ang fractional part ng A at B upang maging `int` bago pagsamahin |
| `LeftShift`, `RightShift` | Tinatanggal ang fractional part ng A upang maging `int`, pagkatapos ay inililipat nang B bit |
| `RotateLeft`, `RotateRight` | Tinatanggal ang fractional part ng A upang maging `int`, pagkatapos ay iniikot ang mga bit ayon sa B modulo 32 |
| `Conditional` | B kung `0.5` o higit pa ang A, at C kung mas mababa |

`LessThen` at `MoreThen` ang baybay ng dalawang operator sa build ng laro. Numero ang ginagamit sa pag-store ng mga operator, kaya walang epekto ang baybay sa controller.

Sa pagsulat ng resulta, nagiging true ang target na Bool sa `0.5` pataas, at nira-round ang target na Int gamit ang `Mathf.RoundToInt`. Gumagana ang target na Trigger sa `0.5` pataas. Walang epekto ang mas mababang resulta.

## Pagpasok at paglabas [#enter-and-exit]

Tumatakbo ang lahat ng enter task ayon sa pagkakasunod sa pagpasok sa state. Pagkatapos nito, sa paglabas na muli tumatakbo nang sunod-sunod ang lahat ng exit task. Binabasa ng bawat task ang mga parameter sa sandaling tumakbo ito. Kaya makikita ng kasunod na task sa listahan ang isinulat ng nauna kung direkta itong naisulat sa Animator. Sa play mode ng Unity gamit ang CCK, direktang sumusulat ang driver sa Animator at walang tuntunin sa sync.

## Mga tuntunin sa sync [#sync-rules]

Sa unang pagtakbo, tinutukoy ng behaviour ang uri ng Animator na kinalalagyan nito (tingnan ang [Mga State Behaviour](/cck/state-behaviours/)). Ito ang batayan kung tatakbo ang mga task at kung paano isusulat ang resulta.

| Animator | Kailan tumatakbo | Paraan ng pagsulat |
| --- | --- | --- |
| Pangunahing Animator ng lokal na avatar | Palagi | `PlayerSetup.ChangeAnimatorParam`, gaya ng ginagamit ng menu. Naipapadala sa ibang manlalaro ang mga naka-sync na parameter at nilalaktawan ang mga read-only. |
| Pangunahing Animator ng avatar ng ibang manlalaro | Kapag naka-off ang Local Only | Sa Animator manager ng remote na kopya. Nananatili sa lokal na client ang pagbabago. |
| Animator ng prop sa client ng nag-spawn | Palagi | Kung may sync value ang [CVR Spawnable](/cck/components/cvr-spawnable) na gumagamit ng pangalang iyon, itinatakda ang sync value at sini-sync ito sa iba. Kung wala, direktang sinusulatan ang Animator. |
| Animator ng prop sa iba pang client | Kapag naka-off ang Local Only | Direkta sa Animator. Nananatili sa client na iyon ang pagbabago. |
| Mga Animator ng world at mga sub-Animator ng avatar | Palagi, anuman ang Local Only | Direkta sa Animator sa bawat client. |

I-on ang Local Only kapag sumusulat ang driver sa naka-sync na parameter. Minsan lamang kinakalkula ng may-ari ang value at natatanggap ito ng iba sa sync, kaya walang magkasalungat na pagsulat mula sa mga remote na client. Iwan itong naka-off kung dapat magkalkula ang bawat client, gaya ng sa lokal na parameter na `#` ng avatar. Hiwalay na bumubuo ng random na operand ang bawat client na nagpapatakbo ng task. Magkakatugma lamang ang random na value sa mga manlalaro kung sa naka-sync na parameter ito isinusulat ng may-ari.

Kabilang sa uri na “iba pa” ang mga sub-Animator ng avatar. Tumatakbo ang driver sa sub-Animator sa bawat client anuman ang Local Only at hindi dumadaan sa sync ng parameter ng avatar.

## Mga avatar, prop at world [#avatars-props-and-worlds]

| Content | Mga detalye |
| --- | --- |
| Avatar | Gumagana sa pangunahing Animator na may kumpletong sync para sa gumagamit. Tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters) para sa pagpasa ng pagbabago sa ibang manlalaro. |
| Prop | Nagkokontrol ang nag-spawn ng mga sync value ayon sa pangalan ng parameter. Sa ibang manlalaro, tumatakbo lamang ito kung naka-off ang Local Only at lokal lamang ang mga pagbabago. |
| World | Tumatakbo sa bawat client. Walang sariling sini-sync ang driver, kaya gumamit ng mga value na pareho na sa lahat ng client. |

## Mga kaugnay na pahina [#related]

Magagamit din ang parehong type sa Lua. Tingnan ang [Mga binding ng CCK](/lua/api/bindings-cck).
