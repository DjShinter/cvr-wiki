---
title: "05: Notisblokk med fillagring"
description: En notisblokk for verdener som lagrer tekst på disken med FileStorage, ber om verdenstillatelser og tar imot inndata via brukergrensesnittet.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Denne notisblokken virker bare i verdener og lagrer tekst på disken mellom økter. Et `TMP_InputField` sender `onValueChanged(string)` videre til `OnTextChanged(string)` via omkobling av vedvarende kall. Med knappene Save, Load og Clear kan du lagre teksten i en `FileStorage`-fil, laste den inn igjen i inndatafeltet eller tømme feltet. Første gang skriptet kjører, ber det om `FileStorageApiAllowed` med en kvote på 64 KB. Hvis du avslår, fortsetter det å kjøre og viser en statusmelding.

## Sceneoppsett (verdenskontekst)

1. Opprett et `Canvas` i verdenskoordinater.
2. Legg til et `TMP_InputField` som underobjekt for tekstinntasting. Feltet kan ha flere linjer.
3. Legg eventuelt til et `TextMeshProUGUI`-underobjekt som viser teksten du laster inn.
4. Legg til et `TextMeshProUGUI`-underobjekt for statusmeldinger.
5. Legg til tre `Button`-underobjekter med navnene `SaveBtn`, `LoadBtn` og `ClearBtn`.
6. Legg til et GameObject med skriptet `Notepad`. Sett `Input Field` til `TMP_InputField`, `Display Label` til TMP-feltet for innlastet tekst (eller la det stå tomt) og `Status Label` til TMP-feltet for statusmeldinger. Standardverdien for `File Name` er `"notepad.txt"`.
7. Koble til `TMP_InputField`. Legg til et kall i listen `On Value Changed (String)`, velg `Notepad` som mål og velg den dynamiske oppføringen `OnTextChanged`. Da sendes gjeldende tekst ved hvert tastetrykk.
8. Koble til knappene. Sett opp `Button.OnClick ()` til å kalle henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnClearClicked`.
9. Legg en `CCKWasmProjectDescriptor` på verdensroten.

## Kode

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

Kildefilen er `examples/05_Notepad.cs`.

`TMP_InputField` har en TMPro-binding som omfatter `text` og `SetTextWithoutNotify`. Skriptet bruker `SetTextWithoutNotify` når det laster inn eller tømmer feltet, slik at skriving til feltet ikke utløser `onValueChanged` og dermed et nytt kall til `OnTextChanged`. For begge skriveoperasjonene må feltet ligge i ditt eget innhold (tilgangsområdet `Self`).

## Slik behandles tillatelser

1. Første gang skriptet kjører, kaller `Start` opp `WorldPermissions.Request(...)`. Tillatelsessiden åpnes, og du kan godkjenne, justere kvoten eller avslå. Forespørselen inkluderer `FileStorageReadRawFiles` fordi første lagring av en ny fil gir et unntak uten denne tillatelsen i gjeldende spillbygg (se [Fillagring](../file-storage.md#differences-in-the-current-game-build)). `try`/`catch` rundt lagringskallet viser i så fall en melding på statuslinjen.
2. Verten utløser spillhendelsen `OnWorldPermissionsChanged`. Metoden finnes ut fra navnet og trenger derfor ikke et attributt. Skriptet leser `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på nytt og oppdaterer statuslinjen.
3. I senere økter lastes de lagrede tillatelsene fra `WasmPermissions.json` før skriptet kjører, så `FileStorageApiAllowed` er allerede sann. `permissionsRequested` hindrer bare at forespørselen vises flere ganger i samme økt.

Du kan når som helst endre tillatelsene i brukergrensesnittet i CVR. Når du gjør det, mottar skriptet `OnWorldPermissionsChanged` igjen. [Verdenstillatelser](../world-permissions.md) viser hva du ser når spillet ber om tillatelse.

## Filformat på disken

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Hver datafil begynner med `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, etterfulgt av det XOR-krypterte innholdet. Dataene skrives først til en `.part.wasmdata`-fil, som erstatter den gamle filen når skrivingen er ferdig. [Fillagring](../file-storage.md) beskriver hele API-et og filformatet.

## Tillatelsesmodell

`FileStorage.*`, `WorldPermissions.Request` og `WorldSettings.*` har bare bindinger i verdenslenkeren. I en rekvisitt- eller avatarmodul fyller verten disse importene med tomme stubber, slik at kallene ikke gjør noe og returnerer standardverdier. I en verden sjekker hvert `FileStorage`-kall også `FileStorageApiAllowed` og kvoten. Tekstbehandling og `Encoding.UTF8.GetBytes` / `GetString` kjører som vanlig C#-kode i gjesten uten bindinger.

## Når du avslår tillatelsen

Hver hendelsesbehandler sjekker `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på nytt før den bruker fil-API-et, og pakker inn kallet i `try`/`catch`. Hvis du avslår eller senere trekker tilbake tillatelsen, virker brukergrensesnittet fortsatt. Når du prøver å lagre, laste inn eller tømme feltet, viser statuslinjen hva som gikk galt.

## Bygg videre på eksemplet

| Utvidelse | Framgangsmåte |
| --- | --- |
| Flere notater | Legg til en `public` metode merket med `[ExternallyVisible]` med signaturen `void SetFileName(string)`, og kall den fra en `TMP_Dropdown`. |
| Automatisk lagring | Sett et flagg i `OnTextChanged` for å markere at teksten er endret. Lagre fra `Update` når det har gått ett sekund siden sist du skrev. |
| Vis kvoten | Les `FileStorage.GetTotalSize()` og `FileStorage.GetTotalCapacity()` med noen sekunders mellomrom og vis `"Used: 12.3 KB of 64.0 KB"`. |
| Binærformater | Bygg opp dataene med `WasmScripting.BufferWriter` og send `writer.Span` til `FileStorage.WriteFile`. Les dem inn igjen med `new BufferReader(file.Bytes)`. [Eksemplet med et idle-spill](world/idle.md) viser hvordan du gjør det. |

Se [Omkobling av Unity-hendelser](../unity-events-rewiring.md) for hvordan strengen fra inndatafeltet kommer fram til `OnTextChanged`.
