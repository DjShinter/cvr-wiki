---
title: "PlayerAPI"
description: "Den globala variabeln PlayerAPI och objektet Player ger dig spelarlistor, Animator-kärnparametrar och positioner. För den lokala spelaren kan du även styra rörelse, teleportering och IK."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

Med `PlayerAPI` får du en lista över spelarna i instansen som [Player-objekt](#player). För varje spelare kan du läsa av identitet, Animator-kärnparametrar och positioner. För den lokala spelaren finns också funktioner för rörelse, teleportering, flygning, avatarbyte och IK-vikter. De flesta av dem begränsas av vem som äger innehållet och av spelarens rörelseinställningar. Se [spelarhändelser](./events#player-events) för återanrop när spelare ansluter eller lämnar instansen.

## Statiska funktioner [#static-functions]

| Namn | Beskrivning |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spelaren med det användarnamnet, eller `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spelaren med det användar-ID:t, eller `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Den spelare som är närmast `position`, oavsett om det är den lokala spelaren eller en fjärrspelare. |
| `IsFriendsWith(string userId) : bool` | Om den lokala spelaren är vän med den användaren. |

## Statiska egenskaper

| Namn | Beskrivning |
| --- | --- |
| `LocalPlayer : Player` | Den lokala spelaren. |
| `AllPlayers : List<Player>` | Alla spelare, inklusive den lokala spelaren. |
| `RemotePlayers : List<Player>` | Alla fjärrspelare. |
| `PlayerCount : int` | Antal spelare, inklusive den lokala spelaren. |

## Player

Ett `Player`-objekt representerar den lokala spelaren eller en fjärrspelare. Medlemmarna i det här avsnittet fungerar för båda. Om du har sparat en spelarreferens, kontrollera den med `IsValid(player)` innan du använder den. Referensen blir ogiltig när spelaren lämnar instansen.

### Egenskaper

| Namn | Beskrivning |
| --- | --- |
| `IsLocal : bool` | Om det här är den lokala spelaren. |
| `IsRemote : bool` | Om det här är en fjärrspelare. |
| `Username : string` | Spelarens användarnamn. |
| `UserID : string` | Spelarens användar-ID. Använd det för att identifiera spelaren även om användarnamnet ändras. |
| `Avatar : Avatar` | Spelarens [avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Props som spelaren har spawnat (se [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Spelarens [kärnparametrar](#core-parameters). |
| `IsNameplateActive : bool` | Om spelarens namnskylt visas, enligt inställningen för den lokala spelarens eller fjärrspelarnas namnskyltar. |

### Kärnparametrar [#core-parameters]

`Player.Core` ger skrivskyddad åtkomst till avatarens Animator-kärnparametrar. Spelet använder värdena för att animera avataren, så de kan skilja sig från spelarens direkta insignaler. I [Animator-parametrar](/avatars/animator-parameters/) kan du läsa hur varje värde tas fram.

| Namn | Beskrivning |
| --- | --- |
| `Core.MovementX : float` | Rörelsevärde i sidled, från `-1.0` till `1.0`. |
| `Core.MovementY : float` | Rörelsevärde i framåtriktningen, från `-1.0` till `1.0`. |
| `Core.GestureLeft : float` | Vänster handgest, från `-1.0` till `6.0`. Intervallet `0.0` till `1.0` anger hur hårt handen är knuten. Se [gestvärden](#gesture-values). |
| `Core.GestureLeftIdx : float` | Vänster gest avrundad till närmaste heltal. |
| `Core.GestureRight : float` | Höger handgest, med samma intervall. |
| `Core.GestureRightIdx : float` | Höger gest avrundad till närmaste heltal. |
| `Core.Crouching : bool` | Spelaren hukar sig. |
| `Core.Prone : bool` | Spelaren ligger ner. |
| `Core.Flying : bool` | Spelaren flyger eller använder styrning för viktlöshet. |
| `Core.Sitting : bool` | Spelaren sitter. |
| `Core.Swimming : bool` | Spelaren simmar. |
| `Core.Grounded : bool` | Spelaren har markkontakt. Värdet är också sant när spelaren simmar, sitter eller har pausat spelet. |
| `Core.AFK : bool` | Spelaren är borta. VR-headsetet är avtaget med AFK-detektering på, eller så har spelaren aktiverat AFK-läget. |
| `Core.Toggle : int` | Valt växlingsläge, från `0` till `7`. |
| `Core.Emote : int` | Emote att spela upp, från `0` (ingen) till `8`. För den lokala spelaren återgår värdet till `0` inom 0,1 s. |
| `Core.CancelEmote : bool` | Sant när en emote ska avbrytas, till exempel när spelaren rör sig. |
| `Core.VisemeIdx : int` | Aktuellt visemindex, från `0` till `14`. Se [visemvärden](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemets ljudstyrka, från `0.0` till `1.0`. |
| `Core.DistanceTo : float` | Avståndet till den lokala spelaren i meter. För den lokala spelaren är värdet alltid `0.0`. |

:::note[Coming in public-nightly]
Sedan bygge 27075534 (2026-12-02) följer `Core.GestureLeftIdx` och `Core.GestureRightIdx` det avrundade gestvärdet även om avatarens Animator-kontroller saknar en parameter med motsvarande namn. Förr uppdaterades de bara om parametern fanns. För fjärrspelare är `Core.CancelEmote` normalt `true` bara när en emote spelas upp samtidigt som spelaren rör sig. Annars är värdet `false`. När avataren visas igen eller i samband med en dödsanimation i strid kan spelet hålla värdet på `true` fram till nästa ordinarie uppdatering.
:::

#### Gestvärden [#gesture-values]

Värdena motsvarar uppräkningstypen `ABI.CCK.Scripts.CVRCommon.GestureIndex` i CCK:s `Assembly-CSharp.dll`.

| Värde | Gest |
| --- | --- |
| `-1` | Öppen hand |
| `0` | Neutral |
| `0` till `1` | Knuten hand (analog vikt, där `1` är helt knuten) |
| `2` | Tummen upp |
| `3` | Fingerpistol |
| `4` | Pekfinger |
| `5` | V-tecken (fredstecken) |
| `6` | Rocktecken |

I [handgester](/avatars/hand-gestures/) ser du hur varje inmatningsenhet ger de här värdena.

#### Visemvärden [#viseme-values]

| Index | Visem | Index | Visem | Index | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position och orientering

| Namn | Beskrivning |
| --- | --- |
| `GetPosition() : Vector3` | Spelarens aktuella position i världskoordinater. |
| `GetRotation() : Quaternion` | Spelarens aktuella rotation i världskoordinater. |
| `GetForward(): Vector3` | Vektorn i spelarens framåtriktning. |

### Blickpunkt och röstpunkt

| Namn | Beskrivning |
| --- | --- |
| `GetViewPointPosition() : Vector3` | Blickpunktens position i världskoordinater. |
| `GetViewPointRotation() : Quaternion` | Blickpunktens rotation i världskoordinater. |
| `GetVoicePointPosition() : Vector3` | Röstpunktens position i världskoordinater. |
| `GetVoicePointRotation() : Quaternion` | Röstpunktens rotation i världskoordinater. |

### Gravitation

| Namn | Beskrivning |
| --- | --- |
| `GetGravity() : Vector3` | Den aktuella gravitationsvektorn som påverkar spelaren. |
| `GetGravityDirection() : Vector3` | Riktningen på gravitationen som påverkar spelaren. |

### Profilbild [#profile-picture]

Bilden måste hämtas först. `RequestProfileImage` har därför inget returvärde och anropar din funktion när begäran är klar. I [exemplet med profilbild och avatarbild](../examples/player-profile-picture) ser du hela förloppet.

| Namn | Beskrivning |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Begär spelarens profilbild. Ange `true` som andra argument för att få en `Texture` i stället för en `Texture2D`, vilket krävs för `Material.SetTexture`. |
| `callback(texture, userId)` | Anropas med texturen (eller `nil` om hämtningen misslyckades) och spelarens användar-ID. |

### Namnskylt

| Namn | Beskrivning |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Namnskyltens position i världskoordinater ovanför spelaren. |

## Lokal spelare [#local-player]

Medlemmarna nedan ger bara värden för den lokala spelaren. För fjärrspelare ger läsanropen `nil` och metoderna har ingen effekt.

### Vilka skript får göra vilka anrop? [#who-can-call-what]

Utöver [kontextreglerna](./context-and-permissions) gäller två kontroller.

Metoderna som är reserverade för ägaren (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) kräver att skriptets ägarkontext är lokal. Det gäller alla världsskript, avatarskript för den som bär avataren (`IsWornByMe`) och propskript för den som spawnade propen (`IsSpawnedByMe`). Andra skript får ett åtkomstfel.

Alla skript kan anropa rörelsemetoderna (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`). Spelet utför rörelsen bara om spelarens inställning för *rörelse utan spelarens inmatning* tillåter skriptets källa. Världsskript och props som världen har spawnat är alltid tillåtna. För avatar- och propskript avgör inställningen. Som standard tillåter den innehåll som den lokala spelaren eller en vän bär eller har spawnat. För avatarer och props fungerar dessutom `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` och de flesta överlagringar av `TeleportPlayerTo` bara i världar som tillåter flygning. Om ett rörelseanrop från din avatar verkar sakna effekt, börja med att kontrollera de två inställningarna.

### Egenskaper

| Namn | Beskrivning |
| --- | --- |
| `IsAuthenticated : bool` | Om spelaren är autentiserad. |
| `IsUsingVR : bool` | Om spelaren använder VR. |
| `ImmersionDepth : float` | Hur djupt spelaren befinner sig i vattnet, från `0` (inte nedsänkt) till `1` (helt under vatten). |
| `IsImmobilized : bool` | Om spelaren är låst på plats. |
| `IsFlying : bool` | Om spelaren flyger. |
| `IsFlyingWithNoClip : bool` | Om spelaren flyger med no-clip. |
| `IsFlightAllowed : bool` | Om den aktuella världen tillåter flygning. |

### Metoder

| Namn | Beskrivning |
| --- | --- |
| `GetHeadingOffset() : float` | Vinkeln mellan spelytans framåtriktning och spelarens aktuella framåtriktning. |
| `GetPlaySpaceScale() : float` | Förhållandet mellan avatarens höjd och spelarens verkliga längd. |
| `GetPlaySpaceOffset() : Vector3` | Lokal förskjutning från spelytans mitt till spelarens position. |
| `GetControllerVelocity() : Vector3` | Rörelsekontrollerns aktuella hastighet. |

### Rörelse

| Namn | Beskrivning |
| --- | --- |
| `Respawn() : void` | Spawnar spelaren igen. Bara ägaren kan anropa metoden. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Slår på eller av flygning och no-clip. Bara ägaren kan anropa metoden. |
| `SetImmobilized(bool isImmobilized) : void` | Låser spelaren på plats eller låter spelaren röra sig igen. Bara ägaren kan anropa metoden. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Lägger en kraft på spelaren. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Skjuter iväg spelaren med en hastighet. |
| `ResetAllForces() : void` | Nollställer alla krafter som verkar på spelaren. |
| `PauseGroundConstraint() : void` | Släpper markbegränsningen i 0,1 s så att spelaren kan lämna marken. |
| `SetControllerVelocity(Vector3 velocity) : void` | Ställer in rörelsekontrollerns hastighet. |
| `SetPosition(Vector3 worldPosition) : void` | Flyttar spelaren utan interpolering, markanpassning eller bibehållen hastighet. Använd [teleportering](#teleportation) om du vill styra mer. |
| `SetRotation(Quaternion worldRotation) : void` | Vrider spelaren på samma sätt. |

### Teleportering [#teleportation]

| Namn | Beskrivning |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterar spelaren till en position och kan även lägga till en rotationsskillnad. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar spelaren till en position med en rotation angiven i eulervinklar. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar spelaren till en position med en rotation. Den här överlagringen kontrollerar inte om världen tillåter flygning. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterar spelaren till en transformkomponents position och orientering. |

### Avatarhantering

| Namn | Beskrivning |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Läser in en avatar för den lokala spelaren. Returnerar `false` under den gemensamma väntetiden på tre sekunder mellan avatarbyten. Bara ägaren kan anropa metoden. |

### IK-styrning [#ik-control]

#### Egenskaper

| Namn | Beskrivning |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokal axel för vänster handben som pekar från handleden mot handflatan. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokal axel för vänster handben som pekar från handflatan mot tummen. |
| `IKRightWristToPalmAxis : Vector3` | Motsvarande axel för höger hand. |
| `IKRightPalmToThumbAxis : Vector3` | Motsvarande axel för höger hand. |

#### Metoder

Alla vikter ligger mellan `0.0` och `1.0`. Bara ägaren kan anropa metoderna.

| Namn | Beskrivning |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Kroppssystemets vikt för huvudet. |
| `SetBodyControlPelvisWeight(float value) : void` | Kroppssystemets vikt för bäckenet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Kroppssystemets vikt för vänster arm. |
| `SetBodyControlRightArmWeight(float value) : void` | Kroppssystemets vikt för höger arm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Kroppssystemets vikt för vänster ben. |
| `SetBodyControlRightLegWeight(float value) : void` | Kroppssystemets vikt för höger ben. |
| `SetBodyControlLocomotionWeight(float value) : void` | Kroppssystemets vikt för förflyttning. |
