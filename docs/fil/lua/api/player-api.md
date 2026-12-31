---
title: "PlayerAPI"
description: "Ang global na PlayerAPI at ang Player object para sa mga listahan ng manlalaro, mga value ng core parameter ng Animator, mga posisyon, at pagkontrol sa paggalaw, pag-teleport at IK ng lokal na manlalaro."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

Inililista ng `PlayerAPI` ang mga manlalaro sa instance at ibinabalik sila bilang mga [Player](#player) object. Makukuha para sa bawat manlalaro ang pagkakakilanlan, mga value ng core parameter ng Animator at mga posisyon. Para sa lokal na manlalaro, mayroon ding mga kontrol sa paggalaw, pag-teleport, flight, pagpapalit ng avatar at mga weight ng IK. Ang ilan sa mga ito ay para lamang sa may-ari ng content, at nakadepende rin ang paggalaw sa sariling mga setting ng manlalaro. Sariling lokal na manlalaro lamang ang maaaring galawin ng bawat client, kaya hindi maaaring itulak ng script ang ibang manlalaro. Para sa mga callback sa pagsali at pag-alis, tingnan ang [Mga event ng manlalaro](./events#player-events).

## Mga static na function [#static-functions]

| Pangalan | Paglalarawan |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Manlalarong may eksaktong username (case sensitive), o `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Manlalarong may ibinigay na user ID, o `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Manlalarong pinakamalapit sa `position`, lokal man o remote, o `nil` kung walang manlalaro sa loob ng humigit-kumulang 3 km. |
| `IsFriendsWith(string userId) : bool` | Kung kaibigan ng lokal na manlalaro ang tinukoy na user. `true` din para sa sariling user ID ng lokal na manlalaro. |

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `LocalPlayer : Player` | Ang lokal na manlalaro. |
| `AllPlayers : List<Player>` | Lahat ng manlalaro, kabilang ang lokal na manlalaro. |
| `RemotePlayers : List<Player>` | Lahat ng remote na manlalaro. |
| `PlayerCount : int` | Bilang ng mga manlalaro, kabilang ang lokal na manlalaro. |

## Player [#player]

Ang isang `Player` ay maaaring lokal o remote na manlalaro, at gumagana ang mga member sa seksiyong ito sa pareho. Kung may naunang na-save na reference sa manlalaro, suriin muna ito gamit ang `IsValid(player)` bago gamitin dahil nawawalan ng bisa ang reference kapag umalis na ang manlalaro.

### Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `IsLocal : bool` | Kung lokal ang manlalaro. |
| `IsRemote : bool` | Kung remote ang manlalaro. |
| `Username : string` | Username ng manlalaro. |
| `UserID : string` | User ID ng manlalaro. Gamitin ang ID sa pagkilala sa mga manlalaro sa halip na ang username. |
| `Avatar : Avatar` | [Avatar](./avatar-api#avatar) ng manlalaro. |
| `Spawnables : List<Spawnable>` | Mga prop na ini-spawn ng manlalaro (tingnan ang [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Mga [core parameter](#core-parameters) ng manlalaro. |
| `IsNameplateActive : bool` | Kung ipinapakita ang nameplate ng manlalaro (ayon sa setting ng nameplate para sa lokal o remote na manlalaro). |

### Mga core parameter [#core-parameters]

Read-only ang mga value ng core parameter ng Animator ng avatar na mababasa sa `Player.Core`. Kinokontrol ng laro ang mga value na ito para i-animate ang avatar, kaya maaaring iba ang mga ito sa direktang input ng manlalaro. Ipinaliliwanag sa [Mga Parameter ng Animator](/avatars/animator-parameters/) kung paano nakukuha ang bawat value.

| Pangalan | Paglalarawan |
| --- | --- |
| `Core.MovementX : float` | Value ng pahalang na paggalaw, mula `-1.0` hanggang `1.0`. |
| `Core.MovementY : float` | Value ng paggalaw pasulong, mula `-1.0` hanggang `1.0`. |
| `Core.GestureLeft : float` | Galaw ng kaliwang kamay, mula `-1.0` hanggang `6.0`. Ang `0.0` hanggang `1.0` ay ang analog na weight ng pagkuyom ng kamay. Tingnan ang [mga value ng galaw ng kamay](#gesture-values). |
| `Core.GestureLeftIdx : float` | Value ng galaw ng kaliwang kamay na ni-round sa pinakamalapit na buong numero. |
| `Core.GestureRight : float` | Galaw ng kanang kamay, na may kaparehong range. |
| `Core.GestureRightIdx : float` | Value ng galaw ng kanang kamay na ni-round sa pinakamalapit na buong numero. |
| `Core.Crouching : bool` | Naka-crouch ang manlalaro. |
| `Core.Prone : bool` | Nakadapa ang manlalaro. |
| `Core.Flying : bool` | Lumilipad ang manlalaro (o gumagamit ng mga kontrol para sa zero gravity). |
| `Core.Sitting : bool` | Nakaupo ang manlalaro. |
| `Core.Swimming : bool` | Lumalangoy ang manlalaro. |
| `Core.Grounded : bool` | Nakasayad sa lupa ang manlalaro (true rin habang lumalangoy, nakaupo o naka-pause). |
| `Core.AFK : bool` | AFK ang manlalaro (inalis ang VR headset habang naka-enable ang AFK detection, o ginamit ang AFK toggle). |
| `Core.Toggle : int` | Napiling state ng toggle, mula `0` hanggang `7`. |
| `Core.Emote : int` | Emote na ipe-play, mula `0` (wala) hanggang `8`. Sa lokal na manlalaro, bumabalik ito sa `0` sa loob ng 0.1 segundo matapos itakda. |
| `Core.CancelEmote : bool` | True habang dapat ihinto ang emote, halimbawa kapag gumagalaw ang manlalaro. |
| `Core.VisemeIdx : int` | Kasalukuyang index ng viseme, mula `0` hanggang `14`. Tingnan ang [mga value ng viseme](#viseme-values). |
| `Core.VisemeLoudness : float` | Lakas ng viseme, mula `0.0` hanggang `1.0`. |
| `Core.DistanceTo : float` | Distansiya mula sa lokal na manlalaro, sa metro. Palaging `0.0` para sa lokal na manlalaro mismo. |

Sumusunod ang `Core.GestureLeftIdx` at `Core.GestureRightIdx` sa ni-round na value ng galaw ng kamay kahit walang parameter na ganoon ang pangalan sa controller ng avatar. Para sa mga remote na manlalaro, karaniwang `true` lamang ang `Core.CancelEmote` kapag sabay na nagpe-play ang emote at gumagalaw ang manlalaro, at `false` sa ibang pagkakataon. Maaari pa ring itakda ito ng laro sa `true` hanggang sa susunod na regular na update kapag muling ipinakita ang avatar o sa panahon ng animation ng pagkamatay sa combat at sa mga sandaling nakapaligid dito. Bago ang 2026.4.0, nag-a-update lamang ang dalawang value na `Idx` kapag naka-declare ang mga ito sa controller.

#### Mga value ng galaw ng kamay [#gesture-values]

Katumbas ang mga ito ng mga value sa enum ng CCK na `ABI.CCK.Scripts.CVRCommon.GestureIndex` sa `Assembly-CSharp.dll`.

| Value | Galaw ng kamay |
| --- | --- |
| `-1` | Bukas na kamay |
| `0` | Neutral |
| `0` hanggang `1` | Kamao (analog na weight, ganap na nakatikom ang kamay sa `1`) |
| `2` | Thumbs up |
| `3` | Baril gamit ang mga daliri |
| `4` | Pagturo |
| `5` | Victory sign (peace sign) |
| `6` | Rock and roll |

Tinalakay sa [Mga Galaw ng Kamay](/avatars/hand-gestures/) kung paano nabubuo ang mga value na ito sa bawat input device.

#### Mga value ng viseme [#viseme-values]

| Index | Viseme | Index | Viseme | Index | Viseme |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posisyon at orientation [#position-and-orientation]

| Pangalan | Paglalarawan |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Kasalukuyang posisyon ng manlalaro sa world space. |
| `GetRotation() : Quaternion` | Kasalukuyang rotation ng manlalaro sa world space. |
| `GetForward(): Vector3` | Vector ng direksiyong kinakaharap ng manlalaro. |

### Viewpoint at voice point [#view-and-voice-points]

| Pangalan | Paglalarawan |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Posisyon ng viewpoint sa world. |
| `GetViewPointRotation() : Quaternion` | Rotation ng viewpoint sa world. |
| `GetVoicePointPosition() : Vector3` | Posisyon ng voice point sa world. |
| `GetVoicePointRotation() : Quaternion` | Rotation ng voice point sa world. |

Kapag Lookalike o fallback na pigura ang ipinapakita ng client para sa isang remote na manlalaro, viewpoint at voice point ng pamalit na iyon ang binabasa ng apat na method, kaya sumusunod ang mga ito sa ulo nito.

### Gravity [#gravity]

| Pangalan | Paglalarawan |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Kasalukuyang vector ng gravity na kumikilos sa manlalaro. |
| `GetGravityDirection() : Vector3` | Direksiyon ng gravity na kumikilos sa manlalaro. |

### Larawan sa profile [#profile-picture]

Kailangan munang i-download ang larawan, kaya walang ibinabalik na value ang `RequestProfileImage`. Tinatawag nito ang callback kapag natapos na ang request. Makikita ang buong proseso sa halimbawang [Larawan sa Profile at Larawan ng Avatar](../examples/player-profile-picture).

| Pangalan | Paglalarawan |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Humihiling ng larawan sa profile ng manlalaro. Ipasa ang `true` bilang pangalawang argument para makatanggap ng `Texture` sa halip na `Texture2D` (kailangan ito para sa `Material.SetTexture`). |
| `callback(texture, userId)` | Tinatawag kasama ang texture (o `nil` kung nabigo ang pag-download) at ang user ID ng manlalaro. |

### Nameplate [#nameplate]

| Pangalan | Paglalarawan |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posisyon sa world sa itaas ng manlalaro kung saan nakalagay ang nameplate. |

## Lokal na manlalaro [#local-player]

Para lamang sa lokal na manlalaro nagbabalik ng value ang mga member sa ibaba. Sa remote na manlalaro, `nil` ang ibinabalik ng mga getter at walang epekto ang mga method.

### Mga pahintulot sa pagtawag ng method [#who-can-call-what]

May dalawa pang pagsusuri bukod sa [mga tuntunin sa context](./context-and-permissions).

Gumagana lamang ang mga method na nakalaan sa may-ari (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) kapag pag-aari ng lokal na manlalaro ang content na kinaroroonan ng script. Saklaw nito ang anumang world script, script ng avatar sa client ng gumagamit nito (`IsWornByMe`), o script ng prop sa client ng nag-spawn nito (`IsSpawnedByMe`). Sa ibang context, naglalabas ang pagtawag ng error na `Access to method Respawn denied in a OTHER owner context.` at humihinto ang script.

Maaaring tawagin mula sa anumang script ang mga method para sa paggalaw (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), pero ilalapat lamang ng laro ang mga ito kapag pinapayagan ang pinagmulan ng script sa setting ng manlalaro na *move without user input*. Palaging pinapayagan ang mga world script at mga prop na ini-spawn ng world. Para sa mga script ng avatar at prop, nakadepende ito sa setting. Bilang default, pinapayagan ang content na suot o ini-spawn ng lokal na manlalaro o ng kaibigan nito. Bukod dito, para gumana ang `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` at karamihan sa mga overload ng `TeleportPlayerTo` mula sa avatar o prop, kailangan ding payagan ng world ang flight. Kung tila walang epekto ang pagtawag sa method para sa paggalaw mula sa sariling avatar ng lokal na manlalaro, suriin muna ang dalawang setting na ito.

### Mga property [#properties-1]

| Pangalan | Paglalarawan |
| --- | --- |
| `IsAuthenticated : bool` | Kung na-authenticate na ang manlalaro. |
| `IsUsingVR : bool` | Kung nasa VR ang manlalaro. |
| `ImmersionDepth : float` | Antas ng pagkakalubog ng manlalaro sa tubig, mula `0` (hindi nakalubog) hanggang `1` (ganap na nakalubog). |
| `IsImmobilized : bool` | Kung naka-immobilize ang manlalaro. |
| `IsFlying : bool` | Kung lumilipad ang manlalaro. |
| `IsFlyingWithNoClip : bool` | Kung lumilipad nang naka-enable ang no-clip. |
| `IsFlightAllowed : bool` | Kung pinapayagan ng kasalukuyang world ang flight. |

### Mga method [#methods]

| Pangalan | Paglalarawan |
| --- | --- |
| `GetHeadingOffset() : float` | Anggulo sa pagitan ng direksiyong itinuturing na harap ng playspace at ng kasalukuyang direksiyong kinakaharap ng manlalaro. |
| `GetPlaySpaceScale() : float` | Ratio ng taas ng avatar sa aktuwal na taas ng manlalaro. |
| `GetPlaySpaceOffset() : Vector3` | Lokal na offset mula sa gitna ng playspace hanggang sa posisyon ng manlalaro. |
| `GetControllerVelocity() : Vector3` | Kasalukuyang velocity ng controller ng manlalaro. |

### Paggalaw [#movement]

| Pangalan | Paglalarawan |
| --- | --- |
| `Respawn() : void` | Nire-respawn ang manlalaro. Para lamang sa may-ari. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Ini-enable o dini-disable ang flight at no-clip. Para lamang sa may-ari. |
| `SetImmobilized(bool isImmobilized) : void` | Pinipigilan o muling pinapayagan ang paggalaw ng manlalaro. Para lamang sa may-ari. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Naglalapat ng puwersa sa manlalaro. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Inilulunsad ang manlalaro sa ibinigay na velocity. |
| `ResetAllForces() : void` | Inaalis ang lahat ng puwersang kumikilos sa manlalaro. |
| `PauseGroundConstraint() : void` | Inaalis ang ground constraint sa loob ng 0.1 segundo para makaalis sa lupa ang manlalaro. |
| `SetControllerVelocity(Vector3 velocity) : void` | Itinatakda ang velocity ng controller ng manlalaro. |
| `SetPosition(Vector3 worldPosition) : void` | Inililipat ang manlalaro nang walang interpolation, pag-akma ng posisyon sa lupa o pagpapanatili ng velocity. Para sa higit na kontrol, gamitin ang [pag-teleport](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Binabago ang rotation ng manlalaro sa parehong paraan. |

### Pag-teleport [#teleportation]

| Pangalan | Paglalarawan |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Nagte-teleport sa isang posisyon, na may opsyong maglapat ng diperensiya sa rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Nagte-teleport sa ibinigay na posisyon at Euler rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Nagte-teleport sa ibinigay na posisyon at rotation. Nilalaktawan ng overload na ito ang pagsusuri kung pinapayagan ng world ang flight. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Nagte-teleport sa posisyon at orientation ng transform. |

### Pamamahala ng avatar [#avatar-management]

| Pangalan | Paglalarawan |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Naglo-load ng avatar para sa lokal na manlalaro. Nagbabalik ng `false` habang may bisa ang iisang cooldown na 3 segundo para sa pagpapalit ng avatar. Para lamang sa may-ari. |

### Pagkontrol sa IK [#ik-control]

#### Mga property [#properties-2]

| Pangalan | Paglalarawan |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokal na axis ng bone ng kaliwang kamay na nakaturo mula sa pulsuhan patungo sa palad. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokal na axis ng bone ng kaliwang kamay na nakaturo mula sa palad patungo sa hinlalaki. |
| `IKRightWristToPalmAxis : Vector3` | Katumbas nito para sa kanang kamay, mula sa pulsuhan patungo sa palad. |
| `IKRightPalmToThumbAxis : Vector3` | Katumbas nito para sa kanang kamay, mula sa palad patungo sa hinlalaki. |

#### Mga method [#methods-1]

Mula `0.0` hanggang `1.0` ang lahat ng weight, at para lamang sa may-ari ang lahat ng method na ito.

| Pangalan | Paglalarawan |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Weight ng ulo sa body system. |
| `SetBodyControlPelvisWeight(float value) : void` | Weight ng pelvis sa body system. |
| `SetBodyControlLeftArmWeight(float value) : void` | Weight ng kaliwang braso sa body system. |
| `SetBodyControlRightArmWeight(float value) : void` | Weight ng kanang braso sa body system. |
| `SetBodyControlLeftLegWeight(float value) : void` | Weight ng kaliwang binti sa body system. |
| `SetBodyControlRightLegWeight(float value) : void` | Weight ng kanang binti sa body system. |
| `SetBodyControlLocomotionWeight(float value) : void` | Weight ng locomotion sa body system. |
