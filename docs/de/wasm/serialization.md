---
title: Serialisierung
description: "Übernahme von Inspector-Werten in laufende WASM-Skripte und Auswahl der serialisierten Felder mit Attributen."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Durch die Serialisierung gelangen die im Inspector von Unity eingestellten Werte eines `WasmBehaviour` in das laufende Skript. Der Build speichert sie als Startwerte, die der WASM-Gast beim Instanziieren des Behaviours wiederherstellt. Öffentliche Felder unterstützter Typen werden standardmäßig berücksichtigt. Mit `[WasmSerialized]` lassen sich auch private Felder und eigene Klassen einbeziehen, mit `[NonWasmSerialized]` einzelne öffentliche Felder ausschließen.

## Standardverhalten [#default-behavior]

Ohne Attribut lässt sich ein Feld serialisieren, wenn es öffentlich ist, zu einer Instanz gehört und einen der unten aufgeführten Typen hat. Das gilt für Felder in von `WasmBehaviour` abgeleiteten Klassen sowie für Felder, die über eine Kette serialisierbarer Klassen erreichbar sind. Die unterstützten Typen stammen aus dem Dokumentationskommentar zu `WasmSerializedAttribute`.

| Typkategorie | Unterstützte Typen |
| --- | --- |
| C#-Grundtypen | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-Objekte | Von `UnityEngine.Object` abgeleitete Klassen (`GameObject`, `Component`, `ScriptableObject`, Assets) |
| Containertypen | `T[]`, `IList<T>` und `IDictionary<K,V>`, wenn auch die jeweiligen Element-, Schlüssel- und Werttypen `T`/`K`/`V` serialisierbar sind |

Unity-Structs wie `Vector3`, `Quaternion`, `Color` und `Bounds` werden wie andere Unity-Typen serialisiert, sofern sie über eine WASM-Bindung verfügen. Für die gängigen Structs ist diese Bindung vorhanden.

## Serialisierungsattribute [#the-attributes]

Der Namensraum `WasmScripting` enthält die beiden Attribute `WasmScripting.WasmSerializedAttribute` und `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` an einem Feld [#wasmserialized-on-a-field]

Ein nicht öffentliches Feld wird in die Serialisierung einbezogen, wenn es dieses Attribut trägt.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` an einer Klasse [#wasmserialized-on-a-class]

Damit der Serializer die Felder einer eigenen Klasse erfasst, die kein Unity-Typ ist, muss die Klasse selbst das Attribut tragen. Ohne das Attribut verarbeitet der Serializer lediglich die Referenz und überspringt die Felder der Klasse.

```csharp
[WasmSerialized]
public class Checkpoint
{
    public int  index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;  // array of a WasmSerialized class -> deep serialized
}
```

### `[NonWasmSerialized]` an einem öffentlichen Feld [#nonwasmserialized-on-a-public-field]

Das Attribut schließt beispielsweise vorübergehende Zustände der Oberfläche oder Werte für das Debugging von der Serialisierung aus.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Serialisierung beim Build und Deserialisierung zur Laufzeit [#when-serialization-happens]

1. Beim Build in `WasmBuildProcessor.BuildScripts` die Methode `WasmSerializer.SerializeBehaviour(component, eventContext)` für jedes `WasmBehaviour` in der Szene aufrufen. Den erfassten Zustand aus dem Inspector als `WasmSerializedObject` mit `references[]` und einem Binärblock in `WasmRuntimeBehaviour.serializationData` der Komponente speichern, die das ursprüngliche Behaviour ersetzt.
2. Beim Einrichten der VM zur Laufzeit jedem Behaviour mit `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` ein WASM-Handle zuweisen. Anschließend mit `MarshalSerializedObject(vmData)` den serialisierten Binärblock in den Gastspeicher kopieren und einen Zeiger darauf zurückgeben. Über `_deserializeInstance(handle, ptr)` den Gast die Feldwerte aus diesem Speicher wiederherstellen lassen.

Zu den serialisierten Daten gehört `references[]`, ein Array mit Referenzen auf Unity-Objekte. So bleiben die Referenzen in Feldern vom Typ GameObject oder Component vom Build bis zur Laufzeit gültig.

## Ausnahmen von der Serialisierung [#what-does-not-survive-serialization]

| Ausgenommene Daten | Verhalten |
| --- | --- |
| Felder nicht unterstützter Typen ohne `[WasmSerialized]` | Nach der Deserialisierung lautet der Wert stets null. |
| Lokale Variablen in Methoden | Existieren ausschließlich zur Laufzeit. |
| Statische Felder | Gehören zum globalen Zustand des Gasts und werden von den Behaviours gemeinsam genutzt. Ihre Werte bleiben bis zum Neustart der VM erhalten. |
| Delegates, Funktionszeiger und rohe native Zeiger | Die Serialisierung übernimmt diese Werte nicht. |

## UnityEvents [#unityevents]

Der Build leitet persistente Aufrufe, die im Inspector von Unity eingetragen wurden, etwa für `Button.onClick`, an `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` um. Dabei ändert sich nur das Aufrufziel, während der ursprüngliche serialisierte Zustand in `m_Arguments`/`m_Mode` erhalten bleibt. Die Seite zur [Umleitung von Unity-Ereignissen](unity-events-rewiring.md) beschreibt diesen Vorgang im Detail.

## Markerschnittstelle [#interface]

An der Markerschnittstelle `IWasmSerialized` (in den Varianten `WasmScripting.IWasmSerialized` und `IWasmSerialized`) erkennt der Serializer die Typen, die an der Serialisierung teilnehmen. Die Klasse `WasmBehaviour` implementiert diese Schnittstelle implizit.

## Welche Felder du wie deklrwendungszweck [#practical-guidance]

| Daten | Empfohlene Deklaration |
| --- | --- |
| Im Inspector sichtbare Werte | In einem öffentlichen Feld bleibt der Wert erhalten und lässt sich im Inspector bearbeiten. |
| Private Hilfswerte, deren gespeicherte Werte über Spielsitzungen hinweg erhalten bleiben sollen | Die Felder mit `[WasmSerialized]` kennzeichnen. |
| Caches oder Oberflächenzustand, die in `Start` oder `OnEnable` neu aufgebaut werden | Öffentliche Felder mit `[NonWasmSerialized]` versehen. Bei privaten Feldern genügt es, `[WasmSerialized]` wegzulassen. |
| Eigene Datentypen | Die Klasse mit `[WasmSerialized]` kennzeichnen. Ob ein Feld serialisiert wird, richtet sich wie üblich nach seiner Sichtbarkeit und seinen Attributen. |

## Verwandte Themen [#related]

Die Seite zur [WASM-Skripterstellung](authoring.md) erklärt, wie die Attribute in den üblichen Arbeitsablauf eingebunden sind. Die Seite zum [Laufzeitzyklus](runtime-lifecycle.md) beschreibt, wie es zum Aufruf von `_deserializeInstance` kommt. Wenn sich der Zustand beim Einlesen oder Schreiben ändern soll, sind in der Übersicht der [Ereignisse](events.md) die Callbacks `OnBeforeSerialize` und `OnAfterDeserialize` beschrieben.
