---
title: "Animator Driver (State Behaviour)"
description: "State behaviour na nagtatakda, kumokopya, nagra-randomize o nagkakalkula ng mga parameter ng animator sa pagpasok o paglabas sa state."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

May dalawang listahan ng mga task para sa mga parameter ang state behaviour na Animator Driver. Pinapatakbo ang isa sa pagpasok sa state ng animator at ang isa naman sa paglabas. Nagsusulat ang bawat task sa isang parameter ng constant, value ng ibang parameter, random na numero o resulta ng simpleng kalkulasyon. Gamitin ito para sa mga counter, random na idle animation, logic ng menu at iba pang kailangang gawin nang isang beses sa bawat pagbabago ng state.

Magkaiba ito at ang component na [CVR Animator Driver](/cck/components/cvr-animator-driver). Nasa GameObject ang component na iyon at kumokopya ng mga animated float slot papunta sa iba pang animator kada frame. Nasa state ng animator ang behaviour na ito.

## Mga field [#fields]

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | walang laman | Isinasagawa ang mga task ayon sa pagkakasunod-sunod sa listahan sa pagpasok sa state. Lumalabas bilang On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | walang laman | Isinasagawa ang mga task ayon sa pagkakasunod-sunod sa listahan sa paglabas sa state. Lumalabas bilang On Exit Tasks. |
| `localOnly` | `bool` | `false` | Nilalaktawan ang mga task sa mga remote na kopya ng avatar at sa mga prop na hindi ang lokal na manlalaro ang nag-spawn. Tingnan ang [Mga tuntunin sa pag-sync](#sync-rules). |

Sa Inspector, makikita ang bawat task bilang formula, gaya ng `Counter = Counter + 1`. May mga opsyon sa menu para ilipat ang isang task o lahat ng task mula sa listahan para sa pagpasok papunta sa listahan para sa paglabas, o pabalik. Hindi puwedeng i-edit ang driver sa Play Mode.

## Mga field ng task [#task-fields]

May mga sumusunod na field ang bawat entry sa dalawang listahan.

| Pangalan | Uri | Default | Paglalarawan |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Type ng parameter na susulatan: `None`, `Float`, `Int`, `Bool` o `Trigger`. Kinukuha ito ng editor mula sa controller kapag pumili ng parameter. |
| `targetName` | `string` | walang laman | Pangalan ng parameter na susulatan. |
| `op` | `Operator` | `Set` | Operasyon, ayon sa talahanayan sa ibaba. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Pinagmumulan ng bawat operand: `Static`, `Parameter` o `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constant para sa `Static` o pinakamababang value para sa `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Pinakamataas na value para sa `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Type ng source parameter para sa `Parameter`. |
| `aName`, `bName`, `cName` | `string` | walang laman | Pangalan ng source parameter para sa `Parameter`. |

Gumagamit ang operand na `Random` ng `Random.Range(min, max)` para sa mga float. Binabasa ng operand na `Parameter` ang Bool bilang `1` o `0`, ang Int gamit ang `GetInteger` at ang Float gamit ang `GetFloat`. Kung Trigger o `None` ang source, `0` ang nakukuhang value.

## Mga operator [#operators]

Laging binabasa ang operand na A. Binabasa ang B sa lahat ng operator maliban sa `Set`, `IPart` at `FPart`, at ang C sa `Conditional` lamang. Float ang lahat ng resulta hanggang sa isulat ang mga ito.

| Operator | Resulta |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (float remainder sa C#, pinananatili ang sign ng A) |
| `Power` | A na itinataas sa power na B |
| `Log` | Logarithm ng A na may base na B |
| `Equal`, `NotEqual` | `1` o `0`, gamit ang `Mathf.Approximately` sa paghahambing |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` o `0` |
| `IPart` | Pinakamalaking integer na hindi hihigit sa A |
| `FPart` | A na binawasan ng pinakamalaking integer na hindi hihigit sa A |
| `LogicalAnd`, `LogicalOr` | `1` o `0`, itinuturing na true ang mga value na `0.5` pataas |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | Inaalis ang fractional part ng A at B upang maging `int`, saka pinagsasama ang mga bit |
| `LeftShift`, `RightShift` | Inaalis ang fractional part ng A upang maging `int`, saka inililipat ang mga bit nang B posisyon |
| `RotateLeft`, `RotateRight` | Inaalis ang fractional part ng A upang maging `int`, saka iniikot ang mga bit nang B modulo 32 na posisyon |
| `Conditional` | B kung `0.5` o higit pa ang A, kung hindi ay C |

`LessThen` at `MoreThen` ang baybay ng dalawang operator sa build ng laro. Numero ang ginagamit sa pag-save ng mga operator kaya walang epekto ang kaibhan ng baybay sa controller.

Kapag isinulat ang resulta sa target na Bool, nagiging true ito sa `0.5` o higit pa. Kung Int ang target, nira-round ito sa pinakamalapit na buong numero (kung eksaktong nasa gitna, gaya ng `2.5`, pinipili ang even na numero). Kung Trigger ang target, nagti-trigger ito sa resultang `0.5` pataas. Walang epekto ang mas mababang resulta sa mga animator ng prop at world at sa mga sub-animator ng avatar. Sa pangunahing animator ng avatar (lokal na avatar man o lokal na kopya ng avatar ng ibang manlalaro), nire-reset nito ang trigger na na-set na pero hindi pa nagagamit sa transition.

## Pagpasok at paglabas sa state [#enter-and-exit]

Sunod-sunod na tumatakbo ang lahat ng task para sa pagpasok kapag pumasok sa state. Wala nang nangyayari hanggang sa paglabas sa state, kung kailan sunod-sunod namang tumatakbo ang lahat ng task para sa paglabas. Binabasa ng mga task ang mga parameter sa mismong oras ng pagtakbo, kaya nakukuha ng kasunod na task sa parehong listahan ang value na isinulat ng nauna kung direkta itong isinulat sa animator. Sa Play Mode ng Unity gamit ang CCK, direktang nagsusulat ang driver sa animator nang walang tuntunin sa pag-sync.

## Mga tuntunin sa pag-sync [#sync-rules]

Sa unang pagtakbo ng behaviour, tinutukoy nito ang uri ng animator na kinalalagyan nito (tingnan ang [Mga State Behaviour](/cck/state-behaviours/)). Dito nakabatay kung tatakbo ang mga task at kung paano isusulat ang resulta.

| Animator | Kailan tumatakbo | Paraan ng pagsulat |
| --- | --- | --- |
| Pangunahing animator ng lokal na avatar | Palagi | Gaya ng paraan ng pagsulat ng menu na Advanced Settings. Karaniwang naipapadala sa ibang manlalaro ang mga naka-sync na parameter, at nilalaktawan ang mga read-only na parameter (tingnan ang [Mga Setter ng Parameter](/avatars/parameter-setters)). |
| Pangunahing animator ng avatar ng ibang manlalaro | Kapag naka-off lamang ang Local Only | Sa lokal na kopya lang ng avatar ng ibang manlalaro. Nananatili ang pagbabago sa lokal na client. |
| Animator ng prop sa client ng nag-spawn | Palagi | Kung may sync value sa [CVR Spawnable](/cck/components/cvr-spawnable) na gumagamit ng pangalan ng parameter na ito, itinatakda ang sync value at sini-sync sa iba. Kung wala, direktang isinusulat ang value sa animator. |
| Animator ng prop sa mga client ng lahat ng iba pang manlalaro | Kapag naka-off lamang ang Local Only | Direkta sa animator. Nananatili ang pagbabago sa client na iyon. |
| Mga animator ng world at mga sub-animator ng avatar | Palagi, binabalewala ang Local Only | Direkta sa animator sa bawat client. |

I-on ang Local Only kung nagsusulat ang driver sa naka-sync na parameter. Isang beses kinakalkula ng may-ari ang value at natatanggap ito ng lahat ng iba sa pag-sync, kaya walang magkakasalungat na pagbabago mula sa mga remote na client. Panatilihing naka-off ang Local Only kung kailangang magkalkula ang bawat client ng sariling value, gaya ng lokal na parameter na `#` sa avatar. Hiwalay na bumubuo ng random na value ang bawat client na nagpapatakbo ng task, kaya magkakapareho lang ang random na value sa lahat ng manlalaro kung itatakda ito ng may-ari sa naka-sync na parameter.

Itinuturing na "iba pang" animator ang mga sub-animator ng avatar. Tumatakbo sa bawat client ang driver sa sub-animator anuman ang setting ng Local Only at hindi kailanman dumadaan sa pag-sync ng mga parameter ng avatar.

## Mga avatar, prop at world [#avatars-props-and-worlds]

| Content | Mga detalye |
| --- | --- |
| Mga avatar | Gumagana sa pangunahing animator nang may kumpletong pag-sync para sa gumagamit ng avatar. Nasa [Mga Setter ng Parameter](/avatars/parameter-setters) ang paraan ng pagpasa ng pagbabago sa ibang manlalaro. |
| Mga prop | Kinokontrol ng nag-spawn ang mga sync value batay sa pangalan ng parameter. Tumatakbo lang ito sa iba pang manlalaro kung naka-off ang Local Only, at sa kani-kanilang client lang nananatili ang mga pagbabago. |
| Mga world | Tumatakbo sa bawat client. Walang sini-sync ang driver mismo, kaya ibatay ang mga task sa mga value na pareho na sa lahat ng client. |

## Mga kaugnay na pahina [#related]

Magagamit din sa Lua ang parehong type. Tingnan ang [Mga binding ng CCK](/lua/api/bindings-cck).
