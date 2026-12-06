---
title: "PlayerAPI"
description: "Ang global na PlayerAPI at mga Player object para sa listahan ng mga manlalaro, mga value ng core parameter ng Animator, posisyon, at pagkontrol sa galaw, pag-teleport at IK ng lokal na manlalaro."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

Inililista ng `PlayerAPI` ang mga manlalaro sa instance bilang mga [Player](#player) object na naglalaman ng pagkakakilanlan, mga value ng core parameter ng Animator at mga posisyon ng bawat manlalaro. Para sa lokal na manlalaro, saklaw din ng API ang paggalaw, pag-teleport, flight, pagpapalit ng avatar at mga weight ng IK. Nakadepende sa may-ari ng content at sa sariling mga setting ng manlalaro para sa paggalaw ang karamihan sa mga kontrol na ito. Nasa [Mga event ng manlalaro](./events#player-events) ang mga callback para sa pagsali at pag-alis sa instance.

## Mga static na function [#static-functions]

| Pangalan | Paglalarawan |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Manlalarong tumutugma sa ibinigay na username, o `nil` kung walang katugma. |
| `FindPlayerByUserId(string userId) : Player` | Manlalarong tumutugma sa ibinigay na user ID, o `nil` kung walang katugma. |
| `GetClosestPlayer(Vector3 position) : Player` | Manlalarong pinakamalapit sa `position`, lokal man o remote. |
| `IsFriendsWith(string userId) : bool` | Kung magkaibigan ang lokal na manlalaro at ang tinukoy na user. |

## Mga static na property [#static-properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `LocalPlayer : Player` | Ang lokal na manlalaro. |
| `AllPlayers : List<Player>` | Buong listahan ng mga manlalaro, kabilang ang lokal na manlalaro. |
| `RemotePlayers : List<Player>` | Lahat ng remote na manlalaro. |
| `PlayerCount : int` | Kabuuang bilang ng mga manlalaro, kabilang ang lokal na manlalaro. |

## Player [#player]

Gumagana ang mga member sa seksiyong ito sa parehong lokal at remote na `Player`. Kung may naunang na-save na reference sa isang manlalaro, suriin muna ito gamit ang `IsValid(player)` dahil nawawalan ng bisa ang reference kapag umalis na ang manlalaro.

### Mga property [#properties]

| Pangalan | Paglalarawan |
| --- | --- |
| `IsLocal : bool` | Kung lokal ang manlalarong tinutukoy. |
| `IsRemote : bool` | Kung remote ang manlalarong tinutukoy. |
| `Username : string` | Username ng manlalaro. |
| `UserID : string` | User ID ng manlalaro. Gamitin ang ID sa pagkilala sa manlalaro sa halip na ang username. |
| `Avatar : Avatar` | [Avatar](./avatar-api#avatar) ng manlalaro. |
| `Spawnables : List<Spawnable>` | Mga prop na ini-spawn ng manlalaro (tingnan ang [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Mga [core parameter](#core-parameters) ng manlalaro. |
| `IsNameplateActive : bool` | Kung nakikita ang nameplate ng manlalaro, ayon sa setting ng nameplate para sa lokal o remote na manlalaro. |

### Mga core parameter [#core-parameters]

Read-only ang mga value ng core parameter ng Animator ng avatar na nasa `Player.Core`. Itinatakda ng laro ang mga value na ito upang i-animate ang avatar, kaya maaaring iba ang mga ito sa direktang input ng manlalaro. Nasa [Mga Parameter ng Animator](/avatars/animator-parameters/) ang paliwanag kung paano nakukuha ang bawat value.

| Pangalan | Paglalarawan |
| --- | --- |
| `Core.MovementX : float` | Value para sa pahalang na galaw, mula `-1.0` hanggang `1.0`. |
| `Core.MovementY : float` | Value para sa pag-usad, mula `-1.0` hanggang `1.0`. |
| `Core.GestureLeft : float` | Value ng galaw ng kaliwang kamay, mula `-1.0` hanggang `6.0`, kung saan `0.0` hanggang `1.0` ang analog na weight ng pagkuyom ng kamay. Tingnan ang [mga value ng galaw ng kamay](#gesture-values). |
| `Core.GestureLeftIdx : float` | Value ng galaw ng kaliwang kamay matapos i-round sa pinakamalapit na buong numero. |
| `Core.GestureRight : float` | Value ng galaw ng kanang kamay, na kapareho ng range para sa kaliwang kamay. |
| `Core.GestureRightIdx : float` | Value ng galaw ng kanang kamay matapos i-round sa pinakamalapit na buong numero. |
| `Core.Crouching : bool` | Kung naka-crouch ang manlalaro. |
| `Core.Prone : bool` | Kung nakadapa ang manlalaro. |
| `Core.Flying : bool` | Lumilipad ang manlalaro o gumagamit ng mga kontrol para sa zero gravity. |
| `Core.Sitting : bool` | Kung nakaupo ang manlalaro. |
| `Core.Swimming : bool` | Kung lumalangoy ang manlalaro. |
| `Core.Grounded : bool` | Nakasayad sa lupa ang manlalaro. Itinuturing din itong true habang lumalangoy, nakaupo o naka-pause ang manlalaro. |
| `Core.AFK : bool` | AFK ang manlalaro kapag inalis ang VR headset habang naka-enable ang AFK detection, o kapag ginamit ang AFK toggle. |
| `Core.Toggle : int` | Napiling state ng toggle, mula `0` hanggang `7`. |
| `Core.Emote : int` | Emote na ipe-play, mula `0` (walang emote) hanggang `8`. Para sa lokal na manlalaro, bumabalik ang value sa `0` sa loob ng 0.1 segundo matapos itong itakda. |
| `Core.CancelEmote : bool` | May value na true kapag dapat nang ihinto ang emote, halimbawa habang gumagalaw ang manlalaro. |
| `Core.VisemeIdx : int` | Index ng kasalukuyang viseme, mula `0` hanggang `14`. Nasa [mga value ng viseme](#viseme-values) ang mga katumbas ng bawat index. |
| `Core.VisemeLoudness : float` | Lakas ng kasalukuyang viseme, mula `0.0` hanggang `1.0`. |
| `Core.DistanceTo : float` | Distansiya mula sa manlalaro hanggang sa lokal na manlalaro, sa metro. Para sa lokal na manlalaro mismo, laging `0.0` ang value. |

:::note[Mga paparating na pagbabago sa public-nightly]
Mula sa build 27075534 (2026-12-02), sumusunod na ang `Core.GestureLeftIdx` at `Core.GestureRightIdx` sa value ng galaw na ni-round sa pinakamalapit na buong numero kahit walang parameter na may ganoong pangalan sa controller ng avatar. Dati, nag-a-update lamang ang mga ito kung may ganoong parameter. Para sa remote na manlalaro, karaniwang `true` lang ang `Core.CancelEmote` habang gumagalaw ang manlalaro at may nagpe-play na emote, at `false` ito sa ibang pagkakataon. Maaari pa rin itong pansamantalang itakda ng laro sa `true` hanggang sa susunod na regular na update kapag muling ipinakita ang avatar o sa mga sandali bago, habang o pagkatapos ng death animation sa combat.
:::

#### Mga value ng galaw ng kamay [#gesture-values]

Katumbas ng mga value sa ibaba ang mga nasa enum ng CCK na `ABI.CCK.Scripts.CVRCommon.GestureIndex` sa `Assembly-CSharp.dll`.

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

Inilalarawan sa [Mga Galaw ng Kamay](/avatars/hand-gestures/) kung paano nakukuha ang mga value na ito mula sa bawat uri ng input device.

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
| `GetViewPointPosition() : Vector3` | Posisyon ng viewpoint sa world space. |
| `GetViewPointRotation() : Quaternion` | Rotation ng viewpoint sa world space. |
| `GetVoicePointPosition() : Vector3` | Posisyon ng voice point sa world space. |
| `GetVoicePointRotation() : Quaternion` | Rotation ng voice point sa world space. |

### Gravity [#gravity]

| Pangalan | Paglalarawan |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Kasalukuyang vector ng gravity na kumikilos sa manlalaro. |
| `GetGravityDirection() : Vector3` | Direksiyon ng gravity na kumikilos sa manlalaro. |

### Larawan sa profile [#profile-picture]

Dahil kailangan pang i-download ang larawan, walang ibinabalik na value ang `RequestProfileImage`. Tinatawag nito ang callback kapag natapos na ang request. Ipinapakita sa halimbawang [Larawan sa Profile at Larawan ng Avatar](../examples/player-profile-picture) ang buong proseso.

| Pangalan | Paglalarawan |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Humihiling ng larawan sa profile ng manlalaro. Ipasa ang `true` bilang pangalawang argument upang `Texture` ang matanggap sa halip na `Texture2D`. Kailangan ang ganoong type para sa `Material.SetTexture`. |
| `callback(texture, userId)` | Tumatanggap ang callback ng texture (o `nil` kung nabigo ang pag-download) at ng user ID ng manlalaro. |

### Nameplate [#nameplate]

| Pangalan | Paglalarawan |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posisyon ng nameplate sa world, sa itaas ng manlalaro. |

## Lokal na manlalaro [#local-player]

Para lamang sa lokal na manlalaro ang mga member sa ibaba. Kapag remote ang manlalaro, `nil` ang ibinabalik ng mga getter at walang epekto ang mga method.

### Mga pahintulot sa pagtawag ng method [#who-can-call-what]

Dalawa pang pagsusuri ang ginagamit bukod sa [mga tuntunin sa context](./context-and-permissions).

Maaari lamang tawagin ang mga method na nakalaan sa may-ari (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) kung lokal ang context ng may-ari ng script. Kabilang dito ang anumang world script, ang script ng avatar na gamit ng lokal na manlalaro (`IsWornByMe`), at ang script ng prop na siya ang nag-spawn (`IsSpawnedByMe`). Maglalabas ng access error ang pagtawag mula sa ibang script.

Maaaring tawagin ng anumang script ang mga method para sa paggalaw (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), pero ilalapat lang ng laro ang mga ito kung pinapayagan ang pinagmulan ng script sa setting ng manlalaro na *move without user input*. Palaging pinapayagan ang mga world script at mga prop na ini-spawn ng world. Para sa mga script ng avatar at prop, ang setting na ito ang nasusunod. Bilang default, pinapayagan nito ang content na suot o ini-spawn ng lokal na manlalaro o ng isang kaibigan ng manlalaro.

Para sa mga avatar at prop, kailangan ding payagan ng world ang flight bago gumana ang `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` at karamihan sa mga overload ng `TeleportPlayerTo`. Kung tila walang epekto ang pagtawag sa method para sa paggalaw mula sa sariling avatar ng lokal na manlalaro, suriin muna ang dalawang setting na ito.

### Mga property [#properties-1]

| Pangalan | Paglalarawan |
| --- | --- |
| `IsAuthenticated : bool` | Kung na-authenticate na ang manlalaro. |
| `IsUsingVR : bool` | Kung gumagamit ng VR ang manlalaro. |
| `ImmersionDepth : float` | Antas ng pagkakalubog sa tubig, mula `0` (walang bahaging nakalubog) hanggang `1` (ganap na nakalubog). |
| `IsImmobilized : bool` | Kung hindi makagalaw ang manlalaro dahil naka-immobilize ito. |
| `IsFlying : bool` | Kung lumilipad ang manlalaro. |
| `IsFlyingWithNoClip : bool` | Kung lumilipad ang manlalaro nang naka-enable ang no-clip. |
| `IsFlightAllowed : bool` | Kung pinapayagan ang flight sa kasalukuyang world. |

### Mga method [#methods]

| Pangalan | Paglalarawan |
| --- | --- |
| `GetHeadingOffset() : float` | Anggulo sa pagitan ng direksiyong itinuturing na harap ng playspace at ng kasalukuyang direksiyong kinakaharap ng manlalaro. |
| `GetPlaySpaceScale() : float` | Ratio ng taas ng avatar sa aktuwal na taas ng manlalaro. |
| `GetPlaySpaceOffset() : Vector3` | Lokal na offset ng posisyon ng manlalaro mula sa gitna ng playspace. |
| `GetControllerVelocity() : Vector3` | Kasalukuyang velocity ng controller ng manlalaro. |

### Paggalaw [#movement]

| Pangalan | Paglalarawan |
| --- | --- |
| `Respawn() : void` | Nire-respawn ang manlalaro. Para lamang sa may-ari. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Itinatakda kung naka-enable ang flight at no-clip. Para lamang sa may-ari. |
| `SetImmobilized(bool isImmobilized) : void` | Hinaharang o pinapayagan ang paggalaw ng manlalaro. Para lamang sa may-ari. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Inilalapat ang ibinigay na puwersa sa manlalaro. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Inilulunsad ang manlalaro sa itinakdang velocity. |
| `ResetAllForces() : void` | Nire-reset ang lahat ng puwersang kumikilos sa manlalaro. |
| `PauseGroundConstraint() : void` | Inaalis ang ground constraint sa loob ng 0.1 segundo upang makaalis sa lupa ang manlalaro. |
| `SetControllerVelocity(Vector3 velocity) : void` | Nagtatakda ng velocity ng controller ng manlalaro. |
| `SetPosition(Vector3 worldPosition) : void` | Direktang inililipat ang manlalaro. Walang interpolation, hindi inaakma sa lupa ang posisyon at hindi pinananatili ang velocity. Para sa higit na kontrol sa paglipat, gamitin ang [pag-teleport](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Binabago ang rotation ng manlalaro sa parehong paraan. |

### Pag-teleport [#teleportation]

| Pangalan | Paglalarawan |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Inililipat ang manlalaro sa target na posisyon at maaari ding ilapat ang ibinigay na diperensiya sa rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Inililipat ang manlalaro sa target na posisyon at itinatakda ang Euler rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Inililipat ang manlalaro sa target na posisyon at itinatakda ang rotation. Nilalaktawan ng overload na ito ang pagsusuri kung pinapayagan ang flight sa world. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Inililipat ang manlalaro sa posisyon ng target na transform at itinatapat ang orientation dito. |

### Pamamahala ng avatar [#avatar-management]

| Pangalan | Paglalarawan |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Naglo-load ng avatar para sa lokal na manlalaro, at nagbabalik ng `false` habang may bisa ang iisang cooldown na 3 segundo para sa pagpapalit ng avatar. Para lamang sa may-ari. |

### Pagkontrol sa IK [#ik-control]

#### Mga property [#properties-2]

| Pangalan | Paglalarawan |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokal na axis sa bone ng kaliwang kamay na nakaturo mula sa pulsuhan patungo sa palad. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokal na axis sa bone ng kaliwang kamay na nakaturo mula sa palad patungo sa hinlalaki. |
| `IKRightWristToPalmAxis : Vector3` | Katumbas na lokal na axis sa kanang kamay, mula sa pulsuhan patungo sa palad. |
| `IKRightPalmToThumbAxis : Vector3` | Katumbas na lokal na axis sa kanang kamay, mula sa palad patungo sa hinlalaki. |

#### Mga method [#methods-1]

Mula `0.0` hanggang `1.0` ang value ng bawat weight, at tanging may-ari ang maaaring tumawag sa mga method na ito.

| Pangalan | Paglalarawan |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Itinatakda ang weight ng ulo sa body system. |
| `SetBodyControlPelvisWeight(float value) : void` | Itinatakda ang weight ng pelvis sa body system. |
| `SetBodyControlLeftArmWeight(float value) : void` | Itinatakda ang weight ng kaliwang braso sa body system. |
| `SetBodyControlRightArmWeight(float value) : void` | Itinatakda ang weight ng kanang braso sa body system. |
| `SetBodyControlLeftLegWeight(float value) : void` | Itinatakda ang weight ng kaliwang binti sa body system. |
| `SetBodyControlRightLegWeight(float value) : void` | Itinatakda ang weight ng kanang binti sa body system. |
| `SetBodyControlLocomotionWeight(float value) : void` | Itinatakda ang weight ng locomotion sa body system. |
