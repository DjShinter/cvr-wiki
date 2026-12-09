---
title: "Animator Driver (zachowanie stanu)"
description: "Zachowanie stanu, które ustawia, kopiuje, losuje lub oblicza parametry komponentu Animator przy wejściu w stan i wyjściu z niego."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Zachowanie Animator Driver wykonuje jedną listę zadań przy wejściu w stan komponentu Animator, a drugą przy wyjściu z niego. Każde zadanie zapisuje jeden parametr na podstawie stałej, innego parametru, wartości losowej lub prostego obliczenia. Użyj tego zachowania do obsługi liczników, losowego wyboru animacji bezczynności, logiki menu i innych operacji wykonywanych raz przy zmianie stanu.

Zachowanie Animator Driver jest przypisane do stanu komponentu Animator. Osobny komponent [CVR Animator Driver](/cck/components/cvr-animator-driver) znajduje się na obiekcie GameObject i w każdej klatce kopiuje animowane wartości zmiennoprzecinkowe do innych komponentów Animator.

## Pola [#fields]

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | pusta lista | Zadania wykonywane w kolejności z listy w `OnStateEnter`. Etykieta w edytorze to On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | pusta lista | Zadania wykonywane w kolejności z listy w `OnStateExit`. Etykieta w edytorze to On Exit Tasks. |
| `localOnly` | `bool` | `false` | Pomija zadania w zdalnych kopiach avatara i w propach przywołanych przez innych graczy. Zobacz [Zasady synchronizacji](#sync-rules). |

Panel Inspector pokazuje każde zadanie jako formułę, na przykład `Counter = Counter + 1`. Polecenia w menu pozwalają przenieść jedno zadanie lub wszystkie zadania między listami wejścia i wyjścia. Zachowania nie można edytować w trybie odtwarzania.

## Pola zadania [#task-fields]

Każdy wpis ma typ `ABI.CCK.Components.AnimatorDriverTask`.

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typ parametru docelowego. Dostępne wartości to `None`, `Float`, `Int`, `Bool` i `Trigger`. Po wybraniu parametru edytor pobiera typ z kontrolera. |
| `targetName` | `string` | puste | Nazwa parametru docelowego. |
| `op` | `Operator` | `Set` | Operacja opisana w tabeli poniżej. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Źródło każdego argumentu. Dostępne wartości to `Static`, `Parameter` i `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Stała dla `Static` lub minimum dla `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maksimum dla `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Typ parametru źródłowego dla `Parameter`. |
| `aName`, `bName`, `cName` | `string` | puste | Nazwa parametru źródłowego dla `Parameter`. |

Argument `Random` pobiera wartość zmiennoprzecinkową z `Random.Range(min, max)`. Argument `Parameter` odczytuje Bool jako `1` lub `0`, Int przez `GetInteger`, a Float przez `GetFloat`. Źródło typu Trigger lub `None` daje `0`.

## Operatory [#operators]

Zachowanie zawsze odczytuje argument A. Argument B odczytuje dla wszystkich operatorów poza `Set`, `IPart` i `FPart`, a argument C tylko dla `Conditional`. Do chwili zapisu każdy wynik jest liczbą zmiennoprzecinkową.

| Operator | Wynik |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (reszta z dzielenia liczb zmiennoprzecinkowych w C#, ze znakiem A) |
| `Power` | A do potęgi B |
| `Log` | Logarytm z A o podstawie B |
| `Equal`, `NotEqual` | `1` lub `0` po porównaniu przez `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` lub `0` |
| `IPart` | A zaokrąglone w dół do liczby całkowitej |
| `FPart` | A pomniejszone o A zaokrąglone w dół |
| `LogicalAnd`, `LogicalOr` | `1` lub `0`, przy czym wartości od `0.5` oznaczają prawdę |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | Operacja bitowa na A i B po odrzuceniu części ułamkowej i konwersji na `int` |
| `LeftShift`, `RightShift` | Przesunięcie bitowe A o B po odrzuceniu części ułamkowej A i konwersji na `int` |
| `RotateLeft`, `RotateRight` | Cykliczne przesunięcie bitowe A o B modulo 32 po odrzuceniu części ułamkowej A i konwersji na `int` |
| `Conditional` | B, jeśli A wynosi co najmniej `0.5`, w przeciwnym razie C |

W buildzie gry dwa operatory noszą nazwy `LessThen` i `MoreThen`. Gra zapisuje operatory jako liczby, więc różnica w pisowni nie wpływa na kontroler.

Przy zapisie cel typu Bool przyjmuje wartość prawdziwą od `0.5`, cel typu Int jest zaokrąglany przez `Mathf.RoundToInt`, a cel typu Trigger uruchamia się, gdy wynik wynosi co najmniej `0.5`. Niższy wynik nie uruchamia wyzwalacza.

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Po wejściu w stan zachowanie wykonuje kolejno wszystkie zadania wejścia, a potem czeka do wyjścia, kiedy wykonuje kolejno wszystkie zadania wyjścia. Zadania odczytują parametry w chwili wykonania. Jeśli wcześniejsze zadanie zapisało wartość bezpośrednio w komponencie Animator, następne zadanie z tej samej listy odczyta już zmienioną wartość. W trybie odtwarzania Unity z CCK zachowanie zapisuje wartości bezpośrednio w komponencie Animator i pomija reguły synchronizacji.

## Zasady synchronizacji [#sync-rules]

Przy pierwszym uruchomieniu zachowanie rozpoznaje rodzaj komponentu Animator (zobacz [Zachowania stanów](/cck/state-behaviours/)). Od wyniku zależy, czy zadania się wykonają i jak zostanie zapisany ich wynik.

| Komponent Animator | Kiedy działa | Sposób zapisu |
| --- | --- | --- |
| Główny komponent lokalnego avatara | Zawsze | Przez `PlayerSetup.ChangeAnimatorParam`, tak samo jak menu. Synchronizowane parametry trafiają do innych graczy, a parametry tylko do odczytu gra pomija. |
| Główny komponent avatara innego gracza | Tylko przy wyłączonym Local Only | Przez menedżera animacji zdalnej kopii. Zapis pozostaje u lokalnego klienta. |
| Komponent propa u gracza, który go przywołał | Zawsze | Jeśli wartość synchronizowana w [CVR Spawnable](/cck/components/cvr-spawnable) używa tej samej nazwy parametru, zachowanie ustawia tę wartość, a gra przesyła ją innym klientom. W przeciwnym razie zachowanie zapisuje parametr bezpośrednio w komponencie Animator. |
| Komponent propa u pozostałych graczy | Tylko przy wyłączonym Local Only | Bezpośrednio w komponencie Animator danego klienta. |
| Komponenty świata i podrzędne komponenty avatarów | Zawsze, z pominięciem Local Only | Bezpośrednio w komponencie Animator u każdego klienta. |

Włącz Local Only przy zapisie synchronizowanego parametru, aby właściciel obliczał wartość raz, a pozostali klienci otrzymywali ją przez synchronizację i nie nadpisywali samodzielnie. Pozostaw opcję wyłączoną, gdy każdy klient ma obliczać wartość niezależnie, na przykład dla lokalnego parametru avatara z prefiksem `#`. Każdy klient wykonujący zadanie losuje argumenty osobno, więc gracze otrzymają ten sam wynik tylko wtedy, gdy właściciel zapisze wylosowaną wartość w synchronizowanym parametrze.

Podrzędne komponenty Animator avatarów należą do kategorii pozostałych komponentów. Zachowanie wykonuje się na nich u każdego klienta niezależnie od Local Only i nie korzysta z synchronizacji parametrów avatara.

## Avatary, propy i światy [#avatars-props-and-worlds]

| Zawartość | Działanie |
| --- | --- |
| Avatary | Działa w głównym komponencie Animator, z pełną synchronizacją u gracza korzystającego z avatara. Strona [Mechanizmy zapisu parametrów](/avatars/parameter-setters) opisuje, jak zapis dociera do innych graczy. |
| Propy | Gracz, który przywołał propa, ustawia wartości synchronizowane według nazw parametrów. Pozostali gracze wykonują zadania tylko przy wyłączonym Local Only, a ich zapisy pozostają lokalne. |
| Światy | Działa u każdego klienta. Zachowanie samo nie synchronizuje wartości, więc jako źródeł użyj wartości, które wszyscy klienci już mają w takiej samej postaci. |

## Powiązane strony [#related]

Ten sam typ jest dostępny z Lua. Zobacz [Powiązania CCK](/lua/api/bindings-cck).
