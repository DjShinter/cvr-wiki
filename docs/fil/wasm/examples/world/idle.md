---
title: Larong Idle
description: Larong idle para sa mga world na patuloy na nag-iipon ng resources habang wala ang manlalaro at nagse-save ng state gamit ang FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Sa larong idle na ito, nadaragdagan ang resources nang `perSecond` bawat segundo, kahit wala ang manlalaro sa world. Pagbalik niya, ginagamit ang naka-save na Unix timestamp sa milliseconds para kalkulahin ang offline na progreso. Ipi-pack ang state bilang maliit na binary save gamit ang `BufferWriter` at `BufferReader` at itatago ito sa `FileStorage`. Kaya kailangan ng script ang pahintulot ng world na `FileStorageApiAllowed` at, sa kasalukuyang build ng laro, ang `FileStorageReadRawFiles` din. Sa world lang ito tatakbo dahil para lang sa world ang mga binding ng `FileStorage` at `WorldPermissions`.

## Pag-set up ng scene

Kailangan mo ng Canvas sa world na may `resourceLabel` (TMP), `statusLabel` (TMP) at tatlong button (Save, Load at Reset) na nakakabit sa mga method na may `[ExternallyVisible]`, na `OnSaveClicked`, `OnLoadClicked` at `OnResetClicked`.

Idagdag ang `Idle` component sa root ng world at i-assign ang mga TMP field. Itakda ang `perSecond` sa gusto mong rate at ang `saveFileName` sa path na gagamitin mo sa bawat save (ang default ay `idle-save.bin`).

## Format ng save

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Bawat save ay 17 byte. Sa guest code lang ginagawa ang pag-pack, kaya tig-isang tawag lang sa host ang kailangan. Sa pag-save, tinatawag ang `FileStorage.WriteFile(saveFileName, w.Span)`. Sa pag-load, tinatawag ang `FileStorage.ReadFile`.

## Offline na progreso

I-save nang magkasama ang `(resources, lastTickUnixMs)` para may tala kung kailan na-save ang kasalukuyang resources. Ganito ang ginagawa ng script kapag naglo-load.

1. Basahin ang naka-save na `(resources, lastTickUnixMs)`.
2. Kalkulahin ang `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Idagdag ang resources na naipon gamit ang `resources += offlineSeconds * perSecond`.
4. Itakda ang `lastTickUnixMs = now`.

Pagkatapos, ang progreso habang online ang manlalaro na lang ang aasikasuhin ng loop ng `Update`. Nag-iipon ito sa real time simula sa huling tick.

## Mga tip at karaniwang pagkakamali

Gamitin ang `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` para sa aktuwal na oras. Binabasa ng module ang orasan gamit ang WASI, kaya tama ang oras na UTC sa sandbox. Nire-reset ang `Time.time` sa bawat pag-load ng scene at hindi ito umaandar habang wala ang manlalaro.

Mag-save kapag may partikular na event gaya ng pagpindot sa button, pag-upgrade o pag-exit. May quota ang `FileStorage.WriteFile` at isinusulat nitong muli ang buong file sa bawat tawag sa host.

Maglagay ng isang byte para sa bersyon sa simula ng save. Gamit iyon, puwede mong awtomatikong i-migrate ang mga lumang save kapag binago mo ang schema. Naka-disable bilang default sa module ang reflection na kailangan ng mga serializer na umaasa rito. Mas magaan ding gamitin ang 17 byte na binary data kaysa mag-parse ng JSON. Gumamit ng `double` o integer na type para sa resources dahil bumababa ang precision ng `float` kapag lumampas sa humigit-kumulang 16 milyon ang value.

Tawagin ang `StorageReady()` bago mag-access ng kahit anong file. Sinusuri nito ang `FileStorageApiAllowed` at `FileStorageReadRawFiles` para gumana pa rin ang laro sa bagong world o kung tumanggi ang user. Gamitin ang `FileExists` para makapagsimula nang maayos ang manlalarong wala pang save. Sa kasalukuyang build ng laro, nagti-throw ng exception ang `ReadFile` kapag walang file sa halip na magbalik ng walang lamang `CVRFile`. Humingi ng pahintulot kapag may kulang na kahit isang flag, dahil parehong kailangan para makagawa ng save file sa kasalukuyang build ng laro (tingnan ang [Storage ng File](../../file-storage.md#differences-in-the-current-game-build)).

## Validator

I-paste ang `Idle.cs` sa [validator](../../validator.mdx) gamit ang context na **World**. Kung **Avatar** o **Prop** ang pipiliin mo, ifa-flag nito ang `FileStorage` at `WorldPermissions` bilang para lang sa world.

## Mga puwedeng idagdag

| Puwedeng idagdag | Paano |
| --- | --- |
| Iba't ibang uri ng resource | Mag-pack ng isang byte para sa bilang ng mga uri, na sinusundan ng tig-isang pares na `(tag, value)` para sa bawat uri. |
| Dagdag na resources sa bawat manual na click | Isama ang [Clicker](clicker.md). Nagdaragdag ang `OnClicked` ng isang buong halaga kada click habang patuloy ang awtomatikong pag-ipon sa `Update`. |
| Mga upgrade na nagpaparami sa `perSecond` | Itago sa `int[]` ang mga level na nabili at kalkulahin ulit ang rate kapag nag-load. |
| Leaderboard | I-broadcast paminsan-minsan ang `resources` gamit ang `Networking.SendMessage` at lagyan ng label ang bawat entry gamit ang `GetUsername()` ng nagpadala. |

## Buong source code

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

## Kaugnay na mga page

Nasa [Storage ng File](../../file-storage.md) ang API para sa pag-save at nasa [Mga Pahintulot ng World](../../world-permissions.md) ang daloy ng paghingi ng pahintulot. Tingnan ang [BufferReader at BufferWriter](../../api/buffer-reader-writer.md) para sa pag-pack ng binary data.
