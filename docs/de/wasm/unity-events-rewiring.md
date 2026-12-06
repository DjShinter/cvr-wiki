---
title: Umleitung von Unity-Ereignissen
description: Wie das CCK beim Build persistente UnityEvent-Aufrufe umleitet, damit Schaltflächen, Toggles und Schieberegler Methoden von WASM-Behaviours aufrufen können.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Wird im Inspector eine Schaltfläche mit einem Skript verknüpft, speichert Unitys `UnityEvent` die Verknüpfung als persistenten Aufruf, wie er etwa bei `Button.onClick`, `Slider.onValueChanged` und CCK-Triggern zum Einsatz kommt. In den serialisierten Daten stehen ein Verweis auf das konkrete `Object` und der Name der Zielmethode.

Da das CCK beim Build jedes `WasmBehaviour` ersetzt, leitet es auch alle persistenten Aufrufe um, die darauf verweisen. Als neues Ziel dient das ersetzende `WasmRuntimeBehaviour`. An die Stelle der ursprünglichen Methode tritt eine von mehreren fest vorgegebenen Weiterleitungsmethoden, die den Aufruf anhand des Methodennamens an das WASM-Modul übergeben.

## Zuordnung nach Argumenttyp [#the-rewrite-map]

`WasmBuildProcessor.RewireMap` bestimmt, welche Methoden und welches serialisierte Argumentfeld das CCK für den jeweiligen Argumenttyp verwendet.

| Argumenttyp des ursprünglichen Aufrufs (`m_Mode`) | Setter | Triggermethode | Serialisiertes Argumentfeld |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Die Werte für `m_Mode` entsprechen den Einträgen in Unitys Enum `PersistentListenerMode`.

| Wert | Name | Umleitung |
| --- | --- | --- |
| 0 | EventDefined | Der generische Argumenttyp des Ereignisses bestimmt das Paar aus Setter und Triggermethode. Hat das Ereignis kein Argument, genügt ein Aufruf von `TriggerScriptEvent` ohne Ereignisargument. |
| 1 | Void | Für den Modus ohne Argument wird ein einzelner Aufruf von `TriggerScriptEvent("MethodName")` eingetragen. |
| 2 | Object | Der Aufruf wird durch `set__InternalEventObjectArg` + `TriggerScriptEventObject` ersetzt. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Umleitung mit zwei Aufrufen [#the-two-call-pattern]

In jedem Modus mit Argument ersetzt der Build-Prozessor den einzelnen serialisierten Aufruf durch zwei unmittelbar aufeinanderfolgende Aufrufe.

1. Das fest eingetragene oder vom Ereignis gelieferte Argument mit dem Setter `set__InternalEventXxxArg(value)` im Laufzeit-Behaviour speichern.
2. Den Aufruf mit der Triggermethode `TriggerScriptEventXxx("MethodName")` an den Gast weiterleiten, der das gespeicherte Argument ausliest und damit die Zielmethode aufruft.

Der Modus des Setter-Aufrufs entspricht dem ursprünglichen Argumenttyp (2 bis 6). Der Aufruf der Triggermethode hat immer den Modus `5` (String), weil sein serialisiertes Argument der Methodenname als Zeichenkette ist.

## Fest eingetragene und vom Ereignis gelieferte Argumente [#hardcoded-vs-event-defined-arguments]

Wird im Inspector beispielsweise für ein Int-Ereignis der Wert `42` eingetragen, gehört dieser Wert zum serialisierten persistenten Aufruf. In diesem Fall gilt `isHardcoded = true`, und der Setter erhält den eingetragenen Wert.

Ein vom Ereignis geliefertes Argument wird erst beim Aufruf zur Laufzeit übergeben, etwa wenn `Slider.onValueChanged(float)` den aktuellen Wert liefert. Dann gilt `isHardcoded = false`, sodass das CCK beim Build das Argumentfeld des Setters auf den Nullwert setzt und die Laufzeitumgebung beim Aufruf den tatsächlichen Wert einträgt.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

Bei jedem umgeleiteten Aufruf setzt das CCK dieses Feld auf `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, den vollständigen Namen des Laufzeit-Behaviours auf der Hostseite einschließlich seiner Assembly. So kann Unity die Methode zur Laufzeit per Reflection auflösen, auch wenn das ursprüngliche MonoScript nicht mehr vorhanden ist.

## Erforderliches Attribut `[ExternallyVisible]` [#externallyvisible-is-required]

Das Attribut `WasmScripting.ExternallyVisibleAttribute` gibt eine Methode für Aufrufe von außerhalb des WASM-Moduls frei. Seit Preview.11-WASM ist `WasmScripting.ExternallyVisibleAttribute` die einzige Möglichkeit, eine Methode für den namensbasierten Aufruf durch den Host freizugeben. Der Host verwendet dafür `TriggerScriptEvent(methodName)`.

Deshalb muss jede Methode, auf die ein persistenter UnityEvent-Listener verweist, als `public` deklariert sein und `[ExternallyVisible]` tragen. Dazu zählen beispielsweise Methoden für Button.onClick, Toggle.onValueChanged und Slider.onValueChanged sowie für Animationsereignisse und CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Methoden mit Attributpflicht [#what-needs-the-attribute]

Das Attribut ist für alle Zielmethoden persistenter UnityEvent-Listener erforderlich, auch wenn das Ereignis wie bei `UnityEngine.UI.Button.onClick` keine Argumente liefert. Dasselbe gilt für alle Methoden, die der Host anhand ihres Namens aufruft, etwa für Methodenaufrufe von `CVRInteractable`, Ereignisse des `CVRPointer`, die über `TriggerScriptEvent` weitergeleitet werden, und Callbacks für Animationsereignisse.

### Methoden ohne Attributpflicht [#what-doesnt]

Für Unity-Lebenszyklusmethoden (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` sowie die Familien `OnTrigger*` und `OnCollision*`) ist das Attribut entbehrlich, weil `WasmBuildProcessor.ScanForUnityEvents` sie anhand der Namen im Enum erkennt. Die Spielereignisse (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) findet `ScanForGameEvents` auf dieselbe Weise. Auch `OnInstanceOwnerChange` wird erkannt. Da `Networking.GetInstanceOwner()` im aktuellen Spiel-Build jedoch keinen tatsächlichen Spieler zurückgibt, eignet sich der Instanzbesitzer nicht dazu, die Zuständigkeit festzulegen. Ein funktionierendes Verfahren beschreibt [Netzwerk](networking.md#authority-patterns).

Auch bei Delegate-Abonnements wie `Networking.OnReceiveMessage += HandleMessage` entfällt das Attribut, weil der Host die Methode über den Delegate-Zeiger aufruft und ihren Namen daher nicht im Dispatcher nachschlagen muss. Direkte Aufrufe zwischen Behaviours in derselben VM (`other.RunMethod()`) benötigen das Attribut ebenfalls nicht, da es sich um C#-Aufrufe handelt, die vollständig auf der Gastseite bleiben.

### Warum bleibt der Aufruf ohne Fehlermeldung wirkungslos? [#failure-mode]

Fehlt der Zielmethode eines UnityEvent-Aufrufs das Attribut, wird weder im Editor noch beim Build ein Fehler gemeldet. Das CCK ersetzt den Listener weiterhin durch `TriggerScriptEvent("YourMethod")`. Da der von der CCK-Toolchain erzeugte Dispatcher auf der Gastseite für diesen Methodennamen keinen Eintrag enthält, bleibt der Aufruf zur Laufzeit ohne Wirkung. Die Schaltfläche erscheint im Inspector also korrekt verknüpft, führt beim Anklicken aber keinen Skriptcode aus.

## Unterstützte Methodensignaturen [#supported-signatures]

Umleiten lassen sich nur Aufrufe von Methoden mit höchstens einem Argument.

```csharp
public partial class Panel : WasmBehaviour
{
    public void OnButtonClicked()             { }   // Void mode
    public void OnSliderChanged(float v)      { }   // Float mode
    public void OnNameEntered(string name)    { }   // String mode
    public void OnToggled(bool on)            { }   // Bool mode
    public void OnCountSet(int n)             { }   // Int mode
    public void OnObjectPicked(UnityEngine.Object o) { }  // Object mode
}
```

Da Unity für persistente Aufrufe grundsätzlich höchstens ein Argument zulässt, lässt sich eine Methode mit mehreren Argumenten über einen Ereignishandler aufrufen, der die Nutzdaten gebündelt als ein einziges Argument entgegennimmt.

## Umleitung im Build-Ablauf [#integration-in-the-build-flow]

In `WasmBuildProcessor.BuildScripts` bildet die Umleitung den letzten von drei Schritten.

1. `WasmBehaviour` durch `WasmRuntimeBehaviour` ersetzen und die Zuordnung der bisherigen Instanz-ID zur neuen speichern.
2. Mit `RemapWasmBehaviourReferences(...)` alle serialisierten Objektreferenzen, die auf das alte Behaviour zeigen, auf das neue Laufzeit-Behaviour umstellen.
3. Mit `RewireUnityEvents(...)` jede Komponente rekursiv nach `SerializedProperty`-Einträgen vom Typ `PersistentCall` durchsuchen und Einträge, die auf eine ersetzte Instanz-ID verweisen, nach der obigen Tabelle umleiten.

## Protokollierung beim Build [#debug-logging]

Zu jeder Umleitung schreibt der Build-Prozessor Logzeilen nach dem folgenden Muster.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Besteht der Verdacht, dass ein persistenter Aufruf beim CCK-Build unverändert geblieben ist, lässt sich die Umleitung anhand der Logzeilen für die Zielmethode in der Unity-Konsole prüfen.

## Grenzen der Umleitung [#what-to-avoid]

Dynamische Listener wie `UnityEvent.AddListener(lambda)` zählen nicht zu den persistenten Aufrufen, weil es sie nur zur C#-Laufzeit gibt. Da das WASM-Laufzeit-Behaviour dafür kein Gegenstück bietet, kommen persistente Aufrufe aus dem Inspector oder eine eigene Ereigniszustellung im Gast infrage. Die Umleitung unterstützt bei Aufrufen aus der Oberfläche weder Methoden mit mehreren Argumenten noch Argumenttypen, die Unity nicht serialisieren kann, etwa einen eigenen Struct. Die Tabelle führt alle fünf unterstützten Argumenttypen auf, die Unity serialisieren kann. Dazu gehören vier primitive Typen und `Object`.

## Beteiligte Typen [#source]

| Typ | Aufgabe |
| --- | --- |
| `WasmBuildProcessor` | Enthält `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget` und `RewireEventDefinedTarget`. Das Dictionary `RewireMap` ordnet jedem Modus den passenden Setter und die passende Triggermethode zu. |
| `WasmRuntimeBehaviour` | Stellt die Setter für `_InternalEventXxxArg` und die Weiterleitungsmethoden `TriggerScriptEvent` und `TriggerScriptEvent{String,Int,Float,Bool,Object}` bereit, auf die das CCK die Aufrufe umleitet. |
| `WasmScripting.ExternallyVisibleAttribute` | Attribut, das der Dispatcher auf der Gastseite zur Erkennung der freigegebenen Methoden auswertet. |

## Verwandte Themen [#related]

Die unter [Ereignisse](events.md) aufgeführten Unity- und Spielereignisse erkennt der Build-Prozessor in einem eigenen Suchlauf. Der [Laufzeitzyklus](runtime-lifecycle.md) beschreibt die Gastexporte `scripting_call_trigger_script_event*` für umgeleitete Aufrufe. Die empfohlenen Methodensignaturen für Behaviours stehen unter [WASM-Skripterstellung](authoring.md).
