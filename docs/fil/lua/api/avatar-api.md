---
title: "AvatarAPI"
description: "Ang global na AvatarAPI at ang Avatar object, kasama ang ID, taas, mga bone, mga parameter ng Animator at larawan ng avatar."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

May dalawang avatar na makukuha mo sa `AvatarAPI`. Ang `AvatarAPI.LocalAvatar` ang avatar ng lokal na manlalaro, at ang `AvatarAPI.CurrentAvatar` ang avatar kung saan tumatakbo ang script. Mula sa isang [Avatar](#avatar), mababasa mo ang ID, taas, mga humanoid bone at mga parameter ng Animator nito. Puwede mo ring hingin ang larawan nito. Nasa [Mga Event ng Avatar](./events#avatar-events) ang mga callback sa pag-load at pag-clear.

## Static Properties

| Pangalan | Paglalarawan |
| --- | --- |
| `LocalAvatar : Avatar` | Avatar ng lokal na manlalaro. |
| `CurrentAvatar : Avatar` | Avatar kung saan tumatakbo ang script na ito. Sa mga avatar script lang ito magagamit. Magkaka-error sa access ang ibang script. |

## Avatar

Makakakuha ka ng `Avatar` mula sa `AvatarAPI` o sa `Player.Avatar` ng isang [Player](./player-api#player).

### Mga property

| Property | Paglalarawan |
| --- | --- |
| `AvatarID : string` | Asset ID ng avatar. |
| `Wearer : Player` | Ang [Player](./player-api#player) na nakasuot ng avatar. |
| `IsLoaded : bool` | Kung may naka-load na avatar. |
| `IsHuman : bool` | Kung humanoid ang Animator ng avatar. |

### Taas

| Method | Paglalarawan |
| --- | --- |
| `GetHeight() : float` | Taas ng avatar. Ibinabalik ang taas ng viewpoint kung walang naka-load na avatar. |
| `GetInitialHeight() : float` | Panimulang taas ng avatar. `1.6` kung walang naka-load na avatar. |

### Mga bone

| Method | Paglalarawan |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Kung nasa avatar ang humanoid bone na iyon. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Posisyon ng bone sa world space, o `nil` kung wala ang bone. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Rotation ng bone sa world space, o `nil` kung wala ang bone. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Parehong value, o `nil` kung wala ang bone. |

Ang `HumanBodyBones` ay galing sa module na `UnityEngine`. Isang halimbawa ang `UnityEngine.HumanBodyBones.Head`.

### Mga parameter ng Animator

| Method | Paglalarawan |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Kung nasa Animator ng avatar ang parameter na iyon. |
| `GetParameterAsBool(string parameterName) : bool` | Value ng parameter bilang bool, o `nil` kung wala ito. |
| `GetParameterAsInt(string parameterName) : int` | Value ng parameter bilang int, o `nil` kung wala ito. |
| `GetParameterAsFloat(string parameterName) : float` | Value ng parameter bilang float, o `nil` kung wala ito. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Nag-se-set ng parameter. Kino-convert ang value sa aktuwal na type ng parameter. |

Pareho ang sinusunod na patakaran ng `SetParameter` at ng ibang [setter ng parameter](/avatars/parameter-setters/). Read-only ang mga [core parameter](/avatars/animator-parameters/) tulad ng `MovementX` o `GestureLeft`, kaya walang pagbabago o abiso kapag sinubukan mong mag-set ng value sa mga ito. Sa avatar ng lokal na manlalaro, dumadaan ang tawag sa `PlayerSetup.ChangeAnimatorParam`, kaya nakakarating ang mga naka-sync na parameter sa ibang manlalaro at nag-a-update ang menu ng AAS. Sa avatar ng remote na manlalaro, sa client mo lang nagbabago ang value.

:::note[Darating sa public-nightly]
Simula sa build 27075534 (2026-12-02), walang ginagawa ang `SetParameter` sa float, int o bool na parameter kapag pareho ang value sa huling value na isinulat doon ng laro, kahit direktang binago ang Animator sa pagitan ng mga tawag (halimbawa, gamit ang Lua `Animator` setter). Hindi sakop nito ang mga trigger parameter. Nati-trigger ulit ang mga iyon sa bawat tawag. Iwasang paghaluin ang dalawang paraan ng pagsulat sa iisang parameter kung kailangan mong gumana ulit ang parehong value. Nasa [Mga Setter ng Parameter](/avatars/parameter-setters/) ang mga detalye.
:::

Pumapasa sa pagsusuri ng pahintulot ang anumang uri ng script, kahit sino ang may-ari nito. Kaya puwede ring mag-set ng mga parameter sa lokal na avatar ang world o prop script.

### Avatar Picture

Kailangan munang i-download ang larawan, kaya walang ibinabalik ang `RequestImage` at saka nito tinatawag ang function mo kapag tapos na ang request. Makikita mo kung paano ito gamitin sa [halimbawa ng profile ng manlalaro at larawan ng avatar](../examples/player-profile-picture).

| Method | Paglalarawan |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Humihingi ng larawan ng avatar. Ipasa ang `true` para makatanggap ng `Texture` sa halip na `Texture2D`. |
| `callback(texture, avatarId)` | Tinatawag kasama ang texture (o `nil` kung pumalya ang download) at ang ID ng avatar. |
