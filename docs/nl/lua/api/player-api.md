---
title: "PlayerAPI"
description: "De globale variabele PlayerAPI en het Player-object: spelerslijsten, kernparameters van de Animator, posities en besturing van beweging, teleportatie en IK voor de lokale speler."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

Met `PlayerAPI` zijn de spelers in de instantie op te vragen als [Player](#player)-objecten. Per speler zijn de identiteit, kernparameters van de Animator en posities beschikbaar. Voor de lokale speler zijn ook beweging, teleportatie, vliegen, avatarwissels en IK-gewichten te regelen. Sommige functies werken alleen voor de eigenaar van de content, en beweging is ook afhankelijk van de instellingen van de speler. Elke client verplaatst uitsluitend zijn eigen lokale speler. Een script kan dus geen andere spelers rondduwen. Zie [Spelergebeurtenissen](./events#player-events) voor callbacks bij het betreden en verlaten van de instantie.

## Statische functies [#static-functions]

| Naam | Beschrijving |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | De speler met exact die gebruikersnaam (hoofdlettergevoelig), of `nil`. |
| `FindPlayerByUserId(string userId) : Player` | De speler met die gebruikers-ID, of `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | De lokale of andere speler die zich het dichtst bij `position` bevindt, of `nil` als er niemand binnen ongeveer 3 km is. |
| `IsFriendsWith(string userId) : bool` | Geeft aan of de lokale speler bevriend is met die gebruiker. Ook `true` voor de eigen gebruikers-ID van de lokale speler. |

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `LocalPlayer : Player` | De lokale speler. |
| `AllPlayers : List<Player>` | Alle spelers, inclusief de lokale speler. |
| `RemotePlayers : List<Player>` | Alle andere spelers. |
| `PlayerCount : int` | Aantal spelers, inclusief de lokale speler. |

## Player

Een `Player` verwijst naar de lokale speler of een andere speler. De API-elementen in dit gedeelte werken voor beide. Controleer een eerder opgeslagen spelerreferentie met `IsValid(player)` vóór gebruik, want de referentie is ongeldig zodra de speler de instantie heeft verlaten.

### Eigenschappen [#properties]

| Naam | Beschrijving |
| --- | --- |
| `IsLocal : bool` | Geeft aan of dit de lokale speler is. |
| `IsRemote : bool` | Geeft aan of dit een andere speler is. |
| `Username : string` | Gebruikersnaam van de speler. |
| `UserID : string` | Gebruikers-ID van de speler. Gebruik deze ID om spelers te identificeren, in plaats van de gebruikersnaam. |
| `Avatar : Avatar` | De [Avatar](./avatar-api#avatar) van de speler. |
| `Spawnables : List<Spawnable>` | Props die de speler heeft gespawnd (zie [Spawnable](./spawnable-api#spawnable)). |
| `Core` | De [kernparameters](#core-parameters) van de speler. |
| `IsNameplateActive : bool` | Geeft aan of het naamplaatje van deze speler wordt getoond (instelling voor lokale naamplaatjes of die van andere spelers). |

### Kernparameters [#core-parameters]

Via `Player.Core` zijn de kernparameters van de Animator van de avatar alleen-lezen beschikbaar. Het spel stelt deze waarden in om de avatar te animeren, waardoor ze kunnen afwijken van de onbewerkte invoer van de speler. [Animator-parameters](/avatars/animator-parameters/) beschrijft hoe elke waarde tot stand komt.

| Naam | Beschrijving |
| --- | --- |
| `Core.MovementX : float` | Waarde voor zijwaartse beweging, van `-1.0` tot `1.0`. |
| `Core.MovementY : float` | Waarde voor voorwaartse beweging, van `-1.0` tot `1.0`. |
| `Core.GestureLeft : float` | Gebaar van de linkerhand, van `-1.0` tot `6.0`. Het bereik van `0.0` tot `1.0` bepaalt het analoge gewicht van de vuist. Zie [gebaarwaarden](#gesture-values). |
| `Core.GestureLeftIdx : float` | Gebaar van de linkerhand, afgerond op het dichtstbijzijnde gehele getal. |
| `Core.GestureRight : float` | Gebaar van de rechterhand, met hetzelfde bereik. |
| `Core.GestureRightIdx : float` | Gebaar van de rechterhand, afgerond op het dichtstbijzijnde gehele getal. |
| `Core.Crouching : bool` | De speler hurkt. |
| `Core.Prone : bool` | De speler ligt plat. |
| `Core.Flying : bool` | De speler vliegt (of gebruikt de bediening voor gewichtloosheid). |
| `Core.Sitting : bool` | De speler zit. |
| `Core.Swimming : bool` | De speler zwemt. |
| `Core.Grounded : bool` | De speler staat op de grond (ook waar tijdens zwemmen, zitten of pauzeren). |
| `Core.AFK : bool` | De speler is afwezig (VR-headset afgezet met AFK-detectie ingeschakeld, of de AFK-schakelaar staat aan). |
| `Core.Toggle : int` | Geselecteerde schakelstand, van `0` tot `7`. |
| `Core.Emote : int` | Af te spelen emote, van `0` (geen) tot `8`. Bij de lokale speler keert de waarde binnen 0,1 s na het instellen terug naar `0`. |
| `Core.CancelEmote : bool` | Waar zolang een emote moet stoppen, bijvoorbeeld wanneer de speler beweegt. |
| `Core.VisemeIdx : int` | Index van het huidige viseem, van `0` tot `14`. Zie [viseemwaarden](#viseme-values). |
| `Core.VisemeLoudness : float` | Volume van het viseem, van `0.0` tot `1.0`. |
| `Core.DistanceTo : float` | Afstand tot de lokale speler in meters. Voor de lokale speler altijd `0.0`. |

`Core.GestureLeftIdx` en `Core.GestureRightIdx` volgen de afgeronde gebaarwaarde ook als de Animator Controller van de avatar geen parameter met die naam bevat. Voor andere spelers is `Core.CancelEmote` normaal alleen `true` zolang een emote wordt afgespeeld en de speler beweegt, en anders `false`. Het spel kan de waarde toch tot de volgende reguliere update op `true` houden wanneer de avatar opnieuw zichtbaar wordt of rond een sterfanimatie tijdens gevechten. Vóór 2026.4.0 werden de twee `Idx`-waarden alleen bijgewerkt als de controller de betreffende parameters declareerde.

#### Gebaarwaarden [#gesture-values]

Deze komen overeen met de CCK-enum `ABI.CCK.Scripts.CVRCommon.GestureIndex` in `Assembly-CSharp.dll`.

| Waarde | Gebaar |
| --- | --- |
| `-1` | Open hand |
| `0` | Neutraal |
| `0` tot `1` | Vuist (analoog gewicht, `1` is een volledig gesloten vuist) |
| `2` | Duim omhoog |
| `3` | Pistoolgebaar |
| `4` | Wijzen met de vinger |
| `5` | V-teken (vredesteken) |
| `6` | Rock-'n-rollgebaar |

[Handgebaren](/avatars/hand-gestures/) beschrijft hoe elk invoerapparaat deze waarden levert.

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
| `GetForward(): Vector3` | Richtingsvector die naar voren wijst ten opzichte van de speler. |

### Kijkpunt en stempunt [#view-and-voice-points]

| Naam | Beschrijving |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Positie van het kijkpunt in de wereld. |
| `GetViewPointRotation() : Quaternion` | Rotatie van het kijkpunt in de wereld. |
| `GetVoicePointPosition() : Vector3` | Positie van het stempunt in de wereld. |
| `GetVoicePointRotation() : Quaternion` | Rotatie van het stempunt in de wereld. |

Als de lokale client een andere speler weergeeft als Lookalike of generiek vervangend model, lezen deze vier methoden het kijkpunt en stempunt van dat model uit. De waarden volgen dus het hoofd daarvan.

### Zwaartekracht [#gravity]

| Naam | Beschrijving |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Huidige zwaartekrachtvector die op de speler inwerkt. |
| `GetGravityDirection() : Vector3` | Richting van de zwaartekracht die op de speler inwerkt. |

### Profielafbeelding [#profile-picture]

De afbeelding moet eerst worden gedownload. `RequestProfileImage` geeft daarom geen waarde terug en roept de callback aan zodra het verzoek is afgehandeld. Het [voorbeeld voor profiel- en avatarafbeeldingen](../examples/player-profile-picture) laat het volledige proces zien.

| Naam | Beschrijving |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Vraagt de profielafbeelding van de speler op. Geef `true` mee als tweede argument om een `Texture` in plaats van een `Texture2D` te ontvangen (vereist voor `Material.SetTexture`). |
| `callback(texture, userId)` | Wordt aangeroepen met de textuur (of `nil` als het downloaden is mislukt) en de gebruikers-ID van de speler. |

### Naamplaatje [#nameplate]

| Naam | Beschrijving |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Positie in de wereld boven de speler waar het naamplaatje staat. |

## Lokale speler [#local-player]

De onderstaande API-elementen geven alleen waarden terug voor de lokale speler. Voor een andere speler geven de getters `nil` terug en hebben de methoden geen effect.

### Toegangsrechten per methode [#who-can-call-what]

Naast de [contextregels](./context-and-permissions) gelden twee toegangscontroles.

De methoden die alleen voor de eigenaar beschikbaar zijn (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) werken alleen wanneer de lokale speler eigenaar is van de content waarin het script staat. Dat geldt voor elk wereldscript, een avatarscript op de client van de speler die de avatar draagt (`IsWornByMe`), of een propscript op de client van de speler die de prop heeft gespawnd (`IsSpawnedByMe`). In alle andere gevallen leidt de aanroep tot de foutmelding `Access to method Respawn denied in a OTHER owner context.` en stopt het script.

De bewegingsmethoden (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`) zijn vanuit elk script aan te roepen. Het spel past ze alleen toe als de instelling van de speler voor *bewegen zonder gebruikersinvoer* de herkomst van het script toestaat. Wereldscripts en vanuit de wereld gespawnde props zijn altijd toegestaan. Voor avatar- en propscripts is de instelling bepalend. Standaard is content toegestaan die door de lokale speler of een vriend wordt gedragen of is gespawnd. Bovendien werken `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` en de meeste overloads van `TeleportPlayerTo` vanuit avatars en props alleen als de wereld vliegen toestaat. Controleer eerst deze twee instellingen als een bewegingsaanroep vanuit een avatar geen effect lijkt te hebben.

### Eigenschappen [#properties-1]

| Naam | Beschrijving |
| --- | --- |
| `IsAuthenticated : bool` | Geeft aan of de speler is geauthenticeerd. |
| `IsUsingVR : bool` | Geeft aan of de speler in VR speelt. |
| `ImmersionDepth : float` | Hoe diep de speler in het water is ondergedompeld, van `0` (niet ondergedompeld) tot `1` (volledig ondergedompeld). |
| `IsImmobilized : bool` | Geeft aan of de speler zich niet kan bewegen. |
| `IsFlying : bool` | Geeft aan of de speler vliegt. |
| `IsFlyingWithNoClip : bool` | Geeft aan of de speler met no-clip vliegt. |
| `IsFlightAllowed : bool` | Geeft aan of de huidige wereld vliegen toestaat. |

### Methoden [#methods]

| Naam | Beschrijving |
| --- | --- |
| `GetHeadingOffset() : float` | Hoek tussen de voorwaartse richting van de speelruimte en die van de speler op dit moment. |
| `GetPlaySpaceScale() : float` | Verhouding tussen de lengte van de avatar en de werkelijke lengte van de speler. |
| `GetPlaySpaceOffset() : Vector3` | Lokale verplaatsing vanaf het middelpunt van de speelruimte tot de positie van de speler. |
| `GetControllerVelocity() : Vector3` | Huidige snelheidsvector van de spelercontroller. |

### Beweging [#movement]

| Naam | Beschrijving |
| --- | --- |
| `Respawn() : void` | Laat de speler respawnen. Alleen voor de eigenaar. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Zet vliegen en no-clip aan of uit. Alleen voor de eigenaar. |
| `SetImmobilized(bool isImmobilized) : void` | Blokkeert of ontgrendelt de beweging van de speler. Alleen voor de eigenaar. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Oefent een kracht uit op de speler. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Lanceert de speler met een bepaalde snelheidsvector. |
| `ResetAllForces() : void` | Wist alle krachten op de speler. |
| `PauseGroundConstraint() : void` | Heft de grondbegrenzing gedurende 0,1 s op, zodat de speler los kan komen van de grond. |
| `SetControllerVelocity(Vector3 velocity) : void` | Stelt de snelheidsvector van de spelercontroller in. |
| `SetPosition(Vector3 worldPosition) : void` | Verplaatst de speler zonder interpolatie, grondcontactcontrole of behoud van snelheid. Zie [teleportatie](#teleportation) voor meer controle. |
| `SetRotation(Quaternion worldRotation) : void` | Roteert de speler op dezelfde manier. |

### Teleportatie [#teleportation]

| Naam | Beschrijving |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporteert naar een positie en past optioneel een rotatieverschil toe. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert naar een positie en Euler-rotatie. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert naar een positie en rotatie. Deze overload controleert niet of de wereld vliegen toestaat. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporteert naar de positie en oriëntatie van een Transform. |

### Avatarbeheer [#avatar-management]

| Naam | Beschrijving |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Laadt een avatar voor de lokale speler. Geeft `false` terug zolang de gedeelde afkoeltijd van 3 seconden voor avatarwissels nog loopt. Alleen voor de eigenaar. |

### IK-besturing [#ik-control]

#### Eigenschappen [#properties-2]

| Naam | Beschrijving |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokale as van de bone van de linkerhand, gericht van de pols naar de handpalm. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokale as van de bone van de linkerhand, gericht van de handpalm naar de duim. |
| `IKRightWristToPalmAxis : Vector3` | Hetzelfde voor de rechterhand. |
| `IKRightPalmToThumbAxis : Vector3` | Hetzelfde voor de rechterhand. |

#### Methoden [#methods-1]

Alle gewichten lopen van `0.0` tot `1.0`. Alle onderstaande methoden zijn alleen voor de eigenaar beschikbaar.

| Naam | Beschrijving |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Gewicht voor het hoofd binnen de lichaamsbesturing. |
| `SetBodyControlPelvisWeight(float value) : void` | Gewicht voor het bekken binnen de lichaamsbesturing. |
| `SetBodyControlLeftArmWeight(float value) : void` | Gewicht voor de linkerarm binnen de lichaamsbesturing. |
| `SetBodyControlRightArmWeight(float value) : void` | Gewicht voor de rechterarm binnen de lichaamsbesturing. |
| `SetBodyControlLeftLegWeight(float value) : void` | Gewicht voor het linkerbeen binnen de lichaamsbesturing. |
| `SetBodyControlRightLegWeight(float value) : void` | Gewicht voor het rechterbeen binnen de lichaamsbesturing. |
| `SetBodyControlLocomotionWeight(float value) : void` | Gewicht voor voortbeweging binnen de lichaamsbesturing. |
