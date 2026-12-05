---
title: "02: Klickzähler"
description: Ein UI-Button erhöht einen Zähler in einer TextMeshPro-Anzeige. Die Verbindung entsteht durch die Umleitung persistenter UnityEvent-Aufrufe.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Dieses Beispiel zeigt, wie ein UI-Button ein WASM-Skript aufruft. Der persistente Aufruf `UnityEngine.UI.Button.onClick` verweist auf eine mit `public` und `[ExternallyVisible]` deklarierte Methode im Behaviour `ClickCounter`. Beim CCK-Build wird der Aufruf so umgeleitet, dass der Klick als `TriggerScriptEvent("OnClicked")` beim WASM-Gast ankommt. Der Zählerstand erscheint in einer `TextMeshProUGUI`-Anzeige.

## Szene einrichten (Weltkontext)

Erstelle einen `Canvas` im Weltkoordinatensystem mit zwei Kindobjekten, einem `Button` (`UnityEngine.UI.Button`) und einem `TextMeshProUGUI` für die Anzeige. Ein zweiter `Button` zum Zurücksetzen ist optional.

Füge einem GameObject die Komponente `ClickCounter` hinzu und ziehe die Textanzeige in das Feld `Display`. Wähle in der Liste **OnClick ()** des Buttons die Komponente `ClickCounter` als Ziel und dann `OnClicked` als Methode. Wähle in der Liste des Buttons zum Zurücksetzen `OnResetClicked`. Füge dem Wurzelobjekt der Welt einen `CCKWasmProjectDescriptor` hinzu.

Das Skript selbst braucht keine Referenz auf den Button. Für `UnityEngine.UI.Button` gibt es keine Unity-Bindung. Die Verbindung läuft vollständig über persistente Aufrufe.

## Code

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

Quelldatei `examples/02_ClickCounter.cs`.

## Was beim Build passiert

Bei jedem `PersistentCall` in `Button.onClick`, der auf ein `WasmBehaviour` zeigt, verweist `m_Target` anschließend auf das ersetzende `WasmRuntimeBehaviour` am selben GameObject. Der Build-Prozessor setzt `m_MethodName` auf `TriggerScriptEvent`, wenn der Rückruf keinen Rückgabewert hat, wie bei `OnClicked`. Den ursprünglichen Methodennamen `"OnClicked"` speichert er in `m_StringArgument`.

Zur Laufzeit ruft der Klick `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` auf. Der Methodenname gelangt an den Gastexport `scripting_call_trigger_script_event`. Der generierte Dispatcher sucht `OnClicked` in diesem Behaviour und ruft die Methode auf. Der Dispatcher stellt nur Methoden mit `[ExternallyVisible]` bereit. Setze das Attribut deshalb auf jede Methode, die ein UnityEvent aufrufen soll.

Unter [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) findest du den gesamten Ablauf, einschließlich der Variante mit zwei Aufrufen für typisierte Argumente.

## Beispiele für typisierte Argumente

| Methode | Umleitung |
| --- | --- |
| `AddAmount(int)` | Hinterlege im Inspector ein festes Argument vom Typ int. Der Build-Prozessor fügt die beiden Aufrufe `set__InternalEventIntArg(42)` und `TriggerScriptEventInt("AddAmount")` ein. |
| `SetLabel(string)` | Das funktioniert genauso mit `set__InternalEventStringArg` und `TriggerScriptEventString`. |

Bei Methoden mit Argumenten lässt sich nur ein einzelnes Argument umleiten. Die Regeln stehen unter [Ereignisse](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Berechtigungsmodell

Die Eingabe in Unity löst `Button.onClick` aus und erreicht deine Methode über den persistenten Aufruf, `WasmRuntimeBehaviour` und den Gastexport. Du darfst `TextMeshProUGUI.text` nur für eine Anzeige im eigenen Inhalt schreiben (Geltungsbereich `Self`). Eine Anzeige in derselben Welt erfüllt diese Bedingung.

## Zum Ausprobieren

Du kannst mit einem zweiten `TextMeshProUGUI` anzeigen, wie viel Zeit seit dem letzten Klick vergangen ist. Berechne dazu die Differenz zwischen `Time.time` und dem Zeitpunkt des letzten Klicks in `Update`. Auch ein Slider funktioniert. Verbinde `onValueChanged(float)` mit einer als `public` und `[ExternallyVisible]` deklarierten Methode `void SetStep(float)`. Ein einzelnes float-Argument lässt sich umleiten. Wenn du den Zählerstand über mehrere Sitzungen behalten willst, kombiniere das Beispiel mit [05: Notizblock mit Dateispeicher](05-file-storage-notepad.md).

Unter [Ereignisse](../events.md) findest du die Argumenttypen, die eine Skriptmethode entgegennehmen kann.
