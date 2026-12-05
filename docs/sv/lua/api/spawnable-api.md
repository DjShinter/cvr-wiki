---
title: "SpawnableAPI"
description: "Den globala variabeln SpawnableAPI och objektet Spawnable ger dig listor över props, deras ID:n, vem som spawnade dem och deras bilder."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Med `SpawnableAPI` får du en lista över alla props i instansen. Från varje [Spawnable-objekt](#spawnable) kan du hämta propens ID:n och rotobjekt, se vem som spawnade den och begära dess bild. API:t saknar funktioner för att spawna och ta bort props från Lua. Använd [Spawnable-händelser](./events#spawnable-events) när du vill reagera på att en prop spawnas eller tas bort.

## Statiska egenskaper

| Namn | Beskrivning |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alla props i instansen. |
| `MySpawnables : List<Spawnable>` | Props som den lokala spelaren har spawnat. |
| `OthersSpawnables : List<Spawnable>` | Props som fjärrspelare har spawnat. |

## Spawnable

Du får ett `Spawnable`-objekt från antingen `SpawnableAPI` eller egenskapen `Player.Spawnables` på en [spelare](./player-api#player).

### Egenskaper

| Egenskap | Beskrivning |
| --- | --- |
| `SpawnableID : string` | Propens resurs-ID. |
| `SpawnableInstanceID : string` | ID för den spawnade instansen. Med det skiljer du på flera exemplar av samma prop. |
| `IsSpawnedByMe : bool` | Om den lokala spelaren spawnade propen. |
| `Spawner : Player` | [Spelaren](./player-api#player) som spawnade propen. |
| `RootGameObject : GameObject` | Propens rotobjekt. |
| `RootTransform : Transform` | Rotobjektets transformkomponent. |

Rotobjekten för andra spelares props räknas som externt innehåll. Du har därför skrivskyddad åtkomst till dem. Regeln beskrivs i [Kontext och behörigheter](./context-and-permissions).

### Propbild

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär propens bild. Ange `true` för att få en `Texture` i stället för en `Texture2D`. |
| `callback(texture, spawnableId)` | Anropas med texturen (eller `nil` om hämtningen misslyckades) och propens ID. |

Det fungerar på samma sätt som i [exemplet med profilbild och avatarbild](../examples/player-profile-picture).
