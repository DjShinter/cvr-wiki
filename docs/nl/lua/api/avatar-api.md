---
title: "AvatarAPI"
description: "De globale AvatarAPI en het Avatar-object bieden toegang tot de identiteit, hoogte, bones, Animator-parameters en afbeeldingen van avatars."
tags: [lua, api, avatar]
source: "ABI_RC.API.Avatar (Assembly-CSharp.dll)"
sourceHash: "5d8062948b73"
---

Met `AvatarAPI` zijn twee avatars beschikbaar. `AvatarAPI.LocalAvatar` verwijst naar de avatar van de lokale speler en `AvatarAPI.CurrentAvatar` naar de avatar waarop het script draait. Via een [Avatar](#avatar) kan een script de ID, hoogte, humanoïde bones en Animator-parameters uitlezen en de avatarafbeelding opvragen. De callbacks voor het laden en wissen staan onder [Avatargebeurtenissen](./events#avatar-events).

## Statische eigenschappen [#static-properties]

| Naam | Beschrijving |
| --- | --- |
| `LocalAvatar : Avatar` | De avatar van de lokale speler. |
| `CurrentAvatar : Avatar` | De avatar waarop dit script draait. Alleen beschikbaar in avatarscripts. Bij het uitlezen in een prop- of wereldscript volgt de foutmelding `Access to property CurrentAvatar (get) denied in a PROP object context.` (of `WORLD`) en stopt het script. |

## Avatar [#avatar]

Een `Avatar` is beschikbaar via `AvatarAPI` of via `Player.Avatar` van een [Player](./player-api#player).

### Eigenschappen [#properties]

| Eigenschap | Beschrijving |
| --- | --- |
| `AvatarID : string` | De asset-ID van de avatar, of een lege tekenreeks zolang er geen avatar is geladen. |
| `Wearer : Player` | De [speler](./player-api#player) die de avatar draagt. |
| `IsLoaded : bool` | Geeft aan of de avatar van de speler op de lokale client is geladen. De waarde is `false` tijdens het laden, wanneer vanwege een blokkade of laadfout een Lookalike of de vervangende figuur zichtbaar is en nadat een verborgen avatar uit het geheugen is verwijderd (zie [Avatargebeurtenissen](./events#avatar-events)). |
| `IsHuman : bool` | Geeft aan of de Animator van de avatar van het type Humanoid is. |

### Hoogte [#height]

| Methode | Beschrijving |
| --- | --- |
| `GetHeight() : float` | De hoogte van de avatar. Als er geen avatar is geladen, geeft de methode de hoogte van het kijkpunt terug. |
| `GetInitialHeight() : float` | De oorspronkelijke hoogte van de avatar. Als er geen avatar is geladen, is de waarde `1.6`. |

### Bones [#bones]

| Methode | Beschrijving |
| --- | --- |
| `HasBone(HumanBodyBones humanBone) : bool` | Geeft aan of de avatar de opgegeven humanoïde bone bevat. |
| `GetBonePosition(HumanBodyBones humanBone) : Vector3` | De positie van de bone in het wereldcoördinatenstelsel, of `nil` als de bone ontbreekt. |
| `GetBoneRotation(HumanBodyBones humanBone) : Quaternion` | De rotatie van de bone in het wereldcoördinatenstelsel, of `nil` als de bone ontbreekt. |
| `GetBonePositionAndRotation(HumanBodyBones humanBone) : Vector3, Quaternion` | Beide waarden, of `nil` als de bone ontbreekt. |

Het type `HumanBodyBones` komt uit de module `UnityEngine`, bijvoorbeeld `UnityEngine.HumanBodyBones.Head`.

### Animator-parameters [#animator-parameters]

| Methode | Beschrijving |
| --- | --- |
| `HasParameter(string parameterName) : bool` | Geeft aan of de Animator van de avatar de opgegeven parameter bevat. |
| `GetParameterAsBool(string parameterName) : bool` | De parameterwaarde als bool, of `nil` als de parameter ontbreekt. |
| `GetParameterAsInt(string parameterName) : int` | De parameterwaarde als int, of `nil` als de parameter ontbreekt. |
| `GetParameterAsFloat(string parameterName) : float` | De parameterwaarde als float, of `nil` als de parameter ontbreekt. |
| `SetParameter(string parameterName, bool/int/float value) : void` | Stelt een parameter in. De opgegeven waarde wordt omgezet naar het daadwerkelijke type van de parameter. |

Voor `SetParameter` gelden dezelfde regels als voor elke andere [schrijfmogelijkheid voor avatarparameters](/avatars/parameter-setters/). Zo zijn [kernparameters](/avatars/animator-parameters/) zoals `MovementX` en `GestureLeft` alleen-lezen en negeert het spel wijzigingen zonder melding. Op de lokale avatar werkt de wijziging hetzelfde als via het menu. Andere spelers ontvangen de gesynchroniseerde parameterwaarden en de Advanced Avatar Settings in het snelmenu en hoofdmenu tonen de nieuwe waarde. Bij de avatar van een andere speler verandert de waarde alleen op de lokale client.

Bij een float-, int- of boolparameter heeft `SetParameter` geen effect als de opgegeven waarde gelijk is aan de waarde die het spel het laatst naar die parameter heeft geschreven. Dit geldt ook als de Animator tussentijds rechtstreeks is gewijzigd (bijvoorbeeld met een setter van `Animator` in Lua). Triggerparameters vormen een uitzondering en worden bij iedere aanroep opnieuw geactiveerd. Gebruik voor dezelfde parameter steeds dezelfde schrijfmogelijkheid als een herhaalde waarde effect moet hebben. Zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/) voor de details.

Elk script kan `SetParameter` aanroepen, ongeacht het contenttype en de eigenaar. Ook wereld- en propscripts kunnen dus parameters op de lokale avatar instellen. Als de schakelaar voor het uitvoeren aanstaat, draait een avatarscript alleen voor de speler die de avatar draagt. Met `AvatarAPI.CurrentAvatar.SetParameter(...)` verandert dan de eigen avatar van die speler en ontvangen de andere spelers de gesynchroniseerde parameterwaarden.

### Avatarafbeelding [#avatar-picture]

De afbeelding moet eerst worden gedownload. Daarom geeft `RequestImage` geen waarde terug en roept de methode de opgegeven functie aan zodra de aanvraag is afgehandeld. Het [voorbeeld met een spelersprofiel en een avatarafbeelding](../examples/player-profile-picture) laat zien hoe dit werkt.

| Methode | Beschrijving |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Vraagt de avatarafbeelding op. Geef `true` mee om een `Texture` te ontvangen in plaats van een `Texture2D`. |
| `callback(texture, avatarId)` | Wordt aangeroepen met de textuur (of `nil` als de download mislukt) en de ID van de avatar. |
