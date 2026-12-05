---
title: cvr.wiki
description: Epävirallinen opas ChilloutVR-sisällön tekemiseen CCK-komponenteista ja avatareista WASM- ja Lua-skriptaukseen.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki on epävirallinen opas sinulle, joka teet ChilloutVR:ään avatareja, esineitä, maailmoja tai skriptejä. Sivujen tiedot on tarkistettu nykyisellä CCK-versiolla (4.0.3) ja pelin nykyisellä koontiversiolla. Valitse osio sen mukaan, mitä olet tekemässä.

## Osiot

| Osio | Sisältö |
|---------|--------|
| [ChilloutVR Linuxissa](/linux/) | Ohjeita pelaamiseen ja sisällön tekemiseen Protonilla. Aiheina ovat videosoittimet, yt-dlp-päivityksen jälkeiset toisto-ongelmat, VR ja CCK. |
| [Pelin lokit](/logs/) | Mihin peli kirjoittaa `Player.log`-tiedoston, miten avaat sen ja mitä siitä kannattaa etsiä. Mukana on myös Unity-editorin loki CCK-koontien selvittelyyn. |
| [Avatarit](/avatars/) | Animator-parametrit, käsieleet, korvauspaikat, OSC-kasvojenseuranta, parametrivirrat ja Advanced Avatar Settings -asetusten synkronointi. |
| [CCK-komponentit](/cck/) | Kaikki CCK-komponentit, niiden ominaisuudet, toiminta ajon aikana ja erikoistapaukset. |
| [Lua-skriptaus](/lua/) | MoonSharpin Lua-ajoympäristön globaalit muuttujat ja funktiot, tapahtumat, sidonnat, käyttöoikeudet, esimerkit ja muutosloki. |
| [WASM-skriptaus](/wasm/) | Eristetyn WASM-ajoympäristön rajapintakuvaus, esimerkit, UdonSharpista siirretyt esimerkit ja tarkistin. |

## Lähteet

Sivujen tiedot on tarkistettu julkaistuista CCK- ja WASM CCK -paketeista sekä pelin nykyisestä koontiversiosta. Kun se helpottaa tiedon tarkistamista, sivun `source:`-kentässä lukee käsiteltävän luokan nimi, esimerkiksi `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`. Näin voit etsiä luokan itse.

Sivustolla ei ole yhteyttä Alpha Blend Interactiveen.
