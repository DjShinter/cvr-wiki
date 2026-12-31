---
title: "SpawnableAPI"
description: "Den globale verdien SpawnableAPI og Spawnable-objektet gir tilgang til lister over propper, ID-er, spilleren som satte ut proppen og bilder."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` lister opp proppene i instansen. Hvert [Spawnable-objekt](#spawnable) gir tilgang til proppens ID-er, spilleren som satte den ut, rotobjektet og en metode for å be om et bilde. API-et kan ikke sette ut propper, men skript kan reagere når propper settes ut eller slettes, med [hendelser for propper](./events#spawnable-events).

Et propskript kan fjerne sin egen prop. Last inn CCK-modulen med `require("CVR.CCK")`, finn proppens `CVRSpawnable`-komponent med `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` og kall `Delete()` på den. På klienten til spilleren som satte ut proppen, slettes den for alle. På andre klienter skjules den bare for den lokale spilleren.

## Statiske egenskaper [#static-properties]

| Navn | Beskrivelse |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Alle propper i instansen. |
| `MySpawnables : List<Spawnable>` | Propper den lokale spilleren har satt ut. |
| `OthersSpawnables : List<Spawnable>` | Propper spillere på andre klienter har satt ut. |

## Spawnable [#spawnable]

Hent et `Spawnable`-objekt fra enten `SpawnableAPI` eller `Player.Spawnables` på et [Player-objekt](./player-api#player).

### Egenskaper [#properties]

| Egenskap | Beskrivelse |
| --- | --- |
| `SpawnableID : string` | Proppens ressurs-ID. |
| `SpawnableInstanceID : string` | ID-en til den utsatte instansen, som skiller flere eksemplarer av samme prop fra hverandre. |
| `IsSpawnedByMe : bool` | Om den lokale spilleren satte ut proppen. |
| `Spawner : Player` | [Spilleren](./player-api#player) som satte ut proppen. |
| `RootGameObject : GameObject` | Proppens GameObject på rotnivå. |
| `RootTransform : Transform` | Transform-komponenten på proppens rotobjekt. |

Rotobjektene til andre spilleres propper regnes som eksternt innhold, så du kan lese dem, men ikke endre dem. [Kontekst og tillatelser](./context-and-permissions) forklarer regelen.

### Bilde av proppen [#spawnable-picture]

| Metode | Beskrivelse |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Ber om et bilde av proppen. Angi `true` for å få en `Texture` i stedet for en `Texture2D`. |
| `callback(texture, spawnableId)` | Kalles med teksturen (eller `nil` hvis nedlastingen mislyktes) og proppens ID. |

Fremgangsmåten er den samme som i [eksemplet med profil- og avatarbilder](../examples/player-profile-picture).
