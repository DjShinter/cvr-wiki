---
title: "Storage"
description: "Globaali Storage-muuttuja. Jokaisella sisällöllä on paikallisen pelaajan koneella julkinen JSON-tallennustila ja salattu yksityinen tallennustila. Voit myös lukea muiden sisältöjen julkisia tallennustiloja."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage` säilyttää skriptin tiedot pelisessioiden välillä. `Storage.Public` ja `Storage.Private` ovat tämän avatarin, esineen tai maailman tallennustiloja, jotka säilyttävät avain-arvoparit paikallisen pelaajan tietokoneella. Vain sisällön omistaja voi kirjoittaa niihin. Peli tallentaa muutokset levylle automaattisesti, joten rajapinnassa ei ole `Save()`-metodia.

## Näin tallennustila toimii

Jokainen peliasiakas ylläpitää omia tiedostojaan. Tallennustila kuuluu paikalliselle käyttäjälle ja yhdelle resurssitunnisteelle, joten jokaisella pelaajalla on oma kopionsa tiedoista. Muista tämä avatareissa. Toisen pelaajan avatarissa ajettava skripti lukee kyseisen avatarin tiedot paikallisen pelaajan tiedostosta.

Tiedostot ovat pelin pysyvien tietojen kansiossa polussa `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`. Julkinen tallennustila on tiedostossa `public.json` ja yksityinen tiedostossa `private.dat`.

| Sisältö | Tallennustilan kokoraja |
| --- | --- |
| Avatar | 100 KiB (102400 tavua) |
| Esine | 100 KiB (102400 tavua) |
| Maailma | 4 MiB (4194304 tavua) |

Rajaan lasketaan vain omat tietosi. Otsaketiedot ja salauksen lisätavut jäävät sen ulkopuolelle.

### Tallentaminen

Muutokset pysyvät muistissa, kunnes peli kirjoittaa ne levylle. Peli tarkistaa viiden sekunnin välein, odottaako muutoksia tallennusta, ja kirjoittaa muuttuneen tallennustilan levylle korkeintaan kerran 30 sekunnissa. Peli tallentaa muutokset myös, kun tallennustilaa käyttävä viimeinen skripti poistuu käytöstä tai peli suljetaan.

### Käyttöoikeudet

| Toiminto | Milloin sallittu |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | Aina. |
| `Set*`, `Clear()` | Skriptin omistaja on paikallinen (mikä tahansa maailmaskripti, oma avatar tai oma esine). |
| `Storage.Private` | Sama sääntö kuin kirjoittamisessa. Yksityisen tallennustilan lukeminen toisen pelaajan avatarista tai esineestä aiheuttaa poikkeuksen. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | Tallennusobjekti kuuluu samaan sisältöön kuin skripti. |

## Globaali Storage-muuttuja

| Jäsen | Kuvaus |
| --- | --- |
| `Storage.Public` | [Julkinen tallennustila](#public-bin). |
| `Storage.Private` | [Yksityinen tallennustila](#private-bin). |
| `Storage.GetPublicStorage(contentType, assetGuid)` | Toisen sisällön [vain luettavissa oleva julkinen tallennustila](#read-only-public-bin). |

## Tallennustilan jäsenet

Molemmissa tallennustiloissa on samat jäsenet.

### Ominaisuudet

| Nimi | Tyyppi | Kuvaus |
| --- | --- | --- |
| `HasData` | `bool` | Löytyikö tiedosto ja ladattiinko se. |
| `SizeAllowed` | `int` | Tämän tallennustilan kokoraja tavuina (katso yllä oleva taulukko). |
| `CurrentSize` | `int` | Käytössä olevien tavujen määrä. |
| `Path` | `string` | Tiedoston koko polku. |
| `IsEncrypted` | `bool` | Yksityiselle tallennustilalle `true`, julkiselle `false`. |

### Metodit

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
`SetTable` säilyttää tauluissa ja niiden sisäkkäisissä tauluissa vain sallitut arvot, joita ovat `nil`, luvut, totuusarvot, merkkijonot ja taulut. Funktiot, korutiinit ja käyttäjädata (userdata) jäävät tallentamatta ilman ilmoitusta.
:::

## Julkinen tallennustila

`Storage.Public` tallennetaan salaamattomana JSON-tiedostona. Käytä sitä asetuksille, joita käyttäjä voi haluta muokata käsin, ja tiedoille, jotka haluat muiden sisältöjen voivan lukea.

## Yksityinen tallennustila

`Storage.Private` tallennetaan salattuna binääritiedostona. Käytä sitä esimerkiksi pisteille tai etenemistiedoille, joiden muokkaamista haluat vaikeuttaa. Tiedosto on silti käyttäjän koneella, joten käyttäjä voi yrittää muuttaa sitä. Katso [Tietoturva](../security#persistence).

## Vain luettavissa oleva julkinen tallennustila

`Storage.GetPublicStorage(contentType, assetGuid)` avaa toisen resurssin julkisen tallennustilan luettavaksi. Palautetussa tallennustilassa on vain `HasData`, `HasValue` ja `Get*`-metodit. Jos tiedostoa ei ole, `HasData` on `false`. Virheellinen GUID-merkkijono aiheuttaa virheen.

`contentType` on tyyppiä `CVR.CVRContentType`, joten lataa ensin `CVR`-moduuli.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

Mahdolliset arvot ovat `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable` ja `CVR.CVRContentType.World`.

Kokonaisen skriptin löydät esimerkistä [Pysyvä tallennus](../examples/persistence).
