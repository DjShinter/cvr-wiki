---
title: Tiedostotallennus
description: Maailmaskriptin tietojen tallentaminen käyntikertojen välillä, rajapinta, tallennuskiintiö ja sen täyttyminen, tiedostonimien säännöt, nykyisen peliversion erityispiirteet ja tiedostojen sijainti testausta varten.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "7033cfb34f2f"
---

`FileStorage` antaa maailmaskriptille mahdollisuuden tallentaa tiedostoja pelaajan tietokoneelle ja lukea ne myöhemmällä käyntikerralla. Näin voi säilyttää esimerkiksi pelitallennukset, asetukset ja ennätystulokset. Tallennus toimii vain maailmaskripteissä, kun pelaaja on sallinut sen ja tiedot mahtuvat pelaajan valitsemaan kiintiöön. Tiedostot säilyvät kunkin pelaajan omalla tietokoneella, eikä niitä jaeta tai synkronoida. Lähetä muiden pelaajien tarvitsemat tiedot [verkon kautta](networking.md).

## Tallennuksen edellytykset [#before-you-can-use-it]

Skriptin on oltava maailmaskripti. Propissa tai avatarissa jokainen `FileStorage`-kutsu kääntyy, mutta kutsulla ei ole vaikutusta. `FileExists` palauttaa arvon `false`, `ReadFile` tyhjän tiedoston, `GetFiles` tyhjän taulukon ja kokoa koskevat kutsut arvon 0. Kirjoituksia ei tehdä, eikä mikään kutsu aiheuta poikkeusta.

Pelaajan on myös sallittava File Storage. Siihen asti jokainen kutsu paitsi `GetTotalCapacity()` aiheuttaa poikkeuksen, jonka viesti alkaa tekstillä `File Storage API is currently not permitted.` Pyydä käyttöoikeus kutsulla `WorldPermissions.Request` ja aloita tallennuksen käyttö, kun `OnWorldPermissionsChanged` ilmoittaa oikeuden `FileStorageApiAllowed` myönnetyksi. Sivulla [Maailman käyttöoikeudet](world-permissions.md) käsitellään käyttöoikeuspyyntöä, osittaista hyväksymistä ja testausta.

Pyydä nykyisessä peliversiossa myös käyttöoikeus `FileStorageReadRawFiles`. Ilman sitä uutta tiedostoa ei voi luoda, sillä ensimmäinen `WriteFile`-kutsu uudella nimellä aiheuttaa poikkeuksen `ArgumentNullException`. Olemassa olevien tiedostojen lukemiseen ja korvaamiseen riittää `FileStorageApiAllowed`. Katso tarkemmat tiedot kohdasta [Nykyisen peliversion erot](#differences-in-the-current-game-build).

## Rajapinta [#api]

Kaikki luokan `WasmScripting.FileStorage` jäsenet ovat staattisia. Tiedostonimet ovat merkkijonoja ja sisältö koostuu tavuista. Tiedostomuodon voi valita vapaasti.

| Jäsen | Toiminta nykyisessä peliversiossa |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | Lukee koko tiedoston. Aiheuttaa poikkeuksen, jos nimellä ei ole tiedostoa, joten kutsu ensin metodia `FileExists`. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | Lukee `length` tavua kohdasta `offset` alkaen. Palauttaa tyhjän tiedoston, jos väli ylittää tiedoston lopun tai jos `length` on 0 ja `offset` on suurempi kuin 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | Korvaa tiedoston sisällön `bytes`-tavuilla tai luo tiedoston. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | Tarkoitettu kirjoittamaan annetusta siirtymästä alkaen. Kun `offset` on 0, korvaa tiedoston alun ja säilyttää lopun. Millä tahansa nollaa suuremmalla `offset`-arvolla lisää `bytes`-tavut tiedoston loppuun. Aiheuttaa poikkeuksen, jos nimellä ei vielä ole tiedostoa. |
| `void DeleteFile(string fileName)` | Tarkoitettu tiedoston poistamiseen. Jos skripti on tallentanut tiedoston, nykyinen peliversio aiheuttaa poikkeuksen `IOException` ("The process cannot access the file ... because it is being used by another process", koska peli pitää tiedostoa yhä avoinna nimihaun jäljiltä) ja tiedosto säilyy. Jos Read User Files on myönnetty, kutsu poistaa pelaajan kansioon lisäämän tiedoston. |
| `void RenameFile(string oldFileName, string newFileName)` | Ei tee mitään, jos vanhalla nimellä ei ole tiedostoa. Jos uusi nimi on jo käytössä, aiheuttaa poikkeuksen `IOException`, jonka viesti on "Target file already exists." Tallennetusta tiedostosta kirjoitetaan kopio uudella nimellä (tämä edellyttää Read User Files -oikeutta tässä buildissa), minkä jälkeen vanhan poistaminen aiheuttaa poikkeuksen `IOException`. Molemmat nimet jäävät käyttöön. |
| `bool FileExists(string fileName)` | Palauttaa arvon `false` ilman poikkeusta, kun nimellä ei ole tiedostoa. Kutsu sitä ennen metodia `ReadFile`, `GetFileSize` tai `DeleteFile`. [Tiedostonimien sääntöjen](#file-names) vastaiset nimet (pääte `.wasmdata` tai nimi tyhjenee merkkejä poistettaessa) aiheuttavat silti poikkeuksen. |
| `string[] GetFiles()` | Kaikkien tallennettujen tiedostojen sekä pelaajan kansioon lisäämien tiedostojen nimet. |
| `int GetFileSize(string fileName)` | Tiedoston koko levyllä, mukaan lukien datan lisäksi 129 tavun otsake ja nimi. |
| `long GetTotalSize()` | Maailman käyttämä tila tavuina samoin laskettuna kuin tallennuskiintiössä. Aiheuttaa poikkeuksen `DirectoryNotFoundException`, kunnes jokin muu kutsu on luonut maailman kansion. Mikä tahansa `FileExists`-kutsu luo sen. |
| `long GetTotalCapacity()` | Tallennuskiintiö tavuina. Toimii ilman käyttöoikeutta ja palauttaa arvon 0, jos pelaaja ei ole koskaan vastannut maailman pyyntöön. |

Tyypillä `CVRFile` on kaksi jäsentä, `Bytes` ja `int Length`. Pelissä `Bytes` on `Span<byte>`, joka viittaa `CVRFile`-objektin muistiin. Muisti vapautuu, kun objekti poistetaan roskienkeruussa, joten kopioi tiedot kutsulla `file.Bytes.ToArray()`, jos niitä tarvitaan pidempään kuin välittömään lukemiseen. Unityn skriptien käännöksessä käyttämässä CCK:n versiossa `Bytes` on tyyppiä `byte[]`, joten lisää `using System.Linq;`, jotta rivi kääntyy molemmissa ympäristöissä.

Tällä sivulla mainitut poikkeustyypit ovat pelin lokiin kirjaamia tyyppejä. Skripti sieppaa ne tyyppinä `Exception`, ja pelin viestin saa arvosta `e.GetBaseException().Message` (syy selitetään sivulla [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md#exceptions-in-your-script)). Ympäröi siis tallennuskoodi `try`/`catch`-rakenteella.

## Tallennuskiintiö [#the-quota]

Kiintiö on pelaajan maailmalle tallentama `FileStorageStorageLimit`. Se vastaa pelaajan vastauksessa valitsemaa liukusäätimen arvoa, on 4 Mt, jos pelaaja säilytti pyynnön oletusarvon, ja 0, jos vastausta ei ole annettu. `GetTotalCapacity()` palauttaa kiintiön ja `GetTotalSize()` käytetyn tilan.

Jokainen tallennettu tiedosto kuluttaa kiintiötä levyllä olevan kokonsa verran. Siihen lasketaan datan lisäksi 129 tavua ja tiedostonimen pituus. Kansiossa on myös tiedosto `index.wasmdata`, johon peli kirjoittaa automaattisesti aina, kun kutsu löytää olemassa olevan tiedoston. Peli ei käytä sitä tiedostojen etsimiseen, mutta senkin koko lasketaan kiintiöön. Pelaajan itse kansioon lisäämät tiedostot eivät kuluta kiintiötä.

| Raja | Vaikutus |
| --- | --- |
| Tallennuskiintiö | Jos kirjoitus ylittäisi kiintiön, se aiheuttaa poikkeuksen ennen kirjoittamista ja vanha tiedosto säilyy ennallaan. Viesti on "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". Tiedostoa korvattaessa huomioidaan vain kokoero. Tarkistuksessa lasketaan kirjoitettavat tavut, mutta uuden tiedoston otsaketta ei lasketa mukaan, joten kansio voi ylittää kiintiön otsakkeen koon verran. |
| 1 000 tiedostoa | Jos kansiossa on jo 1 000 tallennettua tiedostoa, uuden tiedoston luominen aiheuttaa poikkeuksen, jonka viesti on "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". Pelin indeksitiedosto on yksi tuhannesta. `DeleteFile` ei voi poistaa tallennettua tiedostoa nykyisessä peliversiossa, joten käytä samoja nimiä uudelleen uusien luomisen sijaan. |
| Pienennetty kiintiö | Jos pelaaja pienentää kiintiön käytettyä tilaa pienemmäksi, tiedostot säilyvät luettavina, mutta kirjoitus onnistuu vain, jos sen jälkeinen kokonaiskoko mahtuu kiintiöön. `DeleteFile` ei voi poistaa tallennettua tiedostoa nykyisessä peliversiossa, joten skripti voi alittaa kiintiön vain korvaamalla tiedoston pienemmällä datamäärällä. Yhden kirjoituksen on riitettävä saattamaan kokonaiskoko kiintiön rajoihin (korvaamisessa lasketaan vain kokoero). |

Jos tilaa tarvitaan lisää, pyydä uudelleen suurempaa `FileStorageStorageLimit`-arvoa (jotakin liukusäätimen arvoista) tai ohjaa pelaaja päävalikossa maailman Permissions-sivulle, jossa pelaaja voi itse suurentaa kiintiötä.

## Tiedostonimet [#file-names]

Skripti käsittelee tiedostoja nimellä, ja peli nimeää levylle tallennetun tiedoston nimen tiivisteen mukaan. Tallennuksessa on vain yksi taso ilman kansioita, joten sisällytä mahdollinen ryhmittely suoraan nimeen, esimerkiksi `slot1-progress.bin`.

| Sääntö | Vaikutus |
| --- | --- |
| Windowsin tiedostonimissä kielletyt merkit (`\ / : * ? " < > \|` ja ohjausmerkit) poistetaan, samoin välilyönnit nimen alusta ja lopusta | `saves/slot1.bin` ja `savesslot1.bin` tarkoittavat samaa tiedostoa. Tyhjäksi jäävä nimi aiheuttaa poikkeuksen `ArgumentException`, jonka viesti on "Given file name is not valid". |
| Päätteeseen `.wasmdata` päättyviä nimiä ei hyväksytä | Ne aiheuttavat poikkeuksen `UnauthorizedAccessException`, jonka viesti on "Accessing raw contents of internal files is not allowed." |
| Käytä vain ASCII-merkkejä | Muita merkkejä sisältävä nimi tallentuu, mutta tiedostoa ei enää löydy nykyisessä peliversiossa. `FileExists` palauttaa arvon `false`, tiedosto kuluttaa silti kiintiötä ja `GetFiles` palauttaa virheellisen nimen. |
| Käytä enintään 100 merkin pituisia nimiä | Pidemmät nimet katkaistaan 101 merkkiin. Kun yksikin 101 merkin niminen tiedosto on olemassa, `GetFiles` aiheuttaa poikkeuksen. |
| Isoilla ja pienillä kirjaimilla on merkitystä | `Save.bin` ja `save.bin` ovat eri tiedostoja. |

## Pelaajan omien tiedostojen lukeminen [#reading-the-players-own-files]

Käyttöoikeudella `FileStorageReadRawFiles` (pyynnössä Read User Files) `ReadFile` löytää nimellä myös pelaajan maailman `LocalStorage`-kansioon kopioimat tiedostot ja palauttaa ne sellaisina kuin ne ovat levyllä. Ne eivät kuluta kiintiötä. Maailma voi näin ladata pelaajan toimittamaa sisältöä, kuten emulaattorin ROM-tiedostoja. Samanniminen tallennettu tiedosto on etusijalla pelaajan tiedostoon nähden.

`GetFiles` luettelee pelaajan tiedostot riippumatta siitä, onko Read User Files sallittu. Oikeus tarvitaan vain niiden lukemiseen. Käyttöoikeuspyyntö kertoo pelaajalle, etteivät maailmat voi muokata näitä tiedostoja, mutta nykyisessä peliversiossa `DeleteFile` poistaa pelaajan tiedoston, jos Read User Files on myönnetty. Jätä siksi pelaajan tiedostot rauhaan. Jos niistä jollekin kutsutaan metodia `RenameFile`, peli tallentaa kopion uudella nimellä, aiheuttaa sitten poikkeuksen ja jättää pelaajan tiedoston ennalleen. Samalle nimelle tehty `WriteFile`-kutsu luo tallennetun tiedoston, joka tämän jälkeen peittää pelaajan tiedoston.

## Nykyisen peliversion erot [#differences-in-the-current-game-build]

Pelin public-scripting-haaran buildin 27800895 tallennustoteutus on vanhempi kuin CCK-versiossa 4.0.3-Preview.2-WASM, ja Unity-editorin testitila käyttää CCK:n toteutusta. Editorissa toimiva tallennus voi siis epäonnistua pelissä. Toteuta skripti taulukon peliversiota koskevan sarakkeen mukaan.

| Kutsu | Nykyinen peliversio | CCK 4.0.3-Preview.2-WASM editorissa |
| --- | --- | --- |
| `WriteFile(name, bytes)` tai `RenameFile`, kun kohdenimellä ei ole tiedostoa | Aiheuttaa poikkeuksen `ArgumentNullException`, ellei `FileStorageReadRawFiles`-käyttöoikeutta ole myönnetty | Luo tiedoston |
| `WriteFile(name, bytes, offset)`, kun nimellä ei ole tiedostoa | Aiheuttaa poikkeuksen raakatiedostojen käyttöoikeudesta riippumatta (`ArgumentNullException` tai `FileNotFoundException`) | Luo tiedoston |
| `ReadFile(name)` tai `GetFileSize(name)`, kun nimellä ei ole tiedostoa | Aiheuttaa poikkeuksen (`ArgumentNullException` ilman raakatiedostojen käyttöoikeutta, `FileNotFoundException` oikeuden kanssa) | Palauttaa tyhjän tiedoston tai arvon `0` |
| `DeleteFile(name)`, kun nimellä ei ole tiedostoa | Aiheuttaa poikkeuksen `ArgumentNullException`, ellei raakatiedostojen lukemista ole sallittu | Ei tee mitään |
| `DeleteFile` tallennetulle tiedostolle | Aiheuttaa poikkeuksen `IOException`, tiedosto säilyy | Poistaa tiedoston |
| `RenameFile` tallennetulle tiedostolle | Kirjoittaa tiedoston uudella nimellä ja aiheuttaa sitten poikkeuksen `IOException`. Molemmat nimet säilyvät | Nimeää tiedoston uudelleen |
| `WriteFile(name, bytes, offset)`, kun `offset` on suurempi kuin 0 | Säilyttää koko vanhan sisällön ja lisää `bytes`-tavut loppuun siirtymästä riippumatta | Kopioi ensin `offset` tavua (täyttää tiedoston lopun ylittävän välin nollilla), kirjoittaa `bytes`-tavut ja säilyttää lopun vanhasta sisällöstä |
| `ReadFile(name, offset, 0)`, kun `offset` on suurempi kuin 0 | Palauttaa tyhjän tiedoston | Lukee kohdasta `offset` loppuun |
| `GetFileSize(name)` | Koko levyllä, mukaan lukien 129 tavun otsake ja nimi | Pelkän datan pituus |
| `GetFiles()` | Luettelee myös kaikki pelaajan kansioon lisäämät tiedostot raakatiedostojen käyttöoikeudesta riippumatta | Luettelee pelaajan tiedostot vain, jos raakatiedostojen lukeminen on sallittu |
| `GetTotalSize()` ennen kuin jokin muu kutsu on luonut kansion | Aiheuttaa poikkeuksen `DirectoryNotFoundException` | Palauttaa arvon `0` |
| `DeleteFile` pelaajan tiedostolle | Poistaa tiedoston | Aiheuttaa poikkeuksen `UnauthorizedAccessException` |
| `RenameFile` pelaajan tiedostolle | Tallentaa kopion uudella nimellä ja aiheuttaa sitten poikkeuksen `IOException`. Pelaajan tiedosto säilyy | Aiheuttaa poikkeuksen `UnauthorizedAccessException` |
| Negatiivinen `offset` tai `length` | Arvoa ei tarkisteta | Aiheuttaa poikkeuksen `ArgumentOutOfRangeException` |
| Nimet, joissa on ASCII-merkistön ulkopuolisia merkkejä | Tallentuvat, mutta tiedostoja ei enää löydy | Toimivat |
| `index.wasmdata` | Ei käytetä tiedostojen etsimiseen, mutta olemassa olevan tiedoston löytävät kutsut kirjoittavat siihen ja se kuluttaa kiintiötä | Ei käytössä |

Kunnes peliin tulee uudempi toteutus, pyydä `FileStorageReadRawFiles` yhdessä `FileStorageApiAllowed`-käyttöoikeuden kanssa ja pidä tiedostonimet lyhyinä ja ASCII-merkistön mukaisina. Kutsu metodia `FileExists` ennen metodia `ReadFile`, `GetFileSize` tai `DeleteFile` (yksi `FileExists`-kutsu luo myös kansion, jota `GetTotalSize` tarvitsee). Tarkista molemmat käyttöoikeudet ennen tiedoston luomista ja kirjoita koko tiedosto uudelleen kutsulla `WriteFile(name, bytes)`, jos sisältöä on muutettava tietystä kohdasta. Jos tarkoitus on lisätä tavuja loppuun, luo tiedosto kutsulla `WriteFile(name, bytes)` ja käytä kutsua `WriteFile(name, bytes, GetFileSize(name))` vasta, kun tiedosto on olemassa. Tämä toimii nykyisessä peliversiossa, koska mikä tahansa nollaa suurempi siirtymä lisää tavut loppuun.

## Turvallinen tallennus [#saving-safely]

Kun koko tiedosto kirjoitetaan, peli kirjoittaa ensin väliaikaiseen tiedostoon, joka sitten korvaa vanhan. Nykyisessä peliversiossa vanha tiedosto poistetaan ensin ja korvaaminen tapahtuu myös kirjoituksen epäonnistuessa kesken (esimerkiksi levyn täyttyessä). Epäonnistuneesta kirjoituksesta voi siis jäädä vajaa tiedosto. Kiintiötarkistuksen epäonnistuminen ei vaaranna tiedostoa, sillä poikkeus syntyy ennen muutoksia. Jos tallennuksen menettäminen aiheuttaisi haittaa, säilytä kaksi kopiota ja kirjoita niihin vuorotellen seuraavan esimerkin tapaan. Lisää tietoihin versionumero, jotta vioittunut tai vanhentunut tiedosto tunnistetaan.

Peli peittää jokaisen tiedoston sisällön satunnaisella avaimella, joka tallennetaan samaan tiedostoon. Käyttöoikeuspyynnössä tätä kutsutaan salaukseksi, mutta se vain estää tietojen lukemisen ensi silmäyksellä. Kuka tahansa voi lukea tai muokata omia tallennuksiaan. Jätä salaisuudet tiedostotallennuksen ulkopuolelle ja tarkista jokainen ladattu arvo, koska pelaaja voi muuttaa sitä.

## Esimerkki [#example]

Tämä maailmaskripti ylläpitää kahta tallennuspaikkaa, kirjoittaa niihin vuorotellen ja lataa uusimman virheettömästi luettavan tallennuksen. Kutsu metodia `Save` painikkeesta tai omasta koodista muutoksen jälkeen.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

[BufferWriter ja BufferReader](api/buffer-reader-writer.md) helpottavat tietojen pakkaamista tavuiksi esimerkin tapaan. [Tiedostoon tallentavan muistion](examples/05-file-storage-notepad.md) esimerkki tallentaa tekstiä, ja sivulla [Maailman käyttöoikeudet](world-permissions.md#complete-example) on asetusten tallennusesimerkki, joka toimii edelleen, vaikka pelaaja kieltää tallennuksen.

## Tiedostojen sijainti [#where-the-files-are]

Jokaisella maailmalla on oma kansio, joten kullakin maailmalla on oma kiintiönsä ja omat tiedostonimensä.

| Järjestelmä | Kansio |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux Protonilla | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` siinä Steam-kirjastossa, johon peli on asennettu |

Maailman käyttöoikeussivun Open Storage Folder -painike avaa kansion. Tallennettujen tiedostojen nimet ovat muotoa `<hash>.wasmdata`, joten tiedostoja ei erota toisistaan alkuperäisen nimen perusteella. Pelaajan kansioon lisäämä tiedosto säilyttää oman nimensä. Build & Test -istunnolla on eri maailmatunniste kuin julkaistulla maailmalla. Aloita testaus tyhjästä poistumalla maailmasta, poistamalla kansio `LocalStorage` ja lataamalla maailma uudelleen. Poista sen vierestä myös `WasmPermissions.json`, jos käyttöoikeuspyyntö halutaan uudelleen näkyviin.

## Aiheesta lisää [#related]

Sivulla [Maailman käyttöoikeudet](world-permissions.md) käsitellään tallennuksen ja kiintiön pyytämistä, sivulle [Rajoitukset](limits.md) on koottu kaikki rajat ja sivulla [Skriptin käyttöoikeudet](permissions.md) kerrotaan, mitä skripti voi käsitellä tallennuksen ulkopuolella.
