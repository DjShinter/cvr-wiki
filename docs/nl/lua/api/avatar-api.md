---
title: "AvatarAPI"
description: "De globale variabele AvatarAPI en het Avatar-object, met informatie over identiteit, hoogte, bones, Animator-parameters en avatarafbeeldingen."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

Via `AvatarAPI` krijg je toegang tot twee avatars. `AvatarAPI.LocalAvatar` is de avatar van de lokale speler. `AvatarAPI.CurrentAvatar` is de avatar waarop het script draait. Van een [Avatar](#avatar) kun je de ID, hoogte, humanoïde bones en Animator-parameters uitlezen en de afbeelding opvragen. De callbacks voor het laden en wissen van avatars vind je onder [Avatargebeurtenissen](./events#avatar-events).

## Statische eigenschappen

| Naam | Beschrijving |
| --- | --- |
| `LocalAvatar : Avatar` | De avatar van de lokale speler. |
| `CurrentAvatar : Avatar` | De avatar waarop dit script draait. Deze eigenschap is alleen beschikbaar in avatarscripts. Andere scripts krijgen een toegangsfout. |

## Avatar

Je krijgt een `Avatar` via `AvatarAPI` of via `Player.Avatar` op een [Player](./player-api#player).

### Eigenschappen

| Eigenschap | Beschrijving |
| --- | --- |
| `AvatarID : string` | De asset-ID van de avatar. |
| `Wearer : Player` | De [speler](./player-api#player) die de avatar draagt. |
| `IsLoaded : bool` | Geeft aan of er een avatar geladen is. |
| `IsHuman : bool` | Geeft aan of de avatar een humanoïde Animator heeft. |

### Hoogte

| Methode | Beschrijving |
| --- | --- |
| `GetHeight() : float` | De hoogte van de avatar. Als er geen avatar geladen is, krijg je de hoogte van het gezichtspunt. |
| `GetInitialHeight() : float` | De oorspronkelijke hoogte van de avatar. Als er geen avatar geladen is, krijg je `1.6`. |

### Bones

| Methode | Beschrijving |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Geeft aan of de avatar die humanoïde bone heeft. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | De positie van de bone in wereldruimte, of `nil` als de bone ontbreekt. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | De rotatie van de bone in wereldruimte, of `nil` als de bone ontbreekt. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Beide waarden, of `nil` als de bone ontbreekt. |

`HumanBodyBones` komt uit de module `UnityEngine`. Een voorbeeld is `UnityEngine.HumanBodyBones.Head`.

### Animator-parameters

| Methode | Beschrijving |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Geeft aan of de Animator van de avatar die parameter heeft. |
| `GetParameterAsBool(string parameterName) : bool` | De parameter als bool, of `nil` als de parameter ontbreekt. |
| `GetParameterAsInt(string parameterName) : int` | De parameter als int, of `nil` als de parameter ontbreekt. |
| `GetParameterAsFloat(string parameterName) : float` | De parameter als float, of `nil` als de parameter ontbreekt. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Stelt een parameter in. De waarde wordt omgezet naar het werkelijke type van de parameter. |

Voor `SetParameter` gelden dezelfde regels als voor andere manieren om [parameters te schrijven](/avatars/parameter-setters/). [Kernparameters](/avatars/animator-parameters/) zoals `MovementX` of `GestureLeft` zijn alleen-lezen. Pogingen om ze te wijzigen worden stilzwijgend genegeerd. Op de avatar van de lokale speler loopt de aanroep via `PlayerSetup.ChangeAnimatorParam`. Daardoor ontvangen andere spelers gesynchroniseerde parameters en wordt het AAS-menu bijgewerkt. Op de avatar van een andere speler verandert de waarde alleen op jouw client.

:::note[Coming in public-nightly]
Sinds build 27075534 (2026-12-02) doet `SetParameter` bij een float-, int- of boolparameter niets als de opgegeven waarde gelijk is aan de waarde die het spel er het laatst naar heeft geschreven. Dat geldt ook als je tussendoor de Animator rechtstreeks hebt aangepast, bijvoorbeeld via een setter van `Animator` in Lua. Triggerparameters zijn uitgezonderd en gaan bij elke aanroep opnieuw af. Gebruik voor dezelfde parameter maar één manier van schrijven als je wilt dat dezelfde waarde opnieuw effect heeft. Zie [Parameters schrijven](/avatars/parameter-setters/) voor de details.
:::

De toegangscontrole staat elk scripttype en elke eigenaar toe. Ook scripts op een wereld of prop kunnen dus parameters op de lokale avatar instellen.

### Avatarafbeelding

De afbeelding moet eerst worden gedownload. Daarom geeft `RequestImage` zelf geen waarde terug en roept de methode je functie aan zodra het verzoek is afgehandeld. In het [voorbeeld met een spelersprofiel en avatarafbeelding](../examples/player-profile-picture) zie je hoe dat werkt.

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de afbeelding van de avatar op. Geef `true` mee om een `Texture` te ontvangen in plaats van een `Texture2D`. |
| `callback(texture, avatarId)` | Wordt aangeroepen met de textuur (of `nil` als de download mislukt) en de ID van de avatar. |
