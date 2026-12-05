---
title: "PlayerAPI"
description: "Med den globale værdi PlayerAPI og objektet Player kan du finde spillere, læse deres kerneparametre og positioner samt styre den lokale spillers bevægelse, teleportering og IK."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

Med `PlayerAPI` kan du finde spillerne i instansen og få deres [Player](#player)-objekter. For hver spiller kan du læse identitet, kerneparametre og positioner. For den lokale spiller kan du også styre bevægelse, teleportering, flyvning, avatarskift og IK-vægte. De fleste af de funktioner afhænger af, hvem der ejer scriptet, og af spillerens egne bevægelsesindstillinger. Se [spillerhændelser](./events#player-events) for de tilbagekald, der kører, når spillere kommer ind i eller forlader instansen.

## Statiske funktioner [#static-functions]

| Navn | Beskrivelse |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spilleren med det angivne brugernavn, eller `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spilleren med det angivne bruger-id, eller `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Den spiller, der er tættest på `position`. Det kan være den lokale spiller eller en anden spiller. |
| `IsFriendsWith(string userId) : bool` | Om den lokale spiller er venner med den angivne bruger. |

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalPlayer : Player` | Den lokale spiller. |
| `AllPlayers : List<Player>` | Alle spillere, inklusive den lokale spiller. |
| `RemotePlayers : List<Player>` | Alle andre spillere end den lokale. |
| `PlayerCount : int` | Antal spillere, inklusive den lokale spiller. |

## Player

Et `Player`-objekt repræsenterer enten den lokale spiller eller en anden spiller. Medlemmerne i dette afsnit virker i begge tilfælde. Hvis du har gemt en spillerreference, så tjek den med `IsValid(player)`, før du bruger den. Referencen bliver ugyldig, når spilleren forlader instansen.

### Egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `IsLocal : bool` | Om det er den lokale spiller. |
| `IsRemote : bool` | Om det er en anden spiller end den lokale. |
| `Username : string` | Spillerens brugernavn. |
| `UserID : string` | Spillerens bruger-id. Brug id'et til at identificere spilleren. |
| `Avatar : Avatar` | Spillerens [avatar](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | De props, spilleren har spawnet (se [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Spillerens [kerneparametre](#core-parameters). |
| `IsNameplateActive : bool` | Om spillerens navneskilt vises, alt efter indstillingen for den lokale spillers eller andre spilleres navneskilte. |

### Kerneparametre [#core-parameters]

Med `Player.Core` kan du læse avatarens kerneparametre i Animator. Spillet sætter værdierne for at animere avataren, så de kan afvige fra spillerens rå input. Under [Animator-parametre](/avatars/animator-parameters/) kan du se, hvordan hver værdi beregnes.

| Navn | Beskrivelse |
| --- | --- |
| `Core.MovementX : float` | Værdi for sidebevægelse fra `-1.0` til `1.0`. |
| `Core.MovementY : float` | Værdi for bevægelse frem og tilbage fra `-1.0` til `1.0`. |
| `Core.GestureLeft : float` | Venstre hånds gestus fra `-1.0` til `6.0`. Fra `0.0` til `1.0` angiver værdien, hvor meget hånden er knyttet. Se [værdier for håndgestus](#gesture-values). |
| `Core.GestureLeftIdx : float` | Venstre hånds gestus afrundet til nærmeste heltal. |
| `Core.GestureRight : float` | Højre hånds gestus i samme interval. |
| `Core.GestureRightIdx : float` | Højre hånds gestus afrundet til nærmeste heltal. |
| `Core.Crouching : bool` | Spilleren sidder på hug. |
| `Core.Prone : bool` | Spilleren ligger ned. |
| `Core.Flying : bool` | Spilleren flyver eller bruger styring til vægtløshed. |
| `Core.Sitting : bool` | Spilleren sidder ned. |
| `Core.Swimming : bool` | Spilleren svømmer. |
| `Core.Grounded : bool` | Spilleren har kontakt med underlaget. Værdien er også sand, når spilleren svømmer, sidder ned eller har sat spillet på pause. |
| `Core.AFK : bool` | Spilleren er væk. Det registreres, når spilleren tager VR-headsettet af med AFK-registrering slået til, eller selv slår AFK til. |
| `Core.Toggle : int` | Den valgte skiftetilstand fra `0` til `7`. |
| `Core.Emote : int` | Den emote, der skal afspilles, fra `0` (ingen) til `8`. For den lokale spiller går værdien tilbage til `0` inden for 0,1 s. |
| `Core.CancelEmote : bool` | Sand, når en emote skal stoppe, f.eks. hvis spilleren bevæger sig. |
| `Core.VisemeIdx : int` | Det aktuelle visemindeks fra `0` til `14`. Se [visemværdier](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemets lydstyrke fra `0.0` til `1.0`. |
| `Core.DistanceTo : float` | Afstanden til den lokale spiller i meter. Altid `0.0` for den lokale spiller. |

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) følger `Core.GestureLeftIdx` og `Core.GestureRightIdx` den afrundede gestusværdi, selv hvis avatarens controller mangler parameteren med det pågældende navn. Før blev værdierne kun opdateret, når parametrene fandtes. For andre spillere er `Core.CancelEmote` normalt kun `true`, mens en emote afspilles og spilleren bevæger sig, og ellers `false`. Spillet kan dog gennemtvinge `true` indtil næste normale opdatering, når avataren bliver synlig igen eller omkring en dødsanimation i kamp.
:::

#### Værdier for håndgestus [#gesture-values]

Værdierne svarer til CCK's enumtype `ABI.CCK.Scripts.CVRCommon.GestureIndex` i `Assembly-CSharp.dll`.

| Værdi | Gestus |
| --- | --- |
| `-1` | Åben hånd |
| `0` | Neutral |
| `0` til `1` | Knyttet hånd (analog vægt, hvor `1` er en helt knyttet hånd) |
| `2` | Tommelfinger op |
| `3` | Fingerpistol |
| `4` | Pegende finger |
| `5` | V-tegn (fredstegn) |
| `6` | Rocktegn |

Under [Håndgestus](/avatars/hand-gestures/) kan du se, hvordan de forskellige inputenheder giver disse værdier.

#### Visemværdier [#viseme-values]

| Indeks | Visem | Indeks | Visem | Indeks | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Position og orientering

| Navn | Beskrivelse |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Spillerens aktuelle position i verdenskoordinater. |
| `GetRotation() : Quaternion` | Spillerens aktuelle rotation i verdensrummet. |
| `GetForward(): Vector3` | Retningsvektoren, der peger fremad for spilleren. |

### Synspunkt og stemmepunkt

| Navn | Beskrivelse |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Synspunktets position i verdenen. |
| `GetViewPointRotation() : Quaternion` | Synspunktets rotation i verdenen. |
| `GetVoicePointPosition() : Vector3` | Stemmepunktets position i verdenen. |
| `GetVoicePointRotation() : Quaternion` | Stemmepunktets rotation i verdenen. |

### Tyngdekraft

| Navn | Beskrivelse |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Den aktuelle tyngdekraftsvektor, der virker på spilleren. |
| `GetGravityDirection() : Vector3` | Retningen på den tyngdekraft, der virker på spilleren. |

### Profilbillede [#profile-picture]

Billedet skal først hentes, så `RequestProfileImage` returnerer ingen værdi. Metoden kalder din funktion, når anmodningen er færdig. Se, hvordan du gør, i eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture).

| Navn | Beskrivelse |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Anmoder om spillerens profilbillede. Angiv `true` som andet argument for at få en `Texture` i stedet for en `Texture2D`. Det skal du gøre for at bruge `Material.SetTexture`. |
| `callback(texture, userId)` | Kaldes med teksturen og spillerens bruger-id. Hvis billedet ikke kunne hentes, er teksturen `nil`. |

### Navneskilt

| Navn | Beskrivelse |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Positionen i verdenskoordinater, hvor navneskiltet sidder over spilleren. |

## Den lokale spiller [#local-player]

Medlemmerne nedenfor giver kun værdier for den lokale spiller. For andre spillere returnerer læsefunktionerne `nil`, og metodekaldene har ingen effekt.

### Hvem må kalde hvad? [#who-can-call-what]

Ud over [kontekstreglerne](./context-and-permissions) foretager spillet to adgangskontroller.

Metoderne `Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar` og `SetBodyControl*` kræver, at scriptet kører i en lokal ejerkontekst. Det gælder alle verdensscripts, scripts på en avatar, du selv har på (`IsWornByMe`), og scripts på en prop, du selv har spawnet (`IsSpawnedByMe`). Andre scripts får en adgangsfejl.

Alle scripts kan kalde bevægelsesmetoderne (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`). Spillet udfører kun bevægelsen, hvis spillerens indstilling *move without user input* tillader det indhold, scriptet kører på. Verdensscripts og props, som verdenen selv har spawnet, har altid adgang. For avatar- og propscripts afgør indstillingen det. Som standard kan du blive flyttet af indhold, som du eller en ven har på eller har spawnet. For avatarer og props virker `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` og de fleste overbelastninger af `TeleportPlayerTo` desuden kun, hvis verdenen tillader flyvning. Hvis et bevægelseskald fra din avatar tilsyneladende ikke gør noget, så tjek først de to indstillinger.

### Egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `IsAuthenticated : bool` | Om spillerens identitet er bekræftet. |
| `IsUsingVR : bool` | Om spilleren bruger VR. |
| `ImmersionDepth : float` | Hvor dybt spilleren er nedsænket i vand, fra `0` (over vandet) til `1` (helt nedsænket). |
| `IsImmobilized : bool` | Om spilleren er låst fast. |
| `IsFlying : bool` | Om spilleren flyver. |
| `IsFlyingWithNoClip : bool` | Om spilleren flyver med no-clip. |
| `IsFlightAllowed : bool` | Om den aktuelle verden tillader flyvning. |

### Metoder

| Navn | Beskrivelse |
| --- | --- |
| `GetHeadingOffset() : float` | Vinklen mellem spilleområdets fremadretning og den retning, spilleren vender i. |
| `GetPlaySpaceScale() : float` | Forholdet mellem avatarens højde og spillerens faktiske højde. |
| `GetPlaySpaceOffset() : Vector3` | Lokal forskydning fra spilleområdets midtpunkt til spillerens position. |
| `GetControllerVelocity() : Vector3` | Spillercontrollerens aktuelle hastighed. |

### Bevægelse

| Navn | Beskrivelse |
| --- | --- |
| `Respawn() : void` | Respawner spilleren. Kræver lokal ejerkontekst. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Slår flyvning og no-clip til eller fra. Kræver lokal ejerkontekst. |
| `SetImmobilized(bool isImmobilized) : void` | Låser spilleren fast eller frigør spilleren igen. Kræver lokal ejerkontekst. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Påfører spilleren en kraft. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Slynger spilleren af sted med den angivne hastighed. |
| `ResetAllForces() : void` | Nulstiller alle kræfter, der virker på spilleren. |
| `PauseGroundConstraint() : void` | Ophæver bindingen til underlaget i 0,1 s, så spilleren kan løfte sig fra det. |
| `SetControllerVelocity(Vector3 velocity) : void` | Sætter spillercontrollerens hastighed. |
| `SetPosition(Vector3 worldPosition) : void` | Flytter spilleren uden at interpolere, opdatere kontakten med underlaget eller bevare hastigheden. Brug [teleportering](#teleportation), hvis du har brug for mere kontrol. |
| `SetRotation(Quaternion worldRotation) : void` | Roterer spilleren på samme måde. |

### Teleportering [#teleportation]

| Navn | Beskrivelse |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterer spilleren til en position og kan samtidig anvende en rotationsforskel. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en position og angiver rotationen med Euler-vinkler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en position med den angivne rotation. Denne overbelastning springer kontrollen af, om verdenen tillader flyvning, over. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en transforms position og orientering. |

### Avatarskift

| Navn | Beskrivelse |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Indlæser en avatar for den lokale spiller. Returnerer `false` i den fælles ventetid på 3 sekunder mellem avatarskift. Kræver lokal ejerkontekst. |

### IK-styring [#ik-control]

#### Egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Den lokale akse i venstre håndknogle, der peger fra håndleddet mod håndfladen. |
| `IKLeftPalmToThumbAxis : Vector3` | Den lokale akse i venstre håndknogle, der peger fra håndfladen mod tommelfingeren. |
| `IKRightWristToPalmAxis : Vector3` | Den tilsvarende akse for højre hånd. |
| `IKRightPalmToThumbAxis : Vector3` | Den tilsvarende akse for højre hånd. |

#### Metoder

Alle vægte går fra `0.0` til `1.0`. Alle metoderne kræver lokal ejerkontekst.

| Navn | Beskrivelse |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Kropssystemets vægt for hovedet. |
| `SetBodyControlPelvisWeight(float value) : void` | Kropssystemets vægt for bækkenet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Kropssystemets vægt for venstre arm. |
| `SetBodyControlRightArmWeight(float value) : void` | Kropssystemets vægt for højre arm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Kropssystemets vægt for venstre ben. |
| `SetBodyControlRightLegWeight(float value) : void` | Kropssystemets vægt for højre ben. |
| `SetBodyControlLocomotionWeight(float value) : void` | Kropssystemets vægt for bevægelse. |
