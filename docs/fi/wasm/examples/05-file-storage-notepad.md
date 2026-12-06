---
title: "05: Tiedostoon tallentava muistio"
description: Maailman muistio vastaanottaa tekstin käyttöliittymätapahtumien kautta ja pyytää maailman käyttöoikeudet, jotta teksti voidaan tallentaa levylle FileStorage-rajapinnalla.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Muistio toimii vain maailmoissa ja säilyttää tekstin levyllä istuntojen välillä. Uudelleenkytketty pysyvä kutsu välittää `TMP_InputField`-komponentin tapahtuman `onValueChanged(string)` metodiin `OnTextChanged(string)`. Tallennus-, lataus- ja tyhjennyspainikkeet käsittelevät muistiota `FileStorage`-rajapinnan kautta, ja tiedostosta ladattu teksti palautetaan syöttökenttään. Ensimmäisellä suorituskerralla skripti pyytää käyttöoikeutta `FileStorageApiAllowed` ja 64 kilotavun tallennuskiintiötä. Jos käyttäjä epää käyttöoikeuden, muistion käyttöliittymä pysyy käytössä ja näyttää tilaviestin.

## Maailman skenen valmistelu [#scene-setup-world-context]

1. Luo maailmakoordinaatistossa renderöitävä `Canvas`.
2. Lisää lapsiobjektiin tekstinsyöttöä varten `TMP_InputField` ja salli halutessasi usean rivin syöttö.
3. Lisää halutessasi lapsiobjektiin `TextMeshProUGUI` näyttämään tiedostosta ladattu teksti.
4. Lisää tilaviestejä varten oma lapsiobjekti, jossa on `TextMeshProUGUI`.
5. Luo kolme lapsiobjektia, joissa kussakin on `Button`-komponentti, ja nimeä ne `SaveBtn`, `LoadBtn` ja `ClearBtn`.
6. Liitä `Notepad`-skripti GameObjectiin ja aseta kenttään `Input Field` komponentti `TMP_InputField`, kenttään `Display Label` ladatun tekstin näyttävä tekstikomponentti ja kenttään `Status Label` tilaviestien tekstikomponentti. Jätä ladatun tekstin viite tyhjäksi, jos skenessä ei ole sille omaa tekstikomponenttia. Kentässä `File Name` on oletuksena `"notepad.txt"`.
7. Lisää `TMP_InputField`-komponentin `On Value Changed (String)` -luetteloon kutsu, jonka kohteena on `Notepad`, ja valitse dynaaminen `OnTextChanged`, jotta skripti saa kentän koko senhetkisen tekstin jokaisella näppäinpainalluksella.
8. Kytke kunkin painikkeen `Button.OnClick ()` sitä vastaavaan metodiin `OnSaveClicked`, `OnLoadClicked` tai `OnClearClicked`.
9. Lisää maailman juuriobjektiin `CCKWasmProjectDescriptor`.

## Koodi [#code]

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

Esimerkin koodi on tiedostossa `examples/05_Notepad.cs`.

TMPro-rajapinnan sidonnat kattavat myös `TMP_InputField`-komponentin, sen `text`-ominaisuuden ja metodin `SetTextWithoutNotify`. Kun skripti lataa tai tyhjentää tekstin, se asettaa kentän arvon metodilla `SetTextWithoutNotify`, jotta muutos ei laukaise tapahtumaa `onValueChanged` ja sitä kautta uutta kutsua metodiin `OnTextChanged`. Kummassakin tapauksessa kentän arvon muuttaminen edellyttää, että kenttä kuuluu skriptin omaan sisältöön (käyttöalue `Self`).

## Käyttöoikeuspyynnön vaiheet [#permission-flow]

1. Ensimmäisellä suorituskerralla `Start` kutsuu metodia `WorldPermissions.Request(...)`, jolloin avautuu käyttöoikeussivu. Käyttäjä voi myöntää oikeuden, muuttaa tallennuskiintiötä tai evätä oikeuden. Pyyntö sisältää myös oikeuden `FileStorageReadRawFiles`, koska pelin nykyisessä buildissa uuden tiedoston ensimmäinen tallennus aiheuttaa muuten poikkeuksen. Tätä poikkeusta käsitellään sivulla [Tiedostotallennus](../file-storage.md#differences-in-the-current-game-build). Tallennusta ympäröivä `try`/`catch`-rakenne ottaa poikkeuksen kiinni ja näyttää siitä tilaviestin.
2. Isäntä välittää pelitapahtuman `OnWorldPermissionsChanged`, jonka metodi tunnistetaan nimen perusteella ilman attribuuttia. Skripti lukee sitten arvon `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` uudelleen ja päivittää tilaviestin.
3. Seuraavissa istunnoissa peli lukee tallennetut käyttöoikeudet tiedostosta `WasmPermissions.json` ennen skriptin suoritusta, joten aiemmin myönnetty `FileStorageApiAllowed` on heti voimassa. Kenttä `permissionsRequested` estää vain pyynnön toistumisen saman istunnon aikana.

Käyttäjä voi muuttaa käyttöoikeuksia milloin tahansa CVR:n käyttöliittymässä, jolloin skripti saa uudelleen tapahtuman `OnWorldPermissionsChanged`. Käyttäjälle näytettävä käyttöoikeuspyyntö esitellään sivulla [Maailman käyttöoikeudet](../world-permissions.md).

## Tiedostojen rakenne levyllä [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Jokaisen datatiedoston alussa on otsake `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, jonka jälkeen tulee XOR-salattu sisältö. Tiedot tallennetaan ensin väliaikaiseen `.part.wasmdata`-tiedostoon, joka korvaa vanhan tiedoston vasta, kun kirjoitus on valmis. Rajapinta ja tiedostomuoto kuvataan kokonaisuudessaan sivulla [Tiedostotallennus](../file-storage.md).

## Käyttöoikeusmalli [#permission-model]

`FileStorage.*`, `WorldPermissions.Request` ja `WorldSettings.*` sidotaan vain maailman linkittäjässä. Propin tai avatarin moduulia varten isäntä tarjoaa näille tuonneille tyhjät tyngät, joten kutsuilla ei ole vaikutusta ja ne palauttavat oletusarvot. Maailmassa jokainen `FileStorage`-kutsu tarkistaa lisäksi käyttöoikeuden `FileStorageApiAllowed` ja tallennuskiintiön. Tekstinkäsittely sekä kutsut `Encoding.UTF8.GetBytes` ja `GetString` ovat tavallista vierasmoduulin C#-koodia, joka ei tarvitse sidontoja.

## Käyttöoikeuden epääminen ja peruminen [#when-permission-is-denied]

Jokainen tapahtumankäsittelijä tarkistaa arvon `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` uudelleen ennen tiedostorajapinnan käyttöä ja tekee tiedostokutsun `try`/`catch`-rakenteessa. Jos käyttäjä epää käyttöoikeuden tai peruu sen myöhemmin, käyttöliittymä pysyy käytössä ja tallennus-, lataus- ja tyhjennystoiminnot ilmoittavat tilaviestissä, miksi toiminto ei onnistunut.

## Esimerkin laajentaminen [#extending-it]

| Laajennus | Toteutus |
| --- | --- |
| Useita muistiinpanoja | Lisää `public`-metodi, jolla on attribuutti `[ExternallyVisible]` ja allekirjoitus `void SetFileName(string)`. Kytke se `TMP_Dropdown`-komponenttiin. |
| Automaattinen tallennus | Merkitse teksti muuttuneeksi metodissa `OnTextChanged` ja tallenna metodissa `Update`, kun viimeisestä näppäinpainalluksesta on kulunut sekunti. |
| Tallennuskiintiön näyttö | Lue `FileStorage.GetTotalSize()` ja `FileStorage.GetTotalCapacity()` muutaman sekunnin välein ja näytä esimerkiksi `"Used: 12.3 KB of 64.0 KB"`. |
| Binäärimuodot | Kokoa tallennettavat tiedot tyypillä `WasmScripting.BufferWriter` ja anna `writer.Span` metodille `FileStorage.WriteFile`. Lue tiedot takaisin lausekkeella `new BufferReader(file.Bytes)`. [Itsekseen etenevä peli](world/idle.md) käyttää tätä tapaa. |

Merkkijonon välitys syöttökentästä metodiin `OnTextChanged` kuvataan sivulla [Unity-tapahtumien uudelleenkytkentä](../unity-events-rewiring.md).
