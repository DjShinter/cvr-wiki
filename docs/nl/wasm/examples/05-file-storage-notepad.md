---
title: "05: Kladblok met bestandsopslag"
description: Een kladblok voor werelden dat tekstinvoer via UI-gebeurtenissen verwerkt, wereldrechten aanvraagt en tekst met FileStorage op schijf bewaart.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Dit kladblok werkt alleen in werelden en bewaart tekst tussen sessies op schijf. Via een omgeleide opgeslagen aanroep geeft `onValueChanged(string)` van het `TMP_InputField` de tekst door aan `OnTextChanged(string)`. De knoppen Opslaan, Laden en Wissen dienen om de tekst in een `FileStorage`-bestand op te slaan, vanuit dat bestand terug in het invoerveld te laden of te wissen. De eerste keer dat het script draait, vraagt het `FileStorageApiAllowed` aan met een opslagquotum van 64 KB. Weigert de gebruiker de aanvraag, dan blijft het kladblok werken en verschijnt er een statusmelding.

## Scèneconfiguratie (wereldcontext) [#scene-setup-world-context]

1. Maak een `Canvas` dat in het wereldcoördinatenstelsel wordt gerenderd.
2. Plaats voor de tekstinvoer een `TMP_InputField` onder het Canvas en sta desgewenst meerdere tekstregels toe.
3. Plaats desgewenst een `TextMeshProUGUI` onder het Canvas om de geladen tekst ook daar weer te geven.
4. Gebruik een onderliggend `TextMeshProUGUI`-object voor de statusmeldingen.
5. Maak onder het Canvas drie `Button`-objecten aan en noem ze `SaveBtn`, `LoadBtn` en `ClearBtn`.
6. Voeg het script `Notepad` toe aan een GameObject. Koppel `Input Field` aan het `TMP_InputField`, `Display Label` aan het label voor de geladen tekst, indien aanwezig, en `Status Label` aan het statuslabel. De standaardwaarde voor `File Name` is `"notepad.txt"`.
7. Voeg in de lijst `On Value Changed (String)` van het `TMP_InputField` een aanroep met `Notepad` als doel toe. Kies daar de dynamische versie van `OnTextChanged`, zodat de methode bij elke toetsaanslag de actuele tekst ontvangt.
8. Stel `Button.OnClick ()` per knop in om respectievelijk `OnSaveClicked`, `OnLoadClicked` en `OnClearClicked` aan te roepen.
9. Voeg een `CCKWasmProjectDescriptor` toe aan het hoofdobject van de wereld.

## Code [#code]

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

Bronbestand `examples/05_Notepad.cs`.

De beschikbare TMPro-API bevat een binding voor `TMP_InputField`, waaronder `text` en `SetTextWithoutNotify`. Bij het laden of wissen past het script de tekst aan via `SetTextWithoutNotify`, zodat het veld via `onValueChanged` geen nieuwe aanroep van `OnTextChanged` veroorzaakt. Voor beide schrijfbewerkingen moet het invoerveld tot dezelfde content behoren als het script (scope `Self`).

## Aanvraag en verwerking van wereldrechten [#permission-flow]

1. Bij de eerste uitvoering roept `Start` de methode `WorldPermissions.Request(...)` aan, waardoor de pagina met wereldrechten opent. Daar kan de gebruiker toestemming geven, het opslagquotum aanpassen of de aanvraag weigeren. Het script vraagt ook `FileStorageReadRawFiles` aan, omdat de huidige build bij de eerste opslag van een nieuw bestand zonder dat recht een uitzondering geeft. Zie [Bestandsopslag](../file-storage.md#differences-in-the-current-game-build) voor die beperking. De `try`/`catch` rond de opslagbewerking vangt de uitzondering op en toont de melding in de statusregel.
2. Zodra de host de spelgebeurtenis `OnWorldPermissionsChanged` activeert, leest het script `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` opnieuw uit en werkt het de statusregel bij. De methode heeft geen attribuut nodig, omdat de CCK haar op naam vindt.
3. In latere sessies laadt het spel de opgeslagen rechten uit `WasmPermissions.json` voordat het script draait, zodat `FileStorageApiAllowed` al op waar staat. `permissionsRequested` voorkomt alleen dat de aanvraag binnen dezelfde sessie opnieuw verschijnt.

De gebruiker kan de rechten op elk moment in de CVR-interface aanpassen. Bij zo’n wijziging ontvangt het script opnieuw `OnWorldPermissionsChanged`. [Wereldrechten](../world-permissions.md) laat zien wat de gebruiker bij de aanvraag te zien krijgt.

## Bestandsindeling op schijf [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Na de bestandsheader `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]` volgt in elk gegevensbestand de met XOR versleutelde inhoud. Het spel schrijft eerst naar een `.part.wasmdata`-bestand en vervangt het oude bestand pas zodra het nieuwe volledig is geschreven. [Bestandsopslag](../file-storage.md) beschrijft de volledige API en bestandsindeling.

## Rechtenmodel [#permission-model]

`FileStorage.*`, `WorldPermissions.Request` en `WorldSettings.*` hebben alleen bindings in de wereldlinker. Bij modules voor props of avatars koppelt de host die imports aan lege stubs, waardoor de aanroepen niets uitvoeren en standaardwaarden teruggeven. In een wereld controleert elke aanroep van `FileStorage` bovendien `FileStorageApiAllowed` en het opslagquotum. De tekstverwerking, waaronder `Encoding.UTF8.GetBytes` en `GetString`, gebeurt met gewone C#-code in de gastmodule en gebruikt geen binding.

## Gevolgen van geweigerde of ingetrokken toestemming [#when-permission-is-denied]

Vóór een aanroep van de bestands-API controleert elke afhandelingsfunctie opnieuw `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`. De functie vangt uitzonderingen bij de aanroep op met `try`/`catch`. Als de gebruiker toestemming weigert of later intrekt, blijft de UI werken en geeft de statusregel aan waarom opslaan, laden of wissen is mislukt.

## Mogelijke uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Meerdere notities | Voeg een `public` methode `void SetFileName(string)` met `[ExternallyVisible]` toe en laat een `TMP_Dropdown` de methode aanroepen. |
| Automatische opslag | Markeer in `OnTextChanged` dat de tekst is gewijzigd en sla die vanuit `Update` op zodra de gebruiker een seconde niet meer heeft getypt. |
| Weergave van het opslagquotum | Vraag om de paar seconden met `FileStorage.GetTotalSize()` en `FileStorage.GetTotalCapacity()` het opslaggebruik en het totale quotum op en geef beide weer als `"Used: 12.3 KB of 64.0 KB"`. |
| Binaire indelingen | Stel de gegevens voor het opslagbestand samen met `WasmScripting.BufferWriter` en geef `writer.Span` door aan `FileStorage.WriteFile`. Gebruik `new BufferReader(file.Bytes)` om de gegevens terug te lezen, zoals in het [idle-spel](world/idle.md). |

[Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) beschrijft hoe de tekenreeks uit het invoerveld `OnTextChanged` bereikt.
