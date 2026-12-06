---
title: Larong idle
description: Sa larong idle na ito para sa mga world, patuloy ang pag-ipon ng mga resource kahit wala ang manlalaro, at sine-save ang state gamit ang FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Nadaragdagan ang mga resource nang `perSecond` bawat segundo sa larong idle na ito, kahit wala ang manlalaro sa world. Sa pagbabalik ng manlalaro, kinakalkula ang offline na progreso mula sa naka-save na Unix timestamp na nasa millisecond. Ginagamit ang `BufferWriter` at `BufferReader` para isulat at basahin ang state sa isang maliit na binary save file na nakaimbak sa `FileStorage`. Kaya kailangan ng script ang pahintulot sa world na `FileStorageApiAllowed` at, sa kasalukuyang build ng laro, ang `FileStorageReadRawFiles`. Sa world lamang tatakbo ang script dahil doon lamang magagamit ang mga binding ng `FileStorage` at `WorldPermissions`.

## Pag-set up ng scene [#scene-setup]

Gumawa ng Canvas sa world na may `resourceLabel` (TMP), `statusLabel` (TMP) at tatlong button na Save, Load at Reset. Ikabit ang mga ito sa kani-kanilang method na may `[ExternallyVisible]`, ayon sa pagkakasunod na `OnSaveClicked`, `OnLoadClicked` at `OnResetClicked`.

Idagdag ang component na `Idle` sa root ng world at i-assign ang mga TMP field. Sa `perSecond`, itakda kung gaano karaming resource ang madaragdag bawat segundo, at sa `saveFileName`, itakda ang path na gagamitin sa bawat pag-save (ang default na path ay `idle-save.bin`).

## Format ng save file [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

May 17 byte ang bawat save. Sa guest code ginagawa ang pag-pack, kaya tig-iisang tawag lamang sa host ang kailangan. Ginagamit ang `FileStorage.WriteFile(saveFileName, w.Span)` sa pag-save at ang `FileStorage.ReadFile` sa pag-load.

## Offline na progreso [#offline-progress]

I-save nang magkasama ang `(resources, lastTickUnixMs)` upang may tala kung kailan huling na-update ang bilang ng mga resource. Sa pag-load, ganito kinakalkula ng script ang naipon habang wala ang manlalaro.

1. Binabasa nito ang naka-save na `(resources, lastTickUnixMs)`.
2. Kinakalkula nito ang `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Idinaragdag nito ang naipong resource gamit ang `resources += offlineSeconds * perSecond`.
4. Itinatakda nito ang `lastTickUnixMs = now`.

Mula roon, habang online ang manlalaro, ginagamit na lamang ng loop ng `Update` ang oras na lumipas mula sa huling tick upang idagdag sa real time ang naipong mga resource.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Kunin ang aktuwal na oras gamit ang `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Sa WASI binabasa ng module ang orasan, kaya tama ang oras na UTC sa loob ng sandbox. Hindi angkop ang `Time.time` dahil nagre-reset ito sa bawat pag-load ng scene at hindi umaandar habang wala ang manlalaro.

Mag-save lamang sa mga event na paisa-isang nangyayari, gaya ng pagpindot sa button, pag-upgrade o paglabas ng laro. Iwasan ang pag-save sa bawat frame dahil isinusulat muli ng `FileStorage.WriteFile` ang buong file sa bawat tawag sa host at may quota ang tawag na iyon.

Maglagay ng isang byte para sa bersiyon sa simula ng save file. Sa iisang byte na ito nakabatay ang awtomatikong paglipat ng mga lumang save sa bagong schema nang walang abiso, kaya hindi mawawala ang mga iyon kapag nagbago ang format. Iwasan ang JSON dahil naka-disable bilang default sa module ang reflection na kailangan ng mga serializer na umaasa rito. Mas magaan ding gumamit ng 17 byte na binary data kaysa mag-parse ng text. Gumamit ng `double` o ng integer na type para sa mga resource dahil nababawasan ang precision ng `float` kapag lumampas sa humigit-kumulang 16 milyon ang value.

Bago mag-access ng anumang file, tiyaking pinapayagan ito ng `StorageReady()`, na sumusuri sa `FileStorageApiAllowed` at `FileStorageReadRawFiles`. Sa ganitong paraan, gagana pa rin ang laro sa bagong world o kung tumanggi ang user. Suriin din ang `FileExists` upang makapagsimula nang maayos ang isang manlalarong wala pang save. Sa kasalukuyang build ng laro, naglalabas ng exception ang `ReadFile` kung wala ang file, sa halip na magbalik ng `CVRFile` na walang laman. Nagpapadala ng kahilingan para sa pahintulot kung may kulang na kahit isang flag, dahil parehong kailangan ang mga ito para makagawa ng save file sa kasalukuyang build ng laro (tingnan ang [Storage ng File](../../file-storage.md#differences-in-the-current-game-build)).

## Validator ng Script [#validator]

I-paste ang `Idle.cs` sa [Validator ng Script](../../validator.mdx) at piliin ang context na **World**. Sa **Avatar** o **Prop**, ituturo ng validator na para lamang sa world ang `FileStorage` at `WorldPermissions`.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Maraming uri ng resource | Sa pag-pack, maglaan ng isang byte para sa bilang ng mga uri at sundan ito ng tig-isang pares na `(tag, value)` para sa bawat uri. |
| Dagdag na resource sa bawat pindot | Isama ang [Larong clicker](clicker.md). Magdaragdag ang `OnClicked` ng isang takdang halaga sa bawat pindot habang nagpapatuloy ang awtomatikong pag-ipon sa `Update`. |
| Mga upgrade na nagpaparami sa `perSecond` | Itago ang mga nabili nang level sa isang `int[]` at kalkulahin muli ang rate sa pag-load. |
| Leaderboard | I-broadcast paminsan-minsan ang `resources` gamit ang `Networking.SendMessage` at gamitin ang `GetUsername()` ng nagpadala bilang label ng bawat entry. |

## Buong source code [#full-source]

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

Inilalarawan sa [Storage ng File](../../file-storage.md) ang API para sa pag-save at sa [Mga Pahintulot ng World](../../world-permissions.md) ang daloy ng pagpapakita ng prompt para sa pahintulot. Saklaw ng [BufferReader at BufferWriter](../../api/buffer-reader-writer.md) ang pag-pack ng binary data.
