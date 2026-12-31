---
title: Larong idle
description: Larong idle para sa mga world na patuloy ang pag-ipon ng resource kahit wala ang manlalaro at gumagamit ng FileStorage para i-save ang state.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

Sa larong idle na ito, nadaragdagan ang mga resource nang `perSecond` bawat segundo kahit wala ang manlalaro sa world. Kapag bumalik siya, kinakalkula ang offline na progreso batay sa naka-save na Unix timestamp sa millisecond. Pino-pack ang state sa maliit na binary save gamit ang `BufferWriter` at `BufferReader` at iniimbak ito gamit ang `FileStorage`. Kaya kailangan ng script ang pahintulot sa world na `FileStorageApiAllowed` at, sa kasalukuyang build ng laro, ang `FileStorageReadRawFiles` din. Sa world lamang ito gumagana dahil para lamang sa world ang `FileStorage` at `WorldPermissions`. Walang epekto ang mga tawag sa prop.

## Pag-set up ng scene [#scene-setup]

1. Gumawa ng Canvas sa world space na may dalawang `TextMeshProUGUI` na label, isa para sa mga resource at isa para sa mga mensahe ng status.
2. Magdagdag ng tatlong button, Save, Load at Reset, at ikabit ang kani-kanilang On Click () sa `OnSaveClicked`, `OnLoadClicked` at `OnResetClicked`.
3. Idagdag ang component na `Idle` sa isang GameObject sa world, i-drag ang mga label sa `Resource Label` at `Status Label`, at itakda ang `Per Second` sa gustong dami kada segundo. Panatilihin ang `Save File Name` (default na `idle-save.bin`) dahil magsisimula ang bagong save kapag binago ito kalaunan.

## Format ng save file [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

17 byte ang bawat save. Sa mismong script ginagawa ang pag-pack, kaya iisa lamang ang file operation sa bawat pag-save gamit ang `FileStorage.WriteFile(saveFileName, w.Span)` at sa bawat pag-load gamit ang `FileStorage.ReadFile`.

## Offline na progreso [#offline-progress]

I-save nang magkasama ang `(resources, lastTickUnixMs)` para may tala ng oras bukod sa kasalukuyang dami ng resource. Ganito ang ginagawa ng script sa pag-load.

1. Binabasa ang naka-save na `(resources, lastTickUnixMs)`.
2. Kinakalkula ang `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Idinaragdag ang naipon gamit ang `resources += offlineSeconds * perSecond`.
4. Itinatakda ang `lastTickUnixMs = now`.

Pagkatapos nito, ang progreso habang online ang manlalaro na lamang ang pinoproseso ng loop ng `Update`, na nagdaragdag ng resource sa real time batay sa oras na lumipas mula sa huling tick.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Para makuha ang aktuwal na oras, gamitin ang `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, na nagbibigay ng totoong oras sa UTC sa loob ng script. Hindi angkop ang `Time.time` dito dahil sumusukat ito ng oras mula nang magsimula ang laro at hindi nito isinasaalang-alang ang panahong wala ang manlalaro.

Mag-save sa mga event gaya ng pagpindot sa button o pag-upgrade, at huwag sa bawat frame. Muling isinusulat ng `FileStorage.WriteFile` ang buong file at kasama ito sa quota. Hindi natatanggap ng mga script ang `OnApplicationQuit`, kaya mas maaasahan ang button para mag-save o ang pag-save kada ilang minuto.

Maglagay ng byte para sa bersiyon sa simula ng save. Sa tulong ng byte na ito, awtomatikong maililipat ang mga lumang save sa bagong schema nang hindi nawawala ang mga ito o kinakailangang abisuhan ang manlalaro. Iwasan ang JSON dahil kailangan ng mga serializer na gumagamit ng reflection ang Enable Reflection, na naka-off maliban kung pipiliin ito sa `CCK Wasm Project Descriptor`. Mas magaan din ang 17 byte na binary data kaysa pag-parse ng text. Gumamit ng `double` o integer na type para sa mga resource dahil bumababa ang precision ng `float` kapag lumampas sa humigit-kumulang 16 milyon ang value.

Bago mag-access ng file, gamitin ang `StorageReady()` upang suriin ang `FileStorageApiAllowed` at `FileStorageReadRawFiles`. Sa ganitong paraan, gagana pa rin ang laro sa bagong world o kung tumanggi ang user. Isaalang-alang din ang kalagayang wala pang file. Suriin ang `FileExists` upang maayos na makapagsimula ang bagong manlalarong wala pang save, dahil sa kasalukuyang build ng laro, naglalabas ng exception ang `ReadFile` kapag wala ang file sa halip na magbalik ng walang lamang `CVRFile`. Humihingi ng pahintulot kapag kulang ang alinman sa dalawang flag, dahil parehong kailangan ang mga ito upang makagawa ng save file sa kasalukuyang build ng laro (tingnan ang [Storage ng file](../../file-storage.md#differences-in-the-current-game-build)).

## Pagsubok sa script [#test-it]

1. Gamitin ang Build & Test sa builder ng CCK. Tanggapin ang prompt para sa pahintulot nang naka-on ang File Storage at Read User Files, at obserbahang tumataas ang bilang ng resource.
2. Pindutin ang Save, umalis sa world, maghintay ng isang minuto at bumalik. Kasama na sa dami ng resource ang naipon habang wala ang manlalaro.
3. Pindutin ang Reset para burahin ang save. Para muling makita ang prompt para sa pahintulot, burahin ang `WasmPermissions.json` ng world gaya ng nakasaad sa [05: Notepad na may storage ng file](../05-file-storage-notepad.md#where-the-note-is-saved).

## Validator ng Script [#validator]

I-paste ang `Idle.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Sa **Avatar** o **Prop**, itinuturo ng validator na para lamang sa world ang `FileStorage` at `WorldPermissions`.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Iba't ibang uri ng resource | Mag-pack ng isang byte para sa bilang ng uri at sundan ito ng mga pares na `(tag, value)`, tig-isa para sa bawat uri. |
| Dagdag na resource sa bawat pindot | Isama ang [Larong clicker](clicker.md). Nagdaragdag ang `OnClicked` ng isang takdang halaga habang patuloy ang awtomatikong pag-ipon sa `Update`. |
| Mga upgrade na nagpaparami sa `perSecond` | Itago sa `int[]` ang mga nabiling level at kalkulahin muli ang dami kada segundo sa pag-load. |
| Leaderboard | I-broadcast paminsan-minsan ang `resources` gamit ang `Networking.SendMessage` at lagyan ng label ang bawat entry gamit ang `GetUsername()` ng nagpadala. |

## Buong source code [#full-source]

Puwede ring i-download ang script bilang [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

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

## Mga kaugnay na pahina [#related]

Tinatalakay sa [Storage ng file](../../file-storage.md) ang API sa pag-save, sa [Mga pahintulot sa world](../../world-permissions.md) ang daloy ng prompt para sa pahintulot, at sa [BufferReader at BufferWriter](../../api/buffer-reader-writer.md) ang pag-pack ng binary data.
