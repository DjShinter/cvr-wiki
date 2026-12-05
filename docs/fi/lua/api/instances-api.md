---
title: "InstancesAPI"
description: "Globaalista InstancesAPI-muuttujasta saat viiveen, yhteyden tilan sekä instanssin tunnisteen, nimen ja yksityisyysasetuksen. Voit myös tarkistaa, onko kyseessä koti-instanssi."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` kertoo, mihin instanssiin olet yhteydessä. Voit lukea viiveen, yhteyden tilan sekä instanssin tunnisteen, nimen ja yksityisyysasetuksen. Näet myös, onko kyseessä koti-instanssisi. Jos haluat reagoida yhteyden muutoksiin, käytä lisäksi [instanssin tapahtumia](./events#instances-events).

## Staattiset ominaisuudet

| Nimi | Kuvaus |
| --- | --- |
| `Ping : int` | Viive pelipalvelimeen. |
| `IsConnected : bool` | Onko paikallinen pelaaja yhteydessä pelipalvelimeen. |
| `IsHomeInstance : bool` | Onko tämä paikallisen pelaajan koti-instanssi. |
| `InstanceID : string` | Nykyisen instanssin tunniste. |
| `InstanceName : string` | Nykyisen instanssin nimi (näyttönimi ja tunniste). |
| `InstancePrivacy : string` | Instanssin yksityisyysasetus merkkijonona. Mahdolliset arvot ovat `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` ja `GroupPublic` (`Invalid`, jos asetusta ei tiedetä). |
