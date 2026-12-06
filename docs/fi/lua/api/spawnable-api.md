---
title: "SpawnableAPI"
description: "Globaali SpawnableAPI-muuttuja ja Spawnable-objekti. Propien luettelot, tunnisteet ja kuvat sekä tieto propin maailmaan tuoneesta pelaajasta."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI` luettelee instanssin propit. [Spawnable](#spawnable)-objektista voi lukea yksittäisen propin tunnisteet ja juuriobjektin sekä tiedon siitä, kuka toi propin maailmaan. Objektilta voi myös pyytää propin kuvan. Lua-rajapinnassa ei ole funktioita propien tuomiseen maailmaan tai niiden poistamiseen, mutta skripti voi reagoida kumpaankin [propien tapahtumien](./events#spawnable-events) kautta.

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Kaikki instanssin esineet. |
| `MySpawnables : List<Spawnable>` | Paikallisen pelaajan maailmaan tuomat esineet. |
| `OthersSpawnables : List<Spawnable>` | Muiden pelaajien maailmaan tuomat esineet. |

## Spawnable [#spawnable]

`Spawnable`-objektit ovat saatavilla joko `SpawnableAPI`-rajapinnan kautta tai [Player](./player-api#player)-objektin `Player.Spawnables`-ominaisuudesta.

### Ominaisuudet [#properties]

| Ominaisuus | Kuvaus |
| --- | --- |
| `SpawnableID : string` | Esineen resurssitunniste. |
| `SpawnableInstanceID : string` | Esineen instanssitunniste, jolla erotat saman esineen eri kappaleet toisistaan. |
| `IsSpawnedByMe : bool` | Toiko paikallinen pelaaja esineen maailmaan. |
| `Spawner : Player` | Esineen maailmaan tuoneen pelaajan [Player](./player-api#player)-objekti. |
| `RootGameObject : GameObject` | Esineen GameObject-juuriobjekti. |
| `RootTransform : Transform` | Esineen juuriobjektin Transform. |

Peli käsittelee muiden pelaajien propien juuriobjekteja ulkopuolisena sisältönä. Skripti voi siksi lukea juuriobjektien tietoja, mutta ei muuttaa niitä. Sääntö kuvataan sivulla [Konteksti ja käyttöoikeudet](./context-and-permissions).

### Propin kuva [#spawnable-picture]

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää esineen kuvan. Anna arvoksi `true`, jos haluat kuvan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. |
| `callback(texture, spawnableId)` | Funktio saa tekstuurin (tai arvon `nil`, jos lataus epäonnistui) ja esineen tunnisteen. |

Kuva pyydetään samalla tavalla kuin esimerkissä [Pelaajan profiilikuva ja avatarin kuva](../examples/player-profile-picture).
