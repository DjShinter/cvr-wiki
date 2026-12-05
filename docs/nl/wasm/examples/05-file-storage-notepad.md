---
title: "05: Kladblok met bestandsopslag"
description: Een kladblok voor werelden dat tekst opslaat met FileStorage, wereldrechten aanvraagt en invoer via UI-gebeurtenissen ontvangt.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Dit kladblok werkt in werelden en bewaart tekst tussen sessies op schijf. De opgeslagen aanroep van `onValueChanged(string)` op het `TMP_InputField` wordt omgeleid naar `OnTextChanged(string)`. Met de knoppen Save, Load en Clear sla je tekst op in een `FileStorage`-bestand, laad je die terug in het invoerveld of wis je de tekst. De eerste keer vraagt het script `FileStorageApiAllowed` aan met een quota van 64 KB. Als de gebruiker weigert, blijft de UI werken en verschijnt er een statusmelding.

## Scène instellen (wereldcontext)

1. Maak een `Canvas` in de wereldruimte.
2. Voeg een onderliggend `TMP_InputField` toe voor tekstinvoer. Je kunt meerdere regels toestaan.
3. Voeg eventueel een onderliggend `TextMeshProUGUI`-object toe om de geladen tekst te tonen.
4. Voeg een onderliggend `TextMeshProUGUI`-object toe voor statusmeldingen.
5. Voeg drie onderliggende `Button`-objecten toe met de namen `SaveBtn`, `LoadBtn` en `ClearBtn`.
6. Maak een GameObject met het script `Notepad`. Koppel `Input Field` aan het `TMP_InputField`, `Display Label` aan het label voor de geladen tekst (of laat het leeg) en `Status Label` aan het statuslabel. De standaardwaarde van `File Name` is `"notepad.txt"`.
7. Voeg in de lijst `On Value Changed (String)` van `TMP_InputField` een aanroep naar `Notepad` toe en kies de dynamische optie `OnTextChanged`. Zo krijgt de methode bij elke toetsaanslag de huidige tekst.
8. Koppel de knoppen. Laat de bijbehorende `Button.OnClick ()` de methode `OnSaveClicked`, `OnLoadClicked` of `OnClearClicked` aanroepen.
9. Zet een `CCKWasmProjectDescriptor` op het hoofdobject van de wereld.

## Code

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

Het bronbestand is `examples/05_Notepad.cs`.

De beschikbare TMPro-API bevat een binding voor `TMP_InputField`, inclusief `text` en `SetTextWithoutNotify`. Bij laden of wissen schrijft het script via `SetTextWithoutNotify` naar het veld. Zo leidt de wijziging niet via `onValueChanged` tot een nieuwe aanroep van `OnTextChanged`. Voor beide schrijfbewerkingen moet het veld in je eigen content staan (scope `Self`).

## Hoe het script rechten aanvraagt

1. Wanneer het script voor het eerst draait, roept `Start` de methode `WorldPermissions.Request(...)` aan. De pagina met rechten gaat open en de gebruiker kan de aanvraag goedkeuren, het quota aanpassen of de aanvraag weigeren. De aanvraag bevat ook `FileStorageReadRawFiles`, omdat de eerste schrijfbewerking naar een nieuw bestand in de huidige build zonder dat recht een uitzondering oplevert (zie [Bestandsopslag](../file-storage.md#differences-in-the-current-game-build)). De `try`/`catch` rond het opslaan meldt dat in de statusregel.
2. De host activeert de spelgebeurtenis `OnWorldPermissionsChanged`. De methode wordt op naam gevonden en heeft dus geen attribuut nodig. Het script leest `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` opnieuw uit en werkt de statusregel bij.
3. In latere sessies worden de opgeslagen rechten uit `WasmPermissions.json` geladen voordat het script draait, zodat `FileStorageApiAllowed` al op waar staat. `permissionsRequested` voorkomt alleen dat de aanvraag binnen dezelfde sessie nog een keer verschijnt.

De gebruiker kan de rechten op elk moment aanpassen in de CVR-interface. Het script krijgt dan opnieuw `OnWorldPermissionsChanged`. Bij [Wereldrechten](../world-permissions.md) zie je wat de gebruiker tijdens de aanvraag te zien krijgt.

## Bestandsindeling op schijf

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Elk gegevensbestand begint met `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, gevolgd door de met XOR versleutelde inhoud. Schrijfbewerkingen gaan eerst naar een `.part.wasmdata`-bestand. Zodra het schrijven klaar is, vervangt dat het oude bestand. Bij [Bestandsopslag](../file-storage.md) vind je de volledige API en bestandsindeling.

## Rechtenmodel

`FileStorage.*`, `WorldPermissions.Request` en `WorldSettings.*` hebben alleen bindings op de wereldlinker. In een prop- of avatarmodule vult de host die imports met lege stubs. De aanroepen voeren daardoor niets uit en geven standaardwaarden terug. In een wereld controleert elke `FileStorage`-aanroep bovendien `FileStorageApiAllowed` en het quota. Tekstverwerking en `Encoding.UTF8.GetBytes` / `GetString` draaien als gewone C#-code in de gastmodule, zonder binding.

## Als de gebruiker het recht weigert

Elke afhandelaar controleert `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` opnieuw voordat die de bestands-API gebruikt en vangt uitzonderingen van de aanroep op met `try`/`catch`. Weigert de gebruiker het recht of trekt die het later in, dan blijft de UI werken. Wanneer de gebruiker opslaat, laadt of wist, meldt de statusregel wat er misging.

## Mogelijke uitbreidingen

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere notities | Voeg een `public` methode `void SetFileName(string)` met `[ExternallyVisible]` toe en roep die aan vanuit een `TMP_Dropdown`. |
| Automatisch opslaan | Gebruik in `OnTextChanged` een vlag om wijzigingen bij te houden en sla vanuit `Update` op zodra er een seconde lang niets is getypt. |
| Quota tonen | Lees om de paar seconden `FileStorage.GetTotalSize()` en `FileStorage.GetTotalCapacity()` uit en toon `"Used: 12.3 KB of 64.0 KB"`. |
| Binaire indelingen | Bouw de op te slaan gegevens op met `WasmScripting.BufferWriter` en geef `writer.Span` door aan `FileStorage.WriteFile`. Lees ze terug met `new BufferReader(file.Bytes)`. Het [idle-spel](world/idle.md) gebruikt deze aanpak. |

Bij [Unity-gebeurtenissen omleiden](../unity-events-rewiring.md) lees je hoe de tekenreeks uit het invoerveld bij `OnTextChanged` terechtkomt.
