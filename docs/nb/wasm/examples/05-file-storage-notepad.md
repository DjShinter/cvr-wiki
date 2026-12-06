---
title: "05: Notisblokk med fillagring"
description: En notisblokk for verdener som lagrer tekst på disken med FileStorage, ber om verdenstillatelser og tar imot inndata via hendelser i brukergrensesnittet.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Notisblokken kan bare brukes i verdener og beholder teksten på disken mellom økter. Et `TMP_InputField` sender teksten fra `onValueChanged(string)` til `OnTextChanged(string)` via et vedvarende kall som CCK kobler om. Knappene Save, Load og Clear lagrer teksten i en fil via `FileStorage`, laster teksten fra filen tilbake i inndatafeltet eller tømmer feltet. Første gang skriptet kjører, ber det om tillatelsen `FileStorageApiAllowed` med en lagringskvote på 64 KB. Skriptet fortsetter å fungere også hvis spilleren avslår, og viser da en statusmelding.

## Sceneoppsett (verdenskontekst) [#scene-setup-world-context]

1. Opprett et `Canvas` som gjengis i verdenskoordinater.
2. Legg til et underordnet objekt med et `TMP_InputField` for tekstinntasting. Feltet kan ha flere linjer.
3. Legg eventuelt til et underordnet objekt med et `TextMeshProUGUI`-tekstfelt som viser teksten notisblokken leser fra filen.
4. Legg til et underordnet objekt med et `TextMeshProUGUI`-tekstfelt som viser statusmeldinger.
5. Legg til tre underordnede objekter med en `Button` på hver, og gi dem navnene `SaveBtn`, `LoadBtn` og `ClearBtn`.
6. Legg skriptet `Notepad` på et GameObject. Koble `Input Field` til `TMP_InputField`, `Display Label` til TMP-tekstfeltet for innlastet tekst (eller la feltet stå tomt) og `Status Label` til TMP-tekstfeltet for statusmeldinger. Standardverdien for `File Name` er `"notepad.txt"`.
7. Koble til `TMP_InputField` ved å legge til et kall i listen `On Value Changed (String)`. Velg `Notepad` som mål og den dynamiske oppføringen `OnTextChanged`, slik at feltet sender den gjeldende teksten ved hvert tastetrykk.
8. Koble knappene slik at de via `Button.OnClick ()` kaller henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnClearClicked`.
9. Legg til en `CCKWasmProjectDescriptor` på verdenens rotobjekt.

## Kode [#code]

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

Kildekoden ligger i `examples/05_Notepad.cs`.

TMPro-bindingene omfatter `TMP_InputField`, inkludert `text` og `SetTextWithoutNotify`. Når skriptet laster inn tekst eller tømmer feltet, bruker det `SetTextWithoutNotify` slik at skrivingen ikke utløser `onValueChanged` og dermed kaller `OnTextChanged` på nytt. Begge skriveoperasjonene krever at feltet ligger i samme innhold som skriptet (tilgangsområdet `Self`).

## Forespørsel om tillatelse [#permission-flow]

1. Godkjenn forespørselen, juster lagringskvoten eller avslå når tillatelsessiden åpnes. Det skjer første gang skriptet kjører, når `Start` kaller `WorldPermissions.Request(...)`. Forespørselen inkluderer `FileStorageReadRawFiles` fordi gjeldende spillbuild kaster et unntak første gang en ny fil lagres uten denne tillatelsen (se [fillagring](../file-storage.md#differences-in-the-current-game-build)). Skriptet fanger opp unntaket med `try`/`catch` rundt lagringskallet og viser en melding på statuslinjen.
2. Se resultatet på statuslinjen når verten utløser spillhendelsen `OnWorldPermissionsChanged`. Metoden trenger ikke noe attributt, siden den slås opp etter navn. Skriptet leser da `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på nytt og oppdaterer statuslinjen.
3. Merk at spillet i senere økter leser de lagrede tillatelsene fra `WasmPermissions.json` før skriptet kjører. Hvis spilleren har gitt tillatelse, er `FileStorageApiAllowed` dermed allerede sann. `permissionsRequested` hindrer bare at den samme forespørselen vises på nytt i løpet av én økt.

Spilleren kan når som helst endre tillatelsene i brukergrensesnittet i CVR. Når det skjer, mottar skriptet `OnWorldPermissionsChanged` på nytt. Siden om [verdenstillatelser](../world-permissions.md) viser hvordan forespørselen ser ut for spilleren.

## Filstruktur på disk [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Hver datafil innledes med `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, etterfulgt av det XOR-krypterte innholdet. Dataene skrives først til en `.part.wasmdata`-fil. Når skrivingen er ferdig, erstatter denne filen den gamle. Siden om [fillagring](../file-storage.md) beskriver hele API-et og filformatet.

## Tillatelsesmodell [#permission-model]

Bare verdenslenkeren har bindinger for `FileStorage.*`, `WorldPermissions.Request` og `WorldSettings.*`. I moduler for propper og avatarer gir verten disse importene tomme stubber. Kallene returnerer derfor standardverdier uten å utføre noen operasjon. I en verden kontrollerer hvert `FileStorage`-kall også `FileStorageApiAllowed` og lagringskvoten. Tekstbehandlingen og kallene til `Encoding.UTF8.GetBytes` og `GetString` er vanlig C#-kode som kjører i gjesten uten bindinger.

## Håndtering av avslag [#when-permission-is-denied]

Før en hendelsesbehandler bruker fil-API-et, sjekker den `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på nytt og legger kallet i `try`/`catch`. Hvis spilleren avslår forespørselen eller trekker tilbake tillatelsen senere, fungerer brukergrensesnittet fortsatt. Ved forsøk på å lagre, laste inn eller tømme feltet viser statuslinjen hva som gikk galt.

## Mulige utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Flere notater | Legg til en `public` metode merket med `[ExternallyVisible]` med signaturen `void SetFileName(string)`, og koble den til en `TMP_Dropdown`. |
| Automatisk lagring | Sett et flagg i `OnTextChanged` når teksten endres, og la `Update` lagre teksten når det har gått ett sekund uten nye tastetrykk. |
| Visning av lagringskvote | Les `FileStorage.GetTotalSize()` og `FileStorage.GetTotalCapacity()` med noen sekunders mellomrom og vis `"Used: 12.3 KB of 64.0 KB"`. |
| Binærformater | Bruk `WasmScripting.BufferWriter` til å sette sammen dataene som skal lagres, og send `writer.Span` til `FileStorage.WriteFile`. Les dataene tilbake med `new BufferReader(file.Bytes)`, slik [spillet med passiv framdrift](world/idle.md) gjør. |

Siden om [omkobling av Unity-hendelser](../unity-events-rewiring.md) forklarer hvordan strengen fra inndatafeltet når frem til `OnTextChanged`.
