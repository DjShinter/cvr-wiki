---
title: Tiedostotallennustila
description: Miten ChilloutVR:n maailman skriptit tallentavat tiedostoja istuntojen välillä, minne ne tallentuvat levyllä ja miten käyttäjän hyväksymä tallennuskiintiö ja nykyisen peliversion poikkeukset vaikuttavat tallennukseen.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

Maailman skripti voi tallentaa tietoja, jotka säilyvät istunnosta toiseen. Esineiden ja avatarien skripteillä ei ole tätä mahdollisuutta. Tiedostot tallennetaan sovelluksen paikalliseen tietokansioon maailman omaan kansioon `ChilloutVR/WorldData/{worldId}/LocalStorage/`. Jokaisen tiedoston sisältö peitetään XOR-operaatiolla käyttäen satunnaista 128 tavun avainta. Käytät tiedostoa nimellä, mutta levyllä sen nimenä on tiiviste. Tallennustila toimii siis käytännössä avain-arvovarastona. Tallennuskiintiö määräytyy maailman käyttöoikeuksista ja on 4 Mt, ellet pyydä suurempaa kiintiötä.

## Edellytykset

Skriptin pitää olla maailman skripti. `FileStorage`-funktiot ovat käytettävissä vain maailman linkittäjässä. Esineessä tai avatarissa jokainen kutsu osuu tyhjään tynkään, joka palauttaa oletusarvon.

Käyttäjän pitää myös hyväksyä maailman käyttöoikeus `FileStorageApiAllowed`. Siihen asti jokainen kutsu aiheuttaa poikkeuksen `WasmAccessDeniedException`, jonka viesti on "File Storage API is currently not permitted." (katso [Maailman käyttöoikeudet](world-permissions.md)). Kaiken kirjoittamasi pitää mahtua käyttäjän hyväksymään `FileStorageStorageLimit`-kiintiöön.

Nykyisessä peliversiossa tarvitset tiedoston luomiseen myös käyttöoikeuden `FileStorageReadRawFiles`. Ilman sitä haku palauttaa tyhjän tuloksen, kun nimellä ei vielä ole tiedostoa, ja ensimmäinen `WriteFile`-kutsu samalla nimellä aiheuttaa poikkeuksen `ArgumentNullException`. Katso [Nykyisen peliversion erot](#differences-in-the-current-game-build).

## Käyttöoikeuksien pyytäminen

Nykyisessä CCK:ssa `WasmScripting.FileStorage` on ohut kääre, joka välittää jokaisen kutsun suoraan `FileStorageManager`-luokalle. Siinä ei ole apumetodeja `CanUseFileStorage` tai `RequestUseFileStorage`, joten kutsu itse metodia `WorldPermissions.Request`. Pyydä myös oikeus lukea raakatiedostoja, jotta skripti voi luoda uusia tiedostoja nykyisessä peliversiossa.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

Käsittele sitten tapahtuma `OnWorldPermissionsChanged`, jotta voit jatkaa siitä, mihin jäit, kun käyttäjä hyväksyy pyynnön. Käyttäjä voi sallia tallennuksen ja silti kieltää raakatiedostojen lukemisen, joten tarkista molemmat liput.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Rajapinnan toiminnot

`FileStorageBindings` (CCK:ssa `WasmScripting.FileStorageBindings`) määrittelee `CVR`-tuontimoduulissa yksitoista isäntäfunktiota, jotka sidotaan vain maailman linkittäjään. Kukin funktio tarkistaa käyttöoikeuden arvoilla `(Any, Any, Any)` ja kutsuu sitten metodia `FileStorageManager.CheckAPIAccess`.

| Vierasmoduulin rajapinta (`WasmScripting.FileStorage`) | Isännän tuonti | Huomautukset |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | Lukee koko tiedoston. Isäntä varaa tulokselle tilaa vierasmoduulin muistista. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | Lukee tavuvälin. Palauttaa tyhjän tuloksen, jos väli jatkuu tiedoston lopun yli. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | Korvaa tiedoston tallennuskiintiön rajoissa. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | Tarkoitettu kirjoittamaan annetusta siirtymästä alkaen. Nykyisessä peliversiossa lisää tavut loppuun (katso jäljempänä). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | Nimeää tiedoston uudelleen samassa maailmassa. Jos kohde on jo olemassa, aiheuttaa poikkeuksen `IOException`. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | Kaikki nimet. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | Koko levyllä tavuina nykyisessä peliversiossa, otsake mukaan lukien. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | Maailman käyttämä tila tavuina. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | Nykyinen tallennuskiintiö. |

Nimet välitetään isännän ja vierasmoduulin välillä UTF-8-muodossa (`WasmBindingUtils.ReadString`).

## Tallennusrakenne levyllä

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` kirjoittaa jokaisen `.wasmdata`-tiedoston seuraavassa muodossa.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Peli kirjoittaa ensin väliaikaiseen tiedostoon `{hash}.part.wasmdata`. Kun kirjoitus päättyy, peli poistaa vanhan `{hash}.wasmdata`-tiedoston ja siirtää väliaikaisen tiedoston sen tilalle. Näin käy silloinkin, kun kirjoitus keskeytyy poikkeukseen, joten epäonnistuneesta kirjoituksesta voi jäädä jäljelle vajaa tiedosto.

`index.wasmdata` lasketaan mukaan tallennuskiintiöön ja 1 000 tiedoston rajaan siinä missä muutkin `.wasmdata`-tiedostot. Nykyisessä peliversiossa haku indeksistä ei koskaan onnistu. Osuma päättää haun löytämättä tiedostoa, jolloin peli käy kansion läpi. Kun tiedosto löytyy kansiosta, peli kirjoittaa indeksiin uuden, (32 + nimen pituus) × 2 + 2 tavun pituisen tietueen siihen kohtaan, johon lukeminen päättyi. Pienessä indeksissä kohta on tiedoston lopussa, joten indeksi kasvaa. Jos indeksi on lukupuskuria suurempi tai haku pysähtyi aiempaan osumaan, tietue voi korvata ennestään tallennettuja tavuja. Indeksi ei siis kuvaa tiedostoja luotettavasti, ja sen viemä tila kuluttaa joka tapauksessa tallennuskiintiötäsi.

## Tiedostojen nimeäminen

Anna tiedostoille loogisia nimiä, kuten `"player_stats.bin"` tai `"session/last-run.json"`. Nimestä lasketaan tiiviste, joten vinoviiva ei luo alikansiota. Levylle tallennettavan tiedoston nimenä on aina pelkkä tiiviste. Kaikki nimet ovat samassa nimiavaruudessa, joten ilmaise mahdollinen ryhmittely itse nimessä.

## Tallennuskiintiö

Käyttöoikeuspyynnön oletus on 4 Mt (`FileStorageStorageLimit = 4194304` tyypissä `WorldPermissions` ja CCK:n tyngässä). Maailman tallennuskiintiö on 0, kunnes siihen on sovellettu käyttöoikeuspyyntöä. Käyttäjä voi muuttaa kiintiötä ensimmäisen käyttöoikeuspyynnön yhteydessä tai myöhemmin CVR:n käyttöliittymässä, jossa on 46 vaihtoehtoa 1 kt:sta 16 Gt:uun.

Jos `sum(file sizes) + bufferSize` ylittäisi rajan `_maxSizeLimit`, kirjoitus aiheuttaa poikkeuksen. `FileStorageManager.CheckCanWrite` käy kansion sisällön läpi ja estää kirjoituksen. Uuden `.wasmdata`-tiedoston luominen aiheuttaa myös poikkeuksen, jos tiedostoja on jo 1 000 (raja `MaxFileLimit = 1000`). `GetTotalCapacity()` palauttaa nykyisen tallennuskiintiön ja `GetTotalSize()` käytetyn tilan otsakkeineen ja indekseineen.

## Raakatiedostot

Toinen lippu, `FileStorageReadRawFiles`, antaa maailmalle oikeuden lukea käyttäjän kansioon lisäämiä raakatiedostoja (tiedostoja, joita tämä skripti ei kirjoittanut). Ne eivät kuluta tallennuskiintiötä. Oikeus on tarkoitettu suurten sisältöpakettien lukemiseen, kun käyttäjä on itse lisännyt ne kansioon. Tallennuskiintiö koskee edelleen kirjoituksia.

Nykyisessä peliversiossa `GetFiles` luettelee kansiosta `LocalStorage/` kaikki tiedostot, joiden nimi ei pääty merkkijonoon `.wasmdata`, riippumatta siitä, onko käyttöoikeus myönnetty. Tiedoston lukeminen nimellä kuitenkin edellyttää oikeutta. Tällaiset tiedostot merkitään lipulla `IsUserFile`. Niitä ei peitetä XOR-operaatiolla eikä lasketa tallennuskiintiöön. Jos kutsut niille metodia `DeleteFile` tai `RenameFile`, peli poistaa tai siirtää käyttäjän tiedoston.

## Nykyisen peliversion erot

Pelin `FileStorageManager` (public-scripting, koontitunnus 27001621) on vanhempi kuin CCK:n versiossa 4.0.3-Preview.2-WASM. Editorin testitila käyttää CCK:n toteutusta, joten Play Modessa toimiva tallennus voi epäonnistua pelissä. Noudata skriptiä kirjoittaessasi peliversion saraketta.

| Kutsu | Nykyinen peliversio | CCK 4.0.3-Preview.2-WASM editorissa |
| --- | --- | --- |
| `WriteFile(name, bytes)` tai `RenameFile`, kun kohdenimellä ei ole tiedostoa | Aiheuttaa poikkeuksen `ArgumentNullException`, ellei käyttöoikeutta `FileStorageReadRawFiles` ole myönnetty | Luo tiedoston |
| `WriteFile(name, bytes, offset)`, kun nimellä ei ole tiedostoa | Aiheuttaa poikkeuksen (`ArgumentNullException` tai `FileNotFoundException`) raakatiedostojen käyttöoikeudesta riippumatta | Luo tiedoston |
| `ReadFile(name)` tai `GetFileSize(name)`, kun nimellä ei ole tiedostoa | Aiheuttaa poikkeuksen (`ArgumentNullException` ilman raakatiedostojen käyttöoikeutta, sen kanssa `FileNotFoundException`) | Palauttaa tyhjän tiedoston tai arvon `0` |
| `DeleteFile(name)`, kun nimellä ei ole tiedostoa | Aiheuttaa poikkeuksen `ArgumentNullException`, ellei raakatiedostojen lukemista ole sallittu | Ei tee mitään |
| `WriteFile(name, bytes, offset)`, kun `offset` on suurempi kuin 0 | Säilyttää koko vanhan sisällön ja lisää `bytes`-tavut loppuun siirtymästä riippumatta | Kopioi ensin `offset` tavua (täyttää tiedoston lopun ylittävän välin nollilla), kirjoittaa `bytes`-tavut ja säilyttää lopun vanhasta sisällöstä |
| `ReadFile(name, offset, 0)`, kun `offset` on suurempi kuin 0 | Palauttaa tyhjän tiedoston | Lukee kohdasta `offset` tiedoston loppuun |
| `GetFileSize(name)` | Koko levyllä, mukaan lukien 129 tavun otsake ja nimi | Pelkän datan pituus |
| `GetFiles()` | Luettelee myös kaikki tiedostot, joiden nimi ei pääty merkkijonoon `.wasmdata`, raakatiedostojen käyttöoikeudesta riippumatta | Luettelee käyttäjän tiedostot vain, jos raakatiedostojen lukeminen on sallittu |
| `GetTotalSize()` ennen kuin jokin muu kutsu on luonut kansion `LocalStorage/` | Aiheuttaa poikkeuksen `DirectoryNotFoundException` | Palauttaa arvon `0` |
| `DeleteFile` tai `RenameFile` käyttäjän raakatiedostolle | Poistaa tai siirtää tiedoston | Aiheuttaa poikkeuksen `UnauthorizedAccessException` |
| Negatiivinen `offset` tai `length` | Arvoa ei tarkisteta | Aiheuttaa poikkeuksen `ArgumentOutOfRangeException` |
| Nimet, joissa on ASCII-merkistön ulkopuolisia merkkejä | Tallentuvat, mutta tiedostoja ei enää löydy, koska otsakkeeseen tallennetaan merkkimäärä ja haku vertaa sitä UTF-8-tavumäärään | Toimivat |
| `index.wasmdata` | Hakua ei ratkaista indeksin avulla, mutta tiedoston löytävät kutsut kirjoittavat siihen. Indeksi voi kasvaa tai vanhoja tietueita voi korvautua. | Ei käytössä |

Kunnes peliin tulee uudempi toteutus, pyydä `FileStorageReadRawFiles` yhdessä `FileStorageApiAllowed`-käyttöoikeuden kanssa ja käytä tiedostonimissä vain ASCII-merkkejä. Tarkista tiedoston olemassaolo kutsumalla `FileExists` ennen kutsuja `ReadFile`, `GetFileSize` tai `DeleteFile`. Yksikin `FileExists`-kutsu luo myös kansion, jota `GetTotalSize` tarvitsee. Tarkista molemmat käyttöoikeusliput ennen tiedoston luomista. Jos tiedoston sisältöä pitää muuttaa tietystä kohdasta, kirjoita koko tiedosto uudelleen kutsulla `WriteFile(name, bytes)`. Jos taas haluat lisätä tavuja loppuun, luo tiedosto kutsulla `WriteFile(name, bytes)` ja käytä kutsua `WriteFile(name, bytes, GetFileSize(name))` vasta, kun tiedosto on olemassa. Tämä toimii pelissä, koska mikä tahansa nollaa suurempi siirtymä lisää tavut loppuun.

## Atomisuus

Koko tiedoston kirjoitus kulkee väliaikaisen tiedoston kautta. Nykyisessä peliversiossa vanha tiedosto poistetaan ennen kuin väliaikainen tiedosto siirretään sen tilalle, ja siirto tehdään silloinkin, kun kirjoitus epäonnistuu. Säilytä toinen kopio tai lisää dataan versiotavu, jos tallennuksen menettäminen haittaisi. Osittaiset kirjoituksetkaan eivät ole atomisia.

## Tietoturva

Tallennus ei ole kryptografisesti turvallista. XOR-operaatio tiedostossa tunnetussa kohdassa olevalla avaimella vain peittää datan, ja kuka tahansa tiedostojärjestelmään pääsevä voi lukea sen. Käytä tallennustilaa esimerkiksi pelitilan tallentamiseen ja pidä kirjautumistiedot, käyttöoikeustunnisteet ja muut salaisuudet sen ulkopuolella.

Tiedostot kuuluvat kansioon `{worldId}`, joten jokaisella maailmalla on oma tallennuskiintiönsä ja nimiavaruutensa.

## Binääridatan käsittely

Tiedostot ovat tyypittömiä tavujonoja, joten voit valita serialisointimuodon itse.

| Data | Muoto |
|------|--------|
| Pieni määrä rakenteista tilatietoa | JSON (.NETin `System.Text.Json`). |
| Kiinteä binäärimuoto | `BinaryWriter` / `BinaryReader` tai `MemoryMarshal.AsBytes`. |
| Alkeistyyppien taulukot | Pelkkä `MemoryMarshal.AsBytes` nopeaan uudelleenkäyttöön. |

## Lähde

| Tyyppi | Tehtävä |
|------|------|
| `FileStorageManager` | XOR-muoto levyllä, tallennuskiintiön valvonta, 1 000 tiedoston raja ja 100 merkin raja tiedostonimelle. |
| `FileStorageBindings` | Isäntäsidonnat (11 funktiota). |
| `CVRFile` | Vierasmoduulille palautettavan arvon kääre (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Vierasmoduulin käyttämä sovite. |

## Katso myös

[Maailman käyttöoikeudet](world-permissions.md) käsittelee käyttöoikeuslippua ja tallennuskiintiön liukusäädintä. [Käyttöoikeudet](permissions.md) kertoo, miksi rajapinta on käytettävissä vain maailmoissa. [Tiedostoon tallentava muistio](examples/05-file-storage-notepad.md) näyttää, miten nämä toimivat yhdessä.
