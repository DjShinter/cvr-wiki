---
title: "SpawnableAPI"
description: "Den globala variabeln SpawnableAPI och objektet Spawnable ger tillgång till proplistor, propens identitet och bild samt spelaren som spawnade propen."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` listar instansens props. Varje [Spawnable-objekt](#spawnable) ger tillgång till propens ID:n, spelaren som spawnade propen och rotobjektet samt möjlighet att begära propens bild. Det går inte att spawna props via API:t, men skriptet kan reagera när props spawnas eller tas bort via [prophändelser](./events#spawnable-events).

Ett propskript kan ta bort den egna propen. Läs in CCK-modulen med `require("CVR.CCK")`, hitta propens komponent `CVRSpawnable` med `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` och anropa `Delete()` på komponenten. På klienten som spawnade propen tas den bort för alla. På andra klienter döljs propen bara för den lokala spelaren.

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Samtliga props i instansen. |
| `MySpawnables : List<Spawnable>` | Props som den lokala spelaren har spawnat. |
| `OthersSpawnables : List<Spawnable>` | Props som andra spelare har spawnat. |

## Spawnable [#spawnable]

Ett objekt av typen `Spawnable` hämtas från `SpawnableAPI` eller via `Player.Spawnables` på ett [spelarobjekt](./player-api#player).

### Egenskaper [#properties]

| Egenskap | Beskrivning |
| --- | --- |
| `SpawnableID : string` | Propens resurs-ID. |
| `SpawnableInstanceID : string` | ID för den spawnade instansen, som skiljer olika exemplar av samma prop åt. |
| `IsSpawnedByMe : bool` | Om den lokala spelaren spawnade propen. |
| `Spawner : Player` | [Spelaren](./player-api#player) som spawnade propen. |
| `RootGameObject : GameObject` | GameObject som utgör propens rotobjekt. |
| `RootTransform : Transform` | Transform-komponenten på propens rotobjekt. |

Andra spelares props har rotobjekt som räknas som externt innehåll, så skriptet har bara läsåtkomst till dem. Regeln beskrivs under [Kontext och behörigheter](./context-and-permissions).

### Propbild [#spawnable-picture]

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär propens bild. Ange `true` för att få en `Texture` i stället för en `Texture2D`. |
| `callback(texture, spawnableId)` | Anropas med texturen (eller `nil` om hämtningen misslyckas) och propens ID. |

Bildhämtningen fungerar på samma sätt som i [exemplet med profilbild och avatarbild](../examples/player-profile-picture).
