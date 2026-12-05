---
title: "PlayerAPI"
description: "De globale variabele PlayerAPI en het Player-object geven je toegang tot spelerslijsten, kernparameters van de Animator, posities en de besturing van beweging, teleportatie en IK voor de lokale speler."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

Met `PlayerAPI` vraag je de spelers in de instantie op als [Player](#player)-objecten. Voor elke speler kun je de identiteit, de waarden van de kernparameters van de Animator en de posities opvragen. Voor de lokale speler kun je ook beweging, teleportatie en vliegen aansturen, van avatar wisselen en IK-gewichten instellen. Voor de meeste van die functies gelden voorwaarden voor eigenaarschap en de bewegingsinstellingen van de speler. Zie [Spelersgebeurtenissen](./events#player-events) voor callbacks wanneer spelers de instantie betreden of verlaten.

## Statische functies

| Naam | Beschrijving |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | De speler met die gebruikersnaam, of `nil`. |
| `FindPlayerByUserId(string userId) : Player` | De speler met die gebruikers-ID, of `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | De speler die het dichtst bij `position` is. Dat kan ook de lokale speler zijn. |
| `IsFriendsWith(string userId) : bool` | Of de lokale speler met die gebruiker bevriend is. |

## Statische eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `LocalPlayer : Player` | De lokale speler. |
| `AllPlayers : List<Player>` | Alle spelers, inclusief de lokale speler. |
| `RemotePlayers : List<Player>` | Alle andere spelers. |
| `PlayerCount : int` | Het aantal spelers, inclusief de lokale speler. |

## Player

De leden in deze sectie werken op elk `Player`-object, voor de lokale speler en voor andere spelers. Heb je eerder een spelerreferentie bewaard, controleer die dan met `IsValid(player)` voordat je die gebruikt. De referentie wordt ongeldig zodra de speler de instantie verlaat.

### Eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `IsLocal : bool` | Of dit de lokale speler is. |
| `IsRemote : bool` | Of dit een andere speler is. |
| `Username : string` | De gebruikersnaam van de speler. |
| `UserID : string` | De gebruikers-ID van de speler. Gebruik deze ID om spelers te identificeren. |
| `Avatar : Avatar` | De [Avatar](./avatar-api#avatar) van de speler. |
| `Spawnables : List<Spawnable>` | Props die de speler heeft gespawnd (zie [Spawnable](./spawnable-api#spawnable)). |
| `Core` | De [kernparameters](#core-parameters) van de speler. |
| `IsNameplateActive : bool` | Of het naamplaatje van deze speler wordt getoond, volgens de instelling voor de lokale speler of voor andere spelers. |

### Kernparameters

Via `Player.Core` kun je de waarden van de kernparameters van de Animator van de avatar lezen. Het spel stuurt die waarden aan om de avatar te animeren. Ze kunnen daarom afwijken van de rechtstreekse invoer van de speler. In [Animator-parameters](/avatars/animator-parameters/) lees je hoe elke waarde tot stand komt.

| Naam | Beschrijving |
| --- | --- |
| `Core.MovementX : float` | Waarde voor zijwaartse beweging, van `-1.0` tot `1.0`. |
| `Core.MovementY : float` | Waarde voor beweging in voorwaartse richting, van `-1.0` tot `1.0`. |
| `Core.GestureLeft : float` | Gebaar van de linkerhand, van `-1.0` tot `6.0`. Van `0.0` tot `1.0` geeft de waarde aan hoe ver de vuist gesloten is. Zie [gebaarwaarden](#gesture-values). |
| `Core.GestureLeftIdx : float` | Linkerhandgebaar, afgerond op het dichtstbijzijnde gehele getal. |
| `Core.GestureRight : float` | Gebaar van de rechterhand, met hetzelfde bereik. |
| `Core.GestureRightIdx : float` | Rechterhandgebaar, afgerond op het dichtstbijzijnde gehele getal. |
| `Core.Crouching : bool` | De speler hurkt. |
| `Core.Prone : bool` | De speler ligt op de buik. |
| `Core.Flying : bool` | De speler vliegt of gebruikt de besturing voor gewichtloosheid. |
| `Core.Sitting : bool` | De speler zit. |
| `Core.Swimming : bool` | De speler zwemt. |
| `Core.Grounded : bool` | De speler staat op de grond. Ook waar als de speler zwemt, zit of het spel op pauze heeft gezet. |
| `Core.AFK : bool` | De speler is afwezig. Dat gebeurt als de VR-headset af is terwijl AFK-detectie aanstaat, of als de speler AFK handmatig inschakelt. |
| `Core.Toggle : int` | Gekozen schakelstand, van `0` tot `7`. |
| `Core.Emote : int` | Af te spelen emote, van `0` (geen) tot `8`. Bij de lokale speler springt de waarde binnen 0,1 seconde na het instellen terug naar `0`. |
| `Core.CancelEmote : bool` | Waar zolang een emote moet stoppen, bijvoorbeeld wanneer de speler beweegt. |
| `Core.VisemeIdx : int` | Huidige viseemindex, van `0` tot `14`. Zie [viseemwaarden](#viseme-values). |
| `Core.VisemeLoudness : float` | Volume van het viseem, van `0.0` tot `1.0`. |
| `Core.DistanceTo : float` | Afstand tot de lokale speler in meters. Voor de lokale speler zelf altijd `0.0`. |

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) volgen `Core.GestureLeftIdx` en `Core.GestureRightIdx` het afgeronde gebaar ook als er in de controller van de avatar geen gelijknamige parameter staat. Voorheen werden ze alleen bijgewerkt als die parameter bestond. Bij andere spelers is `Core.CancelEmote` normaal alleen `true` als de speler tijdens een emote beweegt, en anders `false`. Het spel kan de waarde alsnog op `true` zetten tot de volgende reguliere update wanneer de avatar weer zichtbaar wordt of rond een sterfanimatie tijdens een gevecht.
:::

#### Gebaarwaarden

Deze waarden komen overeen met de CCK-enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll`.

| Waarde | Gebaar |
| --- | --- |
| `-1` | Open hand |
| `0` | Neutraal |
| `0` tot `1` | Vuist (analoge waarde, waarbij `1` een volledig gesloten vuist is) |
| `2` | Duim omhoog |
| `3` | Pistoolgebaar |
| `4` | Wijzen |
| `5` | V-teken (vrede) |
| `6` | Rock-'n-rollgebaar |

In [Handgebaren](/avatars/hand-gestures/) lees je hoe elk invoerapparaat deze waarden doorgeeft.

#### Viseemwaarden

| Index | Viseem | Index | Viseem | Index | Viseem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Positie en oriëntatie

| Naam | Beschrijving |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Huidige positie van de speler in wereldruimte. |
| `GetRotation() : Quaternion` | Huidige rotatie van de speler in wereldruimte. |
| `GetForward(): Vector3` | Richtingsvector die voor de speler recht vooruit wijst. |

### Kijkpunt en stempunt

| Naam | Beschrijving |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Positie van het kijkpunt in de wereld. |
| `GetViewPointRotation() : Quaternion` | Rotatie van het kijkpunt in de wereld. |
| `GetVoicePointPosition() : Vector3` | Positie van het stempunt in de wereld. |
| `GetVoicePointRotation() : Quaternion` | Rotatie van het stempunt in de wereld. |

### Zwaartekracht

| Naam | Beschrijving |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Huidige zwaartekrachtvector die op de speler werkt. |
| `GetGravityDirection() : Vector3` | Richting van de zwaartekracht die op de speler werkt. |

### Profielafbeelding

De afbeelding moet eerst worden gedownload. `RequestProfileImage` geeft daarom geen waarde terug en roept je functie aan zodra het verzoek is afgehandeld. Het [voorbeeld met profiel- en avatarafbeeldingen](../examples/player-profile-picture) laat zien hoe dat werkt.

| Naam | Beschrijving |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Vraagt de profielafbeelding van de speler op. Geef als tweede argument `true` mee om een `Texture` te krijgen in plaats van een `Texture2D`, zoals vereist voor `Material.SetTexture`. |
| `callback(texture, userId)` | Wordt aangeroepen met de textuur (of `nil` als de download is mislukt) en de gebruikers-ID van de speler. |

### Naamplaatje

| Naam | Beschrijving |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Positie in wereldruimte van het naamplaatje boven de speler. |

## Lokale speler

De leden hieronder werken alleen voor de lokale speler. Voor een andere speler geven de getters `nil` terug en hebben de overige aanroepen geen effect.

### Wie mag wat aanroepen?

Naast de [contextregels](./context-and-permissions) gelden er twee controles.

Voor de methoden die alleen de eigenaar mag aanroepen (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) moet de eigenaarscontext van het script lokaal zijn. Dat geldt voor elk wereldscript, voor een avatarscript bij de speler die de avatar draagt (`IsWornByMe`) en voor een propscript bij de speler die de prop heeft gespawnd (`IsSpawnedByMe`). Andere scripts krijgen een toegangsfout.

Elk script kan de bewegingsmethoden (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) aanroepen. Het spel voert de beweging pas uit als de instelling *move without user input* van de speler de herkomst van het script toestaat. Wereldscripts en props die door de wereld zijn gespawnd, zijn altijd toegestaan. Voor avatar- en propscripts bepaalt de instelling of ze zijn toegestaan. Standaard mag content die de lokale speler of een vriend draagt of heeft gespawnd de speler bewegen. Daarnaast werken `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` en de meeste overloads van `TeleportPlayerTo` vanuit avatars en props alleen als de wereld vliegen toestaat. Als een bewegingsaanroep vanuit je avatar geen effect lijkt te hebben, controleer dan eerst deze twee instellingen.

### Eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `IsAuthenticated : bool` | Of de speler geauthenticeerd is. |
| `IsUsingVR : bool` | Of de speler in VR speelt. |
| `ImmersionDepth : float` | Hoe diep de speler onder water is, van `0` (niet ondergedompeld) tot `1` (volledig ondergedompeld). |
| `IsImmobilized : bool` | Of de speler is vastgezet. |
| `IsFlying : bool` | Of de speler vliegt. |
| `IsFlyingWithNoClip : bool` | Of de speler met no-clip vliegt. |
| `IsFlightAllowed : bool` | Of de huidige wereld vliegen toestaat. |

### Methoden

| Naam | Beschrijving |
| --- | --- |
| `GetHeadingOffset() : float` | Hoek tussen de voorwaartse richting van de speelruimte en de huidige voorwaartse richting van de speler. |
| `GetPlaySpaceScale() : float` | Verhouding tussen de lengte van de avatar en de werkelijke lengte van de speler. |
| `GetPlaySpaceOffset() : Vector3` | Lokale verplaatsing vanaf het midden van de speelruimte naar de positie van de speler. |
| `GetControllerVelocity() : Vector3` | Huidige snelheid van de controller van de speler. |

### Beweging

| Naam | Beschrijving |
| --- | --- |
| `Respawn() : void` | Laat de speler respawnen. Alleen voor de eigenaar. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Zet vliegen en no-clip aan of uit. Alleen voor de eigenaar. |
| `SetImmobilized(bool isImmobilized) : void` | Zet de speler vast of laat die weer bewegen. Alleen voor de eigenaar. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Oefent een kracht uit op de speler. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lanceert de speler met een opgegeven snelheid. |
| `ResetAllForces() : void` | Wist alle krachten die op de speler werken. |
| `PauseGroundConstraint() : void` | Schakelt de grondbegrenzing 0,1 seconde uit, zodat de speler van de grond kan komen. |
| `SetControllerVelocity(Vector3 velocity) : void` | Stelt de snelheid van de controller van de speler in. |
| `SetPosition(Vector3 worldPosition) : void` | Verplaatst de speler zonder interpolatie, zonder het grondcontact bij te werken en zonder de snelheid te behouden. Gebruik [teleportatie](#teleportation) als je dat zelf wilt regelen. |
| `SetRotation(Quaternion worldRotation) : void` | Draait de speler op dezelfde manier. |

### Teleportatie

| Naam | Beschrijving |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporteert de speler naar een positie en past desgewenst een relatieve rotatie toe. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert de speler naar een positie en stelt de rotatie in met Eulerhoeken. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert de speler naar een positie en stelt de rotatie in. Deze overload werkt ook als de wereld vliegen niet toestaat. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert de speler naar de positie en oriëntatie van een transform. |

### Avatars beheren

| Naam | Beschrijving |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Laadt een avatar voor de lokale speler. Geeft `false` terug zolang de gedeelde wachttijd van 3 seconden voor het wisselen van avatar loopt. Alleen voor de eigenaar. |

### IK aansturen

#### Eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokale as van de bone van de linkerhand, van de pols naar de handpalm. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokale as van de bone van de linkerhand, van de handpalm naar de duim. |
| `IKRightWristToPalmAxis : Vector3` | Hetzelfde voor de rechterhand. |
| `IKRightPalmToThumbAxis : Vector3` | Hetzelfde voor de rechterhand. |

#### Methoden

Alle gewichten lopen van `0.0` tot `1.0`. Alleen de eigenaar kan deze methoden aanroepen.

| Naam | Beschrijving |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Gewicht van de lichaamsbesturing voor het hoofd. |
| `SetBodyControlPelvisWeight(float value) : void` | Gewicht van de lichaamsbesturing voor het bekken. |
| `SetBodyControlLeftArmWeight(float value) : void` | Gewicht van de lichaamsbesturing voor de linkerarm. |
| `SetBodyControlRightArmWeight(float value) : void` | Gewicht van de lichaamsbesturing voor de rechterarm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Gewicht van de lichaamsbesturing voor het linkerbeen. |
| `SetBodyControlRightLegWeight(float value) : void` | Gewicht van de lichaamsbesturing voor het rechterbeen. |
| `SetBodyControlLocomotionWeight(float value) : void` | Gewicht van de lichaamsbesturing voor voortbeweging. |
