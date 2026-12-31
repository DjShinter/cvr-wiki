---
title: "02: Licznik kliknięć"
description: Przycisk interfejsu zwiększający licznik wyświetlany na etykiecie TextMeshPro, połączony ze skryptem za pomocą listy On Click przycisku.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

W tym przykładzie przycisk umieszczony w przestrzeni świata zlicza kliknięcia i wyświetla ich sumę na etykiecie TextMeshPro. Przykład pokazuje, jak przycisk interfejsu lub dowolne inne zdarzenie UnityEvent może wywołać metodę skryptu. Metodę wybiera się na liście On Click przycisku, a sama metoda musi być oznaczona jako `public` i mieć atrybut `[ExternallyVisible]`. Przykład przygotowano dla świata, ale działa też w propie.

## Konfiguracja sceny [#scene-setup]

1. Utwórz w świecie obiekt z komponentem `Canvas` i ustaw tryb renderowania World Space.
2. Dodaj jako obiekty podrzędne przycisk `Button` (`UnityEngine.UI.Button`) i etykietę `TextMeshProUGUI`. Opcjonalnie dodaj drugi przycisk `Button` do zerowania licznika.
3. Utwórz obiekt GameObject, dodaj komponent `ClickCounter` i przeciągnij etykietę do pola `Display`.
4. Na liście On Click () przycisku dodaj wpis, przeciągnij do niego obiekt GameObject z komponentem `ClickCounter` i wybierz `ClickCounter > OnClicked`. W przypadku przycisku zerowania wykonaj te same czynności z metodą `OnResetClicked`.

Skrypt nie przechowuje referencji do przycisku. Typ `UnityEngine.UI.Button` jest niedostępny dla skryptów, więc nie można dodawać funkcji obsługi zdarzeń z kodu. Połączenie konfiguruje się w panelu Inspector.

## Kod [#code]

Skrypt działa w świecie lub propie.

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

Plik można również pobrać bezpośrednio z adresu [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Wywołanie metody po kliknięciu [#how-the-click-reaches-your-method]

Podczas budowania CCK przepisuje każdy wpis UnityEvent wskazujący na skrypt WASM, aby gra mogła wywoływać metodę według nazwy. Dla każdego przetworzonego wpisu w konsoli Unity pojawia się komunikat z oznaczeniem `[RewireUnityEvents]`. W grze kliknięcie wywołuje metodę tak samo jak każde inne zdarzenie.

O powodzeniu decydują dwie zasady. Metoda musi być oznaczona jako `public`, ponieważ w przeciwnym razie Unity nie pokaże jej na liście rozwijanej. Musi też mieć atrybut `[ExternallyVisible]`. CCK udostępnia do wywoływania ze zdarzeń tylko metody z tym atrybutem, a kliknięcie przycisku przypisanego do metody bez atrybutu nie daje żadnego efektu.

| Metoda | Sposób przypisania |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Bez argumentu. Wybierz metodę na liście On Click (). |
| `AddAmount(int)` | Wybierz metodę i wpisz liczbę w odpowiednim polu (argument statyczny), na przykład `5`. |
| `SetLabel(string)` | Tak samo, podając statyczny argument w postaci ciągu znaków. |

Metoda może nie przyjmować żadnego argumentu lub przyjmować jeden argument typu `int`, `float`, `string`, `bool` lub `UnityEngine.Object`. Oprócz wartości statycznej wpisanej w konfiguracji argument może pochodzić z samego zdarzenia, na przykład wartość typu `float` ze zdarzenia On Value Changed komponentu `Slider` lub wartość typu `string` z pola tekstowego. Pełne zasady opisuje strona [Zdarzenia](../events.md#calling-your-methods-from-unity-events).

## Obsługiwane typy zawartości [#where-it-works]

W świecie etykieta należy do sceny świata, więc skrypt może ją modyfikować. W propie działa to tak samo, jeśli etykieta znajduje się wewnątrz propa. Zapis do `text` etykiety należącej do innej zawartości zgłasza wyjątek informujący, że obiekt docelowy nie należy do zawartości skryptu. W avatarze zapis do etykiety zgłasza wyjątek w bieżącym buildzie gry ([Przykłady w kontekście avatara](avatar/index.md)).

Każdy klient zlicza kliknięcia osobno. Każdy gracz ma własny licznik i pozostali gracze nie widzą jego kliknięć. Przykład [06: Licznik sieciowy](06-networked-counter.md) pokazuje, jak współdzielić licznik.

## Testowanie [#test-it]

Użyj opcji Build & Test w panelu budowania CCK. W grze klikaj przycisk laserem lub myszą i obserwuj, jak wartość na etykiecie rośnie, a następnie naciśnij przycisk zerowania. Jeśli kliknięcie nic nie daje, sprawdź, czy wpis na liście On Click () nadal wskazuje komponent `ClickCounter` i czy metoda ma atrybut `[ExternallyVisible]`, a następnie poszukaj wyjątku w logu gry ([Logi gry](/logs/)).

## Warianty przykładu [#things-to-try]

Dodaj drugą etykietę `TextMeshProUGUI`, która wyświetla czas od ostatniego kliknięcia, obliczany na podstawie `Time.time` w `Update`. Przypisz zdarzenie On Value Changed (Single) komponentu `Slider` do nowej metody `public` z atrybutem `[ExternallyVisible]` i sygnaturą `void SetStep(float)`. Wybierz wpis dynamiczny, aby do metody trafiała wartość suwaka. Aby zachować wartość licznika między sesjami, połącz skrypt z przykładem [05: Notatnik z zapisem do pliku](05-file-storage-notepad.md).

Strona [Przepinanie zdarzeń Unity](../unity-events-rewiring.md) dokładniej opisuje operacje wykonywane podczas budowania.
