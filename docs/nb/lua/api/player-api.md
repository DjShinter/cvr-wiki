---
title: "PlayerAPI"
description: "Spillerlister i den globale verdien PlayerAPI, kjerneparametere og posisjoner i Player-objektet og styring av bevegelse, teleportering og IK for den lokale spilleren."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

`PlayerAPI` gir tilgang til spillerne i instansen som [Player-objekter](#player), med identitet, kjerneparametere og posisjoner for hver spiller. For den lokale spilleren kan skript også styre bevegelse, teleportering, flyging, avatarbytte og IK-vekter. Tilgangen til de fleste av disse funksjonene avhenger av skriptets eierkontekst og spillerens bevegelsesinnstillinger. Se [spillerhendelser](./events#player-events) for callbackene som kjøres når spillere blir med i eller forlater instansen.

## Statiske funksjoner [#static-functions]

| Navn | Beskrivelse |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Finner spilleren med det oppgitte brukernavnet eller returnerer `nil` hvis ingen spiller har det. |
| `FindPlayerByUserId(string userId) : Player` | Finner spilleren med den oppgitte bruker-ID-en eller returnerer `nil` hvis ingen spiller har den. |
| `GetClosestPlayer(Vector3 position) : Player` | Spilleren som er nærmest `position`, medregnet den lokale spilleren. |
| `IsFriendsWith(string userId) : bool` | Om brukeren med den oppgitte ID-en er venn med den lokale spilleren. |

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalPlayer : Player` | Den lokale spilleren. |
| `AllPlayers : List<Player>` | Alle spillere, inkludert den lokale spilleren. |
| `RemotePlayers : List<Player>` | Alle andre spillere. |
| `PlayerCount : int` | Antall spillere, inkludert den lokale spilleren. |

## Player [#player]

Medlemmene i denne delen virker både når et `Player`-objekt representerer den lokale spilleren, og når det representerer en annen spiller. Sjekk `IsValid(player)` før du bruker et spillerobjekt du har tatt vare på, siden objektet blir ugyldig når spilleren forlater instansen.

### Egenskaper [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `IsLocal : bool` | Om objektet representerer den lokale spilleren. |
| `IsRemote : bool` | Om objektet representerer en spiller på en annen klient. |
| `Username : string` | Spillerens brukernavn. |
| `UserID : string` | Spillerens bruker-ID. Bruk denne verdien som identifikator, uavhengig av spillerens brukernavn. |
| `Avatar : Avatar` | Spillerens [Avatar-objekt](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Proppene spilleren har satt ut. Se [Spawnable](./spawnable-api#spawnable). |
| `Core` | Spillerens [kjerneparametere](#core-parameters). |
| `IsNameplateActive : bool` | Om spillet viser spillerens navneskilt, avhengig av innstillingen for eget eller andres navneskilt. |

### Kjerneparametere [#core-parameters]

`Player.Core` gir skript skrivebeskyttet tilgang til avatarens kjerneparametere. Siden spillet setter verdiene for å animere avataren, kan de avvike fra spillerens rå inndata. [Animator-parametere](/avatars/animator-parameters/) forklarer hvordan spillet kommer frem til hver verdi.

| Navn | Beskrivelse |
| --- | --- |
| `Core.MovementX : float` | Verdi for bevegelse sideveis, fra `-1.0` til `1.0`. |
| `Core.MovementY : float` | Verdi for bevegelse langs spillerens foroverakse, fra `-1.0` til `1.0`. |
| `Core.GestureLeft : float` | Bevegelsen til venstre hånd, fra `-1.0` til `6.0`. Intervallet fra `0.0` til `1.0` angir hvor mye hånden lukkes i en analog knyttneve. Se [verdier for håndbevegelser](#gesture-values). |
| `Core.GestureLeftIdx : float` | Verdien for venstre hånd, avrundet til nærmeste heltall. |
| `Core.GestureRight : float` | Bevegelsen til høyre hånd, med samme verdiområde som for venstre hånd. |
| `Core.GestureRightIdx : float` | Verdien for høyre hånd, avrundet til nærmeste heltall. |
| `Core.Crouching : bool` | Spilleren sitter på huk. |
| `Core.Prone : bool` | Spilleren ligger på magen. |
| `Core.Flying : bool` | Spilleren flyr eller bruker styring uten tyngdekraft. |
| `Core.Sitting : bool` | Spilleren sitter. |
| `Core.Swimming : bool` | Spilleren svømmer. |
| `Core.Grounded : bool` | Om spilleren har bakkekontakt. Verdien er også sann når spilleren svømmer, sitter eller har satt spillet på pause. |
| `Core.AFK : bool` | Om spilleren er borte, enten fordi VR-hodesettet er tatt av mens AFK-registrering er aktiv, eller fordi spilleren har slått på AFK manuelt. |
| `Core.Toggle : int` | Spillerens tilstandsvalg, fra `0` til `7`. |
| `Core.Emote : int` | Emoten som skal spilles av, fra `0` (ingen) til `8`. For den lokale spilleren går verdien tilbake til `0` innen 0,1 sekunder etter at den er satt. |
| `Core.CancelEmote : bool` | Sann så lenge en emote skal stoppes, for eksempel når spilleren beveger seg. |
| `Core.VisemeIdx : int` | Indeksen for visemet som er i bruk, fra `0` til `14`. Se [visemverdier](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemets lydstyrke, fra `0.0` til `1.0`. |
| `Core.DistanceTo : float` | Avstand til den lokale spilleren, målt i meter. For den lokale spilleren er verdien alltid `0.0`. |

:::note[Kommer i public-nightly]
Fra og med spillbuild 27075534 (2026-12-02) følger `Core.GestureLeftIdx` og `Core.GestureRightIdx` de avrundede verdiene for håndbevegelsene også når avatarens Animator-kontroller mangler parametere med disse navnene. Tidligere oppdaterte spillet bare en verdi hvis den tilsvarende parameteren fantes. For andre spillere er `Core.CancelEmote` vanligvis `true` bare mens en emote spilles av samtidig som spilleren beveger seg, og `false` ellers. Spillet kan likevel sette verdien til `true` frem til neste ordinære oppdatering. Det kan skje når avataren vises igjen eller i forbindelse med en dødsanimasjon i kamp.
:::

#### Verdier for håndbevegelser [#gesture-values]

Verdiene følger enumen `ABI.CCK.Scripts.CVRCommon.GestureIndex` fra CCK i `Assembly-CSharp.dll`.

| Verdi | Håndbevegelse |
| --- | --- |
| `-1` | Åpen hånd |
| `0` | Nøytral |
| `0` til `1` | Analog knyttneve (hånden er helt lukket ved `1`) |
| `2` | Tommel opp |
| `3` | Pistoltegn |
| `4` | Peking med pekefingeren |
| `5` | V-tegn (fredstegn) |
| `6` | Rock and roll |

[Håndbevegelser](/avatars/hand-gestures/) beskriver hvordan ulike inndataenheter gir disse verdiene.

#### Visemverdier [#viseme-values]

| Indeks | Visem | Indeks | Visem | Indeks | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posisjon og orientering [#position-and-orientation]

| Navn | Beskrivelse |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Verdenskoordinatene til spillerens nåværende posisjon. |
| `GetRotation() : Quaternion` | Spillerens nåværende rotasjon i verdenskoordinater. |
| `GetForward(): Vector3` | Retningsvektoren som peker forover fra spilleren. |

### Synspunkt og stemmepunkt [#view-and-voice-points]

| Navn | Beskrivelse |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Synspunktets posisjon i verdenskoordinater. |
| `GetViewPointRotation() : Quaternion` | Synspunktets rotasjon i verdenskoordinater. |
| `GetVoicePointPosition() : Vector3` | Stemmepunktets posisjon i verdenskoordinater. |
| `GetVoicePointRotation() : Quaternion` | Stemmepunktets rotasjon i verdenskoordinater. |

### Tyngdekraft [#gravity]

| Navn | Beskrivelse |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Gjeldende tyngdekraft på spilleren, uttrykt som en vektor. |
| `GetGravityDirection() : Vector3` | Retningen til tyngdekraften på spilleren. |

### Profilbilde [#profile-picture]

Bildet må først lastes ned, så `RequestProfileImage` har ingen returverdi. Når forespørselen er ferdig, kaller metoden funksjonen du oppga. [Eksemplet med profil- og avatarbilder](../examples/player-profile-picture) viser hele forløpet.

| Navn | Beskrivelse |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Ber om spillerens profilbilde. Med `true` som andre argument får callbacken en `Texture` i stedet for en `Texture2D`, slik `Material.SetTexture` krever. |
| `callback(texture, userId)` | Mottar teksturen (eller `nil` hvis nedlastingen mislykkes) og spillerens bruker-ID. |

### Navneskilt [#nameplate]

| Navn | Beskrivelse |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Verdenskoordinatene til navneskiltet over spilleren. |

## Lokal spiller [#local-player]

Medlemmene i denne delen gir bare verdier for den lokale spilleren. For spillere på andre klienter returnerer lesemetodene `nil`, og de øvrige metodene har ingen virkning.

### Tilgang til metoder [#who-can-call-what]

I tillegg til [kontekstreglene](./context-and-permissions) gjelder to tilgangskontroller.

Metodene som er forbeholdt eieren (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`), krever lokal eierkontekst. Alle verdensskript oppfyller kravet, og det gjør også skript på avataren den lokale spilleren bruker (`IsWornByMe`) og skript på propper spilleren har satt ut (`IsSpawnedByMe`). Kall fra andre skript gir en tilgangsfeil.

Alle skript kan kalle bevegelsesmetodene (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), men spillet lar bare kallet få virkning hvis spillerens innstilling for *bevegelse uten inndata fra spilleren* tillater at skriptet flytter spilleren. Spillet tillater alltid verdensskript og skript på propper som verdenen har satt ut. For andre propper og for avatarer avgjør innstillingen om skriptet får flytte spilleren. Standardinnstillingen tillater skript på avatarer som den lokale spilleren eller en venn bruker, og på propper de har satt ut. Fra avatarer og propper virker dessuten `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` og de fleste overlastede variantene av `TeleportPlayerTo` bare i verdener som tillater flyging. Hvis et bevegelseskall fra avataren din ser ut til å være uten virkning, sjekk disse to innstillingene først.

### Egenskaper [#properties-1]

| Navn | Beskrivelse |
| --- | --- |
| `IsAuthenticated : bool` | Om spilleren er autentisert. |
| `IsUsingVR : bool` | Om spilleren bruker VR. |
| `ImmersionDepth : float` | Hvor dypt spilleren er i vannet, fra `0` (ikke nedsenket) til `1` (helt nedsenket). |
| `IsImmobilized : bool` | Om spillerens bevegelse er sperret. |
| `IsFlying : bool` | Om spilleren flyr. |
| `IsFlyingWithNoClip : bool` | Om spilleren flyr uten kollisjoner. |
| `IsFlightAllowed : bool` | Om verdenen spilleren befinner seg i, tillater flyging. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetHeadingOffset() : float` | Vinkelen mellom spilleområdets foroverretning og retningen spilleren vender i. |
| `GetPlaySpaceScale() : float` | Avatarens høyde i forhold til spillerens høyde i virkeligheten. |
| `GetPlaySpaceOffset() : Vector3` | Forskyvningen fra midten av spilleområdet til spillerens posisjon, i lokale koordinater. |
| `GetControllerVelocity() : Vector3` | Spillerkontrollerens nåværende hastighet. |

### Bevegelse [#movement]

| Navn | Beskrivelse |
| --- | --- |
| `Respawn() : void` | Gjenoppliver spilleren. Bare for eieren. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Styrer om spilleren kan fly, og om flygingen skjer uten kollisjoner. Bare for eieren. |
| `SetImmobilized(bool isImmobilized) : void` | Sperrer eller frigir spillerens bevegelse. Bare for eieren. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Påfører spilleren en kraft. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Skyter spilleren av gårde med oppgitt hastighet. |
| `ResetAllForces() : void` | Nullstiller alle kreftene som virker på spilleren. |
| `PauseGroundConstraint() : void` | Opphever bakkebindingen i 0,1 sekunder slik at spilleren kan forlate bakken. |
| `SetControllerVelocity(Vector3 velocity) : void` | Setter spillerkontrollerens hastighet. |
| `SetPosition(Vector3 worldPosition) : void` | Flytter spilleren direkte, uten å interpolere, oppdatere bakkekontakten eller bevare hastigheten. Bruk [teleportering](#teleportation) hvis du trenger mer kontroll. |
| `SetRotation(Quaternion worldRotation) : void` | Endrer spillerens rotasjon med de samme begrensningene. |

### Teleportering [#teleportation]

| Navn | Beskrivelse |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterer spilleren til en posisjon, med en forskyvning av rotasjonen hvis den er oppgitt. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en posisjon og setter rotasjonen ut fra de angitte Euler-vinklene. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til angitt posisjon og rotasjon. Denne varianten sjekker ikke om verdenen tillater flyging. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til den angitte Transform-komponentens posisjon og orientering. |

### Avatarbytte [#avatar-management]

| Navn | Beskrivelse |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Laster inn en avatar for den lokale spilleren, men returnerer `false` så lenge den felles ventetiden på 3 sekunder mellom avatarbytter pågår. Bare for eieren. |

### IK-styring [#ik-control]

#### Egenskaper [#properties-2]

| Navn | Beskrivelse |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokal akse i beinet for venstre hånd, fra håndleddet mot håndflaten. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokal akse i beinet for venstre hånd, fra håndflaten mot tommelen. |
| `IKRightWristToPalmAxis : Vector3` | Tilsvarende akse fra håndleddet mot håndflaten for høyre hånd. |
| `IKRightPalmToThumbAxis : Vector3` | Tilsvarende akse fra håndflaten mot tommelen for høyre hånd. |

#### Metoder [#methods-1]

Bare eieren kan kalle disse metodene, og alle vektene ligger i området fra `0.0` til `1.0`.

| Navn | Beskrivelse |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Setter kroppssystemets vekt for hodet. |
| `SetBodyControlPelvisWeight(float value) : void` | Setter kroppssystemets vekt for bekkenet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Setter kroppssystemets vekt for venstre arm. |
| `SetBodyControlRightArmWeight(float value) : void` | Setter kroppssystemets vekt for høyre arm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Setter kroppssystemets vekt for venstre bein. |
| `SetBodyControlRightLegWeight(float value) : void` | Setter kroppssystemets vekt for høyre bein. |
| `SetBodyControlLocomotionWeight(float value) : void` | Setter kroppssystemets vekt for forflytning. |
