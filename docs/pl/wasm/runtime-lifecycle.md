---
title: Cykl życia skryptu WASM
description: Moment uruchomienia skryptu WASM w ChilloutVR, kolejność wywoływania konstruktora, odtwarzania wartości z panelu Inspector oraz zdarzeń Awake, OnEnable i Start, operacje wykonywane w każdej klatce, klienci wykonujący kod oraz skutki usunięcia zawartości lub ponownego wczytania świata.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "85f7cf74fe72"
---

Skrypt WASM zachowuje znaną z Unity kolejność zdarzeń (`Awake`, `OnEnable`, `Start`, a następnie zdarzenia klatkowe). Poprzedza je kilka etapów, podczas których gra odtwarza wartości z panelu Inspector. Skrypty świata działają na każdym kliencie, a skrypty avatarów i propów tylko na klientach, na których pozwala na to filtr zawartości Scripts. Poniżej przedstawiono cykl życia skryptu od wczytania do usunięcia oraz sposób jego testowania.

## Uruchamianie skryptów [#when-your-scripts-start]

| Zawartość | Moment uruchomienia modułu |
| --- | --- |
| Świat | Podczas wczytywania sceny świata, zanim którykolwiek z obiektów na scenie wykona `Awake`. |
| Prop | Podczas wczytywania propa, zanim pojawi się w grze. |
| Avatar | Podczas wczytywania avatara gracza, zanim pojawi się w grze. |

Przy pierwszym wczytaniu modułu klient kompiluje go i zachowuje skompilowaną kopię w pamięci podręcznej. Dzięki temu kolejne wczytania tej samej zawartości przebiegają szybciej.

Po uruchomieniu modułu gra tworzy od razu wszystkie skrypty należące do zawartości, zarówno na aktywnych, jak i nieaktywnych obiektach. Następnie, w miarę aktywowania obiektów, wywołuje standardowe funkcje obsługi zdarzeń Unity.

1. Gra tworzy każdy obiekt skryptu za pomocą `new`, co powoduje wykonanie konstruktora i inicjalizatorów pól. Pola nie mają jeszcze wartości z panelu Inspector.
2. Gra kolejno odtwarza w każdym skrypcie wartości z panelu Inspector zapisane podczas budowania i zaraz po odtworzeniu jego wartości wywołuje `OnAfterDeserialize` tego skryptu. Pozostałe skrypty mogą jeszcze nie mieć odtworzonych wartości, więc nie odczytuj pól innych skryptów w `OnAfterDeserialize`.
3. Na każdym aktywnym obiekcie wykonywane jest `Awake`, a jeśli komponent jest włączony, zaraz po nim `OnEnable`.
4. Jeśli komponent jest włączony, `Start` wykonuje się przed pierwszym wywołaniem `Update` skryptu.
5. Rozpoczyna się obsługa zdarzeń klatkowych.

Ponieważ kroki 1 i 2 kończą się dla wszystkich skryptów przed pierwszym wywołaniem `Awake`, każdy skrypt może bezpiecznie korzystać w `Awake` z odwołań do innych skryptów. Ich pola mają już wartości z panelu Inspector. W przypadku skryptu na nieaktywnym obiekcie kroki 1 i 2 odbywają się podczas wczytywania, ale `Awake` czeka do pierwszego aktywowania obiektu. Wyłączony komponent na aktywnym obiekcie otrzymuje `Awake`, a `OnEnable` i `Start` czekają na jego włączenie. Wyłączenie i ponowne włączenie powoduje wywołanie `OnDisable` i `OnEnable`. Zdarzenia `Awake` i `Start` nie występują po raz drugi.

Konstruktor, inicjalizatory pól i `OnAfterDeserialize` wymagają szczególnej uwagi, ponieważ wyjątek na którymkolwiek z tych etapów zatrzymuje cały moduł (patrz [Działanie skryptów](architecture.md#when-your-script-throws)). Ogranicz kod tych etapów do najprostszych operacji, a właściwą logikę umieść w `Awake` lub `Start`.

Poniższy skrypt zapisuje w logu gry komunikat na każdym etapie, dzięki czemu można sprawdzić kolejność wywołań.

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Zdarzenia klatkowe [#every-frame]

Każdy włączony skrypt na aktywnym obiekcie otrzymuje zdefiniowane w nim zdarzenia klatkowe.

| Zdarzenie | Moment wywołania |
| --- | --- |
| `FixedUpdate` | Przy kroku symulacji fizyki, od zera do wielu wywołań na klatkę. Długość kroku zależy od ustawienia liczby klatek na sekundę u gracza lub częstotliwości odświeżania gogli, więc odczytuj `Time.fixedDeltaTime` zamiast zakładać wartość 0,02 s. |
| `PostFixedUpdate` | Po każdym kroku symulacji fizyki, gdy gra i wszystkie pozostałe skrypty zakończą wykonywanie `FixedUpdate`. |
| `Update` | Raz na klatkę. |
| `PostUpdate` | Gdy gra i wszystkie pozostałe skrypty zakończą wykonywanie `Update`. |
| `LateUpdate` | Raz na klatkę, po animacji. |
| `PostLateUpdate` | Po `LateUpdate`, gdy gra ustawi pozę każdego gracza w danej klatce. Tutaj odczytuj końcowe pozycje kości i punktów widoku. |
| `OnInputReady` | Raz na klatkę, gdy gra zbierze sygnały sterowania z danej klatki. |

Zdarzenia gry, takie jak `OnPlayerJoined`, `OnPropSpawned` czy odebranie wiadomości sieciowej, docierają między tymi zdarzeniami w momencie ich wyzwolenia przez grę. Zdarzenia klatkowe i większość zdarzeń gry trafiają tylko do włączonych skryptów na aktywnych obiektach. Zdarzenie `OnWorldPermissionsChanged` dociera do wszystkich skryptów w świecie, a zdarzenia kolizji i koliderów w trybie Is Trigger docierają również do wyłączonych skryptów, tak jak w Unity. Strona [Zdarzenia](events.md) wymienia wszystkie zdarzenia wraz z momentem ich wystąpienia.

Kolejność wykonywania skryptów w ramach jednego zdarzenia jest nieokreślona. Atrybut `[DefaultExecutionOrder]` kompiluje się, ale w obecnym CCK nie ma żadnego wpływu na kolejność (patrz [Kolejność wykonywania](events.md#execution-order)).

## Klienci wykonujący skrypty [#who-runs-your-code]

Każdy klient w instancji wczytuje świat oraz wszystkie propy i avatary, których nie blokują filtry gracza. Skrypty świata działają na każdym kliencie. Skrypty avatarów i propów uruchamiają się tylko tam, gdzie zezwala na nie filtr zawartości Scripts. Każdy gracz ustawia go w Settings na karcie Content Filters, osobno dla avatarów i propów. Domyślnie filtr zezwala na uruchamianie skryptów własnego avatara i własnych propów gracza oraz avatarów i propów jego znajomych. Gracz spoza listy znajomych osoby korzystającej z avatara lub przywołującej prop nie otrzymuje więc nawet kopii skryptu. Gdy gracz wymusi wyświetlanie avatara za pomocą indywidualnych ustawień moderacji, jego skrypty działają u tego gracza niezależnie od filtra. Wymuszenie wyświetlania propa nie daje takiego efektu. Światy nigdy nie podlegają filtrowaniu.

Ani twórca, ani gracz nie otrzymują informacji o usunięciu skryptu. Na danym kliencie avatar lub prop po prostu działa bez skryptu, nie odbierając ani nie wysyłając jego wiadomości sieciowych. Przygotuj zawartość tak, aby bez skryptu nadal wyglądała i działała akceptowalnie. Po włączeniu opcji Enable Verbose Logging w sekcji Content Filter (ustawienia eksperymentalne) w logu gracza pojawiają się wpisy takie jak `Destroying WasmRuntimeBehaviour on <name>.` i `Destroying WasmVMAnchor on <name>.`

Zmiany w kopii zawartości na jednym kliencie nie docierają do pozostałych bez przesłania ich za pomocą [komunikacji sieciowej](networking.md). Metoda `WasmUtils.GetOwnerContext()` pozwala ustalić kontekst danej kopii.

| Zawartość | `GetOwnerContext()` na kliencie właściciela | Na każdym innym kliencie |
| --- | --- | --- |
| Świat | `Any` | `Any` |
| Prop | `Self` na kliencie gracza, który przywołał prop | `Other` |
| Avatar | `None` w obecnym buildzie gry, również u gracza korzystającego z avatara | `None` |

W przypadku propa decyzje powinna podejmować kopia gracza, który go przywołał, i przekazywać je pozostałym klientom. W świecie każdy klient wykonuje ten sam skrypt, więc trzeba wyznaczyć gracza zarządzającego stanem. Zwykle wybiera się gracza o najniższym identyfikatorze sieciowym, ponieważ każdy klient ustala go w ten sam sposób (patrz [Sposoby wyznaczania gracza zarządzającego stanem](networking.md#authority-patterns)). W obecnym buildzie gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza, więc nie opieraj na tej metodzie swojego rozwiązania.

Gracz, który dołącza później, wczytuje zawartość od początku. Jego kopia zaczyna od kroku 1 opisanego powyżej, z wartościami z panelu Inspector, bez zmian stanu dokonanych na pozostałych klientach. Niech nowi gracze pobierają aktualny stan od gracza, który nim zarządza. W świecie zdarzenie `OnPlayerJoined` występuje także dla wszystkich graczy obecnych już w instancji, ponieważ klient wczytuje świat przed połączeniem z instancją. Prop lub avatar wczytuje się, gdy ci gracze są już obecni, więc nie otrzymuje dla nich `OnPlayerJoined`. Utwórz jego początkową listę graczy na podstawie `Player.GetAllPlayers()` w `Start`. W obu przypadkach pomijaj graczy już dodanych do listy.

## Skrypty tworzone podczas działania gry [#scripts-created-while-running]

Skrypt świata może kopiować obiekty za pomocą `Instantiate`. Gra tworzy wszystkie skrypty na kopii i przypisuje im wartości z panelu Inspector zapisane podczas budowania. Bieżące wartości pól oryginału nie są kopiowane. Następnie skrypty wykonują `Awake`, `OnEnable` i `Start` tak jak każdy inny skrypt. Oryginał musi być obiektem należącym do zawartości. Prefab jako zasób projektu nie nadaje się do tego celu.

Wywołanie `gameObject.AddComponent<MyScript>()` z własną klasą skryptu zgłasza wyjątek w skryptach światów i propów w obecnym buildzie gry (działa tylko w trybie testowym CCK w edytorze). Dodaj skrypt do obiektu w Unity, pozostaw jego komponent wyłączony i włącz go w razie potrzeby. Zostanie wtedy wykonane `OnEnable`, a następnie `Start` przed kolejnym `Update`.

## Zatrzymywanie skryptów [#when-scripts-stop]

Wywołanie `SetActive(false)` na obiekcie lub ustawienie `enabled = false` na skrypcie powoduje wywołanie `OnDisable`. Skrypt przestaje otrzymywać zdarzenia klatkowe do czasu ponownego włączenia. Wywołanie `Destroy` na obiekcie należącym do zawartości (w skryptach światów i propów) powoduje wywołanie `OnDisable` i `OnDestroy` jego skryptów na końcu klatki.

Cała zawartość jest usuwana w następujących przypadkach.

| Zawartość | Moment usunięcia |
| --- | --- |
| Prop | Gdy usunie go gracz, który go przywołał, skrypt wywołujący `Prop.Destroy()` lub gra, a także gdy lokalny gracz opuści instancję. |
| Avatar | Gdy gracz zmieni avatar lub opuści instancję. Na kliencie oglądającego także wtedy, gdy avatar pozostaje ukryty ze względu na odległość lub limit wyświetlanych avatarów przez 60 sekund (domyślnie). Po ponownym wyświetleniu avatar wczytuje się od kroku 1. |
| Świat | Gdy gracz opuści świat, dołączy do innej instancji lub ponownie wczyta świat. |

Unity niszczy wtedy obiekty należące do zawartości, a gra w tym samym kroku usuwa moduł. Na tym etapie wykorzystaj `OnDisable` i `OnDestroy` do zwolnienia zasobów wewnątrz modułu. Wiadomości, które podczas usuwania modułu nadal znajdują się w kolejce wysyłania, przepadają, więc przekaż ważne informacje pozostałym graczom wcześniej. Wraz z modułem znikają wartości pól, w tym pól `static`. Aby zachować dane do następnej wizyty, skrypt świata musi zapisać je za pomocą mechanizmu [przechowywania plików](file-storage.md).

Gdy świat jest zwalniany z pamięci, gra przywraca również wartości ustawień globalnych, które mogły zostać zmienione przez skrypty świata, takich jak `Time.timeScale`, grawitacja, ustawienia cieni, globalne wartości shaderów i dane NavMesh (patrz [Limity](limits.md#guards)). Po ponownym wczytaniu świata jego moduł zaczyna od kroku 1 z wartościami z panelu Inspector, tak jak za pierwszym razem. Gra pamięta między wizytami decyzje gracza podjęte w oknie uprawnień świata (patrz [Uprawnienia świata](world-permissions.md)).

## Testowanie cyklu życia [#testing-the-lifecycle]

Użyj Build & Test w panelu sterowania CCK, aby zbudować świat lub avatar i wczytać go do ChilloutVR na lokalnym kliencie, gdzie obowiązują rzeczywiste reguły gry. W obecnym buildzie gry Build & Test nie przywołuje propów, więc aby przetestować skrypt propa, prześlij prop i przywołaj go. Skrypty działają również w trybie testowym CCK w edytorze Unity. Na karcie Builder w panelu sterowania CCK kliknij mały przycisk ze strzałką po prawej stronie listy rozwijanej Selected Content i wybierz Test in PlayMode. Aby zakończyć test, wybierz Exit PlayMode z tego samego menu. Komunikaty `Debug.Log` skryptów pojawiają się w konsoli Unity. W edytorze każdy skrypt działa jednak w kontekście właściciela z pełnym dostępem, dlatego nie ujawnią się błędy dostępu ani wyjątki zgłaszane w grze przez skrypty avatarów.

Zawartość z Build & Test istnieje tylko na lokalnym kliencie. W świecie testowym lokalny gracz znajduje się sam w lokalnej instancji testowej, a avatara testowego nigdy nie otrzymują inni gracze. Aby przetestować działanie zależne od tego, kto wykonuje kod, prześlij zawartość i dołącz do tej samej instancji z drugiego klienta, na przykład za pomocą drugiego konta lub z pomocą znajomego. Przywołany prop zwraca `Self` na kliencie gracza, który go przywołał, i `Other` na drugim kliencie. Tylko na drugim kliencie można sprawdzić, co widzi gracz, który dołącza później. Przy domyślnym filtrze Scripts klient znajomego uruchamia skrypty avatarów i propów gracza, a klient obcej osoby ich nie uruchamia. Przetestuj pozostałe kopie na kliencie znajomego (lub z filtrem Scripts ustawionym na Show) i sprawdź, co widzą inni gracze, na kliencie osoby spoza listy znajomych lub z filtrem Scripts ustawionym na Hide.

Zachowaj log gry przed jej ponownym uruchomieniem, ponieważ przy każdym uruchomieniu gra zastępuje log nowym. Strona [Błędy kompilatora i debugowanie](errors-and-debugging.md) wyjaśnia, gdzie znajduje się log i jakich wpisów w nim szukać.

## Powiązana dokumentacja [#related]

Strona [Zdarzenia](events.md) zawiera wszystkie zdarzenia i ich sygnatury, [Działanie skryptów](architecture.md) omawia dane współdzielone przez skrypty i zachowanie w razie wyjątków, [Serializacja](serialization.md) opisuje, które wartości z panelu Inspector trafiają do pól skryptu, a [Komunikacja sieciowa](networking.md) wyjaśnia, jak synchronizować stan klientów.
