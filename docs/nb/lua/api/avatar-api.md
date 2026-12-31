---
title: "AvatarAPI"
description: "Den globale verdien AvatarAPI og Avatar-objektet, med ID, høyde, bein, Animator-parametere og avatarbilder."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

`AvatarAPI` gir tilgang til to avatarer. `AvatarAPI.LocalAvatar` viser til den lokale spillerens avatar, mens `AvatarAPI.CurrentAvatar` viser til avataren der skriptet kjører. Fra et [Avatar-objekt](#avatar) kan skriptet lese ID, høyde, humanoidbein og Animator-parametere, og be om avatarbildet. Callbackene ved innlasting og fjerning av avatarer er beskrevet under [Avatarhendelser](./events#avatar-events).

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokale spillerens avatar. |
| `CurrentAvatar : Avatar` | Avataren skriptet kjører på. Bare tilgjengelig i avatarskript. Hvis et prop- eller verdensskript leser egenskapen, oppstår feilen `Access to property CurrentAvatar (get) denied in a PROP object context.` (eller `WORLD`), og skriptet stopper. |

## Avatar [#avatar]

Et `Avatar`-objekt kan hentes fra `AvatarAPI` eller via `Player.Avatar` på et [Player-objekt](./player-api#player).

### Egenskaper [#properties]

| Egenskap | Beskrivelse |
| --- | --- |
| `AvatarID : string` | Avatarens ressurs-ID, eller en tom streng når ingen avatar er lastet inn. |
| `Wearer : Player` | [Spilleren](./player-api#player) som bruker avataren. |
| `IsLoaded : bool` | Angir om spillerens avatar er lastet inn på klienten din. Verdien er `false` under innlasting, mens du ser spillerens Lookalike eller reservefiguren fordi avataren er blokkert eller innlastingen mislyktes, og etter at spillet har fjernet en skjult avatar fra minnet (se [Avatarhendelser](./events#avatar-events)). |
| `IsHuman : bool` | Angir om avatarens Animator-komponent bruker en humanoidrigg. |

### Høyde [#height]

| Metode | Beskrivelse |
| --- | --- |
| `GetHeight() : float` | Returnerer avatarens høyde, eller høyden på synspunktet hvis ingen avatar er lastet inn. |
| `GetInitialHeight() : float` | Returnerer avatarens opprinnelige høyde, eller `1.6` hvis ingen avatar er lastet inn. |

### Bein [#bones]

| Metode | Beskrivelse |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Angir om avataren har det angitte humanoidbeinet. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Beinets posisjon i verdenskoordinater, eller `nil` hvis beinet mangler. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Beinets rotasjon i verdenskoordinater, eller `nil` hvis beinet mangler. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Begge verdiene, eller `nil` hvis beinet mangler. |

`HumanBodyBones` ligger i modulen `UnityEngine`, for eksempel `UnityEngine.HumanBodyBones.Head`.

### Animator-parametere [#animator-parameters]

| Metode | Beskrivelse |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Angir om parameteren finnes i avatarens Animator-komponent. |
| `GetParameterAsBool(string parameterName) : bool` | Parameterverdien som boolsk verdi, eller `nil` hvis parameteren ikke finnes. |
| `GetParameterAsInt(string parameterName) : int` | Parameterverdien som heltall, eller `nil` hvis parameteren ikke finnes. |
| `GetParameterAsFloat(string parameterName) : float` | Parameterverdien som flyttall, eller `nil` hvis parameteren ikke finnes. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Setter parameteren. Verdien konverteres til parameterens faktiske type. |

`SetParameter` følger de samme reglene som alle andre [parametersettere](/avatars/parameter-setters/). Spillet ignorerer derfor forsøk på å endre skrivebeskyttede [kjerneparametere](/avatars/animator-parameters/) som `MovementX` eller `GestureLeft` uten å gi noen feilmelding. På den lokale spillerens avatar fungerer endringen som en endring fra menyen. Synkroniserte parametere når de andre spillerne, og Advanced Avatar Settings i hurtigmenyen og hovedmenyen viser den nye verdien. På en annen spillers avatar endres verdien bare på din klient.

Når verdien du sender til `SetParameter` er lik verdien spillet sist skrev til en parameter av typen flyttall, heltall eller boolsk verdi, har kallet ingen virkning. Dette gjelder også dersom Animator-komponenten er endret direkte i mellomtiden (for eksempel med en `Animator`-setter i Lua). Triggerparametere er unntatt og utløses på nytt ved hvert kall. Unngå å kombinere de to skrivemåtene på samme parameter hvis en gjentatt verdi må få virkning. Se [Parametersettere](/avatars/parameter-setters/) for detaljer.

Alle skript kan kalle `SetParameter` uansett innholdstype og eier, så også verdensskript og propskript kan sette parametere på den lokale avataren. Når bryteren for kjøring er aktivert, kjører et avatarskript bare hos spilleren som bruker avataren. Dermed endrer `AvatarAPI.CurrentAvatar.SetParameter(...)` spillerens egen avatar, og de synkroniserte parameterne når de andre spillerne.

### Avatarbilde [#avatar-picture]

Spillet må først laste ned bildet, så `RequestImage` returnerer ingen verdi og kaller funksjonen din når forespørselen er ferdig behandlet. [Eksempelet med spillerprofil og avatarbilde](../examples/player-profile-picture) viser hvordan metoden brukes.

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber om avatarbildet. Send inn `true` for å motta en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, avatarId)` | Spillet kaller funksjonen med teksturen (eller `nil` hvis nedlastingen mislyktes) og avatarens ID. |
