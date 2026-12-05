---
title: "SpawnableAPI"
description: "Globaali SpawnableAPI-muuttuja ja Spawnable-objekti. Lue esinelistat, esineen tunnisteet ja sen maailmaan tuonut pelaaja tai pyydä esineen kuva."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` listaa instanssin esineet. [Spawnable](#spawnable)-objektista saat esineen tunnisteet, sen maailmaan tuoneen pelaajan ja juuriobjektin. Voit myös pyytää esineen kuvan. Lua-rajapinta ei tarjoa funktioita esineiden tuomiseen tai poistamiseen. Voit reagoida näihin muutoksiin [esineen tapahtumilla](./events#spawnable-events).

## Staattiset ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Kaikki instanssin esineet. |
| `MySpawnables : List<Spawnable>` | Paikallisen pelaajan maailmaan tuomat esineet. |
| `OthersSpawnables : List<Spawnable>` | Muiden pelaajien maailmaan tuomat esineet. |

## Spawnable

Saat `Spawnable`-objektin joko `SpawnableAPI`-rajapinnasta tai lukemalla [Player](./player-api#player)-objektin `Player.Spawnables`-ominaisuuden.

### Ominaisuudet

| Ominaisuus | Kuvaus |
| --- | --- |
| `SpawnableID : string` | Esineen resurssitunniste. |
| `SpawnableInstanceID : string` | Esineen instanssitunniste, jolla erotat saman esineen eri kappaleet toisistaan. |
| `IsSpawnedByMe : bool` | Toiko paikallinen pelaaja esineen maailmaan. |
| `Spawner : Player` | Esineen maailmaan tuoneen pelaajan [Player](./player-api#player)-objekti. |
| `RootGameObject : GameObject` | Esineen GameObject-juuriobjekti. |
| `RootTransform : Transform` | Esineen juuriobjektin Transform. |

Muiden pelaajien esineiden juuriobjektit ovat ulkopuolista sisältöä, joten voit vain lukea niitä. Sääntö kuvataan sivulla [Konteksti ja käyttöoikeudet](./context-and-permissions).

### Esineen kuva

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää esineen kuvan. Anna arvoksi `true`, jos haluat kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. |
| `callback(texture, spawnableId)` | Funktio saa tekstuurin (tai arvon `nil`, jos lataus epäonnistui) ja esineen tunnisteen. |

Pyyntö toimii samalla tavalla kuin esimerkissä [Pelaajaprofiili ja avatarin kuva](../examples/player-profile-picture).
