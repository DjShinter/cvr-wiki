---
title: "InstancesAPI"
description: "Globaali InstancesAPI-muuttuja kertoo viiveen, yhteyden tilan, instanssin tunnisteen, nimen ja yksityisyysasetuksen sekä sen, onko kyseessä koti-instanssi."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI` kertoo yhteyden viiveen ja tilan sekä sen, onko nykyinen instanssi paikallisen pelaajan koti-instanssi. Rajapinnasta voi lukea myös instanssin tunnisteen, nimen ja yksityisyysasetuksen. Käsittele yhteyden muutokset [instanssin yhteystapahtumien](./events#instances-events) avulla.

## Staattiset ominaisuudet [#static-properties]

| Nimi | Kuvaus |
| --- | --- |
| `Ping : int` | Pelipalvelinyhteyden viive. |
| `IsConnected : bool` | Tieto siitä, onko paikallinen pelaaja yhteydessä pelipalvelimeen. |
| `IsHomeInstance : bool` | Ilmaisee, onko nykyinen instanssi paikallisen pelaajan koti-instanssi. |
| `InstanceID : string` | Nykyisen instanssin tunniste. |
| `InstanceName : string` | Nykyisen instanssin nimi, joka sisältää näyttönimen ja tunnisteen. |
| `InstancePrivacy : string` | Instanssin yksityisyysasetus merkkijonona. Arvo on `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus` tai `GroupPublic` (`Invalid`, jos asetus ei ole tiedossa). |
