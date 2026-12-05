---
title: "05: Notesblok med fillager"
description: En notesblok til en verden, der gemmer tekst på disken med FileStorage, beder om verdenstilladelser og modtager input via hændelser fra brugerfladen.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Notesblokken virker kun i verdener og gemmer tekst på disken mellem sessioner. Et `TMP_InputField` sender `onValueChanged(string)` videre til `OnTextChanged(string)` via omlægning af kaldet til den faste hændelseslytter. Med knapperne Save, Load og Clear kan du gemme teksten i en `FileStorage`-fil, hente den tilbage i inputfeltet eller rydde feltet. Første gang scriptet kører, beder det om `FileStorageApiAllowed` med en kvote på 64 KB. Hvis brugeren afslår, viser scriptet en statusbesked og kører videre.

## Opsætning af scenen (verdenskontekst)

1. Opret et `Canvas` i World Space.
2. Tilføj et `TMP_InputField` som underobjekt til indtastning. Du kan lade feltet vise flere linjer.
3. Tilføj eventuelt en `TextMeshProUGUI` som underobjekt til at vise den indlæste tekst.
4. Tilføj en `TextMeshProUGUI` som underobjekt til statusbeskeder.
5. Tilføj tre underobjekter med en `Button` på hver, `SaveBtn`, `LoadBtn` og `ClearBtn`.
6. Tilføj et GameObject med scriptet `Notepad`. Sæt `Input Field` til dit `TMP_InputField`, `Display Label` til TMP-feltet, der viser den indlæste tekst (eller lad det stå tomt), og `Status Label` til TMP-feltet for statusbeskeder. Standardværdien for `File Name` er `"notepad.txt"`.
7. Tilføj et kald i listen `On Value Changed (String)` på `TMP_InputField`. Vælg `Notepad` som mål, og vælg den dynamiske variant af `OnTextChanged`, så den aktuelle tekst sendes ved hvert tastetryk.
8. Indstil `Button.OnClick ()` på de tre knapper til at kalde henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnClearClicked`.
9. Tilføj en `CCKWasmProjectDescriptor` på verdens rodobjekt.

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

`TMP_InputField` indgår i den del af TMPro-grænsefladen, der har bindinger, herunder `text` og `SetTextWithoutNotify`. Scriptet bruger `SetTextWithoutNotify`, når det indlæser eller rydder teksten. På den måde udløser ændringen i feltet ikke `onValueChanged` og dermed heller ikke et nyt kald til `OnTextChanged`. Begge måder at skrive til feltet på kræver, at det er i dit eget indhold (adgangsområdet `Self`).

## Sådan tildeles tilladelser

1. Første gang scriptet kører, kalder `Start` metoden `WorldPermissions.Request(...)`. Siden med tilladelser åbnes, så brugeren kan godkende anmodningen, ændre kvoten eller afslå. Anmodningen omfatter `FileStorageReadRawFiles`, fordi det nuværende spilbuild kaster en undtagelse, første gang scriptet gemmer en ny fil uden den tilladelse (se [Fillager](../file-storage.md#differences-in-the-current-game-build)). `try`/`catch` omkring gemmekaldet viser fejlen i statuslinjen.
2. Værten udløser spilhændelsen `OnWorldPermissionsChanged`. Metoden findes ud fra navnet, så den behøver ingen attribut. Scriptet læser `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` igen og opdaterer statuslinjen.
3. I senere sessioner indlæses de gemte tilladelser fra `WasmPermissions.json`, inden scriptet kører, så `FileStorageApiAllowed` allerede er sand. `permissionsRequested` forhindrer kun, at anmodningen vises to gange i samme session.

Brugeren kan altid ændre tilladelserne i CVR's brugerflade. Når det sker, modtager scriptet `OnWorldPermissionsChanged` igen. Under [Verdenstilladelser](../world-permissions.md) kan du se, hvordan anmodningen vises for brugeren.

## Filstruktur på disken

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Hver datafil begynder med `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, efterfulgt af det XOR-krypterede indhold. Scriptets data skrives først til en `.part.wasmdata`-fil, som erstatter den gamle fil, når skrivningen er færdig. Se [Fillager](../file-storage.md) for hele API'et og filformatet.

## Tilladelsesmodel

`FileStorage.*`, `WorldPermissions.Request` og `WorldSettings.*` har kun bindinger i linkerens opsætning for verdener. For et prop- eller avatarmodul udfylder værten importerne med tomme stubber, så kaldene ikke gør noget og returnerer standardværdier. I en verden kontrollerer hvert kald til `FileStorage` også `FileStorageApiAllowed` og kvoten. Tekstbehandlingen og kaldene til `Encoding.UTF8.GetBytes` og `GetString` kører som almindelig C#-kode i gæsten uden bindinger.

## Når brugeren afslår tilladelsen

Hver hændelsesmetode tjekker `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` igen, før den bruger fil-API'et, og omslutter kaldet med `try`/`catch`. Hvis brugeren afslår eller senere tilbagekalder tilladelsen, virker brugerfladen stadig. Statuslinjen viser, hvad der gik galt, når brugeren prøver at gemme, indlæse eller rydde.

## Udvidelser

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Flere noter | Tilføj en `public` metode med `[ExternallyVisible]` og signaturen `void SetFileName(string)`. Kald den fra en `TMP_Dropdown`. |
| Automatisk lagring | Sæt et ændringsflag i `OnTextChanged`, og gem fra `Update`, når brugeren ikke har skrevet i ét sekund. |
| Visning af kvote | Læs `FileStorage.GetTotalSize()` og `FileStorage.GetTotalCapacity()` med få sekunders mellemrum, og vis `"Used: 12.3 KB of 64.0 KB"`. |
| Binære formater | Byg gemmedataene med `WasmScripting.BufferWriter`, og send `writer.Span` til `FileStorage.WriteFile`. Læs dem tilbage med `new BufferReader(file.Bytes)`. Eksemplet [Idle-spil](world/idle.md) viser, hvordan du gør. |

Se [Omlægning af Unity-hændelser](../unity-events-rewiring.md) for, hvordan strengen fra inputfeltet når frem til `OnTextChanged`.
