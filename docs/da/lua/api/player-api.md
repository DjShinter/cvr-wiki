---
title: "PlayerAPI"
description: "Den globale værdi PlayerAPI og objektet Player giver adgang til spillerlisten, kerneparametre og positioner samt den lokale spillers bevægelse, teleportering og IK-styring."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` giver adgang til instansens spillere som [Player](#player)-objekter. Hvert objekt indeholder spillerens identitet, kerneparametre og positioner. For den lokale spiller omfatter API'et også bevægelse, teleportering, flyvning, avatarskift og IK-vægte, hvor adgangen til de fleste funktioner afhænger af scriptets ejer og spillerens egne bevægelsesindstillinger. [Spillerhændelser](./events#player-events) beskriver de callbacks, spillet kalder, når spillere tilslutter sig eller forlader instansen.

## Statiske funktioner [#static-functions]

| Navn | Beskrivelse |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spilleren med det angivne brugernavn, hvis spilleren findes, ellers `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spilleren med det angivne bruger-id, hvis spilleren findes, ellers `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Den spiller, der befinder sig nærmest `position`, uanset om det er den lokale spiller eller en anden spiller. |
| `IsFriendsWith(string userId) : bool` | Angiver, om den lokale spiller har den angivne bruger som ven. |

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalPlayer : Player` | Den lokale spiller. |
| `AllPlayers : List<Player>` | Alle spillere i instansen, inklusive den lokale spiller. |
| `RemotePlayers : List<Player>` | Alle spillere i instansen bortset fra den lokale spiller. |
| `PlayerCount : int` | Det samlede antal spillere i instansen, inklusive den lokale spiller. |

## Player [#player]

Medlemmerne i dette afsnit virker på alle `Player`-objekter, uanset om de repræsenterer den lokale spiller eller en anden spiller. Kontrollér en gemt spillerreference med `IsValid(player)` før brug, da referencen bliver ugyldig, når spilleren forlader instansen.

### Egenskaber [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `IsLocal : bool` | Angiver, om objektet repræsenterer den lokale spiller. |
| `IsRemote : bool` | Angiver, om objektet repræsenterer en anden spiller end den lokale. |
| `Username : string` | Spillerens brugernavn. |
| `UserID : string` | Spillerens bruger-id. Brug udelukkende id'et til at identificere spilleren. |
| `Avatar : Avatar` | Spillerens [avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | De props, spilleren har spawnet. Typen er beskrevet under [Spawnable](./spawnable-api#spawnable). |
| `Core` | Spillerens [kerneparametre](#core-parameters). |
| `IsNameplateActive : bool` | Angiver, om spillerens navneskilt vises. Spillet bruger én indstilling for den lokale spillers navneskilt og en anden for de øvrige spilleres. |

### Kerneparametre [#core-parameters]

`Player.Core` giver læseadgang til avatarens kerneparametre i Animator. Spillet sætter værdierne for at animere avataren, så de kan afvige fra spillerens rå input. Se [Animator-parametre](/avatars/animator-parameters/) for en gennemgang af, hvordan spillet danner de enkelte værdier.

| Navn | Beskrivelse |
| --- | --- |
| `Core.MovementX : float` | Værdi for sidebevægelse fra `-1.0` til `1.0`. |
| `Core.MovementY : float` | Værdi for fremad- og bagudbevægelse fra `-1.0` til `1.0`. |
| `Core.GestureLeft : float` | Venstre hånds gestus, angivet med en værdi fra `-1.0` til `6.0`. Fra `0.0` til `1.0` angiver værdien trinløst, hvor meget hånden er knyttet. Se [værdier for håndgestusser](#gesture-values). |
| `Core.GestureLeftIdx : float` | Værdien for venstre hånds gestus, afrundet til nærmeste heltal. |
| `Core.GestureRight : float` | Højre hånds gestus, med samme værdiinterval som for venstre hånd. |
| `Core.GestureRightIdx : float` | Værdien for højre hånds gestus, afrundet til nærmeste heltal. |
| `Core.Crouching : bool` | Angiver, om spilleren sidder på hug. |
| `Core.Prone : bool` | Angiver, om spilleren ligger ned. |
| `Core.Flying : bool` | Angiver, om spilleren flyver eller bruger bevægelsesstyring uden tyngdekraft. |
| `Core.Sitting : bool` | Angiver, om spilleren sidder ned. |
| `Core.Swimming : bool` | Angiver, om spilleren svømmer. |
| `Core.Grounded : bool` | Sand, når spilleren har kontakt med underlaget, svømmer, sidder ned eller har sat spillet på pause. |
| `Core.AFK : bool` | Angiver, om spilleren er fraværende. Spillet registrerer fravær, hvis spilleren selv slår AFK til, eller hvis spilleren tager VR-headsettet af, mens AFK-registrering er slået til. |
| `Core.Toggle : int` | Den valgte skiftetilstand, fra `0` til `7`. |
| `Core.Emote : int` | Den emote, der skal afspilles, angivet med en værdi fra `0` (ingen) til `8`. For den lokale spiller vender værdien tilbage til `0`, senest 0,1 s efter at den er sat. |
| `Core.CancelEmote : bool` | Sand, når afspilningen af en emote skal afbrydes, f.eks. fordi spilleren bevæger sig. |
| `Core.VisemeIdx : int` | Indekset for det aktuelle visem, fra `0` til `14`. Se [visemværdier](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemets lydstyrke på en skala fra `0.0` til `1.0`. |
| `Core.DistanceTo : float` | Afstanden i meter til den lokale spiller. Værdien er derfor altid `0.0` for den lokale spiller selv. |

:::note[Kommende ændring i public-nightly]
Fra build 27075534 (2026-12-02) følger `Core.GestureLeftIdx` og `Core.GestureRightIdx` hver især den afrundede gestusværdi, også hvis avatarens controller mangler den tilsvarende parameter. Tidligere opdaterede spillet kun værdierne, hvis parametrene fandtes. For andre spillere end den lokale er `Core.CancelEmote` normalt kun `true`, hvis spilleren bevæger sig under afspilning af en emote, og ellers `false`. Spillet kan dog tvinge værdien til `true` frem til næste almindelige opdatering, når avataren bliver synlig igen eller i forbindelse med en dødsanimation i kamp.
:::

#### Værdier for håndgestusser [#gesture-values]

Værdierne er de samme som i CCK's enumtype `ABI.CCK.Scripts.CVRCommon.GestureIndex` i `Assembly-CSharp.dll`.

| Værdi | Gestus |
| --- | --- |
| `-1` | Åben hånd |
| `0` | Neutral |
| `0` til `1` | Knyttet hånd (trinløs værdi, hvor `1` betyder helt knyttet) |
| `2` | Tommelfinger op |
| `3` | Fingerpistol |
| `4` | Pegende finger |
| `5` | V-tegn (fredstegn) |
| `6` | Rocktegn |

[Håndgestusser](/avatars/hand-gestures/) beskriver, hvordan de enkelte inputenheder danner disse værdier.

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
| `GetPosition() : Vector3` | Spillerens position i verdenskoordinater på kaldetidspunktet. |
| `GetRotation() : Quaternion` | Spillerens rotation i verdensrummet på kaldetidspunktet. |
| `GetForward(): Vector3` | Spillerens fremadvektor. |

### Synsposition og stemmeposition [#view-and-voice-points]

| Navn | Beskrivelse |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Synspositionen i verdenskoordinater. |
| `GetViewPointRotation() : Quaternion` | Rotationen ved synspositionen i verdensrummet. |
| `GetVoicePointPosition() : Vector3` | Stemmepositionen i verdenskoordinater. |
| `GetVoicePointRotation() : Quaternion` | Rotationen ved stemmepositionen i verdensrummet. |

### Tyngdekraft [#gravity]

| Navn | Beskrivelse |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vektoren for den tyngdekraft, der aktuelt påvirker spilleren. |
| `GetGravityDirection() : Vector3` | Retningen af den tyngdekraft, der påvirker spilleren. |

### Profilbillede [#profile-picture]

Da billedet først skal hentes, returnerer `RequestProfileImage` ingen værdi, men kalder den funktion, du angiver, når anmodningen er afsluttet. Eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture) viser hele forløbet.

| Navn | Beskrivelse |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Anmoder om spillerens profilbillede. Angiv `true` som andet argument for at modtage en `Texture`. Callbacken modtager som standard en `Texture2D`, så angiv argumentet, hvis teksturen skal bruges med `Material.SetTexture`. |
| `callback(texture, userId)` | Callbacken modtager teksturen og spillerens bruger-id. Hvis hentningen mislykkes, er teksturargumentet `nil`. |

### Navneskilt [#nameplate]

| Navn | Beskrivelse |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Navneskiltets placering over spilleren, angivet i verdenskoordinater. |

## Den lokale spiller [#local-player]

Medlemmerne nedenfor giver kun værdier for den lokale spiller. For andre spillere returnerer læsemetoderne `nil`, mens de øvrige metodekald er uden virkning.

### Adgang til metoder [#who-can-call-what]

Spillet foretager to ekstra adgangskontroller ud over dem, der følger af [kontekstreglerne](./context-and-permissions).

`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar` og `SetBodyControl*` kræver en lokal ejerkontekst. Spillet tillader derfor kald fra alle verdensscripts, fra scripts på den lokale spillers avatar (`IsWornByMe`) og fra scripts på props, som den lokale spiller har spawnet (`IsSpawnedByMe`). Kald fra andre scripts giver en adgangsfejl.

Alle scripts kan kalde bevægelsesmetoderne (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), men spillet udfører kun bevægelsen, hvis spillerens indstilling *move without user input* giver det pågældende script adgang. Verdensscripts og scripts på props, som verdenen har spawnet, har altid adgang. For de øvrige avatar- og propscripts afgør indstillingen, om kaldet har virkning. Som standard giver den adgang til scripts på avatarer, som den lokale spiller eller en ven bruger, og på props, som en af dem har spawnet. For avatarer og props virker `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` og de fleste overbelastninger af `TeleportPlayerTo` desuden kun, hvis verdenen tillader flyvning. Hvis et kald fra din avatar tilsyneladende ikke flytter spilleren, så kontrollér først bevægelsesindstillingen og verdenens flyvetilladelse.

### Egenskaber [#properties-1]

| Navn | Beskrivelse |
| --- | --- |
| `IsAuthenticated : bool` | Angiver, om spilleren er autentificeret. |
| `IsUsingVR : bool` | Angiver, om spilleren bruger VR. |
| `ImmersionDepth : float` | Angiver, hvor langt spilleren er nede i vandet, fra `0` (ikke nedsænket) til `1` (helt nedsænket). |
| `IsImmobilized : bool` | Angiver, om spillerens bevægelse er låst. |
| `IsFlying : bool` | Angiver, om spilleren flyver. |
| `IsFlyingWithNoClip : bool` | Angiver, om spilleren flyver med no-clip, dvs. uden kollisioner. |
| `IsFlightAllowed : bool` | Angiver, om den aktuelle verden tillader flyvning. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetHeadingOffset() : float` | Vinklen mellem spilleområdets fremadretning og spillerens aktuelle fremadretning. |
| `GetPlaySpaceScale() : float` | Avatarens højde i forhold til spillerens højde i virkeligheden. |
| `GetPlaySpaceOffset() : Vector3` | Forskydningen fra spilleområdets midtpunkt til spillerens position, angivet i lokale koordinater. |
| `GetControllerVelocity() : Vector3` | Spillercontrollerens aktuelle hastighedsvektor. |

### Bevægelse [#movement]

| Navn | Beskrivelse |
| --- | --- |
| `Respawn() : void` | Respawner spilleren, hvis scriptet kører i en lokal ejerkontekst. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Slår flyvning og no-clip til eller fra, hvis scriptet kører i en lokal ejerkontekst. |
| `SetImmobilized(bool isImmobilized) : void` | Låser eller frigiver spillerens bevægelse, hvis scriptet kører i en lokal ejerkontekst. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Påfører spilleren en kraft. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Slynger spilleren af sted med den angivne hastighed. |
| `ResetAllForces() : void` | Nulstiller alle de kræfter, der virker på spilleren. |
| `PauseGroundConstraint() : void` | Ophæver bindingen til underlaget i 0,1 s, så spilleren kan slippe fri af det. |
| `SetControllerVelocity(Vector3 velocity) : void` | Sætter spillercontrollerens hastighedsvektor. |
| `SetPosition(Vector3 worldPosition) : void` | Flytter spilleren uden interpolation, opdatering af kontakten med underlaget eller bevarelse af hastigheden. Brug [teleportering](#teleportation), hvis du vil styre de enkelte valg. |
| `SetRotation(Quaternion worldRotation) : void` | Ændrer spillerens rotation med samme begrænsninger som ved ændring af positionen. |

### Teleportering [#teleportation]

| Navn | Beskrivelse |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterer spilleren til den angivne position og ændrer rotationen, hvis der også er angivet en rotationsforskel. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til den angivne position med en rotation angivet i Euler-vinkler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til den angivne position og rotation. Denne overbelastning springer kontrollen af verdenens flyvetilladelse over. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en transforms position og orientering. |

### Avatarskift [#avatar-management]

| Navn | Beskrivelse |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Indlæser en avatar for den lokale spiller og kræver lokal ejerkontekst. Metoden returnerer `false` i den fælles ventetid på 3 sekunder mellem avatarskift. |

### IK-styring [#ik-control]

#### Egenskaber [#properties-2]

| Navn | Beskrivelse |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Den lokale akse fra håndleddet mod håndfladen i venstre håndknogle. |
| `IKLeftPalmToThumbAxis : Vector3` | Den lokale akse fra håndfladen mod tommelfingeren i venstre håndknogle. |
| `IKRightWristToPalmAxis : Vector3` | Den lokale akse fra håndleddet mod håndfladen i højre håndknogle. |
| `IKRightPalmToThumbAxis : Vector3` | Den lokale akse fra håndfladen mod tommelfingeren i højre håndknogle. |

#### Metoder [#methods-1]

Vægtene ligger alle mellem `0.0` og `1.0`, og metoderne kræver alle lokal ejerkontekst.

| Navn | Beskrivelse |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Sætter kropssystemets vægt for hovedet. |
| `SetBodyControlPelvisWeight(float value) : void` | Sætter kropssystemets vægt for bækkenet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Sætter kropssystemets vægt for venstre arm. |
| `SetBodyControlRightArmWeight(float value) : void` | Sætter kropssystemets vægt for højre arm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Sætter kropssystemets vægt for venstre ben. |
| `SetBodyControlRightLegWeight(float value) : void` | Sætter kropssystemets vægt for højre ben. |
| `SetBodyControlLocomotionWeight(float value) : void` | Sætter kropssystemets vægt for bevægelse. |
