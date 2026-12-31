---
title: Idle-spel
description: Ett idle-spel för världar där resurserna fortsätter att samlas in när spelaren är borta och tillståndet sparas med FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

I det här idle-spelet ökar resursmängden med `perSecond` per sekund, även när spelaren är borta från världen. När spelaren återvänder beräknas framstegen under frånvaron utifrån en sparad Unix-tidsstämpel i millisekunder. Tillståndet packas i ett kompakt binärt format med `BufferWriter` och `BufferReader` och sparas med `FileStorage`. Skriptet behöver därför världsbehörigheten `FileStorageApiAllowed` samt, i den aktuella spelbuilden, `FileStorageReadRawFiles`. Spelet fungerar bara i en värld eftersom `FileStorage` och `WorldPermissions` är begränsade till världar. I en prop har anropen ingen effekt.

## Scenkonfiguration [#scene-setup]

1. Skapa en Canvas i världskoordinater med två `TextMeshProUGUI`-etiketter, en för resursmängden och en för statusmeddelanden.
2. Lägg till tre knappar, Spara, Läs in och Återställ, och koppla On Click () till `OnSaveClicked`, `OnLoadClicked` respektive `OnResetClicked`.
3. Lägg komponenten `Idle` på ett GameObject i världen. Dra etiketterna till `Resource Label` och `Status Label`, ange önskad ökningstakt i `Per Second` och behåll samma värde i `Save File Name` (standardvärdet är `idle-save.bin`). Om filnamnet ändras senare påbörjas en ny sparfil.

## Sparformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Varje sparfil upptar 17 byte. Skriptet packar själv uppgifterna, så de enda filoperationerna är ett anrop till `FileStorage.WriteFile(saveFileName, w.Span)` vid sparning och ett till `FileStorage.ReadFile` vid inläsning.

## Framsteg under spelarens frånvaro [#offline-progress]

Både resursmängden och tidpunkten för den senaste uppdateringen behövs, så skriptet sparar `(resources, lastTickUnixMs)` tillsammans. Vid inläsning utför skriptet följande steg.

1. Läs in sparade `(resources, lastTickUnixMs)`.
2. Beräkna frånvaron med `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Lägg till resurserna med `resources += offlineSeconds * perSecond`.
4. Ange `lastTickUnixMs = now`.

Därefter behöver `Update`-loopen bara hantera framstegen medan spelaren är i världen. Resurserna räknas upp i realtid sedan den senaste uppdateringen.

## Råd och vanliga misstag [#tips-and-common-mistakes]

Den aktuella tiden hämtas med `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, som ger faktisk UTC-tid i skript. `Time.time` är olämplig här eftersom den räknar tiden sedan spelet startade och inte tar hänsyn till spelarens frånvaro.

Spara vid enskilda händelser som knapptryckningar eller uppgraderingar, aldrig i varje bildruta. `FileStorage.WriteFile` skriver om hela filen, vars storlek räknas in i lagringskvoten. Skript får aldrig händelsen `OnApplicationQuit`, så en sparknapp eller sparning med några minuters mellanrum är ett tillförlitligt alternativ.

Låt den första byten i sparfilen ange formatversionen så att gamla sparfiler kan konverteras automatiskt när formatet ändras och framstegen bevaras. Undvik JSON eftersom reflektionsbaserade serialiserare behöver reflektion, som är avstängd såvida Enable Reflection inte är markerat i en `CCK Wasm Project Descriptor`. Ett binärt datablock på 17 byte är dessutom betydligt billigare att läsa än att tolka text. Lagra resursmängden som `double` eller med en heltalstyp, eftersom `float` tappar precision när värdet överstiger ungefär 16 miljoner.

Kontrollera `StorageReady()` före varje filåtkomst. Metoden kontrollerar både `FileStorageApiAllowed` och `FileStorageReadRawFiles` så att spelet fortfarande fungerar i en ny värld eller om spelaren nekar behörighet. Hantera även att sparfilen kan saknas. Kontrollera `FileExists` och börja med ett nytt tillstånd första gången spelaren kör spelet, eftersom `ReadFile` i den aktuella spelbuilden kastar ett undantag om filen saknas i stället för att returnera en tom `CVRFile`. Behörighet begärs när någon av flaggorna saknas, eftersom båda krävs för att skapa sparfilen i den aktuella spelbuilden (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

## Testning [#test-it]

1. Använd Build & Test i CCK:s byggverktyg. Godkänn behörighetsförfrågan med File Storage och Read User Files aktiverade och kontrollera att resursmängden ökar.
2. Tryck på Spara, lämna världen, vänta en minut och återvänd. Resursmängden inkluderar nu ökningen under frånvaron.
3. Tryck på Återställ för att ta bort sparfilen. Ta bort världens `WasmPermissions.json` enligt [05: Anteckningsblock med fillagring](../05-file-storage-notepad.md#where-the-note-is-saved) för att visa behörighetsförfrågan igen.

## Skriptvalideraren [#validator]

Klistra in `Idle.cs` i [skriptvalideraren](../../validator.mdx) med kontexten **World**. Med **Avatar** eller **Prop** markerar valideraren att `FileStorage` och `WorldPermissions` bara fungerar i världar.

## Utökningar [#extending-it]

| Utökning | Tillvägagångssätt |
| --- | --- |
| Flera resurstyper | Packa antalet typer i en byte, följd av ett `(tag, value)`-par per typ. |
| Resurser vid klick | Kombinera med [Klickspel](clicker.md). `OnClicked` lägger till en fast mängd vid varje klick medan `Update` fortsätter att öka resursmängden över tid. |
| Uppgraderingar som multiplicerar `perSecond` | Lagra de köpta nivåerna i en `int[]` och beräkna ökningstakten på nytt vid inläsning. |
| Topplista | Sänd ut `resources` då och då med `Networking.SendMessage` och märk varje post med avsändarens namn från `GetUsername()`. |

## Fullständig källkod [#full-source]

Källkoden finns också att ladda ned som [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Vidare läsning [#related]

[Fillagring](../../file-storage.md) beskriver API:t för sparning, [Världsbehörigheter](../../world-permissions.md) går igenom behörighetsförfrågan och [BufferReader och BufferWriter](../../api/buffer-reader-writer.md) visar hur binärdata packas.
