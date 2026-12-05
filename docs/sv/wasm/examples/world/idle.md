---
title: Idle-spel
description: Ett idle-spel för världar som samlar resurser även när spelaren är borta och sparar tillståndet med FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

I det här idle-spelet ökar resurserna med `perSecond` per sekund, även när spelaren inte är i världen. När spelaren kommer tillbaka räknar skriptet ut vad som samlats in under frånvaron med hjälp av en sparad Unix-tidsstämpel i millisekunder. Skriptet packar och läser tillståndet som binära spardata med `BufferWriter` och `BufferReader` och sparar det med `FileStorage`. Det kräver världsbehörigheten `FileStorageApiAllowed` och i det aktuella spelbygget även `FileStorageReadRawFiles`. Skriptet kan bara köras i världar eftersom `FileStorage` och `WorldPermissions` bara har bindningar där.

## Förbered scenen

Du behöver en Canvas i världen med `resourceLabel` (TMP) och `statusLabel` (TMP) samt tre knappar (Spara, Läs in och Återställ). Koppla knapparna till motsvarande metoder med attributet `[ExternallyVisible]`. De heter `OnSaveClicked`, `OnLoadClicked` och `OnResetClicked`.

Lägg till en `Idle`-komponent på världens rotobjekt och koppla TMP-fälten. Ange hur många resurser per sekund du vill ha i `perSecond` och välj en sökväg i `saveFileName` som kan återanvändas varje gång du sparar (standardvärdet är `idle-save.bin`).

## Sparformat

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Varje sparning tar 17 byte. Packningen sker i modulen, så de enda värdanropen är ett `FileStorage.WriteFile(saveFileName, w.Span)` när du sparar och ett `FileStorage.ReadFile` när du läser in.

## Framsteg medan spelaren är borta

Spara `(resources, lastTickUnixMs)` tillsammans så att skriptet vet när resursmängden senast uppdaterades. När skriptet läser in sparfilen gör det följande.

1. Läs det sparade paret `(resources, lastTickUnixMs)`.
2. Beräkna `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Lägg till resurserna med `resources += offlineSeconds * perSecond`.
4. Sätt `lastTickUnixMs = now`.

Därefter behöver `Update` bara lägga till resurser i realtid från den senaste uppdateringen medan spelaren är i världen.

## Tips och vanliga misstag

Använd `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` för att läsa klockan. Modulen läser klockan via WASI, så UTC-tiden stämmer även i sandlådan. `Time.time` nollställs när scener läses in och räknar inte tiden medan spelaren är borta.

Spara vid enskilda händelser, till exempel när spelaren trycker på en knapp, köper en uppgradering eller avslutar spelet. Undvik att spara varje bildruta. `FileStorage.WriteFile` är ett värdanrop som skriver om hela filen och omfattas av en lagringskvot.

Lägg en versionsbyte först i sparfilen. Den räcker för att du ska kunna uppdatera gamla sparfiler automatiskt när du ändrar formatet. Undvik JSON. Serialiserare som bygger på reflektion behöver den funktion som modulen stänger av som standard, och 17 byte binärdata är mycket billigare att läsa än text. Lagra resurserna som en `double` eller en heltalstyp eftersom en `float` tappar precision över ungefär 16 miljoner.

Kontrollera `StorageReady()` vid varje filåtkomst. Den kontrollerar både `FileStorageApiAllowed` och `FileStorageReadRawFiles` så att spelet fungerar även i en ny värld eller när användaren nekar behörighet. Hantera också fallet där filen saknas. Vid första körningen finns ingen sparfil, så kontrollera `FileExists` och börja från start om filen saknas. I det aktuella spelbygget kastar `ReadFile` ett undantag när filen saknas i stället för att ge en tom `CVRFile`. Skriptet begär behörighet om någon av flaggorna saknas eftersom det aktuella spelbygget behöver båda för att skapa sparfilen (se [Fillagring](../../file-storage.md#differences-in-the-current-game-build)).

## Skriptvalideraren

Klistra in `Idle.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **World**. Under **Avatar** eller **Prop** markerar valideraren att `FileStorage` och `WorldPermissions` bara fungerar i världar.

## Bygg vidare

| Utbyggnad | Så gör du |
| --- | --- |
| Flera resurstyper | Packa antalet typer i en byte, följd av ett `(tag, value)`-par per typ. |
| Manuella klick ger resurser | Kombinera med [Klickspel](clicker.md). `OnClicked` lägger till en fast mängd vid varje klick medan `Update` fortsätter lägga till resurser över tid. |
| Uppgraderingar som multiplicerar `perSecond` | Spara de köpta nivåerna som en `int[]` och räkna om takten vid inläsning. |
| Topplista | Sänd ut `resources` då och då med `Networking.SendMessage` och märk varje post med avsändarens `GetUsername()`. |

## Fullständig källkod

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

## Se även

I [Fillagring](../../file-storage.md) hittar du API:et för att spara. [Världsbehörigheter](../../world-permissions.md) visar hur du begär behörighet och [BufferReader och BufferWriter](../../api/buffer-reader-writer.md) förklarar hur du packar binärdata.
