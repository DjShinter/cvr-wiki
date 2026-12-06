---
title: "AvatarAPI"
description: "Den globale værdi AvatarAPI og objektet Avatar giver adgang til avatarens identitet, højde, knogler, Animator-parametre og billede."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` giver adgang til den lokale spillers avatar via `AvatarAPI.LocalAvatar` og til den avatar, scriptet kører på, via `AvatarAPI.CurrentAvatar`. Et [Avatar](#avatar)-objekt giver scriptet adgang til avatarens id, højde, humanoide knogler og Animator-parametre samt mulighed for at anmode om dens billede. De callbacks, som spillet kalder, når avataren indlæses eller fjernes, er beskrevet under [Avatarhændelser](./events#avatar-events).

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokale spillers avatar. |
| `CurrentAvatar : Avatar` | Den avatar, scriptet kører på. Egenskaben er forbeholdt avatarscripts, så andre scripts får en adgangsfejl ved opslag. |

## Avatar [#avatar]

Et `Avatar`-objekt er tilgængeligt via `AvatarAPI` eller via egenskaben `Player.Avatar` på et [Player](./player-api#player)-objekt.

### Egenskaber [#properties]

| Egenskab | Beskrivelse |
| --- | --- |
| `AvatarID : string` | Avatarens asset-id. |
| `Wearer : Player` | Den [spiller](./player-api#player), der bruger avataren. |
| `IsLoaded : bool` | Angiver, om der er indlæst en avatar. |
| `IsHuman : bool` | Angiver, om avatarens Animator bruger et humanoidt rig. |

### Højde [#height]

| Metode | Beskrivelse |
| --- | --- |
| `GetHeight() : float` | Avatarens højde eller, hvis ingen avatar er indlæst, synspositionens højde. |
| `GetInitialHeight() : float` | Avatarens oprindelige højde eller `1.6`, hvis der ikke er indlæst en avatar. |

### Knogler [#bones]

| Metode | Beskrivelse |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Angiver, om den angivne humanoide knogle findes på avataren. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Knoglens position i verdenskoordinater. Hvis knoglen mangler, returnerer metoden `nil`. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Knoglens rotation i verdensrummet. Hvis knoglen mangler, returnerer metoden `nil`. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Både position og rotation i verdensrummet. Hvis knoglen mangler, returnerer metoden `nil`. |

`HumanBodyBones` findes i modulet `UnityEngine`, hvor hovedets knogle f.eks. er angivet som `UnityEngine.HumanBodyBones.Head`.

### Animator-parametre [#animator-parameters]

| Metode | Beskrivelse |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Angiver, om parameteren findes på avatarens Animator. |
| `GetParameterAsBool(string parameterName) : bool` | Boolesk parameterværdi eller `nil`, hvis parameteren ikke findes. |
| `GetParameterAsInt(string parameterName) : int` | Parameterens værdi som heltal eller `nil`, hvis parameteren ikke findes. |
| `GetParameterAsFloat(string parameterName) : float` | Parameterens værdi som flydende kommatal eller `nil`, hvis parameteren ikke findes. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Konverterer værdien til parameterens faktiske type og skriver den til parameteren. |

`SetParameter` følger de samme regler som de øvrige [metoder til ændring af parametre](/avatars/parameter-setters/), så spillet ignorerer forsøg på at skrive til skrivebeskyttede [kerneparametre](/avatars/animator-parameters/) som `MovementX` og `GestureLeft` uden at give besked. Når scriptet skriver til den lokale spillers avatar, går kaldet gennem `PlayerSetup.ChangeAnimatorParam`, så andre spillere modtager de synkroniserede parameterværdier, og AAS-menuen opdateres. Ændrer scriptet en parameter på en anden spillers avatar, gælder ændringen kun på den lokale klient.

:::note[Kommende ændring i public-nightly]
Fra build 27075534 (2026-12-02) springer `SetParameter` skrivningen til en parameter af typen float, int eller bool over, hvis værdien svarer til den, spillet sidst skrev til parameteren. Det gælder, selv om værdien i Animator i mellemtiden er ændret direkte, f.eks. med en skrivemetode på `Animator` fra Lua. Triggerparametre udløses fortsat ved hvert kald. Brug kun én skrivemetode pr. parameter, hvis det skal have virkning at skrive samme værdi igen. Reglerne er beskrevet under [Ændring af avatarparametre](/avatars/parameter-setters/).
:::

Adgangskontrollen tillader kaldet for alle scripttyper uanset ejer, så både verdensscripts og propscripts kan ændre parametre på den lokale avatar.

### Avatarbillede [#avatar-picture]

Da billedet først skal hentes, returnerer `RequestImage` ingen værdi og kalder den angivne callback, når anmodningen er afsluttet. Eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture) viser, hvordan metoden bruges.

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om avatarens billede. Med `true` modtager callbacken objektet som typen `Texture`. Standardtypen er `Texture2D`. |
| `callback(texture, avatarId)` | Modtager teksturen og avatarens id. Hvis billedet ikke kunne hentes, er den første værdi `nil`. |
