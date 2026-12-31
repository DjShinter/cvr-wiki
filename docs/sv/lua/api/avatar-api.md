---
title: "AvatarAPI"
description: "Den globala variabeln AvatarAPI och objektet Avatar ger åtkomst till avatarens identitet, höjd, skelettben, Animator-parametrar och avatarbild."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

Via `AvatarAPI` kan skriptet hämta två avatarer. `AvatarAPI.LocalAvatar` avser den lokala spelarens avatar och `AvatarAPI.CurrentAvatar` avser avataren där skriptet körs. Med ett [Avatar-objekt](#avatar) går det att läsa avatarens ID, höjd, ben i humanoidriggen och Animator-parametrar samt begära avatarbilden. Återanrop när avatarer läses in eller tas bort beskrivs under [Avatarhändelser](./events#avatar-events).

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `LocalAvatar : Avatar` | Den lokala spelarens avatar. |
| `CurrentAvatar : Avatar` | Avataren där skriptet körs. Egenskapen är bara tillgänglig i avatarskript. Om ett prop- eller världsskript läser den uppstår felet `Access to property CurrentAvatar (get) denied in a PROP object context.` (eller `WORLD`) och skriptet avbryts. |

## Avatar [#avatar]

Ett objekt av typen `Avatar` hämtas via `AvatarAPI` eller via `Player.Avatar` på ett [spelarobjekt](./player-api#player).

### Egenskaper [#properties]

| Egenskap | Beskrivning |
| --- | --- |
| `AvatarID : string` | Avatarens resurs-ID, eller en tom sträng om ingen avatar är inläst. |
| `Wearer : Player` | [Spelaren](./player-api#player) som bär avataren. |
| `IsLoaded : bool` | Anger om spelarens avatar är inläst på den lokala klienten. Värdet är `false` under inläsningen, när en Lookalike eller reservfigur visas för att avataren har blockerats eller inte kunde läsas in, samt efter att en dold avatar har tagits ur minnet (se [Avatarhändelser](./events#avatar-events)). |
| `IsHuman : bool` | Anger om avatarens Animator använder en humanoidrigg. |

### Höjd [#height]

| Metod | Beskrivning |
| --- | --- |
| `GetHeight() : float` | Returnerar avatarens höjd. Om ingen avatar är inläst returneras vypunktens höjd. |
| `GetInitialHeight() : float` | Avatarens ursprungliga höjd. Returnerar `1.6` om ingen avatar är inläst. |

### Skelettben [#bones]

| Metod | Beskrivning |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Anger om det aktuella benet finns i avatarens humanoidrigg. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | Benets position i världskoordinater, eller `nil` om benet saknas. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | Benets rotation i världskoordinater, eller `nil` om benet saknas. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Båda värdena, eller `nil` om benet saknas. |

Typen `HumanBodyBones` finns i modulen `UnityEngine`, exempelvis `UnityEngine.HumanBodyBones.Head`.

### Animator-parametrar [#animator-parameters]

| Metod | Beskrivning |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Anger om parametern finns i avatarens Animator. |
| `GetParameterAsBool(string parameterName) : bool` | Parameterns värde som ett booleskt värde, eller `nil` om parametern saknas. |
| `GetParameterAsInt(string parameterName) : int` | Parameterns värde som ett heltal, eller `nil` om parametern saknas. |
| `GetParameterAsFloat(string parameterName) : float` | Parameterns värde som ett flyttal, eller `nil` om parametern saknas. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Ställer in en parameter. Värdet konverteras till parameterns faktiska typ. |

Samma regler gäller för `SetParameter` som för övriga [skrivmetoder för parametrar](/avatars/parameter-setters/). [Kärnparametrar](/avatars/animator-parameters/) som `MovementX` eller `GestureLeft` är därför skrivskyddade och försök att ändra dem ignoreras utan felmeddelande. På den lokala spelarens avatar fungerar ändringen på samma sätt som via menyn. Synkroniserade parametrar når andra spelare och Advanced Avatar Settings i snabbmenyn och huvudmenyn visar det nya värdet. På en annan spelares avatar ändras värdet bara på den lokala klienten.

För flyttalsparametrar, heltalsparametrar och booleska parametrar gör `SetParameter` ingenting om värdet motsvarar det som spelet senast skrev till parametern. Det gäller även om Animator har ändrats direkt däremellan, till exempel via en skrivmetod på `Animator` i Lua. Utlösarparametrar är undantagna och utlöses på nytt vid varje anrop. Undvik att blanda de två sätten att skriva till samma parameter om en upprepad skrivning av samma värde behöver få effekt. Mer information finns under [Skrivning till parametrar](/avatars/parameter-setters/).

Alla skript kan anropa `SetParameter` oavsett innehållstyp och ägare. Även världs- och propskript kan därför ändra parametrar på den lokala spelarens avatar. När kryssrutan Run only for Avatar's Wearer är markerad körs ett avatarskript bara för spelaren som bär avataren. `AvatarAPI.CurrentAvatar.SetParameter(...)` ändrar då spelarens egen avatar och de synkroniserade parametrarna når övriga spelare.

### Avatarbild [#avatar-picture]

Bilden måste hämtas först. `RequestImage` returnerar därför inget värde utan anropar den angivna funktionen när begäran är klar. Exemplet [Spelarprofil och avatarbild](../examples/player-profile-picture) visar hur anropet används.

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär avatarbilden. Ange `true` för att få en `Texture` i stället för en `Texture2D`. |
| `callback(texture, avatarId)` | Anropas med texturen (eller `nil` om bilden inte kunde hämtas) och avatarens ID. |
