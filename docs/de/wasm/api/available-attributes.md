---
title: Verfügbare Attribute
description: Welche C#-Attribute die Serialisierung und UnityEvent-Aufrufe in CVR-WASM-Skripten steuern und welche Inspector-Attribute nur im Unity-Editor wirken.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR ergänzt im Namensraum `WasmScripting` vier eigene Attribute. Mit `[WasmSerialized]`, `[NonWasmSerialized]` und `[ExternallyVisible]` legst du fest, welche Werte ins Modul serialisiert werden und welche Methoden der Host per Namen aufrufen kann. `[WasmRuntimeInitializeOnLoadMethod]` ist ein Platzhalter. Die Inspector-Attribute von Unity funktionieren weiterhin im Editor. Die Laufzeitumgebung von CVR wertet sie nicht aus. Das gilt unverändert in CCK 4.0.3-Preview.2-WASM.

## CVR-Attribute

Im CCK liegen die Attribute im Namensraum `WasmScripting` (Assembly-CSharp.dll). Das Spiel hat die entsprechenden Typen in seinem eigenen Namensraum `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribut | Anwendbar auf | Wirkung |
| --- | --- | --- |
| `[WasmSerialized]` | Feld, Klasse | Nimmt ein privates Feld in die Serialisierung auf. An einer Klasse erlaubt das Attribut die Serialisierung von Feldern dieses Klassentyps. |
| `[NonWasmSerialized]` | Feld | Schließt ein öffentliches Feld von der Serialisierung aus. |
| `[ExternallyVisible]` | Methode | Erlaubt dem Host, eine Methode per Namen aufzurufen, etwa für UnityEvents oder Skriptereignisse. |
| `[WasmRuntimeInitializeOnLoadMethod]` | ohne Einschränkung | Platzhalter. Im Quellcode steht ein TODO, und das Attribut wird nirgends ausgewertet. |

### `[WasmSerialized]`

Das Attribut ist in `WasmScripting.allow` definiert. Laut Dokumentationskommentar werden C#-Basistypen (`int`, `bool`, `string`, ...), Unity-Objekte, Arrays, `IList` und `IDictionary` standardmäßig serialisiert. Hat ein Feld den Typ einer eigenen Klasse ohne `[WasmSerialized]`, überspringt der Serializer das ganze Feld. Der Wert, den du dafür im Inspector einstellst, gelangt also nie ins Modul.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;            // serialized: Checkpoint has the attribute
    [WasmSerialized] private int privateState;  // private field opted in
}
```

Beim Build schreibt der Serializer (`WasmScripting.Serialization.WasmSerializer`) die Werte jedes Behaviours in dessen `WasmRuntimeBehaviour`. Mehr dazu findest du unter [Serialisierung](../serialization.md).

### `[NonWasmSerialized]`

Dieses Attribut steht ebenfalls in `WasmScripting.allow`. Setz es auf ein öffentliches Feld, dessen Wert nicht ins Modul gelangen soll, etwa wenn du ihn nur zum Debugging oder im Editor brauchst.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]`

In `WasmScripting.ExternallyVisibleAttribute` ist das Attribut als `[AttributeUsage(AttributeTargets.Method)]` definiert.

Jede Methode, die der Host per Namen aufruft, braucht das Attribut. Dazu zählen persistente Listener von UnityEvents (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, Animationsereignisse) sowie Skriptereignisse, die der Host über den Methodennamen auslöst. Beim Build wird der Listener in jedem Fall umverdrahtet. Fehlt das Attribut, kann die Gastlaufzeit den Namen keiner Methode zuordnen. Im Inspector sieht der Button richtig eingerichtet aus, doch beim Drücken passiert nichts.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Für Unity-Methoden für Lebenszyklus und Physik (`Start`, `Update`, `OnTriggerEnter`, ...), CVR-Spielereignisse (`OnPlayerJoined`, `OnPlayerLeft`, ...), Delegates, die du abonnierst, wie `Networking.OnReceiveMessage` und direkte Aufrufe zwischen deinen eigenen Behaviours brauchst du das Attribut nicht. Mehr dazu findest du unter [Umverdrahtung von Unity-Events](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]`

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` deklariert nur die Klasse und enthält ein TODO für die Implementierung. Weder der CCK-Build noch das Spiel wertet das Attribut aus. Es löst daher keinen Aufruf aus.

## Unity-Attribute

| Attribut | Wirkung im WASM-Skript |
| --- | --- |
| `[SerializeField]` | Zeigt ein privates Feld im Inspector an. Damit sein Wert ins Modul gelangt, brauchst du zusätzlich `[WasmSerialized]`. Standardmäßig werden nur öffentliche Felder serialisiert. |
| `[Serializable]` | Macht eine eigene Klasse im Inspector bearbeitbar. Verwende zusätzlich `[WasmSerialized]`, damit die Werte serialisiert werden. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Wirken nur im Editor und bestimmen, wie der Inspector beim Bearbeiten des `WasmBehaviour` aussieht. |
| `[ContextMenu]` | Wird nur im Editor ausgeführt. |
| `[DefaultExecutionOrder]` | Ändert die Ausführungsreihenfolge der VM gegenüber Unity- oder CVR-Systemen nicht. Der Host sendet für `Update`, `LateUpdate` und `FixedUpdate` jeweils einen Aufruf pro VM mit den Handles aller aktiven Behaviours. Die Gastlaufzeit bestimmt daher die Reihenfolge zwischen den Behaviours. Ihr Quellcode ist in den Referenzquellen nicht enthalten. Verlass dich auf keine bestimmte Reihenfolge. |
| `[RuntimeInitializeOnLoadMethod]` | Die WASM-Laufzeitumgebung ruft die Unity-Variante nie auf. |
| `[DllImport]` | Ein Modul kann nur importieren, was der CVR-Linker definiert. Dieses Attribut funktioniert daher nicht. |
| `[Preserve]` | Hat keinen Einfluss auf das Trimming durch NativeAOT. |

## Siehe auch

Unter [Skripte schreiben](../authoring.md) siehst du, wo du die Attribute beim Entwickeln einsetzt. [Serialisierung](../serialization.md) beschreibt, welche Werte wie serialisiert werden. [Umverdrahtung von Unity-Events](../unity-events-rewiring.md) erklärt, warum du `[ExternallyVisible]` brauchst.
