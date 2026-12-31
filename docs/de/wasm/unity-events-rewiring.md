---
title: Skriptaufrufe über Unity-Ereignisse
description: "ChilloutVR-WASM-Methoden per Button, Toggle, Slider, CVR Interactable oder anderem UnityEvent aufrufen: zulässige Argumenttypen und Debugging."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

In Welten und Props lassen sich die UI-Komponenten `Button`, `Toggle`, `Slider`, `Dropdown` oder Eingabefelder sowie CVR Interactable und andere Komponenten mit einem UnityEvent im Inspector wie bei einem gewöhnlichen Unity-Skript mit einer Methode des WASM-Skripts verknüpfen. Die Methode muss als `public` deklariert sein, das Attribut `[ExternallyVisible]` tragen und kein Argument oder ein einzelnes Argument vom Typ `int`, `float`, `string`, `bool` oder `UnityEngine.Object` entgegennehmen. Animationsereignisse können die Methode nicht direkt aufrufen (siehe [Mögliche Aufrufquellen](#where-the-call-can-come-from)).

## Einrichtung [#setting-it-up]

1. Eine `public`-Methode ohne Parameter oder mit einem Parameter eines unterstützten Typs schreiben und mit `[ExternallyVisible]` kennzeichnen.
2. Die Komponente mit dem Ereignis auswählen, beispielsweise `Button`, und unter ihrem Ereignis (On Click) auf + klicken.
3. Das GameObject mit dem Skript in das Objektfeld ziehen und anschließend das Skript und die Methode aus der Funktionsliste auswählen. Bei einer Methode mit Parameter den Eintrag unter Dynamic auswählen, um den Wert der Komponente (Schiebereglerwert, Toggle-Zustand oder Text) zu erhalten, oder den Eintrag unter Static auswählen, um einen festen Wert einzutragen.
4. Den Build erstellen. Das CCK leitet beim Build jeden Aufruf an das Skript weiter und gibt pro Aufruf eine Zeile mit `[RewireUnityEvents]` in der Unity-Konsole aus.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Erforderliches Attribut `[ExternallyVisible]` [#externallyvisible-is-required]

Das Spiel ruft die Methode anhand ihres Namens auf und kann sie auf diese Weise nur finden, wenn sie mit `[ExternallyVisible]` gekennzeichnet ist. Fehlt das Attribut, erscheint die Methode weiterhin im Inspector und der Build ist erfolgreich, doch zur Laufzeit bleibt der Aufruf ohne Fehlermeldung wirkungslos. Das Attribut funktioniert auch bei privaten Methoden. Da Unitys Funktionsliste jedoch nur öffentliche Methoden anbietet, muss die Methode als `public` deklariert werden.

Jede auf diese Weise aufgerufene Methode benötigt einen eindeutigen Namen. Das Modul kennt nur die erste in der Klasse deklarierte Methode mit diesem Namen, sodass weitere Überladungen nie aufgerufen werden. Wird eine überladene Methode mit einem dynamischen Wert verknüpft, kann der Build fehlschlagen.

Das Attribut ist bei automatisch vom Spiel aufgerufenen Methoden entbehrlich. Dazu zählen Unity- und Spielereignisse wie `Update` oder `OnPlayerJoined`, als Handler für `Networking.OnReceiveMessage` registrierte Methoden und Aufrufe zwischen eigenen Skripten.

## Argumenttypen [#argument-types]

| Parametertyp | Statischer Wert aus dem Inspector | Dynamischer Wert aus dem Ereignis |
| --- | --- | --- |
| Keiner | Ja | Nicht anwendbar |
| `int` | Ja | Ja, beispielsweise über `Dropdown.onValueChanged` |
| `float` | Ja | Ja, beispielsweise über `Slider.onValueChanged` |
| `string` | Ja, außer bei leerer Zeichenkette | Ja, außer bei leerer Zeichenkette |
| `bool` | Ja | Ja, beispielsweise über `Toggle.onValueChanged` |
| `UnityEngine.Object` oder eine beliebige abgeleitete Klasse wie `GameObject`, `Transform` oder `Material` | Ja, außer None | Ja, außer None |
| Alle anderen Typen, beispielsweise `Vector2` aus `ScrollRect.onValueChanged` | Von Unity nicht angeboten | Nein |

In drei Fällen schlägt der Aufruf zur Laufzeit fehl. Dabei erscheint jeweils ein Fehler im Spiellog und die Methode wird nicht ausgeführt. Eine leere Zeichenkette, die als statischer Wert eingetragen oder von einem geleerten Eingabefeld gesendet wird, führt zu einer `ArgumentNullException`. Ein Objektargument mit dem Wert None führt zu einer `NullReferenceException`. Ein dynamischer Wert mit einem nicht unterstützten Typ wird beim Build verworfen, sodass das Spiel die Methode ohne ihr Argument aufzurufen versucht und der Aufruf mit einer `IndexOutOfRangeException` fehlschlägt, bevor die Methode ausgeführt wird. Für solche Ereignisse lässt sich eine Methode ohne Parameter verwenden, die den Wert direkt aus der Komponente ausliest.

Zusätzlich zu Methodenaufrufen lässt sich über ein UnityEvent das Skript mit dem Kontrollkästchen `enabled` aktivieren und deaktivieren. Die im Spiel funktionslosen geerbten Aufrufe `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` und `StopAllCoroutines` werden beim Build deaktiviert.

## Mögliche Aufrufquellen [#where-the-call-can-come-from]

| Quelle | Einrichtung |
| --- | --- |
| UI-Komponenten (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, Eingabefelder) in Welten und Props | Über das jeweilige Ereignis im Inspector wie oben beschrieben. Auf Avataren lassen sich diese Komponenten nicht verwenden, da das Spiel beim Laden alle UI-Objekte des Avatars entfernt. |
| CVR Interactable in Welten und Props | Eine Aktion mit der Operation Method Call hinzufügen und die Methode mit deren Ereignis verknüpfen. |
| Animationsereignisse in Welten und Props | Kein direkter Aufruf möglich. Beim Laden des Inhalts entfernt das Spiel alle Animationsereignisse mit Funktionen, die nicht auf seiner kurzen Liste von CVR-Komponentenfunktionen stehen. Ein Animationsereignis mit dem Namen der Skriptmethode wird daher nie ausgeführt. Der Aufruf ist nur über den benutzerdefinierten Trigger von CVR Interactable möglich. Dazu wird die Funktion des Animationsereignisses `CustomTrigger` genannt und ein CVR Interactable auf demselben GameObject wie der `Animator` hinzugefügt. In der Komponente wird eine On Custom Trigger-Aktion mit einem Method Call eingerichtet, der die Skriptmethode aufruft. |
| Andere Komponenten desselben Inhalts | Jedes UnityEvent einer Komponente, die das Spiel für den jeweiligen Inhaltstyp beibehält. Unter [Freigegebene Komponenten](/cck/allowed-components) ist aufgeführt, welche Komponenten und Ereignisaufrufe für die einzelnen Inhaltstypen erhalten bleiben. |

## Ausführender Client [#which-client-runs-the-method]

Ein UnityEvent wird auf dem Client ausgeführt, auf dem es ausgelöst wurde. Andere Clients erhalten dabei keine Daten. Beim Anklicken einer Schaltfläche wird die Methode nur für den Spieler ausgeführt, der sie betätigt hat. Soll das Ergebnis für alle Spieler sichtbar sein, lässt sich eine Netzwerknachricht senden, auf die jeder Client reagiert.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

Mit `loopback: true` wird die Nachricht auch an die Skriptkopie des Absenders zugestellt, sodass der Spieler, der die Schaltfläche betätigt hat, die Glocke über denselben Codepfad hört. [Netzwerk](networking.md) erläutert die Limits für Nachrichtengröße und Senderate.

Der umgekehrte Fall, ein `UnityEvent`-Feld im Skript, dessen Ereignis aus dem Code ausgelöst wird, ist unter [UnityEvent-Felder](serialization.md#unityevent-fields) beschrieben. Im aktuellen CCK werden die zugehörigen Listener nie ausgeführt.

## Warum bleibt der Aufruf wirkungslos? [#when-the-call-does-nothing]

Nach dem Build gibt die Unity-Konsole Aufschluss über die Umleitung und nach dem Anklicken zeigt das Spiellog, ob ein Fehler aufgetreten ist. Beim Build erscheint für jeden umgeleiteten Aufruf eine Zeile wie `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` oder `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Beobachtung | Ursache und Abhilfe |
| --- | --- |
| Keine Zeile mit `[RewireUnityEvents]` für den Aufruf | Das Ereignis verweist auf kein Skript dieses Inhalts oder das Ziel fehlt. Das Objektfeld des Ereignisses prüfen. |
| Die Zeile erscheint, im Spiellog steht jedoch nichts | Der Methode fehlt `[ExternallyVisible]` oder sie wurde nach dem Verknüpfen umbenannt (Unity zeigt das Ziel dann als fehlend an). Das Attribut hinzufügen oder die Methode erneut auswählen. |
| `-> no-op (disabled)` | Das Ereignis ruft eine der deaktivierten geerbten Methoden auf, etwa `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` bei einer Methode mit Parameter | Der Werttyp des Ereignisses wird nicht unterstützt. Im Spiellog ist eine `IndexOutOfRangeException` zu erwarten. |
| Warnung `Unhandled argument mode` | Der Aufruf verwendet einen Argumentmodus, den das CCK nicht umleitet. Die Verknüpfung mit einem unterstützten Typ erneut einrichten. |
| `ArgumentNullException` oder `NullReferenceException` im Spiellog | Es wurde eine leere Zeichenkette oder ein Objekt mit dem Wert None übergeben. |
| `... threw ..., dispatching to the wasm module to handle.` | Die Methode wurde ausgeführt, aber ein darin enthaltener Aufruf wurde verweigert (siehe [Zugriffsrechte von Skripten](permissions.md)). |
| Nur auf dem lokalen Client ist eine Wirkung sichtbar | Erwartetes Verhalten bei UI-Ereignissen. Eine Netzwerknachricht wie oben gezeigt senden. |

Mit einem `Debug.Log`-Aufruf und einem Kennzeichen in der ersten Zeile der Methode lässt sich im Spiellog erkennen, ob die Methode überhaupt ausgeführt wurde.

## Verwandte Themen [#related]

[Ereignisse](events.md) listet die Ereignisse auf, die das Spiel anhand ihres Namens aufruft. Unter [Erstellung eines WASM-Skripts](authoring.md) sind die Regeln für Skriptklassen beschrieben und [Compilerfehler und Debugging](errors-and-debugging.md) nennt den Speicherort des Spiellogs.
