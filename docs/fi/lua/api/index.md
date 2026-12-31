---
title: "Lua-rajapintaviite"
description: "ChilloutVR:n Lua-rajapinnan hakemisto kattaa globaalit muuttujat ja funktiot, tapahtumat, pelin rajapinnat, tallennuksen, sidonnat ja käyttöoikeusmallin."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

Rajapintaviite kattaa kaikki ChilloutVR:n Lua-skriptin käytettävissä olevat kutsut. Tutustu ensin sivuun [Globaalit muuttujat ja funktiot](./globals), jossa kuvataan skriptin käytettävissä olevat toiminnot ilman `require`-kutsua. Sivulla [Tapahtumat](./events) kerrotaan, mitä skriptin funktioita peli kutsuu. Jos kutsu aiheuttaa virheen ja skripti pysähtyy, syy selviää yleensä sivulta [Konteksti ja käyttöoikeudet](./context-and-permissions).

## Skriptin perusteet [#script-basics]

| Sivu | Sisältö |
| --- | --- |
| [Globaalit muuttujat ja funktiot](./globals) | Skriptin valmiit globaalit muuttujat ja funktiot, Bound Objects, moduulit ja vakiokirjasto. |
| [Tapahtumat](./events) | Unityn ja pelin tapahtumafunktiot, käynnistysjärjestys, aikarajat ja virheet. |
| [Lua-skriptin komponentti](./lua-behaviour) | Globaali `Script`-muuttuja ja muiden skriptien funktioiden kutsuminen. |
| [Konteksti ja käyttöoikeudet](./context-and-permissions) | Ketkä pelaajat suorittavat skriptin, mitä skripti saa muuttaa, vain omistajalle sallitut kutsut ja käyttöoikeusvirheet. |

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
| [Sidontaluettelo](./bindings) | Unityn tyyppien toiminta Luassa, pelin rajapintaobjektit, komponenttien haku sekä moduulit `System`, `CVR` ja `TextMeshPro`. |
| [UnityEngine-sidonnat](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI` ja `UnityEngine.UI`. |
| [CCK- ja RCC-sidonnat](./bindings-cck) | `CVR.CCK` ja `RCC`. |
