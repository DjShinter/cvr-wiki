---
title: Rollenspiel im Einzelspielermodus
description: Ein Rollenspiel für einen Spieler in einer Welt mit Lebenspunkten, Erfahrungspunkten, Stufen und Gold. Für jeden Stufenaufstieg brauchst du mehr Erfahrungspunkte. FileStorage speichert den Spielstand.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

Dieses Beispiel ist ein Grundgerüst für dein eigenes Rollenspiel. Es hat drei Aktionsbuttons („Attack“, „Heal“ und „Rest“), vier Anzeigen für Charakterwerte („HP“, „Level“, „XP“ und „Gold“) und automatische Stufenaufstiege, sobald genügend Erfahrungspunkte gesammelt sind. Der Spielstand wird mit `FileStorage` gespeichert. Der Speicher ist nach Welten getrennt, und der Dateiinhalt bleibt auf dem lokalen Client. So hat jeder Spieler seinen eigenen Spielstand. Auf den vorhandenen Charakterwerten kannst du Begegnungen mit Gegnern, ein Inventar und Quests aufbauen. Das Beispiel läuft in einer Welt, vor allem weil es `FileStorage` braucht.

## Szene einrichten

Erstelle einen Canvas in der Welt mit vier TMP-Anzeigen (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) und einer Anzeige `statusLabel`, die Rückmeldung zu Aktionen gibt.

Verbinde die drei Aktionsbuttons „Attack“, „Heal“ und „Rest“ mit `OnAttackClicked`, `OnHealClicked` und `OnRestClicked`. Verbinde den Button „Reset“ mit `OnResetClicked`. Alle vier Methoden sind als `public` und `[ExternallyVisible]` deklariert.

Füge dem Wurzelobjekt der Welt die Komponente `RpgGame` hinzu, weise alle Anzeigen zu und lege `saveFileName` fest (standardmäßig `rpg-save.bin`).

## Speicherformat

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

Ein Spielstand belegt 25 Byte. Das Skript packt die Daten mit einem `BufferWriter`, übergibt sie als `w.Span` an `FileStorage.WriteFile` und liest sie mit `new BufferReader(file.Bytes)` wieder ein. Speichern und Laden brauchen damit jeweils einen Hostaufruf an `FileStorage`.

## Stufenaufstiege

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

Bei jedem Aufstieg erhöht sich das Maximum der Lebenspunkte um 10, die Lebenspunkte werden vollständig aufgefüllt und die nächste Stufe kostet 50 Erfahrungspunkte mehr. Passe die Werte an dein Spiel an. Die `while`-Schleife sorgt dafür, dass jeder Aufstieg ausgeführt wird, wenn ein großer Bonus in einem Aufruf mehrere Schwellenwerte überschreitet.

## Tipps und häufige Fehler

Hier wird nach jedem Buttonklick gespeichert, weil die 25 Byte pro Klick kaum ins Gewicht fallen. Speichere im Allgemeinen nur bei wichtigen Zustandsänderungen. Wenn du in `Update` liest oder schreibst, läuft der Dateizugriff in jedem Frame. Das bringt hier nichts und erschöpft beim Schreiben schnell das Speicherkontingent. Du brauchst `FileStorage.GetTotalSize()` auch nicht bei jedem Speichern aufzurufen. Würde ein Schreibzugriff das Kontingent überschreiten, schlägt er fehl und der `catch`-Block meldet den Fehler.

`StorageReady()` prüft sowohl `FileStorageApiAllowed` als auch `FileStorageReadRawFiles`. Fehlt eines der beiden Flags, fordert das Skript die Berechtigung an, weil der aktuelle Spielbuild die Speicherdatei nur mit beiden Flags anlegen kann (siehe [Dateispeicher](../../file-storage.md#differences-in-the-current-game-build)).

Fehlt der Spielstand, ist er beschädigt oder hat er eine andere Version, beginnt das Spiel von vorn. Der bisherige Fortschritt geht verloren, aber das Spiel bleibt spielbar.

Speichere den Zustand mit primitiven Typen. `int` und `byte` lassen sich mit `BufferWriter` platzsparend packen. Eigene serialisierbare Klassen lohnen sich hier nur, wenn sie dir die Arbeit erleichtern. Speichere Lebenspunkte als Ganzzahl. So vermeidest du Rundungsfehler, die bei einem `float` auftreten können, und kannst mit einem kleineren Ganzzahltyp Platz sparen. Speichere einen Snapshot des aktuellen Zustands. Formate, die etwa jede Aktion anhängen, wachsen sonst unbegrenzt. Wenn du einen Verlauf brauchst, leite ihn aus Ereignissen oder separaten Logs ab. Serializer wie `Newtonsoft.Json` setzen Reflection voraus, die im Modul standardmäßig deaktiviert ist. Verwende dafür üblicherweise `BufferWriter` und `BufferReader`.

Schreibe für Zufallswürfe den Namensraum in `UnityEngine.Random.Range(...)` aus, weil `using System;` auch `System.Random` verfügbar macht.

## Validator

Füge `RpgGame.cs` in den [Validator](../../validator.mdx) ein und wähle den Kontext **World**. In **Avatar** oder **Prop** meldet der Validator, dass `FileStorage` und `WorldPermissions` Welten vorbehalten sind.

## Erweiterungen

| Erweiterung | Umsetzung |
| --- | --- |
| Inventar | Verwende ein Array wie `int[] itemIds` oder `byte[] itemCounts`. Serialisiere zuerst die Länge und dann die Bytes. |
| Gegner | Übernimm den Ablauf aus `TurnBasedGame`. Die Welt übernimmt die Rolle des Besitzers und die NPC-Logik steuert den Gegner. |
| Quests | Lege ein Array `byte[] questFlags` an. Wenn der Spieler einen Gegenstand aufhebt oder einen Ort besucht, änderst du die entsprechenden Bits. |
| Mehrspieler | Das [Mehrspieler-Rollenspiel](networked-rpg.md) zeigt, wie du das Beispiel zu einem Rollenspiel mit gemeinsamem Zustand ausbaust. |

## Vollständiger Quellcode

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

## Siehe auch

Unter [Dateispeicher](../../file-storage.md) findest du die API zum Speichern. [BufferReader und BufferWriter](../../api/buffer-reader-writer.md) erklärt, wie du Daten als Bytes packst. Das [Idle-Spiel](idle.md) verwendet einen ähnlichen Ansatz zum Speichern und Laden, bei dem die verstrichene Zeit eine Rolle spielt.
