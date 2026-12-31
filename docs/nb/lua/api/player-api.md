---
title: "PlayerAPI"
description: "Den globale verdien PlayerAPI og Player-objektet gir tilgang til spillerlister, kjerneparametere, posisjoner og styring av bevegelse, teleportering og IK for den lokale spilleren."
tags: [lua, api, player]
source: "ABI_RC.API.Player (Assembly-CSharp.dll)"
sourceHash: "f0df5179cb61"
---

`PlayerAPI` gir deg en liste over spillerne i instansen som [Player-objekter](#player). For hver spiller kan du lese identitet, kjerneparametere i Animator og posisjoner. For den lokale spilleren kan du også styre bevegelse, teleportering, flyging, avatarbytte og IK-vekter. Noen av disse funksjonene er forbeholdt innholdets eier, og bevegelse avhenger i tillegg av spillerens egne innstillinger. Hver klient kan bare flytte sin egen lokale spiller, så et skript kan ikke dytte andre spillere rundt. Se [spillerhendelser](./events#player-events) for callbackene som kjøres når spillere kommer inn i eller forlater instansen.

## Statiske funksjoner [#static-functions]

| Navn | Beskrivelse |
| --- | --- |
| `FindPlayerByUsername(string username) : Player` | Spilleren med nøyaktig dette brukernavnet (skiller mellom store og små bokstaver), eller `nil`. |
| `FindPlayerByUserId(string userId) : Player` | Spilleren med denne bruker-ID-en, eller `nil`. |
| `GetClosestPlayer(Vector3 position) : Player` | Spilleren (lokal eller på en annen klient) som er nærmest `position`, eller `nil` hvis ingen er innenfor omtrent 3 km. |
| `IsFriendsWith(string userId) : bool` | Om den lokale spilleren er venn med brukeren. Også `true` for den lokale spillerens egen bruker-ID. |

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalPlayer : Player` | Den lokale spilleren. |
| `AllPlayers : List<Player>` | Alle spillerne, medregnet den lokale spilleren. |
| `RemotePlayers : List<Player>` | Alle spillerne på andre klienter. |
| `PlayerCount : int` | Antall spillere, medregnet den lokale spilleren. |

## Player [#player]

Et `Player`-objekt representerer enten den lokale spilleren eller en spiller på en annen klient. Medlemmene i denne delen fungerer for begge. Hvis du tok vare på et spillerobjekt tidligere, sjekk `IsValid(player)` før du bruker det, siden objektet blir ugyldig når spilleren forlater instansen.

### Egenskaper [#properties]

| Navn | Beskrivelse |
| --- | --- |
| `IsLocal : bool` | Om dette er den lokale spilleren. |
| `IsRemote : bool` | Om dette er en spiller på en annen klient. |
| `Username : string` | Spillerens brukernavn. |
| `UserID : string` | Spillerens bruker-ID. Identifiser spillere med denne verdien, uavhengig av brukernavnet. |
| `Avatar : Avatar` | Spillerens [Avatar-objekt](./avatar-api#avatar). |
| `Spawnables : List<Spawnable>` | Propper spilleren har satt ut (se [Spawnable](./spawnable-api#spawnable)). |
| `Core` | Spillerens [kjerneparametere](#core-parameters). |
| `IsNameplateActive : bool` | Om spillet viser navneskilt for denne spilleren (innstillingen for egne eller andres navneskilt). |

### Kjerneparametere [#core-parameters]

`Player.Core` gir skrivebeskyttet tilgang til avatarens kjerneparametere i Animator. Spillet styrer verdiene for å animere avataren, så de kan avvike fra spillerens rå inndata. [Animator-parametere](/avatars/animator-parameters/) forklarer hvordan spillet beregner hver verdi.

| Navn | Beskrivelse |
| --- | --- |
| `Core.MovementX : float` | Verdi for bevegelse sideveis, fra `-1.0` til `1.0`. |
| `Core.MovementY : float` | Verdi for bevegelse langs spillerens foroverakse, fra `-1.0` til `1.0`. |
| `Core.GestureLeft : float` | Håndbevegelse for venstre hånd, fra `-1.0` til `6.0`. Fra `0.0` til `1.0` angis graden av lukking av hånden analogt. Se [verdier for håndbevegelser](#gesture-values). |
| `Core.GestureLeftIdx : float` | Håndbevegelsen for venstre hånd, avrundet til nærmeste heltall. |
| `Core.GestureRight : float` | Håndbevegelse for høyre hånd, med samme verdiområde. |
| `Core.GestureRightIdx : float` | Håndbevegelsen for høyre hånd, avrundet til nærmeste heltall. |
| `Core.Crouching : bool` | Spilleren sitter på huk. |
| `Core.Prone : bool` | Spilleren ligger på magen. |
| `Core.Flying : bool` | Spilleren flyr (eller bruker styring uten tyngdekraft). |
| `Core.Sitting : bool` | Spilleren sitter. |
| `Core.Swimming : bool` | Spilleren svømmer. |
| `Core.Grounded : bool` | Spilleren har bakkekontakt (også sann når spilleren svømmer, sitter eller har satt spillet på pause). |
| `Core.AFK : bool` | Spilleren er borte (VR-hodesettet er tatt av mens AFK-registrering er på, eller AFK er slått på manuelt). |
| `Core.Toggle : int` | Valgt tilstand, fra `0` til `7`. |
| `Core.Emote : int` | Emoten som skal spilles av, fra `0` (ingen) til `8`. For den lokale spilleren går verdien tilbake til `0` innen 0,1 s etter at den er satt. |
| `Core.CancelEmote : bool` | Sann når en emote skal avbrytes, for eksempel når spilleren beveger seg. |
| `Core.VisemeIdx : int` | Indeksen for gjeldende visem, fra `0` til `14`. Se [visemverdier](#viseme-values). |
| `Core.VisemeLoudness : float` | Visemets lydstyrke, fra `0.0` til `1.0`. |
| `Core.DistanceTo : float` | Avstanden til den lokale spilleren i meter. Alltid `0.0` for den lokale spilleren. |

`Core.GestureLeftIdx` og `Core.GestureRightIdx` følger den avrundede verdien for håndbevegelsene selv om avatarens Animator-kontroller mangler parametere med disse navnene. For andre spillere er `Core.CancelEmote` vanligvis `true` bare når en emote spilles av samtidig som spilleren beveger seg, og ellers `false`. Spillet kan likevel tvinge verdien til `true` frem til neste ordinære oppdatering når avataren vises igjen eller i forbindelse med en dødsanimasjon i kamp. Før 2026.4.0 ble de to `Idx`-verdiene bare oppdatert hvis kontrolleren deklarerte dem.

#### Verdier for håndbevegelser [#gesture-values]

Verdiene samsvarer med enumen `ABI.CCK.Scripts.CVRCommon.GestureIndex` fra CCK i `Assembly-CSharp.dll`.

| Verdi | Håndbevegelse |
| --- | --- |
| `-1` | Åpen hånd |
| `0` | Nøytral |
| `0` til `1` | Knyttneve (analog vekt, `1` er helt lukket hånd) |
| `2` | Tommel opp |
| `3` | Fingerpistol |
| `4` | Pekefinger |
| `5` | V-tegn (fredstegn) |
| `6` | Rock and roll |

[Håndbevegelser](/avatars/hand-gestures/) beskriver hvordan de ulike inndataenhetene gir disse verdiene.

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
| `GetPosition() : Vector3` | Spillerens nåværende posisjon i verdenskoordinater. |
| `GetRotation() : Quaternion` | Spillerens nåværende rotasjon i verdenskoordinater. |
| `GetForward(): Vector3` | Retningsvektoren som peker forover fra spilleren. |

### Synspunkt og stemmepunkt [#view-and-voice-points]

| Navn | Beskrivelse |
|----------------------------------------|-------------------------------------------|
| `GetViewPointPosition() : Vector3` | Synspunktets posisjon i verdenen. |
| `GetViewPointRotation() : Quaternion` | Synspunktets rotasjon i verdenen. |
| `GetVoicePointPosition() : Vector3` | Stemmepunktets posisjon i verdenen. |
| `GetVoicePointRotation() : Quaternion` | Stemmepunktets rotasjon i verdenen. |

Når en annen spiller vises på klienten din som en Lookalike eller en erstatningsmodell, leser disse fire metodene syns- og stemmepunktet til modellen som vises, slik at de følger hodet på den.

### Tyngdekraft [#gravity]

| Navn | Beskrivelse |
|-----------------------------------|------------------------------------------------|
| `GetGravity() : Vector3` | Vektoren for tyngdekraften som virker på spilleren nå. |
| `GetGravityDirection() : Vector3` | Retningen på tyngdekraften som virker på spilleren. |

### Profilbilde [#profile-picture]

Bildet må lastes ned først. Derfor har `RequestProfileImage` ingen returverdi, men kaller funksjonen du oppgir når forespørselen er ferdig. [Eksemplet med profil- og avatarbilder](../examples/player-profile-picture) viser hele fremgangsmåten.

| Navn | Beskrivelse |
| --- | --- |
| `RequestProfileImage(function callback, bool castToTexture = false) : void` | Ber om spillerens profilbilde. Angi `true` som andre argument for å få en `Texture` i stedet for en `Texture2D` (kreves av `Material.SetTexture`). |
| `callback(texture, userId)` | Kalles med teksturen (eller `nil` hvis nedlastingen mislyktes) og spillerens bruker-ID. |

### Navneskilt [#nameplate]

| Navn | Beskrivelse |
| --- | --- |
| `GetNameplatePosition() : Vector3` | Posisjonen i verdenskoordinater der navneskiltet står over spilleren. |

## Lokal spiller [#local-player]

Medlemmene nedenfor gir bare verdier for den lokale spilleren. For spillere på andre klienter returnerer lesemetodene `nil`, og de øvrige metodene har ingen virkning.

### Tilgang til metoder [#who-can-call-what]

To kontroller kommer i tillegg til [kontekstreglene](./context-and-permissions).

Metodene som er forbeholdt eieren (`Respawn`, `SetFlight`, `SetImmobilized`, `SwitchAvatar`, `SetBodyControl*`) virker bare når den lokale spilleren eier innholdet skriptet tilhører. Det gjelder alle verdensskript, avatarskript på klienten til spilleren som bruker avataren (`IsWornByMe`), og propskript på klienten til spilleren som satte ut proppen (`IsSpawnedByMe`). I andre sammenhenger gir kallet feilen `Access to method Respawn denied in a OTHER owner context.` og stopper skriptet.

Alle skript kan kalle bevegelsesmetodene (`SetPosition`, `SetRotation`, `SetControllerVelocity`, `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint`, `TeleportPlayerTo`), men spillet lar dem bare få virkning hvis spillerens innstilling for *bevegelse uten inndata fra spilleren* tillater bevegelse fra innholdet skriptet tilhører. Verdensskript og propper verdenen har satt ut, er alltid tillatt. For avatar- og propskript avgjør innstillingen tilgangen. Som standard tillater den innhold som den lokale spilleren eller en venn bruker eller har satt ut. Dessuten virker `AddForce`, `LaunchCharacter`, `ResetAllForces`, `PauseGroundConstraint` og de fleste overlastede variantene av `TeleportPlayerTo` fra avatarer og propper bare når verdenen tillater flyging. Hvis et bevegelseskall fra avataren din ser ut til å være uten virkning, sjekk disse to innstillingene først.

### Egenskaper [#properties-1]

| Navn | Beskrivelse |
| --- | --- |
| `IsAuthenticated : bool` | Om spilleren er autentisert. |
| `IsUsingVR : bool` | Om spilleren er i VR. |
| `ImmersionDepth : float` | Hvor dypt spilleren er i vannet, fra `0` (ikke nedsenket) til `1` (helt nedsenket). |
| `IsImmobilized : bool` | Om spillerens bevegelse er sperret. |
| `IsFlying : bool` | Om spilleren flyr. |
| `IsFlyingWithNoClip : bool` | Om spilleren flyr uten kollisjoner. |
| `IsFlightAllowed : bool` | Om gjeldende verden tillater flyging. |

### Metoder [#methods]

| Navn | Beskrivelse |
| --- | --- |
| `GetHeadingOffset() : float` | Vinkelen mellom spilleområdets foroverretning og spillerens nåværende foroverretning. |
| `GetPlaySpaceScale() : float` | Forholdet mellom avatarens høyde og spillerens faktiske høyde. |
| `GetPlaySpaceOffset() : Vector3` | Lokal forskyvning fra midten av spilleområdet til spillerens posisjon. |
| `GetControllerVelocity() : Vector3` | Spillerkontrollerens gjeldende hastighet. |

### Bevegelse [#movement]

| Navn | Beskrivelse |
| --- | --- |
| `Respawn() : void` | Gjenoppliver spilleren. Bare for eieren. |
| `SetFlight(bool flightEnable, bool noClipEnabled) : void` | Slår flyging og flyging uten kollisjoner av eller på. Bare for eieren. |
| `SetImmobilized(bool isImmobilized) : void` | Sperrer eller frigir spillerens bevegelse. Bare for eieren. |
| `AddForce(Vector3 force, ForceMode forceMode = Force) : void` | Påfører spilleren en kraft. |
| `LaunchCharacter(Vector3 launchVelocity, bool overrideVerticalVelocity = false, bool overrideLateralVelocity = false) : void` | Skyter spilleren av gårde med en angitt hastighet. |
| `ResetAllForces() : void` | Fjerner alle krefter som virker på spilleren. |
| `PauseGroundConstraint() : void` | Opphever bakkebindingen i 0,1 s slik at spilleren kan forlate bakken. |
| `SetControllerVelocity(Vector3 velocity) : void` | Setter spillerkontrollerens hastighet. |
| `SetPosition(Vector3 worldPosition) : void` | Flytter spilleren uten interpolering, oppdatering av bakkekontakt eller bevaring av hastighet. Bruk [teleportering](#teleportation) for mer kontroll. |
| `SetRotation(Quaternion worldRotation) : void` | Roterer spilleren på samme måte. |

### Teleportering [#teleportation]

| Navn | Beskrivelse |
| --- | --- |
| `TeleportPlayerTo(Vector3 targetPos, bool interpolate, bool updateGround, bool preserveVelocity = false, Quaternion? rotationDifference = nil)` | Teleporterer til en posisjon, eventuelt med en rotasjonsforskjell. |
| `TeleportPlayerTo(Vector3 targetPos, Vector3 targetEulerRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer til en posisjon og rotasjon angitt med Euler-vinkler. |
| `TeleportPlayerTo(Vector3 targetPos, Quaternion targetRot, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer til en posisjon og rotasjon. Denne overlastede varianten hopper over kontrollen av om verdenen tillater flyging. |
| `TeleportPlayerTo(Transform targetTransform, bool interpolate, bool updateGround, bool preserveVelocity = false)` | Teleporterer til posisjonen og orienteringen til en Transform-komponent. |

### Avatarbytte [#avatar-management]

| Navn | Beskrivelse |
| --- | --- |
| `SwitchAvatar(string avatarId) : bool` | Laster inn en avatar for den lokale spilleren. Returnerer `false` mens den felles ventetiden på 3 sekunder mellom avatarbytter pågår. Bare for eieren. |

### IK-styring [#ik-control]

#### Egenskaper [#properties-2]

| Navn | Beskrivelse |
| --- | --- |
| `IKLeftWristToPalmAxis : Vector3` | Lokal akse i beinet for venstre hånd, fra håndleddet mot håndflaten. |
| `IKLeftPalmToThumbAxis : Vector3` | Lokal akse i beinet for venstre hånd, fra håndflaten mot tommelen. |
| `IKRightWristToPalmAxis : Vector3` | Tilsvarende for høyre hånd. |
| `IKRightPalmToThumbAxis : Vector3` | Tilsvarende for høyre hånd. |

#### Metoder [#methods-1]

Alle vektene ligger i området fra `0.0` til `1.0`, og metodene er forbeholdt eieren.

| Navn | Beskrivelse |
| --- | --- |
| `SetBodyControlHeadWeight(float value) : void` | Kroppssystemets vekt for hodet. |
| `SetBodyControlPelvisWeight(float value) : void` | Kroppssystemets vekt for bekkenet. |
| `SetBodyControlLeftArmWeight(float value) : void` | Kroppssystemets vekt for venstre arm. |
| `SetBodyControlRightArmWeight(float value) : void` | Kroppssystemets vekt for høyre arm. |
| `SetBodyControlLeftLegWeight(float value) : void` | Kroppssystemets vekt for venstre bein. |
| `SetBodyControlRightLegWeight(float value) : void` | Kroppssystemets vekt for høyre bein. |
| `SetBodyControlLocomotionWeight(float value) : void` | Kroppssystemets vekt for forflytning. |
