---
title: Rozwiązywanie problemów
description: Najczęstsze problemy z kompilacją i działaniem skryptów CVR WASM oraz sposoby ich rozpoznawania i naprawy.
tags: [wasm, troubleshooting]
sourceHash: "9e8248ab9852"
---

Tu znajdziesz typowe problemy ze skryptami CVR WASM, ich objawy, przyczyny i sposoby naprawy. Część wychodzi na jaw podczas kompilacji w Unity lub publikowania przez CCK, część dopiero w grze. Osobne przypadki dotyczą logiki uprawnień, serializacji, komunikacji sieciowej i zapisu plików.

W artykule [Błędy kompilatora i debugowanie](errors-and-debugging.md) znajdziesz identyfikatory diagnostyczne walidatora, przyczyny błędów kompilatora C# w ChilloutVR, lokalizację logu gry i komunikaty, których warto w nim szukać.

## Podczas kompilacji

### Pierwsza kompilacja w CCK zatrzymuje się na „Installing...”

Podczas pierwszej kompilacji pasek postępu przez kilka minut pokazuje „Installing .NET SDK” lub „Installing WASI SDK”. Przy pierwszym uruchomieniu kompilacja pobiera .NET SDK, WASI SDK i moduł WASM dla CCK do folderu `ChilloutVR/CVRBuildTools/` w lokalnym katalogu danych aplikacji. Poczekaj, aż pobieranie się skończy. Przy kolejnych kompilacjach pliki będą już na dysku. Jeśli pobieranie rzeczywiście utknęło, usuń niekompletne foldery `local-dotnet/` lub `wasi-sdk/` i ponów kompilację. `WasmBuildUtility.EnsureDotnetInstalled` pobierze je ponownie.

### `error CS0103` w klasie pochodnej WasmBehaviour

W panelu Console w Unity pojawia się `The name 'Foo' does not exist in the current context`, choć typ jest zaimportowany. Przy publikowaniu WASM `Microsoft.NET.Sdk` korzysta z zastępczych bibliotek modułu WASM dla CCK. Pełna biblioteka `UnityEngine` jest dostępna przy kompilacji w edytorze Unity. Jeśli typu brakuje w bibliotekach zastępczych, jak w przypadku `UnityEngine.Application`, publikowanie przez dotnet zakończy się błędem mimo udanej kompilacji w edytorze. Usuń odwołanie do typu lub użyj odpowiednika dostępnego przez powiązanie. Spis brakujących elementów znajdziesz w artykule [Niedostępne API](api/not-exposed.md).

### `error NETSDK1005` i brak zgodnej platformy docelowej

Jeśli dotnet zgłasza problem z platformą docelową przy publikowaniu, zainstalowana wersja dotnet różni się od tej zapisanej w `WasmBuildUtility.DotnetVersion` (w obecnym CCK jest to `10.0.100-preview.5.25277.114`). Usuń folder `local-dotnet` z folderu `CVRBuildTools` i ponów kompilację, żeby zainstalować wymaganą wersję.

### `WasmCompilationException: Failed To Compile Wasm`

Kompilacja w CCK kończy się tym wyjątkiem. Tuż nad nim zobaczysz co najmniej jeden wiersz z `error`, zwykle `error CS*`. Treść wyjątku zawiera też kod zakończenia `dotnet publish` i powtarza wszystkie wiersze wyjścia poza ostrzeżeniami. To błędy kompilacji skryptu po stronie WASM. Przewiń panel Console w górę i popraw błędy wskazane w tych wierszach. Typowe przyczyny to użycie API bez powiązania, metoda generyczna, której nie da się rozwiązać bez refleksji przy `IlcDisableReflection=true`, oraz metody `async void`, które zwracają `Task` poza zakresem `Update` lub funkcji obsługi zdarzenia.

### ILC zgłasza problem z refleksją

Ostrzeżenia `IL2026` / `IL3050` / `IL3002` z tekstem „Using dynamic code” są traktowane jak błędy. Twój kod potrzebuje refleksji podczas działania, a w domyślnym pliku csproj obowiązuje `<IlcDisableReflection>true</IlcDisableReflection>`. Najlepiej usuń z kodu refleksję, bo API udostępnione przez powiązania z Unity prawie nigdy jej nie potrzebuje. Możesz też ustawić `CCKWasmProjectDescriptor.enableReflection = true`, ale moduł znacznie urośnie.

## Błędy widoczne w logu CVR podczas działania

Host zapisuje każdy wyjątek przekazany do skryptu przez powiązanie jako `<import> threw <Type>, dispatching to the wasm module to handle.`. W logu CVR zobaczysz więc nazwę importu, na przykład `Transform_set_position_1`.

### `WasmAccessDeniedException: X requires Self scope, the target object is ExternalContent.`

Próbujesz zapisać coś w obiekcie spoza hierarchii swojej zawartości, na przykład w awatarze innego gracza albo w obiekcie świata z poziomu rekwizytu. Obiekty zewnętrzne możesz odczytywać. Do zapisu potrzebujesz odwołania do obiektu potomnego własnego głównego obiektu. Jeśli obiekt docelowy ma zakres `None`, należy do zasobu typu prefab. Użyj jego instancji na scenie.

### `WasmAccessDeniedException: X requires Self owner context, this script runs as Other.`

Wywołanie działa wyłącznie na kliencie właściciela zawartości. W przypadku rekwizytu jest to gracz, który go przywołał. Tak działa na przykład `Prop.Destroy`. Przed wywołaniem sprawdź `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` albo wyślij wiadomość sieciową do właściciela, żeby wykonał wywołanie u siebie.

### Każde wywołanie Unity w skrypcie awatara zgłasza wyjątek

Skrypt awatara zgłasza `WasmAccessDeniedException` z komunikatem „this script runs as None”, nawet przy odczycie właściwości takich jak `transform.position`. Ten sam skrypt działa w trybie testowym CCK i w rekwizycie. Główny obiekt awatara dostaje w kliencie kontekst obiektu i kontekst właściciela `None`. Żadna maska dostępu nie akceptuje `None` (zobacz [Uprawnienia](permissions.md#layer-2-the-script-context)). W tej kompilacji gry nie da się tego naprawić z poziomu skryptu. W skrypcie awatara używaj wywołań bez sprawdzania dostępu albo przenieś logikę do rekwizytu lub świata.

### Skrypt nic nie robi i nie zgłasza błędu

Wywołanie niczego nie zmienia, a w logu nic się nie pojawia. Sprawdź poniższe przypadki.

| Przyczyna | Co sprawdzić |
| --- | --- |
| Funkcja działa tylko w świecie, a skrypt jest w rekwizycie lub awatarze. Linker rekwizytów nie udostępnia funkcji, więc import dostał pustą implementację. | [API dostępne przez powiązania](api/bindings-surface.mdx) i [Architektura](architecture.md#what-only-the-world-linker-has). |
| Klient w ogóle nie udostępnia powiązania dla tej funkcji. | Poszukaj w grze klasy, która definiuje powiązania dla tego typu (na przykład `WasmScripting.Bindings.UnityEngine.TransformLinks`), albo sprawdź klasy powiązań CVR, takie jak `PlayerBindings`. |
| Rekwizyty i awatary mają powiązania tylko dla części przeciążeń, a skrypt wywołuje inne. W obecnej kompilacji nie ma takiej składowej. Ten przypadek może się pojawić w przyszłej kompilacji. | Oznaczenie przy składowej na jej stronie w [Dokumentacji typów](api/types/) wskazuje działające przeciążenie. |
| Moduł CCK deklaruje API, ale gra nie udostępnia dla niego powiązań (`CVR.CVRClone`). | [Niedostępne API](api/not-exposed.md#in-the-module-but-not-callable). |
| Wywołanie pustej implementacji zwróciło obiekt. Pusta implementacja zwraca uchwyt `0`, który nie jest nullem. Sprawdzenie na null niczego nie wykryje, a kolejne wywołanie na tym obiekcie zakończy się błędem lub zadziała na innym obiekcie. | Sprawdź typ zawartości przed wywołaniem. |
| Nazwa metody obsługującej zdarzenie różni się od nazwy w `UnityEvents` lub `GameEvents`. | Prawidłowa nazwa to `OnWorldPermissionsChanged`, a nie `OnPermissionsResult`. |
| Trwałe wywołanie UnityEvent nie zostało przepięte. | Upewnij się, że celem jest klasa pochodna `WasmBehaviour`, i ponów kompilację. |
| Zabezpieczenie ograniczyło wartość. Na przykład `Light.cullingMask` pomija warstwy od 13 do 15, a odległość rysowania cieni ma limit. | [Limity](limits.md#guards). |

Porównuj nazwy metod obsługi zdarzeń z wpisami w typach wyliczeniowych `WasmScripting.Enums.UnityEvents` i `GameEvents`, a wywołania z listami powiązań. Kod przeznaczony wyłącznie dla światów umieść w bloku `#if CVR_SCRIPTING_CONTEXT_WORLD`.

### `TrapException` w logu

Wywołanie przekroczyło budżet czasu obliczeń albo kod gościa przerwał wykonanie, na przykład po dostępie poza zakresem pamięci, wykonaniu instrukcji oznaczającej nieosiągalny kod lub zgłoszeniu nieobsłużonego wyjątku. Dalsze działanie zależy od momentu wystąpienia błędu. Jeśli zdarzy się przy wczytywaniu lub tworzeniu instancji skryptu, maszyna wirtualna zostanie oznaczona jako uszkodzona i przestanie obsługiwać zdarzenia. Jeśli błąd wystąpi przy późniejszym zdarzeniu, trafi do logu, a maszyna wirtualna będzie działać dalej. Przekroczenie budżetu w `Update` może się więc powtarzać w każdej klatce.

Rozłóż kosztowne operacje na kilka klatek, unikaj długich pętli po graczach lub obiektach sceny i przechwytuj spodziewane wyjątki w funkcjach obsługi zdarzeń. Rekwizyty i awatary mają najwyżej 50 ms na jedno wywołanie i 50 ms obliczeń na sekundę. W światach oba limity wynoszą 200 ms (zobacz [Limity](limits.md#compute-budget)).

### `InvalidOperationException` przy wywołaniu związanym z teksturą, shaderem lub fizyką

Zabezpieczenie odrzuciło argumenty. Odrzucane są tekstury przekraczające 16384 piksele lub 1 GiB, niezainicjalizowane tekstury, globalne właściwości shadera bez prefiksu `_CCK`, `_AudioTexture` lub `_Udon`, grawitacja powyżej 1000 oraz wartości nieskończone i NaN. Trzymaj się wartości podanych w artykule [Limity](limits.md#guards).

### `OnWorldPermissionsChanged` nigdy się nie uruchamia

Gracz zmienia uprawnienie w interfejsie CVR, a skrypt nie reaguje. Nazwa metody może się różnić od wpisu w typie wyliczeniowym. Sprawdź też, czy metoda nie jest statyczna i czy nie przyjmuje parametrów. Metoda może być prywatna, bo mechanizm wyszukiwania używa `BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic`. To zdarzenie wymaga jednak metody bez parametrów. Sprawdź, czy sygnatura to dokładnie `void OnWorldPermissionsChanged()`.

## Zmiany zachowania po ponownej kompilacji

### Pole publiczne wraca do wartości domyślnej po kompilacji

Wartość ustawiona w panelu Inspector w Unity wraca do domyślnej po kompilacji w CCK. Pole ma modyfikator `public`, ale jego typ nie jest obsługiwany albo klasa zawierająca pole nie ma atrybutu `[WasmSerialized]`. Użyj obsługiwanego typu (zobacz [Serializacja](serialization.md)) lub dodaj `[WasmSerialized]` do klasy, jeśli to własny typ.

### Pole prywatne resetuje się przy każdym wczytaniu

Prywatny licznik lub pamięć podręczna, które mają zachować stan po ponownym wczytaniu skryptu, wracają do zera. Pola prywatne domyślnie nie podlegają serializacji. Dodaj do pola atrybut `[WasmSerialized]`.

### Pole publiczne zachowuje wartość, chociaż ma się zresetować

Stan interfejsu lub licznik do debugowania nie resetują się, bo pola publiczne domyślnie podlegają serializacji. Dodaj do pola atrybut `[NonWasmSerialized]`.

## Komunikacja sieciowa

### `Networking.SendMessage` nie wysyła wiadomości i nie zgłasza błędu

Wywołujesz `Networking.SendMessage(...)`, ale żaden inny klient nie dostaje wiadomości. Dane wiadomości mogą przekraczać 8113 bajtów, a kolejka może mieć ponad 256 KB. W obu przypadkach `Networking.WillMessageBeDropped(size)` zwraca true. Możesz też wyczerpać budżet wysyłania w krótkim czasie. Sprawdź go przez `Networking.NetworkCloggedPercentage()` i zwolnij wysyłanie, gdy wynik jest wysoki. Być może identyfikatory w `playerIds` wskazują wyłącznie graczy, którzy już wyszli, albo tylko ciebie. Jeśli chcesz odebrać własną wiadomość rozgłoszeniową, potrzebujesz `loopback: true`.

Zależnie od przyczyny podziel dane na części, wysyłaj rzadziej albo odśwież listę graczy. Wszystkie reguły odrzucania wiadomości znajdziesz w artykule [Komunikacja sieciowa](networking.md).

### Funkcje obsługi zdarzeń działają na niewłaściwym kliencie

Kod przeznaczony dla jednego klienta uruchamia się u wszystkich albo u nikogo. Każdy klient wykonuje ten sam skrypt, więc to twój kod wskazuje, który klient ma rozstrzygać o stanie. Jeśli użyjesz warunku `Networking.GetInstanceOwner() == LocalPlayer.PlayerObject`, kod nigdzie się nie uruchomi. W obecnej kompilacji gry `GetInstanceOwner()` to tymczasowa implementacja, która nie zwraca żadnego gracza. Porównanie daje więc fałsz na każdym kliencie.

Wybierz klienta, który będzie rozstrzygał o stanie. Na każdym kliencie wybierz gracza o najniższym identyfikatorze sieciowym z `Player.GetAllPlayers()`. Wynik będzie wszędzie taki sam. Zakończ obsługę od razu, jeśli tym graczem nie jest `LocalPlayer.PlayerObject`. Przy odbiorze przyjmuj stan wyłącznie od wybranego gracza. Funkcję pomocniczą i obsługę dołączania oraz wychodzenia znajdziesz w artykule [Komunikacja sieciowa](networking.md#authority-patterns). W rekwizycie użyj warunku `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, żeby o stanie rozstrzygał gracz, który go przywołał.

## Zapis plików

### Wywołania `FileStorage` zgłaszają wyjątek albo nic nie robią

W rekwizycie lub awatarze te funkcje mają puste implementacje i nie zgłaszają wyjątków. W świecie zgłaszają wyjątek z komunikatem „File Storage API is currently not permitted.”, dopóki gracz nie przyzna uprawnienia `FileStorageApiAllowed`.

Jeśli zapis jest w skrypcie awatara lub rekwizytu, przenieś go do skryptu świata i tam zdecyduj, który klient ma zapisywać. W skrypcie świata wywołaj `WorldPermissions.Request(...)` raz w `Start`. Wywołuj `FileStorage` tylko wtedy, gdy `CurrentPermissions.FileStorageApiAllowed` na to pozwala.

### Pierwszy zapis zgłasza `ArgumentNullException`

Gracz zezwolił na zapis plików, ale próba zapisu do nowego pliku zgłasza `ArgumentNullException`. To samo dzieje się przy `ReadFile`, `GetFileSize` i `DeleteFile`, jeśli podana nazwa nie odpowiada żadnemu plikowi. W obecnej kompilacji gry wyszukanie takiej nazwy zwraca pusty wynik, chyba że przyznano również uprawnienie `FileStorageReadRawFiles`. Poproś o `FileStorageReadRawFiles = true` razem z `FileStorageApiAllowed` i przed odczytem sprawdź `FileExists`. W trybie testowym CCK w edytorze problem nie występuje, bo CCK 4.0.3-Preview.2-WASM ma nowszy kod zapisu plików niż obecna kompilacja gry. Wszystkie różnice znajdziesz w artykule [Zapis plików](file-storage.md#differences-in-the-current-game-build).

### Przekroczony limit zapisu

Zapis zaczyna się nie udawać, gdy świat zbliża się do limitu. Łączny rozmiar plików w folderze `LocalStorage` świata przekroczyłby `FileStorageStorageLimit` albo świat ma już 1000 plików. Usuń zbędne pliki przed zapisem albo poproś o wyższy limit. W tym celu wywołaj ponownie `WorldPermissions.Request` z większą wartością `FileStorageStorageLimit`.

## Przepinanie wywołań UnityEvent

### Trwałe wywołanie nie dociera do skryptu

Przycisk Unity wyzwala zdarzenie, ale metoda w WASM się nie uruchamia. Sprawdź poniższe przypadki.

| Przyczyna | Naprawa |
| --- | --- |
| Celem trwałego wywołania dalej jest typ `WasmBehaviour`. Po kompilacji sprawdź cel w panelu Inspector. Powinien tam być zastępczy typ `WasmRuntimeBehaviour`. | Ponów kompilację przez CCK, żeby ponownie przepiąć wywołanie. |
| Metoda w skrypcie nie ma modyfikatora `public`. Mechanizm przepinania zakłada, że metoda jest publiczna. | Ustaw metodę jako publiczną. |
| Metoda ma więcej niż jeden parametr. Przepinanie działa tylko dla metod z jednym parametrem lub bez parametrów. | Spakuj wartości do struktury i przekaż ją w jednym argumencie jako ciąg znaków lub bajty. |

## Jak poprosić o pomoc

W zgłoszeniu podaj wersje CCK i Unity oraz ustawienia przełączników `CCKWasmProjectDescriptor`. Dołącz dokładny komunikat błędu z panelu Console w Unity przy problemach z kompilacją albo z `Player.log` przy problemach w grze. Lokalizację pliku znajdziesz w artykule [Błędy kompilatora i debugowanie](errors-and-debugging.md#where-the-log-is). Dołącz też możliwie krótki skrypt, który odtwarza problem. Najlepiej pokaż, czym różni się od jednego z [przykładów](/wasm/examples/).

## Zobacz też

Artykuł [Uprawnienia](permissions.md) opisuje podział linkerów i sprawdzanie dostępu. W artykule [Uprawnienia światów](world-permissions.md) znajdziesz zasady wnioskowania o uprawnienia i ich przyznawania, a artykuł [Przepinanie wywołań UnityEvent](unity-events-rewiring.md) opisuje, jak przepinane są trwałe wywołania.
