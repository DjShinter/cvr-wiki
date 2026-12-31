---
title: Wywoływanie skryptów ze zdarzeń Unity
description: Wywoływanie metod skryptów WASM w ChilloutVR z komponentów UI Button, Toggle, Slider, pola tekstowego, komponentu CVR Interactable lub innego zdarzenia UnityEvent, obsługiwane typy argumentów i diagnozowanie wywołań bez efektu.
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "48e545845276"
---

W świecie lub propie można powiązać w panelu Inspector zdarzenie z komponentu interfejsu `Button`, `Toggle`, `Slider`, `Dropdown` lub pola tekstowego, z komponentu CVR Interactable albo z dowolnego innego komponentu udostępniającego UnityEvent z metodą skryptu, tak samo jak w zwykłym skrypcie Unity. Metoda musi być `public`, mieć atrybut `[ExternallyVisible]` i przyjmować najwyżej jeden argument typu `int`, `float`, `string`, `bool` lub `UnityEngine.Object`. Zdarzenia animacji nie mogą jej wywołać bezpośrednio (zob. [Źródła wywołań](#where-the-call-can-come-from)).

## Konfiguracja [#setting-it-up]

1. Napisz metodę `public` bez parametrów lub z jednym parametrem obsługiwanego typu i oznacz ją atrybutem `[ExternallyVisible]`.
2. Wybierz komponent udostępniający zdarzenie, na przykład `Button`, i naciśnij + pod zdarzeniem (On Click).
3. Przeciągnij obiekt GameObject zawierający skrypt do pola obiektu, a następnie wybierz skrypt i metodę z listy funkcji. W przypadku metody z parametrem wybierz pozycję w sekcji Dynamic, aby odbierać wartość z komponentu (wartość suwaka, stan przełącznika, tekst), lub w sekcji Static, aby wpisać stałą wartość.
4. Zbuduj zawartość. Podczas budowania CCK przekierowuje każde wywołanie do skryptu i zapisuje po jednym wpisie `[RewireUnityEvents]` na wywołanie w oknie Console edytora Unity.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## Wymagany atrybut `[ExternallyVisible]` [#externallyvisible-is-required]

Gra wywołuje metodę po nazwie, a w ten sposób może odnaleźć tylko metody oznaczone atrybutem `[ExternallyVisible]`. Brak atrybutu nie powoduje żadnych ostrzeżeń: metoda pojawia się w panelu Inspector, budowanie kończy się pomyślnie, a w grze wywołanie nie przynosi efektu i nie zgłasza błędu. Atrybut działa również na metodach prywatnych, ale lista funkcji w Unity zawiera tylko metody publiczne, więc zadeklaruj metodę jako `public`.

Nadaj każdej metodzie wywoływanej w ten sposób osobną nazwę. Moduł rozpoznaje tylko jedną metodę o danej nazwie, pierwszą zadeklarowaną w klasie. Pozostałe przeciążenia nigdy nie są wywoływane, a powiązanie przeciążonej metody z wartością dynamiczną może spowodować błąd podczas budowania.

Atrybutu nie wymagają metody wywoływane automatycznie przez grę, takie jak funkcje obsługi zdarzeń Unity i gry `Update` lub `OnPlayerJoined`, metody subskrybujące zdarzenie `Networking.OnReceiveMessage` ani metody wywoływane przez inne skrypty autora.

## Typy argumentów [#argument-types]

| Typ parametru | Wartość statyczna z panelu Inspector | Wartość dynamiczna ze zdarzenia |
| --- | --- | --- |
| Brak | Tak | Nie dotyczy |
| `int` | Tak | Tak, na przykład z `Dropdown.onValueChanged` |
| `float` | Tak | Tak, na przykład z `Slider.onValueChanged` |
| `string` | Tak, z wyjątkiem pustego ciągu znaków | Tak, z wyjątkiem pustego ciągu znaków |
| `bool` | Tak | Tak, na przykład z `Toggle.onValueChanged` |
| `UnityEngine.Object` lub dowolna klasa pochodna, np. `GameObject`, `Transform` lub `Material` | Tak, z wyjątkiem None | Tak, z wyjątkiem None |
| Inny typ, np. `Vector2` z `ScrollRect.onValueChanged` | Unity nie udostępnia takiej opcji | Nie |

W trzech przypadkach gra zapisuje błąd w logu i nie wywołuje metody. Pusty ciąg znaków, wpisany jako wartość statyczna lub przekazany przez wyczyszczone pole tekstowe, powoduje wyjątek `ArgumentNullException`. Argument obiektowy o wartości None powoduje wyjątek `NullReferenceException`. Podczas budowania CCK pomija wartość dynamiczną nieobsługiwanego typu, więc gra próbuje wywołać metodę bez argumentu i zgłasza wyjątek `IndexOutOfRangeException`, zanim wykona jej kod. Do obsługi takich zdarzeń użyj metody bez parametru i odczytaj wartość bezpośrednio z komponentu.

UnityEvent może także włączać i wyłączać skrypt przez jego pole wyboru `enabled`. Podczas budowania CCK wyłącza odziedziczone wywołania, które nie mają zastosowania w grze: `SendMessage`, `SendMessageUpwards`, `BroadcastMessage`, `CancelInvoke`, `StopCoroutine` i `StopAllCoroutines`.

## Źródła wywołań [#where-the-call-can-come-from]

| Źródło | Sposób powiązania |
| --- | --- |
| Komponenty interfejsu (`Button`, `Toggle`, `Slider`, `Scrollbar`, `Dropdown`, pola tekstowe) w światach i propach | Zdarzenie komponentu w panelu Inspector, zgodnie z powyższą procedurą. Avatary nie mogą z nich korzystać, ponieważ gra usuwa z avatara wszystkie obiekty interfejsu podczas wczytywania. |
| CVR Interactable w światach i propach | Dodaj akcję z operacją Method Call i przypisz metodę do jej zdarzenia. |
| Zdarzenia animacji w światach i propach | Wywołanie bezpośrednie jest niedostępne. Podczas wczytywania zawartości gra usuwa wszystkie zdarzenia animacji z funkcjami spoza krótkiej listy funkcji komponentów CVR, więc zdarzenie animacji wskazujące metodę skryptu nie dociera do niej. Jedyną dostępną drogą jest własny wyzwalacz komponentu CVR Interactable. Nadaj funkcji zdarzenia animacji nazwę `CustomTrigger`, dodaj komponent CVR Interactable do tego samego obiektu GameObject co `Animator` i skonfiguruj w nim akcję On Custom Trigger z operacją Method Call wywołującą metodę skryptu. |
| Inne komponenty zawartości | Dowolne zdarzenie UnityEvent w komponencie, który gra zachowuje dla danego typu zawartości. Artykuł [Dozwolone komponenty](/cck/allowed-components) wymienia komponenty dostępne w poszczególnych typach zawartości oraz zachowywane wywołania zdarzeń. |

## Klient wykonujący metodę [#which-client-runs-the-method]

UnityEvent działa na kliencie, na którym wystąpiło zdarzenie, i nie wysyła niczego do innych klientów. Kliknięcie elementu interfejsu wywołuje metodę tylko u gracza, który kliknął. Jeśli efekt ma być widoczny dla wszystkich, wyślij wiadomość sieciową i obsłuż ją na każdym kliencie:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

Parametr `loopback: true` powoduje dostarczenie wiadomości również do lokalnej kopii skryptu nadawcy, więc gracz, który kliknął, słyszy dzwonek uruchomiony przez ten sam kod. Artykuł [Komunikacja sieciowa](networking.md) omawia limity rozmiaru i częstotliwości wysyłania wiadomości.

Odwrotny przypadek, czyli wyzwalanie zdarzenia z pola `UnityEvent` w kodzie skryptu, opisuje sekcja [Pola UnityEvent](serialization.md#unityevent-fields). W obecnym CCK metody przypisane do takiego zdarzenia nigdy się nie wykonują.

## Dlaczego wywołanie nie przynosi efektu? [#when-the-call-does-nothing]

Sprawdź okno Console w Unity po zbudowaniu zawartości i log gry po kliknięciu. Podczas budowania CCK zapisuje po jednym wpisie na każde przekierowane wywołanie, na przykład `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` lub `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| Objaw | Przyczyna i rozwiązanie |
| --- | --- |
| Brak wpisu `[RewireUnityEvents]` dla wywołania | Zdarzenie nie wskazuje skryptu należącego do tej zawartości lub brakuje obiektu docelowego. Sprawdź pole obiektu w zdarzeniu. |
| Wpis jest obecny, ale w logu gry nic się nie pojawia | Metoda nie ma atrybutu `[ExternallyVisible]` lub zmieniła nazwę po powiązaniu (Unity sygnalizuje wtedy brak metody docelowej). Dodaj atrybut lub ponownie wybierz metodę. |
| `-> no-op (disabled)` | Zdarzenie wywołuje jedną z wyłączonych metod odziedziczonych, np. `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` w przypadku metody z parametrem | Typ wartości ze zdarzenia nie jest obsługiwany. W logu gry pojawi się wyjątek `IndexOutOfRangeException`. |
| Ostrzeżenie `Unhandled argument mode` | Wywołanie używa trybu argumentu, którego CCK nie przekierowuje. Powiąż metodę ponownie, używając obsługiwanego typu. |
| `ArgumentNullException` lub `NullReferenceException` w logu gry | Przekazano pusty ciąg znaków lub obiekt o wartości None. |
| `... threw ..., dispatching to the wasm module to handle.` | Metoda została wykonana, ale gra odmówiła jednego z wywołań w jej kodzie (zob. [Dostęp skryptu do zawartości](permissions.md)). |
| Działa u lokalnego gracza, ale inni nie widzą efektu | To normalne działanie zdarzeń interfejsu. Wyślij wiadomość sieciową zgodnie z powyższym przykładem. |

W pierwszym wierszu metody dodaj wywołanie `Debug.Log` ze znacznikiem, aby log gry pozwalał ustalić, czy metoda w ogóle się uruchomiła.

## Powiązane artykuły [#related]

Artykuł [Zdarzenia](events.md) zawiera wykaz zdarzeń wywoływanych przez grę po nazwie, [Pisanie skryptów](authoring.md) opisuje zasady tworzenia klas skryptów, a [Błędy kompilatora i debugowanie](errors-and-debugging.md) wskazuje, gdzie znajduje się log gry.
