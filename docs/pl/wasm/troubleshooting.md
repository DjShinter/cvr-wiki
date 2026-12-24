---
title: Rozwiązywanie problemów z WASM
description: Objawy, przyczyny i rozwiązania najczęstszych problemów z budowaniem i działaniem skryptów CVR WASM.
tags: [wasm, troubleshooting]
sourceHash: "46b629471d2f"
---

Ten przewodnik opisuje objawy, przyczyny i rozwiązania problemów, które najczęściej pojawiają się przy pisaniu skryptów CVR WASM. Obejmuje budowanie w Unity wraz z etapem publikowania przez CCK, działanie skryptów w grze oraz błędy w logice uprawnień, serializacji, komunikacji sieciowej i przechowywania plików.

Artykuł [Błędy kompilatora i debugowanie skryptów WASM](errors-and-debugging.md) zestawia wszystkie kody diagnostyczne walidatora oraz błędy kompilatora C# i ich przyczyny w ChilloutVR. Wskazuje również, gdzie znajduje się log gry i których wpisów w nim szukać.

## Problemy podczas budowania [#build-time]

### Dlaczego CCK przy pierwszej próbie zbudowania projektu zatrzymuje się na komunikacie „Installing...”? [#first-cck-build-hangs-at-installing]

Podczas pierwszego budowania pasek postępu może dłużej niż kilka minut wyświetlać „Installing .NET SDK” lub „Installing WASI SDK”, ponieważ CCK pobiera wtedy .NET SDK, WASI SDK i moduł WASM dla CCK do folderu `ChilloutVR/CVRBuildTools/` w lokalnym katalogu danych aplikacji. Poczekaj, aż pobieranie się zakończy. Przy kolejnych próbach CCK skorzysta z zapisanych plików. Jeśli pobieranie rzeczywiście się zatrzymało, usuń niekompletne foldery `local-dotnet/` lub `wasi-sdk/` i ponów budowanie. Metoda `WasmBuildUtility.EnsureDotnetInstalled` pobierze brakujące pliki ponownie.

### Dlaczego w klasie pochodnej WasmBehaviour występuje `error CS0103`? [#error-cs0103-inside-a-wasmbehaviour-subclass]

W panelu Console w Unity pojawia się komunikat `The name 'Foo' does not exist in the current context`, choć typ jest poprawnie zaimportowany. Przy publikowaniu WASM `Microsoft.NET.Sdk` korzysta z bibliotek warstwy pośredniej modułu WASM dla CCK zamiast z pełnej biblioteki `UnityEngine`. Gdy w tej warstwie brakuje typu, jak w przypadku `UnityEngine.Application`, polecenie dotnet publish zgłasza błąd mimo udanej kompilacji w edytorze. Usuń odwołanie do tego typu albo zastąp je wywołaniem dostępnym przez powiązanie. Brakujące typy i metody wymienia artykuł [Niedostępne API](api/not-exposed.md).

### Dlaczego `error NETSDK1005` wskazuje brak zgodnej platformy docelowej .NET? [#error-netsdk1005-no-matching-frameworks]

Jeśli dotnet publish zgłasza błąd platformy docelowej .NET, zainstalowana wersja dotnet jest inna niż wymagana przez `WasmBuildUtility.DotnetVersion` (w obecnej wersji CCK jest to `10.0.100-preview.5.25277.114`). Usuń podfolder `local-dotnet` z folderu `CVRBuildTools` i ponów budowanie, aby CCK zainstalował dokładnie tę wersję.

### Co oznacza `WasmCompilationException: Failed To Compile Wasm`? [#wasmcompilationexception-failed-to-compile-wasm]

Gdy budowanie w CCK kończy się tym wyjątkiem, bezpośrednio nad nim widać co najmniej jeden wpis z `error`, zwykle `error CS*`. Treść wyjątku podaje też kod zakończenia polecenia `dotnet publish` i przytacza wszystkie wiersze jego wyjścia poza ostrzeżeniami. Wyjątek oznacza, że kompilacja skryptu po stronie WASM zakończyła się błędami, więc przewiń panel Console w górę i popraw błędy wskazane w tych wpisach. Najczęstsze przyczyny to użycie API bez powiązania (opisane wyżej), odwołanie do metody generycznej, którego nie da się rozwiązać bez refleksji wyłączonej przez `IlcDisableReflection=true`, oraz metody `async void` zwracające `Task` poza zakresem `Update` lub funkcji obsługi zdarzenia.

### Dlaczego ILC zgłasza błędy związane z refleksją? [#ilc-complains-about-reflection]

Ostrzeżenia `IL2026` / `IL3050` / `IL3002` z komunikatem „Using dynamic code” są traktowane jak błędy, gdy kod potrzebuje refleksji podczas działania, a domyślny plik csproj zawiera ustawienie `<IlcDisableReflection>true</IlcDisableReflection>`. Najlepiej usuń użycie refleksji z kodu, ponieważ API Unity dostępne przez powiązania prawie nigdy jej nie wymaga. Refleksję można też włączyć ustawieniem `CCKWasmProjectDescriptor.enableReflection = true`, co jednak znacznie zwiększa rozmiar modułu.

## Błędy podczas działania widoczne w logu CVR [#runtime-errors-visible-in-the-cvr-log]

Gdy powiązanie przekazuje wyjątek do skryptu, host zapisuje go także w logu CVR w postaci `<import> threw <Type>, dispatching to the wasm module to handle.`. Wpis wskazuje nazwę importu, na przykład `Transform_set_position_1`.

### Co oznacza `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`? [#wasmaccessdeniedexception-x-requires-self-scope-the-target-object-is-externalcontent]

Skrypt próbuje zapisać wartość w obiekcie spoza hierarchii zawartości, do której należy, na przykład w avatarze innego gracza albo w obiekcie świata, do którego odwołuje się z propa. Dane obiektów zewnętrznych można odczytywać, lecz zapis wymaga odwołania do obiektu podrzędnego w hierarchii głównego obiektu zawartości skryptu. Zakres `None` oznacza, że obiekt docelowy należy do prefabu jako zasobu projektu. Użyj jego instancji na scenie.

### Co oznacza `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`? [#wasmaccessdeniedexception-x-requires-self-owner-context-this-script-runs-as-other]

Wywołanie, na przykład `Prop.Destroy`, działa wyłącznie na kliencie właściciela zawartości, czyli w przypadku propa na kliencie gracza, który go przywołał. Przed wywołaniem sprawdź warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` albo wyślij wiadomość sieciową do właściciela, aby jego klient wykonał tę operację.

### Dlaczego każde wywołanie API Unity w skrypcie avatara zgłasza wyjątek? [#every-unity-call-throws-in-an-avatar-script]

Skrypt avatara zgłasza `WasmAccessDeniedException` z komunikatem „this script runs as None” nawet przy odczycie właściwości takiej jak `transform.position`, choć ten sam skrypt działa w trybie testowym CCK i w propach. Klient przypisuje głównym obiektom avatarów kontekst obiektu i kontekst właściciela `None`. Żadna maska dostępu nie dopuszcza wartości `None` (szczegóły w artykule [Uprawnienia i kontrola dostępu](permissions.md#layer-2-the-script-context)). W bieżącym buildzie gry nie da się usunąć tego problemu z poziomu skryptu. W skrypcie avatara korzystaj wyłącznie z wywołań, które nie sprawdzają dostępu, albo przenieś tę logikę do propa lub świata.

### Dlaczego skrypt nie działa, choć nie zgłasza błędu? [#the-script-silently-does-nothing]

Jeśli wywołanie nie przynosi efektu ani nie zostawia wpisu w logu, zwykle zachodzi jeden z poniższych przypadków.

| Przyczyna | Sposób sprawdzenia |
| --- | --- |
| Funkcja jest dostępna tylko w światach, a skrypt działa w propie lub avatarze. Linker propa nie udostępnia funkcji, więc import wskazuje na pustą implementację. | Szczegóły w artykułach [Wykaz powiązań API](api/bindings-surface.mdx) i [Architektura](architecture.md#what-only-the-world-linker-has). |
| W tej wersji klienta funkcja nie ma żadnego powiązania. | Poszukaj w grze klasy powiązań danego typu, na przykład `WasmScripting.Bindings.UnityEngine.TransformLinks`, klasę zapewniającą zgodność `WasmScripting.Bindings.Legacy2022.Legacy2022Links` lub klasy powiązań CVR, takie jak `PlayerBindings`. |
| Skrypt wywołuje przeciążenie spoza tych, które mają powiązania w propach i avatarach. W bieżącym buildzie gry dotyczy to `new Texture2D(...)` i `Graphics.DrawMeshInstanced`. W propach powiązania mają jedynie przeciążenia dodane przez importy zapewniające zgodność z Unity 2022. | W [dokumentacji typów](api/types/) oznaczenie przy danej składowej wskazuje, które przeciążenie działa. |
| Moduł CCK deklaruje API, dla którego gra nie udostępnia powiązania (`CVR.CVRClone`). | Zobacz [Niedostępne API](api/not-exposed.md#in-the-module-but-not-callable). |
| Wywołanie pustej implementacji zwraca obiekt o uchwycie `0`, którego sprawdzenie pod kątem wartości null nie wykrywa. Kolejne wywołanie na tym obiekcie kończy się więc błędem albo działa na innym, niepowiązanym obiekcie. | Sprawdź typ zawartości przed wywołaniem, zamiast polegać na sprawdzeniu zwróconej wartości. |
| Nazwa metody obsługi zdarzenia nie odpowiada dokładnie wpisowi w typie wyliczeniowym `UnityEvents` lub `GameEvents`. | Użyj nazwy `OnWorldPermissionsChanged` zamiast `OnPermissionsResult`. |
| CCK nie przepiął trwałego wywołania UnityEvent. | Sprawdź, czy celem jest klasa pochodna `WasmBehaviour`, i ponów budowanie. |
| Zabezpieczenie ogranicza wartość. Na przykład `Light.cullingMask` wyklucza warstwy od 13 do 15, a odległość renderowania cieni ma górną granicę. | Zobacz [Limity](limits.md#guards). |

Porównaj nazwy metod obsługi zdarzeń z wpisami w typach wyliczeniowych `WasmScripting.Enums.UnityEvents` i `GameEvents`, a wywołania z wykazem powiązań. Kod, który może działać wyłącznie w świecie, umieść w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### Dlaczego w logu pojawia się `TrapException`? [#trapexception-in-the-log]

Wywołanie przekroczyło budżet czasu obliczeń albo w module WASM wystąpiła pułapka, na przykład wskutek odwołania poza zakresem pamięci, wykonania instrukcji oznaczającej nieosiągalny kod lub wystąpienia nieobsłużonego wyjątku w module. Jeżeli wykonanie zostanie przerwane podczas wczytywania lub tworzenia instancji komponentu skryptu, środowisko oznaczy maszynę wirtualną jako uszkodzoną i przestanie obsługiwać jej zdarzenia. Jeśli pułapka wystąpi podczas obsługi późniejszego zdarzenia, błąd trafi do logu, a maszyna wirtualna będzie działać dalej. Przekroczenie budżetu w `Update` powtarza się więc w każdej klatce.

Rozłóż kosztowne operacje na kilka klatek, unikaj długich pętli przebiegających po liście graczy lub obiektów sceny i przechwytuj spodziewane wyjątki w funkcjach obsługi zdarzeń. W propach i avatarach budżet wynosi 50 ms na wywołanie i 50 ms obliczeń na sekundę, a w światach oba limity wynoszą 200 ms (szczegóły w artykule [Limity](limits.md#compute-budget)).

### Dlaczego wywołanie związane z teksturą, shaderem lub fizyką zgłasza `InvalidOperationException`? [#invalidoperationexception-from-a-texture-shader-or-physics-call]

Zabezpieczenie odrzuca argumenty, jeśli zawierają tekstury przekraczające 16 384 piksele lub 1 GiB, niezainicjalizowane tekstury, globalne właściwości shadera bez prefiksu `_CCK`, `_AudioTexture` lub `_Udon`, grawitację powyżej 1000 albo wartości nieskończone lub NaN. Przestrzegaj ograniczeń podanych w artykule [Limity](limits.md#guards).

### Dlaczego `OnWorldPermissionsChanged` nie reaguje na zmianę uprawnień? [#onworldpermissionschanged-never-fires]

Gdy gracz zmienia uprawnienie w interfejsie CVR, skrypt nie reaguje, jeśli nazwa metody różni się od wpisu w typie wyliczeniowym albo jeśli metoda jest statyczna lub przyjmuje parametry. Metoda może być prywatna, ponieważ mechanizm wyszukiwania używa flag `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`, ale musi mieć zero parametrów. Sprawdź, czy jej sygnatura ma dokładnie postać `void OnWorldPermissionsChanged()`.

## Zmiany zachowania skryptu po ponownym zbudowaniu [#runtime-silent-behaviour-changes-after-rebuild]

### Dlaczego pole publiczne po ponownym zbudowaniu wraca do wartości domyślnej? [#public-field-reset-after-rebuild]

Jeśli po zbudowaniu projektu przez CCK pole wraca do wartości domyślnej mimo ustawienia innej wartości w panelu Inspector w Unity, sam modyfikator `public` nie wystarcza. Pole ma nieobsługiwany typ albo klasa zawierająca pole nie ma atrybutu `[WasmSerialized]`. Wybierz typ wymieniony w artykule [Serializacja](serialization.md) lub, w przypadku własnego typu, dodaj do klasy atrybut `[WasmSerialized]`.

### Dlaczego pole prywatne traci wartość przy każdym wczytaniu? [#private-field-resets-on-every-load]

Prywatny licznik lub pamięć podręczna, które mają zachować stan przy ponownym wczytaniu skryptu, zaczynają od zera, ponieważ pola prywatne domyślnie nie podlegają serializacji. Dodaj do pola atrybut `[WasmSerialized]`.

### Dlaczego pole publiczne nie wraca do wartości początkowej? [#public-field-unexpectedly-persists]

Stan interfejsu lub licznik diagnostyczny zachowuje poprzednią wartość, ponieważ pola publiczne domyślnie podlegają serializacji. Aby pole wracało do stanu początkowego, dodaj do niego atrybut `[NonWasmSerialized]`.

## Komunikacja sieciowa [#networking]

### Dlaczego `Networking.SendMessage` nie wysyła wiadomości, choć nie zgłasza błędu? [#networkingsendmessage-silently-fails]

Jeśli po wywołaniu `Networking.SendMessage(...)` żaden inny klient nie odbiera wiadomości, jedną z przyczyn może być przekroczenie limitu danych wiadomości (8113 bajtów) lub rozmiaru kolejki (256 KB). W obu przypadkach `Networking.WillMessageBeDropped(size)` zwraca true. Sprawdź też chwilowy limit wysyłania przez `Networking.NetworkCloggedPercentage()` i wysyłaj rzadziej, dopóki wynik jest wysoki. Bywa również, że identyfikatory w `playerIds` wskazują wyłącznie graczy, którzy wyszli, albo tylko lokalnego gracza. Odbiór własnej wiadomości rozsyłanej do wszystkich wymaga ustawienia `loopback: true`.

Zależnie od przyczyny podziel dane wiadomości na mniejsze części, wysyłaj je rzadziej lub odśwież listę graczy. Wszystkie reguły odrzucania wiadomości opisuje artykuł [Komunikacja sieciowa](networking.md).

### Dlaczego funkcje obsługi zdarzeń wykonują się na niewłaściwych klientach? [#handlers-fire-on-the-wrong-client]

Kod przeznaczony dla jednego klienta może wykonać się u wszystkich graczy albo u żadnego, ponieważ każdy klient uruchamia ten sam skrypt, a o tym, który z nich zarządza stanem, decyduje sam skrypt. Warunek `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject` zablokuje wykonanie kodu na wszystkich klientach. W bieżącym buildzie gry `GetInstanceOwner()` ma pustą implementację, która nie zwraca żadnego gracza, więc porównanie zawsze daje fałsz.

Wybierz w skrypcie gracza, który ma zarządzać stanem. Na każdym kliencie wyznacz gracza o najniższym identyfikatorze sieciowym spośród wyników `Player.GetAllPlayers()`. Dzięki temu wszyscy klienci wskażą tę samą osobę. Zakończ obsługę od razu, jeśli wybranym graczem nie jest `LocalPlayer.PlayerObject`, a przy odbiorze przyjmuj stan wyłącznie od wyznaczonego gracza. Funkcję pomocniczą oraz obsługę dołączania i wychodzenia opisuje artykuł [Komunikacja sieciowa](networking.md#authority-patterns). W skrypcie propa zastosuj warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, aby stanem zarządzał gracz, który przywołał propa.

## Przechowywanie plików [#file-storage]

### Dlaczego wywołania `FileStorage` zgłaszają wyjątek albo nie przynoszą efektu? [#filestorage-calls-throw-or-do-nothing]

Skrypty propów i avatarów mają do dyspozycji jedynie puste implementacje tych funkcji, więc ich wywołania nie przynoszą efektu ani nie zgłaszają wyjątku. W skrypcie świata te same wywołania zgłaszają wyjątek z komunikatem „File Storage API is currently not permitted.”, dopóki gracz nie przyzna uprawnienia `FileStorageApiAllowed`.

Przenieś obsługę plików ze skryptu avatara lub propa do skryptu świata i w nim ustal, który klient ma zapisywać pliki. W skrypcie świata wywołaj `WorldPermissions.Request(...)` raz w `Start`, a z `FileStorage` korzystaj tylko wtedy, gdy `CurrentPermissions.FileStorageApiAllowed` ma wartość prawdziwą.

### Dlaczego pierwsza próba zapisu zgłasza `ArgumentNullException`? [#the-first-save-throws-argumentnullexception]

Nawet po uzyskaniu uprawnienia do przechowywania plików próba zapisu nowego pliku zgłasza `ArgumentNullException`. Ten sam wyjątek zgłaszają `ReadFile`, `GetFileSize` i `DeleteFile`, jeśli podana nazwa nie odpowiada istniejącemu plikowi. W bieżącym buildzie gry wyszukiwanie pliku pod taką nazwą zwraca pusty wynik, chyba że gracz przyznał także uprawnienie `FileStorageReadRawFiles`. Wystąp o `FileStorageReadRawFiles = true` wraz z `FileStorageApiAllowed` i przed odczytem sprawdź `FileExists`. Problem nie występuje w trybie testowym CCK w edytorze, ponieważ CCK 4.0.3-Preview.2-WASM zawiera nowszy kod obsługi plików niż bieżący build gry. Pełne zestawienie różnic zawiera artykuł [Przechowywanie plików](file-storage.md#differences-in-the-current-game-build).

### Dlaczego zapis kończy się błędem, gdy świat zbliża się do limitu? [#quota-exceeded]

Gdy świat zbliża się do limitu, zapis zaczyna kończyć się błędem. Dzieje się tak, gdy po zapisie łączny rozmiar plików w folderze `LocalStorage` danego świata przekroczyłby `FileStorageStorageLimit` albo gdy w folderze jest już 1000 plików. Przed zapisem usuń pliki albo poproś o wyższy limit, ponownie wywołując `WorldPermissions.Request` z większą wartością `FileStorageStorageLimit`.

## Przepinanie trwałych wywołań UnityEvent [#unityevent-rewiring]

### Dlaczego trwałe wywołanie nie dociera do skryptu? [#persistent-call-doesnt-reach-the-script]

Jeśli przycisk w Unity wyzwala zdarzenie, a moduł WASM nie uruchamia metody, zwykle przyczyną jest jeden z poniższych problemów.

| Przyczyna | Rozwiązanie |
| --- | --- |
| Celem trwałego wywołania nadal jest typ `WasmBehaviour` zamiast typu używanego w grze. Po zbudowaniu projektu sprawdź cel w panelu Inspector, gdzie powinien widnieć typ `WasmRuntimeBehaviour`. | Zbuduj projekt ponownie przez CCK, aby jeszcze raz przepiąć wywołanie. |
| Metoda skryptu nie ma modyfikatora `public`, którego wymaga mechanizm przepinania. | Oznacz metodę jako publiczną. |
| Metoda przyjmuje więcej niż jeden parametr, a mechanizm obsługuje tylko metody z jednym parametrem lub bez parametrów. | Spakuj wartości do struktury i przekaż ją w jednym argumencie w postaci ciągu znaków lub bajtów. |

## Zgłaszanie problemów [#asking-for-help]

Podaj w zgłoszeniu wersje CCK i Unity, ustawienia przełączników `CCKWasmProjectDescriptor` i dokładną treść wpisu z błędem. Przy problemie z budowaniem skopiuj wpis z panelu Console w Unity, a przy błędzie podczas działania gry z pliku `Player.log`, którego lokalizację podaje artykuł [Błędy kompilatora i debugowanie skryptów WASM](errors-and-debugging.md#where-the-log-is). Dołącz możliwie krótki skrypt odtwarzający problem, najlepiej w postaci różnic względem jednego z [przykładów](/wasm/examples/).

## Powiązane artykuły [#related]

Artykuł [Uprawnienia i kontrola dostępu](permissions.md) opisuje podział linkerów i sprawdzanie dostępu, a [Uprawnienia świata](world-permissions.md) wyjaśniają, jak skrypt prosi o uprawnienia i jak gracz je przyznaje. Artykuł [Przepinanie zdarzeń Unity](unity-events-rewiring.md) omawia mechanizm podmiany celów trwałych wywołań.
