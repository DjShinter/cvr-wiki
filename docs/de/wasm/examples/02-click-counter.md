---
title: "02: Klickzähler"
description: "Eine Schaltfläche erhöht einen Zähler, dessen Stand in TextMeshPro angezeigt wird. Die Verknüpfung mit dem Skript erfolgt in der Liste On Click der Schaltfläche."
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

Dieses Beispiel erstellt eine Schaltfläche im Weltkoordinatensystem, die Klicks zählt und die Gesamtzahl in einer TextMeshPro-Anzeige ausgibt. Es zeigt, wie eine Schaltfläche oder ein anderes UnityEvent eine Skriptmethode aufruft. Dazu wird die Methode in der Liste On Click der Schaltfläche ausgewählt. Sie muss `public` sein und das Attribut `[ExternallyVisible]` tragen. Das Beispiel ist für eine Welt vorgesehen und funktioniert auch in einem Prop.

## Einrichtung der Szene [#scene-setup]

1. In der Welt ein `Canvas` mit dem Rendermodus World Space erstellen.
2. Einen `Button` (`UnityEngine.UI.Button`) und ein `TextMeshProUGUI` als Textanzeige unterhalb des Canvas hinzufügen. Optional einen zweiten `Button` zum Zurücksetzen anlegen.
3. Ein GameObject erstellen, die Komponente `ClickCounter` hinzufügen und die Textanzeige per Drag-and-drop dem Feld `Display` zuweisen.
4. In der Liste On Click () der Schaltfläche einen Eintrag hinzufügen, das GameObject mit `ClickCounter` hineinziehen und `ClickCounter > OnClicked` auswählen. Für die Schaltfläche zum Zurücksetzen entsprechend `OnResetClicked` auswählen.

Das Skript benötigt keine Referenz auf die Schaltfläche. Da `UnityEngine.UI.Button` in Skripten nicht verfügbar ist, lassen sich Listener nicht per Code hinzufügen. Die Verknüpfung erfolgt im Inspector.

## Code [#code]

Das Skript läuft in einer Welt oder einem Prop.

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Das Skript steht auch unter [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs) zum Download bereit.

## Aufruf der Skriptmethode beim Klick [#how-the-click-reaches-your-method]

Beim Build passt das CCK jeden UnityEvent-Eintrag an, der auf ein Skript verweist, damit das Spiel dessen Methode anhand ihres Namens aufrufen kann. In der Unity-Konsole erscheint für jeden verarbeiteten Eintrag eine Zeile mit `[RewireUnityEvents]`. Im Spiel löst ein Klick dann wie jedes andere Ereignis den Aufruf der Skriptmethode aus.

Damit das funktioniert, müssen zwei Bedingungen erfüllt sein. Die Methode muss `public` sein, damit Unity sie in der Auswahlliste anzeigt. Außerdem muss sie `[ExternallyVisible]` tragen. Das CCK stellt nur Methoden mit diesem Attribut für Ereignisaufrufe bereit. Fehlt das Attribut an der im Eintrag ausgewählten Methode, bleibt ein Klick wirkungslos.

| Methode | Verknüpfung |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Ohne Argument. Auswahl der Methode in der Liste On Click (). |
| `AddAmount(int)` | Auswahl der Methode und Eingabe einer Zahl im Eintrag (statisches Argument), zum Beispiel `5`. |
| `SetLabel(string)` | Entsprechend mit einer statischen Zeichenkette als Argument. |

Eine Methode kann kein Argument oder ein einzelnes Argument vom Typ `int`, `float`, `string`, `bool` oder `UnityEngine.Object` erwarten. Neben einem statisch im Eintrag hinterlegten Wert kann das Argument auch vom Ereignis selbst stammen, etwa der `float`-Wert von On Value Changed eines `Slider` oder der `string`-Wert eines Eingabefelds. Unter [Ereignisse](../events.md#calling-your-methods-from-unity-events) stehen die vollständigen Regeln.

## Unterstützte Inhaltstypen [#where-it-works]

In einer Welt gehört die Textanzeige zur Szene der Welt, sodass das Skript ihren Text ändern darf. In einem Prop gilt dasselbe, sofern die Anzeige zum Prop gehört. Ein Schreibzugriff auf `text` einer Anzeige in fremdem Inhalt löst eine Ausnahme aus, deren Meldung darauf hinweist, dass das Ziel nicht zum eigenen Inhalt gehört. Bei einem Avatar löst der Schreibzugriff auf die Textanzeige im aktuellen Spiel-Build eine Ausnahme aus ([Beispiele im Avatarkontext](avatar/index.md)).

Der Zählerstand gilt pro Client. Jeder Spieler hat seinen eigenen Zählerstand, und die Klicks sind für andere Spieler nicht sichtbar. Das Beispiel [06: Vernetzter Klickzähler](06-networked-counter.md) zeigt einen gemeinsamen Zähler.

## Test des Skripts [#test-it]

Zum Testen dient Build & Test im Builder des CCK. Im Spiel lässt sich die Schaltfläche mit dem Laser oder der Maus anklicken, um den Zählerstand zu erhöhen, und über die zweite Schaltfläche zurücksetzen. Bleibt ein Klick wirkungslos, ist zu prüfen, ob der Eintrag unter On Click () noch auf `ClickCounter` verweist und die Methode `[ExternallyVisible]` trägt. Anschließend lässt sich das Spiellog ([Spiellogs](/logs/)) auf Ausnahmen prüfen.

## Varianten des Beispiels [#things-to-try]

Ein zusätzliches `TextMeshProUGUI` kann die Zeit seit dem letzten Klick anzeigen, die anhand von `Time.time` in `Update` berechnet wird. Als weitere Variante lässt sich On Value Changed (Single) eines `Slider` mit einer neuen, als `public` deklarierten und mit `[ExternallyVisible]` gekennzeichneten Methode `void SetStep(float)` verknüpfen. Wird der dynamische Eintrag ausgewählt, erhält die Methode den aktuellen Wert des Schiebereglers. Soll der Zählerstand zwischen Sitzungen erhalten bleiben, lässt sich das Beispiel mit [05: Notizblock mit Dateispeicher](05-file-storage-notepad.md) kombinieren.

Unter [Skriptaufrufe über Unity-Ereignisse](../unity-events-rewiring.md) ist der Build-Schritt genauer beschrieben.
