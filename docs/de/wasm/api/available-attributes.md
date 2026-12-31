---
title: Verfügbare Attribute
description: "C#-Attribute für ChilloutVR-WASM: Welche Felder Skripte erreichen, welche Methoden Schaltflächen aufrufen können und welche Attribute Builds verhindern."
tags: [wasm, api, attributes]
source: "WasmScripting.WasmSerializedAttribute (Assembly-CSharp.dll)"
sourceHash: "34a4c0f9f1b7"
---

Attribute bestimmen in einem WASM-Skript, welche Feldwerte aus dem Inspector das Skript im Spiel erhält und welche Methoden sich über eine Schaltfläche oder ein anderes UnityEvent aufrufen lassen. CVR ergänzt die Attribute `[WasmSerialized]`, `[NonWasmSerialized]` und `[ExternallyVisible]` im Namensraum `WasmScripting`. Auch einige Unity-Attribute werden unterstützt, während andere gebräuchliche Attribute zu Build-Fehlern führen.

## Übernahme von Feldwerten ins Skript [#which-fields-reach-your-script]

Die im Inspector eingestellten Werte werden beim Build gespeichert und stehen in den Feldern bereits vor dem Aufruf von `Awake` bereit. Folgende Felder werden gespeichert.

| Feld | Wird gespeichert |
| --- | --- |
| `public` | Ja, sofern das Feld weder `[NonWasmSerialized]` noch `[NonSerialized]` trägt |
| `private` mit `[WasmSerialized]` oder `[SerializeField]` | Ja |
| Jedes andere `private`-Feld | Nein, das Feld hat anfangs seinen Standardwert |

| Feldtyp | Wird gespeichert |
| --- | --- |
| Zahlen, `bool`, Enums und Unity-Strukturen wie `Vector3`, `Color` oder `LayerMask` | Ja |
| `string` | Ja |
| Referenzen auf Unity-Objekte wie Komponenten, GameObjects, Materialien, Audioclips und andere Assets | Ja |
| `UnityEvent` | Ja |
| Eigene Klassen mit `[WasmSerialized]` oder `[Serializable]`, die als `partial` deklariert und nicht generisch sind | Ja, feldweise, allerdings nur, wenn sich jedes Instanzfeld der Klasse nach diesen Regeln speichern lässt. Sobald auch nur ein Feld die Bedingungen nicht erfüllt (ein privates Feld ohne `[SerializeField]` oder `[WasmSerialized]`, ein Feld mit `[NonSerialized]` oder `[NonWasmSerialized]`, ein Dictionary oder eine automatisch implementierte Eigenschaft), werden sämtliche Felder dieses Klassentyps ohne Warnung übersprungen |
| Arrays und `List<T>` der oben genannten Typen | Ja |
| Dictionaries, Felder mit einem Interfacetyp wie `IList<T>` und Klassen ohne eines der beiden Attribute | Nein |

Der Kommentar zu `[WasmSerialized]` führt `IList` und `IDictionary` als standardmäßig speicherbare Typen auf. Das aktuelle CCK übernimmt ein Feld vom Typ `List<T>`, überspringt jedoch Felder mit einem Interfacetyp wie `IList<T>` sowie sämtliche Dictionaries. Einzelheiten stehen unter [Serialisierung](../serialization.md).

## CVR-Attribute [#cvr-attributes]

| Attribut | Anwendbar auf | Wirkung |
| --- | --- | --- |
| `[WasmSerialized]` | Feld oder Klasse | Speichert den Wert eines privaten Felds. An einer Klasse ermöglicht das Attribut die Speicherung von Feldern dieses Klassentyps |
| `[NonWasmSerialized]` | Feld | Schließt ein öffentliches Feld von der Speicherung aus |
| `[ExternallyVisible]` | Methode | Ermöglicht einem UnityEvent, etwa dem `onClick` einer Schaltfläche, den Aufruf der Methode anhand ihres Namens |

### `[WasmSerialized]` an einer Klasse [#wasmserialized-on-a-class]

Eine als Feldtyp verwendete Klasse muss mit `[WasmSerialized]` oder `[Serializable]` gekennzeichnet und als `partial` deklariert sein, weil das CCK den Code zur Speicherung direkt in der Klasse ergänzt. Ohne `partial` löst das CCK beim Build eine `InvalidCastException` aus, sobald das Feld einen Wert enthält. Unity belegt jedes im Inspector angezeigte `[Serializable]`-Feld mit einem Wert. Zur Bearbeitung der Werte im Inspector ist `[Serializable]` erforderlich, da Unity dort ausschließlich Klassen mit `[Serializable]` anzeigt.

Jedes Instanzfeld der Klasse muss nach den oben genannten Regeln speicherbar sein. Schon ein privates Hilfsfeld, ein Feld mit `[NonSerialized]` oder `[NonWasmSerialized]` oder eine automatisch implementierte Eigenschaft bewirkt, dass das CCK sämtliche Felder dieses Klassentyps ohne Warnung überspringt, obwohl Unity eine Klasse mit `[Serializable]` weiterhin im Inspector anzeigt. Zusätzlicher Laufzeitzustand sollte im Behaviour gehalten werden. Methoden, `static`-Felder und `const`-Felder sind zulässig (siehe [Serialisierung](../serialization.md#your-own-classes-and-structs)).

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

[Serializable, WasmSerialized]
public partial class Checkpoint
{
    public int index;
    public Vector3 position;
}

public partial class Track : WasmBehaviour
{
    public Checkpoint[] checkpoints;                // saved: Checkpoint is partial and marked
    [SerializeField] private float lapRecord;       // private, opted in by [SerializeField]
    [WasmSerialized] private int bestLapIndex;      // private, opted in by [WasmSerialized]
    [NonWasmSerialized] public float debugTimer;    // public, left out

#if !CVR_SCRIPTING_ENVIRONMENT
    [TextArea]
#endif
    public string notes;                            // [TextArea] exists only in Unity, so guard it

    [ExternallyVisible]
    public void OnResetPressed()                    // wired to a Button's onClick in the inspector
    {
        bestLapIndex = 0;
        lapRecord = 0f;
    }
}
```

### `[ExternallyVisible]` [#externallyvisible]

Das Attribut ist für alle Methoden erforderlich, die ein UnityEvent aufruft. Dazu zählen persistente Listener von `Button.onClick`, `Toggle.onValueChanged`, `Slider.onValueChanged` und anderen UnityEvents im Inhalt. Beim Build leitet das CCK solche Listener unabhängig vom Attribut auf einen Methodenaufruf anhand des Namens um. Im Spiel lassen sich jedoch nur Methoden mit dem Attribut anhand ihres Namens finden. Fehlt das Attribut, erscheint die Schaltfläche im Inspector korrekt verknüpft, bleibt beim Betätigen aber ohne Wirkung und erzeugt keine Fehlermeldung. Die zulässigen Argumenttypen der Methoden sind unter [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) aufgeführt.

Für Unity-Nachrichten (`Start`, `Update`, `OnTriggerEnter` und weitere), CVR-Ereignisse (`OnPlayerJoined`, `OnInputReady` und weitere), registrierte Delegates wie `Networking.OnReceiveMessage` und Aufrufe zwischen eigenen Behaviours ist das Attribut nicht erforderlich.

### `[WasmRuntimeInitializeOnLoadMethod]` [#wasmruntimeinitializeonloadmethod]

In der Unity-Fassung der CCK-API ist das Attribut als Platzhalter deklariert und wird nirgends ausgewertet. Da es in der API für den WASM-Build fehlt, scheitert der Build eines Skripts mit diesem Attribut am Compilerfehler CS0246.

## Unity-Attribute [#unity-attributes]

| Attribut | Wirkung im WASM-Skript |
| --- | --- |
| `[SerializeField]` | Zeigt ein privates Feld im Inspector an und speichert seinen Wert wie `[WasmSerialized]` |
| `[Serializable]` | Zeigt die eigene Klasse im Inspector an und ermöglicht mit `partial` die Speicherung ihrer Werte (siehe oben) |
| `[NonSerialized]` | Schließt ein öffentliches Feld wie `[NonWasmSerialized]` von der Speicherung aus |
| `[Header]`, `[Tooltip]`, `[Range]`, `[Space]`, `[ColorUsage]`, `[HideInInspector]`, `[RequireComponent]` | Der Build gelingt, und die Attribute wirken nur im Unity-Editor. Ein öffentliches Feld mit `[HideInInspector]` wird weiterhin mit dem von Unity gespeicherten Wert übernommen |
| `[TextArea]`, `[Multiline]`, `[Min]`, `[FormerlySerializedAs]`, `[ContextMenu]` | Existieren nur in Unity und führen deshalb zu einem Build-Fehler. Die Attribute müssen wie im Beispiel innerhalb von `#if !CVR_SCRIPTING_ENVIRONMENT` stehen |
| `[RuntimeInitializeOnLoadMethod]`, `[Preserve]` | Fehlen in der API für den WASM-Build und verursachen daher einen Build-Fehler. Die Attribute blieben ohnehin ohne Wirkung |
| `[DefaultExecutionOrder]` | Der Build gelingt, das Attribut hat jedoch im Spiel keine Wirkung. Alle Behaviours erhalten dieselbe Ausführungspriorität, und für die Behaviours desselben Inhalts ist untereinander keine feste Reihenfolge vorgegeben |
| `[DllImport]` | Der Build gelingt, im Spiel lässt sich jedoch kein nativer Code laden. Beim Methodenaufruf tritt eine `PlatformNotSupportedException` auf (`Lazy PInvoke resolution is not supported when targeting WebAssembly.`) |

Wenn ein Behaviour vor einem anderen ausgeführt werden muss, lässt sich die Reihenfolge durch einen direkten Aufruf festlegen. Dazu ruft `Update` des ersten Behaviours eine Methode des zweiten auf.

## Verwandte Themen [#related]

Die Seite zur [Serialisierung](../serialization.md) beschreibt, welche Werte zu welchem Zeitpunkt gespeichert werden. Die [Umleitung von Unity-Ereignissen](../unity-events-rewiring.md) erläutert, warum `[ExternallyVisible]` erforderlich ist. Der Leitfaden zur [Skripterstellung](../authoring.md) ordnet die Attribute in den Entwicklungsablauf ein.
