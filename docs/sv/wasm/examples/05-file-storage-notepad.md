---
title: "05: Anteckningsblock med fillagring"
description: Ett anteckningsblock för världar som sparar text på disk med FileStorage, begär världsbehörigheter och tar emot inmatning via gränssnittshändelser.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

Anteckningsblocket fungerar bara i världar och sparar text på disk mellan sessioner. Ett beständigt anrop kopplas om så att `TMP_InputField` förmedlar texten från `onValueChanged(string)` till `OnTextChanged(string)`. Knapparna Save, Load och Clear används för att spara texten i en fil via `FileStorage`, läsa tillbaka den till inmatningsfältet eller rensa fältet. Vid första körningen begär skriptet `FileStorageApiAllowed` med en lagringskvot på 64 KB. Om användaren nekar visas ett meddelande på statusraden medan skriptet fortsätter att fungera.

## Scenkonfiguration (världskontext) [#scene-setup-world-context]

1. Skapa en `Canvas` som renderas i världskoordinater.
2. Lägg till ett barnobjekt med `TMP_InputField` för textinmatning. Aktivera vid behov inmatning på flera rader.
3. Lägg vid behov till ett barnobjekt med `TextMeshProUGUI` som återger den inlästa texten.
4. Lägg till ett barnobjekt med `TextMeshProUGUI` för statusmeddelanden.
5. Skapa tre barnobjekt med komponenten `Button` och döp dem till `SaveBtn`, `LoadBtn` och `ClearBtn`.
6. Skapa ett GameObject med skriptet `Notepad` och koppla fältet `Input Field` till `TMP_InputField`. Koppla `Display Label` till textkomponenten som återger den inlästa texten eller lämna fältet tomt. Koppla `Status Label` till textkomponenten för statusmeddelanden. Fältet `File Name` har standardvärdet `"notepad.txt"`.
7. Koppla `TMP_InputField` genom att lägga till ett anrop i listan `On Value Changed (String)` med `Notepad` som mål. Välj den dynamiska posten `OnTextChanged` så att hela den aktuella texten skickas vid varje tangenttryckning.
8. Koppla varje knapps `Button.OnClick ()` till motsvarande metod, `OnSaveClicked`, `OnLoadClicked` eller `OnClearClicked`.
9. Lägg till komponenten `CCKWasmProjectDescriptor` på världens rotobjekt.

## Kod [#code]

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

Källfilen till exemplet är `examples/05_Notepad.cs`.

Bland TextMeshPro-bindningarna finns `TMP_InputField` med egenskapen `text` och metoden `SetTextWithoutNotify`. När skriptet läser in eller rensar texten använder det `SetTextWithoutNotify` för att ändra fältet utan att utlösa ett nytt `onValueChanged` som anropar `OnTextChanged`. För båda ändringarna krävs att fältet finns i samma innehåll som skriptet (åtkomstomfång `Self`).

## Begäran om behörighet [#permission-flow]

1. Första gången skriptet körs anropar `Start` metoden `WorldPermissions.Request(...)`, vilket öppnar behörighetssidan där användaren kan godkänna begäran, justera lagringskvoten eller neka. Begäran omfattar `FileStorageReadRawFiles` eftersom den aktuella spelversionen annars kastar ett undantag första gången en ny fil sparas, som beskrivs i [Fillagring](../file-storage.md#differences-in-the-current-game-build). Skriptets `try`/`catch` kring sparanropet fångar upp undantaget och visar orsaken på statusraden.
2. Värden utlöser spelhändelsen `OnWorldPermissionsChanged`, vars metod hittas via namnet och därför inte behöver något attribut. Skriptet läser då av `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` igen och uppdaterar statusraden.
3. Vid senare sessioner läses de sparade behörigheterna från `WasmPermissions.json` innan skriptet startar, så `FileStorageApiAllowed` är redan sant om begäran godkändes. Flaggan `permissionsRequested` förhindrar bara att samma fråga ställs två gånger under en och samma session.

Användaren kan när som helst ändra behörigheterna i CVR:s gränssnitt, och vid varje sådan ändring får skriptet `OnWorldPermissionsChanged` på nytt. [Världsbehörigheter](../world-permissions.md) visar hur begäran ser ut för användaren.

## Filernas placering och format [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

Varje datafil inleds med filhuvudet `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`, som följs av det XOR-krypterade innehållet. Vid sparning skrivs innehållet först till en tillfällig `.part.wasmdata`-fil, som ersätter den gamla filen när skrivningen är klar. Hela API:et och filformatet finns beskrivna i [Fillagring](../file-storage.md).

## Behörighetsmodell [#permission-model]

`FileStorage.*`, `WorldPermissions.Request` och `WorldSettings.*` har bindningar enbart i världslänkaren. För moduler på props och avatarer ersätter värden därför importerna med tomma stubbar, så anropen saknar effekt och returnerar standardvärden. I en värld kontrollerar varje anrop till `FileStorage` dessutom `FileStorageApiAllowed` och lagringskvoten. Texthanteringen och anropen till `Encoding.UTF8.GetBytes` och `GetString` körs som vanlig C#-kod i modulen utan bindningar.

## Nekad eller återkallad behörighet [#when-permission-is-denied]

Varje händelsehanterare kontrollerar `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på nytt innan fil-API:et används och omger anropet med `try`/`catch`. Om användaren nekar eller senare återkallar behörigheten fungerar gränssnittet fortfarande, men försök att spara, läsa in eller rensa ger ett meddelande på statusraden som förklarar vad som gick fel.

## Utökningar av anteckningsblocket [#extending-it]

| Utökning | Genomförande |
| --- | --- |
| Flera anteckningar | Deklarera en metod med `public`, attributet `[ExternallyVisible]` och signaturen `void SetFileName(string)` och låt en `TMP_Dropdown` anropa den. |
| Automatiskt sparande | Markera osparade ändringar med en flagga i `OnTextChanged` och spara från `Update` när det har gått en sekund sedan användaren senast skrev något. |
| Visning av lagringskvoten | Läs av `FileStorage.GetTotalSize()` och `FileStorage.GetTotalCapacity()` med några sekunders mellanrum och visa resultatet som `"Used: 12.3 KB of 64.0 KB"`. |
| Binära format | Sätt samman spardata med `WasmScripting.BufferWriter` och skicka `writer.Span` till `FileStorage.WriteFile`. Läs sedan tillbaka innehållet med `new BufferReader(file.Bytes)`, som i exemplet [Idle-spel](world/idle.md). |

[Omkoppling av Unity-händelser](../unity-events-rewiring.md) beskriver hur strängen från inmatningsfältet kommer fram till `OnTextChanged`.
