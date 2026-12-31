---
title: "PlayerAPI"
description: "Den globala variabeln PlayerAPI och objektet Player ger tillgång till spelarlistor, kärnparametrar och positioner samt den lokala spelarens rörelser, teleportering och IK-styrning."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` listar spelarna i instansen som [Player-objekt](#player). För varje spelare går det att läsa identitet, kärnparametrar och positioner. För den lokala spelaren finns även funktioner för rörelse, teleportering, flygning, avatarbyte och IK-vikter. Vissa kräver att spelaren äger innehållet, och rörelsefunktionerna beror dessutom på spelarens egna inställningar. Varje klient kan bara flytta sin lokala spelare, så ett skript kan inte flytta andra spelare. Återanrop när spelare ansluter eller lämnar instansen beskrivs under [Spelarhändelser](./events#player-events).

## Statiska funktioner [#static-functions]

| Namn | Beskrivning |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spelaren med exakt det angivna användarnamnet (skiftlägeskänsligt), annars `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spelaren med angivet användar-ID, annars `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Spelaren (lokal eller annan) närmast `position`, eller `nil` om ingen spelare finns inom cirka 3 km. |
| `IsFriendsWith(string userId) : bool` | Om den lokala spelaren är vän med användaren. Även `true` för den lokala spelarens eget användar-ID. |

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `LocalPlayer : Player` | Den lokala spelaren. |
| `AllPlayers : List<Player>` | Samtliga spelare, inklusive den lokala spelaren. |
| `RemotePlayers : List<Player>` | Alla andra spelare. |
| `PlayerCount : int` | Antalet spelare, inklusive den lokala spelaren. |

## Player [#player]

Ett objekt av typen `Player` representerar den lokala spelaren eller en annan spelare. Medlemmarna i det här avsnittet fungerar för båda. Kontrollera sparade spelarreferenser med `IsValid(player)` före användning, eftersom referensen blir ogiltig när spelaren lämnar instansen.

### Egenskaper [#properties]

| Namn | Beskrivning |
| --- | --- |
| `IsLocal : bool` | Om objektet avser den lokala spelaren. |
| `IsRemote : bool` | Om objektet avser en annan spelare. |
| `Username : string` | Spelarens användarnamn. |
| `UserID : string` | Spelarens användar-ID. Identifiera spelare med detta ID i stället för användarnamnet. |
| `Avatar : Avatar` | Spelarens [avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Props som spelaren har spawnat (se [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Spelarens [kärnparametrar](#core-parameters). |
| `IsNameplateActive : bool` | Om namnskylten visas för spelaren, enligt inställningen för den lokala spelarens eller andra spelares namnskyltar. |

### Kärnparametrar [#core-parameters]

`Player.Core` ger skrivskyddad åtkomst till avatarens kärnparametrar i Animator. Spelet använder värdena för att animera avataren, så de kan skilja sig från spelarens obearbetade insignaler. Under [Animator-parametrar](/avatars/animator-parameters/) beskrivs hur varje värde tas fram.

| Namn | Beskrivning |
| --- | --- |
| `Core.MovementX : float` | Rörelsevärde i sidled, från `-1.0` till `1.0`. |
| `Core.MovementY : float` | Rörelsevärde längs framåtriktningen, från `-1.0` till `1.0`. |
| `Core.GestureLeft : float` | Vänsterhandens gest, från `-1.0` till `6.0`. Mellan `0.0` och `1.0` anges steglöst hur mycket handen knyts. Se [gestvärden](#gesture-values). |
| `Core.GestureLeftIdx : float` | Vänsterhandens gestvärde avrundat till närmaste heltal. |
| `Core.GestureRight : float` | Högerhandens gest, med samma värdeintervall. |
| `Core.GestureRightIdx : float` | Högerhandens gestvärde avrundat till närmaste heltal. |
| `Core.Crouching : bool` | Spelaren hukar sig. |
| `Core.Prone : bool` | Spelaren ligger ner. |
| `Core.Flying : bool` | Spelaren flyger eller använder styrning i nollgravitation. |
| `Core.Sitting : bool` | Spelaren sitter. |
| `Core.Swimming : bool` | Spelaren simmar. |
| `Core.Grounded : bool` | Spelaren har markkontakt (även sant vid simning, sittande eller paus). |
| `Core.AFK : bool` | Spelaren är frånvarande (VR-headsetet har tagits av med AFK-detektering aktiverad eller AFK-läget har slagits på). |
| `Core.Toggle : int` | Valt växlingsläge, från `0` till `7`. |
| `Core.Emote : int` | Emote som ska spelas upp, från `0` (ingen) till `8`. För den lokala spelaren återgår värdet till `0` inom 0,1 sekunder efter ändringen. |
| `Core.CancelEmote : bool` | Sant när en emote ska avbrytas, exempelvis när spelaren rör sig. |
| `Core.VisemeIdx : int` | Aktuellt visemindex, från `0` till `14`. Se [visemvärden](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemets ljudstyrka, från `0.0` till `1.0`. |
| `Core.DistanceTo : float` | Avståndet till den lokala spelaren i meter. Alltid `0.0` för den lokala spelaren. |

`Core.GestureLeftIdx` och `Core.GestureRightIdx` följer de avrundade gestvärdena även om avatarens Animator Controller saknar motsvarande parametrar. För andra spelare är `Core.CancelEmote` normalt `true` enbart när en emote spelas upp samtidigt som spelaren rör sig, och annars `false`. Spelet kan ändå tvinga värdet till `true` fram till nästa ordinarie uppdatering när avataren visas igen eller i samband med en dödsanimation i strid. Före 2026.4.0 uppdaterades de två `Idx`-värdena enbart om parametrarna fanns deklarerade i kontrollern.

#### Gestvärden [#gesture-values]

Värdena motsvarar CCK:s uppräkningstyp `ABI.CCK.Scripts.CVRCommon.GestureIndex` i `Assembly-CSharp.dll`.

| Värde | Gest |
| --- | --- |
| `-1` | Öppen hand |
| `0` | Neutralläge |
| `0` till `1` | Knuten hand (steglös vikt där `1` betyder helt knuten hand) |
| `2` | Tummen upp |
| `3` | Pistolgest |
| `4` | Pekgest |
| `5` | Segertecken (fredstecken) |
| `6` | Rocktecken |

Under [Handgester](/avatars/hand-gestures/) beskrivs hur värdena tas fram med olika inmatningsenheter.

#### Visemvärden [#viseme-values]

| Index | Visem | Index | Visem | Index | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position och orientering [#position-and-orientation]

| Namn | Beskrivning |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Spelarens aktuella position i världskoordinater. |
| `GetRotation() : Quaternion` | Spelarens aktuella rotation i världskoordinater. |
| `GetForward(): Vector3` | Vektorn för spelarens framåtriktning. |

### Vypunkt och röstposition [#view-and-voice-points]

| Namn | Beskrivning |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Vypunktens position i världskoordinater. |
| `GetViewPointRotation() : Quaternion` | Vypunktens rotation i världskoordinater. |
| `GetVoicePointPosition() : Vector3` | Röstpositionen i världskoordinater. |
| `GetVoicePointRotation() : Quaternion` | Rotationen vid röstpositionen i världskoordinater. |

När en annan spelare visas på den lokala klienten som en Lookalike eller reservfigur läser dessa fyra metoder av ersättningsmodellens vypunkt och röstposition, så att värdena följer dess huvud.

### Gravitation [#gravity]

| Namn | Beskrivning |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Den aktuella gravitationsvektorn som påverkar spelaren. |
| `GetGravityDirection() : Vector3` | Riktningen för gravitationen som påverkar spelaren. |

### Profilbild [#profile-picture]

Bilden måste först hämtas, så `RequestProfileImage` saknar returvärde och anropar den angivna funktionen när begäran har slutförts. Hela förloppet visas i [exemplet med profilbild och avatarbild](../examples/player-profile-picture).

| Namn | Beskrivning |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Begär spelarens profilbild. Ange `true` som andra argument för att få en `Texture` i stället för en `Texture2D` (krävs för `Material.SetTexture`). |
| `callback(texture, userId)` | Anropas med texturen (eller `nil` om hämtningen misslyckas) och spelarens användar-ID. |

### Namnskylt [#nameplate]

| Namn | Beskrivning |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Positionen i världskoordinater ovanför spelaren där namnskylten visas. |

## Lokal spelare [#local-player]

Medlemmarna nedan ger bara värden för den lokala spelaren. För andra spelare returnerar läsmetoderna `nil` och metoder som ändrar något har ingen effekt.

### Åtkomstkontroller [#who-can-call-what]

Två kontroller tillkommer utöver [kontextreglerna](./context-and-permissions).

Metoderna som bara får användas av ägaren (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) fungerar bara när den lokala spelaren äger skriptets innehåll. Det gäller alla världsskript, avatarskript på klienten där avataren bärs (`IsWornByMe`) och propskript på klienten tillhörande spelaren som spawnade propen (`IsSpawnedByMe`). I andra fall ger anropet felet `Access to method Respawn denied in a OTHER owner context.` och avbryter skriptet.

Rörelsemetoderna (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) kan anropas från alla skript, men spelet verkställer bara anrop från källor som spelarens inställning för *rörelse utan egen inmatning* tillåter. Världsskript och props som spawnats av världen är alltid tillåtna. För avatar- och propskript styr inställningen åtkomsten. Som standard tillåts innehåll som den lokala spelaren eller en vän bär eller har spawnat. För avatarer och props kräver dessutom `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` och de flesta överlagringar av `TeleportPlayerTo` att världen tillåter flygning. Om ett rörelseanrop från den egna avataren verkar sakna effekt är det dessa två inställningar som bör kontrolleras först.

### Egenskaper [#properties-1]

| Namn | Beskrivning |
| --- | --- |
| `IsAuthenticated : bool` | Om spelaren är autentiserad. |
| `IsUsingVR : bool` | Om spelaren använder VR. |
| `ImmersionDepth : float` | Spelarens nedsänkningsdjup i vatten, från `0` (inte nedsänkt) till `1` (helt nedsänkt). |
| `IsImmobilized : bool` | Om spelaren är låst på plats. |
| `IsFlying : bool` | Om spelaren flyger. |
| `IsFlyingWithNoClip : bool` | Om spelaren flyger med no-clip. |
| `IsFlightAllowed : bool` | Om den aktuella världen tillåter flygning. |

### Metoder [#methods]

| Namn | Beskrivning |
| --- | --- |
| `GetHeadingOffset() : float` | Vinkeln mellan spelytans framåtriktning och spelarens aktuella framåtriktning. |
| `GetPlaySpaceScale() : float` | Förhållandet mellan avatarens höjd och spelarens verkliga kroppslängd. |
| `GetPlaySpaceOffset() : Vector3` | Lokal förskjutning från spelytans mittpunkt till spelarens position. |
| `GetControllerVelocity() : Vector3` | Aktuell hastighet i spelarens rörelsekontroller. |

### Rörelse [#movement]

| Namn | Beskrivning |
| --- | --- |
| `Respawn() : void` | Spawnar spelaren igen. Kräver lokal ägarkontext. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Slår på eller av flygning och no-clip. Kräver lokal ägarkontext. |
| `SetImmobilized(bool isImmobilized) : void` | Låser spelaren på plats eller frigör spelaren. Kräver lokal ägarkontext. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Påverkar spelaren med en kraft. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Skjuter iväg spelaren med angiven hastighet. |
| `ResetAllForces() : void` | Nollställer alla krafter som verkar på spelaren. |
| `PauseGroundConstraint() : void` | Häver begränsningen som håller spelaren vid marken i 0,1 sekunder så att spelaren kan lämna marken. |
| `SetControllerVelocity(Vector3 velocity) : void` | Ställer in hastigheten i spelarens rörelsekontroller. |
| `SetPosition(Vector3 worldPosition) : void` | Flyttar spelaren utan interpolering, markanpassning eller bibehållen hastighet. [Teleportering](#teleportation) ger mer kontroll över förflyttningen. |
| `SetRotation(Quaternion worldRotation) : void` | Roterar spelaren på motsvarande sätt. |

### Teleportering [#teleportation]

| Namn | Beskrivning |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterar till en position med möjlighet att tillämpa en relativ rotation. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar till en position och rotation uttryckt i eulervinklar. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar till en position och rotation. Den här överlagringen hoppar över kontrollen av om världen tillåter flygning. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar till positionen och orienteringen för angiven Transform. |

### Avatarhantering [#avatar-management]

| Namn | Beskrivning |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Läser in en avatar för den lokala spelaren. Returnerar `false` under den gemensamma väntetiden på tre sekunder mellan avatarbyten. Kräver lokal ägarkontext. |

### IK-styrning [#ik-control]

#### Egenskaper [#properties-2]

| Namn | Beskrivning |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Vänster handbens lokala axel från handleden mot handflatan. |
| `IKLeftPalmToThumbAxis : Vector3` | Vänster handbens lokala axel från handflatan mot tummen. |
| `IKRightWristToPalmAxis : Vector3` | Motsvarande axel för höger hand. |
| `IKRightPalmToThumbAxis : Vector3` | Motsvarande axel för höger hand. |

#### Metoder [#methods-1]

Samtliga vikter ligger mellan `0.0` och `1.0`, och varje metod kräver lokal ägarkontext.

| Namn | Beskrivning |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Kroppssystemets vikt för huvudet. |
| `SetBodyControlPelvisWeight(float value) : void` | Kroppssystemets vikt för bäckenet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Kroppssystemets vikt för vänster arm. |
| `SetBodyControlRightArmWeight(float value) : void` | Kroppssystemets vikt för höger arm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Kroppssystemets vikt för vänster ben. |
| `SetBodyControlRightLegWeight(float value) : void` | Kroppssystemets vikt för höger ben. |
| `SetBodyControlLocomotionWeight(float value) : void` | Kroppssystemets vikt för förflyttning. |
