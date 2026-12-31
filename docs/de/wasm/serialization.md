---
title: Serialisierung
description: "Inspector-Werte in ChilloutVR-WASM-Skriptfeldern: unterstützte Typen, Objekt- und Asset-Verweise, UnityEvent-Felder und nicht gespeicherte Werte."
tags: [wasm, serialization]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "5145a39ff112"
---

Die an einem Skript im Inspector von Unity eingestellten Werte werden beim Build gespeichert. Beim Laden des Inhalts stellt das Spiel sie noch vor `Awake` in den Skriptfeldern wieder her. Die Serialisierung dient ausschließlich zur Übernahme der Werte aus dem Editor in das Spiel. Änderungen durch ein laufendes Skript werden nicht gespeichert, sodass bei jedem Laden wieder die Inspector-Werte gelten. Zur dauerhaften Speicherung von Daten über mehrere Besuche hinweg muss ein Weltskript den [Dateispeicher](file-storage.md) verwenden.

## Berücksichtigte Felder [#which-fields-are-included]

| Feld | Wird serialisiert |
| --- | --- |
| `public`-Instanzfeld eines unterstützten Typs | Ja, sofern es nicht mit `[NonWasmSerialized]` oder `[System.NonSerialized]` gekennzeichnet ist. |
| `private`-, `protected`- oder `internal`-Feld mit `[SerializeField]` | Ja, und Unity zeigt es im Inspector an. |
| `private`-Feld mit `[WasmSerialized]` | Ja, aber Unity zeigt es weder an noch speichert es das Feld. Daher wird nur der Wert übernommen, den das Feld zum Zeitpunkt des Builds im Editor enthält. |
| `static`- und `const`-Felder | Nein. |
| Eigenschaften, einschließlich automatisch implementierter Eigenschaften | Nein. |
| `public readonly`-Feld | Der Build schlägt mit `CS0192` fehl. Abhilfe schafft das Attribut `[NonWasmSerialized]` oder das Entfernen von `readonly`. |

Private Felder, die im Inspector bearbeitbar sein sollen, werden wie in Unity mit `[SerializeField]` gekennzeichnet. `[WasmSerialized]` ist nur für Werte sinnvoll, die im Editor berechnet werden, beispielsweise in `OnBeforeSerialize`.

Auch ein von der Serialisierung ausgenommenes Feld enthält im Spiel einen Wert, sofern dieser durch einen Feldinitialisierer oder den Konstruktor festgelegt wird. Das Spiel erstellt das Skript mit `new`, bevor es die gespeicherten Werte übernimmt.

```csharp
using System;
using System.Collections.Generic;
using UnityEngine;
using WasmScripting;

[Serializable]
public partial class Checkpoint
{
    public string name;
    public Transform marker;
    public float bonusSeconds;
}

public partial class FieldsDemo : WasmBehaviour
{
    [Header("Race")]
    [Range(1, 10)] public int laps = 3;
    [Tooltip("Seconds before the race starts")]
    public float countdown = 5f;
    public Checkpoint[] checkpoints;
    public List<Color> teamColors;
    public AnimationCurve speedCurve;

    [SerializeField] private Transform startLine;
    [NonWasmSerialized] public float elapsed;
    private int currentLap = 1;

    void Start()
    {
        Debug.Log("[Race] lap " + currentLap + ", " + checkpoints.Length + " checkpoints, start at " + startLine.position);
    }
}
```

## Unterstützte Typen [#supported-types]

| Kategorie | Typen |
| --- | --- |
| C#-Werte | `bool`, `byte`, `sbyte`, `short`, `ushort`, `int`, `uint`, `long`, `ulong`, `char`, `float`, `double`, `string` und beliebige `enum`-Typen |
| Unity-Werte | `Vector2`, `Vector3`, `Vector4`, `Vector2Int`, `Vector3Int`, `Quaternion`, `Color`, `Color32`, `Rect`, `RectInt`, `Bounds`, `BoundsInt`, `Matrix4x4`, `LayerMask`, `Plane`, `Ray`, `Ray2D` |
| Unity-Objekte | `GameObject`, beliebige Komponenten einschließlich anderer eigener Skripte sowie Assets wie `Material`, `Mesh`, `Texture2D` oder `AudioClip` |
| Kurven | `AnimationCurve`, `Gradient` |
| Ereignisse | `UnityEvent` lässt sich kompilieren und behält seine Listener im Inspector. Diese werden im aktuellen CCK jedoch nie aufgerufen (siehe [UnityEvent-Felder](#unityevent-fields)). |
| Eigene Typen | Klassen und Structs mit `[Serializable]` und `partial` (siehe unten) |
| Collections | `T[]` und `List<T>` mit einem beliebigen der oben aufgeführten Typen |

Nicht unterstützt werden `decimal`, `Dictionary` und andere Collection-Typen, Arrays oder Listen von Arrays oder Listen (`int[][]`, `List<int[]>`), eigene generische Klassen sowie Felder mit einer Schnittstelle als Typ. Felder dieser Typen werden ohne Warnung übersprungen. `UnityEvent<T>` lässt sich überhaupt nicht kompilieren.

## Eigene Klassen und Structs [#your-own-classes-and-structs]

Klassen und Structs werden mit `[System.Serializable]` und `partial` gekennzeichnet. Unity benötigt `[Serializable]`, um den Typ im Inspector anzuzeigen, und beim Build wird der Code für seine Serialisierung im zweiten Teil der mit `partial` deklarierten Klasse bzw. des Structs erzeugt. `[WasmSerialized]` an einer Klasse funktioniert ebenfalls beim Build, jedoch zeigt Unity das Feld weder an noch speichert es das Feld. An einem Struct lässt sich das Attribut überhaupt nicht verwenden.

Jedes Instanzfeld des Typs muss nach den obigen Regeln selbst serialisierbar sein, also öffentlich sein und einen unterstützten Typ haben oder mit `[SerializeField]` gekennzeichnet sein. Bereits ein einzelnes privates Hilfsfeld, ein Feld mit `[NonSerialized]` oder `[NonWasmSerialized]` oder eine automatisch implementierte Eigenschaft führt dazu, dass der gesamte Typ nicht unterstützt wird. Alle Felder dieses Typs werden dann ohne Warnung übersprungen. Hilfswerte sollten daher im Skript selbst oder in einem zweiten, nicht serialisierten Typ abgelegt werden. Methoden sowie `static`- und `const`-Felder sind zulässig.

## Verweise auf Objekte und Assets [#references-to-objects-and-assets]

Ein Referenzfeld enthält ein Handle auf das Objekt im Spiel (siehe [Skriptausführung](architecture.md#object-references-are-handles)). Welche Zugriffe möglich sind, hängt vom referenzierten Objekt ab:

| Ziel des Feldverweises | Verhalten im Spiel |
| --- | --- |
| Ein Objekt oder eine Komponente innerhalb des eigenen Inhalts | Eine gültige Referenz, über die sich das Objekt lesen und verändern lässt. |
| Ein anderes eigenes Skript | Das Skriptobjekt selbst mit seinen Feldern und Methoden. |
| Ein Asset wie Material, Mesh, Textur oder Audioclip | Eine Referenz, über die sich das Asset lesen und verändern lässt. |
| Ein Prefab-Asset aus dem Projekt | Nicht verwendbar. Jeder zugriffsgeprüfte Aufruf schlägt fehl, einschließlich `Instantiate`. Stattdessen muss auf eine Kopie in der Szene oder im Prop verwiesen werden. |
| Ein eigenes ScriptableObject | Nicht unterstützt. Das Modul enthält weder eine Kopie der Klasse noch der Daten des Assets. Gemeinsam genutzte Daten sollten daher auf einem Skript abgelegt werden. |

Felder vom Typ `AnimationCurve` und `Gradient` enthalten gültige Referenzen auf die Kopien im Spiel. Daher stellt `speedCurve.Evaluate(t)` einen Spielaufruf dar. Bei häufiger Auswertung sollten die Ergebnisse im Cache gespeichert werden.

## UnityEvent-Felder [#unityevent-fields]

Ein Feld vom Typ `public UnityEvent` lässt sich kompilieren und zeigt die übliche Ereignisliste im Inspector an. Im aktuellen CCK werden die dort hinzugefügten Listener beim Build jedoch nicht verbunden. Ein Aufruf von `Invoke()` am Feld bleibt daher unabhängig von den eingetragenen Listenern ohne Wirkung. Weder beim Build noch im Spiel erfolgt eine Warnung. Stattdessen lassen sich die benötigten Methoden direkt aus dem Skript aufrufen, etwa über ein Feld mit einer Referenz auf ein anderes Skript.

Die umgekehrte Richtung, bei der eine Schaltfläche der Benutzeroberfläche oder ein CVR Interactable das Skript aufruft, funktioniert auch mit Argumenten und wird auf der Seite [Skriptaufrufe über Unity-Ereignisse](unity-events-rewiring.md) beschrieben.

## Code vor und nach der Serialisierung [#running-code-around-serialization]

Für eigenen Code stehen zwei Ereignisse zur Verfügung. `OnBeforeSerialize` läuft beim Build im Unity-Editor unmittelbar vor dem Auslesen der Werte, sodass sich Daten für den Build vorberechnen lassen. `OnAfterDeserialize` läuft im Spiel unmittelbar nach der Übernahme der Werte und vor `Awake`. Eine Ausnahme in `OnAfterDeserialize` stoppt das gesamte Modul. Der Code sollte sich daher auf einfache Vorgänge beschränken.

```csharp
using UnityEngine;
using WasmScripting;

public partial class BuildTimeTable : WasmBehaviour
{
    public float[] sineTable;

    // Runs in the Unity editor when you build, before the values are saved.
    void OnBeforeSerialize()
    {
        sineTable = new float[64];
        for (int i = 0; i < sineTable.Length; i++)
            sineTable[i] = Mathf.Sin(i / 64f * Mathf.PI * 2f);
    }

    // Runs in the game right after the saved values are applied, before Awake.
    void OnAfterDeserialize()
    {
        Debug.Log("[Table] loaded " + sineTable.Length + " entries");
    }
}
```

## Inspector-Attribute [#inspector-attributes]

Das Modul unterstützt die folgenden Unity-Attribute für Felder: `[SerializeField]`, `[HideInInspector]`, `[Header]`, `[Space]`, `[Tooltip]`, `[Range]`, `[ColorUsage]` sowie für Klassen `[RequireComponent]` und `[DefaultExecutionOrder]` (lässt sich kompilieren, hat aber keine Wirkung, siehe [Ausführungsreihenfolge](events.md#execution-order)). Andere Unity-Attribute wie `[TextArea]`, `[Min]`, `[ContextMenu]` oder `[FormerlySerializedAs]` lassen sich in Unity kompilieren, verursachen beim WASM-Build jedoch den Fehler `CS0246`. Werden sie im Editor benötigt, können sie durch `#if !CVR_SCRIPTING_ENVIRONMENT` vom WASM-Build ausgeschlossen werden (siehe [Erstellung eines WASM-Skripts](authoring.md#compile-defines)).

## Nicht gespeicherte Daten [#what-is-not-saved]

| Daten | Verhalten |
| --- | --- |
| Änderungen durch ein laufendes Skript | Gehen beim Entladen des Inhalts verloren. Weltdaten lassen sich im [Dateispeicher](file-storage.md) speichern. |
| Zustand auf anderen Clients | Jeder Client beginnt mit den Inspector-Werten, auch bei einem späteren Beitritt. Der Zustand lässt sich über das [Netzwerk](networking.md) übertragen. |
| Feldwerte des Originals beim Aufruf von `Instantiate` | Die Skripte der Kopie erhalten die beim Build gespeicherten Inspector-Werte. Benötigte Werte müssen nach `Instantiate` an der Kopie gesetzt werden. |
| `static`-Felder | Werden von allen Skripten desselben Inhalts gemeinsam genutzt und bei jedem Laden des Inhalts zurückgesetzt. |
| Felder nicht unterstützter Typen | Enthalten den Wert aus dem Feldinitialisierer. |

## Verwandte Themen [#related]

Die Seite zur [Erstellung eines WASM-Skripts](authoring.md) erläutert den Einsatz dieser Attribute bei der Skripterstellung. Der [Lebenszyklus eines Skripts](runtime-lifecycle.md) beschreibt den Zeitpunkt der Übernahme der Werte, und die Seite [Ereignisse](events.md) führt alle Ereignisse auf.
