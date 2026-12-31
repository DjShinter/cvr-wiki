---
title: Clicker-Spiel
description: Ein Clicker-Spiel für einen einzelnen Spieler in Welten, bei dem beim Erreichen von Schwellenwerten Objekte in der Szene freigeschaltet werden.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Dieses Clicker-Spiel ist für einen einzelnen Spieler in einer Welt ausgelegt. Eine Schaltfläche erhöht den Zählerstand. Sobald er einen festgelegten Schwellenwert überschreitet, wird das zugehörige `GameObject` sichtbar, etwa ein Podest, eine Dekoration oder eine Tür. Der gesamte Zustand bleibt lokal und wird nicht über das Netzwerk synchronisiert, sodass jeder Spieler einen eigenen Zählerstand hat. Die Freischaltstufen werden im Inspector eingerichtet, der Skriptzustand wird in Feldern gespeichert und das HUD wird nur bei Zustandsänderungen aktualisiert. Da das Skript keine ausschließlich in Welten verfügbaren Funktionen verwendet, läuft es auch auf einem Prop.

## Aufbau der Szene [#scene-setup]

1. Ein Canvas im Weltkoordinatensystem mit den beiden Schaltflächen Click und Reset sowie zwei Textanzeigen vom Typ `TextMeshProUGUI` für den Zählerstand und den Hinweistext erstellen.
2. Die Komponente `Clicker` einem GameObject in der Welt hinzufügen und die Textanzeigen per Drag-and-drop in `Count Label` und `Hint Label` eintragen.
3. Unter On Click () der Schaltfläche Click die Methode `OnClicked` zuweisen und bei Reset die Methode `OnResetClicked`.
4. Das Array `Tiers` befüllen. Jede Freischaltstufe enthält einen Schwellenwert `Threshold`, das anzuzeigende GameObject `Unlock` und ein Feld `Label` für den Hinweistext.
5. Die GameObjects der Freischaltstufen deaktivieren. Das Skript aktiviert sie, sobald der Zählerstand die jeweiligen Schwellenwerte überschreitet.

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

Das Skript lässt sich auch unter [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs) herunterladen.

`Tier` ist ein mit `[Serializable]` gekennzeichneter Struct. Das CCK generiert den Code zum Speichern seiner Inspector-Werte, daher müssen solche verschachtelten Typen wie das Behaviour selbst als `partial` deklariert sein. Ohne `partial` lässt sich das Skript zwar kompilieren, der Code zum Speichern des Structs wird jedoch nicht generiert. Sobald `Tiers` einen Eintrag enthält, bricht der CCK-Build beim Speichern der Inspector-Werte mit einer `InvalidCastException` ab.

## Hinweise und häufige Fehler [#tips-and-common-mistakes]

`count` beginnt bei jedem Laden mit `0`. Soll der Startwert im Inspector festgelegt werden, lautet die Deklaration `[SerializeField] private int count;`, da Unity ein privates Feld mit `[WasmSerialized]` nicht anzeigt. Die Freischaltstufen werden im Inspector eingerichtet, wodurch sich die Objekte per Drag-and-drop zuweisen lassen und keine Einträge zur Laufzeit aus dem Code erzeugt werden müssen.

Änderungen an der Szene sind nur beim Wechsel der Freischaltstufe erforderlich. Das Durchlaufen des Arrays pro Klick verursacht wenig Aufwand. Die Aufrufe von `SetActive` werden nur ausgeführt, wenn sich `newUnlocked` von `unlockedIndex` unterscheidet. Dadurch erfolgt ein Aufruf von `SetActive(...)` pro Stufenwechsel statt bei jedem Klick. Auch ein `StringBuilder` pro Klick ist unnötig. Eine String-Interpolation pro Ereignis bleibt selbst bei Tausenden Klicks pro Sekunde im Zeitbudget.

Soll der Fortschritt dauerhaft gespeichert werden, empfiehlt es sich, `count` nur beim Zurücksetzen, beim Freischalten oder nach einer kurzen Klickpause in `FileStorage` zu speichern, wie im [Idle-Spiel](idle.md). Eine Synchronisierung des Zählerstands über das Netzwerk ist nur bei einem Mehrspielermodus sinnvoll. In Clicker-Spielen ist der Fortschritt gewöhnlich individuell, und ein gemeinsamer Zählerstand bringt Fragen zur Zuständigkeit mit sich.

## Funktionstest [#test-it]

Im CCK-Builder Build & Test auswählen. Durch wiederholtes Klicken wird der erste Schwellenwert überschritten. Daraufhin muss das Objekt der ersten Freischaltstufe erscheinen und der Hinweistext zur nächsten Stufe wechseln. Mit Reset werden alle Objekte wieder ausgeblendet. Da keine Daten gespeichert werden, beginnt der Zähler bei jedem Laden bei null.

## Validator [#validator]

`Clicker.cs` lässt sich im [Validator](../../validator.mdx) im Kontext **World** prüfen. Da das Skript keine ausschließlich in Welten verfügbaren Funktionen nutzt, lässt es sich auch auf einem Prop ausführen.

## Erweiterungen [#extending-it]

Ein Auto-Clicker, der den Zähler mit der Zeit erhöht, führt zum [Idle-Spiel](idle.md). Sind mit einer Verbesserung Kosten verbunden, lässt sich beim Freischalten der entsprechende Betrag von `count` abziehen und beim Zurücksetzen erstatten. Für akustische Rückmeldungen wird einem untergeordneten GameObject eine `AudioSource` hinzugefügt und in `OnClicked` ein Audioclip abgespielt (`AudioSource.Play()` ist verfügbar).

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
