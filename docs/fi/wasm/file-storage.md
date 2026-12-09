---
title: Tiedostotallennus
description: Maailmaskriptien pysyvä tiedostotallennus ChilloutVR:ssä, tiedostojen rakenne levyllä, käyttäjän hyväksymä tallennuskiintiö ja nykyisen peliversion tallennusongelmat.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

Maailmaskripti voi tallentaa tietoja istunnosta toiseen, kun taas propien ja avatarien skripteissä tiedostotallennus ei ole käytettävissä. Paikallisten sovellustietojen kansiossa on kullekin maailmalle oma alikansio `ChilloutVR/WorldData/{worldId}/LocalStorage/`, jossa peli peittää jokaisen tiedoston sisällön XOR-operaatiolla ja satunnaisella 128 tavun avaimella. Skripti hakee tiedostoa nimellä, mutta levyllä tiedosto on nimetty tiivisteen mukaan, joten tallennus toimii käytännössä avain-arvovarastona. Maailman käyttöoikeudet määräävät tallennuskiintiön, joka on 4 Mt, ellei pyynnössä määritetä suurempaa kiintiötä.

## Tallennuksen edellytykset [#prerequisites]

Vain maailmaskripti voi käyttää tiedostotallennusta, sillä `FileStorage`-funktiot ovat käytettävissä ainoastaan maailman linkittäjässä. Propissa ja avatarissa kutsu ohjautuu aina tyhjään tynkään ja palauttaa oletusarvon.

Ennen kuin käyttäjä hyväksyy maailman käyttöoikeuden `FileStorageApiAllowed`, jokainen kutsu aiheuttaa `WasmAccessDeniedException`-poikkeuksen, jonka viesti on ”File Storage API is currently not permitted.” (katso [Maailman käyttöoikeudet](world-permissions.md)). Kaiken tallennettavan tiedon on mahduttava käyttäjän hyväksymään `FileStorageStorageLimit`-kiintiöön.

Tiedoston luominen edellyttää nykyisessä peliversiossa myös `FileStorageReadRawFiles`-käyttöoikeutta. Jos oikeutta ei ole myönnetty eikä nimellä vielä ole tiedostoa, haku palauttaa tyhjän tuloksen ja ensimmäinen `WriteFile`-kutsu kyseisellä nimellä aiheuttaa `ArgumentNullException`-poikkeuksen. Tilanne kuvataan tarkemmin kohdassa [Nykyisen peliversion erot](#differences-in-the-current-game-build).

## Käyttöoikeuksien pyytäminen [#permission-request]

CCK:n nykyinen `WasmScripting.FileStorage`-tynkä välittää kaikki kutsut suoraan `FileStorageManager`-luokalle. Koska tyngässä ei ole `CanUseFileStorage`- eikä `RequestUseFileStorage`-apumetodia, pyydä käyttöoikeudet kutsumalla itse `WorldPermissions.Request`-metodia. Pyydä samalla oikeus lukea raakatiedostoja, jotta skripti voi luoda uusia tiedostoja nykyisessä peliversiossa.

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

Käsittele seuraavaksi `OnWorldPermissionsChanged`-tapahtuma, jotta skripti voi jatkaa kesken jäänyttä toimintoa, kun käyttäjä hyväksyy pyynnön. Tarkista molemmat käyttöoikeudet, sillä käyttäjä voi sallia tallennuksen mutta kieltää raakatiedostojen lukemisen.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## Rajapinnan toiminnot [#api-surface]

`FileStorageBindings` (CCK:ssa `WasmScripting.FileStorageBindings`) määrittää `CVR`-tuontimoduulille yksitoista isäntäfunktiota, jotka sidotaan vain maailman linkittäjään. Kukin funktio tarkistaa käyttöoikeuden ensin arvoilla `(Any, Any, Any)` ja kutsuu sen jälkeen `FileStorageManager.CheckAPIAccess`-metodia.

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

Tiedostonimet välitetään isännän ja vierasmoduulin välillä UTF-8-koodattuina (`WasmBindingUtils.ReadString`).

## Tiedostojen rakenne levyllä [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager` kirjoittaa kaikki `.wasmdata`-tiedostot alla kuvatussa muodossa.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

Peli kirjoittaa tiedot ensin väliaikaiseen tiedostoon `{hash}.part.wasmdata`. Kirjoituksen päätyttyä peli poistaa vanhan `{hash}.wasmdata`-tiedoston ja siirtää väliaikaisen tiedoston tilalle myös silloin, kun poikkeus keskeyttää kirjoituksen. Siksi epäonnistuneen kirjoituksen jälkeen levylle voi jäädä vajaa tiedosto.

`index.wasmdata` vie tilaa tallennuskiintiöstä ja sisältyy 1 000 tiedoston rajaan kuten muutkin `.wasmdata`-tiedostot. Nykyisessä peliversiossa tiedostoa ei koskaan löydy indeksin avulla, sillä täsmäävä tietue katkaisee haun palauttamatta tiedostoa, jolloin peli etsii tiedostoa kansiosta. Jos tiedosto löytyy sieltä, peli kirjoittaa indeksiin uuden tietueen kohtaan, johon lukeminen päättyi. Tietueen koko on (32 + nimen pituus) × 2 + 2 tavua. Pientä indeksiä luettaessa kohta on tiedoston lopussa, joten uusi tietue kasvattaa tiedostoa. Jos indeksi on lukupuskuria suurempi tai haku päättyi aiempaan osumaan, uusi tietue voi korvata indeksissä jo olevia tavuja. Indeksistä ei siis saa luotettavaa tietoa tiedostoista, mutta sen viemä tila kuluttaa silti tallennuskiintiötä.

## Tiedostojen nimeäminen [#addressing]

Anna rajapinnalle looginen tiedostonimi, esimerkiksi `"player_stats.bin"` tai `"session/last-run.json"`. Koska peli laskee nimestä tiivisteen ja käyttää levyllä nimenä pelkkää tiivistettä, nimessä oleva vinoviiva ei luo alikansiota. Nimiavaruudessa on vain yksi taso, joten merkitse mahdollinen ryhmittely suoraan nimeen.

## Tallennuskiintiö [#quota]

Käyttöoikeuspyynnön oletuskiintiö on 4 Mt (`FileStorageStorageLimit = 4194304` tyypissä `WorldPermissions` ja CCK:n tyngässä). Maailman tallennuskiintiö on 0 siihen asti, kunnes ensimmäinen käyttöoikeuspyyntö tulee voimaan. Käyttäjä voi säätää kiintiötä ensimmäisen käyttöoikeuspyynnön yhteydessä tai myöhemmin CVR:n käyttöliittymässä, jossa on 46 vaihtoehtoa yhden kilotavun ja 16 gigatavun väliltä.

`sum(file sizes) + bufferSize` ei saa ylittää rajaa `_maxSizeLimit`, sillä `FileStorageManager.CheckCanWrite` käy kansion sisällön läpi ja estää kiintiön ylittävän kirjoituksen poikkeuksella. Myös uuden `.wasmdata`-tiedoston luominen aiheuttaa poikkeuksen, jos niitä on jo 1 000 (raja `MaxFileLimit = 1000`). `GetTotalCapacity()` palauttaa voimassa olevan tallennuskiintiön, ja `GetTotalSize()` palauttaa käytetyn tilan, johon lasketaan myös otsakkeet ja indeksi.

## Raakatiedostot [#raw-files]

Erillisellä `FileStorageReadRawFiles`-käyttöoikeudella maailmaskripti voi lukea tallennuskiintiön ulkopuolelta raakatiedostoja, jotka käyttäjä on lisännyt kansioon ja joita skripti ei ole itse kirjoittanut. Oikeus on tarkoitettu suurille sisältöpaketeille, jotka käyttäjä lisää kansioon vain luettaviksi. Kirjoituksia koskee edelleen tallennuskiintiö.

Nykyisessä peliversiossa `GetFiles` luettelee kansiosta `LocalStorage/` kaikki tiedostot, joiden nimi ei pääty merkkijonoon `.wasmdata`, myös ilman raakatiedostojen lukuoikeutta. Oikeus tarvitaan vasta, kun tiedosto luetaan nimellä. Peli merkitsee tällaiset tiedostot lipulla `IsUserFile`. Se ei peitä niiden sisältöä XOR-operaatiolla eikä laske niitä tallennuskiintiöön. `DeleteFile`-kutsu poistaa käyttäjän tiedoston ja `RenameFile`-kutsu siirtää sen.

## Nykyisen peliversion erot [#differences-in-the-current-game-build]

Pelin `FileStorageManager` (public-scripting, 8.12.2026, koontitunnus 27217775, skriptausta tukeva vakaa 2026.4.0-julkaisu) on edelleen vanhempi kuin CCK:n versiossa 4.0.3-Preview.2-WASM. Koska editorin testitila käyttää CCK:n toteutusta, Play Mode -tilassa toimiva tallennus voi epäonnistua pelissä. Toteuta tallennus taulukon peliversiota koskevan sarakkeen mukaan.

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

Kunnes peliin tulee uudempi toteutus, pyydä `FileStorageReadRawFiles`-käyttöoikeus yhdessä `FileStorageApiAllowed`-käyttöoikeuden kanssa ja käytä tiedostonimissä vain ASCII-merkkejä. Varmista `FileExists`-kutsulla, että tiedosto on olemassa, ennen kuin kutsut metodia `ReadFile`, `GetFileSize` tai `DeleteFile`. Yksi `FileExists`-kutsu riittää myös luomaan kansion, jota `GetTotalSize` tarvitsee. Tarkista ennen tiedoston luomista, että käyttäjä on myöntänyt molemmat käyttöoikeudet. Kirjoita koko tiedosto uudelleen kutsulla `WriteFile(name, bytes)`, jos sisältöä on muutettava tietystä kohdasta. Kun tarkoitus on lisätä tavuja tiedoston loppuun, luo tiedosto kutsulla `WriteFile(name, bytes)` ja tee lisäys kutsulla `WriteFile(name, bytes, GetFileSize(name))` vasta, kun tiedosto on olemassa. Pelissä tämä toimii, koska mikä tahansa nollaa suurempi siirtymä ohjaa kirjoituksen tiedoston loppuun.

## Kirjoitusten atomisuus [#atomicity]

Kun peli kirjoittaa koko tiedoston, se käyttää väliaikaista tiedostoa. Nykyisessä peliversiossa peli kuitenkin poistaa vanhan tiedoston ennen väliaikaisen tiedoston siirtämistä paikalleen ja tekee siirron myös kirjoituksen epäonnistuessa. Pidä tallennuksesta toinen kopio tai lisää tietoihin versiotavu, jos tallennuksen menettämisestä olisi haittaa. Myöskään osittainen kirjoitus ei ole atominen.

## Tietoturva [#security]

Koska XOR-avaimen sijainti tiedostossa käy ilmi tiedostomuodosta, XOR-operaatio peittää sisällön suojaamatta sitä kryptografisesti. Kuka tahansa tiedostojärjestelmään pääsevä voi lukea tiedot. Käytä tallennusta tavallisten tilatietojen tallentamiseen ja jätä kirjautumistiedot, käyttöoikeustunnisteet ja muut salaisuudet sen ulkopuolelle.

Tiedostot kuuluvat `{worldId}`-kansioon, joten jokaisella maailmalla on oma tallennuskiintiönsä ja oma nimiavaruutensa.

## Binääridatan käsittely [#working-with-binary-data]

Valitse serialisointimuoto käyttötarkoituksen mukaan, sillä tiedostot sisältävät tyypittömiä tavujonoja.

| Data | Muoto |
|------|--------|
| Pieni määrä rakenteista tilatietoa | JSON (.NETin `System.Text.Json`). |
| Kiinteä binäärimuoto | `BinaryWriter` / `BinaryReader` tai `MemoryMarshal.AsBytes`. |
| Alkeistyyppien taulukot | Pelkkä `MemoryMarshal.AsBytes` nopeaan uudelleenkäyttöön. |

## Lähdeviitteet [#source]

| Tyyppi | Tehtävä |
|------|------|
| `FileStorageManager` | XOR-muoto levyllä, tallennuskiintiön valvonta, 1 000 tiedoston raja ja 100 merkin raja tiedostonimelle. |
| `FileStorageBindings` | Isäntäsidonnat (11 funktiota). |
| `CVRFile` | Vierasmoduulille palautettavan arvon kääre (`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | Vierasmoduulin käyttämä sovite. |

## Aiheesta lisää [#related]

Sivulla [Maailman käyttöoikeudet](world-permissions.md) kuvataan tallennuksen käyttöoikeus ja kiintiön liukusäädin, ja [Käyttöoikeudet](permissions.md) kertoo, miksi rajapinta on käytettävissä vain maailmoissa. [Tiedostoon tallentava muistio](examples/05-file-storage-notepad.md) kokoaa tallennuksen ja siihen liittyvät käyttöoikeudet yhteen esimerkkiin.
