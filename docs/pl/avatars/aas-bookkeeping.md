---
title: "Synchronizacja AAS i profile"
description: "Parametry komponentu Animator synchronizowane przez Advanced Avatar Settings, budżet 3200 bitów, częstotliwość wysyłania wartości, nazwy parametrów menu, zapis profili i wpisy w logu informujące o błędach synchronizacji."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Advanced Avatar Settings (AAS) umożliwia przekazywanie innym graczom wartości własnych parametrów komponentu Animator. Parametry te podlegają synchronizacji tylko wtedy, gdy zaznaczone jest pole Advanced Settings komponentu [CVR Avatar](/cck/components/cvr-avatar) (pole wyboru w nagłówku rozwijanej sekcji Advanced Settings). Wspólny budżet wynosi 3200 bitów. Każdy synchronizowany parametr zmiennoprzecinkowy lub całkowity zajmuje 32 bity, a każda grupa do ośmiu parametrów logicznych zajmuje 8 bitów. Parametry przekraczające budżet pozostają lokalne. Pozycje menu do wyboru koloru i obsługi joysticka wymagają nazw parametrów z odpowiednimi przyrostkami (`-r`, `-g`, `-b` oraz `-x`, `-y`, `-z`). W profilach zapisywane są wyłącznie parametry przypisane do pozycji menu.

## Warunki synchronizacji parametrów [#which-parameters-sync]

Podczas wczytywania avatara gra jednokrotnie sprawdza parametry komponentu `Animator`, w kolejności zapisanej w kontrolerze. Parametr zostaje uwzględniony w synchronizacji, gdy pole Advanced Settings komponentu CVR Avatar jest zaznaczone, nazwa parametru nie zaczyna się od `#`, parametr nie ma typu Trigger, nie jest [parametrem podstawowym](/avatars/animator-parameters/) ani nie podlega sterowaniu krzywą animacji oraz mieści się jeszcze w budżecie.

Zawartość menu Advanced Settings nie decyduje o synchronizacji. Każdy parametr kontrolera spełniający warunki zajmuje miejsce w budżecie, nawet jeśli pozostał po nieużywanej już funkcji. Gdy pole Advanced Settings avatara jest odznaczone, żaden własny parametr nie podlega synchronizacji.

## Budżet bitów [#bit-budget]

| Typ parametru | Liczba bitów |
| --- | --- |
| Float | 32 bity |
| Int | 32 bity (synchronizowany jest pełny zakres liczb całkowitych) |
| Bool | 8 bitów na pierwszy parametr logiczny w każdej grupie ośmiu, `0` na kolejnych siedem |
| Trigger | 0 (zawsze lokalny) |

Gra sprawdza parametry pojedynczo, zgodnie z kolejnością w kontrolerze. Pomija parametry, które spowodowałyby przekroczenie limitu 3200 bitów. Pozostają one lokalne, ale kolejne parametry o mniejszym koszcie mogą się jeszcze zmieścić w budżecie (na przykład parametr logiczny w grupie, w której jest już co najmniej jeden parametr). Gra nie ostrzega o pominięciu parametru, dlatego zostaw pewien zapas.

W rozwijanej sekcji Advanced Settings komponentu CVR Avatar CCK wyświetla wykorzystanie budżetu w postaci `(current, generated) of 3200 Synced Bits used`. Pierwsza liczba dotyczy obecnego kontrolera Animation Overrides, a druga kontrolera, który CCK wygenerowałby na podstawie pozycji menu. CCK uwzględnia też parametry sterowane krzywą animacji, które gra pomija, dlatego podana liczba może być nieco wyższa od faktycznego zużycia budżetu w grze.

## Przekazywanie wartości innym graczom [#how-values-reach-other-players]

Klient odbiorcy stosuje otrzymane wartości tylko wtedy, gdy jego kopia avatara ma ten sam zestaw synchronizowanych parametrów, o tych samych nazwach i typach, w tej samej kolejności. Warunek ten jest spełniony, gdy wszyscy wczytali tę samą przesłaną wersję avatara. Jeśli kopia się różni, najczęściej z powodu wczytania starszej wersji, klient ignoruje otrzymane wartości, zachowuje domyślne i zapisuje drugi z komunikatów opisanych w sekcji [Dlaczego synchronizacja nie działa?](#when-sync-fails).

Klient gracza korzystającego z avatara wysyła zmienione wartości synchronizowanych parametrów mniej więcej co cztery kroki serwera (dziesięć razy na sekundę przy domyślnej częstotliwości 40 kroków na sekundę, którą serwer może zmienić). Zmiana cofnięta przed kolejną wysyłką może więc w ogóle nie dotrzeć do innych graczy. Klient, który właśnie zaczął odbierać dane danego gracza lub pominął jedną aktualizację, najpierw otrzymuje pełny zestaw wartości. Do tego czasu ignoruje pojedyncze zmiany.

Jeśli klient innego gracza skończy wczytywać avatar przed klientem gracza, który z niego korzysta, pozostawia swoją kopię ukrytą do czasu wczytania lokalnego avatara lub odebrania jego pierwszej pozy i wartości parametrów. Metody `Awake` i `OnEnable` komponentów i skryptów avatara wykonują się jeszcze przed zastosowaniem otrzymanych wartości, więc dostępne są w nich wartości domyślne kontrolera. Przed wersją 2026.4.0 odbiorca aktywował avatar i ponownie ukrywał go na czas oczekiwania.

W tym czasie odbiorca widzi [Lookalike](/avatars/lookalikes) lub postać zastępczą z napisem Waiting for wearer pod plakietką z nazwą gracza. Oczekująca kopia nie blokuje już wczytywania pozostałych avatarów u odbiorcy. Jeśli klient gracza korzystającego z avatara zgłosi nieudane wczytywanie (np. gdy skrypt avatara nie kończy konfiguracji lub filtry tego gracza blokują avatar u niego), pozostali gracze przerywają wczytywanie swoich kopii i widzą postać zastępczą w postaci czerwonego hologramu z napisem Failed to load pod plakietką z nazwą gracza. Gdy klient korzystającego z avatara zgłosi później jego wczytanie, pozostali wczytują go ponownie. W trakcie pobierania avatara klient zgłasza postęp co najmniej raz na 20 sekund, o ile postęp nadal rośnie. Dzięki temu nawet powolne pobieranie nie jest już interpretowane przez innych graczy jako nieudane.

## Pozycje menu Advanced Settings i nazwy parametrów [#advanced-settings-entries-and-parameter-names]

Gra odczytuje każdą pozycję Advanced Settings i na podstawie nazwy parametru danej pozycji ustala nazwy parametrów komponentu Animator, którymi ta pozycja steruje.

| Typ pozycji | Parametry komponentu Animator |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Pozostałe (Toggle, Dropdown, Slider, Input Single) | `<name>` |

Pole wyboru koloru o nazwie `HairColor` wymaga więc parametrów zmiennoprzecinkowych `HairColor-r`, `HairColor-g` i `HairColor-b` w kontrolerze. Sam parametr o nazwie `HairColor` nie otrzyma żadnej wartości z tego pola. Przypisanie parametru do pozycji menu jest warunkiem zapisywania go w profilach.

## Profile [#profiles]

Profil zapisuje wszystkie parametry przypisane do pozycji menu z wyjątkiem parametrów podstawowych i sterowanych krzywą animacji. Zapisywana jest wartość z chwili zapisania profilu przez gracza. Parametr sterowany wyłącznie przez wyzwalacze, sterowniki, strumienie lub OSC nadal podlega synchronizacji, jeśli mieści się w budżecie, ale nigdy nie trafia do profilu.

Podczas wczytywania avatara gra najpierw stosuje domyślne wartości pozycji menu, następnie wczytuje ostatni profil wybrany przez gracza dla danego avatara, jeśli taki profil istnieje. Wczytanie profilu z menu lub przez OSC `/avatar/profile/change` zapisuje wartości za pomocą tego samego mechanizmu co menu, więc podlegają one synchronizacji tak samo jak zmiany w menu. Gra stosuje w ten sposób wartości domyślne i profile tylko do lokalnego avatara. Kopie u innych graczy otrzymują wartości przez synchronizację.

Gra przechowuje profile każdego avatara w jednym pliku `<avatar id>.advavtr` w folderze `AvatarsAdvancedSettingsProfiles` wewnątrz katalogu danych gry (katalogu zawierającego `Player.log`, zob. [Logi gry](/logs/)). Usuń plik, aby przywrócić domyślne ustawienia avatara i skasować zapisane profile. Profil rozpoznaje parametry wyłącznie po nazwie, więc po zmianie nazwy parametru starsze profile nie będą już ustawiać jego wartości.

## Dlaczego synchronizacja nie działa? [#when-sync-fails]

Poniższe wpisy w logu gry sygnalizują problemy z synchronizacją.

| Wpis w logu | Znaczenie |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Klient gracza korzystającego z avatara nie mógł utworzyć układu danych synchronizacji. Żaden własny parametr tego avatara nie podlega synchronizacji. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | Kopia avatara u odbiorcy ma inny zestaw synchronizowanych parametrów, zwykle dlatego, że oba klienty wczytały różne wersje avatara. Kopia zachowuje wartości domyślne. |

Aby sprawdzić synchronizację, zmień wartość pozycji menu na jednym kliencie i obserwuj avatar z drugiego klienta w tej samej instancji. Parametry, których wartości zmieniają się tylko na pierwszym kliencie, są lokalne. Sprawdź prefiks `#`, typ, budżet i pole Advanced Settings komponentu CVR Avatar. Przeprowadź test na przesłanym avatarze. Gdy gracz korzysta z avatara Build & Test, inni widzą go jako Incompatible (wyświetla się postać zastępcza), a gra nie wysyła żadnych wartości jego parametrów (zob. [Testowanie lokalnych buildów](/cck/testing-and-performance#testing-local-builds)).
