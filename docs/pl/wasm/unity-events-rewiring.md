---
title: Przepinanie zdarzeń Unity
description: Jak CCK podczas kompilacji przepina trwałe wywołania zdarzeń Unity, żeby przyciski, przełączniki i suwaki interfejsu mogły wywoływać metody komponentów WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Kiedy w panelu Inspector podpinasz przycisk do skryptu, Unity zapisuje to powiązanie jako „trwałe wywołanie” zdarzenia `UnityEvent`. Z tego mechanizmu korzystają między innymi `Button.onClick`, `Slider.onValueChanged` i wyzwalacze CCK. Trwałe wywołanie zawiera zserializowane dane wskazujące konkretny obiekt `Object` i nazwę metody. Podczas kompilacji CCK zastępuje każdy `WasmBehaviour` i przepina wszystkie trwałe wywołania, które na niego wskazują. Obiektem docelowym staje się zastępczy `WasmRuntimeBehaviour`. Metodę zastępuje jedna z ustalonego zestawu funkcji pośredniczących, które wywołują metody WASM według nazwy.

## Mapa przepinania

O sposobie przepięcia decyduje `WasmBuildProcessor.RewireMap`.

| Pierwotny typ argumentu (`m_Mode`) | Metoda zapisu argumentu | Metoda wyzwalająca | Pole zserializowanego argumentu |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Wartości `m_Mode` pochodzą z typu wyliczeniowego Unity `PersistentListenerMode`.

| Wartość | Nazwa | Akcja |
| --- | --- | --- |
| 0 | EventDefined | Używa typu argumentu określonego przez parametr generyczny zdarzenia. CCK dobiera parę metod zapisu i wyzwalania, a przy braku argumentu używa `TriggerScriptEvent` do wywołania metody bez argumentu. |
| 1 | Void | Bez argumentu. CCK zastępuje wywołanie pojedynczym `TriggerScriptEvent("MethodName")`. |
| 2 | Object | CCK zastępuje wywołanie parą `set__InternalEventObjectArg` i `TriggerScriptEventObject`. |
| 3 | Int | `set__InternalEventIntArg` i `TriggerScriptEventInt`. |
| 4 | Float | `set__InternalEventFloatArg` i `TriggerScriptEventFloat`. |
| 5 | String | `set__InternalEventStringArg` i `TriggerScriptEventString`. |
| 6 | Bool | `set__InternalEventBoolArg` i `TriggerScriptEventBool`. |

## Schemat dwóch wywołań

W każdym trybie z argumentem moduł kompilacji zastępuje jedno zserializowane wywołanie dwoma kolejnymi wywołaniami.

1. Metoda zapisu `set__InternalEventXxxArg(value)` zapisuje w komponencie wykonawczym argument wpisany na stałe lub przekazany przez zdarzenie.
2. Metoda wyzwalająca `TriggerScriptEventXxx("MethodName")` przekazuje wywołanie do modułu WASM. Moduł pobiera zapisany argument i wywołuje swoją metodę.

Tryb wywołania metody zapisu określa pierwotny typ argumentu (od 2 do 6). Metoda wyzwalająca zawsze działa w trybie `5` (String), ponieważ jej zserializowanym argumentem jest nazwa metody zapisana jako ciąg znaków.

## Argumenty wpisane na stałe i przekazywane przez zdarzenie

Argument wpisany na stałe jest częścią zserializowanego trwałego wywołania. Tak się dzieje, gdy na przykład przy zdarzeniu z argumentem całkowitym wpiszesz w panelu Inspector wartość `42`. Wtedy `isHardcoded = true`, a metoda zapisu otrzymuje wpisaną wartość.

Argument przekazywany przez zdarzenie pochodzi z wywołania podczas działania gry. Przykładem jest aktualna wartość przekazywana przez `Slider.onValueChanged(float)`. Wtedy `isHardcoded = false`. Podczas kompilacji CCK zeruje pole argumentu metody zapisu, a środowisko uruchomieniowe uzupełnia je podczas wywołania.

## `m_TargetAssemblyTypeName`

W każdym przepiętym wywołaniu to pole przyjmuje wartość `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, czyli pełną nazwę typu komponentu wykonawczego po stronie hosta. Dzięki niej Unity podczas działania gry odnajduje metodę za pomocą refleksji po usunięciu pierwotnego MonoScript.

## Wymagany atrybut `[ExternallyVisible]`

Atrybut `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) oznacza metodę, którą host może wywołać spoza modułu WASM przez `TriggerScriptEvent(methodName)`. Od wersji Preview.11-WASM host może wywoływać metody według nazwy wyłącznie w ten sposób.

Każda metoda, którą podpinasz na stałe do UnityEvent (Button.onClick, Toggle.onValueChanged, Slider.onValueChanged, zdarzenia animacji, CVRInteractable i podobne), musi więc być `public` i mieć atrybut `[ExternallyVisible]`.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Kiedy dodać atrybut

Dodaj go do każdej metody wskazanej przez trwałe wywołanie UnityEvent, także przy zdarzeniach bez argumentów takich jak `UnityEngine.UI.Button.onClick`. Dodaj go też do wszystkich metod, które host wywołuje według nazwy. Dotyczy to na przykład wywołań metod w `CVRInteractable`, zdarzeń `CVRPointer` kierowanych przez `TriggerScriptEvent` i funkcji obsługi zdarzeń animacji.

### Kiedy atrybut jest zbędny

Metody cyklu życia Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` oraz rodziny `OnTrigger*` i `OnCollision*`) działają bez tego atrybutu, ponieważ `WasmBuildProcessor.ScanForUnityEvents` wyszukuje je według nazw z typu wyliczeniowego. Zdarzenia gry (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) w ten sam sposób wyszukuje metoda `ScanForGameEvents`. Wykrywa też `OnInstanceOwnerChange`, ale w bieżącej kompilacji gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza. Wzorzec ustalania, kto kontroluje stan w sieci, znajdziesz na stronie [Komunikacja sieciowa](networking.md#authority-patterns).

Atrybut jest zbędny przy subskrypcji za pomocą delegata (na przykład `Networking.OnReceiveMessage += HandleMessage`). Host wywołuje wtedy metodę przez wskaźnik delegata i pomija wyszukiwanie według nazwy. Bezpośrednie wywołania między komponentami w tej samej maszynie wirtualnej (`other.RunMethod()`) to zwykłe wywołania C# wewnątrz modułu WASM, więc też działają bez atrybutu.

### Co się dzieje bez wymaganego atrybutu

Jeśli pominiesz atrybut w metodzie podpiętej do UnityEvent, edytor i kompilator przejdą nad tym bez błędu. CCK nadal zastąpi powiązanie wywołaniem `TriggerScriptEvent("YourMethod")`, ale w wygenerowanym przez CCK mechanizmie obsługi wywołań w module WASM zabraknie wpisu dla tej nazwy. Wywołanie podczas gry nic wtedy nie zrobi i nie zgłosi błędu. Przycisk wygląda w panelu Inspector na podpięty, ale nie uruchamia twojego kodu.

## Obsługiwane sygnatury

Przepiąć możesz tylko metody przyjmujące najwyżej jeden argument.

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

Trwałe wywołania Unity mogą wskazywać tylko metody z co najwyżej jednym argumentem. Jeśli potrzebujesz przekazać kilka wartości, opakuj je w jeden argument i wywołaj właściwą metodę z funkcji obsługi zdarzenia.

## Miejsce w procesie kompilacji

Przepinanie to ostatni z trzech kroków w `WasmBuildProcessor.BuildScripts`.

1. Zastępuje `WasmBehaviour` przez `WasmRuntimeBehaviour` i zapamiętuje powiązania identyfikatorów instancji.
2. `RemapWasmBehaviourReferences(...)` przekierowuje wszystkie zserializowane odwołania do starego komponentu na nowy komponent wykonawczy.
3. `RewireUnityEvents(...)` rekurencyjnie przeszukuje każdy obiekt typu Component pod kątem wpisów `SerializedProperty` typu `PersistentCall`. Znajduje wpisy wskazujące na identyfikator zastąpionej instancji i przepina je zgodnie z powyższą tabelą.

## Logi diagnostyczne

Moduł kompilacji zapisuje każde przepięcie w logu. Wpisy wyglądają tak.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Jeśli podejrzewasz, że trwałe wywołanie nie zostało przepięte, po kompilacji w CCK poszukaj odpowiadających mu wpisów w konsoli Unity.

## Czego unikać

Powiązania dodane dynamicznie przez `UnityEvent.AddListener(lambda)` istnieją tylko w środowisku uruchomieniowym C#. Komponent wykonawczy WASM nie ma ich odpowiednika, więc ustaw trwałe wywołania w panelu Inspector albo napisz własny mechanizm obsługi zdarzeń w module WASM. Przepinanie obejmuje tylko metody interfejsu z co najwyżej jednym argumentem. Tabela przepinania obsługuje wyłącznie pięć typów prostych obsługiwanych przez serializację Unity oraz `Object`, więc nie użyjesz argumentu typu, którego Unity nie serializuje, na przykład własnej struktury.

## Źródło

| Typ | Rola |
| --- | --- |
| `WasmBuildProcessor` | `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget`, `RewireEventDefinedTarget` oraz słownik `RewireMap`, który przypisuje każdemu trybowi parę metod zapisu i wyzwalania. |
| `WasmRuntimeBehaviour` | Metody zapisu `_InternalEventXxxArg` oraz funkcje pośredniczące `TriggerScriptEvent` i `TriggerScriptEvent{String,Int,Float,Bool,Object}`, na które wskazują przepięte wywołania. |
| `WasmScripting.ExternallyVisibleAttribute` | Atrybut używany przy obsłudze wywołań w module WASM. |

## Powiązane strony

Na stronie [Zdarzenia](events.md) znajdziesz listę zdarzeń Unity i gry, które moduł kompilacji wykrywa niezależnie od przepinania. [Cykl życia skryptu](runtime-lifecycle.md) opisuje eksporty `scripting_call_trigger_script_event*`, które odbierają te wywołania. Zalecane sygnatury metod komponentu znajdziesz na stronie [Pisanie skryptów](authoring.md).
