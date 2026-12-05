---
title: Serialisierung
description: "Welche Felder von WasmBehaviour ihre Inspector-Werte ins laufende Skript übernehmen und wie du Felder per Attribut ein- oder ausschließt."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "325d825ffc60"
---

Die Werte, die du im Unity-Inspector für ein `WasmBehaviour` einstellst, gelangen per Serialisierung in dein Skript. Beim Build werden diese Startwerte gespeichert. Beim Instanziieren des Behaviours stellt der WASM-Gast sie wieder her. Öffentliche Felder unterstützter Typen sind standardmäßig dabei. Mit `[WasmSerialized]` nimmst du private Felder oder eigene Klassen auf. Mit `[NonWasmSerialized]` schließt du ein öffentliches Feld aus.

## Standardverhalten

Ohne Attribut wird ein Feld nur unter zwei Bedingungen serialisiert. Es muss ein öffentliches Instanzfeld einer von `WasmBehaviour` abgeleiteten Klasse sein oder in einer Kette von Klassen liegen, die selbst serialisiert werden können. Außerdem muss der Typ in der folgenden Tabelle stehen. Die Liste stammt aus dem Dokumentationskommentar zu `WasmSerializedAttribute`.

| Kategorie | Typen |
| --- | --- |
| Grundlegende C#-Typen | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `float`, `double`, `decimal`, `char`, `string` |
| Unity-Objekte | Von `UnityEngine.Object` abgeleitete Klassen (`GameObject`, `Component`, `ScriptableObject`, Assets) |
| Container | `T[]`, `IList<T>`, `IDictionary<K,V>`, sofern `T`/`K`/`V` selbst serialisierbar sind |

Unity-Structs wie `Vector3`, `Quaternion`, `Color` und `Bounds` laufen über denselben Weg wie andere Unity-Typen, sofern sie in WASM gebunden sind. Das trifft auf die gängigen Structs zu.

## Die Attribute

Beide liegen im Namensraum `WasmScripting` und heißen vollständig `WasmScripting.WasmSerializedAttribute` und `WasmScripting.NonWasmSerializedAttribute`.

```csharp
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Class)]
public class WasmSerializedAttribute : Attribute {}   // include

[AttributeUsage(AttributeTargets.Field)]
public class NonWasmSerializedAttribute : Attribute {} // exclude
```

### `[WasmSerialized]` an einem Feld

Mit diesem Attribut kannst du auch ein nicht öffentliches Feld serialisieren.

```csharp
public partial class LapState : WasmBehaviour
{
    [WasmSerialized] private int bestLapMs = int.MaxValue;
}
```

### `[WasmSerialized]` an einer Klasse

Soll eine eigene Klasse außerhalb von Unity serialisiert werden, setz das Attribut direkt an die Klasse. Ohne das Attribut erreicht der Serializer zwar die Referenz, überspringt aber die Felder der Klasse.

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

### `[NonWasmSerialized]` an einem öffentlichen Feld

Damit kannst du flüchtige UI-Daten oder Werte fürs Debugging von der Serialisierung ausschließen.

```csharp
public partial class Hud : WasmBehaviour
{
    public int score;
    [NonWasmSerialized] public float debugAnimatedValue;  // not baked
}
```

## Wann die Serialisierung stattfindet

1. Beim Build ruft `WasmBuildProcessor.BuildScripts` `WasmSerializer.SerializeBehaviour(component, eventContext)` für jedes `WasmBehaviour` in der Szene auf. Der Zustand aus dem Inspector landet als `WasmSerializedObject` (`references[]` plus ein Blob) in `WasmRuntimeBehaviour.serializationData` der Komponente, die das ursprüngliche Behaviour ersetzt.
2. Beim Einrichten der VM zur Laufzeit weist `AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true)` jedem Behaviour ein WASM-Handle zu. `MarshalSerializedObject(vmData)` kopiert dann den serialisierten Blob in den Gastspeicher und gibt einen Zeiger darauf zurück. Über `_deserializeInstance(handle, ptr)` stellt der Gast daraus die Werte der Felder wieder her.

Zum Blob gehört auch `references[]`, ein Array mit Referenzen auf Unity-Objekte. Dadurch verweisen Felder für GameObject und Component auch zur Laufzeit noch auf die entsprechenden Objekte.

## Was beim Serialisieren verloren geht

| Was | Warum |
| --- | --- |
| Felder mit Typen außerhalb der Liste und ohne `[WasmSerialized]` | Haben nach dem Deserialisieren immer den Wert null. |
| Lokale Variablen in Methoden | Sie existieren nur zur Laufzeit. |
| Statische Felder | Gehören zum globalen Zustand des Gasts. Sie bleiben über mehrere Behaviours hinweg erhalten, bis die VM neu startet. |
| Delegates, Funktionszeiger und rohe native Zeiger | Werden bei der Serialisierung ausgelassen. |

## UnityEvents

Persistente Aufrufe, die du im Unity-Inspector einträgst, etwa für `Button.onClick`, rufen nach dem Build `WasmRuntimeBehaviour.TriggerScriptEvent*(...)` auf. Der serialisierte Zustand in `m_Arguments`/`m_Mode` bleibt erhalten. Beim Build ändert sich nur das Ziel des Aufrufs. Die Details findest du unter [Umleitung von Unity-Ereignissen](unity-events-rewiring.md).

## Schnittstelle

Der Serializer erkennt die beteiligten Typen an der Markerschnittstelle `IWasmSerialized` (in den Varianten `WasmScripting.IWasmSerialized` und `IWasmSerialized`). `WasmBehaviour` implementiert sie implizit.

## Welche Felder du wie deklarierst

| Daten | Vorgehen |
| --- | --- |
| Alles, was im Inspector sichtbar sein soll | Leg dafür ein öffentliches Feld an. So bleibt der Wert erhalten und du kannst ihn bequem bearbeiten. |
| Private Hilfswerte, die du über Spielsitzungen hinweg behalten willst | `[WasmSerialized]`. |
| Caches oder UI-Zustand, die du in `Start` oder `OnEnable` neu aufbaust | Verwende für öffentliche Felder `[NonWasmSerialized]`. Private Felder lässt du einfach ohne `[WasmSerialized]`. |
| Eigene Datentypen | Markiere die Klasse mit `[WasmSerialized]`. Für ihre Felder gelten die üblichen Regeln für Sichtbarkeit und Attribute. |

## Verwandte Themen

Unter [Skripte schreiben](authoring.md) siehst du, wo die Attribute in den üblichen Ablauf passen. Der [Laufzeitzyklus](runtime-lifecycle.md) beschreibt den Aufrufpfad von `_deserializeInstance`. Wenn du den Zustand beim Einlesen oder Schreiben umwandeln musst, findest du unter [Ereignisse](events.md) die Rückrufe `OnBeforeSerialize` und `OnAfterDeserialize`.
