---
title: "Animator Driver (zachowanie stanu)"
description: "Zachowanie stanu ustawiające, kopiujące, losujące lub obliczające parametry komponentu Animator przy wejściu w stan lub wyjściu z niego."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Zachowanie stanu Animator Driver wykonuje jedną listę zadań dotyczących parametrów przy wejściu w stan animacji, a drugą przy wyjściu z niego. Każde zadanie zapisuje wartość jednego parametru na podstawie stałej, innego parametru, liczby losowej lub prostego obliczenia. Nadaje się do obsługi liczników, losowego wyboru animacji bezczynności, logiki menu oraz innych czynności, które mają być wykonywane raz przy każdej zmianie stanu.

Zachowanie Animator Driver należy do stanu komponentu Animator. Istnieje również osobny komponent [CVR Animator Driver](/cck/components/cvr-animator-driver), umieszczany na obiekcie GameObject, który w każdej klatce kopiuje animowane wartości zmiennoprzecinkowe do innych komponentów Animator.

## Pola [#fields]

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | pusta lista | Zadania wykonywane w kolejności wpisów na liście przy wejściu w stan. Etykieta On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | pusta lista | Zadania wykonywane w kolejności wpisów na liście przy wyjściu ze stanu. Etykieta On Exit Tasks. |
| `localOnly` | `bool` | `false` | Pomija zadania na zdalnych kopiach avatara i w propach przywołanych przez innych graczy. Zobacz [Zasady synchronizacji](#sync-rules). |

W panelu Inspector każde zadanie ma postać formuły, na przykład `Counter = Counter + 1`. Polecenia w menu umożliwiają przenoszenie pojedynczego zadania lub wszystkich zadań między listami wejścia i wyjścia. Edycja zachowania w trybie odtwarzania jest niedostępna.

## Pola zadania [#task-fields]

Każdy wpis na obu listach zawiera następujące pola.

| Nazwa | Typ | Wartość domyślna | Opis |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typ parametru docelowego: `None`, `Float`, `Int`, `Bool` lub `Trigger`. Edytor uzupełnia go na podstawie kontrolera animacji po wybraniu parametru. |
| `targetName` | `string` | puste | Nazwa parametru, do którego trafi wynik. |
| `op` | `Operator` | `Set` | Operacja opisana w tabeli poniżej. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Źródło każdego argumentu: `Static`, `Parameter` lub `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Wartość stała w przypadku `Static` lub minimum w przypadku `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maksymalna wartość dla `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Typ parametru źródłowego dla `Parameter`. |
| `aName`, `bName`, `cName` | `string` | puste | Nazwa parametru źródłowego dla `Parameter`. |

Argument typu `Random` przyjmuje wartość zmiennoprzecinkową wylosowaną przez `Random.Range(min, max)`. Przy argumencie typu `Parameter` wartość parametru Bool jest odczytywana jako `1` lub `0`, Int przez `GetInteger`, a Float przez `GetFloat`. Dla źródła typu Trigger lub `None` odczyt daje `0`.

## Operatory [#operators]

Argument A jest odczytywany zawsze, B przy każdym operatorze poza `Set`, `IPart` i `FPart`, a C wyłącznie przy `Conditional`. Każdy wynik do momentu zapisu ma postać liczby zmiennoprzecinkowej.

| Operator | Wynik |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (reszta z dzielenia liczb zmiennoprzecinkowych w C#, zachowuje znak A) |
| `Power` | A podniesione do potęgi B |
| `Log` | Logarytm z A przy podstawie B |
| `Equal`, `NotEqual` | `1` lub `0`, na podstawie porównania przez `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` lub `0` |
| `IPart` | A zaokrąglone w dół do liczby całkowitej |
| `FPart` | A pomniejszone o A zaokrąglone w dół do liczby całkowitej |
| `LogicalAnd`, `LogicalOr` | `1` lub `0`, przy czym wartości od `0.5` wzwyż oznaczają prawdę |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | Operacja bitowa na A i B po konwersji na `int` z odrzuceniem części ułamkowych |
| `LeftShift`, `RightShift` | Przesunięcie bitowe A o B po konwersji A na `int` z odrzuceniem części ułamkowej |
| `RotateLeft`, `RotateRight` | Cykliczne przesunięcie bitowe A o B modulo 32 po konwersji A na `int` z odrzuceniem części ułamkowej |
| `Conditional` | B, jeśli A wynosi co najmniej `0.5`, w przeciwnym razie C |

W buildzie gry dwa operatory mają nazwy `LessThen` i `MoreThen`. Ponieważ operatory są zapisywane jako liczby, różnica pisowni nie ma znaczenia dla kontrolera animacji.

Podczas zapisu wyniku parametr docelowy typu Bool przyjmuje wartość prawdziwą od `0.5` wzwyż, a wynik dla typu Int jest zaokrąglany do najbliższej liczby całkowitej (wartość dokładnie w połowie, na przykład `2.5`, jest zaokrąglana do liczby parzystej). Parametr typu Trigger zostaje ustawiony, gdy wynik wynosi co najmniej `0.5`. Niższy wynik nie wywołuje żadnego działania w komponentach Animator propów i światów ani w podrzędnych komponentach Animator avatarów. Jednak w głównym komponencie Animator lokalnego avatara lub lokalnej kopii avatara innego gracza resetuje wyzwalacz, który został wcześniej ustawiony, ale nie został jeszcze wykorzystany przez przejście między stanami.

## Wejście w stan i wyjście ze stanu [#enter-and-exit]

Przy wejściu w stan zachowanie wykonuje po kolei wszystkie zadania wejścia, a następnie nie podejmuje żadnych działań aż do wyjścia ze stanu, kiedy wykonuje kolejno wszystkie zadania wyjścia. Zadania odczytują parametry w chwili wykonania, dlatego kolejne zadanie na tej samej liście widzi wartość zapisaną przez wcześniejsze, o ile zapis trafił bezpośrednio do komponentu Animator. W CCK, w trybie odtwarzania Unity, Animator Driver zapisuje parametry bezpośrednio w komponencie Animator, bez stosowania zasad synchronizacji.

## Zasady synchronizacji [#sync-rules]

Przy pierwszym wykonaniu zachowanie ustala rodzaj komponentu Animator, do którego należy (zobacz [Zachowania stanów](/cck/state-behaviours/)). Od tego zależy, czy zadania zostaną wykonane oraz w jaki sposób zachowanie zapisze wynik.

| Komponent Animator | Kiedy działa | Sposób zapisu |
| --- | --- | --- |
| Główny komponent lokalnego avatara | Zawsze | Tak samo jak przy zapisie z menu Advanced Settings. Synchronizowane parametry są przesyłane pozostałym graczom w zwykły sposób, a parametry tylko do odczytu są pomijane (zobacz [Mechanizmy zapisu parametrów](/avatars/parameter-setters)). |
| Główny komponent avatara innego gracza | Tylko przy wyłączonej opcji Local Only | Wyłącznie w lokalnej kopii avatara tego gracza. Zapis nie opuszcza lokalnego klienta. |
| Komponent propa na kliencie gracza, który przywołał propa | Zawsze | Jeśli synchronizowana wartość komponentu [CVR Spawnable](/cck/components/cvr-spawnable) używa tej nazwy parametru, zachowanie zapisuje tę wartość, a gra synchronizuje ją z pozostałymi graczami. W przeciwnym razie zapis trafia bezpośrednio do komponentu Animator. |
| Komponent propa na klientach pozostałych graczy | Tylko przy wyłączonej opcji Local Only | Bezpośrednio w komponencie Animator. Zapis pozostaje na danym kliencie. |
| Komponenty Animator światów i podrzędne komponenty Animator avatarów | Zawsze, niezależnie od Local Only | Bezpośrednio w komponencie Animator, na każdym kliencie. |

W praktyce włącz Local Only, gdy zachowanie zapisuje synchronizowany parametr. Właściciel obliczy wartość raz, a pozostali gracze otrzymają ją przez synchronizację, bez ryzyka konfliktu zapisów na zdalnych klientach. Pozostaw opcję wyłączoną, gdy każdy klient ma samodzielnie obliczać wartość, na przykład w przypadku lokalnego parametru avatara z prefiksem `#`. Każdy klient wykonujący zadanie losuje argumenty niezależnie. Wartość losowa będzie zatem taka sama dla wszystkich graczy tylko wtedy, gdy właściciel zapisze wynik losowania w synchronizowanym parametrze.

Podrzędne komponenty Animator avatarów zaliczają się do kategorii pozostałych komponentów Animator. Przypisany do nich Animator Driver działa na każdym kliencie niezależnie od opcji Local Only i nigdy nie korzysta z synchronizacji parametrów avatara.

## Avatary, propy i światy [#avatars-props-and-worlds]

| Zawartość | Uwagi |
| --- | --- |
| Avatary | Działa w głównym komponencie Animator z pełną synchronizacją dla gracza korzystającego z avatara. Sposób przekazywania zapisanej wartości pozostałym graczom opisuje strona [Mechanizmy zapisu parametrów](/avatars/parameter-setters). |
| Propy | Gracz, który przywołał propa, ustawia synchronizowane wartości według nazw parametrów. U pozostałych graczy zadania są wykonywane wyłącznie przy wyłączonej opcji Local Only, a zapisy pozostają lokalne. |
| Światy | Działa na każdym kliencie. Samo zachowanie niczego nie synchronizuje, dlatego jako źródło stosuj wartości, które są już zgodne na wszystkich klientach. |

## Powiązane strony [#related]

Ten sam typ jest również dostępny w Lua, zobacz [Powiązania CCK](/lua/api/bindings-cck).
