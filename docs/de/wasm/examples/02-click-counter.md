---
title: "02: Klickzähler"
description: Über einen umgeleiteten persistenten UnityEvent-Aufruf erhöht eine Schaltfläche den in TextMeshPro angezeigten Zählerstand.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Dieses Beispiel zeigt, wie eine Schaltfläche ein WASM-Skript aufruft. Für `UnityEngine.UI.Button.onClick` ist ein persistenter Aufruf hinterlegt, dessen Ziel eine mit `public` deklarierte und mit `[ExternallyVisible]` gekennzeichnete Methode des Behaviours `ClickCounter` ist. Der CCK-Build leitet den Aufruf so um, dass ein Klick den WASM-Gast über `TriggerScriptEvent("OnClicked")` erreicht. Der Zählerstand erscheint in einer Textanzeige vom Typ `TextMeshProUGUI`.

## Einrichtung der Szene im Weltkontext [#scene-setup-world-context]

Die Oberfläche besteht aus einem `Canvas` im Weltkoordinatensystem mit zwei untergeordneten GameObjects, einem `Button` (`UnityEngine.UI.Button`) und einem `TextMeshProUGUI` für die Textanzeige. Bei Bedarf lässt sich ein zweiter `Button` zum Zurücksetzen ergänzen.

Für den Zähler wird ein GameObject mit der Komponente `ClickCounter` angelegt. Die Textanzeige wird per Drag-and-drop dem Feld `Display` zugewiesen. In der Liste **OnClick ()** der Schaltfläche wird die Komponente `ClickCounter` als Ziel eingetragen und `OnClicked` als Methode ausgewählt. In der entsprechenden Liste der Schaltfläche zum Zurücksetzen wird `OnResetClicked` ausgewählt. Am Wurzelobjekt der Welt wird ein `CCKWasmProjectDescriptor` hinzugefügt.

Das Skript hält keine Referenz auf die Schaltfläche. Da `UnityEngine.UI.Button` nicht zum gebundenen Teil der Unity-API gehört, wird die Verbindung ausschließlich über persistente Aufrufe hergestellt.

## Code [#code]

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

Das vollständige Beispiel steht in `examples/02_ClickCounter.cs`.

## Umleitung beim Build und Aufruf zur Laufzeit [#what-happens-at-build-time]

Für jeden `PersistentCall` in `Button.onClick`, dessen Ziel ein `WasmBehaviour` ist, ändert der Build-Prozessor `m_Target`, sodass es auf das als Ersatz hinzugefügte `WasmRuntimeBehaviour` am selben GameObject verweist. Bei Callbacks ohne Rückgabewert setzt er `m_MethodName` auf `TriggerScriptEvent`, wie im Beispiel mit `OnClicked`. Der ursprüngliche Methodenname `"OnClicked"` wird in `m_StringArgument` gespeichert.

Ein Klick löst zur Laufzeit `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` aus, wodurch der Methodenname an den Gastexport `scripting_call_trigger_script_event` gelangt. Der generierte Dispatcher sucht daraufhin `OnClicked` im betreffenden Behaviour und ruft die Methode auf. Da der Dispatcher nur Methoden mit `[ExternallyVisible]` bereitstellt, muss jede Methode, die als Ziel eines UnityEvents dient, dieses Attribut tragen.

Unter [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) ist der gesamte Ablauf beschrieben, einschließlich der Variante mit zwei Aufrufen für typisierte Argumente.

## Beispiele für typisierte Argumente [#typed-argument-examples]

| Methode | Umleitung |
| --- | --- |
| `AddAmount(int)` | Wird im Inspector ein festes Argument vom Typ int hinterlegt, fügt der Build-Prozessor die beiden Aufrufe `set__InternalEventIntArg(42)` und `TriggerScriptEventInt("AddAmount")` ein. |
| `SetLabel(string)` | Die Umleitung erfolgt entsprechend über `set__InternalEventStringArg` und `TriggerScriptEventString`. |

Wenn eine Methode Argumente erwartet, lässt sie sich nur bei genau einem Argument umleiten. Die Regeln stehen unter [Ereignisse](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Berechtigungsmodell [#permission-model]

Wenn Unity auf eine Eingabe mit `Button.onClick` reagiert, führt der persistente Aufruf über `WasmRuntimeBehaviour` und den Gastexport zur Skriptmethode. Schreibzugriffe auf `TextMeshProUGUI.text` sind nur zulässig, wenn die Anzeige zum selben Inhalt gehört wie das Skript (Geltungsbereich `Self`). Eine Anzeige in derselben Welt erfüllt diese Bedingung.

## Varianten des Beispiels [#things-to-try]

Ein zweites `TextMeshProUGUI` kann die seit dem letzten Klick verstrichene Zeit anzeigen. Dazu wird die Differenz zwischen `Time.time` und dem Zeitpunkt des letzten Klicks in `Update` berechnet. Auch ein Schieberegler lässt sich anbinden, indem `onValueChanged(float)` mit einer als `public` deklarierten und mit `[ExternallyVisible]` gekennzeichneten Methode `void SetStep(float)` verknüpft wird. Die Umleitung unterstützt ein einzelnes Float-Argument. Soll der Zählerstand über mehrere Sitzungen erhalten bleiben, lässt sich das Beispiel mit [05: Notizblock mit Dateispeicher](05-file-storage-notepad.md) kombinieren.

Die zulässigen Argumenttypen für Skriptmethoden sind unter [Ereignisse](../events.md) aufgeführt.
