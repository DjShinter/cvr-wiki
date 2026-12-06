---
title: "05: Notesblok med fillager"
description: En notesblok til verdener, som gemmer tekst på disken med FileStorage, anmoder om verdenstilladelser og modtager tekst via hændelser fra brugerfladen.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Notesblokken er forbeholdt verdener og gemmer tekst på disken, så den er tilgængelig mellem sessioner. Når teksten ændres i et `TMP_InputField`, når `onValueChanged(string)` frem til `OnTextChanged(string)` gennem et omlagt kald til en fast hændelseslytter. Knapperne Save, Load og Clear gemmer teksten i en fil via `FileStorage`, læser den tilbage i inputfeltet eller rydder feltet. Første gang scriptet kører, anmoder det om `FileStorageApiAllowed` med en kvote på 64 KB. Hvis brugeren afslår, viser scriptet en statusbesked og fortsætter.

## Sceneopsætning (verdenskontekst) [#scene-setup-world-context]

1. Placér et `Canvas` i World Space.
2. Opret et underobjekt med et `TMP_InputField` til tekstindtastning, og slå eventuelt indtastning på flere linjer til.
3. Tilføj eventuelt et underobjekt med en `TextMeshProUGUI`, så den indlæste tekst også vises separat.
4. Opret et underobjekt med en `TextMeshProUGUI` til statusbeskederne.
5. Opret tre underobjekter med en `Button` på hvert. Giv dem navnene `SaveBtn`, `LoadBtn` og `ClearBtn`.
6. Opret et GameObject med scriptet `Notepad`, og tilknyt `Input Field` til `TMP_InputField`. Tilknyt `Display Label` til TMP-tekstfeltet for den indlæste tekst, hvis der er et, og lad ellers feltet stå tomt. Tilknyt `Status Label` til TMP-tekstfeltet for statusbeskeder. `File Name` har standardværdien `"notepad.txt"`.
7. Tilføj et kald i listen `On Value Changed (String)` på `TMP_InputField`, og angiv `Notepad` som mål. Vælg den dynamiske variant af `OnTextChanged`, så inputfeltet sender den aktuelle tekst ved hvert tastetryk.
8. Tilknyt de tre knappers `Button.OnClick ()` til henholdsvis `OnSaveClicked`, `OnLoadClicked` og `OnClearClicked`.
9. Placér en `CCKWasmProjectDescriptor` på verdenens rodobjekt.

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

Bindingerne til TMPro omfatter `TMP_InputField` og dets medlemmer `text` og `SetTextWithoutNotify`. Når scriptet indlæser eller rydder teksten, bruger det `SetTextWithoutNotify`, så ændringen i feltet ikke udløser `onValueChanged` og dermed et nyt kald til `OnTextChanged`. Begge måder at skrive til feltet på kræver, at feltet ligger i dit eget indhold (adgangsområdet `Self`).

## Forløb for anmodning om tilladelser [#permission-flow]

1. Ved første kørsel kalder `Start` metoden `WorldPermissions.Request(...)`, så siden med tilladelser åbner, og brugeren kan godkende anmodningen, justere kvoten eller afslå. Anmodningen omfatter `FileStorageReadRawFiles`, fordi det aktuelle klientbuild ellers kaster en undtagelse, første gang scriptet gemmer en ny fil (se [Fillager](../file-storage.md#differences-in-the-current-game-build)). En `try`/`catch` fanger undtagelsen fra gemmekaldet, så scriptet kan vise fejlen i statuslinjen.
2. Når værten udløser spilhændelsen `OnWorldPermissionsChanged`, læser scriptet `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` igen og opdaterer statuslinjen. Da opslaget bruger metodens navn, behøver metoden ingen attribut.
3. Før scriptet kører i en senere session, indlæser spillet de gemte tilladelser fra `WasmPermissions.json`, så `FileStorageApiAllowed` allerede er sand, når scriptet starter. `permissionsRequested` forhindrer kun, at anmodningen vises igen i samme session.

Brugeren kan til enhver tid ændre tilladelserne i CVR's brugerflade, og ved hver ændring modtager scriptet `OnWorldPermissionsChanged` igen. [Verdenstilladelser](../world-permissions.md) viser, hvordan anmodningen ser ud for brugeren.

## Filstruktur på disken [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Hver datafil har filhovedet `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, efterfulgt af indholdet i XOR-krypteret form. Dataene skrives først til en `.part.wasmdata`-fil, som erstatter den gamle fil, når alle data er skrevet. [Fillager](../file-storage.md) beskriver hele API'et og filformatet.

## Tilladelsesmodel [#permission-model]

`FileStorage.*`, `WorldPermissions.Request` og `WorldSettings.*` har kun bindinger i verdenslinkeren. I moduler til props og avatarer udfylder værten importerne med tomme stubbe, så kaldene blot returnerer standardværdier uden anden virkning. I verdener kontrollerer hvert kald til `FileStorage` også `FileStorageApiAllowed` og kvoten. Scriptet behandler teksten og kalder `Encoding.UTF8.GetBytes` og `GetString` direkte i gæstens C#-kode uden at bruge bindinger.

## Hvordan fungerer notesblokken uden adgang til fillageret? [#when-permission-is-denied]

Hver hændelsesmetode kontrollerer `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` igen, før den bruger fil-API'et, og foretager selve kaldet i en `try`/`catch`. Brugerfladen fungerer stadig, hvis brugeren afslår eller senere tilbagekalder tilladelsen. Hvis brugeren forsøger at gemme, indlæse eller rydde teksten, forklarer statuslinjen, hvad der gik galt.

## Udvidelser [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Flere noter | Tilføj en `public` metode med `[ExternallyVisible]` og signaturen `void SetFileName(string)`, og lad en `TMP_Dropdown` kalde den. |
| Automatisk lagring | Markér teksten som ændret med et flag i `OnTextChanged`, så `Update` kan gemme den, når brugeren har holdt pause i indtastningen i ét sekund. |
| Kvotevisning | Hent forbrug og kapacitet med få sekunders mellemrum via `FileStorage.GetTotalSize()` og `FileStorage.GetTotalCapacity()`, og vis `"Used: 12.3 KB of 64.0 KB"`. |
| Binære formater | Saml de data, der skal gemmes, med `WasmScripting.BufferWriter`, og giv `writer.Span` som argument til `FileStorage.WriteFile`. Læs derefter dataene tilbage med `new BufferReader(file.Bytes)`, som vist i eksemplet [Passivt spil](world/idle.md). |

[Omlægning af Unity-hændelser](../unity-events-rewiring.md) beskriver, hvordan strengen fra inputfeltet når frem til `OnTextChanged`.
