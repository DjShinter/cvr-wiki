---
title: Verfügbare Attribute
description: C#-Attribute für die Serialisierung und für UnityEvent-Aufrufe in CVR-WASM-Skripten sowie Unity-Attribute, die zur Laufzeit ohne Wirkung bleiben.
tags: [wasm, api, attributes]
source: "WasmScripting (Assembly-CSharp.dll)"
sourceHash: "5273d362909f"
---

CVR stellt im Namensraum `WasmScripting` vier eigene Attribute bereit. `[WasmSerialized]` und `[NonWasmSerialized]` steuern, welche Feldwerte beim Build ins Modul übernommen werden, und `[ExternallyVisible]` gibt Methoden für den Aufruf durch den Host anhand ihres Namens frei. `[WasmRuntimeInitializeOnLoadMethod]` dient als Platzhalter. Die Inspector-Attribute von Unity wirken weiterhin im Editor und werden von der CVR-Laufzeitumgebung ignoriert. Das Verhalten der Attribute ist mit CCK 4.0.3-Preview.2-WASM unverändert.

## CVR-Attribute [#cvr-attributes]

Im CCK sind die Attribute im Namensraum `WasmScripting` in Assembly-CSharp.dll definiert. Das Spiel enthält die entsprechenden Definitionen in seinem eigenen Namensraum `WasmScripting` (`WasmScripting.WasmSerializedAttribute`, `WasmScripting.NonWasmSerializedAttribute`, `WasmScripting.ExternallyVisibleAttribute`, `WasmScripting.WasmRuntimeInitializeOnLoadMethod`).

| Attribut | Anwendbar auf | Wirkung |
| --- | --- | --- |
| `[WasmSerialized]` | Feld, Klasse | Kennzeichnet ein privates Feld für die Serialisierung. An einer Klasse bewirkt das Attribut, dass sich Felder dieses Klassentyps serialisieren lassen. |
| `[NonWasmSerialized]` | Feld | Bewirkt, dass ein öffentliches Feld bei der Serialisierung übergangen wird. |
| `[ExternallyVisible]` | Methode | Gibt eine Methode für den Aufruf anhand ihres Namens durch den Host frei, etwa bei UnityEvents oder Skriptereignissen. |
| `[WasmRuntimeInitializeOnLoadMethod]` | Ohne Einschränkung | Platzhalter mit einem TODO im Quellcode. Das Attribut bleibt bei der Verarbeitung unberücksichtigt. |

### `[WasmSerialized]` [#wasmserialized]

Die Definition steht in `WasmScripting.allow`. Laut Dokumentationskommentar werden C#-Basistypen (`int`, `bool`, `string`, ...), Unity-Objekte, Arrays, `IList` und `IDictionary` standardmäßig serialisiert. Ist ein Feld mit einer eigenen Klasse typisiert, die kein `[WasmSerialized]` trägt, überspringt der Serializer das gesamte Feld. Der im Inspector eingestellte Wert gelangt dadurch nicht ins Modul.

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

Der Serializer (`WasmScripting.Serialization.WasmSerializer`) übernimmt beim Build die Werte aus jedem Behaviour in das zugehörige `WasmRuntimeBehaviour`. Weitere Einzelheiten stehen unter [Serialisierung](../serialization.md).

### `[NonWasmSerialized]` [#nonwasmserialized]

Auch dieses Attribut ist in `WasmScripting.allow` definiert. Damit lässt sich verhindern, dass der Wert eines öffentlichen Felds ins Modul gelangt, wenn er beispielsweise nur für das Debugging oder im Editor benötigt wird.

```csharp
[NonWasmSerialized] public float debugTimer;
```

### `[ExternallyVisible]` [#externallyvisible]

Die Definition in `WasmScripting.ExternallyVisibleAttribute` beschränkt das Attribut mit `[AttributeUsage(AttributeTargets.Method)]` auf Methoden.

Das Attribut ist für alle Methoden erforderlich, die der Host anhand ihres Namens aufruft. Dazu gehören Zielmethoden persistenter UnityEvent-Listener (`Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged`, Animationsereignisse) sowie Methoden, deren Namen der Host zum Auslösen eines Skriptereignisses verwendet. Der Build-Prozessor leitet den Listener unabhängig vom Attribut um. Fehlt es, kann die Gastlaufzeit den Namen keiner Methode zuordnen, und der Aufruf bleibt ohne Wirkung. Eine Schaltfläche kann deshalb im Inspector korrekt zugewiesen sein und beim Betätigen dennoch keinen Methodenaufruf auslösen.

```csharp
public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { }
}
```

Bei Unity-Methoden für Lebenszyklus und Physik (`Start`, `Update`, `OnTriggerEnter`, ...), Spielereignissen von CVR (`OnPlayerJoined`, `OnPlayerLeft`, ...), der Registrierung von Delegates wie `Networking.OnReceiveMessage` und direkten Aufrufen zwischen eigenen Behaviours ist das Attribut nicht erforderlich. Weitere Einzelheiten stehen unter [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md).

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

`WasmScripting.WasmRuntimeInitializeOnLoadMethod` besteht aus einer Klassendeklaration und einem TODO für die spätere Implementierung. Da das Attribut beim CCK-Build und im Spiel unberücksichtigt bleibt, löst es keinen Aufruf aus.

## Unity-Attribute [#unity-attributes]

| Attribut | Wirkung im WASM-Skript |
| --- | --- |
| `[SerializeField]` | Zeigt ein privates Feld im Inspector an. Da standardmäßig nur öffentliche Felder serialisiert werden, gelangt der Wert erst mit dem zusätzlichen Attribut `[WasmSerialized]` ins Modul. |
| `[Serializable]` | Ermöglicht es, eine eigene Klasse im Inspector zu bearbeiten. Damit ihre Werte serialisiert werden, ist zusätzlich `[WasmSerialized]` erforderlich. |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[TextArea]`, `[ColorUsage]`, `[HideInInspector]`, `[FormerlySerializedAs]` | Bestimmen die Darstellung des `WasmBehaviour` im Inspector und wirken ausschließlich im Editor. |
| `[ContextMenu]` | Der zugehörige Aufruf ist nur im Editor möglich. In CVR bleibt das Attribut ohne Wirkung. |
| `[DefaultExecutionOrder]` | Lässt den Ausführungszeitpunkt der VM im Verhältnis zu Unity- und CVR-Systemen unverändert. Für `Update`, `LateUpdate` und `FixedUpdate` übergibt der Host jeweils in einem einzigen Aufruf pro VM die Handles aller aktiven Behaviours. Damit legt allein die Gastlaufzeit die Reihenfolge unter den Behaviours fest. Da ihr Quellcode in den Referenzquellen fehlt, darf keine bestimmte Reihenfolge vorausgesetzt werden. |
| `[RuntimeInitializeOnLoadMethod]` | Die WASM-Laufzeitumgebung führt Unity-Initialisierungsmethoden mit diesem Attribut nicht aus. |
| `[DllImport]` | Bleibt wirkungslos, weil das Modul ausschließlich die vom CVR-Linker definierten Importe nutzen kann. |
| `[Preserve]` | Beeinflusst das Trimming durch NativeAOT nicht. |

## Verwandte Themen [#related]

Der Leitfaden zur [Skripterstellung](../authoring.md) ordnet die Attribute in den Entwicklungsablauf ein, während die Seite zur [Serialisierung](../serialization.md) erläutert, welche Werte in welcher Form gespeichert werden. Die [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) erklärt, warum `[ExternallyVisible]` für diese Aufrufe erforderlich ist.
