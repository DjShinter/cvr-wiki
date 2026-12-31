---
title: "05: Tiedostoon tallentava muistio"
description: "Maailman muistio tallentaa tekstin levylle FileStorage-rajapinnalla, pyytää maailman käyttöoikeudet ja vastaanottaa syötteen käyttöliittymätapahtumista."
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Maailman muistio säilyttää tekstin pelaajan tietokoneella käyntikertojen välillä. Pelaaja kirjoittaa `TMP_InputField`-kenttään tekstiä, jonka voi tallentaa Save-painikkeella `FileStorage`-tiedostoon, ladata takaisin Load-painikkeella ja poistaa Clear-painikkeella. Ensimmäisellä latauskerralla skripti pyytää pelaajalta tiedostotallennuksen käyttöoikeutta ja 64 kilotavun tallennuskiintiötä. Jos pelaaja epää käyttöoikeuden, muistio pysyy käytössä ja näyttää tilaviestin. Tiedostotallennus on käytettävissä vain maailmoissa.

## Skenen valmistelu [#scene-setup]

1. Luo maailmaan maailmakoordinaatistossa näkyvä `Canvas`.
2. Lisää lapsiobjektiin tekstinsyöttöä varten `TMP_InputField`. Salli halutessasi usean rivin syöttö.
3. Lisää lapsiobjektiin `TextMeshProUGUI` tilaviestejä varten ja halutessasi toinen näyttämään tiedostosta ladattu teksti.
4. Lisää kolme lapsiobjektia, joissa kussakin on `Button`-komponentti, ja nimeä ne `SaveBtn`, `LoadBtn` ja `ClearBtn`.
5. Luo GameObject, jossa on `Notepad`-komponentti. Aseta `Input Field` -kenttään syöttökenttä, `Status Label` -kenttään tilaviestien tekstikomponentti ja `Display Label` -kenttään ladatun tekstin näyttävä tekstikomponentti (tai jätä kenttä tyhjäksi). Kentässä `File Name` on oletuksena `notepad.txt`.
6. Lisää syöttökentän On Value Changed (String) -luetteloon kutsu, jonka kohteena on `Notepad`. Valitse luettelon yläosan dynaamisista vaihtoehdoista `OnTextChanged`, jotta skripti saa kentän koko senhetkisen tekstin jokaisella näppäinpainalluksella.
7. Valitse kunkin painikkeen On Click () -luettelosta sitä vastaava metodi `OnSaveClicked`, `OnLoadClicked` tai `OnClearClicked`.

## Koodi [#code]

Skripti on tarkoitettu maailmaan.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

Skripti on myös ladattavissa tiedostona [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Skriptit voivat käyttää `TMP_InputField`-komponenttia, myös sen `text`-ominaisuutta ja metodia `SetTextWithoutNotify`. Kun skripti lataa tai tyhjentää tekstin, se käyttää metodia `SetTextWithoutNotify`, jotta kentän arvon muuttaminen ei laukaise On Value Changed -tapahtuman kautta uutta kutsua metodiin `OnTextChanged`. Kuten muissakin kirjoitustoiminnoissa, syöttökentän on kuuluttava skriptin omaan maailmaan.

## Pelaajalle näkyvä käyttöoikeuspyyntö [#what-the-player-sees]

`WorldPermissions.Request(...)` metodissa `Start` avaa Quick Menu -valikon, jossa näkyy "World Requesting Permissions" -ilmoitus. Ilmoituksessa kysytään, haluaako pelaaja tarkastella käyttöoikeuksia, ja siinä on painikkeet Review ja Ignore. Review avaa Configure World Permissions -sivun, jossa on pyynnön mukaiset esivalinnat kohdissa File Storage ja Read User Files sekä tallennuskiintiön liukusäädin, jossa lukee "File Storage Limit: 64 KB". Pelaaja voi muuttaa mitä tahansa näistä asetuksista ja hyväksyy valintansa Apply-painikkeella.

Peli näyttää ilmoituksen enintään kerran maailman latauskertaa kohti ja vain, jos pyyntö poikkeaa pelaajan aiemmin kyseiselle maailmalle tallentamista valinnoista. Vertailussa huomioidaan kaikki kentät, myös tallennuskiintiö. Jos pelaaja on muuttanut liukusäätimen arvoa, seuraava pyyntö maailmaan palaamisen jälkeen poikkeaa tallennetuista valinnoista ja ilmoitus näkyy uudelleen.

## Käyttöoikeuspyynnön vaiheet [#permission-flow]

1. Kun maailma latautuu, peli lukee pelaajan kyseiselle maailmalle tallentamat valinnat ja skriptin `OnWorldPermissionsChanged` suoritetaan niiden mukaisesti. Metodi tunnistetaan nimen perusteella, joten attribuuttia ei tarvita. Ensimmäisellä käyntikerralla mitään käyttöoikeutta ei ole vielä myönnetty.
2. `Start` lähettää pyynnön. Pyyntö sisältää myös käyttöoikeuden `FileStorageReadRawFiles`, koska pelin nykyisessä buildissa uuden tiedoston ensimmäinen tallennus aiheuttaa muuten poikkeuksen (katso [Tiedostotallennus](../file-storage.md#differences-in-the-current-game-build)). Tallennuksen ympärillä oleva `try`/`catch`-rakenne ilmoittaa tästä tilaviestissä.
3. Kun pelaaja painaa Apply-painiketta, peli tallentaa valinnat ja `OnWorldPermissionsChanged` suoritetaan uudelleen. Skripti lukee arvon `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` uudelleen ja lataa muistiinpanon.
4. Myöhemmillä käyntikerroilla tallennetut valinnat välitetään samalla tavalla, joten muistiinpano latautuu ilman käyttöoikeuspyyntöä. `permissionsRequested` estää vain pyynnön toistumisen saman istunnon aikana.

Pelaaja voi myöhemmin avata maailman käyttöoikeussivun uudelleen pelin valikosta. Kun pelaaja vahvistaa muutoksen, skripti saa jälleen tapahtuman `OnWorldPermissionsChanged`. Käyttöoikeuspyyntö kuvataan tarkemmin sivulla [Maailman käyttöoikeudet](../world-permissions.md).

## Käyttöoikeuden epääminen [#when-permission-is-denied]

Kaikki `FileStorage`-kutsut paitsi `GetTotalCapacity()` aiheuttavat poikkeuksen, jos File Storage ei ole käytössä. Virheilmoituksen ensimmäinen rivi on `File Storage API is currently not permitted.` ja toinen rivi `You must request permissions from the user and the user must accept.` Siksi Save- ja Load-toiminnot tarkistavat ensin arvon `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, ja jokainen tapahtumankäsittelijä ympäröi tiedostokutsut `try`/`catch`-rakenteella (Clear luottaa pelkästään poikkeuksen käsittelyyn). Jos pelaaja epää käyttöoikeuden tai peruu sen myöhemmin, käyttöliittymä pysyy käytössä ja Save-, Load- ja Clear-toiminnot ilmoittavat tilaviestissä, mikä meni vikaan.

Virheitä voivat aiheuttaa myös tallennuskiintiö (rajan ylittävä kirjoitus aiheuttaa poikkeuksen `The directory size limit was reach...`), 1 000 tiedoston enimmäismäärä ja tiedostonimet. Tiedostonimistä poistetaan kielletyt merkit ja nimet lyhennetään noin 100 merkkiin. Nimeä, jonka pääte on `.wasmdata`, ei hyväksytä. Pelin nykyisessä buildissa `ReadFile` aiheuttaa poikkeuksen, jos tiedostoa ei ole, joten skripti tarkistaa ensin tiedoston olemassaolon metodilla `FileExists`.

## Muistiinpanon tallennuspaikka [#where-the-note-is-saved]

Peli säilyttää kunkin maailman tiedot polussa `%LOCALAPPDATA%\ChilloutVR\WorldData\` maailman tunnisteen mukaan nimetyssä kansiossa. Skriptin kirjoittamat tiedostot tallennetaan salattuina sen `LocalStorage`-kansioon ja pelaajan käyttöoikeusvalinnat kansion viereiseen `WasmPermissions.json`-tiedostoon. Käyttöoikeussivun Open Storage Folder -painike avaa `LocalStorage`-kansion.

Build & Test antaa maailmalle oman, julkaistun maailman tunnisteesta erillisen tunnisteen. Testi-istunnolla on siis oma kansionsa, tallennettu muistiinpanonsa ja tallennetut käyttöoikeusvalintansa, ja julkaistu maailma näyttää käyttöoikeuspyynnön uudelleen. Käyttöoikeussivulla (avaa se pyynnön Review-painikkeella) näkyy maailman tunniste sivun otsikon alla, ja Open Storage Folder -painike avaa kyseisen maailman `LocalStorage`-kansion.

Aloita testaus alusta poistamalla `WasmPermissions.json`, jolloin käyttöoikeuspyyntö näkyy uudelleen. Poista koko kansio, jos myös tallennettu muistiinpano on tarkoitus poistaa.

## Tuetut sisältötyypit [#where-it-works]

`FileStorage`, `WorldPermissions` ja `OnWorldPermissionsChanged` on tarkoitettu maailmoille. Propissa kutsut kääntyvät, mutta niillä ei ole vaikutusta. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` pysyy arvossa `false`, joten skripti näyttää jatkuvasti viestin "Waiting for storage permission...". Avatarissa jopa tilaviestin kirjoittaminen tekstikomponenttiin aiheuttaa pelin nykyisessä buildissa poikkeuksen, joten mitään ei näy. Pelaajan oman avatarin paikallinen kopio saa kyllä maailman tapahtuman `OnWorldPermissionsChanged`, mutta sen `FileStorage`-kutsuilla ei silti ole vaikutusta ([Maailman käyttöoikeudet](../world-permissions.md#props-and-avatars)). Tekstinkäsittely ja `Encoding.UTF8` toimivat kaikissa sisältötyypeissä.

`FileStorage` on pelaaja- ja maailmakohtainen. Jokaisella pelaajalla on omalla tietokoneellaan oma `notepad.txt`-tiedosto, jota kukaan muu ei voi lukea.

## Testaus [#test-it]

1. Käytä CCK:n koontipaneelin Build & Test -toimintoa. Kun maailma latautuu, käyttöoikeuspyyntö tulee näkyviin. Paina Review, tarkista, että File Storage ja Read User Files ovat käytössä, ja paina Apply. Tilaviestinä näkyy "No saved note." (skripti asettaa ensin viestin "Permission granted.", mutta lataus korvaa sen saman ruudun aikana).
2. Kirjoita jotakin ja paina Save. Tilaviesti kertoo, kuinka monta tavua tallennettiin.
3. Liity maailmaan uudelleen ja paina Load (tai odota hetki, koska skripti lataa tekstin käynnistyessään). Teksti tulee takaisin näkyviin.
4. Poista `WasmPermissions.json` edellä kuvatulla tavalla, liity uudelleen ja paina tällä kertaa Ignore. Save, Load ja Clear ilmoittavat nyt tilaviestissä puuttuvasta käyttöoikeudesta.

## Esimerkin laajentaminen [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Useita muistiinpanoja | Lisää `public`-metodi, jolla on attribuutti `[ExternallyVisible]` ja allekirjoitus `void SetFileName(string)`. Kytke se `TMP_Dropdown`-komponenttiin. |
| Automaattinen tallennus | Merkitse teksti muuttuneeksi metodissa `OnTextChanged` ja tallenna metodissa `Update`, kun viimeisestä näppäinpainalluksesta on kulunut sekunti. |
| Tallennuskiintiön näyttö | Lue `FileStorage.GetTotalSize()` ja `FileStorage.GetTotalCapacity()` muutaman sekunnin välein ja näytä `"Used: 12.3 KB of 64.0 KB"`. |
| Binäärimuodot | Kokoa tallennettavat tiedot tyypillä `WasmScripting.BufferWriter` ja anna `writer.Span` metodille `FileStorage.WriteFile`. Lue tiedot takaisin lausekkeella `new BufferReader(file.Bytes)`. [Joutopeli](world/idle.md) käyttää tätä tapaa. |

Tekstin välitys syöttökentästä metodiin `OnTextChanged` kuvataan sivulla [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md).
