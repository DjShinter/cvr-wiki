---
title: "Storage"
description: "Globaali Storage-muuttuja tarjoaa kullekin sisällölle julkisen JSON-tallennustilan ja salatun yksityisen tallennustilan paikallisen pelaajan tietokoneella sekä lukuoikeuden muiden sisältöjen julkisiin tallennustiloihin."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

`Storage` mahdollistaa esimerkiksi asetusten, ennätyspisteiden tai maailmassa etenemisen tallentamisen pelikertojen välillä. `Storage.Public` ja `Storage.Private` ovat avain-arvopareja sisältäviä tallennustiloja, joita peli ylläpitää kyseiselle avatarille, propille tai maailmalle paikallisen pelaajan tietokoneella. Vain sisällön omistaja voi kirjoittaa niihin. Peli kirjoittaa muutokset levylle automaattisesti, joten erillistä `Save()`-metodia ei ole.

## Tallennustilan toiminta [#how-storage-works]

Jokaisen pelaajan tietokoneella on omat tiedostot, eikä tietoja jaeta verkon kautta. Tallennustila kuuluu paikalliselle käyttäjälle ja yhdelle resurssitunnisteelle, joten kullakin pelaajalla on oma kopionsa sisällön tiedoista. Huomioi tämä avatareissa ja propeissa, joiden suoritusvalinta on pois päältä. Toisen pelaajan avatarin skripti lukee kyseisen avatarin tiedot paikallisen pelaajan tiedostosta.

Tiedostot ovat pelin tietokansiossa, joka Windowsissa on `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`, polussa `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`. Julkinen tallennustila on tiedostossa `public.json` ja yksityinen tiedostossa `private.dat`. Skriptistä saa tiedoston koko polun ominaisuudella `Storage.Public.Path`.

| Sisältö | Tallennustilan kokoraja |
| --- | --- |
| Avatar | 100 KiB (102400 tavua) |
| Prop | 100 KiB (102400 tavua) |
| Maailma | 4 MiB (4194304 tavua) |

Kokorajaan lasketaan vain skriptin tallentamat tiedot. Tiedoston otsakkeita ja salauksen vaatimaa lisätilaa ei lasketa mukaan.

### Tallentaminen [#saving]

Muutokset säilyvät muistissa, kunnes peli kirjoittaa ne levylle. Peli tarkistaa muutokset viiden sekunnin välein ja kirjoittaa muuttuneen tallennustilan levylle enintään kerran 30 sekunnissa. Peli kirjoittaa tiedot myös, kun viimeinen tallennustilaa käyttävä skripti poistuu käytöstä (prop poistetaan, avatar vaihtuu tai maailmasta poistutaan) ja kun peli suljetaan. Jos peli kaatuu, viimeisen kirjoituskerran jälkeen tehdyt muutokset menetetään.

### Käyttöoikeudet [#who-can-do-what]

| Toiminto | Milloin sallittu |
| --- | --- |
| `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` kohteessa `Storage.Public` | Aina. |
| `Set*` ja `Clear()` kummassakin tallennustilassa | Paikallinen pelaaja omistaa sisällön (kaikki maailmaskriptit, oma avatar tai oma prop). |
| Kaikki kohteen `Storage.Private` toiminnot, myös lukeminen | Sama sääntö, vain omistajalle. Toisen pelaajan avatarissa tai propissa jo kohteen `Storage.Private` lukeminen aiheuttaa virheen. |
| `Storage.GetPublicStorage(...)` | Aina. |

Kun suoritusvalinta on päällä, vain omistaja suorittaa avatarin tai propin skriptin, joten näillä rajoituksilla on vaikutusta vasta, kun valinta poistetaan käytöstä. Suoritusvalinta kuvataan sivulla [Konteksti ja käyttöoikeudet](./context-and-permissions).

## Globaali Storage-muuttuja [#storage-global]

| Jäsen | Kuvaus |
| --- | --- |
| `Storage.Public` | [Julkinen tallennustila](#public-bin). |
| `Storage.Private` | [Yksityinen tallennustila](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Muun sisällön [vain luettavissa oleva julkinen tallennustila](#read-only-public-bin). |

## Tallennustilan jäsenet [#bin-members]

Kummassakin tallennustilassa on samat jäsenet.

### Ominaisuudet [#properties]

| Nimi | Tyyppi | Kuvaus |
| --- | --- | --- |
| `HasData` | `bool` | Löytyikö tiedosto ja saatiinko se ladattua. |
| `SizeAllowed` | `int` | Tallennustilaan sallittu tavumäärä (katso yllä oleva taulukko). |
| `CurrentSize` | `int` | Tallennustilan tietojen koko viimeisimmällä tallennuskerralla. Julkisessa tallennustilassa arvo asetetaan myös tiedostoa ladattaessa, yksityisessä se on `0` ensimmäiseen tallennuskertaan saakka. Arvo ei muutu kutsuttaessa metodia `Set*`. |
| `Path` | `string` | Tiedoston koko polku. |
| `IsEncrypted` | `bool` | Yksityisessä tallennustilassa `true`, julkisessa `false`. |

### Metodit [#methods]

| Nimi | Kuvaus |
| --- | --- |
| `GetBoolean(string key) : bool?` | Arvo totuusarvona tai `nil`, jos arvo puuttuu. |
| `GetNumber(string key) : number?` | Arvo lukuna tai `nil`, jos arvo puuttuu. |
| `GetString(string key) : string?` | Arvo merkkijonona tai `nil`, jos arvo puuttuu. |
| `GetTable(string key) : table?` | Arvo tauluna tai `nil`, jos arvo puuttuu. |
| `HasValue(string key) : bool` | Onko avain olemassa. |
| `SetBoolean(string key, bool? value) : void` | Asettaa totuusarvon tai poistaa avaimen arvolla `nil`. |
| `SetNumber(string key, number? value) : void` | Asettaa luvun tai poistaa avaimen arvolla `nil`. |
| `SetString(string key, string? value) : void` | Asettaa merkkijonon tai poistaa avaimen arvolla `nil`. |
| `SetTable(string key, table? value) : void` | Tallentaa taulun kopion tai poistaa avaimen arvolla `nil`. |
| `Clear() : void` | Poistaa kaikki avaimet. |

:::caution
`SetTable` jättää taulusta ja sen sisäkkäisistä tauluista ilman ilmoitusta pois kaikki muut paitsi arvon `nil`, luvut, totuusarvot, merkkijonot ja taulut. Funktioita, korutiineja ja käyttäjädataa, kuten vektoreita tai GameObject-objekteja, ei tallenneta, joten tallenna `x`, `y` ja `z` lukuina `Vector3`-objektin sijaan.

Jos taulussa on alkio indeksissä `1`, `SetTable` säilyttää vain taulun listaosan (`[1]`, `[2]` ja niin edelleen ensimmäiseen aukkoon asti) ja jättää kaikki muut avaimet, myös nimetyt avaimet, pois. Sama koskee sisäkkäisiä tauluja. Pidä listat ja nimetyt kentät eri tauluissa, esimerkiksi `{ items = {1, 2, 3}, count = 3 }`.
:::

`SetTable` tallentaa kopion, joten alkuperäisen taulun myöhemmät muutokset eivät vaikuta tallennettuihin tietoihin. Kutsu metodia `SetTable` uudelleen aina taulun muuttamisen jälkeen.

## Julkinen tallennustila [#public-bin]

Peli tallentaa kohteen `Storage.Public` tiedot salaamattomana JSON-tiedostona. Käytä sitä asetuksiin, joita käyttäjä saattaa haluta muokata käsin, tai tietoihin, jotka muiden sisältöjen on tarkoitus pystyä lukemaan.

## Yksityinen tallennustila [#private-bin]

Peli tallentaa kohteen `Storage.Private` tiedot salattuna binääritiedostona. Se on tarkoitettu esimerkiksi pisteille tai etenemistiedoille, joita käyttäjän ei ole tarkoitus päästä helposti muokkaamaan. Tiedosto sijaitsee silti käyttäjän tietokoneella, joten älä pidä salausta varmana suojana tietojen muuttamista vastaan (katso [Tietoturva](../security#persistence)).

## Vain luettavissa oleva julkinen tallennustila [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` avaa toisen resurssin julkisen tallennustilan luettavaksi. Näin esimerkiksi prop voi lukea asetukset, jotka maailma on tallentanut samalle pelaajalle. Palautetussa tallennustilassa ovat käytettävissä vain `HasData`, `HasValue` ja `Get*`-metodit. Jos tiedostoa ei ole, `HasData` on `false`. Virheellinen GUID-merkkijono aiheuttaa virheen ja pysäyttää skriptin, joten älä välitä käyttäjän syötettä suoraan metodille.

Koska `contentType` on `CVR.CVRContentType`-tyyppinen arvo, lataa ensin `CVR`-moduuli.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Mahdolliset arvot ovat `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` ja `CVR.CVRContentType.World`.

## Tallennusongelmat [#when-saving-goes-wrong]

Tallennusongelma ei koskaan aiheuta virhettä skriptissä, vaan peli kirjoittaa siitä tiedostoon `Player.log`. Jos tallennustilan koko ylittää rajan tallennushetkellä, peli jättää tallennuksen tekemättä ja levyllä olevan tiedoston aiempi sisältö säilyy. Lokirivi alkaa tekstillä `Failed to save the persistence file`. `CurrentSize` muuttuu vasta tallennettaessa, joten arvo ei pysy muutosten tahdissa. Epäonnistuneen tallennuksen jälkeen arvoksi jää viimeisin onnistuneesti tallennettu koko, ja peli yrittää tallentaa uudelleen vasta, kun tallennustilan sisältö muuttuu. Rajoita kasvavien listojen kokoa esimerkiksi määrittämällä alkioiden enimmäismäärä.

Jos tiedoston lukeminen ei onnistu sisältöä ladattaessa, peli aloittaa tyhjällä tallennustilalla, säilyttää vioittuneen tiedoston samassa kansiossa lisäämällä sen nimeen päätteen `.broken.load` ja kirjaa lokiin tekstin `Failed to load the persistence file ... The file has been Reset...`. Skriptille `HasData` on `false`, samoin kuin ensimmäisellä suorituskerralla.

## Testaaminen [#testing]

Jos tarkoitus on testata ensimmäistä suorituskertaa uudelleen, poista resurssin kansio kansiosta `Persistence` silloin, kun sisältö ei ole ladattuna, esimerkiksi pelin ollessa suljettuna. Muuten peli kirjoittaa tallentamattomat muutokset takaisin levylle, kun sisältö poistuu käytöstä. Nopeimmin skriptin tallentamat tiedot voi tarkistaa avaamalla tiedoston `public.json` tekstieditorissa.

Kokonainen skripti on esimerkissä [Pysyvä tallennus](../examples/persistence).
