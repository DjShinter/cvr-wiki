---
title: Rollenspiel im Einzelspielermodus
description: Einzelspieler-Rollenspiel für Welten mit Lebenspunkten, Erfahrungspunkten, Stufen und Gold. Mit jeder Stufe sind mehr Erfahrungspunkte für den nächsten Aufstieg nötig. Spielstände werden in FileStorage gespeichert.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Das Beispiel liefert ein Grundgerüst für ein Rollenspiel mit drei Schaltflächen für Aktionen („Attack“, „Heal“ und „Rest“) und vier Anzeigen für Charakterwerte („HP“, „Level“, „XP“ und „Gold“). Sobald die Erfahrungspunkte den Schwellenwert erreichen, steigt der Charakter automatisch auf. Der Spielstand wird mit `FileStorage` gespeichert. Der Speicher ist nach Welten getrennt, wobei die Dateiinhalte jeweils auf dem lokalen Client liegen und jeder Spieler dadurch einen eigenen Spielstand hat. Der bereits erfasste Spielzustand lässt sich um Begegnungen mit Gegnern, ein Inventar und Quests erweitern. Das Beispiel läuft vor allem deshalb in einer Welt, weil es `FileStorage` benötigt.

## Szeneneinrichtung [#scene-setup]

Die Welt benötigt ein Canvas mit vier TMP-Anzeigen für die Charakterwerte (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) sowie eine zusätzliche Anzeige `statusLabel` für Rückmeldungen zu Aktionen.

Die drei Schaltflächen „Attack“, „Heal“ und „Rest“ werden mit `OnAttackClicked`, `OnHealClicked` und `OnRestClicked` verknüpft. Der Schaltfläche „Reset“ wird `OnResetClicked` zugewiesen. Die vier Zielmethoden sind jeweils `public` und tragen das Attribut `[ExternallyVisible]`.

Die Komponente `RpgGame` wird am Wurzelobjekt der Welt hinzugefügt. Dort werden sämtliche Anzeigen zugewiesen und der Dateiname unter `saveFileName` festgelegt. Der Standardwert lautet `rpg-save.bin`.

## Format des Spielstands [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Der Spielstand umfasst 25 Byte. Zum Speichern schreibt das Skript die Daten in einen `BufferWriter` und übergibt sie als `w.Span` an `FileStorage.WriteFile`. Beim Laden werden die Daten mit `new BufferReader(file.Bytes)` eingelesen. Damit ist beim Speichern und beim Laden jeweils ein Hostaufruf an `FileStorage` erforderlich.

## Erfahrungspunkte und Stufenaufstiege [#level-up-curve]

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

Bei jedem Stufenaufstieg erhöht sich das Maximum der Lebenspunkte um 10 und die Lebenspunkte werden vollständig aufgefüllt. Der Schwellenwert für den nächsten Aufstieg steigt dabei um 50 Erfahrungspunkte. Die Werte lassen sich an das jeweilige Spiel anpassen. Reicht ein hoher Bonus an Erfahrungspunkten bei einem Aufruf für mehrere Stufen, verarbeitet die `while`-Schleife jeden einzelnen Aufstieg.

## Hinweise zur Umsetzung und häufige Fehler [#tips-and-common-mistakes]

In diesem Beispiel löst jede Betätigung einer Schaltfläche einen Speichervorgang aus, da 25 Byte pro Klick kaum ins Gewicht fallen. Im Allgemeinen genügt es, bei relevanten Zustandsänderungen zu speichern. In `Update` sind Lese- und Schreibzugriffe zu vermeiden, weil Dateizugriffe in jedem Frame keinen Nutzen bringen und Schreibzugriffe das Speicherkontingent schnell erschöpfen. Eine Prüfung mit `FileStorage.GetTotalSize()` vor jedem Speichervorgang ist entbehrlich, da ein Schreibzugriff beim Überschreiten des Kontingents fehlschlägt und der `catch`-Block den Fehler meldet.

`StorageReady()` prüft die Berechtigungen `FileStorageApiAllowed` und `FileStorageReadRawFiles`. Sobald eine davon fehlt, stellt das Skript eine Berechtigungsanfrage, da sich die Speicherdatei im aktuellen Spiel-Build nur mit beiden Berechtigungen anlegen lässt (siehe [Dateispeicher](../../file-storage.md#differences-in-the-current-game-build)).

Fehlt der Spielstand, ist er beschädigt oder hat er eine andere Formatversion, beginnt das Spiel von vorn. Damit bleibt es spielbar, auch wenn der bisherige Fortschritt verloren geht.

Primitive Typen wie `int` und `byte` lassen sich mit `BufferWriter` platzsparend serialisieren. Eigene serialisierbare Klassen sind nur sinnvoll, wenn sie die Arbeit am Skript wesentlich erleichtern. Werden Lebenspunkte als Ganzzahl gespeichert, lassen sich die bei einem `float` möglichen Ungenauigkeiten vermeiden und Bytes einsparen. Als Spielstand dient ein Snapshot des aktuellen Zustands, damit die Datei nicht unbegrenzt wächst, wie es etwa beim Anhängen jeder einzelnen Aktion der Fall wäre. Ein Verlauf lässt sich aus Ereignissen oder separaten Logs ableiten. Da Reflection im Modul standardmäßig deaktiviert ist, scheiden darauf angewiesene Serializer wie `Newtonsoft.Json` aus. Für die Serialisierung und das Einlesen kommen üblicherweise `BufferWriter` und `BufferReader` zum Einsatz.

Für Zufallswürfe wird der Namensraum in `UnityEngine.Random.Range(...)` ausgeschrieben, da durch `using System;` auch `System.Random` verfügbar ist.

## Validator [#validator]

Zur Prüfung wird `RpgGame.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. In den Kontexten **Avatar** und **Prop** meldet der Validator, dass `FileStorage` und `WorldPermissions` nur in Welten verfügbar sind.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Inventar | Die Inventardaten liegen in einem Array wie `int[] itemIds` oder `byte[] itemCounts`. Beim Serialisieren wird zuerst die Länge geschrieben, danach folgen die Bytes. |
| Gegner | Die Zugverarbeitung folgt dem Muster aus `TurnBasedGame`, wobei die Welt als Besitzer fungiert und die NPC-Logik den Gegner steuert. |
| Quests | Im Array `byte[] questFlags` ändern sich die entsprechenden Bits, sobald ein Spieler einen Gegenstand aufhebt oder einen Ort besucht. |
| Mehrspielermodus | Das [Mehrspieler-Rollenspiel](networked-rpg.md) zeigt, wie sich das Beispiel zu einem Rollenspiel mit gemeinsamem Zustand innerhalb einer Welt erweitern lässt. |

## Vollständiger Quellcode [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## Verwandte Themen [#related]

Die Seite [Dateispeicher](../../file-storage.md) dokumentiert die API zum Speichern von Spielständen. [BufferReader und BufferWriter](../../api/buffer-reader-writer.md) erläutert die kompakte binäre Darstellung der Daten. Das [Idle-Spiel](idle.md) verwendet ein ähnliches Verfahren zum Speichern und Laden, das auf der verstrichenen Zeit beruht.
