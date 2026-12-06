---
title: "AvatarAPI"
description: "Den globala variabeln AvatarAPI och Avatar-objektet ger åtkomst till avatarens ID, höjd, ben i den humanoida riggen, Animator-parametrar och avatarbild."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Den globala variabeln `AvatarAPI` ger åtkomst till två avatarer. `AvatarAPI.LocalAvatar` är den lokala spelarens avatar, medan `AvatarAPI.CurrentAvatar` är avataren där skriptet körs. Ett [Avatar-objekt](#avatar) ger skriptet tillgång till avatarens ID, höjd, ben i den humanoida riggen och Animator-parametrar samt möjlighet att begära avatarbilden. [Avatarhändelser](./events#avatar-events) beskriver återanropen vid inläsning och borttagning av avatarer.

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokala spelarens avatar. |
| `CurrentAvatar : Avatar` | Avataren där skriptet körs. Bara avatarskript kan läsa egenskapen. För andra skript ger anropet ett åtkomstfel. |

## Avatar [#avatar]

Ett `Avatar`-objekt kan hämtas via `AvatarAPI` eller via egenskapen `Player.Avatar` på ett [spelarobjekt](./player-api#player).

### Egenskaper [#properties]

| Egenskap | Beskrivning |
| --- | --- |
| `AvatarID : string` | Avatarens resurs-ID. |
| `Wearer : Player` | Den [spelare](./player-api#player) som bär avataren. |
| `IsLoaded : bool` | Visar om en avatar är inläst. |
| `IsHuman : bool` | Visar om avatarens Animator använder en humanoid rigg. |

### Höjd [#height]

| Metod | Beskrivning |
| --- | --- |
| `GetHeight() : float` | Returnerar avatarens höjd eller vypunktens höjd om ingen avatar är inläst. |
| `GetInitialHeight() : float` | Returnerar avatarens ursprungliga höjd eller `1.6` om ingen avatar är inläst. |

### Skelettben [#bones]

| Metod | Beskrivning |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Visar om det angivna benet finns i avatarens humanoida rigg. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Returnerar benets position i världskoordinater eller `nil` om benet saknas. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Returnerar benets rotation i världskoordinater eller `nil` om benet saknas. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Returnerar både position och rotation i världskoordinater eller `nil` om benet saknas. |

`HumanBodyBones` finns i modulen `UnityEngine`, där exempelvis `UnityEngine.HumanBodyBones.Head` avser huvudet.

### Animator-parametrar [#animator-parameters]

| Metod | Beskrivning |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Visar om avatarens Animator har den angivna parametern. |
| `GetParameterAsBool(string parameterName) : bool` | Läser parametern som ett booleskt värde eller returnerar `nil` om den saknas. |
| `GetParameterAsInt(string parameterName) : int` | Läser parametern som ett heltal eller returnerar `nil` om den saknas. |
| `GetParameterAsFloat(string parameterName) : float` | Läser parametern som ett flyttal eller returnerar `nil` om den saknas. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Skriver värdet efter att ha konverterat det till parameterns faktiska typ. |

`SetParameter` följer samma regler som andra [skrivmetoder för parametrar](/avatars/parameter-setters/), så försök att ändra skrivskyddade [kärnparametrar](/avatars/animator-parameters/) som `MovementX` och `GestureLeft` ignoreras utan felmeddelande. När anropet gäller den lokala spelarens avatar går det via `PlayerSetup.ChangeAnimatorParam`, så att synkroniserade parametrar når andra spelare och AAS-menyn uppdateras. Gäller anropet en annan spelares avatar ändras värdet bara i den lokala klienten.

:::note[Kommer i public-nightly]
Från och med build 27075534 (2026-12-02) får `SetParameter` ingen effekt på flyttalsparametrar, heltalsparametrar eller booleska parametrar om värdet är detsamma som spelet senast skrev till parametern. Det gäller även om parametern däremellan har ändrats direkt i Animator, till exempel med en skrivmetod på `Animator` från Lua. Utlösarparametrar är undantagna och aktiveras vid varje anrop. Om en upprepad skrivning av samma värde behöver få effekt ska parametern bara ändras på ett av de två sätten. Mer information finns under [Skrivning till parametrar](/avatars/parameter-setters/).
:::

Åtkomstkontrollen tillåter alla skripttyper oavsett ägare, så även världs- och propskript kan ändra parametrar på den lokala spelarens avatar.

### Avatarbild [#avatar-picture]

Eftersom bilden först måste hämtas returnerar `RequestImage` inget värde, utan anropar funktionen som skickades med när begäran är klar. Exemplet [Spelarprofil och avatarbild](../examples/player-profile-picture) visar hur metoden används.

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär avatarbilden. Med `true` skickas en `Texture` till återanropet i stället för en `Texture2D`. |
| `callback(texture, avatarId)` | Får texturen och avatarens ID som argument. Om bilden inte kunde hämtas skickas `nil` som första argument. |
