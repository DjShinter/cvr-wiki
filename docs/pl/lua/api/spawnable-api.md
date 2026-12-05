---
title: "SpawnableAPI"
description: "Globalny obiekt SpawnableAPI i obiekt Spawnable. Listy rekwizytów, ich identyfikatory, obrazy oraz gracze, którzy je przywołali."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

Za pomocą `SpawnableAPI` pobierzesz listę rekwizytów w instancji. Z każdego obiektu [Spawnable](#spawnable) odczytasz identyfikatory rekwizytu, gracza, który go przywołał, i główny obiekt. Możesz też poprosić o pobranie jego obrazu. API Lua nie udostępnia funkcji przywoływania ani usuwania rekwizytów, ale na oba zdarzenia możesz reagować przez [zdarzenia rekwizytów](./events#spawnable-events).

## Właściwości statyczne

| Nazwa | Opis |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Wszystkie rekwizyty w instancji. |
| `MySpawnables : List<Spawnable>` | Rekwizyty przywołane przez lokalnego gracza. |
| `OthersSpawnables : List<Spawnable>` | Rekwizyty przywołane przez pozostałych graczy. |

## Spawnable

Obiekt `Spawnable` pobierzesz z `SpawnableAPI` albo przez właściwość `Player.Spawnables` obiektu [Player](./player-api#player).

### Właściwości

| Właściwość | Opis |
| --- | --- |
| `SpawnableID : string` | Identyfikator zasobu rekwizytu. |
| `SpawnableInstanceID : string` | Identyfikator przywołanej instancji. Pozwala odróżnić od siebie kopie tego samego rekwizytu. |
| `IsSpawnedByMe : bool` | Czy rekwizyt został przywołany przez lokalnego gracza. |
| `Spawner : Player` | Obiekt [Player](./player-api#player) gracza, który przywołał rekwizyt. |
| `RootGameObject : GameObject` | Główny obiekt GameObject rekwizytu. |
| `RootTransform : Transform` | Komponent Transform głównego obiektu rekwizytu. |

Główne obiekty rekwizytów innych graczy są traktowane jako zawartość zewnętrzna, więc masz do nich dostęp tylko do odczytu. Tę regułę opisano na stronie [Kontekst i uprawnienia](./context-and-permissions).

### Obraz rekwizytu

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Żąda pobrania obrazu rekwizytu. Przekaż `true`, jeśli chcesz otrzymać `Texture` zamiast `Texture2D`. |
| `callback(texture, spawnableId)` | Funkcja otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiodło) oraz identyfikator rekwizytu. |

Działa to tak samo jak w [przykładzie ze zdjęciem profilowym gracza i obrazem awatara](../examples/player-profile-picture).
