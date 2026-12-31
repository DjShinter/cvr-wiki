---
title: "SpawnableAPI"
description: "Globalny obiekt SpawnableAPI i obiekt Spawnable udostępniają listy propów, identyfikatory, dane graczy, którzy je przywołali, oraz obrazy propów."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` udostępnia listy propów w instancji. Z każdego obiektu [Spawnable](#spawnable) można odczytać identyfikatory propa, gracza, który go przywołał, i obiekt główny oraz zlecić pobranie jego obrazu. API nie pozwala przywoływać propów, ale skrypt może reagować na ich przywoływanie i usuwanie za pomocą [zdarzeń propów](./events#spawnable-events).

Skrypt propa może usunąć propa, do którego należy. Wczytaj moduł CCK za pomocą `require("CVR.CCK")`, znajdź komponent `CVRSpawnable` propa przez `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` i wywołaj na nim `Delete()`. Na kliencie gracza, który przywołał propa, operacja usuwa go u wszystkich graczy. Na każdym innym kliencie jedynie ukrywa propa dla danego gracza.

## Właściwości statyczne [#static-properties]

| Nazwa | Opis |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Wszystkie propy w instancji. |
| `MySpawnables : List<Spawnable>` | Propy przywołane przez lokalnego gracza. |
| `OthersSpawnables : List<Spawnable>` | Propy przywołane przez innych graczy. |

## Spawnable [#spawnable]

Obiekt `Spawnable` można uzyskać z `SpawnableAPI` lub przez właściwość `Player.Spawnables` obiektu [Player](./player-api#player).

### Właściwości [#properties]

| Właściwość | Opis |
| --- | --- |
| `SpawnableID : string` | Identyfikator zasobu propa. |
| `SpawnableInstanceID : string` | Identyfikator przywołanej instancji, pozwalający rozróżnić kilka kopii tego samego propa. |
| `IsSpawnedByMe : bool` | Określa, czy prop został przywołany przez lokalnego gracza. |
| `Spawner : Player` | Obiekt [Player](./player-api#player) gracza, który przywołał propa. |
| `RootGameObject : GameObject` | Główny obiekt GameObject propa. |
| `RootTransform : Transform` | Komponent Transform obiektu głównego propa. |

Obiekty główne propów innych graczy należą do zawartości zewnętrznej, więc skrypt może je odczytywać, ale nie może ich zmieniać. Regułę opisano na stronie [Kontekst i uprawnienia](./context-and-permissions).

### Obraz propa [#spawnable-picture]

| Metoda | Opis |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Zleca pobranie obrazu propa. Przekaż `true`, aby otrzymać obiekt typu `Texture` zamiast `Texture2D`. |
| `callback(texture, spawnableId)` | Wywołanie z teksturą (lub `nil` w przypadku nieudanego pobierania) oraz identyfikatorem propa. |

Operacja przebiega tak samo jak w [przykładzie ze zdjęciem profilowym gracza i obrazem avatara](../examples/player-profile-picture).
