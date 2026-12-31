---
title: Maailman käyttöoikeudet
description: Maailmaskriptin valinnaisten käyttöoikeuksien pyytäminen (todelliset käyttäjätunnisteet, tiedostotallennus kiintiöineen ja pelaajan omien tiedostojen lukeminen), pelaajalle näkyvä pyyntö ja vastauksen käsitteleminen skriptissä.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "1533bfa29b42"
---

Maailmaskripti voi pyytää pelaajalta käyttöoikeuksia muutamiin valinnaisiin toimintoihin: pelaajien todellisten käyttäjätunnisteiden lukemiseen, tiedostotallennukseen määrätyn kiintiön rajoissa ja pelaajan maailman tallennuskansioon sijoittamien tiedostojen lukemiseen. Pyydä oikeuksia kutsulla `WorldPermissions.Request`. Pelaaja tekee valintansa Quick Menu -valikon sivulla, ja skripti saa vastauksen tapahtumassa `OnWorldPermissionsChanged`. Vain maailmaskriptit voivat pyytää näitä oikeuksia, ja maailman tulisi toimia myös silloin, kun pelaaja kieltäytyy.

## Käyttöoikeuksien mahdollistamat toiminnot [#what-each-permission-unlocks]

Käyttöoikeudet ovat luokan `WasmScripting.WorldPermissions` kenttiä. Taulukon oletusarvot ovat lausekkeen `new WorldPermissions()` luoman objektin alkuarvot.

| Kenttä | Tyyppi | Oletusarvo | Oikeuden mahdollistama toiminto | Ilman oikeutta |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()` palauttaa kunkin pelaajan todellisen käyttäjätunnisteen. | `GetUserId()` palauttaa jokaiselle pelaajalle arvon `00000000-0000-0000-0000-000000000000`. `GetUsername()` toimii kummassakin tapauksessa. |
| `FileStorageApiAllowed` | `bool` | `false` | [Tiedostotallennuksen](file-storage.md) rajapinta. | Jokainen `FileStorage`-kutsu paitsi `GetTotalCapacity()` aiheuttaa poikkeuksen, jonka viesti alkaa tekstillä `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | Pelaajan maailman tallennuskansioon kopioimien tiedostojen lukeminen. Nykyisessä pelibuildissa oikeus tarvitaan myös silloin, kun `WriteFile` luo tiedoston, jota ei vielä ole. | Yritys lukea tai poistaa tiedosto, jota ei ole tallennettu kyseisellä nimellä, aiheuttaa poikkeuksen `ArgumentNullException`. Sama tapahtuu kirjoitettaessa uutta tiedostoa ensimmäistä kertaa. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 Mt) | Tallennuskiintiö tavuina kaikelle maailman kirjoittamalle datalle. | Jos pelaaja ei ole koskaan vastannut kyseisen maailman pyyntöön, kiintiö on 0. |
| `HttpApiAllowed` | `bool` | `false` | Ei vielä mitään. Nykyisessä pelibuildissa skripteillä ei ole HTTP-rajapintaa, ja peli ainoastaan tallentaa valinnan. | |
| `HttpAllowedDomains` | `string[]` | `null` | Ei vielä mitään. Verkkotunnukset näytetään pelaajalle ja tallennetaan hänen valintansa mukana. Jokaisen merkinnän on alettava merkkijonolla `https://`. | |

Käyttäjätunnisteita koskeva valinta koskee myös muita kuin maailman omia skriptejä. `Player.GetUserId()` palauttaa arvon sen mukaan, minkä valinnan pelaaja on tehnyt nykyiselle maailmalle. Myös samalla peliasiakkaalla oleva prop saa siis todelliset käyttäjätunnisteet, jos pelaaja on myöntänyt maailmalle oikeuden niihin.

## Käyttöoikeuksien pyytäminen [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

Aseta maailman tarvitsemat oikeudet objektissa `WorldPermissions` ja välitä objekti metodille `Request`. Muiden kenttien oletusarvot säilyvät, joten tiedostotallennusta koskeva pyyntö sisältää myös 4 Mt:n tallennuskiintiön.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request` palaa heti kutsujalle. Metodi ei palauta pelaajan vastausta, vaan skripti saa sen myöhemmin tapahtumassa `OnWorldPermissionsChanged`. Jos pelaaja ohittaa pyynnön, vastausta ei tule lainkaan. Seuraavat säännöt määräävät, näytetäänkö pelaajalle pyyntöä.

| Sääntö | Vaikutus skriptiin |
| --- | --- |
| Enintään yksi pyyntö maailman latauskertaa kohti | Ensimmäinen pyyntö, joka avaa valintaikkunan, käyttää kyseisen latauskerran ainoan näyttökerran. Myöhemmällä `Request`-kutsulla ei ole vaikutusta saman käynnin aikana, vaikka se pyytäisi eri oikeuksia. Maailmaan liittyminen uudelleen aloittaa uuden latauskerran. |
| Pyyntö näytetään vain valintojen poiketessa | Jos pyyntö vastaa tarkalleen pelaajan kyseiselle maailmalle tallentamia valintoja (kaikki oikeuksien tilat, kiintiö ja verkkotunnusten luettelo), mitään ei avaudu. Mikä tahansa ero avaa valintaikkunan, myös aiempaa suppeampi pyyntö. |
| Valinnat tallennetaan maailmakohtaisesti | Vastaus tallennetaan kyseiselle maailmalle ja luetaan jokaisella myöhemmällä käynnillä myös pelin uudelleenkäynnistyksen jälkeen. |
| Pyyntö aikaisintaan metodissa `Start` | Peli nollaa latauskertakohtaisen rajoituksen ja lukee tallennetut valinnat vasta maailman latauduttua. Peli saattaa jättää metodissa `Awake` tai maailman latauksen aikaisessa `OnWorldPermissionsChanged`-kutsussa tehdyn pyynnön huomiotta, jos edellisessä maailmassa näytettiin jo pyyntö. |
| Liukusäätimen tarjoaman kiintiön pyytäminen | Pyynnön liukusäätimessä on vain kiinteitä arvoja, ja pelaajan vastaus tallentaa pyydettyä arvoa lähinnä olevan arvon. Jos pyydetty kiintiö ei kuulu asteikkoon, tallennettu valinta ei koskaan vastaa pyyntöä ja pelaajalta kysytään uudelleen jokaisella käynnillä. |
| Verkkotunnusten on alettava merkkijonolla `https://` | Tyhjä merkintä tai muu osoitemalli saa metodin `Request` aiheuttamaan poikkeuksen, jonka viesti on `only https protocol is allowed in http api`. Pelaajalle ei näytetä mitään. Korjaa luettelo ja pyydä oikeuksia uudelleen saman käynnin aikana, sillä näyttökertaa ei ole vielä käytetty. |

Kiintiön vaihtoehdot ovat 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512 ja 768 kt, samat lukuarvot megatavuina sekä 1, 2, 3, 4, 6, 8, 12 ja 16 Gt. Yksi kilotavu vastaa 1024 tavua. Oletusarvo 4 Mt kuuluu asteikkoon, samoin `64 * 1024`.

Osittainen vastaus tallennetaan sellaisenaan, joten jos pelaaja poistaa jonkin oikeuden käytöstä, tallennettu vastaus eroaa pyynnöstä seuraavalla käynnillä. Peli näyttää pyynnön uudelleen kerran kullakin käynnillä. Yleensä tämä on toivottu toimintatapa. Jos pyyntö halutaan näyttää vain kerran, ohita pyyntö, kun pelaaja on jo vastannut siihen.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## Pelaajalle näkyvä pyyntö [#what-the-player-sees]

Pyyntö avaa Quick Menu -valikon, jossa näkyy valintaikkuna otsikolla "World Requesting Permissions" ja tekstillä "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?" Ikkunassa on kaksi painiketta, Review ja Ignore.

Ignore sulkee valikon. Mitään ei tallenneta eikä skripti saa ilmoitusta, joten käsittele vastauksen puuttuminen kieltäytymisenä kyseisellä käynnillä. Review avaa Configure World Permissions -sivun, jonka otsikon alla näkyy maailmatunniste ja jossa kerrotaan, että vaihtovalinnat ovat valmiiksi maailman suosittelemissa asennoissa.

| Säädin | Toiminto |
| --- | --- |
| User Identity | Asettaa arvon `AccessUserIdentity`. Työkaluvihjeen mukaan oikeus kattaa myös käyttäjänimen, mutta vain käyttäjätunniste edellyttää oikeutta. |
| File Storage | Asettaa arvon `FileStorageApiAllowed`. |
| Read User Files | Asettaa arvon `FileStorageReadRawFiles`. Säädin ei ole käytettävissä, kun File Storage on poissa käytöstä. |
| Open Storage Folder | Avaa maailman `LocalStorage`-kansion Resurssienhallinnassa (Protonilla Winen omassa tiedostoselaimessa). |
| File Storage Limit | Liukusäädin, jolla valitaan kiintiö asteikolta. Arvo näkyy tekstinä, esimerkiksi "4 MB". Säädin ei ole käytettävissä, kun File Storage on poissa käytöstä. |
| HTTPS Requests | Asettaa arvon `HttpApiAllowed`. Pyynnössä luetellut verkkotunnukset näkyvät säätimen alla. |
| Apply | Tallentaa valinnat kyseiselle maailmalle ja välittää ne skriptille. |

Kaikki vaihtovalinnat vastaavat aluksi pyydettyjä oikeuksia, mutta pelaaja voi muuttaa mitä tahansa valintaa ja säätää kiintiötä suuremmaksi tai pienemmäksi ennen Apply-painikkeen painamista. Pelaaja voi siis myöntää kaikki oikeudet, osan niistä (esimerkiksi tiedostotallennuksen ilman Read User Files -oikeutta tai pyydettyä pienemmän kiintiön) tai kieltäytyä kaikista. Skriptin on käsiteltävä jokainen vaihtoehto.

## Vastauksen välittäminen skriptille [#when-your-script-learns-the-answer]

Määrittele jompikumpi tapahtuman muoto missä tahansa maailman `WasmBehaviour`-komponentissa.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

Peli kutsuu tapahtumankäsittelijää kerran maailman latautuessa ja välittää pelaajan aiemmin tälle maailmalle tallentamat valinnat (kaikki oikeudet poissa käytöstä ja kiintiö 0, jos pelaaja ei ole koskaan vastannut). Käsittelijää kutsutaan uudelleen aina, kun pelaaja painaa tämän maailman Apply-painiketta joko pyynnössä tai myöhemmin valikossa. Tapahtuma välitetään kaikille sen määritteleville skriptikomponenteille, myös passiivisissa objekteissa oleville. Peli päivittää arvon `WorldPermissions.CurrentPermissions` ennen tapahtumaa, ja mahdollinen parametri on sama objekti. Ensimmäiseen kutsuun asti `CurrentPermissions` sisältää ensimmäisessä taulukossa esitetyt luokan oletusarvot.

Uusi valinta vaikuttaa jo tapahtumankäsittelijän sisällä rajapintaan `FileStorage`, joten tallennuksen voi ladata siellä. `Player.GetUserId()` on poikkeus. Kun kutsu johtuu pelaajan painamasta Apply-painikkeesta, `GetUserId()` palauttaa edelleen aiemman valinnan mukaisen arvon tapahtumankäsittelijän paluuseen asti. Lue käyttäjätunnisteet seuraavassa ruudussa, esimerkiksi asettamalla lippu, jonka `Update` käsittelee.

Sieppaa poikkeukset tapahtumankäsittelijän sisällä. Useimpien tapahtumien yhteydessä peli sieppaa ja kirjaa lokiin skriptistä välittyvän poikkeuksen. Tässä tapahtumassa kutsu kuitenkin keskeytyy poikkeuksen aiheuttaneen skriptin kohdalla, jolloin jäljellä olevat skriptit eivät saa tapahtumaa (`WorldPermissions.CurrentPermissions` sisältää jo uuden valinnan). Lokissa näkyy `TrapException` ilman skriptin aiheuttaman poikkeuksen tyyppiä tai viestiä. Skriptit jatkavat toimintaansa ja saavat myöhemmät tapahtumat, mutta jos näin käy pelaajan painettua Apply-painiketta, `Player.GetUserId()` palauttaa aiemman valinnan mukaisia arvoja maailman seuraavaan lataukseen asti.

## Valinnan muuttaminen tai peruuttaminen myöhemmin [#changing-or-revoking-a-choice-later]

Pelaaja voi muuttaa vastaustaan milloin tahansa. Avaa päävalikosta maailman tietosivu ja paina Permissions-painiketta. Sama sivu avautuu, ja siinä näkyvät tallennetut valinnat. Apply-painike tulee käytettäväksi, kun jotain muutetaan. Jos kyseessä on pelaajan nykyinen maailma, skripti saa tapahtuman `OnWorldPermissionsChanged` heti.

Pelaaja voi myös peruuttaa oikeuksia. Kun File Storage poistetaan käytöstä, jokainen `FileStorage`-kutsu aiheuttaa siitä hetkestä alkaen jälleen poikkeuksen. Lopeta siis tallentaminen tapahtumankäsittelijässä ennen seuraavaa tallennusyritystä.

## Propit ja avatarit [#props-and-avatars]

Rajapinta on olemassa myös propeissa ja avatareissa, mutta siellä siitä ei ole käytännön hyötyä. `Request`-kutsu kääntyy ja palaa kutsujalle näyttämättä pyyntöä tai aiheuttamatta poikkeusta. Prop ei koskaan saa tapahtumaa `OnWorldPermissionsChanged`, joten sen `CurrentPermissions` säilyttää luokan oletusarvot. Sama koskee muiden pelaajien peliasiakkailla olevia kopioita avatarista. Nykyisessä pelibuildissa peli välittää maailman tapahtuman `OnWorldPermissionsChanged` avatarille sen käyttäjän omalla peliasiakkaalla, joten siellä `CurrentPermissions` vastaa maailman valintoja. Avatar ei silti voi pyytää oikeuksia eikä käyttää rajapintaa `FileStorage`. Jos samaa koodia käytetään useissa sisältötyypeissä, rajaa käyttöoikeuksia käsittelevä osa ehdolla `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## Testaus [#testing]

Peli tallentaa vastauksen tiedostoon `WasmPermissions.json` maailman kansiossa tiedostotallennuksen käyttämän `LocalStorage`-kansion vierelle.

| Järjestelmä | Kansio |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux ja Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` pelin sisältävässä Steam-kirjastossa |

Maailmatunniste on käyttöoikeussivun otsikon alla näkyvä tunniste. Build & Test -istunnossa CCK antaa testibuildille oman tunnisteen julkaistun maailman tunnisteen sijaan, joten testi-istuntojen valinnat ja tiedostot pysyvät erillään.

1. Testaa maailma Build & Test -toiminnolla ja vastaa pyyntöön.
2. Poistu maailmasta, poista `WasmPermissions.json` (tai koko maailman kansio, jos myös tallennukset on tarkoitus poistaa) ja lataa maailma uudelleen. Peli lukee tiedoston maailman latautuessa, joten sen poistaminen maailmassa ollessa ei vaikuta ennen seuraavaa latauskertaa.
3. Toista testi jokaisella vastausvaihtoehdolla: Apply kaikki oikeudet käytössä, Apply File Storage käytössä ja Read User Files poissa käytöstä, Apply kaikki oikeudet poissa käytöstä, pyydettyä pienempi kiintiö ja Ignore.
4. Muuta vastausta julkaistun maailman tietosivulla ollessasi kyseisessä maailmassa ja tarkista, että skripti mukautuu muutokseen.

Kirjaa tapahtuman välittämä vastaus lokiin esimerkiksi kutsulla `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`, sillä peli ei itse kirjaa pyynnöstä lokiin mitään. Sivulla [Kääntäjän virheet ja virheenkorjaus](errors-and-debugging.md#where-the-log-is) kerrotaan, mistä loki löytyy.

## Kokonainen esimerkki [#complete-example]

Tämä maailmaskripti muistaa musiikin äänenvoimakkuuden käyntien välillä. Skripti toimii myös ilman tiedostotallennusta, mutta äänenvoimakkuus palautuu oletusarvoon seuraavalla käynnillä ja pelaajalle näkyvä teksti kertoo syyn. Jos tiedostotallennus on sallittu ilman Read User Files -oikeutta, skripti voi päivittää olemassa olevan tallennuksen, mutta ei voi luoda uutta nykyisessä pelibuildissa, joten skripti kertoo siitä. Jos pelaaja valitsee arvon ennen tiedostotallennuksen sallimista, skripti säilyttää arvon ja tallentaa sen heti saatuaan oikeuden. Epäonnistunut kirjoitusyritys (liian pieni kiintiö tai juuri peruutettu tallennusoikeus) kirjataan lokiin, ja liukusäädin pysyy toiminnassa.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

Kytke käyttöliittymän Slider-komponentin On Value Changed -tapahtuma metodiin `SetVolume` ja määritä musiikin äänilähde ja tekstikenttä Inspector-ikkunassa. Käy sitten läpi edellä kuvatut testivaiheet. Liukusäätimen tulee toimia kaikilla vastauksilla, ja äänenvoimakkuuden tulee palautua seuraavalla käynnillä vain, kun kaikki pyydetyt oikeudet on myönnetty.

## Aiheesta lisää [#related]

Sivu [Tiedostotallennus](file-storage.md) käsittelee näillä oikeuksilla käytettäväksi saatavaa rajapintaa, sen kiintiötä ja nykyisen pelibuildin erityispiirteitä. Sivu [Käyttöoikeudet ja pääsynhallinta](permissions.md) kuvaa tarkistukset, jotka koskevat kaikkia skriptejä pelaajan myöntämistä oikeuksista riippumatta. [Verkkoliikenne](networking.md) ei edellytä erillistä käyttöoikeutta.
