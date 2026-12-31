---
title: "Lua-skriptiesimerkkejä"
description: "Kokonaisia esimerkkiskriptejä ChilloutVR:n Lua-skriptaukseen sekä kunkin sisältötyyppi, käyttöönotto ja testausohjeet."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

Jokaisessa esimerkissä on kokonainen skripti `CVR Lua ClientBehaviour` -komponentille, käyttöönotto-ohjeet ja kuvaus siitä, mitä testatessa pitäisi tapahtua. Esimerkit on kirjoitettu tiettyä sisältötyyppiä varten, sillä skriptin toimintamahdollisuudet riippuvat siitä, kuuluuko se avatariin, propiin vai maailmaan (syy kuvataan sivulla [Konteksti ja käyttöoikeudet](/lua/api/context-and-permissions/)). Tarkista siksi esimerkin ohjeet ennen skriptin käyttöä muussa sisällössä.

| Esimerkki | Sisältö | Mitä skripti tekee |
|---------|---------|--------------|
| [Hassu kuutio](/lua/examples/funny-cube/) | Prop | Pyörittää propia satunnaisen akselin ympäri ja siirtää sitä. |
| [GameObject pois käytöstä koti-instanssissa](/lua/examples/instances-disable-go-in-home/) | Mikä tahansa | Piilottaa objektin, kun pelaaja on koti-instanssissaan. |
| [Teleporttaus vedestä](/lua/examples/player-teleport-away-from-water/) | Maailma | Teleporttaa pelaajan, kun tämä on kokonaan veden alla. |
| [Sinkaisu kahdella peukulla](/lua/examples/player-thumbs-up-launch/) | Maailma | Sinkauttaa pelaajan ylöspäin, kun molemmat peukalot osoittavat ylös. |
| [Sädetesti katselupisteestä](/lua/examples/viewpoint-raycast/) | Avatar | Tekee sädetestin avatarin käyttäjän katselupisteestä. |
| [Pelaajaprofiili ja avatarin kuva](/lua/examples/player-profile-picture/) | Mikä tahansa | Näyttää paikallisen pelaajan profiilikuvan ja avatarin kuvan kahdella tasopinnalla. |
| [Pysyvä tallennus](/lua/examples/persistence/) | Maailma | Tallentaa ja lataa asetuksia ja etenemistietoja pelaajan tietokoneella. |
| [Ajonaikainen meshin luonti (hyllyvä kuutio)](/lua/examples/runtime-mesh-gen/) | Maailma | Luo ja animoi meshin koodilla. |
| [Omien tapahtumien lähettäminen skriptille](/lua/examples/sending-events-to-a-script/) | Mikä tahansa | Kutsuu toisen skriptin funktiota. |

Testaa esimerkkejä lähettämällä sisältö peliin CCK:lla ja lataamalla se pelissä public-scripting- tai public-nightly-haarassa. Skriptin `print`-tulosteet ja virheet näkyvät päävalikon Lua-konsolissa ja tiedostossa `Player.log`. Virheeseen pysähtynyt skripti pysyy pysähtyneenä, kunnes prop tuodaan uudelleen maailmaan, avatar ladataan uudelleen tai pelaaja liittyy maailmaan uudelleen.
