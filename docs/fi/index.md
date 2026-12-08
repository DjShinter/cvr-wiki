---
title: cvr.wiki
description: Epävirallinen opas ChilloutVR:n sisällöntuottajille CCK-komponenteista ja avatareista WASM- ja Lua-skriptaukseen asti.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki on epävirallinen opas ChilloutVR:n sisällöntuottajille, olipa työn alla avatar, prop, maailma tai skripti. Tiedot on tarkistettu nykyisestä CCK-versiosta (4.0.3) ja pelin nykyisestä buildista. Valitse alta työn aiheeseen sopiva osio.

## Oppaan osiot [#sections]

| Osio | Sisältö |
|---------|--------|
| [ChilloutVR Linuxissa](/linux/) | Ohjeita pelaamiseen ja sisällön tekemiseen Protonilla. Aiheina ovat videosoittimet, yt-dlp-päivityksen jälkeiset toisto-ongelmat, VR ja CCK. |
| [Pelin lokit](/logs/) | Mihin peli kirjoittaa `Player.log`-tiedoston, miten avaat sen ja mitä siitä kannattaa etsiä. Mukana on myös Unity-editorin loki CCK-koontien selvittelyyn. |
| [Avatarit](/avatars/) | Animator-parametrit, käsieleet, korvauspaikat, OSC-kasvojenseuranta, parametrivirrat ja Advanced Avatar Settings -asetusten synkronointi. |
| [CCK-komponentit](/cck/) | Kaikki CCK-komponentit, niiden ominaisuudet, toiminta ajon aikana ja erikoistapaukset. |
| [Lua-skriptaus](/lua/) | MoonSharpin Lua-ajoympäristön globaalit muuttujat ja funktiot, tapahtumat, sidonnat, käyttöoikeudet, esimerkit ja muutosloki. |
| [WASM-skriptaus](/wasm/) | Eristetyn WASM-ajoympäristön rajapintakuvaus, esimerkit, UdonSharpista siirretyt esimerkit ja tarkistin. |

## Lähteet [#sources]

Sivujen tiedot tarkistetaan julkaistuista CCK- ja WASM CCK -paketeista sekä pelin nykyisestä buildista. Tarvittaessa sivun `source:`-kentässä mainitaan käsiteltävä luokka, esimerkiksi `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`, jotta luokan voi etsiä itse.

Sivustolla ei ole sidoksia ChilloutVR:n taustalla olevaan Disconeering LLC -yhtiöön eikä ChilloutVR Team -tiimiin.
