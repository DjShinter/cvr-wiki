---
title: "SpawnableAPI"
description: "Den globala variabeln SpawnableAPI listar props, och ett objekt av typen Spawnable ger tillgång till propens ID:n och bild samt uppgift om vem som spawnade propen."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` listar props i instansen. Via ett [Spawnable-objekt](#spawnable) går det att läsa propens ID:n, komma åt rotobjektet, se vem som spawnade propen och begära dess bild. API:t saknar funktioner för att spawna eller ta bort props från Lua, men skript kan reagera på båda åtgärderna via [prophändelserna](./events#spawnable-events).

## Statiska egenskaper [#static-properties]

| Namn | Beskrivning |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alla props i instansen. |
| `MySpawnables : List<Spawnable>` | De props som den lokala spelaren har spawnat. |
| `OthersSpawnables : List<Spawnable>` | De props som andra spelare har spawnat. |

## Spawnable [#spawnable]

Ett `Spawnable`-objekt kan hämtas via `SpawnableAPI` eller via [spelarobjektets](./player-api#player) egenskap `Player.Spawnables`.

### Egenskaper [#properties]

| Egenskap | Beskrivning |
| --- | --- |
| `SpawnableID : string` | Propens resurs-ID. |
| `SpawnableInstanceID : string` | ID:t för den spawnade instansen, som skiljer den från andra exemplar av samma prop. |
| `IsSpawnedByMe : bool` | Om propen spawnades av den lokala spelaren. |
| `Spawner : Player` | [Spelaren](./player-api#player) som spawnade propen. |
| `RootGameObject : GameObject` | Det GameObject som utgör propens rotobjekt. |
| `RootTransform : Transform` | Komponenten Transform på propens rotobjekt. |

Rotobjekten för andra spelares props räknas som externt innehåll, så skript har bara läsåtkomst till dem. Regeln beskrivs under [Kontext och behörigheter](./context-and-permissions).

### Propbild [#spawnable-picture]

| Metod | Beskrivning |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Begär propens bild. Om det andra argumentet är `true` får återanropet en `Texture` i stället för en `Texture2D`. |
| `callback(texture, spawnableId)` | Tar emot texturen och propens ID. Om hämtningen misslyckas skickas `nil` i stället för texturen. |

Bildhämtningen fungerar på samma sätt som i [exemplet med profilbild och avatarbild](../examples/player-profile-picture).
