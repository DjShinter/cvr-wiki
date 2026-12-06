---
title: "PlayerAPI"
description: "Spelerslijsten, kernparameters van de Animator en posities via PlayerAPI en Player, met beweging, teleportatie en IK-besturing voor de lokale speler."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` geeft de spelers in de instantie terug als [Player](#player)-objecten, waarmee hun identiteit, kernparameters van de Animator en posities zijn op te vragen. Voor de lokale speler zijn er ook functies om te bewegen, te teleporteren, te vliegen, van avatar te wisselen en IK-gewichten in te stellen. Bij de meeste daarvan bepalen het eigenaarschap en de bewegingsinstellingen van de speler of een aanroep effect heeft. Zie [Spelersgebeurtenissen](./events#player-events) voor callbacks bij het betreden en verlaten van de instantie.

## Statische functies [#static-functions]

| Naam | Beschrijving |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Geeft de speler met de opgegeven gebruikersnaam terug, of `nil` als die naam niet is gevonden. |
| `FindPlayerByUserId(string userId) : Player` | Geeft de speler met het opgegeven gebruikers-ID terug, of `nil` als dat ID niet is gevonden. |
| `GetClosestPlayer(Vector3 position) : Player` | Geeft de speler terug die zich het dichtst bij `position` bevindt. Dat kan ook de lokale speler zijn. |
| `IsFriendsWith(string userId) : bool` | Geeft aan of de opgegeven gebruiker bevriend is met de lokale speler. |

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `LocalPlayer : Player` | De lokale speler. |
| `AllPlayers : List<Player>` | De lokale speler en alle andere spelers. |
| `RemotePlayers : List<Player>` | Alle spelers behalve de lokale speler. |
| `PlayerCount : int` | Het totale aantal spelers, met inbegrip van de lokale speler. |

## Player [#player]

De API-elementen in deze sectie werken voor elk `Player`-object, ongeacht of het de lokale speler of een andere speler vertegenwoordigt. Controleer een eerder bewaarde referentie vóór gebruik met `IsValid(player)`, want die is ongeldig zodra de speler de instantie verlaat.

### Eigenschappen [#properties]

| Naam | Beschrijving |
| --- | --- |
| `IsLocal : bool` | Geeft aan of het om de lokale speler gaat. |
| `IsRemote : bool` | Geeft aan of het om een andere speler gaat. |
| `Username : string` | Gebruikersnaam van de speler. |
| `UserID : string` | Gebruikers-ID van de speler. Identificeer spelers uitsluitend aan de hand van dit ID. |
| `Avatar : Avatar` | De [Avatar](./avatar-api#avatar) die de speler draagt. |
| `Spawnables : List<Spawnable>` | De door de speler gespawnde props (zie [Spawnable](./spawnable-api#spawnable)). |
| `Core` | De [kernparameters](#core-parameters) die bij de speler horen. |
| `IsNameplateActive : bool` | Geeft aan of het naamplaatje zichtbaar is volgens de instelling voor de lokale speler of voor andere spelers. |

### Kernparameters [#core-parameters]

Via `Player.Core` zijn de kernparameters van de Animator van de avatar alleen uit te lezen. Het spel stelt deze waarden in om de avatar te animeren, waardoor ze kunnen afwijken van de rechtstreekse invoer van de speler. [Animator-parameters](/avatars/animator-parameters/) beschrijft hoe elke waarde tot stand komt.

| Naam | Beschrijving |
| --- | --- |
| `Core.MovementX : float` | Waarde voor zijwaartse beweging, met een bereik van `-1.0` tot `1.0`. |
| `Core.MovementY : float` | Waarde voor beweging langs de voorwaartse as, met een bereik van `-1.0` tot `1.0`. |
| `Core.GestureLeft : float` | Gebaarwaarde voor de linkerhand, van `-1.0` tot `6.0`. De waarden van `0.0` tot `1.0` geven aan hoe ver de vuist gesloten is. Zie [gebaarwaarden](#gesture-values). |
| `Core.GestureLeftIdx : float` | Gebaarwaarde voor de linkerhand, afgerond op het dichtstbijzijnde gehele getal. |
| `Core.GestureRight : float` | Gebaarwaarde voor de rechterhand, met hetzelfde bereik als voor de linkerhand. |
| `Core.GestureRightIdx : float` | Gebaarwaarde voor de rechterhand, afgerond op het dichtstbijzijnde gehele getal. |
| `Core.Crouching : bool` | Geeft aan of de speler gehurkt is. |
| `Core.Prone : bool` | Geeft aan of de speler op de buik ligt. |
| `Core.Flying : bool` | Geeft aan of de speler vliegt of de besturing voor gewichtloosheid gebruikt. |
| `Core.Sitting : bool` | Geeft aan of de speler zit. |
| `Core.Swimming : bool` | Geeft aan of de speler zwemt. |
| `Core.Grounded : bool` | Geeft aan of de speler op de grond staat. De waarde is ook waar als de speler zwemt, zit of het spel op pauze staat. |
| `Core.AFK : bool` | De speler geldt als afwezig als de VR-headset is afgezet terwijl AFK-detectie aanstaat, of als de speler de AFK-schakelaar heeft aangezet. |
| `Core.Toggle : int` | Geselecteerde schakelstand, van `0` tot `7`. |
| `Core.Emote : int` | Nummer van de af te spelen emote, van `0` (geen emote) tot `8`. Bij de lokale speler keert de waarde binnen 0,1 seconde na het instellen terug naar `0`. |
| `Core.CancelEmote : bool` | Waar zolang een emote moet worden afgebroken, bijvoorbeeld als de speler beweegt. |
| `Core.VisemeIdx : int` | Index van het huidige viseem, van `0` tot `14`. Zie [viseemwaarden](#viseme-values). |
| `Core.VisemeLoudness : float` | Geluidssterkte van het viseem, met een bereik van `0.0` tot `1.0`. |
| `Core.DistanceTo : float` | Afstand tot de lokale speler in meters, dus altijd `0.0` voor de lokale speler zelf. |

:::note[Vooruitblik op public-nightly]
Sinds build 27075534 (2026-12-02) volgen `Core.GestureLeftIdx` en `Core.GestureRightIdx` de afgeronde gebaarwaarde ook zonder gelijknamige parameter in de Animator Controller van de avatar. Voorheen was die parameter nodig om de waarde bij te werken. Bij andere spelers is `Core.CancelEmote` normaal alleen `true` als de speler beweegt terwijl er een emote wordt afgespeeld, en anders `false`. Bij het opnieuw zichtbaar worden van de avatar of rond een sterfanimatie tijdens een gevecht kan het spel de waarde alsnog op `true` zetten. Die waarde blijft dan staan tot de volgende reguliere update.
:::

#### Gebaarwaarden [#gesture-values]

De CCK-enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll` gebruikt dezelfde waarden.

| Waarde | Gebaar |
| --- | --- |
| `-1` | Open hand |
| `0` | Neutraal |
| `0` tot `1` | Vuist (analoge waarde waarbij `1` staat voor een volledig gesloten vuist) |
| `2` | Duim omhoog |
| `3` | Pistoolgebaar |
| `4` | Wijsgebaar |
| `5` | V-teken (vrede) |
| `6` | Rock-'n-rollgebaar |

[Handgebaren](/avatars/hand-gestures/) beschrijft hoe de waarden per invoerapparaat tot stand komen.

#### Viseemwaarden [#viseme-values]

| Index | Viseem | Index | Viseem | Index | Viseem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Positie en oriëntatie [#position-and-orientation]

| Naam | Beschrijving |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Huidige positie van de speler in het wereldcoördinatenstelsel. |
| `GetRotation() : Quaternion` | Huidige rotatie van de speler in het wereldcoördinatenstelsel. |
| `GetForward(): Vector3` | Richtingsvector die recht vooruit wijst ten opzichte van de speler. |

### Kijkpunt en stempunt [#view-and-voice-points]

| Naam | Beschrijving |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Positie van het kijkpunt in het wereldcoördinatenstelsel. |
| `GetViewPointRotation() : Quaternion` | Rotatie van het kijkpunt in het wereldcoördinatenstelsel. |
| `GetVoicePointPosition() : Vector3` | Positie van het stempunt in het wereldcoördinatenstelsel. |
| `GetVoicePointRotation() : Quaternion` | Rotatie van het stempunt in het wereldcoördinatenstelsel. |

### Zwaartekracht [#gravity]

| Naam | Beschrijving |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | De zwaartekrachtvector die op dat moment op de speler werkt. |
| `GetGravityDirection() : Vector3` | Richting van de zwaartekracht die op de speler werkt. |

### Profielafbeelding [#profile-picture]

Omdat de afbeelding eerst moet worden gedownload, geeft `RequestProfileImage` geen waarde terug en roept de methode de meegegeven callback pas aan zodra het verzoek is afgehandeld. Het [voorbeeld met profiel- en avatarafbeeldingen](../examples/player-profile-picture) laat zien hoe dat werkt.

| Naam | Beschrijving |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Vraagt de profielafbeelding van de speler op. Geef als tweede argument `true` mee als er een `Texture` nodig is in plaats van een `Texture2D`, zoals bij `Material.SetTexture`. |
| `callback(texture, userId)` | De callback ontvangt de textuur (of `nil` als de download mislukt) en het gebruikers-ID van de speler. |

### Naamplaatje [#nameplate]

| Naam | Beschrijving |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Positie van het naamplaatje boven de speler, in het wereldcoördinatenstelsel. |

## Lokale speler [#local-player]

De onderstaande API-elementen werken alleen voor de lokale speler. Bij andere spelers geven de getters `nil` terug en hebben de overige aanroepen geen effect.

### Toegangscontroles [#who-can-call-what]

Voor deze aanroepen gelden naast de [contextregels](./context-and-permissions) twee aanvullende controles.

Voor methoden die alleen de eigenaar mag aanroepen (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) moet de eigenaarscontext van het script lokaal zijn. Dat is het geval bij elk wereldscript, bij een avatarscript als de lokale speler de avatar draagt (`IsWornByMe`) en bij een propscript als de lokale speler de prop heeft gespawnd (`IsSpawnedByMe`). Een aanroep uit een ander script levert een toegangsfout op.

Elk script kan de bewegingsmethoden aanroepen (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`). De instelling *move without user input* van de speler bepaalt welke avatar- en propscripts de speler ook daadwerkelijk mogen bewegen. Wereldscripts mogen de speler altijd bewegen, net als scripts op props die de wereld heeft gespawnd. Standaard mogen ook scripts op avatars die de lokale speler of een vriend draagt de speler bewegen, evenals scripts op props die een van hen heeft gespawnd. Bij aanroepen vanuit een avatar of prop werken `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` en de meeste overloads van `TeleportPlayerTo` bovendien alleen als de wereld vliegen toestaat. Controleer eerst de bewegingsinstelling van de speler en de instelling voor vliegen in de wereld als een bewegingsaanroep vanuit de eigen avatar geen effect lijkt te hebben.

### Eigenschappen [#properties-1]

| Naam | Beschrijving |
| --- | --- |
| `IsAuthenticated : bool` | Geeft aan of de speler is geauthenticeerd. |
| `IsUsingVR : bool` | Geeft aan of de speler VR gebruikt. |
| `ImmersionDepth : float` | Mate waarin de speler is ondergedompeld, van `0` (niet onder water) tot `1` (volledig onder water). |
| `IsImmobilized : bool` | Geeft aan of de speler is vastgezet. |
| `IsFlying : bool` | Geeft aan of de speler vliegt. |
| `IsFlyingWithNoClip : bool` | Geeft aan of de speler met no-clip vliegt. |
| `IsFlightAllowed : bool` | Geeft aan of vliegen is toegestaan in de huidige wereld. |

### Methoden [#methods]

| Naam | Beschrijving |
| --- | --- |
| `GetHeadingOffset() : float` | Hoek tussen de voorwaartse richting van de speelruimte en die van de speler op dat moment. |
| `GetPlaySpaceScale() : float` | Verhouding tussen de lengte van de avatar en de werkelijke lichaamslengte van de speler. |
| `GetPlaySpaceOffset() : Vector3` | Lokale vector van het midden van de speelruimte naar de positie van de speler. |
| `GetControllerVelocity() : Vector3` | Snelheid van de spelercontroller op dit moment. |

### Beweging [#movement]

| Naam | Beschrijving |
| --- | --- |
| `Respawn() : void` | Laat de speler respawnen. Alleen de eigenaar mag deze methode aanroepen. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Zet vliegen en no-clip aan of uit. Alleen de eigenaar mag deze methode aanroepen. |
| `SetImmobilized(bool isImmobilized) : void` | Blokkeert de beweging van de speler of heft die blokkering op. Alleen de eigenaar mag deze methode aanroepen. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Past een kracht toe op de speler. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lanceert de speler met de opgegeven snelheid. |
| `ResetAllForces() : void` | Verwijdert alle krachten die op de speler werken. |
| `PauseGroundConstraint() : void` | Heft de grondbegrenzing gedurende 0,1 seconde op, zodat de speler los kan komen van de grond. |
| `SetControllerVelocity(Vector3 velocity) : void` | Stelt de snelheid van de spelercontroller in. |
| `SetPosition(Vector3 worldPosition) : void` | Verplaatst de speler zonder interpolatie, bijwerking van het grondcontact of behoud van snelheid. Gebruik [teleportatie](#teleportation) om die opties afzonderlijk in te stellen. |
| `SetRotation(Quaternion worldRotation) : void` | Draait de speler, met dezelfde beperkingen als bij het verplaatsen. |

### Teleportatie [#teleportation]

| Naam | Beschrijving |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporteert de speler naar de doelpositie, eventueel met een relatieve rotatie. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert de speler naar de doelpositie met de opgegeven Eulerhoeken. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert de speler naar de doelpositie en past de opgegeven rotatie toe. Deze overload controleert niet of de wereld vliegen toestaat. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert de speler naar de positie en oriëntatie van de opgegeven Transform. |

### Avatarwisseling [#avatar-management]

| Naam | Beschrijving |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Laadt een avatar voor de lokale speler en geeft `false` terug zolang de gedeelde wachttijd van 3 seconden voor avatarwissels loopt. Alleen de eigenaar mag deze methode aanroepen. |

### IK-besturing [#ik-control]

#### Eigenschappen [#properties-2]

| Naam | Beschrijving |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokale as van de bone van de linkerhand, van de pols naar de handpalm. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokale as van de bone van de linkerhand, van de handpalm naar de duim. |
| `IKRightWristToPalmAxis : Vector3` | Lokale as van de bone van de rechterhand, van de pols naar de handpalm. |
| `IKRightPalmToThumbAxis : Vector3` | Lokale as van de bone van de rechterhand, van de handpalm naar de duim. |

#### Methoden [#methods-1]

De gewichten lopen van `0.0` tot `1.0`. Alleen de eigenaar mag de methoden in deze tabel aanroepen.

| Naam | Beschrijving |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Stelt het gewicht van de lichaamsbesturing voor het hoofd in. |
| `SetBodyControlPelvisWeight(float value) : void` | Stelt het gewicht van de lichaamsbesturing voor het bekken in. |
| `SetBodyControlLeftArmWeight(float value) : void` | Stelt het gewicht van de lichaamsbesturing voor de linkerarm in. |
| `SetBodyControlRightArmWeight(float value) : void` | Stelt het gewicht van de lichaamsbesturing voor de rechterarm in. |
| `SetBodyControlLeftLegWeight(float value) : void` | Stelt het gewicht van de lichaamsbesturing voor het linkerbeen in. |
| `SetBodyControlRightLegWeight(float value) : void` | Stelt het gewicht van de lichaamsbesturing voor het rechterbeen in. |
| `SetBodyControlLocomotionWeight(float value) : void` | Stelt het gewicht van de lichaamsbesturing voor de voortbeweging in. |
