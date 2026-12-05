---
title: "Lua-skriptaus"
description: "ChilloutVR ajaa avatarien, esineiden ja maailmojen Lua-skriptit muokatulla MoonSharp-tulkilla. Liitä skripti sisältöön CVRLuaClientBehaviour-komponentilla."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR ajaa [Luaa](https://lua.org/about.html) muokatulla [MoonSharp](https://moonsharp.org)-tulkilla. Liitä skripti avatariin, esineeseen tai maailmaan `CVRLuaClientBehaviour`-komponentilla. Jokainen sisällön lataava peliasiakas ajaa skriptin.

Skriptit toimivat vain pelaajilla, jotka ovat valinneet Steamissa joko vakaata julkaisua seuraavan public-scripting-haaran tai public-nightly-haaran. Oletushaara public ei aja Lua- eikä WASM-skriptejä.

## Mitä skripti voi tehdä

Skripti vastaanottaa Unityn kaltaisia tapahtumia (`Start`, `Update`, törmäykset ja muut vastaavat) ja CVR:n pelitapahtumia, kuten pelaajien liittymisen, avatarien latautumisen ja instanssiyhteyden muutokset. Käytössäsi ovat globaalit rajapinnat (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) sekä paikallinen pysyvä tallennus `Storage`-rajapinnan kautta. Voit myös ladata Unityn ja CCK:n tyyppien kääreet kutsulla `require(...)`. Kääreen jokaista jäsentä koskee neljän tekijän käyttöoikeusmalli, joka on kuvattu sivulla [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/).

Skriptit toimivat vain peliasiakkaalla. Jokainen pelaaja ajaa oman kopionsa. Nykyisessä pelin koontiversiossa ei ole Luan verkkomoduulia.

Nimi kirjoitetaan *Lua*. Se on portugalin sana, joka tarkoittaa kuuta. Nimi ei ole lyhenne.

## Aloita tästä

| Sivu | Sisältö |
| --- | --- |
| [Lua-skriptauksen aloittaminen](/lua/getting-started/) | Ota VSCode käyttöön CCK-projektissa. |
| [Ensimmäinen Lua-skriptisi](/lua/hello-world/) | Tee esine, joka tulostaa viestin "Hello, world!", ja lähetä se peliin. |
| [Lua-rajapintaviite](/lua/api/) | Globaalit muuttujat ja funktiot, tapahtumat, sidonnat ja käyttöoikeudet. |
| [Tietoturvaohjeet](/lua/security/) | Mitä tietoja peliasiakkaalla ajettava skripti voi suojata ja missä sen rajat tulevat vastaan. |
| [Skriptien kirjoittaminen tekoälyn avulla](/lua/ai-assisted-authoring/) | Ohjaa kielimallia käyttämään pelissä saatavilla olevia rajapintoja. |

## Esimerkit ja käytännön ohjeet

[Esimerkeissä](/lua/examples/) on kokonaisia skriptejä muun muassa sädetesteihin, pysyvään tallennukseen ja ajonaikaiseen verkon luontiin. [Käytännön ohjeista](/lua/recipes/) löydät lyhyitä koodikatkelmia tavallisiin tehtäviin. Peliversioiden väliset rajapintamuutokset löydät [muutoslokista](/lua/changelog/).
