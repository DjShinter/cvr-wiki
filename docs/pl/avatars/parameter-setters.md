---
title: "Mechanizmy zapisu parametrów"
description: "Zmiany parametrów Animatora avatara w grze: menu Advanced Settings, OSC, wyzwalacze, strumienie, Lua i WASM oraz parametry podlegające synchronizacji."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "a0b26afff082"
---

Parametry komponentu Animator avatara można zmieniać za pomocą menu Advanced Settings, aplikacji OSC, komponentów CCK na avatarze i skryptów. To, czy inni gracze zobaczą zmianę, zależy od mechanizmu zapisu i od samego parametru. Poniższe zasady pomagają ustalić przyczynę, gdy wartość zmienia się tylko u lokalnego gracza lub zapis nie przynosi efektu.

## Mechanizmy zmiany parametrów [#who-can-change-a-parameter]

| Mechanizm | Konfiguracja | Widoczność u innych graczy |
| --- | --- | --- |
| Menu Advanced Settings w Quick Menu lub Main Menu | Pozycja na liście Advanced Settings w komponencie [CVR Avatar](/cck/components/cvr-avatar) | Tak |
| Profile i wartości domyślne menu | Brak dodatkowej konfiguracji. Gracz zapisuje profile, a wartości domyślne pochodzą z pozycji menu | Tak |
| OSC `/avatar/parameters/<name>` | Aplikacja OSC na komputerze gracza korzystającego z avatara, zob. [OSC](/avatars/osc/) | Tak |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Strefa wyzwalacza na avatarze, do której wchodzą wskaźniki | Tak |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), pole Output ustawione na Avatar Animator | Wpis strumienia na avatarze, zob. [Strumienie parametrów](/avatars/parameter-streams/) | Tak |
| CVR Parameter Stream, pole Output ustawione na Sub Animator | Wpis strumienia wskazujący inny komponent `Animator` w hierarchii avatara | Nie |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) wskazujący główny komponent `Animator` avatara | Sterownik z wartościami slotów zmienianymi przez animacje | Tak |
| Zachowanie stanu [Animator Driver](/cck/state-behaviours/animator-driver) w kontrolerze avatara | Zadania wykonywane przy wejściu do stanu i wyjściu z niego | Tak, gdy działa na kliencie gracza korzystającego z avatara |
| Lua `SetParameter` | Skrypt Lua, zob. [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Tak dla avatara lokalnego gracza, nie dla avatarów innych graczy |
| WASM | Niedostępne w bieżącym buildzie z obsługą skryptów, zob. [Skrypty WASM](#wasm-scripts) | |

„Tak” oznacza, że zapis wartości odbywa się na kliencie gracza korzystającego z avatara, a następnie trafia do pozostałych graczy w ramach synchronizacji Advanced Avatar Settings (AAS). Dzieje się tak wyłącznie w przypadku parametrów ze slotem synchronizacji. Pole wyboru Advanced Settings w komponencie CVR Avatar musi być zaznaczone, nazwa parametru nie może zaczynać się od `#`, parametr nie może być wyzwalaczem i musi mieścić się w budżecie 3200 bitów ([Synchronizacja AAS i profile](/avatars/aas-bookkeeping/)). Zmiana parametru bez slotu jest widoczna tylko u gracza korzystającego z avatara, niezależnie od mechanizmu zapisu.

Komponenty CVR Parameter Stream i CVR Advanced Avatar Settings Trigger działają wyłącznie na lokalnej kopii avatara u gracza, który z niego korzysta. Gra usuwa oba komponenty z kopii wczytywanych u innych graczy, więc wpis strumienia z wyjściem Sub Animator zmienia wskazany komponent `Animator` tylko na kliencie gracza korzystającego z avatara.

Zachowanie stanu Animator Driver działa również na kopiach avatara u innych graczy i zmienia wartości wyłącznie w tych kopiach, chyba że zaznaczono pole Local Only. Tabela [Zasady synchronizacji](/cck/state-behaviours/animator-driver#sync-rules) obejmuje wszystkie rodzaje komponentów Animator. CVR Animator Driver wskazujący główny komponent `Animator` avatara również zapisuje parametr w kopii u każdego obserwatora, ilekroć odtwarzana u niego animacja zmienia wartość slotu.

## Wspólne zasady zapisu [#rules-every-path-shares]

Menu, profile, OSC, wyzwalacz, wyjście strumienia Avatar Animator, zachowanie stanu Animator Driver i Lua korzystają z tego samego mechanizmu zapisu parametrów w grze. CVR Animator Driver wskazujący główny komponent `Animator` avatara również z niego korzysta, lecz tylko na kliencie gracza korzystającego z avatara. Obowiązują następujące zasady:

1. Nazwa musi dokładnie odpowiadać parametrowi w komponencie `Animator` avatara, łącznie z wielkością liter. Próba zapisu pod nazwą, której nie ma w kontrolerze, jest pomijana bez komunikatu.
2. 25 [parametrów podstawowych](/avatars/animator-parameters/), na przykład `GestureLeft` i `Grounded`, oraz wszystkie parametry sterowane krzywą animacji są tylko do odczytu. Gra ignoruje próby ich zapisu.
3. Gra konwertuje wartość na zadeklarowany typ parametru. Float przyjmuje ją bez zmian, Int zaokrągla do najbliższej liczby całkowitej, Bool przyjmuje `true` od wartości `0.5` włącznie, a Trigger przy wartości `0.5` lub większej zostaje ustawiony, przy mniejszej zaś zresetowany.
4. Ponowny zapis ostatniej wartości typu float, int lub bool zapisanej przez grę jest pomijany, zob. [Pomijanie powtórnego zapisu wartości](#repeated-values-are-skipped).
5. Tylko zapis na kliencie gracza korzystającego z avatara może trafić do innych graczy i tylko w przypadku parametru ze slotem synchronizacji. Wyzwalacze nigdy nie podlegają synchronizacji.

Dwa komponenty pomijają część tych zasad. CVR Animator Driver ustawia slot Bool na `true` dopiero przy wartości większej niż `0.5`. Slot Trigger uruchamia wyzwalacz bezpośrednio w komponencie `Animator` przy każdej zmianie na wartość większą niż `0.5`, bez powyższych sprawdzeń. Wyjście Sub Animator komponentu CVR Parameter Stream zapisuje wartości bezpośrednio we wskazanym komponencie `Animator`. Dla typu Int odrzuca część ułamkową, Bool przyjmuje `true` od wartości `0.5` włącznie, parametry Trigger nie są zapisywane, a parametry sterowane krzywą animacji są pomijane. W kopiach avatara u innych graczy CVR Animator Driver zapisuje wartości bezpośrednio w ich komponencie `Animator`. Sloty Float i Int pomijają tylko parametry sterowane krzywą animacji, a sloty Bool i Trigger nie mają żadnych takich ograniczeń. Slot sterownika może więc w tych kopiach zmienić także parametr podstawowy, taki jak `Grounded`, lub parametr logiczny sterowany krzywą animacji.

## Pomijanie powtórnego zapisu wartości [#repeated-values-are-skipped]

Gra pamięta ostatnią zapisaną przez siebie wartość każdego parametru typu float, int i bool. Pomija ponowny zapis tej samej wartości bez sprawdzania, jaka wartość znajduje się obecnie w komponencie `Animator`. Pominięty zapis nie trafia do innych graczy ani nie jest zgłaszany przez OSC. Wyzwalacze stanowią wyjątek i uruchamiają się przy każdym zapisie.

Problem występuje tylko wtedy, gdy coś zmienia wartość w komponencie `Animator` z pominięciem mechanizmu zapisu gry, na przykład skrypt Lua wywołujący bezpośrednio metody zapisu komponentu `Animator` w Unity. Późniejsza próba zapisania wcześniejszej wartości przez dowolny mechanizm opisany na tej stronie nie przyniesie skutku, dopóki wartość się nie zmieni. Nie łącz obu sposobów zapisu w obrębie jednego parametru. Gra usuwa zapamiętane wartości za każdym razem, gdy ponownie konfiguruje kontroler: po podmianie animacji siedzenia lub śmierci w [slocie podmiany klipu](/avatars/override-slots-and-layers/), po ponownym wyświetleniu ukrytego avatara innego gracza oraz gdy klient obserwatora usuwa szkielet humanoidalny z kopii avatara innego gracza lub go przywraca (Dehumanize Remote Avatars). Przed wersją 2026.4.0 każdy zapis trafiał do komponentu `Animator`.

## Wartości wyświetlane w menu [#what-the-menus-show]

Elementy sterujące Advanced Settings w Quick Menu i Main Menu uwzględniają zmiany wprowadzone przez same menu, OSC, wyzwalacz, wyjście strumienia Avatar Animator, zachowanie stanu Animator Driver oraz Lua. CVR Animator Driver zmienia parametr bez powiadamiania menu, więc pozycja menu powiązana z parametrem zapisywanym przez sterownik może wyświetlać nieaktualną wartość.

Na stronie ustawień avatara w Main Menu obok przycisku Apply Changes znajduje się przełącznik Auto Apply Changes (ustawienie `AvatarSettingsAutoApply`, domyślnie włączone). Po jego wyłączeniu zmiany dokonane na tej stronie widać jedynie na avatarze w podglądzie. Dopiero naciśnięcie przycisku Apply Changes przez gracza przenosi je na właściwy avatar i przekazuje innym graczom.

## Skrypty WASM [#wasm-scripts]

W bieżącym buildzie z obsługą skryptów (public-scripting, build 27823568) skrypt WASM nie może zapisywać parametrów avatara. W skrypcie avatara każda metoda zapisu komponentu `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) zgłasza wyjątek, ponieważ gra nie przydziela skryptom avatara kontekstu właściciela ani własnej zawartości. W logu gry błąd nosi nazwę `WasmAccessDeniedException`, ale skrypt otrzymuje wyjątek `WasmScripting.WasmRemoteException` z komunikatem gry, takim jak `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`, dlatego przechwyć go jako `Exception` (zob. [Wyjątki w skrypcie](/wasm/errors-and-debugging#exceptions-in-your-script)). Skrypt świata lub propa może wywoływać te metody tylko w odniesieniu do komponentów Animator we własnym świecie lub propie, więc również nie ma dostępu do zapisu na żadnym avatarze. Użyj pozycji Advanced Settings lub Lua, które także działa tylko w buildzie z obsługą skryptów. Skrypty światów i propów mogą odczytywać parametry, zob. [Parametry komponentu Animator](/avatars/animator-parameters/#scripting-view).

## Testowanie [#testing]

Aby sprawdzić, które zapisy dochodzą do skutku, włącz Settings > Implementation > OSC > Enable Verbose Logging. Gra zapisuje wtedy w logu każdy parametr avatara wysyłany przez OSC, a wysyła go tylko po rzeczywistej zmianie wartości. Pominięty lub zignorowany zapis nie pozostawia więc wpisu w logu (zob. [OSC](/avatars/osc/)). Aby sprawdzić, co widzą inni gracze, dołącz do tej samej instancji za pomocą drugiego klienta lub poproś znajomego o pomoc (załóż przesłany avatar, ponieważ avatar uruchomiony przez Build & Test nie wysyła wartości parametrów i jest oznaczony u innych graczy jako Incompatible). Kopia avatara u drugiego gracza pokazuje dokładnie zsynchronizowane wartości, bez zmian, które pozostały lokalne.
