---
title: "02: Licznik kliknięć"
description: Przycisk interfejsu zwiększa licznik wyświetlany na etykiecie TextMeshPro. Wywołanie trafia do skryptu przez przepinanie trwałych wywołań zdarzeń Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Ten przykład pokazuje, jak przycisk interfejsu wywołuje metodę skryptu WASM. Trwałe wywołanie zdarzenia `UnityEngine.UI.Button.onClick` wskazuje metodę `public` z atrybutem `[ExternallyVisible]` w komponencie skryptowym `ClickCounter`. Podczas kompilacji CCK przepina wywołanie, dzięki czemu kliknięcie trafia do modułu WASM jako `TriggerScriptEvent("OnClicked")`. Licznik wyświetla się na etykiecie `TextMeshProUGUI`.

## Konfiguracja sceny (kontekst świata)

Utwórz `Canvas` renderowany w układzie współrzędnych świata. Dodaj do niego dwa obiekty potomne, jeden z komponentem `Button` (`UnityEngine.UI.Button`), a drugi z komponentem `TextMeshProUGUI` do wyświetlania licznika. Możesz też dodać drugi `Button` do zerowania licznika.

Dodaj obiekt GameObject z komponentem `ClickCounter` i przeciągnij etykietę do pola `Display`. Na liście **OnClick ()** przycisku wskaż komponent `ClickCounter` i wybierz `OnClicked`. Jeśli dodajesz przycisk zerowania, wybierz na jego liście `OnResetClicked`. Na głównym obiekcie zawartości (świata) umieść `CCKWasmProjectDescriptor`.

Skrypt nie przechowuje referencji do przycisku. `UnityEngine.UI.Button` znajduje się poza zakresem powiązań API Unity, więc połączenie działa w całości przez mechanizm trwałych wywołań.

## Kod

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

Plik źródłowy to `examples/02_ClickCounter.cs`.

## Co dzieje się podczas kompilacji

W każdym `PersistentCall` zdarzenia `Button.onClick`, którego celem jest `WasmBehaviour`, CCK przepina `m_Target` na zastępujący go komponent `WasmRuntimeBehaviour` na tym samym obiekcie GameObject. CCK wpisuje do `m_MethodName` nazwę `TriggerScriptEvent` dla metod bez wartości zwrotnej, takich jak `OnClicked`. Pierwotna nazwa metody `"OnClicked"` trafia do `m_StringArgument`.

Podczas gry kliknięcie wywołuje `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, które przekazuje nazwę metody do eksportowanej funkcji modułu WASM `scripting_call_trigger_script_event`. Wygenerowany kod obsługi wyszukuje `OnClicked` na tym komponencie skryptowym i wywołuje metodę. Udostępnia tylko metody oznaczone `[ExternallyVisible]`, więc dodaj ten atrybut do każdej metody wywoływanej przez UnityEvent.

[Przepinanie zdarzeń Unity](../unity-events-rewiring.md) opisuje cały mechanizm, w tym schemat dwóch wywołań dla argumentów określonego typu.

## Przykłady argumentów określonego typu

| Metoda | Przepinanie |
| --- | --- |
| `AddAmount(int)` | Przypisz metodę w panelu Inspector i ustaw stałą wartość całkowitą jako argument. CCK wstawia parę wywołań `set__InternalEventIntArg(42)` i `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Zrób to samo, używając pary `set__InternalEventStringArg` + `TriggerScriptEventString`. |

Przepinanie wywołań z argumentami działa tylko dla metod z jednym argumentem (szczegóły znajdziesz w sekcji [Zdarzenia skryptu](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)).

## Model uprawnień

Kliknięcie przechodzi z mechanizmu sterowania Unity do `Button.onClick`. Trwałe wywołanie kieruje je dalej przez `WasmRuntimeBehaviour` i eksportowaną funkcję modułu WASM, aż trafia do twojej metody. Żeby zapisać `TextMeshProUGUI.text`, etykieta musi należeć do twojej zawartości (zakres `Self`). Etykieta w tym samym świecie spełnia ten warunek.

## Co możesz wypróbować

Możesz dodać drugi `TextMeshProUGUI`, który pokazuje czas od ostatniego kliknięcia. Różnicę między bieżącym `Time.time` a czasem kliknięcia obliczaj w `Update`. Możesz też podłączyć zdarzenie suwaka `onValueChanged(float)` do metody `public` z atrybutem `[ExternallyVisible]` i sygnaturą `void SetStep(float)`. Przepinanie obsługuje pojedynczy argument zmiennoprzecinkowy. Jeśli chcesz zachować licznik między sesjami, połącz ten skrypt z przykładem [05: Notatnik z zapisem do pliku](05-file-storage-notepad.md).

Na stronie [Zdarzenia](../events.md) znajdziesz typy argumentów obsługiwane przez metody skryptu.
