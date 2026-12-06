---
title: "Lua-skriptaus"
description: "ChilloutVR suorittaa CVRLuaClientBehaviour-komponentilla avatareihin, propeihin ja maailmoihin liitetyt Lua-skriptit muokatulla MoonSharp-tulkilla."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR suorittaa [Lua](https://lua.org/about.html)-skriptit muokatulla [MoonSharp](https://moonsharp.org)-tulkilla. Liitä skripti avatariin, propiin tai maailmaan `CVRLuaClientBehaviour`-komponentilla, jolloin jokainen sisällön lataava peliasiakas suorittaa skriptin.

Skriptejä suoritetaan vain, jos pelaaja on ottanut Steamissa käyttöön haaran public-scripting tai public-nightly. Näistä public-scripting seuraa vakaata julkaisua. Steamin oletushaarassa public Lua- ja WASM-skriptejä ei suoriteta.

## Skriptien toiminnot ja rajapinnat [#what-a-script-can-do]

Skripti saa Unityn tapaan esimerkiksi `Start`- ja `Update`-tapahtumia sekä törmäystapahtumia. CVR välittää skriptille myös pelitapahtumia esimerkiksi silloin, kun pelaaja liittyy instanssiin, avatar latautuu tai yhteys instanssiin muuttuu. Skriptin käytettävissä ovat globaalit rajapinnat (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) ja `Storage`-rajapinnan kautta paikallinen pysyvä tallennus. Unityn ja CCK:n tyypit voi ladata kääreinä kutsulla `require(...)`. Kääreiden jokaisen jäsenen käyttöä ohjaa neljän tekijän käyttöoikeusmalli, joka kuvataan sivulla [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/).

Skriptit toimivat vain peliasiakkailla, joista jokainen suorittaa skriptistä oman kopionsa. Pelin nykyisessä buildissa ei ole Luan verkkomoduulia.

Nimi kirjoitetaan *Lua*, ja se tarkoittaa portugaliksi kuuta. Kyseessä ei ole lyhenne.

## Käyttöönotto ja viiteaineisto [#start-here]

| Sivu | Sisältö |
| --- | --- |
| [Lua-skriptauksen aloittaminen](/lua/getting-started/) | Ota VSCode käyttöön CCK-projektissa. |
| [Ensimmäinen Lua-skriptisi](/lua/hello-world/) | Tee esine, joka tulostaa viestin "Hello, world!", ja lähetä se peliin. |
| [Lua-rajapintaviite](/lua/api/) | Globaalit muuttujat ja funktiot, tapahtumat, sidonnat ja käyttöoikeudet. |
| [Tietoturvaohjeet](/lua/security/) | Mitä tietoja peliasiakkaalla ajettava skripti voi suojata ja missä sen rajat tulevat vastaan. |
| [Skriptien kirjoittaminen tekoälyn avulla](/lua/ai-assisted-authoring/) | Ohjaa kielimallia käyttämään pelissä saatavilla olevia rajapintoja. |

## Esimerkit ja käytännön ohjeet [#examples-and-recipes]

[Esimerkeissä](/lua/examples/) on kokonaisia skriptejä esimerkiksi sädetesteihin, pysyvään tallennukseen ja ajonaikaiseen meshin luontiin, ja [käytännön ohjeissa](/lua/recipes/) on lyhyitä koodikatkelmia yleisiin tehtäviin. Peliversioiden väliset rajapintamuutokset on koottu [muutoslokiin](/lua/changelog/).
