---
title: Rollenspiel im Einzelspielermodus
description: "Einzelspieler-Rollenspiel für Welten mit Lebenspunkten, Erfahrungspunkten, Stufen, Gold, einer Aufstiegskurve und Spielständen in FileStorage."
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

Dieses Beispiel dient als Grundgerüst für ein Rollenspiel. Es enthält drei Schaltflächen für Aktionen (Attack, Heal, Rest) und vier Anzeigen für Charakterwerte (HP, Level, XP, Gold). Beim Erreichen des Schwellenwerts für Erfahrungspunkte steigt der Charakter automatisch auf. Spielstände werden mit `FileStorage` gespeichert. Der Dateispeicher ist nach Welten getrennt, die Dateiinhalte liegen jedoch jeweils auf dem lokalen Client, sodass jeder Spieler einen eigenen Spielstand hat. Der vorhandene Spielzustand lässt sich um Begegnungen mit Gegnern, ein Inventar und Quests ergänzen. Das Skript funktioniert nur in Welten, da es `FileStorage` benötigt. In einem Prop bleiben die Speicheraufrufe wirkungslos.

## Szeneneinrichtung [#scene-setup]

In der Welt wird ein Canvas mit vier TMP-Anzeigen für Charakterwerte (`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`) und einer Anzeige `statusLabel` für Rückmeldungen zu Aktionen erstellt.

Die Schaltflächen Attack, Heal und Rest werden mit `OnAttackClicked`, `OnHealClicked` und `OnRestClicked` verknüpft. Zusätzlich wird eine Schaltfläche Reset mit `OnResetClicked` verbunden. Alle vier Methoden sind `public` und mit `[ExternallyVisible]` gekennzeichnet.

Die Komponente `RpgGame` wird einem GameObject in der Welt hinzugefügt. Im Inspector werden alle Anzeigen per Drag-and-drop zugewiesen und `Save File Name` festgelegt (Standardwert `rpg-save.bin`).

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

Der Spielstand ist 25 Byte groß. Das Skript schreibt ihn mit einem `BufferWriter`, übergibt die Daten als `w.Span` an `FileStorage.WriteFile` und liest sie mit `new BufferReader(file.Bytes)` wieder ein. Damit genügt für jeden Speicher- und Ladevorgang ein Aufruf von `FileStorage`.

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

Bei jedem Stufenaufstieg erhöht sich das Maximum der Lebenspunkte um 10, die Lebenspunkte werden vollständig aufgefüllt und für den nächsten Aufstieg sind 50 zusätzliche Erfahrungspunkte erforderlich. Die Werte lassen sich an das jeweilige Spiel anpassen. Wenn ein hoher Bonus an Erfahrungspunkten in einem Aufruf mehrere Schwellenwerte überschreitet, sorgt die `while`-Schleife dafür, dass jeder Stufenaufstieg berücksichtigt wird.

## Hinweise zur Umsetzung und häufige Fehler [#tips-and-common-mistakes]

Bei diesem Beispiel wird nach jedem Betätigen einer Schaltfläche gespeichert, da der Aufwand mit 25 Byte pro Klick gering ist. Im Allgemeinen sollte nur bei relevanten Zustandsänderungen gespeichert werden. In `Update` sind Lese- und Schreibzugriffe zu vermeiden. Ein Speichervorgang pro Frame bedeutet einen Schreibzugriff auf den Datenträger pro Frame, verlängert die Framezeit und beansprucht das Zeitbudget des Skripts. Für das Speicherkontingent zählen nur die Dateigrößen, sodass wiederholtes Überschreiben derselben kleinen Datei das Kontingent nicht ausschöpft. Auch ein Aufruf von `FileStorage.GetTotalSize()` zur Kontingentprüfung vor jedem Speichervorgang ist unnötig. Würde ein Schreibzugriff das Kontingent überschreiten, schlägt er fehl und der `catch`-Block meldet den Fehler.

`StorageReady()` prüft sowohl `FileStorageApiAllowed` als auch `FileStorageReadRawFiles`. Fehlt eine der Berechtigungen, wird eine Anfrage gestellt, da im aktuellen Spiel-Build beide erforderlich sind, um die Speicherdatei anzulegen (siehe [Dateispeicher](../../file-storage.md#differences-in-the-current-game-build)).

Bei einem beschädigten oder fehlenden Spielstand oder einer abweichenden Formatversion beginnt das Spiel von vorn. Der bisherige Fortschritt geht verloren, das Spiel bleibt aber spielbar.

Für den Spielzustand eignen sich primitive Typen. `int` und `byte` lassen sich mit `BufferWriter` platzsparend speichern. Eigene serialisierbare Klassen sind nur dann sinnvoll, wenn sie die Skripterstellung wesentlich erleichtern. Die Speicherung der Lebenspunkte als Ganzzahl vermeidet die Genauigkeitsprobleme eines `float` und spart Bytes. Der Spielstand sollte einen Snapshot des aktuellen Zustands enthalten, damit die Datei nicht unbegrenzt wächst, etwa durch das Anhängen jeder Aktion. Der Verlauf lässt sich aus Ereignissen oder separaten Logs ableiten. Reflection-basierte Serializer wie `Newtonsoft.Json` scheiden aus, da Reflection deaktiviert ist, solange Enable Reflection im `CCK Wasm Project Descriptor` nicht aktiviert wird. Üblicherweise kommen `BufferWriter` und `BufferReader` zum Einsatz.

Bei Zufallswürfen ist der Namensraum in `UnityEngine.Random.Range(...)` auszuschreiben, da `using System;` auch `System.Random` verfügbar macht.

## Funktionstest [#test-it]

1. Build & Test im CCK-Builder ausführen und die Berechtigungsanfrage mit aktivierten Optionen File Storage und Read User Files bestätigen.
2. Attack bis zum nächsten Stufenaufstieg mehrmals betätigen, anschließend Heal und Rest.
3. Die Welt erneut betreten. Stufe, Erfahrungspunkte und Gold werden aus dem Spielstand wiederhergestellt.
4. Reset betätigen, um von vorn zu beginnen. Damit die Berechtigungsanfrage erneut erscheint, die Datei `WasmPermissions.json` der Welt wie unter [05: Notizblock mit Dateispeicher](../05-file-storage-notepad.md#where-the-note-is-saved) beschrieben löschen.

## Validator [#validator]

Zur Prüfung wird `RpgGame.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. In den Kontexten **Avatar** und **Prop** meldet der Validator, dass `FileStorage` und `WorldPermissions` nur in Welten verfügbar sind.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Inventar | Ein Array `int[] itemIds` oder `byte[] itemCounts` verwenden. Bei der Serialisierung wird zuerst die Länge geschrieben, gefolgt von den Bytes. |
| Gegner | Eine Verarbeitungsschleife nach dem Muster aus `TurnBasedGame`, in der die Welt als „Besitzer“ fungiert und die NPC-Logik den „Gegner“ steuert. |
| Quests | Ein Array `byte[] questFlags`, dessen entsprechende Bits beim Aufheben eines Gegenstands oder beim Besuch eines Ortes geändert werden. |
| Mehrspielermodus | Das [Mehrspieler-Rollenspiel](networked-rpg.md) zeigt, wie sich das Beispiel um einen gemeinsamen Spielzustand innerhalb einer Welt erweitern lässt. |

## Vollständiger Quellcode [#full-source]

Der Quellcode lässt sich auch als [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs) herunterladen.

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

[Dateispeicher](../../file-storage.md) dokumentiert die API zum Speichern von Spielständen und [BufferReader und BufferWriter](../../api/buffer-reader-writer.md) die kompakte binäre Darstellung der Daten. Das [Idle-Spiel](idle.md) verwendet ein ähnliches Verfahren zum Speichern und Laden, das auf der verstrichenen Zeit beruht.
