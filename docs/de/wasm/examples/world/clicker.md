---
title: Clicker-Spiel
description: Ein Clicker-Spiel für Welten, in dem ein einzelner Spieler durch Klicks den Zählerstand erhöht und bei festgelegten Schwellenwerten Objekte in der Szene freischaltet.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Bei jedem Klick auf die Schaltfläche steigt der Zählerstand. Sobald er einen festgelegten Schwellenwert erreicht, wird das zugehörige `GameObject` sichtbar, etwa ein Podest, eine Dekoration oder eine Tür. Da der Zustand lokal bleibt und nicht über das Netzwerk synchronisiert wird, hat jeder Spieler seinen eigenen Zählerstand. Die Freischaltstufen werden im Inspector konfiguriert und der Zustand in `[WasmSerialized]`-Feldern gehalten. Das HUD wird nur bei Zustandsänderungen aktualisiert.

## Aufbau der Szene [#scene-setup]

Für die Oberfläche wird ein Canvas in der Welt eingerichtet. Er enthält die Schaltflächen „Klicken“ (`onClick` → `OnClicked`) und „Zurücksetzen“ (`onClick` → `OnResetClicked`) sowie zwei Textanzeigen vom Typ `TextMeshProUGUI` mit den Namen `countLabel` und `hintLabel`.

Am Wurzelobjekt der Welt wird die Komponente `Clicker` hinzugefügt. Im Inspector werden ihr die beiden TMP-Textanzeigen zugewiesen und die Freischaltstufen im Array `tiers[]` eingetragen. Jede Stufe verweist auf das `GameObject`, das die Stufe ein- oder ausschaltet, und enthält einen Schwellenwert sowie eine lesbare Bezeichnung. Die GameObjects der Freischaltstufen bleiben zunächst deaktiviert. Das Skript aktiviert sie, sobald der Zählerstand den jeweiligen Schwellenwert erreicht.

## Code [#code]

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

Der Auszug stammt aus `examples/world/Clicker.cs`.

`Tier` ist ein mit `[Serializable]` gekennzeichneter Struct, der ein `GameObject` und einen `string` enthält. Der Quellcodegenerator des CCK erzeugt dafür den Serialisierungscode. Solche verschachtelten Typen müssen als `partial` deklariert sein, damit der generierte Code ihre Definition ergänzen kann.

## Hinweise und häufige Fehler [#tips-and-common-mistakes]

Das Feld `count` behält das Attribut `[WasmSerialized]`, damit der im Inspector eingestellte Startwert zur Laufzeit übernommen wird. Die Freischaltstufen werden bereits im Inspector eingerichtet. Der Vorteil der Tabelle liegt darin, dass sich die Objekte per Drag-and-drop zuweisen lassen und die Einträge nicht erst zur Laufzeit im Code erstellt werden müssen.

Änderungen an der Szene sind nur bei einem Wechsel der Freischaltstufe nötig. Das Array bei jedem Klick zu durchlaufen verursacht im Gast wenig Aufwand. `SetActive` wird erst aufgerufen, wenn sich `newUnlocked` von `unlockedIndex` unterscheidet, sodass `SetActive(...)` pro Stufenwechsel einmal ausgeführt wird. Auch ein `StringBuilder` pro Klick ist überflüssig, da eine String-Interpolation pro Ereignis selbst bei Tausenden Klicks pro Sekunde ins Budget passt.

Soll der Fortschritt dauerhaft erhalten bleiben, wird `count` in `FileStorage` nur beim Zurücksetzen, beim Freischalten oder nach einer kurzen Klickpause gespeichert. Das [Idle-Spiel](idle.md) zeigt, wie sich das umsetzen lässt. Eine Synchronisierung des Zählerstands über das Netzwerk ist nur im Mehrspielermodus sinnvoll, weil der Fortschritt in Clicker-Spielen gewöhnlich individuell ist und für einen gemeinsamen Zählerstand die Zuständigkeit geklärt werden muss.

## Validator [#validator]

`Clicker.cs` lässt sich im [Validator](../../validator.mdx) im Kontext **World** prüfen. Da das Skript keine Bindungen nutzt, die nur in Welten verfügbar sind, ließe es sich auch auf einem Prop ausführen.

## Erweiterungen [#extending-it]

Ein Auto-Clicker, der den Zähler mit der Zeit erhöht, bildet den Übergang zum [Idle-Spiel](idle.md). Kostet eine Verbesserung Ressourcen, lässt sich der Betrag beim Freischalten von `count` abziehen und beim Zurücksetzen erstatten. Für akustische Rückmeldungen erhält ein untergeordnetes GameObject eine Audio Source (Typ `AudioSource`), über die das Skript in `OnClicked` einen Audioclip abspielt. Für `AudioSource.Play()` gibt es eine Bindung.

## Vollständiger Quellcode [#full-source]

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
