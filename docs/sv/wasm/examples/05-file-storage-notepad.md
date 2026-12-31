---
title: "05: Anteckningsblock med fillagring"
description: Ett anteckningsblock för världar som sparar text på disk med FileStorage, begär världsbehörigheter och tar emot inmatning via gränssnittshändelser.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

Anteckningsblocket i världen sparar text på spelarens dator mellan besöken. Spelaren skriver i ett `TMP_InputField` och använder knapparna Save, Load och Clear för att skriva texten till en fil med `FileStorage`, läsa in den igen eller ta bort filen. Vid första inläsningen begär skriptet behörighet till fillagring med en kvot på 64 KB. Om spelaren nekar fortsätter skriptet att fungera och visar ett statusmeddelande. Fillagring finns bara i världar.

## Scenkonfiguration [#scene-setup]

1. Skapa en `Canvas` i världskoordinater i världen.
2. Lägg till ett barnobjekt med `TMP_InputField` för textinmatning. Inmatning på flera rader är valfri.
3. Lägg till ett barnobjekt med `TextMeshProUGUI` för statusmeddelanden och vid behov ytterligare ett som återger den inlästa texten.
4. Skapa tre barnobjekt med komponenten `Button` och namnge dem `SaveBtn`, `LoadBtn` och `ClearBtn`.
5. Skapa ett GameObject med komponenten `Notepad`. Koppla `Input Field` till inmatningsfältet, `Status Label` till textkomponenten för statusmeddelanden och `Display Label` till textkomponenten som återger den inlästa texten (eller lämna fältet tomt). Fältet `File Name` har standardvärdet `notepad.txt`.
6. Lägg till en post med `Notepad` som mål i inmatningsfältets lista On Value Changed (String) och välj `OnTextChanged` i den dynamiska delen högst upp, så att den aktuella texten skickas vid varje tangenttryckning.
7. Välj `OnSaveClicked`, `OnLoadClicked` respektive `OnClearClicked` i varje knapps lista On Click ().

## Kod [#code]

Det här skriptet är avsett för världar.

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

Skriptet finns även att ladda ned som [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

Skript har tillgång till `TMP_InputField`, inklusive `text` och `SetTextWithoutNotify`. Skriptet använder `SetTextWithoutNotify` vid inläsning och rensning så att ändringen av fältet inte utlöser On Value Changed och därmed ett nytt anrop till `OnTextChanged`. Som vid alla skrivningar måste inmatningsfältet ingå i skriptets egen värld.

## Behörighetsfrågan i spelet [#what-the-player-sees]

Anropet `WorldPermissions.Request(...)` i `Start` öppnar Quick Menu med frågan "World Requesting Permissions". Spelaren får välja om behörigheterna ska granskas med knapparna Review och Ignore. Review öppnar sidan Configure World Permissions med de begärda inställningarna förvalda: File Storage, Read User Files och ett reglage för lagringskvoten som visar "File Storage Limit: 64 KB". Spelaren kan ändra samtliga inställningar och trycker sedan på Apply.

Spelet visar frågan högst en gång per inläsning av världen, och bara om begäran skiljer sig från de val som spelaren tidigare sparat för världen. Alla fält räknas med, även lagringskvoten. Om spelaren har flyttat reglaget till ett annat värde räknas nästa begäran efter återanslutning som en ändring och frågan visas igen.

## Begäran om behörighet [#permission-flow]

1. Läs in världen. Spelet läser då spelarens sparade val för världen och anropar skriptets `OnWorldPermissionsChanged` med dem. Metoden hittas via namnet och behöver därför inget attribut. Vid första besöket har inga behörigheter beviljats ännu.
2. Låt `Start` skicka begäran. Begäran omfattar `FileStorageReadRawFiles` eftersom den aktuella spelbuilden annars kastar ett undantag första gången en ny fil sparas (se [Fillagring](../file-storage.md#differences-in-the-current-game-build)). Skriptets `try`/`catch` kring sparanropet visar då felet på statusraden.
3. Tryck på Apply. Spelet sparar spelarens val och anropar `OnWorldPermissionsChanged` igen. Skriptet läser av `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` på nytt och läser in anteckningen.
4. Besök världen igen. De sparade valen läses in på samma sätt, så anteckningen läses in utan någon behörighetsfråga. Flaggan `permissionsRequested` hindrar bara skriptet från att fråga två gånger under samma session.

Spelaren kan senare öppna världens behörighetssida igen från spelets meny. Skriptet tar emot `OnWorldPermissionsChanged` på nytt när en ändring verkställs. [Världsbehörigheter](../world-permissions.md) beskriver behörighetsfrågan i detalj.

## Nekad behörighet [#when-permission-is-denied]

Alla anrop till `FileStorage` utom `GetTotalCapacity()` kastar ett undantag när File Storage är avstängt. Meddelandet är `File Storage API is currently not permitted.` följt på nästa rad av `You must request permissions from the user and the user must accept.` Därför kontrollerar Save och Load först `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`, och varje händelsehanterare omger filanropen med `try`/`catch` (Clear förlitar sig enbart på undantagshanteringen). Om spelaren nekar eller senare stänger av behörigheten fungerar gränssnittet fortfarande, och Save, Load och Clear visar vad som gick fel på statusraden.

Andra möjliga fel gäller lagringskvoten (en skrivning som skulle överskrida gränsen kastar undantaget `The directory size limit was reach...`), gränsen på 1000 filer och filnamnen. Otillåtna tecken i filnamn tas bort, namnen kapas till cirka 100 tecken och namn som slutar på `.wasmdata` avvisas. I den aktuella spelbuilden kastar `ReadFile` ett undantag om filen inte finns, så skriptet kontrollerar först med `FileExists`.

## Anteckningens lagringsplats [#where-the-note-is-saved]

Spelet lagrar varje världs data under `%LOCALAPPDATA%\ChilloutVR\WorldData\`, i en mapp som har världens ID som namn. Filer som skriptet skriver lagras krypterade i mappen `LocalStorage`, och spelarens behörighetsval sparas i `WasmPermissions.json` bredvid den. Knappen Open Storage Folder på behörighetssidan öppnar mappen `LocalStorage`.

Build & Test ger världen ett eget ID som skiljer sig från den uppladdade världens. En Build & Test-session har därför en egen mapp, en egen sparad anteckning och egna sparade val. Behörighetsfrågan visas på nytt i den uppladdade världen. På behörighetssidan (tryck på Review i frågan) visas världens ID under sidans rubrik, och knappen Open Storage Folder öppnar den världens mapp `LocalStorage`.

För att börja om vid testning kan filen `WasmPermissions.json` tas bort så att frågan visas igen. Om hela mappen tas bort försvinner även den sparade anteckningen.

## Innehållstyper [#where-it-works]

`FileStorage`, `WorldPermissions` och `OnWorldPermissionsChanged` är avsedda för världar. På en prop går anropen att kompilera men har ingen effekt. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` förblir `false`, så skriptet visar hela tiden "Waiting for storage permission...". På en avatar kastar även skrivningen till textkomponenten för statusmeddelanden ett undantag i den aktuella spelbuilden, så ingenting visas alls. Den lokala kopian av avataren hos spelaren som bär den tar visserligen emot världens `OnWorldPermissionsChanged`, men anropen till `FileStorage` har fortfarande ingen effekt ([Världsbehörigheter](../world-permissions.md#props-and-avatars)). Texthanteringen och `Encoding.UTF8` fungerar för alla innehållstyper.

`FileStorage` är separat för varje spelare och värld. Varje spelare har en egen `notepad.txt` på sin egen dator, och ingen annan kan läsa den.

## Testning [#test-it]

1. Använd Build & Test i CCK:s byggverktyg. Behörighetsfrågan visas när världen läses in. Tryck på Review, kontrollera att File Storage och Read User Files är aktiverade och tryck på Apply. Statusraden visar "No saved note." (skriptet visar först "Permission granted.", men inläsningen ersätter meddelandet under samma bildruta).
2. Skriv något och tryck på Save. Statusraden visar hur många byte som sparades.
3. Anslut till världen igen och tryck på Load (eller vänta, eftersom skriptet läser in texten vid start). Texten kommer tillbaka.
4. Ta bort `WasmPermissions.json` enligt beskrivningen ovan, anslut igen och tryck den här gången på Ignore. Save, Load och Clear meddelar nu att behörighet saknas i stället för att misslyckas utan att visa något.

## Utökningar [#extending-it]

| Utökning | Genomförande |
| --- | --- |
| Flera anteckningar | Lägg till en metod med `public`, `[ExternallyVisible]` och signaturen `void SetFileName(string)` och låt en `TMP_Dropdown` anropa den. |
| Automatiskt sparande | Markera osparade ändringar med en flagga i `OnTextChanged` och spara från `Update` när en sekund gått utan textinmatning. |
| Visning av lagringskvoten | Läs av `FileStorage.GetTotalSize()` och `FileStorage.GetTotalCapacity()` med några sekunders mellanrum och visa `"Used: 12.3 KB of 64.0 KB"`. |
| Binära format | Sätt samman spardata med `WasmScripting.BufferWriter` och skicka `writer.Span` till `FileStorage.WriteFile`. Läs sedan tillbaka innehållet med `new BufferReader(file.Bytes)`. Exemplet [Idle-spel](world/idle.md) visar detta. |

[Omkoppling av Unity-händelser](../unity-events-rewiring.md) beskriver hur texten från inmatningsfältet kommer fram till `OnTextChanged`.
