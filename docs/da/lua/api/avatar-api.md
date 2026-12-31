---
title: "AvatarAPI"
description: "Den globale værdi AvatarAPI og objektet Avatar giver adgang til avatarens identitet, højde, knogler, Animator-parametre og billede."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

Med `AvatarAPI` har scriptet adgang til to avatarer. `AvatarAPI.LocalAvatar` henviser til den lokale spillers avatar, mens `AvatarAPI.CurrentAvatar` henviser til den avatar, scriptet kører på. Fra et [Avatar](#avatar)-objekt kan scriptet læse id, højde, humanoide knogler og Animator-parametre samt anmode om avatarens billede. Callbacks ved indlæsning og fjernelse er beskrevet under [Avatarhændelser](./events#avatar-events).

## Statiske egenskaber [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokale spillers avatar. |
| `CurrentAvatar : Avatar` | Avataren, som scriptet kører på. Kun tilgængelig for avatarscripts. Hvis et prop- eller verdensscript læser egenskaben, opstår fejlen `Access to property CurrentAvatar (get) denied in a PROP object context.` (eller `WORLD`), og scriptet stopper. |

## Avatar [#avatar]

Et script får et `Avatar`-objekt enten fra `AvatarAPI` eller fra egenskaben `Player.Avatar` på et [Player](./player-api#player)-objekt.

### Egenskaber [#properties]

| Egenskab | Beskrivelse |
| --- | --- |
| `AvatarID : string` | Avatarens asset-id eller en tom streng, så længe ingen avatar er indlæst. |
| `Wearer : Player` | Den [spiller](./player-api#player), der bruger avataren. |
| `IsLoaded : bool` | Angiver, om spillerens avatar er indlæst på din klient. Værdien er `false` under indlæsningen, når spillerens Lookalike eller reservefigur vises, fordi avataren er blokeret eller ikke kunne indlæses, og efter at spillet har fjernet en skjult avatar fra hukommelsen (se [Avatarhændelser](./events#avatar-events)). |
| `IsHuman : bool` | Angiver, om avatarens Animator er humanoid. |

### Højde [#height]

| Metode | Beskrivelse |
| --- | --- |
| `GetHeight() : float` | Avatarens højde. Returnerer synspositionens højde, hvis ingen avatar er indlæst. |
| `GetInitialHeight() : float` | Avatarens oprindelige højde. Returnerer `1.6`, hvis ingen avatar er indlæst. |

### Knogler [#bones]

| Metode | Beskrivelse |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Angiver, om avataren har den angivne humanoide knogle. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Knoglens position i verdenskoordinater eller `nil`, hvis knoglen mangler. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Knoglens rotation i verdensrummet eller `nil`, hvis knoglen mangler. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Begge værdier eller `nil`, hvis knoglen mangler. |

`HumanBodyBones` findes i modulet `UnityEngine`, f.eks. `UnityEngine.HumanBodyBones.Head`.

### Animator-parametre [#animator-parameters]

| Metode | Beskrivelse |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Angiver, om parameteren findes i avatarens Animator. |
| `GetParameterAsBool(string parameterName) : bool` | Parameterværdien som boolesk værdi eller `nil`, hvis parameteren ikke findes. |
| `GetParameterAsInt(string parameterName) : int` | Parameterværdien som heltal eller `nil`, hvis parameteren ikke findes. |
| `GetParameterAsFloat(string parameterName) : float` | Parameterværdien som flydende kommatal eller `nil`, hvis parameteren ikke findes. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Ændrer en parameter. Metoden konverterer værdien til parameterens faktiske type. |

`SetParameter` følger de samme regler som alle andre [metoder til at skrive en parameterværdi](/avatars/parameter-setters/). [Kerneparametre](/avatars/animator-parameters/) som `MovementX` og `GestureLeft` er derfor skrivebeskyttede, og spillet ignorerer forsøg på at ændre dem uden at give besked. På den lokale spillers avatar virker ændringen som en ændring fra menuen. Synkroniserede parametre når frem til andre spillere, og Advanced Avatar Settings viser den nye værdi i både hurtigmenuen og hovedmenuen. På en anden spillers avatar ændres værdien kun på din klient.

`SetParameter` har ingen virkning på en parameter af typen float, int eller bool, hvis værdien er den samme som den, spillet sidst skrev til parameteren. Det gælder også, hvis Animator i mellemtiden er ændret direkte, f.eks. med en skrivemetode på `Animator` fra Lua. Triggerparametre er undtaget og udløses på ny ved hvert kald. Brug kun én af de to skrivemetoder til samme parameter, hvis det skal have virkning at skrive samme værdi igen. Se [Ændring af avatarparametre](/avatars/parameter-setters/) for nærmere oplysninger.

Alle scripts kan kalde `SetParameter` uanset indholdstype og ejer. Verdensscripts og propscripts kan derfor også ændre parametre på den lokale avatar. Når indstillingen for kørsel er slået til, kører et avatarscript kun for spilleren, der bruger avataren. Dermed ændrer `AvatarAPI.CurrentAvatar.SetParameter(...)` spillerens egen avatar, og de synkroniserede parametre når frem til de andre spillere.

### Avatarbillede [#avatar-picture]

Billedet skal først hentes. Derfor returnerer `RequestImage` ingen værdi, men kalder den funktion, du angiver, når anmodningen er afsluttet. Eksemplet [Spillerprofil og avatarbillede](../examples/player-profile-picture) viser metoden i brug.

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Anmoder om avatarens billede. Angiv `true` for at modtage en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, avatarId)` | Spillet kalder funktionen med teksturen (eller `nil`, hvis hentningen mislykkedes) og avatarens id. |
