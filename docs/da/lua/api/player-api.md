---
title: "PlayerAPI"
description: "Den globale værdi PlayerAPI og objektet Player giver adgang til spillerlister, kerneparametre og positioner samt bevægelse, teleportering og IK-styring for den lokale spiller."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` giver adgang til spillerne i instansen som [Player](#player)-objekter. For hver spiller kan scriptet læse identitet, kerneparametre i Animator og positioner. For den lokale spiller er der også adgang til bevægelse, teleportering, flyvning, avatarskift og IK-vægte. Nogle af funktionerne virker kun for indholdets ejer, og bevægelse afhænger også af spillerens egne indstillinger. Hver klient kan kun flytte sin egen lokale spiller, så et script kan ikke skubbe rundt med andre spillere. Se [Spillerhændelser](./events#player-events) for callbacks, når spillere kommer ind i eller forlader instansen.

## Statiske funktioner [#static-functions]

| Navn | Beskrivelse |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spilleren med nøjagtigt det angivne brugernavn (der skelnes mellem store og små bogstaver), ellers `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spilleren med det angivne bruger-id, ellers `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Spilleren nærmest `position`, også hvis det er den lokale spiller, eller `nil`, hvis ingen er inden for ca. 3 km. |
| `IsFriendsWith(string userId) : bool` | Om den lokale spiller er ven med den angivne bruger. Returnerer også `true` for den lokale spillers eget bruger-id. |

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalPlayer : Player` | Den lokale spiller. |
| `AllPlayers : List<Player>` | Alle spillere inklusive den lokale spiller. |
| `RemotePlayers : List<Player>` | Alle spillere bortset fra den lokale. |
| `PlayerCount : int` | Antal spillere inklusive den lokale. |

## Player [#player]

Et `Player`-objekt repræsenterer enten den lokale spiller eller en anden spiller. Medlemmerne i dette afsnit virker for begge. Hvis du har gemt en spillerreference tidligere, så kontrollér den med `IsValid(player)` før brug. Referencen er ikke længere gyldig, når spilleren har forladt instansen.

### Egenskaber [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `IsLocal : bool` | Om objektet repræsenterer den lokale spiller. |
| `IsRemote : bool` | Om objektet repræsenterer en anden spiller end den lokale. |
| `Username : string` | Spillerens brugernavn. |
| `UserID : string` | Spillerens bruger-id. Brug id'et frem for brugernavnet til at identificere spilleren. |
| `Avatar : Avatar` | Spillerens [avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Props, som spilleren har spawnet (se [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Spillerens [kerneparametre](#core-parameters). |
| `IsNameplateActive : bool` | Om spillerens navneskilt vises (indstillingen for den lokale spillers eller de øvrige spilleres navneskilte). |

### Kerneparametre [#core-parameters]

`Player.Core` giver læseadgang til avatarens kerneparametre i Animator. Spillet styrer værdierne for at animere avataren, så de kan afvige fra spillerens rå input. [Animator-parametre](/avatars/animator-parameters/) beskriver, hvordan hver værdi dannes.

| Navn | Beskrivelse |
| --- | --- |
| `Core.MovementX : float` | Værdi for sidebevægelse fra `-1.0` til `1.0`. |
| `Core.MovementY : float` | Værdi for bevægelse frem og tilbage fra `-1.0` til `1.0`. |
| `Core.GestureLeft : float` | Venstre hånds gestus fra `-1.0` til `6.0`. Fra `0.0` til `1.0` angiver værdien trinløst, hvor meget hånden er knyttet. Se [værdier for håndgestusser](#gesture-values). |
| `Core.GestureLeftIdx : float` | Venstre hånds gestusværdi afrundet til nærmeste heltal. |
| `Core.GestureRight : float` | Højre hånds gestus med samme værdiinterval. |
| `Core.GestureRightIdx : float` | Højre hånds gestusværdi afrundet til nærmeste heltal. |
| `Core.Crouching : bool` | Spilleren sidder på hug. |
| `Core.Prone : bool` | Spilleren ligger ned. |
| `Core.Flying : bool` | Spilleren flyver (eller bruger bevægelsesstyring uden tyngdekraft). |
| `Core.Sitting : bool` | Spilleren sidder ned. |
| `Core.Swimming : bool` | Spilleren svømmer. |
| `Core.Grounded : bool` | Spilleren har kontakt med underlaget (også sand under svømning, når spilleren sidder ned, eller når spillet er sat på pause). |
| `Core.AFK : bool` | Spilleren er fraværende (VR-headsettet er taget af med AFK-registrering slået til, eller AFK er slået til manuelt). |
| `Core.Toggle : int` | Valgt skiftetilstand fra `0` til `7`. |
| `Core.Emote : int` | Den emote, der skal afspilles, fra `0` (ingen) til `8`. For den lokale spiller vender værdien tilbage til `0` inden for 0,1 s, efter at den er sat. |
| `Core.CancelEmote : bool` | Sand, så længe en emote skal afbrydes, f.eks. når spilleren bevæger sig. |
| `Core.VisemeIdx : int` | Indekset for det aktuelle visem fra `0` til `14`. Se [visemværdier](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemets lydstyrke fra `0.0` til `1.0`. |
| `Core.DistanceTo : float` | Afstand til den lokale spiller i meter. Altid `0.0` for den lokale spiller selv. |

`Core.GestureLeftIdx` og `Core.GestureRightIdx` følger de afrundede gestusværdier, selv når avatarens controller ikke har parametre med de pågældende navne. For andre spillere er `Core.CancelEmote` normalt kun `true`, mens en emote afspilles, og spilleren bevæger sig, og ellers `false`. Spillet kan dog sætte værdien til `true` frem til næste almindelige opdatering, når avataren vises igen eller i forbindelse med en dødsanimation i kamp. Før 2026.4.0 blev de to `Idx`-værdier kun opdateret, hvis controlleren deklarerede dem.

#### Værdier for håndgestusser [#gesture-values]

Værdierne svarer til CCK's enumtype `ABI.CCK.Scripts.CVRCommon.GestureIndex` i `Assembly-CSharp.dll`.

| Værdi | Gestus |
| --- | --- |
| `-1` | Åben hånd |
| `0` | Neutral |
| `0` til `1` | Knyttet hånd (trinløs værdi, hvor `1` er helt knyttet) |
| `2` | Tommelfinger op |
| `3` | Fingerpistol |
| `4` | Pegende finger |
| `5` | V-tegn (fredstegn) |
| `6` | Rocktegn |

Se [Håndgestusser](/avatars/hand-gestures/) for en forklaring på, hvordan de enkelte inputenheder danner værdierne.

#### Visemværdier [#viseme-values]

| Indeks | Visem | Indeks | Visem | Indeks | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position og orientering [#position-and-orientation]

| Navn | Beskrivelse |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Spillerens aktuelle position i verdenskoordinater. |
| `GetRotation() : Quaternion` | Spillerens aktuelle rotation i verdensrummet. |
| `GetForward(): Vector3` | Spillerens fremadvektor. |

### Synspunkt og stemmepunkt [#view-and-voice-points]

| Navn | Beskrivelse |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Synspunktets position i verdenen. |
| `GetViewPointRotation() : Quaternion` | Synspunktets rotation i verdenen. |
| `GetVoicePointPosition() : Vector3` | Stemmepunktets position i verdenen. |
| `GetVoicePointRotation() : Quaternion` | Stemmepunktets rotation i verdenen. |

Når din klient viser en anden spiller med dennes Lookalike eller reservefigur, læser de fire metoder synspunktet og stemmepunktet på den viste figur, så værdierne følger figurens hoved.

### Tyngdekraft [#gravity]

| Navn | Beskrivelse |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Den aktuelle tyngdekraftsvektor, der påvirker spilleren. |
| `GetGravityDirection() : Vector3` | Retningen af tyngdekraften, der påvirker spilleren. |

### Profilbillede [#profile-picture]

Billedet skal først hentes. Derfor returnerer `RequestProfileImage` ingen værdi, men kalder din funktion, når anmodningen er afsluttet. Eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture) viser hele forløbet.

| Navn | Beskrivelse |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Anmoder om spillerens profilbillede. Angiv `true` som andet argument for at modtage en `Texture` frem for en `Texture2D` (nødvendigt for `Material.SetTexture`). |
| `callback(texture, userId)` | Kaldes med teksturen (eller `nil`, hvis hentningen mislykkedes) og spillerens bruger-id. |

### Navneskilt [#nameplate]

| Navn | Beskrivelse |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Positionen i verdenen, hvor navneskiltet sidder over spilleren. |

## Den lokale spiller [#local-player]

Medlemmerne nedenfor returnerer kun værdier for den lokale spiller. For andre spillere returnerer læsemetoderne `nil`, og metodekaldene har ingen virkning.

### Adgang til metoder [#who-can-call-what]

Ud over [kontekstreglerne](./context-and-permissions) gælder der to adgangskontroller.

Metoderne, der er forbeholdt ejeren (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`), virker kun, når den lokale spiller ejer det indhold, scriptet hører til. Det gælder alle verdensscripts, avatarscripts på den klient, hvor spilleren bruger avataren (`IsWornByMe`), og propscripts på den klient, hvor spilleren har spawnet proppen (`IsSpawnedByMe`). I alle andre tilfælde udløser kaldet fejlen `Access to method Respawn denied in a OTHER owner context.` og stopper scriptet.

Alle scripts kan kalde bevægelsesmetoderne (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`). Spillet udfører dog kun bevægelsen, hvis spillerens indstilling *move without user input* tillader bevægelse fra det indhold, scriptet stammer fra. Verdensscripts og props, som verdenen har spawnet, er altid tilladt. For avatar- og propscripts afgør indstillingen, om bevægelsen er tilladt. Som standard tillader den indhold, som den lokale spiller eller en ven bruger som avatar eller har spawnet som prop. Desuden virker `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` og de fleste overbelastninger af `TeleportPlayerTo` kun fra avatarer og props, hvis verdenen tillader flyvning. Hvis et bevægelseskald fra din avatar tilsyneladende er uden virkning, så kontrollér først disse to indstillinger.

### Egenskaber [#properties-1]

| Navn | Beskrivelse |
| --- | --- |
| `IsAuthenticated : bool` | Om spilleren er autentificeret. |
| `IsUsingVR : bool` | Om spilleren bruger VR. |
| `ImmersionDepth : float` | Hvor dybt spilleren er nedsænket i vand, fra `0` (ikke nedsænket) til `1` (helt nedsænket). |
| `IsImmobilized : bool` | Om spillerens bevægelse er låst. |
| `IsFlying : bool` | Om spilleren flyver. |
| `IsFlyingWithNoClip : bool` | Om spilleren flyver med no-clip. |
| `IsFlightAllowed : bool` | Om den aktuelle verden tillader flyvning. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetHeadingOffset() : float` | Vinklen mellem spilleområdets fremadretning og spillerens aktuelle fremadretning. |
| `GetPlaySpaceScale() : float` | Forholdet mellem avatarens højde og spillerens virkelige højde. |
| `GetPlaySpaceOffset() : Vector3` | Lokal forskydning fra spilleområdets midtpunkt til spillerens position. |
| `GetControllerVelocity() : Vector3` | Spillercontrollerens aktuelle hastighedsvektor. |

### Bevægelse [#movement]

| Navn | Beskrivelse |
| --- | --- |
| `Respawn() : void` | Respawner spilleren. Kun for ejeren. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Slår flyvning og no-clip til eller fra. Kun for ejeren. |
| `SetImmobilized(bool isImmobilized) : void` | Låser eller frigiver spillerens bevægelse. Kun for ejeren. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Påfører spilleren en kraft. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Slynger spilleren af sted med en angivet hastighed. |
| `ResetAllForces() : void` | Nulstiller alle kræfter, der påvirker spilleren. |
| `PauseGroundConstraint() : void` | Ophæver bindingen til underlaget i 0,1 s, så spilleren kan lette fra underlaget. |
| `SetControllerVelocity(Vector3 velocity) : void` | Sætter spillercontrollerens hastighedsvektor. |
| `SetPosition(Vector3 worldPosition) : void` | Flytter spilleren uden interpolation, opdatering af kontakten med underlaget eller bevarelse af hastigheden. Brug [teleportering](#teleportation) for at styre disse valg. |
| `SetRotation(Quaternion worldRotation) : void` | Ændrer spillerens rotation på samme måde. |

### Teleportering [#teleportation]

| Navn | Beskrivelse |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterer spilleren til en position med mulighed for at anvende en rotationsforskel. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en position og en rotation angivet i Euler-vinkler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en position og rotation. Denne overbelastning springer kontrollen af verdenens flyvetilladelse over. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en transforms position og orientering. |

### Avatarskift [#avatar-management]

| Navn | Beskrivelse |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Indlæser en avatar for den lokale spiller. Returnerer `false` i den fælles ventetid på 3 sekunder mellem avatarskift. Kun for ejeren. |

### IK-styring [#ik-control]

#### Egenskaber [#properties-2]

| Navn | Beskrivelse |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Venstre håndknogles lokale akse fra håndleddet mod håndfladen. |
| `IKLeftPalmToThumbAxis : Vector3` | Venstre håndknogles lokale akse fra håndfladen mod tommelfingeren. |
| `IKRightWristToPalmAxis : Vector3` | Tilsvarende akse for højre hånd. |
| `IKRightPalmToThumbAxis : Vector3` | Tilsvarende akse for højre hånd. |

#### Metoder [#methods-1]

Alle vægte ligger mellem `0.0` og `1.0`, og alle disse metoder er forbeholdt ejeren.

| Navn | Beskrivelse |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Kropssystemets vægt for hovedet. |
| `SetBodyControlPelvisWeight(float value) : void` | Kropssystemets vægt for bækkenet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Kropssystemets vægt for venstre arm. |
| `SetBodyControlRightArmWeight(float value) : void` | Kropssystemets vægt for højre arm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Kropssystemets vægt for venstre ben. |
| `SetBodyControlRightLegWeight(float value) : void` | Kropssystemets vægt for højre ben. |
| `SetBodyControlLocomotionWeight(float value) : void` | Kropssystemets vægt for lokomotion. |
