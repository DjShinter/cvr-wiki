---
title: "PlayerAPI"
description: "Den globala variabeln PlayerAPI och objekt av typen Player ger tillgång till spelarlistor, kärnparametrar och positioner samt styrning av den lokala spelarens rörelser, teleportering och IK."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` listar instansens spelare som [Player-objekt](#player) med uppgifter om varje spelares identitet, kärnparametrar och positioner. För den lokala spelaren finns även funktioner för rörelse, teleportering, flygning, avatarbyte och IK-vikter. De flesta av funktionerna omfattas av villkor som rör innehållets ägare och spelarens egna rörelseinställningar. Återanrop när spelare ansluter till eller lämnar instansen beskrivs under [Spelarhändelser](./events#player-events).

## Statiska funktioner [#static-functions]

| Namn | Beskrivning |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spelaren med det angivna användarnamnet, annars `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spelaren med angivet användar-ID, annars `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Spelaren närmast `position`, vilket även kan vara den lokala spelaren. |
| `IsFriendsWith(string userId) : bool` | Om den lokala spelaren är vän med den angivna användaren. |

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `LocalPlayer : Player` | Den lokala spelaren. |
| `AllPlayers : List<Player>` | Alla spelare, inklusive den lokala spelaren. |
| `RemotePlayers : List<Player>` | Alla andra spelare i instansen. |
| `PlayerCount : int` | Antal spelare, inklusive den lokala spelaren. |

## Player [#player]

Ett `Player`-objekt representerar antingen den lokala spelaren eller en annan spelare. Medlemmarna i det här avsnittet fungerar i båda fallen. En sparad spelarreferens behöver kontrolleras med `IsValid(player)` före användning, eftersom den blir ogiltig när spelaren lämnar instansen.

### Egenskaper [#properties]

| Namn | Beskrivning |
| --- | --- |
| `IsLocal : bool` | Om objektet representerar den lokala spelaren. |
| `IsRemote : bool` | Om objektet representerar en annan spelare. |
| `Username : string` | Spelarens användarnamn. |
| `UserID : string` | Spelarens användar-ID, som används för att identifiera spelaren i stället för användarnamnet. |
| `Avatar : Avatar` | Spelarens [avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Props som spelaren har spawnat, representerade som [Spawnable-objekt](./spawnable-api#spawnable). |
| `Core` | Spelarens [kärnparametrar](#core-parameters). |
| `IsNameplateActive : bool` | Om spelarens namnskylt visas. Värdet följer inställningen för namnskyltar för den lokala spelaren eller för andra spelare, beroende på vem objektet representerar. |

### Kärnparametrar [#core-parameters]

`Player.Core` ger skrivskyddad åtkomst till avatarens kärnparametrar i Animator. Spelet styr värdena för att animera avataren, så de kan skilja sig från spelarens obearbetade insignaler. Hur varje värde tas fram beskrivs under [Animator-parametrar](/avatars/animator-parameters/).

| Namn | Beskrivning |
| --- | --- |
| `Core.MovementX : float` | Värdet för rörelse i sidled, från `-1.0` till `1.0`. |
| `Core.MovementY : float` | Värdet för rörelse längs spelarens framåtriktning, från `-1.0` till `1.0`. |
| `Core.GestureLeft : float` | Vänsterhandens gestvärde ligger mellan `-1.0` och `6.0`. Värden från `0.0` till `1.0` anger steglöst hur mycket handen knyts. Se [Gestvärden](#gesture-values). |
| `Core.GestureLeftIdx : float` | Vänsterhandens gestvärde avrundat till närmaste heltal. |
| `Core.GestureRight : float` | Högerhandens gestvärde, med samma intervall som för vänsterhanden. |
| `Core.GestureRightIdx : float` | Högerhandens gestvärde avrundat till närmaste heltal. |
| `Core.Crouching : bool` | Om spelaren är i hukläge. |
| `Core.Prone : bool` | Om spelaren ligger ner. |
| `Core.Flying : bool` | Om spelaren flyger eller använder styrning i nollgravitation. |
| `Core.Sitting : bool` | Om spelaren sitter. |
| `Core.Swimming : bool` | Om spelaren simmar. |
| `Core.Grounded : bool` | Om spelaren har markkontakt. Värdet är även sant vid simning, när spelaren sitter eller när spelet är pausat. |
| `Core.AFK : bool` | Om spelaren är frånvarande, antingen för att VR-headsetet har tagits av medan AFK-detektering är aktiv eller för att spelaren har slagit på AFK-läget. |
| `Core.Toggle : int` | Det valda växlingsläget, från `0` till `7`. |
| `Core.Emote : int` | Vilken emote som ska spelas upp, från `0` (ingen) till `8`. För den lokala spelaren återgår värdet till `0` inom 0,1 sekunder efter att det satts. |
| `Core.CancelEmote : bool` | Sant så länge emoten ska avbrytas, till exempel när spelaren rör sig. |
| `Core.VisemeIdx : int` | Index för det aktuella visemet, från `0` till `14`. Se [Visemvärden](#viseme-values). |
| `Core.VisemeLoudness : float` | Ljudstyrkan för visemet, från `0.0` till `1.0`. |
| `Core.DistanceTo : float` | Avståndet i meter till den lokala spelaren, vars eget värde alltid är `0.0`. |

:::note[Kommer i public-nightly]
Från och med build 27075534 (2026-12-02) följer `Core.GestureLeftIdx` och `Core.GestureRightIdx` respektive avrundat gestvärde även om motsvarande parameter saknas i avatarens Animator Controller. Tidigare uppdaterades värdet bara om parametern fanns. För andra spelare är `Core.CancelEmote` normalt `true` bara när spelaren rör sig medan en emote spelas upp. I övrigt är värdet `false`. Spelet kan ändå sätta värdet till `true` fram till nästa ordinarie uppdatering när avataren visas igen eller i samband med en dödsanimation i strid.
:::

#### Gestvärden [#gesture-values]

Värdena motsvarar dem i CCK:s uppräkningstyp `ABI.CCK.Scripts.CVRCommon.GestureIndex` i `Assembly-CSharp.dll`.

| Värde | Gest |
| --- | --- |
| `-1` | Öppen hand |
| `0` | Neutral |
| `0` till `1` | Knuten hand (steglös vikt där `1` betyder att handen är helt knuten) |
| `2` | Tummen upp |
| `3` | Fingerpistol |
| `4` | Pekning med pekfingret |
| `5` | V-tecken (fredstecken) |
| `6` | Rocktecken |

Hur gestvärdena tas fram för respektive inmatningsenhet beskrivs under [Handgester](/avatars/hand-gestures/).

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
| --- | --- |
| `GetPosition() : Vector3` | Spelarens aktuella position i världskoordinater. |
| `GetRotation() : Quaternion` | Spelarens aktuella rotation i världskoordinater. |
| `GetForward(): Vector3` | Riktningsvektorn för spelarens framåtriktning. |

### Vypunkt och röstposition [#view-and-voice-points]

| Namn | Beskrivning |
| --- | --- |
| `GetViewPointPosition() : Vector3` | Vypunktens position i världskoordinater. |
| `GetViewPointRotation() : Quaternion` | Vypunktens rotation i världskoordinater. |
| `GetVoicePointPosition() : Vector3` | Spelarens röstposition i världskoordinater. |
| `GetVoicePointRotation() : Quaternion` | Rotation i världskoordinater vid spelarens röstposition. |

### Gravitation [#gravity]

| Namn | Beskrivning |
| --- | --- |
| `GetGravity() : Vector3` | Vektorn för den gravitation som för närvarande påverkar spelaren. |
| `GetGravityDirection() : Vector3` | Riktningen för den gravitation som påverkar spelaren. |

### Profilbild [#profile-picture]

Eftersom bilden först måste hämtas har `RequestProfileImage` inget returvärde. I stället anropas den angivna funktionen när hämtningen är klar. Hela förloppet visas i [exemplet med profilbild och avatarbild](../examples/player-profile-picture).

| Namn | Beskrivning |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Begär spelarens profilbild. Om det andra argumentet är `true` får återanropet en `Texture` i stället för en `Texture2D`, vilket behövs för att använda bilden med `Material.SetTexture`. |
| `callback(texture, userId)` | Tar emot texturen och spelarens användar-ID. Om hämtningen misslyckas skickas `nil` i stället för texturen. |

### Namnskylt [#nameplate]

| Namn | Beskrivning |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Namnskyltens position i världskoordinater ovanför spelaren. |

## Lokal spelare [#local-player]

Medlemmarna i det här avsnittet returnerar värden enbart för den lokala spelaren. För andra spelare returnerar läsmetoderna `nil`, och övriga metoder har ingen effekt.

### Åtkomstkontroller [#who-can-call-what]

Spelet gör två kontroller utöver dem som följer av [kontextreglerna](./context-and-permissions).

Metoderna som är begränsade till ägaren (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) kräver lokal ägarkontext. Alla världsskript uppfyller kravet. För avatarskript måste den lokala spelaren bära avataren (`IsWornByMe`), och för propskript måste den lokala spelaren ha spawnat propen (`IsSpawnedByMe`). Anrop från övriga skript ger ett åtkomstfel.

Alla skript kan anropa rörelsemetoderna (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), men spelet verkställer bara anrop från källor som spelarens inställning för *rörelse utan egen inmatning* tillåter. Världsskript och skript på props som världen har spawnat är alltid tillåtna. För övriga avatar- och propskript avgör inställningen om anropet får effekt. Som standard tillåts avatarer som den lokala spelaren eller en vän bär och props som någon av dem har spawnat. Anrop till `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` och de flesta överlagringar av `TeleportPlayerTo` från avatarer och props kräver dessutom att världen tillåter flygning. Om ett rörelseanrop från den lokala spelarens avatar verkar sakna effekt bör spelarens rörelseinställning och världens flyginställning kontrolleras först.

### Egenskaper [#properties-1]

| Namn | Beskrivning |
| --- | --- |
| `IsAuthenticated : bool` | Om spelaren är autentiserad. |
| `IsUsingVR : bool` | Om spelaren använder VR. |
| `ImmersionDepth : float` | Hur djupt spelaren är nedsänkt i vattnet på en skala från `0` (inte nedsänkt) till `1` (helt nedsänkt). |
| `IsImmobilized : bool` | Om spelaren är låst på plats. |
| `IsFlying : bool` | Om spelaren flyger. |
| `IsFlyingWithNoClip : bool` | Om spelaren flyger med no-clip. |
| `IsFlightAllowed : bool` | Om den aktuella världen tillåter flygning. |

### Metoder [#methods]

| Namn | Beskrivning |
| --- | --- |
| `GetHeadingOffset() : float` | Vinkeln mellan spelytans framåtriktning och den riktning spelaren för närvarande är vänd åt. |
| `GetPlaySpaceScale() : float` | Avatarens höjd i förhållande till spelarens verkliga kroppslängd. |
| `GetPlaySpaceOffset() : Vector3` | Förskjutningen från spelytans mittpunkt till spelarens position, i lokala koordinater. |
| `GetControllerVelocity() : Vector3` | Den aktuella hastigheten hos spelarens rörelsekontroller. |

### Rörelse [#movement]

| Namn | Beskrivning |
| --- | --- |
| `Respawn() : void` | Spawnar spelaren på nytt. Kräver lokal ägarkontext. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Aktiverar eller inaktiverar flygning och no-clip. Kräver lokal ägarkontext. |
| `SetImmobilized(bool isImmobilized) : void` | Låser spelaren på plats eller häver låsningen. Kräver lokal ägarkontext. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Låter en kraft verka på spelaren. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Skjuter iväg spelaren med den angivna hastigheten. |
| `ResetAllForces() : void` | Nollställer alla krafter som verkar på spelaren. |
| `PauseGroundConstraint() : void` | Pausar begränsningen som håller spelaren vid marken i 0,1 sekunder så att spelaren kan lämna marken. |
| `SetControllerVelocity(Vector3 velocity) : void` | Anger hastigheten för spelarens rörelsekontroller. |
| `SetPosition(Vector3 worldPosition) : void` | Flyttar spelaren utan att interpolera rörelsen, anpassa positionen till marken eller behålla hastigheten. [Teleportering](#teleportation) ger större kontroll över förflyttningen. |
| `SetRotation(Quaternion worldRotation) : void` | Vrider spelaren enligt samma princip. |

### Teleportering [#teleportation]

| Namn | Beskrivning |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterar spelaren till den angivna positionen och tillämpar en relativ rotation om en sådan anges. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar spelaren till den angivna positionen och ställer in rotationen enligt eulervinklarna. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar spelaren till angiven position och rotation utan att kontrollera om världen tillåter flygning. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar spelaren till den position och orientering som anges av komponenten Transform. |

### Avatarhantering [#avatar-management]

| Namn | Beskrivning |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Läser in en avatar åt den lokala spelaren. Så länge den gemensamma väntetiden på tre sekunder mellan avatarbyten pågår returnerar metoden `false`. Kräver lokal ägarkontext. |

### IK-styrning [#ik-control]

#### Egenskaper [#properties-2]

| Namn | Beskrivning |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Axeln från handleden mot handflatan i vänster handbens lokala koordinater. |
| `IKLeftPalmToThumbAxis : Vector3` | Axeln från handflatan mot tummen i vänster handbens lokala koordinater. |
| `IKRightWristToPalmAxis : Vector3` | Motsvarande axel från handleden mot handflatan för höger hand. |
| `IKRightPalmToThumbAxis : Vector3` | Motsvarande axel från handflatan mot tummen för höger hand. |

#### Metoder [#methods-1]

Vikterna ligger mellan `0.0` och `1.0`, och samtliga metoder kräver lokal ägarkontext.

| Namn | Beskrivning |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Anger vikten för huvudet i kroppssystemet. |
| `SetBodyControlPelvisWeight(float value) : void` | Anger vikten för bäckenet i kroppssystemet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Anger vikten för vänster arm i kroppssystemet. |
| `SetBodyControlRightArmWeight(float value) : void` | Anger vikten för höger arm i kroppssystemet. |
| `SetBodyControlLeftLegWeight(float value) : void` | Anger vikten för vänster ben i kroppssystemet. |
| `SetBodyControlRightLegWeight(float value) : void` | Anger vikten för höger ben i kroppssystemet. |
| `SetBodyControlLocomotionWeight(float value) : void` | Anger vikten för förflyttning i kroppssystemet. |
