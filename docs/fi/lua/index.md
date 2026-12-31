---
title: "Lua-skriptaus"
description: "ChilloutVR suorittaa avatareihin, propeihin ja maailmoihin CVR Lua ClientBehaviour -komponentilla liitetyt Lua-skriptit muokatulla MoonSharp-tulkilla."
tags: [lua, overview]
sourceHash: "3cf935876c5e"
---

ChilloutVR suorittaa [Lua](https://lua.org/about.html)-skriptit muokatulla [MoonSharp](https://www.moonsharp.org/)-tulkilla. Kirjoita `.lua`-tiedosto, liitä se avatariin, propiin tai maailmaan `CVR Lua ClientBehaviour` -komponentilla ja lähetä sisältö peliin CCK:n avulla. Lua soveltuu pieniin pelaajiin ja tapahtumiin reagoiviin toimintoihin, kuten oveen, joka avautuu omistajalleen, pelaajaa seuraavaan propiin tai asetuksen muistavaan maailmaan.

## Skriptien suoritus [#where-scripts-run]

Skriptejä suoritetaan vain, jos pelaaja on ottanut Steamissa käyttöön haaran public-scripting tai public-nightly. Näistä public-scripting seuraa vakaata julkaisua. Oletushaara public poistaa Lua-komponentit kaikesta sisällöstä, joten varmista, että sisältö toimii myös ilman skriptiä.

Jokaisen pelaajan tietokone suorittaa skriptistä oman kopionsa. Pelin nykyisessä buildissa ei ole Luan verkkoliikenteen tukea, joten eri tietokoneilla toimivat kopiot eivät voi viestiä keskenään. Skriptin suorittavat pelaajat määräytyvät sisältötyypin mukaan.

| Sisältö | Skriptin suorittajat |
| --- | --- |
| Avatar | Oletuksena vain avatarin käyttäjä. Poista komponentin valinta "Run only for Avatar's Wearer" käytöstä, jolloin skripti suoritetaan jokaisella avatarin lataavalla peliasiakkaalla. |
| Prop | Oletuksena vain propin maailmaan tuonut pelaaja. Poista valinta "Run only for Prop's Spawner" käytöstä, jolloin skripti suoritetaan jokaisella propin lataavalla peliasiakkaalla. |
| Maailma | Kaikki maailmassa olevat pelaajat. |

Pelaajat voivat myös estää avatarien ja propien skriptit sisältösuodattimen asetuksissa olevalla Scripts-suodattimella. Oletuksena skriptejä suoritetaan vain ystävien käyttämissä avatareissa ja maailmaan tuomissa propeissa sekä pelaajan omassa sisällössä. Maailmaskriptejä ei voi estää tällä tavalla. Katso tarkemmat tiedot sivulta [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/).

## Skriptien toiminnot ja rajapinnat [#what-a-script-can-do]

Skriptissä määritellään funktioita, joita peli kutsuu Unity-tapahtumissa, kuten `Start`- ja `Update`-tapahtumissa ja törmäyksissä, sekä pelitapahtumissa, kuten pelaajan liittyessä instanssiin, avatarin latautuessa tai instanssin yhteyden muuttuessa. Funktioissa voi käyttää globaaleja pelin rajapintoja (`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`), paikallista pysyvää tallennusta `Storage`-rajapinnan kautta sekä Unityn ja CCK:n tyyppejä, jotka ladataan kutsulla `require(...)`.

Skripti voi lukea lähes mitä tahansa skenessä. Se voi asettaa vain omaan sisältöönsä kuuluvien objektien ominaisuuksia. Sama rajoitus koskee useimpia tilaa muuttavia metodeja, mutta muutamat toiminnot toimivat myös muussa sisällössä, esimerkiksi `AudioSource.Play`, `Rigidbody.AddForce`, materiaalin muuttaminen ominaisuuden `renderer.material` kautta ja toisen skriptin kutsuminen. Jotkin kutsut toimivat vain sisällön omistajalle tai tietyssä sisältötyypissä. Jos kutsua ei sallita, syntyy virhe, joka pysäyttää skriptin. Pelaajalle ei näytetä siitä ilmoitusta, mutta virhe löytyy pelin lokista tai päävalikon Lua-konsolista.

Skripti ei voi siepata virheitä, koska `pcall` ja `xpcall` eivät ole käytettävissä. Tarkista siis arvot (esimerkiksi funktiolla `IsValid`) ennen niiden käyttöä. Pysäytetty skripti pysyy pysäytettynä, kunnes sisältö ladataan uudelleen. Tulkki noudattaa Lua 5.2 -versiota, joten käytä Lua 5.3:n bittikohtaisten operaattorien sijaan `bit32`-kirjastoa. Käytettävissä oleva standardikirjasto on lueteltu sivulla [Globaalit muuttujat ja funktiot](/lua/api/globals#standard-library).

Nimi kirjoitetaan *Lua*, ja se tarkoittaa portugaliksi kuuta. Kyseessä ei ole lyhenne.

## Käyttöönotto ja viiteaineisto [#start-here]

| Sivu | Sisältö |
| --- | --- |
| [Lua-skriptauksen käyttöönotto](/lua/getting-started/) | VSCoden käyttöönotto CCK-projektissa. |
| [Ensimmäinen Lua-skripti](/lua/hello-world/) | Viestin "Hello, world!" tulostavan propin skriptin kirjoittaminen, lähettäminen ja testaus. |
| [Lua-rajapintaviite](/lua/api/) | Globaalit muuttujat ja funktiot, tapahtumat, pelin rajapinnat, sidonnat ja käyttöoikeudet. |
| [Tietoturvaohjeet](/lua/security/) | Peliasiakkaalla suoritettavan skriptin suojausmahdollisuudet ja niiden rajat. |
| [Skriptien kirjoittaminen tekoälyn avulla](/lua/ai-assisted-authoring/) | Kielimallin tuottamien skriptien rajaaminen todellisiin rajapintoihin. |

## Esimerkit ja käytännön ohjeet [#examples-and-recipes]

[Esimerkeissä](/lua/examples/) on kokonaisia skriptejä käyttöönotto-ohjeineen esimerkiksi sädetesteihin, pysyvään tallennukseen ja ajonaikaiseen meshin luontiin. [Käytännön ohjeissa](/lua/recipes/) on lyhyitä koodikatkelmia yleisiin tehtäviin. Peliversioiden väliset rajapintamuutokset on lueteltu [muutoslokissa](/lua/changelog/).
