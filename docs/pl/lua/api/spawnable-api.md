---
title: "SpawnableAPI"
description: "Listy propów w globalnym obiekcie SpawnableAPI oraz dane dostępne w obiekcie Spawnable, w tym identyfikatory, obraz i informacje o graczu, który przywołał propa."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` udostępnia listy propów obecnych w instancji. Każdy obiekt [Spawnable](#spawnable) pozwala odczytać identyfikatory propa, ustalić, kto go przywołał, uzyskać dostęp do jego obiektu głównego i zlecić pobranie obrazu. API Lua nie zawiera funkcji do przywoływania ani usuwania propów. Na obie operacje można jednak reagować za pomocą [zdarzeń propów](./events#spawnable-events).

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Lista wszystkich propów w instancji. |
| `MySpawnables : List<Spawnable>` | Lista propów przywołanych przez lokalnego gracza. |
| `OthersSpawnables : List<Spawnable>` | Lista propów przywołanych przez innych graczy. |

## Spawnable [#spawnable]

Obiekt `Spawnable` można pobrać przez `SpawnableAPI` lub z właściwości `Player.Spawnables` obiektu [Player](./player-api#player).

### Właściwości [#properties]

| Właściwość | Opis |
| --- | --- |
| `SpawnableID : string` | Identyfikator zasobu propa. |
| `SpawnableInstanceID : string` | Identyfikator przywołanej instancji, który pozwala odróżnić poszczególne kopie tego samego propa. |
| `IsSpawnedByMe : bool` | Wskazuje, czy prop został przywołany przez lokalnego gracza. |
| `Spawner : Player` | Gracz, który przywołał propa, reprezentowany przez obiekt [Player](./player-api#player). |
| `RootGameObject : GameObject` | Obiekt główny propa, typu GameObject. |
| `RootTransform : Transform` | Komponent Transform obiektu głównego propa. |

Obiekty główne propów innych graczy należą do zawartości zewnętrznej, dlatego skrypt ma do nich dostęp tylko do odczytu. Regułę tę opisano na stronie [Kontekst i uprawnienia](./context-and-permissions).

### Obraz propa [#spawnable-picture]

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Zleca pobranie obrazu propa. Przekaż `true`, aby otrzymać obiekt typu `Texture` zamiast `Texture2D`. |
| `callback(texture, spawnableId)` | Funkcja obsługi otrzymuje teksturę (lub `nil`, jeśli pobieranie się nie powiedzie) oraz identyfikator propa. |

Pobieranie przebiega tak samo jak w [przykładzie ze zdjęciem profilowym gracza i obrazem avatara](../examples/player-profile-picture).
