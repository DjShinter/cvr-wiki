---
title: "SpawnableAPI"
description: "Globaali SpawnableAPI-muuttuja ja Spawnable-objekti. Propien luettelot, tunnisteet, kuvat ja tieto propin maailmaan tuoneesta pelaajasta."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI` luettelee instanssin propit. Kukin [Spawnable](#spawnable)-objekti tarjoaa propin tunnisteet, sen maailmaan tuoneen pelaajan, juuriobjektin ja mahdollisuuden pyytää propin kuva. Rajapinnalla ei voi tuoda propeja maailmaan, mutta niiden tuomiseen ja poistamiseen voi reagoida [propien tapahtumien](./events#spawnable-events) kautta.

Propin skripti voi poistaa oman propinsa. Lataa CCK-moduuli kutsulla `require("CVR.CCK")`, etsi propin `CVRSpawnable`-komponentti kutsulla `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")` ja kutsu komponentin metodia `Delete()`. Kun kutsu tehdään propin maailmaan tuoneen pelaajan peliasiakkaassa, prop poistuu kaikilta. Muissa peliasiakkaissa kutsu piilottaa propin vain kyseiseltä pelaajalta.

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | Kaikki instanssin propit. |
| `MySpawnables : List<Spawnable>` | Paikallisen pelaajan maailmaan tuomat propit. |
| `OthersSpawnables : List<Spawnable>` | Muiden pelaajien maailmaan tuomat propit. |

## Spawnable [#spawnable]

`Spawnable`-objektin saa joko `SpawnableAPI`-rajapinnasta tai [Player](./player-api#player)-objektin ominaisuudesta `Player.Spawnables`.

### Ominaisuudet [#properties]

| Ominaisuus | Kuvaus |
| --- | --- |
| `SpawnableID : string` | Propin resurssitunniste. |
| `SpawnableInstanceID : string` | Maailmaan tuodun propin instanssitunniste, joka erottaa saman propin eri kappaleet toisistaan. |
| `IsSpawnedByMe : bool` | Toiko paikallinen pelaaja propin maailmaan. |
| `Spawner : Player` | Propin maailmaan tuoneen pelaajan [Player](./player-api#player)-objekti. |
| `RootGameObject : GameObject` | Propin GameObject-juuriobjekti. |
| `RootTransform : Transform` | Propin juuriobjektin Transform. |

Muiden pelaajien propien juuriobjektit kuuluvat ulkopuoliseen sisältöön, joten skripti voi lukea niiden tietoja mutta ei muuttaa niitä. Sääntö kuvataan sivulla [Konteksti ja käyttöoikeudet](./context-and-permissions).

### Propin kuva [#spawnable-picture]

| Metodi | Kuvaus |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | Pyytää propin kuvan. Anna argumentiksi `true`, jotta kuva saadaan `Texture`-tyyppisenä `Texture2D`-tyypin sijaan. |
| `callback(texture, spawnableId)` | Funktiota kutsutaan tekstuurilla (tai arvolla `nil`, jos lataus epäonnistui) ja propin tunnisteella. |

Kuvan pyytäminen toimii samoin kuin esimerkissä [Pelaajan profiilikuva ja avatarin kuva](../examples/player-profile-picture).
