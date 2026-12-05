---
title: "Lua-rajapintaviite"
description: "ChilloutVR:n Lua-rajapinnan hakemisto. Globaalit muuttujat ja funktiot, tapahtumat, pelin rajapinnat, tallennus, sidonnat ja käyttöoikeusmalli."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Täältä löydät kaiken, mitä voit kutsua ChilloutVR:n Lua-skriptistä. Jos olet vasta aloittamassa, katso ensin sivulta [Globaalit muuttujat ja funktiot](./globals), mitä jokainen skripti saa käyttöönsä ilman `require`-kutsua. Katso sitten sivulta [Tapahtumat](./events), mitä funktioita CVR kutsuu skriptissäsi. Jos kutsu aiheuttaa poikkeuksen etkä tiedä miksi, löydät syyn yleensä sivulta [Konteksti ja käyttöoikeudet](./context-and-permissions).

## Skriptin perusteet

| Sivu | Sisältö |
| --- | --- |
| [Globaalit muuttujat ja funktiot](./globals) | Valmiiksi rekisteröidyt globaalit muuttujat ja funktiot, moduulit ja apufunktiot. |
| [Tapahtumat](./events) | Unityn ja CVR:n tapahtumafunktiot. |
| [Lua Behaviour](./lua-behaviour) | Globaali `Script`-muuttuja ja kutsut muihin skripteihin. |
| [Konteksti ja käyttöoikeudet](./context-and-permissions) | Neliosainen käyttöoikeustarkistus, joka tehdään jokaiselle kääritylle jäsenelle. |

## Pelin rajapinnat

| Sivu | Sisältö |
| --- | --- |
| [PlayerAPI](./player-api) | Pelaajat, ydinparametrit, liikkuminen ja IK-ohjaus. |
| [AvatarAPI](./avatar-api) | Avatarit, luut, Animator-parametrit ja kuvat. |
| [InstancesAPI](./instances-api) | Nykyinen instanssi. |
| [SpawnableAPI](./spawnable-api) | Esineet. |
| [WorldAPI](./world-api) | Nykyinen maailma. |
| [DebugAPI](./debug-api) | Ajonaikaiset gizmot. |
| [Tallennus](./storage) | Paikallinen pysyvä tallennus. |

## Sidonnat

| Sivu | Sisältö |
| --- | --- |
| [Sidontaluettelo](./bindings) | Kääreiden toiminta, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro` ja komponenttien hakumetodit. |
| [UnityEngine-sidonnat](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` ja `UnityEngine.UI`. |
| [CCK- ja RCC-sidonnat](./bindings-cck) | `CVR.CCK` ja `RCC`. |
