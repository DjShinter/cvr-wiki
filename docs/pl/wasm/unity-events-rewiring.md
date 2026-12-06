---
title: Przepinanie wywołań zdarzeń Unity
description: Mechanizm, dzięki któremu CCK podczas budowania kieruje trwałe wywołania zdarzeń Unity z przycisków, przełączników i suwaków do metod skryptów WASM.
tags: [wasm, unity-events]
source: "WasmBuildProcessor (Assembly-CSharp-Editor.dll)"
sourceHash: "7343b063ca07"
---

Gdy przycisk zostanie powiązany ze skryptem w panelu Inspector, mechanizm `UnityEvent`, z którego korzystają między innymi `Button.onClick`, `Slider.onValueChanged` i wyzwalacze CCK, zapisuje to powiązanie jako trwałe wywołanie. W zserializowanych danych takiego wywołania znajdują się odwołanie do konkretnej instancji typu `Object` oraz nazwa metody. Ponieważ podczas budowania CCK zastępuje każdy komponent `WasmBehaviour`, przepina też wszystkie trwałe wywołania kierowane do tych komponentów. Nowym celem wywołania jest komponent `WasmRuntimeBehaviour`, a w miejsce pierwotnej metody CCK podstawia jedną z ustalonego zestawu funkcji pośredniczących, które wywołują metody modułu WASM po nazwie.

## Mapa przepinania wywołań [#the-rewrite-map]

Reguły przepinania określa `WasmBuildProcessor.RewireMap`.

| Pierwotny typ argumentu (`m_Mode`) | Metoda zapisu argumentu | Metoda wyzwalająca | Pole z zapisanym argumentem |
| --- | --- | --- | --- |
| `UnityEngine.Object` | `set__InternalEventObjectArg` | `TriggerScriptEventObject` | `m_ObjectArgument` |
| `int` | `set__InternalEventIntArg` | `TriggerScriptEventInt` | `m_IntArgument` |
| `float` | `set__InternalEventFloatArg` | `TriggerScriptEventFloat` | `m_FloatArgument` |
| `string` | `set__InternalEventStringArg` | `TriggerScriptEventString` | `m_StringArgument` |
| `bool` | `set__InternalEventBoolArg` | `TriggerScriptEventBool` | `m_BoolArgument` |

Pole `m_Mode` przyjmuje wartości z typu wyliczeniowego Unity `PersistentListenerMode`.

| Wartość | Nazwa | Sposób przepięcia |
| --- | --- | --- |
| 0 | EventDefined | CCK dobiera metodę zapisu argumentu i metodę wyzwalającą według parametru typu zdarzenia, a gdy zdarzenie nie przekazuje argumentu, używa wariantu `TriggerScriptEvent` do wywołań bez argumentu. |
| 1 | Void | Wywołanie nie ma argumentu, więc CCK zastępuje je pojedynczym wywołaniem `TriggerScriptEvent("MethodName")`. |
| 2 | Object | CCK zastępuje wywołanie parą metod `set__InternalEventObjectArg` i `TriggerScriptEventObject`. |
| 3 | Int | Para metod `set__InternalEventIntArg` i `TriggerScriptEventInt`. |
| 4 | Float | Para metod `set__InternalEventFloatArg` i `TriggerScriptEventFloat`. |
| 5 | String | Para metod `set__InternalEventStringArg` i `TriggerScriptEventString`. |
| 6 | Bool | Para metod `set__InternalEventBoolArg` i `TriggerScriptEventBool`. |

## Zapis argumentu i wywołanie metody [#the-two-call-pattern]

Jeśli tryb przewiduje argument, procesor budowania zastępuje jedno zserializowane wywołanie sekwencją dwóch operacji.

1. Zapisz w komponencie skryptu argument wpisany na stałe lub przekazany przez zdarzenie za pomocą metody `set__InternalEventXxxArg(value)`.
2. Wywołaj metodę `TriggerScriptEventXxx("MethodName")`, która przekazuje wywołanie do modułu WASM. Moduł pobiera zapisany argument i wywołuje wskazaną metodę.

Tryb wywołania metody zapisu (od 2 do 6) wskazuje pierwotny typ argumentu. Wywołanie metody wyzwalającej ma zawsze tryb `5` (String), ponieważ zawiera zserializowaną nazwę metody w postaci ciągu znaków.

## Argumenty wpisane na stałe i przekazywane przez zdarzenie [#hardcoded-vs-event-defined-arguments]

Wartość wpisana w panelu Inspector, na przykład `42` dla zdarzenia przyjmującego liczbę całkowitą, jest zapisywana w danych trwałego wywołania. W takim przypadku `isHardcoded = true`, a metoda zapisu otrzymuje tę samą wartość.

Jeśli argument przekazuje samo zdarzenie, wartość pojawia się dopiero przy wywołaniu w grze, tak jak w przypadku bieżącej wartości suwaka przekazywanej przez `Slider.onValueChanged(float)`. Wówczas `isHardcoded = false`, więc CCK zeruje pole argumentu metody zapisu podczas budowania, a środowisko uruchomieniowe uzupełnia je przy wywołaniu.

## `m_TargetAssemblyTypeName` [#m_targetassemblytypename]

We wszystkich przepiętych wywołaniach CCK wpisuje do tego pola wartość `"WasmScripting.WasmRuntimeBehaviour, Assembly-CSharp"`, czyli pełną nazwę typu komponentu skryptu po stronie hosta wraz z nazwą zestawu. Dzięki temu Unity może odnaleźć metodę za pomocą refleksji podczas działania gry, mimo że pierwotnego skryptu typu MonoScript już nie ma.

## Wymagany atrybut `[ExternallyVisible]` [#externallyvisible-is-required]

Atrybut `WasmScripting.ExternallyVisibleAttribute` (`WasmScripting.ExternallyVisibleAttribute`) umożliwia wywołanie metody spoza modułu WASM. Host używa w tym celu `TriggerScriptEvent(methodName)`. Od wersji Preview.11-WASM jest to jedyny sposób, w jaki host może wywołać metodę po nazwie.

Metoda trwale przypisana do zdarzenia UnityEvent musi więc być `public` i mieć atrybut `[ExternallyVisible]`. Dotyczy to między innymi zdarzeń Button.onClick, Toggle.onValueChanged i Slider.onValueChanged, zdarzeń animacji oraz wywołań z komponentu CVRInteractable.

```csharp
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible]
    public void OnButtonClicked() { /* wired to Button.onClick in inspector */ }
}
```

### Metody wymagające atrybutu [#what-needs-the-attribute]

Atrybutu wymaga każda metoda wskazana w trwałym wywołaniu UnityEvent, także w zdarzeniach bez argumentów, takich jak `UnityEngine.UI.Button.onClick`. Ta sama zasada obejmuje wszystkie metody, które host wywołuje po nazwie, w tym metody wywoływane przez komponent `CVRInteractable`, funkcje obsługi zdarzeń komponentu `CVRPointer` przekazywanych przez `TriggerScriptEvent` oraz funkcje obsługi zdarzeń animacji.

### Metody niewymagające atrybutu [#what-doesnt]

Metody cyklu życia Unity (`Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`, `OnDestroy` oraz rodziny `OnTrigger*` i `OnCollision*`) nie wymagają atrybutu, ponieważ `WasmBuildProcessor.ScanForUnityEvents` wyszukuje je po nazwach z typu wyliczeniowego. Funkcje obsługi zdarzeń gry (`OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnPropSpawned/Despawned`, `OnPlayerTriggerEnter/Stay/Exit`, `OnPlayerCollisionEnter/Stay/Exit`, `OnPropTrigger*`, `OnPropCollision*`, `OnPortalCreated/Destroyed`, `OnInstanceOwnerChange`, `OnInputReady`, `OnWorldPermissionsChanged`) w ten sam sposób znajduje metoda `ScanForGameEvents`. Choć wykrywa również `OnInstanceOwnerChange`, w bieżącym buildzie gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza. Przy wyborze gracza zarządzającego stanem w sieci zastosuj wzorzec opisany na stronie [Komunikacja sieciowa](networking.md#authority-patterns), który działa niezależnie od właściciela instancji.

Metoda zarejestrowana jako funkcja obsługi zdarzenia za pomocą delegata, na przykład w zapisie `Networking.OnReceiveMessage += HandleMessage`, również nie wymaga atrybutu, ponieważ host wywołuje ją przez wskaźnik delegata i nie wyszukuje jej po nazwie. Atrybutu nie wymagają też bezpośrednie wywołania między komponentami skryptów w tej samej maszynie wirtualnej (`other.RunMethod()`), ponieważ są to zwykłe wywołania C#, które nie przechodzą przez hosta.

### Dlaczego przycisk nie uruchamia metody skryptu? [#failure-mode]

Gdy metoda przypisana do UnityEvent nie ma atrybutu, edytor i proces budowania nie sygnalizują błędu. CCK nadal zastępuje trwałe wywołanie przez `TriggerScriptEvent("YourMethod")`, jednak w wygenerowanym przez narzędzia CCK mechanizmie przekazywania wywołań po stronie modułu WASM brakuje wpisu dla tej nazwy. W efekcie przycisk wygląda w panelu Inspector na prawidłowo powiązany, lecz w grze nie uruchamia kodu skryptu ani nie powoduje zgłoszenia błędu.

## Obsługiwane sygnatury metod [#supported-signatures]

Przepinanie obejmuje wyłącznie metody przyjmujące co najwyżej jeden argument.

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

Ograniczenie wynika z mechanizmu trwałych wywołań Unity, który nie pozwala wskazać metody z kilkoma argumentami. Zbierz potrzebne dane w jednym argumencie i wywołaj właściwą metodę z funkcji obsługi zdarzenia, która przyjmuje ten argument.

## Przepinanie w procesie budowania [#integration-in-the-build-flow]

Przepinanie jest ostatnim z trzech etapów algorytmu `WasmBuildProcessor.BuildScripts`.

1. Zastąp komponent `WasmBehaviour` komponentem `WasmRuntimeBehaviour` i zapamiętaj przyporządkowanie identyfikatorów instancji.
2. Za pomocą `RemapWasmBehaviourReferences(...)` przekieruj każde zserializowane odwołanie do poprzedniego komponentu na komponent, który go zastępuje.
3. Za pomocą `RewireUnityEvents(...)` rekurencyjnie przeszukaj każdy obiekt typu Component, aby znaleźć wpisy `SerializedProperty` typu `PersistentCall`. Przepnij wpisy wskazujące identyfikator zastąpionej instancji zgodnie z powyższą tabelą.

## Wpisy diagnostyczne w logu [#debug-logging]

Procesor budowania zapisuje dla każdego przepięcia wpisy takie jak poniższe.

```text
[RerouteUnityEvents] -> Step 1: Panel.set__InternalEventIntArg
[RerouteUnityEvents] -> Step 2: Panel.TriggerScriptEventInt("OnCountSet")
```

Aby ustalić, czy CCK przepiął konkretne trwałe wywołanie, po zakończeniu budowania w CCK odszukaj odpowiadające mu wpisy w konsoli Unity.

## Ograniczenia przepinania [#what-to-avoid]

Metody przypisane dynamicznie za pomocą `UnityEvent.AddListener(lambda)` działają tylko w środowisku uruchomieniowym C#, a mechanizm trwałych wywołań ich nie obejmuje. Komponent skryptu WASM nie ma dla nich odpowiednika, więc skonfiguruj trwałe wywołania w panelu Inspector albo zaimplementuj przekazywanie zdarzeń wewnątrz modułu WASM. W przypadku wywołań z interfejsu przepinanie nie obejmuje metod z kilkoma argumentami ani argumentów typu, którego Unity nie serializuje, na przykład własnej struktury. Mapa przepinania uwzględnia tylko pięć typów prostych obsługiwanych przez serializację Unity oraz typ `Object`.

## Typy źródłowe [#source]

| Typ | Rola |
| --- | --- |
| `WasmBuildProcessor` | Przepina wywołania za pomocą metod `RewireUnityEvents`, `RecursiveRewire`, `RewireCall`, `RewireVoidTarget` i `RewireEventDefinedTarget` oraz słownika `RewireMap`, który każdemu trybowi przypisuje metodę zapisu argumentu i metodę wyzwalającą. |
| `WasmRuntimeBehaviour` | Udostępnia metody zapisu argumentów `_InternalEventXxxArg` i funkcje pośredniczące `TriggerScriptEvent` oraz `TriggerScriptEvent{String,Int,Float,Bool,Object}`, na które CCK przepina wywołania. |
| `WasmScripting.ExternallyVisibleAttribute` | Wskazuje modułowi WASM metody, które mogą obsługiwać wywołania z zewnątrz. |

## Powiązane strony [#related]

Strona [Zdarzenia](events.md) wymienia zdarzenia Unity i gry, które procesor budowania wykrywa niezależnie od przepinania. Strona [Cykl życia skryptu](runtime-lifecycle.md) opisuje eksportowane funkcje `scripting_call_trigger_script_event*`, które odbierają te wywołania, a strona [Pisanie skryptu WASM](authoring.md) podaje zalecane sygnatury metod komponentu skryptu.
