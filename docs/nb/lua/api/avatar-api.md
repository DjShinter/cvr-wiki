---
title: "AvatarAPI"
description: "Referanse for den globale verdien AvatarAPI og Avatar-objektet, med ID, høyde, bein, Animator-parametere og avatarbilde."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` gir tilgang til to avatarer. `AvatarAPI.LocalAvatar` viser til den lokale spillerens avatar, mens `AvatarAPI.CurrentAvatar` viser til avataren skriptet kjører på. Et [Avatar-objekt](#avatar) gir skriptet tilgang til avatarens ID, høyde, humanoidbein og Animator-parametere, og lar det be om avatarbildet. [Avatarhendelser](./events#avatar-events) beskriver hvilke funksjoner spillet kaller når det laster inn eller fjerner en avatar.

## Statiske egenskaper [#static-properties]

| Egenskap | Beskrivelse |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokale spillerens avatar. |
| `CurrentAvatar : Avatar` | Avataren skriptet kjører på. Bare avatarskript har tilgang. Leseforsøk fra andre skript gir en tilgangsfeil. |

## Avatar [#avatar]

Skriptet kan hente et `Avatar`-objekt fra `AvatarAPI` eller via egenskapen `Player.Avatar` på et [Player-objekt](./player-api#player).

### Egenskaper [#properties]

| Egenskap | Beskrivelse |
| --- | --- |
| `AvatarID : string` | Avatarens ressurs-ID. |
| `Wearer : Player` | [Spilleren](./player-api#player) som bruker avataren. |
| `IsLoaded : bool` | Angir om spillet har lastet inn en avatar. |
| `IsHuman : bool` | Angir om avatarens Animator-komponent bruker en humanoidrigg. |

### Høyde [#height]

| Metode | Beskrivelse |
| --- | --- |
| `GetHeight() : float` | Returnerer avatarens høyde, eller synspunktets høyde hvis ingen avatar er lastet inn. |
| `GetInitialHeight() : float` | Returnerer avatarens opprinnelige høyde, eller `1.6` hvis ingen avatar er lastet inn. |

### Bein [#bones]

| Metode | Beskrivelse |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Sjekker om det angitte beinet finnes i avatarens humanoidrigg. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Returnerer posisjonen til beinet i verdenskoordinater, eller `nil` hvis avataren mangler beinet. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Returnerer rotasjonen til beinet i verdenskoordinater, eller `nil` hvis avataren mangler beinet. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Returnerer både posisjon og rotasjon, eller `nil` hvis avataren mangler beinet. |

Typen `HumanBodyBones` ligger i `UnityEngine`-modulen, der `UnityEngine.HumanBodyBones.Head` er et eksempel på en verdi.

### Animator-parametere [#animator-parameters]

| Metode | Beskrivelse |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Sjekker om parameteren finnes i avatarens Animator-komponent. |
| `GetParameterAsBool(string parameterName) : bool` | Returnerer en boolsk verdi, eller `nil` hvis parameteren ikke finnes. |
| `GetParameterAsInt(string parameterName) : int` | Returnerer et heltall, eller `nil` hvis parameteren ikke finnes. |
| `GetParameterAsFloat(string parameterName) : float` | Returnerer et flyttall, eller `nil` hvis parameteren ikke finnes. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Konverterer verdien til parameterens faktiske type og skriver den til parameteren. |

`SetParameter` følger de samme reglene som andre [parametersettere](/avatars/parameter-setters/). Skrivebeskyttede [kjerneparametere](/avatars/animator-parameters/) som `MovementX` og `GestureLeft` forblir uendret, og spillet gir ingen feilmelding. Når kallet gjelder den lokale spillerens avatar, går det via `PlayerSetup.ChangeAnimatorParam`, slik at synkroniserte parameterverdier når de andre spillerne og spillet oppdaterer AAS-menyen. Gjelder kallet en annen spillers avatar, endrer det bare verdien på klienten der skriptet kjører.

:::note[Kommer i public-nightly]
Fra og med spillbuild 27075534 (2026-12-02) lar `SetParameter` en parameter av typen flyttall, heltall eller boolsk verdi stå uendret hvis verdien i kallet er lik den spillet skrev sist. Det gjelder også hvis skriptet har endret Animator-komponenten direkte i mellomtiden, for eksempel via en `Animator`-setter i Lua. Triggerparametere er unntatt og utløses ved hvert kall. Hvis en gjentatt verdi skal få virkning, må du unngå å veksle mellom de to måtene å skrive til samme parameter på. Flere detaljer står under [Parametersettere](/avatars/parameter-setters/).
:::

Tilgangskontrollen tillater kall fra alle skripttyper uansett hvem som eier innholdet, så verdensskript og propskript kan også sette parametere på den lokale avataren.

### Avatarbilde [#avatar-picture]

Siden spillet først må laste ned bildet, gir `RequestImage` ingen returverdi. Spillet kaller funksjonen du sendte inn, når forespørselen er ferdig behandlet. [Eksempelet med spillerprofil og avatarbilde](../examples/player-profile-picture) viser metoden i bruk.

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber spillet om avatarbildet. Med `true` får callbacken en `Texture` fremfor en `Texture2D`. |
| `callback(texture, avatarId)` | Spillet kaller funksjonen med teksturen (eller `nil` hvis nedlastingen mislyktes) og avatarens ID. |
