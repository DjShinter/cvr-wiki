---
title: "AvatarAPI"
description: "De globale variabele AvatarAPI en het Avatar-object maken de identiteit, hoogte, bones, Animator-parameters en afbeelding van een avatar toegankelijk voor scripts."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "09544e088ea5"
---

`AvatarAPI` geeft toegang tot de avatar van de lokale speler via `AvatarAPI.LocalAvatar` en tot de avatar waarop het script draait via `AvatarAPI.CurrentAvatar`. Via een [Avatar](#avatar) kan een script de ID, hoogte, humanoïde bones en Animator-parameters uitlezen en de afbeelding opvragen. De callbacks voor het laden en wissen van avatars staan onder [Avatargebeurtenissen](./events#avatar-events).

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `LocalAvatar : Avatar` | De avatar die de lokale speler draagt. |
| `CurrentAvatar : Avatar` | De avatar waarop het script draait. Alleen avatarscripts hebben toegang tot deze eigenschap. Als een ander script de eigenschap uitleest, volgt een toegangsfout. |

## Avatar [#avatar]

Een `Avatar` is beschikbaar via `AvatarAPI` of via de eigenschap `Player.Avatar` van een [Player](./player-api#player).

### Eigenschappen [#properties]

| Eigenschap | Beschrijving |
| --- | --- |
| `AvatarID : string` | De ID van de avatarasset. |
| `Wearer : Player` | De [speler](./player-api#player) die deze avatar draagt. |
| `IsLoaded : bool` | Geeft aan of er een avatar is geladen. |
| `IsHuman : bool` | Geeft aan of de Animator van de avatar humanoïde is. |

### Hoogte [#height]

| Methode | Beschrijving |
| --- | --- |
| `GetHeight() : float` | Geeft de hoogte van de avatar terug, of de hoogte van het kijkpunt als er geen avatar is geladen. |
| `GetInitialHeight() : float` | Geeft de oorspronkelijke hoogte van de avatar terug, of `1.6` als er geen avatar is geladen. |

### Bones [#bones]

| Methode | Beschrijving |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Geeft aan of de opgegeven humanoïde bone in de avatar voorkomt. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | De positie van de bone in het wereldcoördinatenstelsel, of `nil` als de bone ontbreekt. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | De rotatie van de bone in het wereldcoördinatenstelsel, of `nil` als de bone ontbreekt. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Zowel de positie als de rotatie in het wereldcoördinatenstelsel, of `nil` als de bone ontbreekt. |

`HumanBodyBones` is beschikbaar via de module `UnityEngine`, bijvoorbeeld als `UnityEngine.HumanBodyBones.Head`.

### Animator-parameters [#animator-parameters]

| Methode | Beschrijving |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Geeft aan of de opgegeven parameter voorkomt in de Animator van de avatar. |
| `GetParameterAsBool(string parameterName) : bool` | De parameterwaarde als bool, of `nil` als de parameter ontbreekt. |
| `GetParameterAsInt(string parameterName) : int` | De parameterwaarde als int, of `nil` als de parameter ontbreekt. |
| `GetParameterAsFloat(string parameterName) : float` | De parameterwaarde als float, of `nil` als de parameter ontbreekt. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Stelt de parameter in nadat de opgegeven waarde is omgezet naar het type van die parameter. |

Voor `SetParameter` gelden dezelfde regels als voor de andere [schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/). Zo zijn [kernparameters](/avatars/animator-parameters/) als `MovementX` en `GestureLeft` alleen-lezen en negeert het spel pogingen om ze te wijzigen zonder melding. Voor de lokale avatar loopt de aanroep via `PlayerSetup.ChangeAnimatorParam`, zodat andere spelers de gesynchroniseerde parameterwaarden ontvangen en het AAS-menu wordt bijgewerkt. Bij de avatar van een andere speler verandert de waarde alleen op de client die het script uitvoert.

:::note[Vooruitblik op public-nightly]
Sinds build 27075534 (2026-12-02) slaat `SetParameter` een wijziging van een float-, int- of boolparameter over als de opgegeven waarde overeenkomt met de waarde die het spel het laatst voor die parameter heeft ingesteld. Dat geldt ook als de Animator tussentijds rechtstreeks is gewijzigd, bijvoorbeeld met een setter van `Animator` in Lua. Triggerparameters vormen een uitzondering en worden bij elke aanroep opnieuw geactiveerd. Houd het bij één schrijfmogelijkheid per parameter als dezelfde waarde bij herhaling effect moet hebben. Zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/) voor de details.
:::

De toegangscontrole laat alle scripttypen en eigenaren toe, zodat ook wereld- en propscripts parameters op de lokale avatar kunnen instellen.

### Avatarafbeelding [#avatar-picture]

Omdat de afbeelding eerst moet worden gedownload, geeft `RequestImage` zelf geen waarde terug. De methode roept de opgegeven callback aan zodra de aanvraag is afgehandeld, zoals in het [voorbeeld met een spelersprofiel en een avatarafbeelding](../examples/player-profile-picture).

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de avatarafbeelding op. Met `true` ontvangt de callback een `Texture` in plaats van een `Texture2D`. |
| `callback(texture, avatarId)` | Ontvangt de textuur en de ID van de avatar. Als de download mislukt, staat er `nil` op de plaats van de textuur. |
