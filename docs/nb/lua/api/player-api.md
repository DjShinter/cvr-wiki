---
title: "PlayerAPI"
description: "Den globale verdien PlayerAPI og Player-objektet gir deg spillerlister, kjerneparametere og posisjoner, og lar deg styre bevegelse, teleportering og IK for den lokale spilleren."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "29735b42b2a8"
---

Med `PlayerAPI` kan du hente spillerne i instansen som [Player-objekter](#player). For hver spiller kan du lese identitet, kjerneparametere og posisjoner. For den lokale spilleren kan du også styre bevegelse, teleportering, flyging, avatarbytte og IK-vekter. Det meste av dette avhenger av hvem som eier skriptet og av spillerens egne bevegelsesinnstillinger. Se [spillerhendelser](./events#player-events) for tilbakekall når spillere blir med eller forlater instansen.

## Statiske funksjoner [#static-functions]

| Navn | Beskrivelse |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spilleren med det angitte brukernavnet, eller `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spilleren med den angitte bruker-ID-en, eller `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Spilleren nærmest `position`, enten det er den lokale spilleren eller en annen spiller. |
| `IsFriendsWith(string userId) : bool` | Om den lokale spilleren er venn med den angitte brukeren. |

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalPlayer : Player` | Den lokale spilleren. |
| `AllPlayers : List<Player>` | Alle spillere, inkludert den lokale spilleren. |
| `RemotePlayers : List<Player>` | Alle andre spillere. |
| `PlayerCount : int` | Antall spillere, inkludert den lokale spilleren. |

## Player

Et `Player`-objekt kan vise til den lokale spilleren eller en annen spiller. Medlemmene i denne delen virker for begge. Hvis du har tatt vare på et spillerobjekt, sjekk `IsValid(player)` før du bruker det. Objektet blir ugyldig når spilleren forlater instansen.

### Egenskaper

| Navn | Beskrivelse |
| --- | --- |
| `IsLocal : bool` | Om dette er den lokale spilleren. |
| `IsRemote : bool` | Om dette er en annen spiller. |
| `Username : string` | Spillerens brukernavn. |
| `UserID : string` | Spillerens bruker-ID. Bruk denne verdien for å identifisere spilleren uavhengig av brukernavnet. |
| `Avatar : Avatar` | Spillerens [Avatar-objekt](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Rekvisittene spilleren har satt ut. Se [Spawnable](./spawnable-api#spawnable). |
| `Core` | Spillerens [kjerneparametere](#core-parameters). |
| `IsNameplateActive : bool` | Om navneskiltet vises for denne spilleren, ifølge innstillingen for eget eller andres navneskilt. |

### Kjerneparametere [#core-parameters]

`Player.Core` gir deg skrivebeskyttet tilgang til avatarens kjerneparametere. Spillet setter verdiene for å animere avataren, så de kan avvike fra spillerens rå inndata. Se [Animator-parametere](/avatars/animator-parameters/) for hvordan spillet beregner hver verdi.

| Navn | Beskrivelse |
| --- | --- |
| `Core.MovementX : float` | Bevegelsesverdi sideveis, fra `-1.0` til `1.0`. |
| `Core.MovementY : float` | Bevegelsesverdi langs spillerens retning forover, fra `-1.0` til `1.0`. |
| `Core.GestureLeft : float` | Håndbevegelse for venstre hånd, fra `-1.0` til `6.0`. Fra `0.0` til `1.0` angir verdien vekten for analog knyttneve. Se [verdier for håndbevegelser](#gesture-values). |
| `Core.GestureLeftIdx : float` | Venstre håndbevegelse rundet av til nærmeste heltall. |
| `Core.GestureRight : float` | Håndbevegelse for høyre hånd, med samme verdiområde. |
| `Core.GestureRightIdx : float` | Høyre håndbevegelse rundet av til nærmeste heltall. |
| `Core.Crouching : bool` | Spilleren sitter på huk. |
| `Core.Prone : bool` | Spilleren ligger på magen. |
| `Core.Flying : bool` | Spilleren flyr eller bruker styring for vektløshet. |
| `Core.Sitting : bool` | Spilleren sitter. |
| `Core.Swimming : bool` | Spilleren svømmer. |
| `Core.Grounded : bool` | Spilleren har bakkekontakt. Verdien er også sann når spilleren svømmer, sitter eller har satt spillet på pause. |
| `Core.AFK : bool` | Spilleren er borte. Enten har spilleren tatt av VR-hodesettet med AFK-registrering på, eller så er AFK slått på manuelt. |
| `Core.Toggle : int` | Gjeldende tilstandsvalg, fra `0` til `7`. |
| `Core.Emote : int` | Emoten som skal spilles av, fra `0` (ingen) til `8`. Hos den lokale spilleren går verdien tilbake til `0` innen 0,1 sekunder etter at den er satt. |
| `Core.CancelEmote : bool` | Sann mens en emote skal avbrytes, for eksempel når spilleren beveger seg. |
| `Core.VisemeIdx : int` | Gjeldende visemindeks, fra `0` til `14`. Se [visemverdier](#viseme-values). |
| `Core.VisemeLoudness : float` | Lydstyrken til visemet, fra `0.0` til `1.0`. |
| `Core.DistanceTo : float` | Avstanden til den lokale spilleren i meter. Alltid `0.0` for den lokale spilleren. |

:::note[Coming in public-nightly]
Fra og med bygg 27075534 (2026-12-02) følger `Core.GestureLeftIdx` og `Core.GestureRightIdx` de avrundede verdiene for håndbevegelsene, også når avatarens Animator-kontroller mangler parametere med disse navnene. Før ble hver verdi bare oppdatert hvis den tilsvarende parameteren fantes. For andre spillere er `Core.CancelEmote` som regel bare `true` mens en emote spilles av og spilleren beveger seg, ellers er verdien `false`. Spillet kan likevel sette den til `true` frem til neste ordinære oppdatering, for eksempel når avataren vises igjen eller i forbindelse med en dødsanimasjon i kamp.
:::

#### Verdier for håndbevegelser [#gesture-values]

Verdiene samsvarer med CCK-enumen `ABI.CCK.Scripts.CVRCommon.GestureIndex` i `Assembly-CSharp.dll`.

| Verdi | Håndbevegelse |
| --- | --- |
| `-1` | Åpen hånd |
| `0` | Nøytral |
| `0` til `1` | Analog knyttneve (`1` er helt lukket hånd) |
| `2` | Tommel opp |
| `3` | Pistoltegn |
| `4` | Pekefinger |
| `5` | V-tegn (fredstegn) |
| `6` | Rock and roll |

Se [håndbevegelser](/avatars/hand-gestures/) for hvordan du får frem disse verdiene med ulike inndataenheter.

#### Visemverdier [#viseme-values]

| Indeks | Visem | Indeks | Visem | Indeks | Visem |
| --- | --- | --- | --- | --- | --- |
| `0` | sil | `5` | kk | `10` | aa |
| `1` | PP | `6` | CH | `11` | E |
| `2` | FF | `7` | SS | `12` | I |
| `3` | TH | `8` | nn | `13` | O |
| `4` | DD | `9` | RR | `14` | U |

### Posisjon og orientering

| Navn | Beskrivelse |
|------------------------------|------------------------------------------------|
| `GetPosition() : Vector3` | Spillerens gjeldende posisjon i verdenskoordinater. |
| `GetRotation() : Quaternion` | Spillerens gjeldende rotasjon i verdenskoordinater. |
| `GetForward(): Vector3` | Vektoren som peker forover fra spilleren. |

### Synspunkt og stemmepunkt

| Navn | Beskrivelse |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Synspunktets posisjon i verdenen. |
| `GetViewPointRotation() : Quaternion` | Synspunktets rotasjon i verdenen. |
| `GetVoicePointPosition() : Vector3` | Stemmepunktets posisjon i verdenen. |
| `GetVoicePointRotation() : Quaternion` | Rotasjonen til stemmepunktet i verdenen. |

### Tyngdekraft

| Navn | Beskrivelse |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vektoren for tyngdekraften som virker på spilleren nå. |
| `GetGravityDirection() : Vector3` | Retningen til tyngdekraften som virker på spilleren. |

### Profilbilde [#profile-picture]

Bildet må først lastes ned. `RequestProfileImage` har ingen returverdi og kaller funksjonen din når forespørselen er ferdig. [Eksemplet med spillerprofil og avatarbilde](../examples/player-profile-picture) viser hvordan du bruker metoden.

| Navn | Beskrivelse |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Ber om spillerens profilbilde. Send inn `true` som andre argument for å få en `Texture` i stedet for en `Texture2D`. Det trenger du for `Material.SetTexture`. |
| `callback(texture, userId)` | Kalles med teksturen (eller `nil` hvis nedlastingen mislyktes) og spillerens bruker-ID. |

### Navneskilt

| Navn | Beskrivelse |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posisjonen i verdenskoordinater der navneskiltet vises over spilleren. |

## Lokal spiller [#local-player]

Medlemmene nedenfor gir bare verdier for den lokale spilleren. For andre spillere returnerer lesemetodene `nil`, og de øvrige metodene gjør ingenting.

### Hvem kan kalle hva [#who-can-call-what]

To tilgangskontroller gjelder i tillegg til [kontekstreglene](./context-and-permissions).

Metodene som er forbeholdt eieren (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`), krever at skriptets eierkontekst er lokal. Det gjelder alle verdensskript, avatarskript på avataren den lokale spilleren har på seg (`IsWornByMe`), og rekvisittskript på rekvisitter den lokale spilleren har satt ut (`IsSpawnedByMe`). Andre skript får en tilgangsfeil.

Alle skript kan kalle bevegelsesmetodene (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`). Spillet utfører bare bevegelsen hvis spillerens innstilling for *bevegelse uten inndata fra spilleren* tillater at skriptet gjør det. Verdensskript og rekvisitter som verdenen har satt ut, er alltid tillatt. For avatar- og rekvisittskript avgjør innstillingen. Som standard tillater den innhold som den lokale spilleren eller en venn har på seg eller har satt ut. I tillegg virker `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` og de fleste overlastingene av `TeleportPlayerTo` bare fra avatarer og rekvisitter når verdenen tillater flyging. Hvis spilleren står stille etter et bevegelseskall fra avataren din, sjekk begge innstillingene først.

### Egenskaper

| Navn | Beskrivelse |
| --- | --- |
| `IsAuthenticated : bool` | Om spilleren er autentisert. |
| `IsUsingVR : bool` | Om spilleren bruker VR. |
| `ImmersionDepth : float` | Hvor dypt spilleren er nedsenket i vann, fra `0` (over vann) til `1` (helt nedsenket). |
| `IsImmobilized : bool` | Om spilleren er hindret fra å bevege seg. |
| `IsFlying : bool` | Om spilleren flyr. |
| `IsFlyingWithNoClip : bool` | Om spilleren flyr med kollisjoner slått av. |
| `IsFlightAllowed : bool` | Om den gjeldende verdenen tillater flyging. |

### Metoder

| Navn | Beskrivelse |
| --- | --- |
| `GetHeadingOffset() : float` | Vinkelen mellom foroverretningen til spilleområdet og retningen spilleren vender nå. |
| `GetPlaySpaceScale() : float` | Forholdet mellom avatarens høyde og spillerens virkelige høyde. |
| `GetPlaySpaceOffset() : Vector3` | Forskyvningen fra midten av spilleområdet til spillerens posisjon, i lokale koordinater. |
| `GetControllerVelocity() : Vector3` | Gjeldende hastighet for spillerkontrolleren. |

### Bevegelse

| Navn | Beskrivelse |
| --- | --- |
| `Respawn() : void` | Gjenoppliver spilleren. Bare for eieren. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Slår flyging av eller på og styrer om spilleren kan fly gjennom objekter. Bare for eieren. |
| `SetImmobilized(bool isImmobilized) : void` | Hindrer spilleren i å bevege seg eller lar spilleren bevege seg igjen. Bare for eieren. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Påfører spilleren en kraft. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Skyter spilleren av gårde med den angitte hastigheten. |
| `ResetAllForces() : void` | Fjerner alle krefter som virker på spilleren. |
| `PauseGroundConstraint() : void` | Opphever bakkebindingen i 0,1 sekunder slik at spilleren kan lette fra bakken. |
| `SetControllerVelocity(Vector3 velocity) : void` | Setter hastigheten til spillerkontrolleren. |
| `SetPosition(Vector3 worldPosition) : void` | Flytter spilleren uten interpolering, uten å oppdatere bakkekontakten og uten å bevare hastigheten. Bruk [teleportering](#teleportation) hvis du trenger mer kontroll. |
| `SetRotation(Quaternion worldRotation) : void` | Roterer spilleren på samme måte. |

### Teleportering [#teleportation]

| Navn | Beskrivelse |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterer spilleren til en posisjon og kan også legge til en rotasjonsforskjell. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en posisjon med rotasjon angitt som Euler-vinkler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til en posisjon med den angitte rotasjonen. Denne overlastingen hopper over kontrollen av om verdenen tillater flyging. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer spilleren til posisjonen og orienteringen til den angitte Transform-komponenten. |

### Avatarbytte

| Navn | Beskrivelse |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Laster inn en avatar for den lokale spilleren. Returnerer `false` mens den felles ventetiden på 3 sekunder mellom avatarbytter pågår. Bare for eieren. |

### IK-styring [#ik-control]

#### Egenskaper

| Navn | Beskrivelse |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokal akse for beinet i venstre hånd, fra håndleddet mot håndflaten. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokal akse for beinet i venstre hånd, fra håndflaten mot tommelen. |
| `IKRightWristToPalmAxis : Vector3` | Tilsvarende akse for høyre hånd. |
| `IKRightPalmToThumbAxis : Vector3` | Tilsvarende akse for høyre hånd. |

#### Metoder

Alle vektene går fra `0.0` til `1.0`. Metodene kan bare kalles av eieren.

| Navn | Beskrivelse |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Vekten for hodet i kroppssystemet. |
| `SetBodyControlPelvisWeight(float value) : void` | Vekten for bekkenet i kroppssystemet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Vekten for venstre arm i kroppssystemet. |
| `SetBodyControlRightArmWeight(float value) : void` | Vekten for høyre arm i kroppssystemet. |
| `SetBodyControlLeftLegWeight(float value) : void` | Vekten for venstre bein i kroppssystemet. |
| `SetBodyControlRightLegWeight(float value) : void` | Vekten for høyre bein i kroppssystemet. |
| `SetBodyControlLocomotionWeight(float value) : void` | Vekten for forflytning i kroppssystemet. |
