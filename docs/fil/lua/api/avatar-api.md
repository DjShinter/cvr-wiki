---
title: "AvatarAPI"
description: "Reperensiya ng global na AvatarAPI at ng Avatar object para sa pagkakakilanlan, taas, mga bone, mga parameter ng Animator at larawan ng avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Dalawang avatar ang makukuha mula sa `AvatarAPI`. Ang `AvatarAPI.LocalAvatar` ang avatar ng lokal na manlalaro, at ang `AvatarAPI.CurrentAvatar` ang avatar kung saan tumatakbo ang script. Sa [Avatar](#avatar) maaaring basahin ang ID, taas, mga humanoid bone at mga parameter ng Animator, at humiling ng larawan ng avatar. Nasa [Mga event ng avatar](./events#avatar-events) ang mga callback para sa pag-load at pag-clear ng avatar.

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `LocalAvatar : Avatar` | Tinutukoy ang avatar ng lokal na manlalaro. |
| `CurrentAvatar : Avatar` | Tinutukoy ang avatar kung saan tumatakbo ang script. Sa avatar script lamang magagamit ang property na ito, kaya makatatanggap ng error sa access ang ibang uri ng script kapag binasa ito. |

## Avatar [#avatar]

Makukuha ang `Avatar` sa `AvatarAPI` o sa property na `Player.Avatar` ng isang [Player](./player-api#player).

### Mga property [#properties]

| Property | Paglalarawan |
| --- | --- |
| `AvatarID : string` | ID ng asset ng avatar. |
| `Wearer : Player` | [Player](./player-api#player) na gumagamit ng avatar. |
| `IsLoaded : bool` | Nagsasaad kung may naka-load na avatar. |
| `IsHuman : bool` | Nagsasaad kung humanoid ang Animator ng avatar. |

### Taas ng avatar [#height]

| Method | Paglalarawan |
| --- | --- |
| `GetHeight() : float` | Ibinabalik ang taas ng avatar, o ang taas ng viewpoint kung walang naka-load na avatar. |
| `GetInitialHeight() : float` | Ibinabalik ang panimulang taas ng avatar, o `1.6` kung walang naka-load na avatar. |

### Mga bone [#bones]

| Method | Paglalarawan |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Sinusuri kung nasa avatar ang tinukoy na humanoid bone. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Ibinabalik ang posisyon ng bone sa world space, o `nil` kung wala ang bone. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Ibinabalik ang rotation ng bone sa world space, o `nil` kung wala ang bone. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Ibinabalik ang posisyon at rotation ng bone sa world space, o `nil` kung wala ang bone. |

Ang `HumanBodyBones` ay mula sa module na `UnityEngine`, gaya ng ipinapakita ng `UnityEngine.HumanBodyBones.Head`.

### Mga parameter ng Animator [#animator-parameters]

| Method | Paglalarawan |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Sinusuri kung nasa Animator ng avatar ang tinukoy na parameter. |
| `GetParameterAsBool(string parameterName) : bool` | Ibinabalik ang value bilang bool, o `nil` kung wala ang parameter. |
| `GetParameterAsInt(string parameterName) : int` | Ibinabalik ang value bilang int, o `nil` kung wala ang parameter. |
| `GetParameterAsFloat(string parameterName) : float` | Ibinabalik ang value bilang float, o `nil` kung wala ang parameter. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Itinatakda ang parameter matapos i-convert ang value sa type ng parameter. |

Gaya ng ibang [setter ng parameter](/avatars/parameter-setters/), nilalaktawan ng `SetParameter` nang walang abiso ang mga read-only na [core parameter](/avatars/animator-parameters/) gaya ng `MovementX` o `GestureLeft`. Kapag sa avatar ng lokal na manlalaro inilalapat ang pagbabago, dumadaan ang tawag sa `PlayerSetup.ChangeAnimatorParam`, kaya natatanggap ng ibang manlalaro ang mga value ng naka-sync na parameter at naa-update ang menu ng AAS. Kapag avatar ng remote na manlalaro ang target, sa client lamang na tumawag sa method nagbabago ang value.

:::note[Mga paparating na pagbabago sa public-nightly]
Mula sa build 27075534 (2026-12-02), walang epekto ang `SetParameter` sa float, int o bool na parameter kung pareho ang bagong value at ang huling value na isinulat ng laro sa parameter. Ganito pa rin ang resulta kahit direktang binago ang Animator sa pagitan ng mga tawag, halimbawa gamit ang isang setter ng `Animator` sa Lua. Hindi sakop nito ang mga trigger parameter, na muling nati-trigger sa bawat tawag. Kung kailangang muling magkabisa ang parehong value, iwasang gamitin ang dalawang paraan ng pagsulat sa iisang parameter. Nasa [Mga Setter ng Parameter](/avatars/parameter-setters/) ang mga detalye.
:::

Pinapayagan ng pagsusuri ng access ang anumang uri ng script anuman ang may-ari, kaya maaari ring magtakda ng mga parameter sa lokal na avatar ang isang world o prop script.

### Larawan ng avatar [#avatar-picture]

Dahil kailangan munang i-download ang larawan, walang ibinabalik na value ang `RequestImage`. Kapag natapos ang kahilingan, tinatawag nito ang callback na ipinasa ng script. Ipinapakita ang paggamit nito sa halimbawang [Larawan sa Profile at Larawan ng Avatar](../examples/player-profile-picture).

| Method | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihiling ng larawan ng avatar. Ipasa ang `true` upang `Texture` ang matanggap sa halip na `Texture2D`. |
| `callback(texture, avatarId)` | Kapag tinawag ang callback, ipinapasa ang texture (o `nil` kung nabigo ang pag-download) at ang ID ng avatar. |
