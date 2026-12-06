---
title: Idle-Spiel
description: In diesem Idle-Spiel für Welten sammeln sich auch in Abwesenheit des Spielers Ressourcen an. Das Skript speichert den Spielstand mit FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

Pro Sekunde erhöht sich der Ressourcenvorrat um `perSecond`, auch wenn sich der Spieler gerade nicht in der Welt befindet. Sobald er zurückkehrt, berechnet das Skript den Offline-Fortschritt anhand eines gespeicherten Unix-Zeitstempels in Millisekunden. Mit `BufferWriter` und `BufferReader` schreibt und liest das Skript den Spielstand in einem kompakten Binärformat. Die Speicherung über `FileStorage` setzt die Weltberechtigung `FileStorageApiAllowed` voraus, im aktuellen Spiel-Build zusätzlich `FileStorageReadRawFiles`. Das Skript läuft ausschließlich in Welten, da die Bindungen für `FileStorage` und `WorldPermissions` nur dort verfügbar sind.

## Aufbau der Szene [#scene-setup]

In der Welt wird ein Canvas mit den TMP-Textanzeigen `resourceLabel` und `statusLabel` sowie je einer Schaltfläche zum Speichern, Laden und Zurücksetzen eingerichtet. Die Schaltflächen werden in dieser Reihenfolge mit den als `[ExternallyVisible]` gekennzeichneten Methoden `OnSaveClicked`, `OnLoadClicked` und `OnResetClicked` verbunden.

Die Komponente `Idle` sitzt am Wurzelobjekt der Welt und erhält Verweise auf beide TMP-Textanzeigen. `perSecond` legt fest, wie viele Ressourcen pro Sekunde hinzukommen, und `saveFileName` gibt einen festen Pfad für die Speicherdatei vor (Standardwert `idle-save.bin`).

## Speicherformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Ein Spielstand belegt 17 Byte. Das Schreiben und Lesen des Binärformats erfolgt vollständig im Gast. Daher genügt beim Speichern ein Hostaufruf von `FileStorage.WriteFile(saveFileName, w.Span)` und beim Laden einer von `FileStorage.ReadFile`.

## Offline-Fortschritt [#offline-progress]

Das Skript speichert `(resources, lastTickUnixMs)` als Wertepaar, damit beim Laden neben dem Ressourcenstand auch der Zeitpunkt der letzten Berechnung bekannt ist. Daraus ergibt sich der Offline-Fortschritt in vier Schritten.

1. Das gespeicherte Wertepaar `(resources, lastTickUnixMs)` lesen.
2. Mit `offlineSeconds = (now - lastTickUnixMs) / 1000` die verstrichene Zeit in Sekunden berechnen.
3. Den Zuwachs mit `resources += offlineSeconds * perSecond` zum Ressourcenstand addieren.
4. Den Zeitstempel mit `lastTickUnixMs = now` aktualisieren.

Anschließend berücksichtigt `Update` nur noch den Fortschritt während der Online-Zeit. Die Ressourcen werden in Echtzeit ab dem jeweils letzten Tick gutgeschrieben.

## Hinweise und häufige Fehler [#tips-and-common-mistakes]

Die tatsächliche Uhrzeit liefert `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Da das Modul die Systemuhr über WASI abfragt, steht ihm auch in der Sandbox die korrekte UTC-Zeit zur Verfügung. `Time.time` eignet sich dafür nicht, weil der Wert beim Laden einer Szene zurückgesetzt wird und während der Abwesenheit des Spielers nicht weiterläuft.

Gespeichert wird nur bei einzelnen Ereignissen wie dem Betätigen einer Schaltfläche, einer Verbesserung oder beim Beenden des Spiels. Für eine Speicherung in jedem Frame eignet sich `FileStorage.WriteFile` nicht, weil der Hostaufruf jedes Mal die gesamte Datei neu schreibt und einem Speicherkontingent unterliegt.

Ein Versionsbyte am Anfang des Spielstands erlaubt es, ältere Spielstände bei einer Formatänderung im Hintergrund zu konvertieren und so zu erhalten. Das Beispiel verwendet ein Binärformat, weil JSON-Serializer, die Reflection verwenden, im Modul standardmäßig nicht funktionieren und sich ein Binärblock von 17 Byte mit erheblich weniger Aufwand lesen lässt als Text. Für den Ressourcenstand empfiehlt sich ein `double` oder ein Ganzzahltyp, weil `float` jenseits von etwa 16 Millionen an Genauigkeit verliert.

Vor jedem Dateizugriff prüft `StorageReady()`, ob sowohl `FileStorageApiAllowed` als auch `FileStorageReadRawFiles` vorliegen. So bleibt das Spiel auch dann spielbar, wenn die Welt gerade erst geladen wurde oder der Spieler den Zugriff abgelehnt hat. Beim ersten Start liegt noch kein Spielstand vor, deshalb prüft das Skript zunächst mit `FileExists`, ob die Datei existiert. Fehlt sie, beginnt das Spiel ohne gespeicherte Daten, da `ReadFile` im aktuellen Spiel-Build in diesem Fall eine Ausnahme auslöst und kein leeres `CVRFile` zurückgibt. Fehlt eine der beiden Berechtigungen, fordert das Skript sie an, weil sich die Speicherdatei in diesem Build nur mit beiden anlegen lässt (siehe [Dateispeicher](../../file-storage.md#differences-in-the-current-game-build)).

## Validator [#validator]

`Idle.cs` lässt sich im [Validator](../../validator.mdx) im Kontext **World** prüfen. Bei **Avatar** oder **Prop** meldet der Validator, dass `FileStorage` und `WorldPermissions` nur in Welten verfügbar sind.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Ressourcenarten | Die Anzahl der Arten in einem Byte speichern und für jede Art ein `(tag, value)`-Paar folgen lassen. |
| Zusätzliche Ressourcen durch Klicks | Das Beispiel mit dem [Clicker-Spiel](clicker.md) kombinieren, sodass `OnClicked` pro Klick einen festen Betrag addiert, während `Update` den zeitabhängigen Zuwachs weiter berechnet. |
| Verbesserungen mit Multiplikator für `perSecond` | Die gekauften Stufen als `int[]` speichern und beim Laden den Zuwachs pro Sekunde neu berechnen. |
| Rangliste | `resources` gelegentlich über `Networking.SendMessage` an alle senden und für jeden Eintrag den Namen des Absenders über `GetUsername()` ermitteln. |

## Vollständiger Quellcode [#full-source]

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

## Verwandte Themen [#related]

Die API zum Speichern ist unter [Dateispeicher](../../file-storage.md) beschrieben, der Ablauf des Berechtigungsdialogs unter [Weltberechtigungen](../../world-permissions.md). Das Schreiben und Lesen von Binärdaten behandelt die Seite [BufferReader und BufferWriter](../../api/buffer-reader-writer.md).
