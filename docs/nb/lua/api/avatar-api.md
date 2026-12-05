---
title: "AvatarAPI"
description: "Den globale verdien AvatarAPI og Avatar-objektet gir deg tilgang til identitet, høyde, bein, Animator-parametere og avatarbilder."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Med `AvatarAPI` får du tilgang til to avatarer. `AvatarAPI.LocalAvatar` er avataren til den lokale spilleren, og `AvatarAPI.CurrentAvatar` er avataren skriptet kjører på. Fra et [Avatar-objekt](#avatar) kan du lese ID, høyde, bein i Humanoid-riggen og Animator-parametere, og be om avatarbildet. Tilbakekallene ved lasting og fjerning er beskrevet under [Avatarhendelser](./events#avatar-events).

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalAvatar : Avatar` | Avataren til den lokale spilleren. |
| `CurrentAvatar : Avatar` | Avataren skriptet kjører på. Bare tilgjengelig i avatarskript. Andre skript får en tilgangsfeil. |

## Avatar

Du får et `Avatar`-objekt fra `AvatarAPI` eller fra `Player.Avatar` på et [Player-objekt](./player-api#player).

### Egenskaper

| Egenskap | Beskrivelse |
| --- | --- |
| `AvatarID : string` | Avatarens ressurs-ID. |
| `Wearer : Player` | [Spilleren](./player-api#player) som bruker avataren. |
| `IsLoaded : bool` | Om en avatar er lastet inn. |
| `IsHuman : bool` | Om avatarens Animator bruker en Humanoid-rigg. |

### Høyde

| Metode | Beskrivelse |
| --- | --- |
| `GetHeight() : float` | Avatarens høyde. Hvis ingen avatar er lastet inn, får du høyden på synspunktet. |
| `GetInitialHeight() : float` | Avatarens opprinnelige høyde. Hvis ingen avatar er lastet inn, får du `1.6`. |

### Bein

| Metode | Beskrivelse |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Om avataren har det angitte beinet i Humanoid-riggen. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Beinets posisjon i verdenskoordinater, eller `nil` hvis beinet mangler. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Beinets rotasjon i verdenskoordinater, eller `nil` hvis beinet mangler. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Begge verdiene, eller `nil` hvis beinet mangler. |

`HumanBodyBones` kommer fra modulen `UnityEngine`. Et eksempel er `UnityEngine.HumanBodyBones.Head`.

### Animator-parametere [#animator-parameters]

| Metode | Beskrivelse |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Om avatarens Animator har den angitte parameteren. |
| `GetParameterAsBool(string parameterName) : bool` | Parameteren som boolsk verdi, eller `nil` hvis den mangler. |
| `GetParameterAsInt(string parameterName) : int` | Parameteren som heltall, eller `nil` hvis den mangler. |
| `GetParameterAsFloat(string parameterName) : float` | Parameteren som flyttall, eller `nil` hvis den mangler. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Setter en parameter. Verdien konverteres til parameterens faktiske type. |

`SetParameter` følger samme regler som andre [parametersettere](/avatars/parameter-setters/). [Kjerneparametere](/avatars/animator-parameters/) som `MovementX` og `GestureLeft` er skrivebeskyttet, så forsøk på å endre dem ignoreres uten varsel. For den lokale spillerens avatar går kallet via `PlayerSetup.ChangeAnimatorParam`. Dermed får andre spillere de synkroniserte parameterverdiene, og AAS-menyen oppdateres. For andre spilleres avatarer endres verdien bare på din klient.

:::note[Kommer i public-nightly]
Fra og med bygg 27075534 (2026-12-02) hopper `SetParameter` over en parameter av typen flyttall, heltall eller boolsk verdi hvis verdien er lik den spillet sist skrev til parameteren. Det gjelder selv om Animator er endret direkte i mellomtiden, for eksempel med en `Animator`-setter i Lua. Triggerparametere utløses ved hvert kall. Bruk bare én av de to måtene å skrive til samme parameter på hvis du trenger at en gjentatt verdi skal tre i kraft. Se [Parametersettere](/avatars/parameter-setters/) for detaljer.
:::

Tilgangskontrollen tillater alle skripttyper uansett eier. Du kan derfor også sette parametere på den lokale avataren fra et verdens- eller rekvisittskript.

### Avatarbilde [#avatar-picture]

Bildet må først lastes ned. `RequestImage` har ingen returverdi og kaller funksjonen din når forespørselen er ferdig. [Eksemplet med spillerprofil og avatarbilde](../examples/player-profile-picture) viser hvordan du bruker metoden.

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber om avatarbildet. Send inn `true` for å få en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, avatarId)` | Kalles med teksturen (eller `nil` hvis nedlastingen mislyktes) og avatarens ID. |
