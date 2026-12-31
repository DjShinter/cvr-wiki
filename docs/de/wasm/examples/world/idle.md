---
title: Idle-Spiel
description: Idle-Spiel für Welten, in dem auch während der Abwesenheit des Spielers Ressourcen erzeugt werden. Der Spielstand wird mit FileStorage gespeichert.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

In diesem Idle-Spiel wächst der Ressourcenbestand pro Sekunde um den Wert von `perSecond`, auch wenn sich der Spieler außerhalb der Welt befindet. Bei seiner Rückkehr berechnet das Skript den Offline-Fortschritt anhand eines gespeicherten Unix-Zeitstempels in Millisekunden. Mit `BufferWriter` und `BufferReader` wird der Spielstand in einem kompakten Binärformat verarbeitet und mit `FileStorage` gespeichert. Dazu benötigt das Skript die Weltberechtigung `FileStorageApiAllowed`, im aktuellen Spiel-Build zusätzlich `FileStorageReadRawFiles`. Das Beispiel funktioniert ausschließlich in Welten, da `FileStorage` und `WorldPermissions` nur dort verfügbar sind. In einem Prop bleiben die Aufrufe wirkungslos.

## Aufbau der Szene [#scene-setup]

1. Ein Canvas im Weltkoordinatensystem mit zwei `TextMeshProUGUI`-Anzeigen erstellen, eine für den Ressourcenbestand und eine für Statusmeldungen.
2. Die drei Schaltflächen Save, Load und Reset hinzufügen und deren On Click () jeweils mit `OnSaveClicked`, `OnLoadClicked` und `OnResetClicked` verknüpfen.
3. Die Komponente `Idle` an einem GameObject in der Welt hinzufügen, die Anzeigen per Drag-and-drop den Feldern `Resource Label` und `Status Label` zuweisen, unter `Per Second` die gewünschte Rate einstellen und `Save File Name` beibehalten (Standardwert `idle-save.bin`). Eine spätere Änderung des Dateinamens führt zu einem neuen Spielstand.

## Speicherformat [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

Pro Spielstand ergeben sich 17 Byte. Da das Skript die Daten selbst in das Binärformat bringt, genügt zum Speichern ein Aufruf von `FileStorage.WriteFile(saveFileName, w.Span)` und zum Laden ein Aufruf von `FileStorage.ReadFile`.

## Offline-Fortschritt [#offline-progress]

Damit sich der Zuwachs während der Abwesenheit berechnen lässt, wird `(resources, lastTickUnixMs)` gemeinsam gespeichert. Beim Laden führt das Skript folgende Schritte aus.

1. Das gespeicherte Wertepaar `(resources, lastTickUnixMs)` einlesen.
2. `offlineSeconds = (now - lastTickUnixMs) / 1000` berechnen.
3. Den Zuwachs mit `resources += offlineSeconds * perSecond` addieren.
4. `lastTickUnixMs = now` setzen.

Anschließend muss die laufende `Update`-Schleife nur noch den Fortschritt während der Anwesenheit des Spielers berechnen. Dazu wird der seit dem letzten Tick erzielte Zuwachs in Echtzeit addiert.

## Hinweise und häufige Fehler [#tips-and-common-mistakes]

Als Zeitbasis eignet sich `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`, da die Methode im Skript die tatsächliche UTC-Zeit liefert. `Time.time` zählt ab dem Spielstart und erfasst die Dauer der Abwesenheit des Spielers daher nicht.

Der Spielstand wird bei einzelnen Ereignissen wie dem Betätigen einer Schaltfläche oder einem Upgrade gespeichert. Speichern in jedem Frame ist zu vermeiden. `FileStorage.WriteFile` schreibt die gesamte Datei neu, deren Größe auf das Speicherkontingent angerechnet wird. Da Skripte nie `OnApplicationQuit` empfangen, empfiehlt sich eine Schaltfläche zum Speichern oder ein automatischer Speichervorgang alle paar Minuten.

Ein Versionsbyte am Anfang des Spielstands ermöglicht es, ältere Spielstände bei Änderungen am Datenformat im Hintergrund zu konvertieren und so zu erhalten. JSON ist hier ungeeignet, da Reflection-basierte Serializer Reflection voraussetzen. Diese Funktion ist deaktiviert, solange im `CCK Wasm Project Descriptor` Enable Reflection nicht aktiviert ist. Ein Binärblock von 17 Byte lässt sich mit wesentlich geringerem Aufwand verarbeiten als Text. Für den Ressourcenbestand eignet sich `double` oder ein Ganzzahltyp, da `float` oberhalb von etwa 16 Millionen an Genauigkeit verliert.

Vor jedem Dateizugriff prüft `StorageReady()` sowohl `FileStorageApiAllowed` als auch `FileStorageReadRawFiles`, damit das Spiel auch in einer erstmals geladenen Welt oder bei abgelehnter Berechtigung funktioniert. Beim ersten Besuch existiert noch kein Spielstand. Deshalb wird mit `FileExists` geprüft, ob die Datei vorhanden ist, damit sich das Spiel andernfalls mit einem neuen Spielstand starten lässt. Im aktuellen Spiel-Build löst `ReadFile` bei einer fehlenden Datei eine Ausnahme aus, anstatt ein leeres `CVRFile` zurückzugeben. Sobald eine der beiden Berechtigungen fehlt, wird eine Anfrage gestellt, da sich die Speicherdatei im aktuellen Spiel-Build nur mit beiden anlegen lässt (siehe [Dateispeicher](../../file-storage.md#differences-in-the-current-game-build)).

## Funktionstest [#test-it]

1. Build & Test im CCK-Builder ausführen. Die Berechtigungsanfrage mit aktivierten Optionen File Storage und Read User Files bestätigen und den steigenden Ressourcenbestand beobachten.
2. Save betätigen, die Welt verlassen und nach einer Minute erneut betreten. Der Ressourcenbestand enthält nun auch den während der Abwesenheit erzielten Zuwachs.
3. Reset betätigen, um den Spielstand zu löschen. Damit die Berechtigungsanfrage erneut erscheint, die Datei `WasmPermissions.json` der Welt wie unter [05: Notizblock mit Dateispeicher](../05-file-storage-notepad.md#where-the-note-is-saved) beschrieben löschen.

## Validator [#validator]

Zur Prüfung wird `Idle.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. In den Kontexten **Avatar** und **Prop** meldet der Validator, dass `FileStorage` und `WorldPermissions` nur in Welten verfügbar sind.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Mehrere Ressourcentypen | Ein Byte für die Anzahl der Typen speichern, gefolgt von einem Wertepaar `(tag, value)` je Typ. |
| Zusätzlicher Zuwachs durch Klicks | Mit dem [Clicker-Spiel](clicker.md) kombinieren. `OnClicked` addiert einen festen Betrag, während `Update` weiterhin den laufenden Zuwachs berechnet. |
| Upgrades als Multiplikatoren für `perSecond` | Die erworbenen Stufen als `int[]` speichern und beim Laden die Rate neu berechnen. |
| Rangliste | `resources` gelegentlich mit `Networking.SendMessage` an alle Clients senden und jeden Eintrag mit dem über `GetUsername()` ermittelten Benutzernamen des Absenders beschriften. |

## Vollständiger Quellcode [#full-source]

Der Quellcode lässt sich auch als [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs) herunterladen.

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

[Dateispeicher](../../file-storage.md) beschreibt die API zum Speichern, [Weltberechtigungen](../../world-permissions.md) den Ablauf der Berechtigungsanfrage und [BufferReader und BufferWriter](../../api/buffer-reader-writer.md) das kompakte Binärformat.
