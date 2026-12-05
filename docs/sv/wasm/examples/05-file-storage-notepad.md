---
title: "05: Anteckningsblock med fillagring"
description: Ett anteckningsblock för världar som sparar text på disk med FileStorage, begär världsbehörigheter och tar emot text via gränssnittets händelser.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Det här anteckningsblocket fungerar bara i världar och sparar text på disk mellan sessioner. En `TMP_InputField` skickar `onValueChanged(string)` vidare till `OnTextChanged(string)` genom ett omkopplat beständigt anrop. Med knapparna Save, Load och Clear kan du spara text i en `FileStorage`-fil, läsa tillbaka den till inmatningsfältet eller rensa texten. Första gången skriptet körs begär det `FileStorageApiAllowed` med en kvot på 64 KB. Om användaren nekar fortsätter skriptet att fungera och visar ett meddelande på statusraden.

## Förbered scenen (världskontext)

1. Skapa en `Canvas` i världskoordinater.
2. Lägg till en `TMP_InputField` som barnobjekt för textinmatning. Du kan låta fältet ta emot flera rader.
3. Lägg eventuellt till en `TextMeshProUGUI` som barnobjekt för att visa den inlästa texten.
4. Lägg till en `TextMeshProUGUI` som barnobjekt för statusmeddelanden.
5. Lägg till tre `Button` som barnobjekt med namnen `SaveBtn`, `LoadBtn` och `ClearBtn`.
6. Skapa ett GameObject med skriptet `Notepad`. Sätt `Input Field` till din `TMP_InputField` och `Display Label` till textkomponenten som visar den inlästa texten, eller lämna fältet tomt. Sätt `Status Label` till textkomponenten för statusmeddelanden. Standardvärdet för `File Name` är `"notepad.txt"`.
7. Koppla `TMP_InputField` genom att lägga till ett anrop i listan `On Value Changed (String)`. Välj `Notepad` som mål och välj den dynamiska posten `OnTextChanged`, så skickas hela den aktuella texten vid varje tangenttryckning.
8. Koppla knapparna så att respektive `Button.OnClick ()` anropar `OnSaveClicked`, `OnLoadClicked` eller `OnClearClicked`.
9. Lägg en `CCKWasmProjectDescriptor` på världens rotobjekt.

## Kod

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

Källfilen är `examples/05_Notepad.cs`.

`TMP_InputField` ingår i TextMeshPro-bindningarna tillsammans med `text` och `SetTextWithoutNotify`. Skriptet använder `SetTextWithoutNotify` när det läser in eller rensar texten. På så sätt utlöser ändringen av fältet inget nytt `onValueChanged` som anropar `OnTextChanged`. Båda skrivningarna kräver att fältet finns i ditt eget innehåll (åtkomstomfång `Self`).

## Så begär skriptet behörighet

1. Första gången skriptet körs anropar `Start` metoden `WorldPermissions.Request(...)`. Behörighetssidan öppnas och användaren kan godkänna, ändra kvoten eller neka. Begäran inkluderar `FileStorageReadRawFiles`, eftersom den aktuella spelversionen annars kastar ett undantag första gången en ny fil sparas. Se [Fillagring](../file-storage.md#differences-in-the-current-game-build). Skriptets `try`/`catch` kring sparanropet visar i så fall vad som hände på statusraden.
2. Värden skickar spelhändelsen `OnWorldPermissionsChanged`. Metoden hittas via namnet och behöver därför inget attribut. Skriptet läser av `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` igen och uppdaterar statusraden.
3. I senare sessioner läses de sparade behörigheterna in från `WasmPermissions.json` innan skriptet körs. Om användaren godkände begäran är `FileStorageApiAllowed` därför redan sant. `permissionsRequested` hindrar bara att frågan ställs på nytt inom samma session.

Användaren kan när som helst ändra behörigheterna i CVR:s gränssnitt. Då får skriptet `OnWorldPermissionsChanged` igen. [Världsbehörigheter](../world-permissions.md) visar vad användaren ser när frågan ställs.

## Filformat på disk

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Varje datafil börjar med `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, följt av det XOR-krypterade innehållet. Data skrivs först till en `.part.wasmdata`-fil som ersätter den gamla filen när skrivningen är klar. Hela API:et och filformatet beskrivs i [Fillagring](../file-storage.md).

## Behörighetsmodell

`FileStorage.*`, `WorldPermissions.Request` och `WorldSettings.*` har bara bindningar i världslänkaren. I en prop- eller avatarmodul fyller värden ut importerna med tomma stubbar. Anropen blir då verkningslösa och returnerar standardvärden. I en värld kontrollerar varje anrop till `FileStorage` dessutom `FileStorageApiAllowed` och kvoten. Texthanteringen och `Encoding.UTF8.GetBytes` / `GetString` är vanlig C#-kod som körs i modulen utan bindningar.

## När användaren nekar behörighet

Varje händelsehanterare kontrollerar `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på nytt innan den använder fil-API:et och fångar undantag med `try`/`catch`. Om användaren nekar eller senare återkallar behörigheten fortsätter gränssnittet att fungera. När användaren försöker spara, läsa in eller rensa visar statusraden vad som gick fel.

## Bygg vidare

| Utökning | Gör så här |
| --- | --- |
| Flera anteckningar | Lägg till en `public` metod märkt med `[ExternallyVisible]` med signaturen `void SetFileName(string)`. Anropa den från en `TMP_Dropdown`. |
| Automatiskt sparande | Sätt en flagga för osparade ändringar i `OnTextChanged` och spara från `Update` när användaren har gjort ett uppehåll på en sekund. |
| Visa lagringskvoten | Läs `FileStorage.GetTotalSize()` och `FileStorage.GetTotalCapacity()` med några sekunders mellanrum och visa `"Used: 12.3 KB of 64.0 KB"`. |
| Binära format | Bygg upp spardata med `WasmScripting.BufferWriter` och skicka `writer.Span` till `FileStorage.WriteFile`. Läs sedan tillbaka datan med `new BufferReader(file.Bytes)`. Exemplet [Idle-spel](world/idle.md) gör så. |

I [Omkoppling av Unity-händelser](../unity-events-rewiring.md) kan du läsa hur textsträngen från inmatningsfältet når `OnTextChanged`.
