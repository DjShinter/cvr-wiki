---
title: "AvatarAPI"
description: "Den globala variabeln AvatarAPI och objektet Avatar ger åtkomst till avatarens ID, höjd, skelettben, Animator-parametrar och bild."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Med `AvatarAPI` kommer du åt två avatarer. `AvatarAPI.LocalAvatar` är den lokala spelarens avatar och `AvatarAPI.CurrentAvatar` är avataren som skriptet körs på. Från ett [Avatar-objekt](#avatar) kan du läsa avatarens ID, höjd, humanoida skelettben och Animator-parametrar samt begära dess bild. Återanropen när en avatar läses in eller tas bort beskrivs under [Avatarhändelser](./events#avatar-events).

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokala spelarens avatar. |
| `CurrentAvatar : Avatar` | Avataren som skriptet körs på. Egenskapen är bara tillgänglig för avatarskript. Andra skript får ett åtkomstfel. |

## Avatar

Du får ett `Avatar`-objekt från `AvatarAPI` eller från egenskapen `Player.Avatar` på en [spelare](./player-api#player).

### Egenskaper

| Egenskap | Beskrivning |
| --- | --- |
| `AvatarID : string` | Avatarens resurs-ID. |
| `Wearer : Player` | [Spelaren](./player-api#player) som bär avataren. |
| `IsLoaded : bool` | Anger om en avatar har lästs in. |
| `IsHuman : bool` | Anger om avatarens Animator använder en humanoid rigg. |

### Höjd

| Metod | Beskrivning |
| --- | --- |
| `GetHeight() : float` | Avatarens höjd. Om ingen avatar har lästs in returneras höjden på den punkt som vyn renderas från. |
| `GetInitialHeight() : float` | Avatarens ursprungliga höjd. Returnerar `1.6` om ingen avatar har lästs in. |

### Skelettben

| Metod | Beskrivning |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Anger om avataren har det angivna humanoida skelettbenet. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Benets position i världskoordinater, eller `nil` om benet saknas. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Benets rotation i världskoordinater, eller `nil` om benet saknas. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Båda värdena, eller `nil` om benet saknas. |

`HumanBodyBones` finns i modulen `UnityEngine`. Ett exempel är `UnityEngine.HumanBodyBones.Head`.

### Animator-parametrar

| Metod | Beskrivning |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Anger om parametern finns i avatarens Animator. |
| `GetParameterAsBool(string parameterName) : bool` | Parameterns värde som ett booleskt värde, eller `nil` om parametern saknas. |
| `GetParameterAsInt(string parameterName) : int` | Parameterns värde som ett heltal, eller `nil` om parametern saknas. |
| `GetParameterAsFloat(string parameterName) : float` | Parameterns värde som ett flyttal, eller `nil` om parametern saknas. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Sätter parameterns värde. Värdet konverteras till parameterns faktiska typ. |

`SetParameter` följer samma regler som andra [funktioner som sätter parametrar](/avatars/parameter-setters/). [Kärnparametrar](/avatars/animator-parameters/) som `MovementX` och `GestureLeft` är skrivskyddade. Försök att sätta dem ignoreras utan felmeddelande. På den lokala spelarens avatar går anropet via `PlayerSetup.ChangeAnimatorParam`, så synkroniserade parametrar når andra spelare och AAS-menyn uppdateras. På en fjärrspelares avatar ändras värdet bara i din klient.

:::note[Coming in public-nightly]
Från och med bygge 27075534 (2026-12-02) gör `SetParameter` ingenting för en flyttalsparameter, heltalsparameter eller boolesk parameter om värdet är samma som det senaste värdet spelet skrev. Det gäller även om Animator har ändrats direkt under tiden, till exempel genom att du har satt värdet på `Animator` från Lua. Utlösarparametrar utlöses vid varje anrop. Håll dig till ett skrivsätt per parameter om du behöver kunna sätta samma värde igen och få det att slå igenom. Läs mer under [Skrivning till parametrar](/avatars/parameter-setters/).
:::

Behörighetskontrollen tillåter alla skripttyper och ägare, så du kan även sätta parametrar på den lokala avataren från ett världs- eller propskript.

### Avatarbild [#avatar-picture]

Bilden måste hämtas först. Därför returnerar `RequestImage` inget värde och anropar din funktion när begäran är klar. Du kan se hur i exemplet [Spelarprofil och avatarbild](../examples/player-profile-picture).

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär avatarens bild. Skicka `true` om du vill få en `Texture` i stället för en `Texture2D`. |
| `callback(texture, avatarId)` | Anropas med texturen (eller `nil` om hämtningen misslyckades) och avatarens ID. |
