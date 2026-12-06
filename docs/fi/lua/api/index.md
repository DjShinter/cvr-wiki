---
title: "Lua-rajapintaviite"
description: "ChilloutVR:n Lua-rajapinnan hakemisto kattaa globaalit muuttujat ja funktiot, tapahtumat, pelin rajapinnat, tallennuksen, sidonnat ja käyttöoikeusmallin."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

Rajapintaviite kattaa kaiken, mitä ChilloutVR:n Lua-skripti voi kutsua. Aloita sivulta [Globaalit muuttujat ja funktiot](./globals), jossa kerrotaan, mitkä toiminnot ovat jokaisen skriptin käytettävissä ilman `require`-kutsua. Siirry sitten sivulle [Tapahtumat](./events), jossa kuvataan, mitä skriptin funktioita peli kutsuu. Jos kutsu aiheuttaa odottamattoman poikkeuksen, syy selviää yleensä sivulta [Konteksti ja käyttöoikeudet](./context-and-permissions).

## Skriptin perusteet [#script-basics]

| Sivu | Sisältö |
| --- | --- |
| [Globaalit muuttujat ja funktiot](./globals) | Skriptille valmiiksi rekisteröidyt globaalit muuttujat ja funktiot sekä käytettävissä olevat moduulit ja apufunktiot. |
| [Tapahtumat](./events) | Unityn ja CVR:n tapahtumafunktiot. |
| [Lua-skriptin komponentti](./lua-behaviour) | Globaali `Script`-muuttuja ja toisten skriptien funktioiden kutsuminen. |
| [Konteksti ja käyttöoikeudet](./context-and-permissions) | Neljä tekijää, joiden perusteella kääre tarkistaa jäsentensä käyttöoikeudet. |

## Pelin rajapinnat [#game-apis]

| Sivu | Sisältö |
| --- | --- |
| [PlayerAPI](./player-api) | Pelaajat, ydinparametrit, liikkuminen ja IK-ohjaus. |
| [AvatarAPI](./avatar-api) | Avatarit, luut, Animator-parametrit ja kuvat. |
| [InstancesAPI](./instances-api) | Nykyinen instanssi. |
| [SpawnableAPI](./spawnable-api) | Propit. |
| [WorldAPI](./world-api) | Nykyinen maailma. |
| [DebugAPI](./debug-api) | Ajonaikaiset gizmot. |
| [Tallennus](./storage) | Paikallinen pysyvä tallennus. |

## Sidonnat [#bindings]

| Sivu | Sisältö |
| --- | --- |
| [Sidontaluettelo](./bindings) | Kääreiden toiminta, `_CVRSpecial`, `System`, `CVR` ja `TextMeshPro` sekä komponenttien hakumetodit. |
| [UnityEngine-sidonnat](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` ja `UnityEngine.UI`. |
| [CCK- ja RCC-sidonnat](./bindings-cck) | `CVR.CCK` ja `RCC`. |
