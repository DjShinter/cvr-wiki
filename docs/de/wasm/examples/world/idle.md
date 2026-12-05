---
title: Idle-Spiel
description: Ein Idle-Spiel für Welten, das auch in Abwesenheit des Spielers Ressourcen erzeugt und seinen Zustand mit FileStorage speichert.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

In diesem Idle-Spiel kommen pro Sekunde `perSecond` Ressourcen hinzu, auch wenn der Spieler die Welt verlassen hat. Bei seiner Rückkehr berechnet das Skript den Offline-Fortschritt aus einem gespeicherten Unix-Zeitstempel in Millisekunden. Es schreibt und liest den Zustand mit `BufferWriter` und `BufferReader` in einem kompakten Binärformat. Zum Speichern über `FileStorage` braucht es die Weltberechtigung `FileStorageApiAllowed` und im aktuellen Spielbuild zusätzlich `FileStorageReadRawFiles`. Das Beispiel läuft nur in Welten, weil es die Bindungen für `FileStorage` und `WorldPermissions` braucht.

## Szene einrichten

Du brauchst einen Canvas in der Welt mit `resourceLabel` (TMP), `statusLabel` (TMP) und drei Buttons zum Speichern, Laden und Zurücksetzen. Verbinde die Buttons mit den als `[ExternallyVisible]` deklarierten Methoden `OnSaveClicked`, `OnLoadClicked` und `OnResetClicked`.

Füge die Komponente `Idle` dem Wurzelobjekt der Welt hinzu und weise die TMP-Anzeigen zu. Lege in `perSecond` fest, wie viele Ressourcen pro Sekunde hinzukommen. Verwende für `saveFileName` einen festen Pfad (standardmäßig `idle-save.bin`).

## Speicherformat

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Pro Spielstand sind das 17 Byte. Das Packen und Auslesen läuft im Gast. Nur das Speichern mit `FileStorage.WriteFile(saveFileName, w.Span)` und das Laden mit `FileStorage.ReadFile` brauchen jeweils einen Hostaufruf.

## Offline-Fortschritt

Speichere `(resources, lastTickUnixMs)` zusammen. So weiß das Skript beim Laden, wann der Ressourcenstand zuletzt berechnet wurde. Beim Laden läuft es so ab.

1. Lies das gespeicherte Wertepaar `(resources, lastTickUnixMs)`.
2. Berechne `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. Rechne den Zuwachs mit `resources += offlineSeconds * perSecond` an.
4. Setze `lastTickUnixMs = now`.

Danach berechnet `Update` nur noch den Zuwachs seit dem letzten Tick, solange der Spieler online ist.

## Tipps und häufige Fehler

Verwende für die tatsächliche Uhrzeit `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. Das Modul liest die Uhr über WASI. So stimmt die UTC-Zeit auch in der Sandbox. `Time.time` setzt sich beim Laden einer Szene zurück und läuft in Abwesenheit des Spielers nicht weiter.

Speichere bei einzelnen Ereignissen wie einem Buttonklick, einer Verbesserung oder beim Beenden. Pro Frame zu speichern wäre zu häufig. `FileStorage.WriteFile` ist ein Hostaufruf, der die ganze Datei neu schreibt und einem Speicherkontingent unterliegt.

Setze ein Versionsbyte an den Anfang des Spielstands. Dadurch kannst du alte Spielstände beim Ändern des Formats im Hintergrund umwandeln und erhalten. Lass JSON weg. Serializer, die Reflection nutzen, brauchen eine Funktion, die das Modul standardmäßig deaktiviert. Ein Binärblock mit 17 Byte lässt sich außerdem mit deutlich weniger Aufwand lesen als Text. Speichere Ressourcen als `double` oder als Ganzzahl, weil ein `float` ab ungefähr 16 Millionen an Genauigkeit verliert.

Prüfe vor jedem Dateizugriff mit `StorageReady()`, ob sowohl `FileStorageApiAllowed` als auch `FileStorageReadRawFiles` gesetzt sind. So bleibt das Spiel spielbar, wenn die Welt frisch geladen wurde oder der Spieler den Zugriff abgelehnt hat. Berücksichtige auch den Fall, dass die Datei fehlt. Prüfe mit `FileExists`, ob ein Spielstand vorliegt, und starte andernfalls mit einem leeren Spielstand. Im aktuellen Spielbuild löst `ReadFile` bei einer fehlenden Datei eine Ausnahme aus. Ein leeres `CVRFile` bekommst du dabei nicht. Fehlt eines der Flags, fordert das Skript die Berechtigung an, denn das Spiel kann die Speicherdatei nur mit beiden anlegen (siehe [Dateispeicher](../../file-storage.md#differences-in-the-current-game-build)).

## Validator

Füge `Idle.cs` in den [Validator](../../validator.mdx) ein und wähle den Kontext **World**. In **Avatar** oder **Prop** meldet der Validator, dass `FileStorage` und `WorldPermissions` Welten vorbehalten sind.

## Erweiterungen

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Ressourcenarten | Schreibe die Anzahl der Arten in ein Byte, gefolgt von einem `(tag, value)`-Paar pro Art. |
| Zusätzliche Ressourcen durch Klicks | Kombiniere das Beispiel mit dem [Clicker](clicker.md). `OnClicked` rechnet pro Klick einen festen Betrag hinzu, während `Update` den passiven Zuwachs weiter berechnet. |
| Verbesserungen, die `perSecond` vervielfachen | Speichere die gekauften Stufen als `int[]` und berechne die Rate beim Laden neu. |
| Rangliste | Sende `resources` gelegentlich mit `Networking.SendMessage` an alle. Verwende `GetUsername()` des Absenders als Namen für den Eintrag. |

## Vollständiger Quellcode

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

## Siehe auch

Unter [Dateispeicher](../../file-storage.md) findest du die API zum Speichern und unter [Weltberechtigungen](../../world-permissions.md) den Ablauf der Berechtigungsabfrage. [BufferReader und BufferWriter](../../api/buffer-reader-writer.md) zeigt, wie du Binärdaten packst.
