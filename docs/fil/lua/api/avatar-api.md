---
title: "AvatarAPI"
description: "Ang global na AvatarAPI at ang Avatar object: pagkakakilanlan, taas, mga bone, parameter ng Animator at mga larawan ng avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

Dalawang avatar ang makukuha sa `AvatarAPI`. Ang `AvatarAPI.LocalAvatar` ay ang avatar ng lokal na manlalaro, at ang `AvatarAPI.CurrentAvatar` ay ang avatar kung saan tumatakbo ang script. Mula sa isang [Avatar](#avatar), mababasa ang ID, taas, mga humanoid bone at mga parameter ng Animator nito. Puwede ring humingi ng larawan nito. Nasa [Mga event ng avatar](./events#avatar-events) ang dokumentasyon ng mga callback sa pag-load at pag-clear.

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar ng lokal na manlalaro. |
| `CurrentAvatar : Avatar` | Avatar kung saan tumatakbo ang script. Sa mga script ng avatar lamang ito magagamit. Kapag binasa ito sa script ng prop o world, lalabas ang error na `Access to property CurrentAvatar (get) denied in a PROP object context.` (o `WORLD`) at titigil ang script. |

## Avatar [#avatar]

Makukuha ang isang `Avatar` mula sa `AvatarAPI` o sa `Player.Avatar` ng isang [Player](./player-api#player).

### Mga property [#properties]

| Property | Paglalarawan |
| --- | --- |
| `AvatarID : string` | Asset ID ng avatar, o walang laman na string habang walang naka-load na avatar. |
| `Wearer : Player` | Ang [Player](./player-api#player) na gumagamit ng avatar. |
| `IsLoaded : bool` | Kung naka-load ang avatar ng manlalaro sa lokal na client. `false` habang naglo-load ito, habang Lookalike o fallback na pigura ang nakikita dahil na-block o nabigong mag-load ang avatar, at matapos i-unload ang nakatagong avatar (tingnan ang [Mga event ng avatar](./events#avatar-events)). |
| `IsHuman : bool` | Kung humanoid ang Animator ng avatar. |

### Taas [#height]

| Method | Paglalarawan |
| --- | --- |
| `GetHeight() : float` | Taas ng avatar. Ibinabalik ang taas ng viewpoint kung walang naka-load na avatar. |
| `GetInitialHeight() : float` | Paunang taas ng avatar. `1.6` kung walang naka-load na avatar. |

### Mga bone [#bones]

| Method | Paglalarawan |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Kung mayroon ang avatar ng tinukoy na humanoid bone. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Posisyon ng bone sa world space, o `nil` kung wala ang bone. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation ng bone sa world space, o `nil` kung wala ang bone. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Parehong value, o `nil` kung wala ang bone. |

Ang `HumanBodyBones` ay mula sa module na `UnityEngine`, gaya ng `UnityEngine.HumanBodyBones.Head`.

### Mga parameter ng Animator [#animator-parameters]

| Method | Paglalarawan |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Kung nasa Animator ng avatar ang tinukoy na parameter. |
| `GetParameterAsBool(string parameterName) : bool` | Value ng parameter bilang bool, o `nil` kung wala ang parameter. |
| `GetParameterAsInt(string parameterName) : int` | Value ng parameter bilang int, o `nil` kung wala ang parameter. |
| `GetParameterAsFloat(string parameterName) : float` | Value ng parameter bilang float, o `nil` kung wala ang parameter. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Itinatakda ang parameter. Kino-convert ang value sa aktuwal na type ng parameter. |

Pareho ang mga patakaran ng `SetParameter` at ng iba pang [setter ng parameter](/avatars/parameter-setters/), kaya read-only ang mga [core parameter](/avatars/animator-parameters/) gaya ng `MovementX` o `GestureLeft` at nilalaktawan ang mga ito nang walang abiso. Sa avatar ng lokal na manlalaro, katulad ng pagbabago mula sa menu ang epekto nito. Umaabot sa ibang manlalaro ang mga naka-sync na parameter at ipinapakita sa Advanced Avatar Settings sa Quick Menu at Main Menu ang bagong value. Sa avatar ng remote na manlalaro, sa lokal na client lamang nagbabago ang value.

Walang ginagawa ang `SetParameter` sa float, int o bool na parameter kapag katumbas ng bagong value ang huling value na isinulat dito ng laro, kahit direktang binago ang Animator pagkatapos noon (halimbawa, gamit ang setter ng `Animator` sa Lua). Hindi saklaw nito ang mga trigger na parameter, na muling nagti-trigger sa bawat tawag. Iwasang pagsabayin ang dalawang paraan ng pagsulat sa iisang parameter kung kailangang magkabisa ulit ang parehong value. Nasa [Mga setter ng parameter](/avatars/parameter-setters/) ang mga detalye.

Puwedeng tawagin ng anumang script ang `SetParameter`, anuman ang content na kinalalagyan nito o kung sino ang may-ari. Kaya puwede ring magtakda ng parameter sa lokal na avatar ang script ng world o prop. Kapag naka-on ang toggle para sa pagpapatakbo, sa client lamang ng gumagamit ng avatar tumatakbo ang script ng avatar. Kaya binabago ng `AvatarAPI.CurrentAvatar.SetParameter(...)` ang sariling avatar ng gumagamit nito at umaabot sa ibang manlalaro ang mga naka-sync na parameter.

### Larawan ng avatar [#avatar-picture]

Kailangang ma-download muna ang larawan, kaya walang ibinabalik na value ang `RequestImage` at tinatawag nito ang ibinigay na function kapag natapos ang kahilingan. Makikita ang paggamit nito sa halimbawang [Larawan sa profile at larawan ng avatar](../examples/player-profile-picture).

| Method | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihingi ng larawan ng avatar. Ipasa ang `true` para makatanggap ng `Texture` sa halip na `Texture2D`. |
| `callback(texture, avatarId)` | Tinatawag kasama ang texture (o `nil` kung nabigong mag-download) at ang ID ng avatar. |
