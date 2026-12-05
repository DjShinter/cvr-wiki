---
title: Umleitung von Unity-Ereignissen
description: Wie das CCK beim Build persistente UnityEvent-Aufrufe umleitet, damit Buttons, Toggles und Slider Methoden in WASM-Behaviours aufrufen können.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Wenn du im Inspector einen Button mit einem Skript verknüpfst, speichert Unitys `UnityEvent` die Verknüpfung als persistenten Aufruf. Solche Aufrufe nutzt Unity etwa für `Button.onClick`, `Slider.onValueChanged` und CCK-Trigger. Die serialisierten Daten verweisen auf ein bestimmtes `Object` und einen Methodennamen. Beim Build ersetzt das CCK jedes `WasmBehaviour` und leitet alle persistenten Aufrufe um, die darauf zeigen. Als Ziel trägt es das neue `WasmRuntimeBehaviour` ein. An die Stelle der Zielmethode tritt eine von mehreren Weiterleitungsmethoden, die die WASM-Methode anhand ihres Namens aufrufen.

## Zuordnung der Aufrufe

`WasmBuildProcessor.RewireMap` legt fest, welche Methoden und Felder das CCK bei der Umleitung verwendet.

| Ursprünglicher Argumenttyp (`m_Mode`) | Setter | Triggermethode | Serialisiertes Argumentfeld |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Die Werte von `m_Mode` stammen aus Unitys `PersistentListenerMode`.

| Wert | Name | Aktion |
| --- | --- | --- |
| 0 | EventDefined | Verwendet den generischen Argumenttyp des Ereignisses. Das CCK trägt den passenden Setter und die Triggermethode ein. Bei einem Ereignis ohne Argument trägt es nur `TriggerScriptEvent` ein. |
| 1 | Void | Ohne Argument. Das CCK trägt nur den Aufruf `TriggerScriptEvent("MethodName")` ein. |
| 2 | Object | Das CCK trägt `set__InternalEventObjectArg` + `TriggerScriptEventObject` ein. |
| 3 | Int | `set__InternalEventIntArg` + `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` + `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` + `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` + `TriggerScriptEventBool`. |

## Ablauf mit zwei Aufrufen

Bei jedem Modus mit Argument macht der Build-Prozessor aus dem einzelnen serialisierten Aufruf zwei aufeinanderfolgende Aufrufe.

1. Der Setter `set__InternalEventXxxArg(value)` speichert das fest eingetragene oder vom Ereignis gelieferte Argument im Laufzeit-Behaviour.
2. Die Triggermethode `TriggerScriptEventXxx("MethodName")` leitet den Aufruf an den Gast weiter. Der Gast liest das gespeicherte Argument aus und ruft die Zielmethode auf.

Der Modus des Setters gibt den ursprünglichen Argumenttyp an (2 bis 6). Die Triggermethode verwendet immer Modus `5` (String), weil ihr serialisiertes Argument der Methodenname als Zeichenkette ist.

## Fest eingetragene und vom Ereignis gelieferte Argumente

Ein fest eingetragenes Argument steckt bereits im serialisierten persistenten Aufruf, etwa wenn du für ein Integer-Ereignis im Inspector `42` eingibst. Dann gilt `isHardcoded = true` und der Setter erhält genau diesen Wert.

Ein vom Ereignis geliefertes Argument entsteht erst beim Aufruf zur Laufzeit. Ein Beispiel ist der aktuelle Wert, den `Slider.onValueChanged(float)` übergibt. Hier gilt `isHardcoded = false`. Beim Build setzt das CCK das Argumentfeld des Setters auf den Nullwert, und die Laufzeitumgebung trägt den Wert beim Aufruf ein.

## `m_TargetAssemblyTypeName`

Bei jedem umgeleiteten Aufruf setzt das CCK dieses Feld auf `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, den vollständigen Namen des Hosttyps für das Laufzeit-Behaviour. Damit findet Unity die Methode zur Laufzeit per Reflection, auch wenn das ursprüngliche MonoScript inzwischen fehlt.

## Warum du `[ExternallyVisible]` brauchst

Das Attribut `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) gibt eine Methode für Aufrufe von außerhalb des WASM-Moduls frei. Der Host ruft sie dann über `TriggerScriptEvent(methodName)` auf. Seit Preview.11-WASM kann der Host nur so eine Methode anhand ihres Namens aufrufen.

Jede Methode, die du mit einem persistenten UnityEvent-Listener verknüpfst, muss deshalb `public` sein und `[ExternallyVisible]` tragen. Das gilt etwa für Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, Animationsereignisse und CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Welche Methoden das Attribut brauchen

Jede Methode, auf die ein persistenter UnityEvent-Listener verweist, braucht das Attribut. Das gilt auch für Listener ohne Argumente wie `UnityEngine.UI.Button.onClick`. Dasselbe gilt für jede Methode, die der Host anhand ihres Namens aufruft. Dazu gehören Methodenaufrufe von `CVRInteractable`, `CVRPointer`-Ereignisse, die über `TriggerScriptEvent` laufen, und Rückrufe für Animationsereignisse.

### Welche Methoden ohne Attribut auskommen

Unity-Lebenszyklusmethoden (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` sowie die Familien `OnTrigger*` und `OnCollision*`) kommen ohne das Attribut aus. `WasmBuildProcessor.ScanForUnityEvents` findet sie anhand der Namen im Enum. Spielereignisse (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) findet `ScanForGameEvents` auf dieselbe Weise. Das gilt auch für `OnInstanceOwnerChange`. Da `Networking.GetInstanceOwner()` im aktuellen Spielbuild keinen tatsächlichen Spieler zurückgibt, brauchst du eine andere Methode, um den zuständigen Spieler zu bestimmen. Unter [Netzwerk](networking.md#authority-patterns) findest du ein Vorgehen dafür.

Auch bei Delegate-Abonnements wie `Networking.OnReceiveMessage += HandleMessage` kannst du das Attribut weglassen. Der Host nutzt den Delegate-Zeiger direkt und muss den Methodennamen daher in keinem Dispatcher nachschlagen. Direkte Aufrufe zwischen Behaviours in derselben VM (`other.RunMethod()`) bleiben in C# und laufen vollständig auf der Gastseite.

### Was bei fehlendem Attribut passiert

Fehlt das Attribut an der Zielmethode eines UnityEvent-Aufrufs, melden weder der Editor noch der Build einen Fehler. Das CCK ersetzt den Listener wie gewohnt durch `TriggerScriptEvent("YourMethod")`. Die CCK-Toolchain erzeugt jedoch im Dispatcher auf der Gastseite keinen Eintrag für diesen Namen. Im Inspector sieht der Button korrekt verknüpft aus, aber beim Anklicken wird dein Code nicht ausgeführt.

## Unterstützte Signaturen

Das CCK kann nur Aufrufe mit höchstens einem Argument umleiten.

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

Unity erlaubt für persistente Aufrufe nur Zielmethoden mit höchstens einem Argument. Wenn deine Methode mehrere Argumente braucht, ruf sie aus einem Ereignishandler auf, der die Nutzdaten als einzelnes Argument entgegennimmt.

## Einbindung in den Build-Ablauf

In `WasmBuildProcessor.BuildScripts` läuft die Umleitung als letzter von drei Schritten.

1. `WasmBehaviour` durch `WasmRuntimeBehaviour` ersetzen und die Zuordnung der Instanz-IDs speichern.
2. Mit `RemapWasmBehaviourReferences(...)` alle serialisierten Objektreferenzen vom alten Behaviour auf das neue Laufzeit-Behaviour umstellen.
3. Mit `RewireUnityEvents(...)` jede Komponente rekursiv nach `SerializedProperty`-Einträgen vom Typ `PersistentCall` durchsuchen. Einträge, die auf eine ersetzte Instanz-ID zeigen, nach der Tabelle oben umleiten.

## Logmeldungen beim Build

Der Build-Prozessor protokolliert jede Umleitung, etwa mit diesen Zeilen.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Wenn du vermutest, dass ein persistenter Aufruf beim Build unverändert geblieben ist, such nach dem CCK-Build in der Unity-Konsole nach den Zeilen für seine Zielmethode.

## Was du vermeiden solltest

Dynamische Listener wie `UnityEvent.AddListener(lambda)` existieren nur in der C#-Laufzeit. Das WASM-Laufzeit-Behaviour kann sie daher nicht umleiten. Richte persistente Aufrufe im Inspector ein oder implementiere die Ereigniszustellung im Gast selbst. Die Umleitung von UI-Aufrufen unterstützt höchstens ein Argument. Sie ist auf die in der Tabelle aufgeführten primitiven Typen und `Object` beschränkt, die Unity für persistente Aufrufe serialisieren kann. Ein eigener Struct als Argument wird beispielsweise nicht unterstützt.

## Quelle

| Typ | Aufgabe |
| --- | --- |
| `WasmBuildProcessor` | Enthält `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` und das Dictionary `RewireMap`, das jedem Modus seinen Setter und seine Triggermethode zuordnet. |
| `WasmRuntimeBehaviour` | Enthält die Setter für `_InternalEventXxxArg` und die Weiterleitungsmethoden `TriggerScriptEvent` und `TriggerScriptEvent{String,Int,Float,Bool,Object}`, auf die das CCK die Aufrufe umleitet. |
| `WasmScripting.ExternallyVisibleAttribute` | Das Attribut, nach dem der Dispatcher auf der Gastseite sucht. |

## Weiterführende Seiten

Unter [Ereignisse](events.md) findest du die Unity- und Spielereignisse, die der Build-Prozessor über eine eigene Suche erkennt. Der [Laufzeitzyklus](runtime-lifecycle.md) beschreibt die Exporte `scripting_call_trigger_script_event*`, die diese Aufrufe entgegennehmen. Unter [Skripte schreiben](authoring.md) findest du die empfohlenen Methodensignaturen für dein Behaviour.
