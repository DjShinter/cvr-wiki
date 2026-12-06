---
title: "02: Licznik kliknięć"
description: Licznik w etykiecie TextMeshPro, którego wartość zwiększa przycisk podłączony do skryptu przez przepięcie trwałego wywołania zdarzenia Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Przycisk w tym przykładzie wywołuje metodę skryptu WASM, która zwiększa licznik wyświetlany w interfejsie. Trwałe wywołanie zdarzenia `UnityEngine.UI.Button.onClick` wskazuje metodę `public` z atrybutem `[ExternallyVisible]` w komponencie `ClickCounter`. CCK przepina to wywołanie podczas budowania, dzięki czemu kliknięcie dociera do modułu WASM przez `TriggerScriptEvent("OnClicked")`, a wynik pojawia się na etykiecie `TextMeshProUGUI`.

## Konfiguracja sceny (kontekst świata) [#scene-setup-world-context]

Utwórz `Canvas` renderowany w układzie współrzędnych świata. Jako obiekty podrzędne dodaj przycisk `Button` (`UnityEngine.UI.Button`) i etykietę `TextMeshProUGUI` do wyświetlania wartości licznika. Jeśli licznik ma mieć opcję zerowania, dodaj drugi `Button`.

Na obiekcie GameObject umieść komponent `ClickCounter`, a do pola `Display` przeciągnij etykietę licznika. Na liście **OnClick ()** przycisku wskaż komponent `ClickCounter` i wybierz metodę `OnClicked`, a dla opcjonalnego przycisku zerowania wybierz na tej liście metodę `OnResetClicked`. Dodaj `CCKWasmProjectDescriptor` do głównego obiektu świata.

Skrypt nie przechowuje referencji do przycisku, ponieważ `UnityEngine.UI.Button` nie należy do zakresu powiązań API Unity dostępnych w WASM. Za połączenie przycisku ze skryptem odpowiada w całości mechanizm trwałych wywołań.

## Kod [#code]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Kod źródłowy znajduje się w pliku `examples/02_ClickCounter.cs`.

## Przepinanie wywołań podczas budowania [#what-happens-at-build-time]

Jeśli `PersistentCall` zdarzenia `Button.onClick` wskazuje `WasmBehaviour`, CCK ustawia w polu `m_Target` zastępujący go komponent `WasmRuntimeBehaviour` na tym samym obiekcie GameObject. W przypadku metod bez wartości zwrotnej CCK wpisuje do pola `m_MethodName` nazwę `TriggerScriptEvent`. Dotychczasową nazwę metody, w tym przykładzie `OnClicked`, zachowuje jako `"OnClicked"` w polu `m_StringArgument`.

W grze kliknięcie uruchamia `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, a to wywołanie przekazuje nazwę metody do eksportowanej funkcji modułu WASM `scripting_call_trigger_script_event`. Wygenerowany kod obsługi wyszukuje i wywołuje metodę `OnClicked` w komponencie skryptu. Ponieważ udostępnia tylko metody oznaczone atrybutem `[ExternallyVisible]`, dodaj ten atrybut do każdej metody, którą ma wywoływać UnityEvent.

Pełny opis mechanizmu, łącznie ze sposobem przekazywania argumentu określonego typu w dwóch wywołaniach, znajduje się na stronie [Przepinanie zdarzeń Unity](../unity-events-rewiring.md).

## Przykłady wywołań z argumentem określonego typu [#typed-argument-examples]

| Metoda | Przepinanie |
| --- | --- |
| `AddAmount(int)` | W panelu Inspector przypisz metodę i podaj stałą liczbę całkowitą jako argument, a CCK wstawi parę wywołań `set__InternalEventIntArg(42)` i `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | W przypadku ciągu znaków obowiązuje ta sama zasada, a parę wywołań tworzą `set__InternalEventStringArg` i `TriggerScriptEventString`. |

Jeśli wywołanie przekazuje argument, można je przepiąć tylko na metodę z jednym parametrem, zgodnie z zasadami opisanymi w sekcji [Zdarzenia skryptu wywoływane z interfejsu przez UnityEvent](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Model uprawnień [#permission-model]

Po wykryciu kliknięcia Unity uruchamia zdarzenie `Button.onClick`, którego trwałe wywołanie dociera do metody skryptu przez `WasmRuntimeBehaviour` i eksportowaną funkcję modułu WASM. Zapis do `TextMeshProUGUI.text` wymaga, aby etykieta należała do tej samej zawartości co skrypt (zakres `Self`), co w tym przypadku zapewnia umieszczenie jej w tym samym świecie.

## Warianty przykładu [#things-to-try]

Druga etykieta `TextMeshProUGUI` może pokazywać czas od ostatniego kliknięcia. W tym celu obliczaj różnicę między bieżącą wartością `Time.time` a zapamiętanym czasem kliknięcia przy każdym wywołaniu `Update`. Ponieważ mechanizm przepinania obsługuje pojedynczy argument zmiennoprzecinkowy, można też przypisać zdarzenie suwaka `onValueChanged(float)` do metody `public` z atrybutem `[ExternallyVisible]` i sygnaturą `void SetStep(float)`. Aby zachować wartość licznika między sesjami, połącz ten skrypt z przykładem [05: Notatnik z zapisem do pliku](05-file-storage-notepad.md).

Typy argumentów, które mogą przyjmować metody skryptu, zestawiono na stronie [Zdarzenia](../events.md).
