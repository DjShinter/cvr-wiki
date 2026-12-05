---
title: "05: Tiedostoon tallentava muistio"
description: Maailman muistio tallentaa tekstin levylle FileStorage-rajapinnalla, pyytää maailman käyttöoikeudet ja ottaa syötteen vastaan käyttöliittymätapahtumista.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Tämä vain maailmoissa toimiva muistio säilyttää tekstin levyllä istuntojen välillä. Pysyvän kutsun uudelleenkytkentä ohjaa `TMP_InputField`-kentän tapahtuman `onValueChanged(string)` metodiin `OnTextChanged(string)`. Tallennus-, lataus- ja tyhjennyspainikkeilla voit käsitellä `FileStorage`-tiedostoa, ja ladattu teksti palautuu syöttökenttään. Ensimmäisellä ajokerralla skripti pyytää oikeutta `FileStorageApiAllowed` ja 64 kilotavun tallennuskiintiötä. Jos käyttäjä kieltää käyttöoikeuden, muistion käyttöliittymä toimii edelleen ja kertoo tilanteesta tilaviestillä.

## Skenen valmistelu (maailman konteksti)

1. Luo maailmakoordinaatistossa näkyvä `Canvas`.
2. Lisää sen alle tekstinsyöttöön `TMP_InputField`. Voit halutessasi sallia useita rivejä.
3. Lisää halutessasi `TextMeshProUGUI`, joka näyttää ladatun tekstin.
4. Lisää `TextMeshProUGUI` tilaviesteille.
5. Lisää kolme `Button`-lapsiobjektia nimillä `SaveBtn`, `LoadBtn` ja `ClearBtn`.
6. Luo GameObject ja liitä siihen `Notepad`-skripti. Aseta `Input Field` viittaamaan komponenttiin `TMP_InputField`, `Display Label` ladatun tekstin näyttävään komponenttiin ja `Status Label` tilaviestien tekstikomponenttiin. Voit jättää ladatun tekstin viitteen tyhjäksi. Kentän `File Name` oletusarvo on `"notepad.txt"`.
7. Kytke `TMP_InputField` lisäämällä sen `On Value Changed (String)` -luetteloon kutsu, jonka kohde on `Notepad`. Valitse dynaaminen `OnTextChanged`, jotta skripti saa nykyisen tekstin jokaisella näppäinpainalluksella.
8. Kytke painikkeet niin, että kunkin `Button.OnClick ()` kutsuu vastaavaa metodia `OnSaveClicked`, `OnLoadClicked` tai `OnClearClicked`.
9. Lisää `CCKWasmProjectDescriptor` maailman juuriobjektiin.

## Koodi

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

Lähdetiedosto on `examples/05_Notepad.cs`.

TMPro-rajapinnan sidontoihin kuuluu `TMP_InputField`, mukaan lukien `text` ja `SetTextWithoutNotify`. Skripti käyttää metodia `SetTextWithoutNotify` ladatessaan tai tyhjentäessään tekstin, jotta kenttään kirjoittaminen ei käynnistä uutta `onValueChanged`-tapahtumaa ja kutsu uudelleen metodia `OnTextChanged`. Kumpikin kirjoitus edellyttää, että kenttä kuuluu omaan sisältöösi (käyttöalue `Self`).

## Käyttöoikeuden pyytäminen

1. Ensimmäisellä ajokerralla `Start` kutsuu metodia `WorldPermissions.Request(...)`. Käyttöoikeussivu avautuu, ja käyttäjä voi myöntää oikeuden, muuttaa tallennuskiintiötä tai evätä oikeuden. Pyyntö sisältää oikeuden `FileStorageReadRawFiles`, koska pelin nykyisessä koontiversiossa uuden tiedoston ensimmäinen tallennus aiheuttaa ilman sitä poikkeuksen (katso [Tiedostotallennustila](../file-storage.md#differences-in-the-current-game-build)). Tallennuksen `try`/`catch`-rakenne kertoo tilanteesta tilaviestillä.
2. Isäntä käynnistää pelitapahtuman `OnWorldPermissionsChanged`. Metodi tunnistetaan nimen perusteella, joten attribuuttia ei tarvita. Skripti lukee arvon `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` uudelleen ja päivittää tilaviestin.
3. Seuraavissa istunnoissa tallennetut käyttöoikeudet luetaan tiedostosta `WasmPermissions.json` ennen skriptin ajoa, joten myönnetty `FileStorageApiAllowed` on jo voimassa. `permissionsRequested` estää vain uuden kyselyn saman istunnon aikana.

Käyttäjä voi muuttaa käyttöoikeuksia milloin tahansa CVR:n käyttöliittymässä. Skripti saa silloin uudelleen tapahtuman `OnWorldPermissionsChanged`. Sivulla [Maailman käyttöoikeudet](../world-permissions.md) näet, miltä käyttöoikeuspyyntö näyttää käyttäjälle.

## Tiedostot levyllä

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Kukin datatiedosto alkaa rakenteella `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, jota seuraa XOR-salattu sisältö. Tiedot kirjoitetaan ensin `.part.wasmdata`-tiedostoon, joka korvaa vanhan tiedoston kirjoituksen valmistuttua. Koko rajapinta ja tiedostomuoto kuvataan sivulla [Tiedostotallennustila](../file-storage.md).

## Käyttöoikeusmalli

`FileStorage.*`, `WorldPermissions.Request` ja `WorldSettings.*` sidotaan vain maailman linkittäjässä. Esineen tai avatarin moduulissa isäntä täyttää nämä tuonnit tyhjillä tyngillä, joten kutsut vain palauttavat oletusarvot. Maailmassa jokainen `FileStorage`-kutsu tarkistaa myös oikeuden `FileStorageApiAllowed` ja tallennuskiintiön. Tekstinkäsittely sekä kutsut `Encoding.UTF8.GetBytes` ja `GetString` suoritetaan vierasmoduulin C#-koodissa ilman sidontaa.

## Kun käyttöoikeutta ei myönnetä

Jokainen käsittelijä tarkistaa arvon `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` uudelleen ennen tiedostorajapinnan käyttöä ja tekee kutsun `try`/`catch`-rakenteessa. Jos käyttäjä epää oikeuden tai peruu sen myöhemmin, käyttöliittymä toimii edelleen. Tallennus, lataus ja tyhjennys kertovat tilaviestillä, mikä meni pieleen.

## Esimerkin laajentaminen

| Laajennus | Toteutus |
| --- | --- |
| Useita muistiinpanoja | Lisää `public`-metodi, jolla on attribuutti `[ExternallyVisible]` ja allekirjoitus `void SetFileName(string)`. Kytke se `TMP_Dropdown`-komponenttiin. |
| Automaattinen tallennus | Merkitse teksti muuttuneeksi metodissa `OnTextChanged` ja tallenna metodissa `Update`, kun viimeisestä näppäinpainalluksesta on kulunut sekunti. |
| Tallennuskiintiön näyttö | Lue `FileStorage.GetTotalSize()` ja `FileStorage.GetTotalCapacity()` muutaman sekunnin välein ja näytä esimerkiksi `"Used: 12.3 KB of 64.0 KB"`. |
| Binäärimuodot | Kokoa tallennettavat tiedot tyypillä `WasmScripting.BufferWriter` ja anna `writer.Span` metodille `FileStorage.WriteFile`. Lue tiedot takaisin lausekkeella `new BufferReader(file.Bytes)`. [Itsekseen etenevä peli](world/idle.md) käyttää tätä tapaa. |

Sivulla [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md) kerrotaan, miten merkkijono kulkee syöttökentästä metodiin `OnTextChanged`.
