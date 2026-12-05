---
title: "PlayerAPI"
description: "Ang global na PlayerAPI at ang Player object para sa listahan ng mga manlalaro, mga value ng core parameter ng Animator, posisyon, at pagkontrol sa galaw, teleport at IK ng lokal na manlalaro."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

Inililista ng `PlayerAPI` ang mga manlalaro sa instance at nagbibigay sa iyo ng mga [Player](#player) object. Mababasa mo ang pagkakakilanlan, mga value ng core parameter ng Animator at mga posisyon ng bawat manlalaro. Para sa lokal na manlalaro, puwede mo ring kontrolin ang galaw, teleport, flight, pagpapalit ng avatar at mga IK weight. Karamihan sa mga ito ay depende sa kung sino ang may-ari ng content at sa mga setting ng manlalaro para sa paggalaw. Nasa [Mga Event ng Manlalaro](./events#player-events) ang mga callback sa pagsali at pag-alis.

## Static functions

| Pangalan | Paglalarawan |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Manlalarong may ganoong username, o `nil` kung wala. |
| `FindPlayerByUserId(string userId) : Player` | Manlalarong may ganoong user ID, o `nil` kung wala. |
| `GetClosestPlayer(Vector3 position) : Player` | Pinakamalapit na manlalaro (lokal o remote) sa `position`. |
| `IsFriendsWith(string userId) : bool` | Kung kaibigan ng lokal na manlalaro ang user na iyon. |

## Mga static na property

| Pangalan | Paglalarawan |
| --- | --- |
| `LocalPlayer : Player` | Ang lokal na manlalaro. |
| `AllPlayers : List<Player>` | Lahat ng manlalaro, kasama ang lokal na manlalaro. |
| `RemotePlayers : List<Player>` | Lahat ng remote na manlalaro. |
| `PlayerCount : int` | Bilang ng mga manlalaro, kasama ang lokal na manlalaro. |

## Player

Puwedeng lokal o remote na manlalaro ang isang `Player`. Gumagana sa pareho ang mga miyembro sa seksiyong ito. Kung nag-save ka ng reference sa isang manlalaro, suriin ito gamit ang `IsValid(player)` bago gamitin. Nagiging invalid ang reference kapag umalis na ang manlalaro.

### Mga property

| Pangalan | Paglalarawan |
| --- | --- |
| `IsLocal : bool` | Kung ito ang lokal na manlalaro. |
| `IsRemote : bool` | Kung remote ang manlalaro. |
| `Username : string` | Username ng manlalaro. |
| `UserID : string` | User ID ng manlalaro. Ito ang gamitin mo sa pagtukoy sa manlalaro sa halip na username. |
| `Avatar : Avatar` | [Avatar](./avatar-api#avatar) ng manlalaro. |
| `Spawnables : List<Spawnable>` | Mga prop na ini-spawn ng manlalaro (tingnan ang [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Mga [core parameter](#core-parameters) ng manlalaro. |
| `IsNameplateActive : bool` | Kung ipinapakita ang nameplate para sa manlalarong ito, ayon sa setting ng nameplate para sa lokal o remote na manlalaro. |

### Core parameters

Sa `Player.Core` mo mababasa ang mga value ng core parameter ng Animator ng avatar. Read-only ito. Ang laro ang nagtatakda ng mga value para i-animate ang avatar, kaya puwedeng iba ang mga ito sa raw input ng manlalaro. Makikita mo sa [Mga Parameter ng Animator](/avatars/animator-parameters/) kung paano kinukuha ang bawat value.

| Pangalan | Paglalarawan |
| --- | --- |
| `Core.MovementX : float` | Value ng pahalang na galaw, mula `-1.0` hanggang `1.0`. |
| `Core.MovementY : float` | Value ng galaw pasulong, mula `-1.0` hanggang `1.0`. |
| `Core.GestureLeft : float` | Galaw ng kaliwang kamay, mula `-1.0` hanggang `6.0`. Ang `0.0` hanggang `1.0` ang analog na weight ng pagkuyom. Tingnan ang [mga value ng galaw ng kamay](#gesture-values). |
| `Core.GestureLeftIdx : float` | Value ng galaw ng kaliwang kamay na ni-round sa pinakamalapit na buong numero. |
| `Core.GestureRight : float` | Galaw ng kanang kamay, na may kaparehong range. |
| `Core.GestureRightIdx : float` | Value ng galaw ng kanang kamay na ni-round sa pinakamalapit na buong numero. |
| `Core.Crouching : bool` | Naka-crouch ang manlalaro. |
| `Core.Prone : bool` | Nakadapa ang manlalaro. |
| `Core.Flying : bool` | Lumilipad ang manlalaro o gumagamit ng mga control sa zero gravity. |
| `Core.Sitting : bool` | Nakaupo ang manlalaro. |
| `Core.Swimming : bool` | Lumalangoy ang manlalaro. |
| `Core.Grounded : bool` | Nasa lupa ang manlalaro. True rin ito habang lumalangoy, nakaupo o naka-pause. |
| `Core.AFK : bool` | AFK ang manlalaro. Nangyayari ito kapag inalis ang VR headset habang naka-enable ang AFK detection o kapag ginamit ang AFK toggle. |
| `Core.Toggle : int` | Napiling toggle state, mula `0` hanggang `7`. |
| `Core.Emote : int` | Emote na ipi-play, mula `0` (wala) hanggang `8`. Sa lokal na manlalaro, babalik ito sa `0` sa loob ng 0.1 segundo pagkaraang itakda. |
| `Core.CancelEmote : bool` | True habang dapat ihinto ang emote, gaya ng kapag gumalaw ang manlalaro. |
| `Core.VisemeIdx : int` | Kasalukuyang index ng viseme, mula `0` hanggang `14`. Tingnan ang [mga value ng viseme](#viseme-values). |
| `Core.VisemeLoudness : float` | Lakas ng viseme, mula `0.0` hanggang `1.0`. |
| `Core.DistanceTo : float` | Distansya sa lokal na manlalaro sa metro. Palaging `0.0` para sa lokal na manlalaro mismo. |

:::note[Darating sa public-nightly]
Simula sa build 27075534 (2026-12-02), sinusundan ng `Core.GestureLeftIdx` at `Core.GestureRightIdx` ang ni-round na value ng galaw ng kamay kahit walang parameter na ganoon ang pangalan sa controller ng avatar. Dati, nag-a-update lang ang mga ito kapag may ganoong parameter. Sa mga remote na manlalaro, karaniwang `true` lang ang `Core.CancelEmote` kapag sabay na gumagalaw ang manlalaro at nagpe-play ang emote. `false` ito sa ibang pagkakataon. Puwede pa rin itong gawing `true` ng laro hanggang sa susunod na regular na update kapag muling ipinakita ang avatar o malapit sa oras ng death animation sa combat.
:::

#### Gesture values

Tugma ang mga ito sa CCK enum na `ABI.CCK.Scripts.CVRCommon.GestureIndex` sa `Assembly-CSharp.dll`.

| Value | Galaw ng kamay |
| --- | --- |
| `-1` | Nakabukas na kamay |
| `0` | Neutral |
| `0` hanggang `1` | Nakakuyom (analog na weight, buong kuyom ang `1`) |
| `2` | Thumbs up |
| `3` | Hugis baril ang kamay |
| `4` | Pagturo gamit ang daliri |
| `5` | Peace sign (victory) |
| `6` | Rock and roll |

Makikita mo sa [Mga Galaw ng Kamay](/avatars/hand-gestures/) kung paano kinukuha ang mga value na ito sa bawat input device.

#### Viseme values

| Index | Viseme | Index | Viseme | Index | Viseme |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posisyon at orientation

| Pangalan | Paglalarawan |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Kasalukuyang posisyon ng manlalaro sa world space. |
| `GetRotation() : Quaternion` | Kasalukuyang rotation ng manlalaro sa world space. |
| `GetForward(): Vector3` | Vector na nakaturo sa harap ng manlalaro. |

### Viewpoint at voice point

| Pangalan | Paglalarawan |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Posisyon ng viewpoint sa world. |
| `GetViewPointRotation() : Quaternion` | Rotation ng viewpoint sa world. |
| `GetVoicePointPosition() : Vector3` | Posisyon ng voice point sa world. |
| `GetVoicePointRotation() : Quaternion` | Rotation ng voice point sa world. |

### Gravity

| Pangalan | Paglalarawan |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Kasalukuyang gravity vector na nakakaapekto sa manlalaro. |
| `GetGravityDirection() : Vector3` | Direksiyon ng gravity na nakakaapekto sa manlalaro. |

### Profile picture

Kailangan munang i-download ang larawan. Walang ibinabalik ang `RequestProfileImage` at tinatawag nito ang function mo kapag tapos na ang request. Makikita mo ang buong proseso sa [halimbawa ng larawan sa profile at larawan ng avatar ng manlalaro](../examples/player-profile-picture).

| Pangalan | Paglalarawan |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Humihingi ng larawan sa profile ng manlalaro. Ipasa ang `true` bilang pangalawang argument para makatanggap ng `Texture` sa halip na `Texture2D`. Kailangan ito para sa `Material.SetTexture`. |
| `callback(texture, userId)` | Tinatawag kasama ang texture (o `nil` kung pumalya ang pag-download) at ang user ID ng manlalaro. |

### Nameplate

| Pangalan | Paglalarawan |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posisyon sa world sa ibabaw ng manlalaro kung saan nakalagay ang nameplate. |

## Local player

Para lang sa lokal na manlalaro ang mga value ng mga miyembro sa ibaba. Sa remote na manlalaro, `nil` ang ibinabalik ng mga getter at walang ginagawa ang mga method.

### Who can call what

May dalawa pang pagsusuri bukod sa [mga tuntunin sa context](./context-and-permissions).

Para magamit ang mga method na para lang sa may-ari (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`), kailangang lokal ang context ng may-ari ng script. Sakop nito ang anumang world script, ang script ng avatar para sa manlalarong nakasuot nito (`IsWornByMe`), at ang script ng prop para sa nag-spawn nito (`IsSpawnedByMe`). Magkaka-error sa access ang ibang script.

Puwedeng tawagin ng kahit anong script ang mga method para sa paggalaw (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`). Ilalapat lang ito ng laro kung pinapayagan ng setting na *move without user input* ng manlalaro ang source ng script. Laging pinapayagan ang mga world script at ang mga prop na ini-spawn ng world. Para sa mga script ng avatar at prop, ang setting ang masusunod. Bilang default, pinapayagan nito ang content na suot o ini-spawn ng lokal na manlalaro o ng kaibigan niya. May isa pang kondisyon para sa mga avatar at prop. Gumagana lang ang `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` at karamihan sa mga overload ng `TeleportPlayerTo` kung pinapayagan ng world ang flight. Kung parang walang nangyayari kapag tumatawag ang avatar mo ng method para sa paggalaw, tingnan mo muna ang dalawang setting na ito.

### Mga property

| Pangalan | Paglalarawan |
| --- | --- |
| `IsAuthenticated : bool` | Kung na-authenticate ang manlalaro. |
| `IsUsingVR : bool` | Kung nasa VR ang manlalaro. |
| `ImmersionDepth : float` | Kung gaano kalalim ang pagkakalubog ng manlalaro sa tubig, mula `0` (walang nakalubog na bahagi) hanggang `1` (lubog nang buo). |
| `IsImmobilized : bool` | Kung pinigilan ang manlalaro na gumalaw. |
| `IsFlying : bool` | Kung lumilipad ang manlalaro. |
| `IsFlyingWithNoClip : bool` | Kung lumilipad ang manlalaro habang naka-enable ang no-clip. |
| `IsFlightAllowed : bool` | Kung pinapayagan ng kasalukuyang world ang flight. |

### Mga method

| Pangalan | Paglalarawan |
| --- | --- |
| `GetHeadingOffset() : float` | Anggulo sa pagitan ng direksiyon ng harap ng playspace at ng direksiyong kinakaharap ng manlalaro. |
| `GetPlaySpaceScale() : float` | Ratio ng taas ng avatar sa tunay na taas ng manlalaro. |
| `GetPlaySpaceOffset() : Vector3` | Lokal na offset mula sa gitna ng playspace hanggang sa posisyon ng manlalaro. |
| `GetControllerVelocity() : Vector3` | Kasalukuyang velocity ng controller ng manlalaro. |

### Paggalaw

| Pangalan | Paglalarawan |
| --- | --- |
| `Respawn() : void` | Nire-respawn ang manlalaro. Para lang sa may-ari. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Nag-e-enable o nagdi-disable ng flight at no-clip. Para lang sa may-ari. |
| `SetImmobilized(bool isImmobilized) : void` | Pinipigilan o pinapayagang gumalaw ang manlalaro. Para lang sa may-ari. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Naglalapat ng puwersa sa manlalaro. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Inilulunsad ang manlalaro gamit ang ibinigay na velocity. |
| `ResetAllForces() : void` | Inaalis ang lahat ng puwersang nakalapat sa manlalaro. |
| `PauseGroundConstraint() : void` | Pansamantalang inaalis ang ground constraint nang 0.1 segundo para makaangat ang manlalaro mula sa lupa. |
| `SetControllerVelocity(Vector3 velocity) : void` | Itinatakda ang velocity ng controller ng manlalaro. |
| `SetPosition(Vector3 worldPosition) : void` | Inililipat ang manlalaro nang walang interpolation o grounding. Nawawala rin ang dating velocity. Para sa mas eksaktong control, gamitin ang [pag-teleport](#teleportation). |
| `SetRotation(Quaternion worldRotation) : void` | Iniikot ang manlalaro sa parehong paraan. |

### Teleportation

| Pangalan | Paglalarawan |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Nagte-teleport sa isang posisyon. Puwede ka ring maglapat ng pagbabago sa rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Nagte-teleport sa isang posisyon na may ibinigay na Euler rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Nagte-teleport sa isang posisyon na may ibinigay na rotation. Nilalaktawan ng overload na ito ang pagsusuri kung pinapayagan ng world ang flight. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Nagte-teleport sa posisyon at orientation ng isang transform. |

### Pamamahala ng avatar

| Pangalan | Paglalarawan |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Naglo-load ng avatar para sa lokal na manlalaro. Ibinabalik ang `false` habang tumatakbo ang iisang 3 segundong cooldown para sa pagpapalit ng avatar. Para lang sa may-ari. |

### IK control

#### Mga property

| Pangalan | Paglalarawan |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokal na axis ng bone ng kaliwang kamay, mula sa pulsuhan patungo sa palad. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokal na axis ng bone ng kaliwang kamay, mula sa palad patungo sa hinlalaki. |
| `IKRightWristToPalmAxis : Vector3` | Katumbas na axis mula sa pulsuhan patungo sa palad ng kanang kamay. |
| `IKRightPalmToThumbAxis : Vector3` | Katumbas na axis mula sa palad patungo sa hinlalaki ng kanang kamay. |

#### Mga method

Mula `0.0` hanggang `1.0` ang lahat ng weight. Para lang sa may-ari ang lahat ng method na ito.

| Pangalan | Paglalarawan |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Weight ng ulo sa body system. |
| `SetBodyControlPelvisWeight(float value) : void` | Weight ng pelvis sa body system. |
| `SetBodyControlLeftArmWeight(float value) : void` | Weight ng kaliwang braso sa body system. |
| `SetBodyControlRightArmWeight(float value) : void` | Weight ng kanang braso sa body system. |
| `SetBodyControlLeftLegWeight(float value) : void` | Weight ng kaliwang binti sa body system. |
| `SetBodyControlRightLegWeight(float value) : void` | Weight ng kanang binti sa body system. |
| `SetBodyControlLocomotionWeight(float value) : void` | Weight ng locomotion sa body system. |
