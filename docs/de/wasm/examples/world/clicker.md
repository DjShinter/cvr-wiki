---
title: Clicker-Spiel
description: Ein Clicker-Spiel für einen Spieler in einer Welt. Beim Erreichen bestimmter Zählerstände werden Objekte in der Szene freigeschaltet.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Ein Button erhöht einen Zähler. Sobald der Zähler einen festgelegten Schwellenwert erreicht, wird das zugehörige `GameObject` sichtbar, etwa ein Podest, eine Dekoration oder eine Tür. Jeder Spieler hat seinen eigenen lokalen Zählerstand, der nicht übers Netzwerk synchronisiert wird. Die Freischaltstufen legst du im Inspector fest. Der Zustand liegt in `[WasmSerialized]`-Feldern. Das HUD aktualisiert sich nur bei Änderungen.

## Szene einrichten

Erstelle einen Canvas in der Welt mit zwei Buttons, „Klicken“ (`onClick` → `OnClicked`) und „Zurücksetzen“ (`onClick` → `OnResetClicked`). Dazu kommen zwei `TextMeshProUGUI`-Anzeigen namens `countLabel` und `hintLabel`.

Füge dem Wurzelobjekt der Welt die Komponente `Clicker` hinzu, weise die beiden TMP-Anzeigen zu und fülle im Inspector das Array `tiers[]`. Jede Stufe enthält ein `GameObject`, das ein- oder ausgeschaltet werden kann, einen Schwellenwert und einen Anzeigetext. Deaktiviere die GameObjects der Freischaltstufen zu Beginn. Das Skript aktiviert sie, sobald der Zähler den jeweiligen Schwellenwert erreicht.

## Code

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Quelldatei `examples/world/Clicker.cs`.

`Tier` ist ein `[Serializable]`-Struct mit einem `GameObject` und einem `string`. Der Quellcodegenerator des CCK erzeugt dafür den Serialisierungscode. Deklariere solche verschachtelten Typen als `partial`, damit der generierte Teil dieselbe Typdefinition ergänzen kann.

## Tipps und häufige Fehler

Lass `count` mit `[WasmSerialized]` markiert, damit ein im Inspector eingestellter Startwert zur Laufzeit ankommt. Lege die Freischaltstufen im Inspector an. So kannst du die Objekte direkt hineinziehen und brauchst die Einträge nicht zur Laufzeit per Code zu erstellen.

Ändere die Szene nur, wenn sich die Freischaltstufe ändert. Das Durchlaufen des Arrays bei jedem Klick kostet im Gast wenig. Die Aufrufe von `SetActive` laufen nur, wenn sich `newUnlocked` von `unlockedIndex` unterscheidet. So gibt es einen Aufruf von `SetActive(...)` pro Stufenwechsel. Auch einen `StringBuilder` pro Klick brauchst du nicht. Eine String-Interpolation pro Ereignis reicht selbst bei Tausenden Klicks pro Sekunde aus.

Wenn du den Fortschritt dauerhaft speichern willst, schreibe `count` beim Zurücksetzen, beim Freischalten oder nach einer kurzen Klickpause in `FileStorage`. Im [Idle-Spiel](idle.md) findest du ein Beispiel für das Speichern. Synchronisiere den Zählerstand nur, wenn du einen Mehrspielermodus hast. In Clicker-Spielen sammelt normalerweise jeder Spieler seinen eigenen Fortschritt. Über das Netzwerk kommt die Frage hinzu, wer den Zählerstand ändern darf.

## Validator

Füge `Clicker.cs` in den [Validator](../../validator.mdx) ein und wähle den Kontext **World**. Das Skript braucht keine Bindungen, die Welten vorbehalten sind. Es würde auch auf einem Prop laufen.

## Erweiterungen

Mit einem Auto-Clicker, der den Zähler mit der Zeit erhöht, kommst du zum [Idle-Spiel](idle.md). Soll eine Verbesserung etwas kosten, ziehe beim Freischalten den Preis von `count` ab und erstatte ihn beim Zurücksetzen. Für akustische Rückmeldung fügst du ein Kindobjekt mit `AudioSource` hinzu und spielst in `OnClicked` einen Audioclip ab (`AudioSource.Play()` hat eine Bindung).

## Vollständiger Quellcode

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
