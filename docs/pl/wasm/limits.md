---
title: Limity
description: "Limity czasu, pamięci, miejsca i przepustowości skryptu WASM w ChilloutVR, skutki ich przekroczenia oraz ograniczane i odrzucane wywołania Unity."
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

Każdy skrypt działa w ramach kilku ograniczeń. Obejmują one czas na każde wywołanie kodu, zabezpieczenia bardziej ryzykownych wywołań Unity, limit miejsca na pliki w danym świecie oraz budżet komunikacji sieciowej zawartości. Poniżej podano wartości limitów, skutki ich przekroczenia i sposoby pracy w ich ramach.

## Budżet czasu obliczeń [#compute-budget]

Każda wczytana kopia zawartości (świat, każdy przywołany prop i każdy avatar) ma pulę czasu obliczeń wspólną dla wszystkich swoich komponentów skryptów. Z puli korzysta każde wywołanie kodu, między innymi `Update`, funkcja obsługi zdarzenia fizyki, zdarzenie gracza czy odbiór wiadomości. Liczy się rzeczywisty czas od rozpoczęcia wykonywania kodu do zakończenia wywołania, wliczając czas zajęty przez wywołania Unity i CVR.

| Ustawienie | Świat | Prop lub avatar |
| --- | --- | --- |
| Pojemność puli | 10000 ms | 500 ms |
| Tempo uzupełniania puli | 200 ms na sekundę | 50 ms na sekundę |
| Minimalny czas dostępny na wywołanie | 10 ms | 2 ms |
| Maksymalny czas dostępny na wywołanie | 200 ms | 50 ms |

Przed każdym wywołaniem gra uzupełnia pulę odpowiednio do czasu, który upłynął od poprzedniego wywołania, najwyżej do jej pojemności. Wywołanie może trwać tak długo, jak pozwala stan puli, przy czym przydzielony czas mieści się zawsze między minimum a maksimum. Po zakończeniu gra odejmuje wykorzystany czas od puli. W praktyce skrypt świata może zużyć około 200 ms czasu obliczeń na sekundę rzeczywistego czasu (20%), a skrypt propa lub avatara około 50 ms (5%). Większe zużycie wyczerpuje pulę i na każde kolejne wywołanie przypada tylko minimalny przydział.

Wyjątkiem jest pierwsza klatka. Do zakończenia pierwszej klatki fizyki danej zawartości wywołanie może wykorzystać całą pulę bez górnego limitu na wywołanie. Utworzenie komponentów skryptów, przywrócenie wartości ich pól i pierwsza obsługa zdarzeń mogą więc zająć do 10 s w świecie lub do 0,5 s w propie albo avatarze.

### Skutki przekroczenia czasu wywołania [#what-a-call-that-runs-over-does]

Gra przerywa wywołanie w miejscu wykonywania kodu, a w logu pojawia się `TrapException`. Dalsze działanie zależy od momentu przerwania.

| Moment | Skutek |
| --- | --- |
| Podczas tworzenia komponentów skryptów i przywracania zapisanych wartości ich pól | W logu pojawia się `WasmVM threw a trap exception:` wraz z przyczyną. Gra oznacza skrypty zawartości jako zatrzymane z powodu błędu i żaden komponent skryptu tej zawartości nie otrzymuje już zdarzeń. |
| Podczas dowolnego późniejszego zdarzenia | W logu pojawia się `TrapException`. Gra nadal wywołuje kod zawartości, ale moduł zatrzymany w trakcie wykonywania kodu nie wznawia działania. Każde kolejne wywołanie kodu tej zawartości od razu kończy się kolejnym `TrapException`, więc żaden z jej skryptów nie zadziała do ponownego wczytania zawartości. Zmiany rozpoczęte przez przerwane wywołanie pozostają niedokończone. |

W przypadku nieobsłużonego wyjątku w kodzie skryptu gra przechwytuje go na końcu obsługi zdarzenia, zapisuje w logu i kontynuuje działanie (patrz [Błędy kompilatora i debugowanie](errors-and-debugging.md#exceptions-in-your-script)). Aby celowo zatrzymać skrypty zawartości, wywołaj `CVRUtils.CrashVM()` z przestrzeni nazw `CVR`. W logu pojawia się `Purposely crashing the WasmVM.` i żaden komponent skryptu tej zawartości nie otrzymuje już zdarzeń. `CVRUtils` istnieje wyłącznie w buildzie WASM, a kopia API z CCK używana przez Unity do kompilacji skryptów go nie zawiera. Umieść więc wywołanie wewnątrz `#if CVR_SCRIPTING_ENVIRONMENT`:

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### Częstotliwość symulacji fizyki [#physics-rate]

`FixedUpdate` nie działa ze standardową dla Unity częstotliwością 50 kroków na sekundę. Gra ustala `Time.fixedDeltaTime` na podstawie częstotliwości odświeżania gogli w VR lub limitu liczby klatek na sekundę w trybie desktopowym (144 przy braku limitu), w zakresie od 30 do 144 kroków na sekundę. Gdy klatki trwają dłużej, gra stopniowo obniża częstotliwość. Wartość różni się między graczami i może zmieniać się w trakcie gry, więc odczytaj `Time.fixedDeltaTime` zamiast przyjmować stałą wartość.

## Wątki i pamięć [#threads-and-memory]

Skrypty działają jednowątkowo. Nie ma wątków roboczych, a kod `async` kontynuuje działanie w tym samym wątku, więc `await` nie umożliwia równoległego wykonywania operacji.

Gra nie narzuca własnego limitu pamięci skryptu. Pamięć zaalokowana przez skrypt nie jest zwracana przez cały czas, gdy zawartość pozostaje wczytana, nawet po zwolnieniu jej wewnątrz skryptu przez mechanizm odśmiecania pamięci. Jednorazowa alokacja dużej tablicy zajmuje więc tę pamięć na całą sesję.

## Zabezpieczenia [#guards]

Gra sprawdza argumenty wywołań Unity, które mogą zaszkodzić grze lub innej zawartości. Odrzucenie wywołania powoduje wyjątek w skrypcie z podanym niżej komunikatem (w logu ma nazwę `InvalidOperationException`; sposób przechwycenia opisano w sekcji [Wyjątki w skrypcie](errors-and-debugging.md#exceptions-in-your-script)). Jeśli gra ograniczy wartość do dozwolonego zakresu, zmienia ją bez zgłaszania błędu. Większość tych wywołań i tak jest dostępna tylko w światach.

| Wywołania | Limit | Komunikat przy odrzuceniu |
| --- | --- | --- |
| Tworzenie tekstur i tekstur renderowania | Najwyżej 16384 piksele na bok i 1 GiB na teksturę | `Texture dimensions are out of range: ...`, `Texture size is too large to be constructed at runtime: ...` lub `RenderTexture size is too large: ...` |
| Tworzenie tekstur z `createUninitialized: true` | Niedozwolone | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | Tylko identyfikatory zwrócone przez `Shader.PropertyToID` dla nazw zaczynających się od `_CCK`, `_AudioTexture` lub `_Udon` | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| Ustawianie `Physics.gravity` lub `Physics2D.gravity` | Długość wektora najwyżej 1000, wartość skończona | `Physics.gravity magnitude is capped at 1000.` (lub `Physics2D`) |
| `QualitySettings.shadowDistance`, `shadowCascade2Split`, `shadowCascade4Split`, koszty obszarów NavMesh i `NavMesh.avoidancePredictionTime` | Wartości muszą być skończone. Zasięg cieni jest ograniczany do zakresu od 0 do 10000, granice kaskad do zakresu od 0 do 1, a czas predykcji do zakresu od 0 do 60 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`, `NavMesh.SetAreaCost` | Indeks warstwy lub obszaru od 0 do 31 | `Layer index must be 0..31.` lub `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | Tylko ustawienia agentów utworzone przez skrypty danego świata | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | Warstwy od 13 do 15 są zawsze usuwane z maski | Brak, gra zmienia wartość |
| `AudioClip.Create` | Od 1 do 8 kanałów, od 1000 do 192000 Hz, co najmniej jedna próbka, a iloczyn liczby próbek i kanałów najwyżej 48 000 000 | `AudioClip.Create: invalid length/channels/frequency.` lub `AudioClip.Create: clip is too large to be created at runtime.` |

Gra kieruje źródła dźwięku dodane przez skrypt za pomocą `AddComponent` do miksera efektów dźwiękowych świata. Dźwięk odtwarzany przez `AudioSource.PlayClipAtPoint` zalicza do dźwięków świata, jeśli wywołanie pochodzi ze skryptu świata, a w pozostałych przypadkach do dźwięków propa.

Przy wyładowywaniu świata gra cofa globalne zmiany wprowadzone przez jego skrypty. Przywraca `Time.timeScale` do 1, grawitację do `(0, -9.81, 0)`, maski kolizji warstw 2D oraz ustawienia cieni do wartości domyślnych. Resetuje zapisane przez skrypt globalne właściwości shaderów, zwalnia zachowane przez niego tymczasowe tekstury renderowania i usuwa utworzone przez niego dane NavMesh, połączenia oraz ustawienia agentów.

## Przechowywanie plików [#file-storage]

Pełne API opisano na stronie [Przechowywanie plików](file-storage.md).

| Limit | Wartość |
| --- | --- |
| Limit miejsca | Zależy od wyboru gracza na stronie uprawnień. Wynosi 4 MB, jeśli gracz zaakceptował domyślną wartość z prośby o uprawnienie, lub 0, jeśli nigdy nie odpowiedział. Każdy zapisany plik zajmuje w ramach limitu tyle miejsca, ile jego dane, dodatkowe 129 bajtów oraz nazwa. Próba zapisu przekraczającego limit powoduje wyjątek i niczego nie zapisuje. |
| Liczba plików | 1000 na świat, łącznie z plikiem indeksu samej gry. |
| Nazwy plików | Najwyżej 100 znaków ASCII, z wyłączeniem znaków niedozwolonych w nazwach plików w systemie Windows. |
| Dostępność | Tylko w skryptach światów, po przyznaniu przez gracza uprawnienia File Storage. W bieżącym buildzie gry utworzenie pliku wymaga także uprawnienia Read User Files. |

## Komunikacja sieciowa [#networking]

Strona [Komunikacja sieciowa](networking.md) opisuje zastosowanie tych wartości przy kolejkowaniu i grupowaniu wiadomości. Każda wczytana kopia zawartości ma własny budżet.

| Limit | Wartość | Skutek przekroczenia |
| --- | --- | --- |
| Rozmiar wiadomości | 8113 bajtów danych wiadomości | Gra odrzuca wiadomość podczas wywołania `SendMessage`, bez błędu |
| Stałe tempo wysyłania | 8 KB na sekundę | Wiadomości czekają w kolejce |
| Chwilowy limit wysyłania | 32 KB | Wiadomości czekają do uzupełnienia puli |
| Kolejka | 256 KB | Gra odrzuca nowe wiadomości bez błędu |

## Koszt pierwszego budowania i wczytywania [#startup-cost]

Przy pierwszym budowaniu na danym komputerze CCK pobiera .NET SDK, WASI SDK i moduł WASM CCK do folderu narzędzi budowania CVR. Podczas kolejnych operacji budowania korzysta z pobranych plików. Gra działa podobnie. Przy pierwszym wczytaniu zawartości kompiluje moduł i zapisuje wynik w pamięci podręcznej, z której korzysta przy kolejnych, znacznie szybszych wczytaniach.

## Praca w ramach limitów [#staying-inside-the-limits]

| Operacje niewskazane | Przyczyna i zalecenie |
| --- | --- |
| Długie pętle w ramach pojedynczego zdarzenia | W propach i avatarach czas jednego wywołania nie może przekroczyć 50 ms, a po wyczerpaniu puli wynosi 2 ms. Rozłóż pracę na kilka klatek. |
| Alokacja dużych tablic w każdej klatce | Zużycie pamięci rośnie, a pamięć nie jest zwracana. Alokuj tablicę raz i używaj jej ponownie. |
| Wiele wywołań Unity lub CVR w każdej klatce przez pojedynczy komponent skryptu | Każde wywołanie wiąże się z kosztem przekazania sterowania do gry. Przechowuj wartości w pamięci podręcznej i grupuj operacje (patrz [Wydajność](performance.md)). |
| Odpytywanie każdego gracza w każdej klatce | Prowadź własną listę na podstawie zdarzeń `OnPlayerJoined` i `OnPlayerLeft`. |
| Wysyłanie stanu w każdej klatce | Wysyłaj stan po zmianie i ogranicz rozmiar często wysyłanych wiadomości. |

## Powiązane strony [#related]

Strona [Wydajność](performance.md) opisuje sposoby pracy w ramach budżetu czasu obliczeń, [Cykl życia skryptu](runtime-lifecycle.md) wymienia wywołania korzystające z tego budżetu, a [Błędy kompilatora i debugowanie](errors-and-debugging.md) pokazuje wpisy w logu związane z tymi limitami.
