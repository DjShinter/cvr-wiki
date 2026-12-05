---
title: "AvatarAPI"
description: "Med den globale værdi AvatarAPI og objektet Avatar får du adgang til avatarens identitet, højde, knogler, Animator-parametre og billede."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Med `AvatarAPI` har du adgang til to avatarer. `AvatarAPI.LocalAvatar` er den lokale spillers avatar, og `AvatarAPI.CurrentAvatar` er den avatar, scriptet kører på. På et [Avatar](#avatar)-objekt kan du læse avatarens id, højde, humanoide knogler og Animator-parametre samt anmode om dens billede. Du finder de funktioner, der kaldes, når avataren indlæses eller fjernes, under [Avatarhændelser](./events#avatar-events).

## Statiske egenskaber

| Navn | Beskrivelse |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokale spillers avatar. |
| `CurrentAvatar : Avatar` | Den avatar, scriptet kører på. Kun avatarscripts har adgang. Andre scripts får en adgangsfejl. |

## Avatar

Du får et `Avatar`-objekt gennem `AvatarAPI` eller gennem `Player.Avatar` på et [Player](./player-api#player)-objekt.

### Egenskaber

| Egenskab | Beskrivelse |
| --- | --- |
| `AvatarID : string` | Avatarens asset-id. |
| `Wearer : Player` | Den [spiller](./player-api#player), der har avataren på. |
| `IsLoaded : bool` | Om der er indlæst en avatar. |
| `IsHuman : bool` | Om avatarens Animator bruger en humanoid rig. |

### Højde

| Metode | Beskrivelse |
| --- | --- |
| `GetHeight() : float` | Avatarens højde. Returnerer synspunktets højde, hvis der ikke er indlæst en avatar. |
| `GetInitialHeight() : float` | Avatarens oprindelige højde. Returnerer `1.6`, hvis der ikke er indlæst en avatar. |

### Knogler

| Metode | Beskrivelse |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Om avataren har den pågældende humanoide knogle. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Knoglens position i verdenskoordinater, eller `nil`, hvis knoglen mangler. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Knoglens rotation i verdensrummet, eller `nil`, hvis knoglen mangler. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Begge værdier, eller `nil`, hvis knoglen mangler. |

`HumanBodyBones` kommer fra modulet `UnityEngine`. Et eksempel er `UnityEngine.HumanBodyBones.Head`.

### Animator-parametre

| Metode | Beskrivelse |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Om avatarens Animator har den pågældende parameter. |
| `GetParameterAsBool(string parameterName) : bool` | Parameteren som bool, eller `nil`, hvis den ikke findes. |
| `GetParameterAsInt(string parameterName) : int` | Parameteren som int, eller `nil`, hvis den ikke findes. |
| `GetParameterAsFloat(string parameterName) : float` | Parameteren som float, eller `nil`, hvis den ikke findes. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Sætter en parameter. Værdien konverteres til parameterens faktiske type. |

`SetParameter` følger de samme regler som andre [funktioner til at sætte parametre](/avatars/parameter-setters/). [Kerneparametre](/avatars/animator-parameters/) som `MovementX` og `GestureLeft` er skrivebeskyttede, og spillet ignorerer forsøg på at ændre dem uden at give besked. På den lokale spillers avatar går kaldet gennem `PlayerSetup.ChangeAnimatorParam`, så andre spillere modtager de synkroniserede parametre, og AAS-menuen opdateres. På en anden spillers avatar ændres værdien kun på din egen klient.

:::note[Coming in public-nightly]
Fra build 27075534 (2026-12-02) ændrer `SetParameter` ikke en parameter af typen float, int eller bool, hvis værdien er den samme, som spillet sidst skrev til den. Det gælder også, hvis værdien i Animator er blevet ændret direkte i mellemtiden, f.eks. via en funktion i Lua, der sætter værdien på `Animator`. Triggerparametre udløses ved hvert kald. Hold dig til én måde at skrive til en parameter på, hvis det skal have effekt at sætte samme værdi igen. Læs mere under [Funktioner til at sætte parametre](/avatars/parameter-setters/).
:::

Adgangskontrollen tillader alle scripttyper uanset ejer, så scripts på verdener og props kan også sætte parametre på den lokale avatar.

### Avatarbillede

Billedet skal først hentes, så `RequestImage` returnerer ingen værdi. Metoden kalder din funktion, når anmodningen er færdig. Se, hvordan du gør, i eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture).

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om avatarens billede. Angiv `true` for at få en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, avatarId)` | Kaldes med teksturen og avatarens id. Hvis billedet ikke kunne hentes, er teksturen `nil`. |
