---
title: "Storage"
description: "Globaali Storage-muuttuja tarjoaa kullekin sisällölle julkisen JSON-tallennustilan ja salatun yksityisen tallennustilan paikallisen pelaajan tietokoneella. Muun sisällön julkista tallennustilaa voi vain lukea."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` säilyttää skriptin tiedot peli-istuntojen välillä. Avatarin, propin tai maailman avain-arvoparit tallentuvat paikallisen pelaajan tietokoneelle tallennustiloihin `Storage.Public` ja `Storage.Private`, joihin vain sisällön omistaja voi kirjoittaa. Peli kirjoittaa muutokset levylle automaattisesti, joten rajapinnassa ei ole erillistä `Save()`-metodia.

## Tallennustilan toiminta [#how-storage-works]

Kukin peliasiakas ylläpitää omia tallennustiedostojaan. Tallennustila on sidottu paikalliseen käyttäjään ja yhteen resurssitunnisteeseen, joten kullakin pelaajalla on oma kopionsa sisällön tiedoista. Tämä on tärkeää avatarien kohdalla, sillä toisen pelaajan avatarissa oleva skripti lukee kyseisen avatarin tiedot paikallisen pelaajan tiedostosta, ei avatarin käyttäjän tiedostosta.

Peli tallentaa tiedostot pysyvien tietojen kansioon polkuun `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Julkisen tallennustilan tiedot ovat tiedostossa `public.json` ja yksityisen tiedostossa `private.dat`.

| Sisältö | Tallennustilan kokoraja |
| --- | --- |
| Avatar | 100 KiB (102400 tavua) |
| Esine | 100 KiB (102400 tavua) |
| Maailma | 4 MiB (4194304 tavua) |

Kokorajaan lasketaan vain tallennustilan sisältämät tiedot. Tiedoston otsakkeet ja salauksesta aiheutuvat lisätavut eivät vie tilaa kiintiöstä.

### Tallentaminen [#saving]

Muutokset pysyvät muistissa, kunnes peli kirjoittaa ne levylle. Peli tarkistaa viiden sekunnin välein, onko tallennettavia muutoksia, ja tallentaa saman tallennustilan muutokset enintään kerran 30 sekunnissa. Peli tallentaa muutokset myös, kun tallennustilaa käyttävistä skripteistä viimeinen poistuu käytöstä tai kun peli suljetaan.

### Käyttöoikeudet [#who-can-do-what]

| Toiminto | Milloin sallittu |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Aina. |
| `Set*`, `Clear()` | Skriptin omistaja on paikallinen (mikä tahansa maailmaskripti, oma avatar tai oma esine). |
| `Storage.Private` | Sama sääntö kuin kirjoittamisessa. Yksityisen tallennustilan lukeminen toisen pelaajan avatarista tai esineestä aiheuttaa poikkeuksen. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Tallennusobjekti kuuluu samaan sisältöön kuin skripti. |

## Globaali Storage-muuttuja [#storage-global]

| Jäsen | Kuvaus |
| --- | --- |
| `Storage.Public` | [Julkinen tallennustila](#public-bin). |
| `Storage.Private` | [Yksityinen tallennustila](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Toisen sisällön [vain luettavissa oleva julkinen tallennustila](#read-only-public-bin). |

## Tallennustilan jäsenet [#bin-members]

Julkisella ja yksityisellä tallennustilalla on samat jäsenet.

### Ominaisuudet [#properties]

| Nimi | Tyyppi | Kuvaus |
| --- | --- | --- |
| `HasData` | `bool` | Löytyikö tiedosto ja ladattiinko se. |
| `SizeAllowed` | `int` | Tämän tallennustilan kokoraja tavuina (katso yllä oleva taulukko). |
| `CurrentSize` | `int` | Käytössä olevien tavujen määrä. |
| `Path` | `string` | Tiedoston koko polku. |
| `IsEncrypted` | `bool` | Yksityiselle tallennustilalle `true`, julkiselle `false`. |

### Metodit [#methods]

| Nimi | Kuvaus |
| --- | --- |
| `GetBoolean(string key) : bool?` | Arvo totuusarvona tai `nil`, jos arvo puuttuu. |
| `GetNumber(string key) : number?` | Arvo lukuna tai `nil`, jos arvo puuttuu. |
| `GetString(string key) : string?` | Arvo merkkijonona tai `nil`, jos arvo puuttuu. |
| `GetTable(string key) : table?` | Arvo tauluna tai `nil`, jos arvo puuttuu. |
| `HasValue(string key) : bool` | Onko avain olemassa. |
| `SetBoolean(string key, bool? value) : void` | Asettaa totuusarvon. Arvo `nil` poistaa avaimen. |
| `SetNumber(string key, number? value) : void` | Asettaa luvun. Arvo `nil` poistaa avaimen. |
| `SetString(string key, string? value) : void` | Asettaa merkkijonon. Arvo `nil` poistaa avaimen. |
| `SetTable(string key, table? value) : void` | Asettaa taulun. Arvo `nil` poistaa avaimen. |
| `Clear() : void` | Poistaa kaikki avaimet. |

:::caution
Kun `SetTable` käsittelee taulun ja sen sisäkkäiset taulut, se hyväksyy vain arvon `nil`, luvut, totuusarvot, merkkijonot ja taulut. Muut arvot, kuten funktiot, korutiinit ja käyttäjädata, jäävät tallentamatta ilman ilmoitusta.
:::

## Julkinen tallennustila [#public-bin]

Peli tallentaa `Storage.Public`-tallennustilan sisällön salaamattomana JSON-tiedostona. Käytä julkista tallennustilaa asetuksille, joita käyttäjä saattaa haluta muokata käsin, sekä tiedoille, joiden on tarkoitus olla muiden sisältöjen luettavissa.

## Yksityinen tallennustila [#private-bin]

Peli tallentaa `Storage.Private`-tallennustilan sisällön salattuna binääritiedostona. Käytä yksityistä tallennustilaa esimerkiksi pisteille tai etenemistiedoille, joita käyttäjän ei ole tarkoitus päästä helposti muokkaamaan. Tiedosto on kuitenkin käyttäjän tietokoneella, joten älä luota siihen, että salaus estää tietojen muuttamisen. Katso [Tietoturva](../security#persistence).

## Vain luettavissa oleva julkinen tallennustila [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)` avaa toisen resurssin julkisen tallennustilan luettavaksi. Palautetussa tallennustilassa ovat käytettävissä vain `HasData`, `HasValue` ja `Get*`-metodit. Jos tiedostoa ei ole, `HasData` on `false`. Virheellinen GUID-merkkijono puolestaan aiheuttaa virheen.

Koska `contentType` on `CVR.CVRContentType`-tyyppinen arvo, lataa ensin `CVR`-moduuli.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Tyypin arvot ovat `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` ja `CVR.CVRContentType.World`.

Kokonainen skripti on esimerkissä [Pysyvä tallennus](../examples/persistence).
