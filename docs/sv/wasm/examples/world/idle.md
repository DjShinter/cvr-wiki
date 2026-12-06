---
title: Idle-spel
description: Ett idle-spel för världar där resurserna fortsätter att öka när spelaren är borta och tillståndet sparas med FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

I det här idle-spelet anger `perSecond` hur mycket resursmängden ökar per sekund, även när spelaren är borta från världen. När spelaren återvänder räknar skriptet ut ökningen under frånvaron med hjälp av en sparad Unix-tidsstämpel i millisekunder.

Skriptet använder `BufferWriter` och `BufferReader` för att skriva och läsa tillståndet i ett kompakt binärt format. Filerna sparas med `FileStorage`, vilket kräver världsbehörigheten `FileStorageApiAllowed` och i den aktuella spelbuilden även `FileStorageReadRawFiles`. Eftersom `FileStorage` och `WorldPermissions` bara har bindningar för världar kan skriptet bara köras där.

## Scenkonfiguration [#scene-setup]

Skapa en Canvas i världsscenen med TMP-texterna `resourceLabel` och `statusLabel` samt knapparna ”Spara”, ”Läs in” och ”Återställ”. Koppla knapparna till motsvarande metoder med attributet `[ExternallyVisible]`, i ordningen `OnSaveClicked`, `OnLoadClicked` och `OnResetClicked`.

Placera komponenten `Idle` på världens rotobjekt och koppla TMP-fälten. Ställ in resursökningen per sekund i `perSecond` och ange en fast sökväg för sparfilen i `saveFileName`, som har standardvärdet `idle-save.bin`.

## Sparformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Spardata tar 17 byte per sparning. Eftersom modulen själv packar uppgifterna behövs bara ett värdanrop till `FileStorage.WriteFile(saveFileName, w.Span)` vid sparning och ett till `FileStorage.ReadFile` vid inläsning.

## Framsteg under spelarens frånvaro [#offline-progress]

Skriptet sparar `(resources, lastTickUnixMs)` som ett par eftersom både resursmängden och tidpunkten för den senaste uppdateringen behövs för att räkna ut ökningen under frånvaron. Vid inläsning räknas resurserna fram i följande ordning.

1. Läs in den sparade resursmängden och tidsstämpeln `(resources, lastTickUnixMs)`.
2. Beräkna frånvaron i sekunder med `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Räkna in resurserna som tillkom under frånvaron med `resources += offlineSeconds * perSecond`.
4. Uppdatera tidsstämpeln med `lastTickUnixMs = now`.

Därefter sköter `Update` bara ökningen medan spelaren är i världen och lägger i realtid till de resurser som tillkommit sedan den senaste uppdateringen.

## Tips och vanliga misstag [#tips-and-common-mistakes]

Den aktuella UTC-tiden hämtas med `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Modulen läser klockan via WASI, så tiden stämmer även i sandlådan. `Time.time` är olämplig här eftersom värdet nollställs vid sceninläsning och står stilla medan spelaren är borta.

Spara bara vid enskilda händelser, till exempel när spelaren trycker på en knapp, gör en uppgradering eller avslutar spelet. Värdanropet `FileStorage.WriteFile` skriver om hela filen och omfattas av en lagringskvot, så det ska aldrig göras i varje bildruta.

En byte i början av filen räcker för att ange formatversionen, så att gamla sparfiler kan konverteras automatiskt när formatet ändras och framstegen bevaras. JSON är olämpligt här eftersom reflektionsbaserade serialiserare behöver reflektion, som är avstängd som standard i modulen. Dessutom går det åt betydligt mindre arbete för att läsa 17 byte binärdata än för att tolka text. Resursmängden bör lagras som `double` eller med en heltalstyp eftersom `float` tappar precision när värdet överstiger ungefär 16 miljoner.

Åtkomst till filer förutsätter att `StorageReady()` har godkänt både `FileStorageApiAllowed` och `FileStorageReadRawFiles`. Om kontrollen görs vid varje filåtkomst kan själva spelet fortsätta fungera både i en ny värld och när användaren nekar behörighet. Eftersom det saknas en sparfil första gången spelaren kör spelet behöver skriptet kontrollera `FileExists` och börja med ett nytt tillstånd om filen saknas. I den aktuella spelbuilden kastar `ReadFile` då ett undantag och returnerar alltså ingen tom `CVRFile`. Skriptet begär behörighet så snart någon av flaggorna saknas, eftersom båda krävs för att skapa sparfilen i den aktuella spelbuilden. Kravet beskrivs på sidan om [fillagring](../../file-storage.md#differences-in-the-current-game-build).

## Skriptvalideraren [#validator]

Klistra in `Idle.cs` i [Skriptvalideraren](../../validator.mdx) och välj **World**. Med **Avatar** eller **Prop** markerar valideraren att `FileStorage` och `WorldPermissions` kräver en värld.

## Möjliga utbyggnader [#extending-it]

| Utbyggnad | Tillvägagångssätt |
| --- | --- |
| Flera resurstyper | Lagra antalet typer i den första byten, följd av ett `(tag, value)`-par för varje typ. |
| Resurser vid klick | Kombinera med [Klickspel](clicker.md) så att `OnClicked` lägger till en fast mängd per klick medan `Update` fortsätter att öka resursmängden över tid. |
| Uppgraderingar som multiplicerar `perSecond` | Lagra de köpta nivåerna i en `int[]` och räkna om ökningen per sekund när sparfilen läses in. |
| Topplista | Sänd ut `resources` då och då med `Networking.SendMessage` och märk varje post med namnet som hämtas från avsändarens `GetUsername()`. |

## Fullständig källkod [#full-source]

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

API:et för sparfiler beskrivs på sidan om [fillagring](../../file-storage.md). Sidan om [världsbehörigheter](../../world-permissions.md) förklarar hur behörighetsförfrågan går till, och [BufferReader och BufferWriter](../../api/buffer-reader-writer.md) visar hur binärdata packas.
