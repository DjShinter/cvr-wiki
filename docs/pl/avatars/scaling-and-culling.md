---
title: "Skalowanie i ukrywanie avatarów"
description: "Rozmiar avatara: uniwersalne skalowanie (zakres, typ Generic, starsze skalowanie, OSC), ukrywanie avatarów innych graczy, Lookalike i zwalnianie z pamięci."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "ae7e3ab24015"
---

Rozmiar każdego avatara można zmienić w grze, nawet jeśli twórca nie przygotował menu skalowania. Klient może też ukryć avatar innego gracza, wyświetlić w jego miejscu model Lookalike lub ograniczyć ilość przesyłanych danych sieciowych, gdy oglądający ich nie potrzebuje. Oba mechanizmy wpływają na to, jak u innych graczy działa skalowanie obiektu głównego, komponent Animator i animacja twarzy avatara.

## Uniwersalne skalowanie [#universal-scaling]

Uniwersalne skalowanie pozwala graczowi ustawić wysokość dowolnego avatara. Jest ona wyrażona jako wysokość oczu avatara w metrach. Po przesłaniu i wczytaniu avatara gra przyjmuje składową Y pola View Position komponentu [CVR Avatar](/cck/components/cvr-avatar) za naturalną wysokość oczu, względem której oblicza każdą skalę.

### Zakres [#range]

Dopuszczalny zakres wysokości zależy od źródła żądania.

| Źródło | Zakres | Zastosowanie |
|--------|-------|---------|
| Gracz | Od `0.2` m do `5` m | Suwak Avatar Height w menu Main Menu (zaczyna się od `0.25` m), jego przycisk resetowania, gest skalowania oraz przycisk Copy Height na stronie gracza |
| OSC | Od `0.01` m do `10000` m | `/avatar/eyeheight`, zobacz [OSC](/avatars/osc/) |

W bieżącym buildzie światy nie mogą ograniczać skalowania avatarów. Gra przewiduje możliwość ustawienia zakresu wysokości w świecie oraz wyłączenia ręcznego skalowania. OSC udostępnia te wartości pod adresami `/avatar/eyeheightmin`, `/avatar/eyeheightmax` i `/avatar/eyeheightscalingallowed`, ale CCK, Lua ani WASM nie pozwalają ich ustawić, więc zawsze mają wartości odpowiednio `0.2`, `5` i `true`. Skrypty mogą odczytywać wysokość, ale nie mogą jej zmieniać. W Lua obiekt `Avatar` udostępnia metodę `GetHeight`, a w WASM metody `GetInitialHeight()` i `GetCurrentHeight()` typu `CVR.Player`, na przykład `LocalPlayer.PlayerObject.GetCurrentHeight()` (zobacz [Powiązania CVR](/wasm/api/cvr-bindings)).

Aby zmienić skalę za pomocą gestu w VR, przytrzymaj chwyt w obu dłoniach (zaciśnij pięści) i zbliżaj je do siebie lub rozsuwaj. Gdy opcja Invert Scale Gesture jest wyłączona, zbliżanie dłoni do siebie zwiększa wysokość, a rozsuwanie ją zmniejsza. Podpowiedź do tej opcji w menu opisuje odwrotny kierunek. Gdy opcja Avatar Scale Gesture ma wartość Grip + Trigger, przytrzymaj również oba spusty. Podczas wykonywania gestu gra wyświetla wysokość między dłońmi i przy przekroczeniu naturalnej wysokości avatara automatycznie ustawia dokładnie tę wysokość.

### Sposób stosowania skali [#how-the-scale-is-applied]

Na lokalnym kliencie gra w każdej klatce ustawia skalę obiektu głównego avatara we wszystkich trzech osiach. Mnoży składową Y skali obiektu głównego z chwili przesłania avatara przez iloraz wybranej wysokości i naturalnej wysokości oczu. Ponieważ gra uwzględnia tylko składową Y, przy aktywnym uniwersalnym skalowaniu skala staje się jednakowa we wszystkich osiach, nawet jeśli początkowo była nierównomierna. Po zmianie skali gra dostosowuje rozmiar kolidera postaci (nie poniżej `0.05`), przestrzeni gry, przenośnej kamery, menu i promieni kontrolerów.

Inni gracze otrzymują wysokość gracza w postaci wysokości oczu. Ich klienci skalują kopię jego avatara w ten sam sposób na podstawie wysokości oczu i skali obiektu głównego posiadanej kopii. Zmieniają też wymiary kapsuły gracza na co najmniej `0.5` m wysokości i promień równy `height / 6` (co najmniej `0.05` m).

Dotyczy to także avatarów typu Generic. Klienci innych graczy skalują ich obiekt główny na podstawie wysokości oczu gracza i wysokości View Position avatara, ale tylko wtedy, gdy ta ostatnia jest większa od zera. Do odwzorowania pozy ciała za pomocą sieciowego IK nadal potrzebny jest avatar typu Humanoid. Jeśli gra nie może skonfigurować IK avatara na lokalnym kliencie (w praktyce dotyczy to avatara, którego komponent `Animator` nie ma zasobu Avatar typu Humanoid), klient zgłasza go innym graczom jako avatar typu Generic. Ich kopia nie otrzymuje wtedy danych sieciowego IK, a w sytuacji, w której gra wyświetliłaby model Lookalike typu Humanoid lub postać zastępczą, pojawia się wbudowany model zastępczy dla avatarów typu Generic (zobacz [Lookalikes](/avatars/lookalikes)).

Poniższe ustawienia gracza znajdują się w menu Settings > Interactions > Avatar Scaling.

| Ustawienie (klucz) | Wartość domyślna | Znaczenie |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | włączone | Pozwala animacji skalowania avatara przejąć sterowanie, zgodnie z opisem poniżej. |
| Persistent Height (`AvatarScalingPersistHeight`) | wyłączone | Zachowuje wybraną wysokość po zmianie avatara i ponownym uruchomieniu gry. Gdy opcja jest wyłączona, każdy avatar zaczyna z własną wysokością oczu. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | wyłączone | Odwraca kierunek skalowania, więc rozsuwanie dłoni zwiększa wysokość. |
| Smooth Scaling (`AvatarScalingSmooth`) | wyłączone | Płynnie przechodzi do nowej wysokości. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip lub Grip + Trigger. |

Ostatnia wybrana wysokość jest zapisywana jako `AvatarHeight` (`0`, gdy nie zapisano żadnej wartości).

### Starsze animacje skalowania [#legacy-scaling-animations]

Starsze avatary zmieniają rozmiar za pomocą animacji skali obiektu głównego, sterowanej przełącznikiem lub suwakiem w menu. Uniwersalne skalowanie kolidowałoby z taką animacją, więc gra ją wykrywa. Gdy opcja Detect Legacy Scaling jest włączona, a po upływie ponad sekundy od ostatniej zmiany skali przez uniwersalne skalowanie obiekt główny otrzyma inną wartość niż zapisana przez grę, gra przechodzi w tryb zgodności ze starszym skalowaniem. Przestaje nadpisywać skalę obiektu głównego, pozwala działać animacji i dostosowuje zapamiętaną wysokość. Właśnie tę wysokość otrzymują inni gracze, więc również widzą zmianę rozmiaru wywołaną animacją.

Przy kolejnym użyciu suwaka, gestu lub OSC uniwersalne skalowanie ponownie przejmuje sterowanie i nadpisuje skalę z animacji. Gdy opcja Detect Legacy Scaling jest wyłączona, gra cały czas nadpisuje skalę obiektu głównego, więc animacje skali nie dają efektu. Wykrywanie jest też zablokowane przez pierwszą sekundę po wczytaniu avatara, dlatego gra nadpisuje skalę ustawioną przez stan domyślny.

### Adresy OSC [#osc-endpoints]

Skala jest dostępna przez OSC, a wartości przeznaczone tylko do odczytu udostępnia również OSCQuery. Pozostałe funkcje opisuje strona [OSC](/avatars/osc/).

| Adres | Kierunek | Typ | Znaczenie |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | odbierany i wysyłany | float | Bieżąca wysokość oczu w metrach. Przesłanie jednej wartości zmiennoprzecinkowej ustawia wysokość. Gra wysyła tę wartość przy każdej zmianie wysokości oraz po zmianie avatara. |
| `/avatar/eyeheightmin` | wysyłany | float | Najmniejsza wysokość dostępna dla gracza. |
| `/avatar/eyeheightmax` | wysyłany | float | Największa wysokość dostępna dla gracza. |
| `/avatar/eyeheightscalingallowed` | wysyłany | bool | Określa, czy ręczne skalowanie jest dozwolone. W bieżącym buildzie zawsze `true`, zobacz [Zakres](#range). |

### Przygotowanie avatara do skalowania [#what-to-do-as-a-creator]

1. Ustaw View Position w komponencie [CVR Avatar](/cck/components/cvr-avatar) na wysokości oczu. To pole określa wysokość odniesienia dla każdej skali. Zbyt wysoko umieszczony punkt widoku sprawi więc, że avatar będzie za mały przy każdej wybranej wysokości. Ma to znaczenie również w przypadku avatarów typu Generic. Klienci innych graczy skalują je tylko wtedy, gdy wysokość View Position jest większa od zera.
2. Usuń przełączniki i suwaki animujące skalę obiektu głównego. Uniwersalne skalowanie jest dostępne dla każdego gracza, a gracze z wyłączoną opcją Detect Legacy Scaling i tak nie zobaczą tej animacji.
3. Jeśli efekt ma zmieniać wielkość części avatara, animuj obiekt podrzędny. Gra nadpisuje wyłącznie skalę obiektu głównego. Zastosuj tę samą zasadę do pozycji i obrotu. Po wykonaniu aktualizacji przez komponent `Animator` gra przywraca lokalną pozycję i obrót obiektu głównego zarówno u lokalnego gracza, jak i u pozostałych (zobacz [Sloty podmiany klipów i warstwy](/avatars/override-slots-and-layers)). Animacja może więc przemieszczać jedynie obiekt podrzędny, na przykład szkielet.

Aby sprawdzić działanie skalowania, przesuń suwak Avatar Height i obserwuj avatar w lustrze. Następnie sprawdź na drugim kliencie, czy inni gracze widzą avatar o takim samym rozmiarze.

## Ukrywanie avatarów innych graczy [#remote-avatar-culling]

Każdy klient osobno ustala dla każdego innego gracza, czy wyświetlać jego avatar i ile danych sieciowych pobierać.

### Kamery uwzględniane przy ocenie widoczności [#cameras-that-count]

Gra sprawdza położenie każdego innego gracza względem widoku lokalnego gracza oraz przenośnej kamery i jej trybu ruchu po ścieżce, gdy są włączone. Filmowani gracze są więc traktowani jako widoczni na ekranie, nawet gdy lokalny gracz patrzy gdzie indziej. Żadne inne kamery nie są uwzględniane, w tym lustra oraz kamery w światach i propach. Gdy opcja Cull Avatars by View jest włączona, gracz poza polem widzenia lokalnego gracza (zobacz poniżej) jest ukryty również w lustrze lub na ekranie kamery w świecie.

Gracz jest w polu widzenia, gdy jego obiekt główny znajduje się w odległości do `3` m od dowolnej z tych kamer lub kierunek do niego tworzy kąt mniejszy niż około 101 stopni z kierunkiem patrzenia kamery (iloczyn skalarny co najmniej `-0.2`). Gra sprawdza szeroki stożek bez testowania bryły widzenia kamery. We wszystkich opisanych poniżej obliczeniach używa odległości od najbliższej uwzględnianej kamery.

### Dlaczego avatar jest ukrywany? [#why-an-avatar-gets-culled]

Każdy z poniższych powodów ukrywania zależy od ustawienia u oglądającego, w menu Settings > Content Filters > Avatar Distance Disabling. Przy wyłączonych wszystkich trzech opcjach mechanizm ten nie ukrywa żadnego avatara. Domyślnie ukrywanie zależne od odległości jest jednak włączone. W nowym lub zresetowanym pliku ustawień opcja Disable Avatars at Distance jest włączona z odległością `25` m, a opcja Filter Friends również jest włączona. Gra zapisuje wszystkie ustawienia, łącznie z wartościami domyślnymi, więc gracze, którzy mieli już plik ustawień przed wydaniem 2026.6.0, zachowują zapisane wartości. Jeśli nigdy nie zmieniali tych opcji, nadal obowiązują ich dawne wartości domyślne, czyli wyłączone ukrywanie zależne od odległości z progiem `10` m i wyjątkiem dla znajomych. Poniższa tabela zawiera wartości domyślne z bieżącego buildu gry.

| Powód | Ustawienie (klucz) | Wartość domyślna | Reguła |
|--------|---------------|---------|------|
| Odległość | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), odległość w Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, od `5` do `50` m) | włączone, `25` m | Gra ukrywa avatar poza określoną odległością. Wyświetla go ponownie, gdy znajdzie się o `0.5` m bliżej niż ustawiony próg. |
| Pole widzenia | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | wyłączone | Gra ukrywa avatar poza polem widzenia. |
| Limit liczby | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), liczba w Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, od `5` do `50`) | wyłączone, `10` | Gra wyświetla tylko określoną liczbę najbliższych avatarów. Już widoczne avatary są traktowane jako bliższe o `1.5` m, aby ograniczyć migotanie na granicy limitu. |

Opcja Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) jest domyślnie włączona, więc znajomi podlegają takim samym zasadom ukrywania ze względu na odległość i limit liczby jak pozostali gracze. Gdy oglądający wyłączy tę opcję, znajomi nie podlegają tym ograniczeniom i nie zajmują miejsc w limicie liczby avatarów. Dawna opcja wyświetlania zastępczego avatara w oddali została usunięta. W miejscu ukrytego avatara wyświetla się teraz jego model Lookalike.

Plakietki z nazwami graczy podlegają osobnym regułom ukrywania. Plakietka jest widoczna, gdy gracz znajduje się w polu widzenia i w odległości do `25` m.

### Przebieg ukrywania avatara [#what-happens-when-an-avatar-is-culled]

Gdy avatar jest ukryty ze względu na odległość lub limit liczby, klient oglądającego wyświetla w jego miejscu [model Lookalike](/avatars/lookalikes) gracza albo postać zastępczą, której poza wynika z sieciowych danych IK. Dzieje się tak, dopóki gracz znajduje się w polu widzenia lub opcja Cull Avatars by View jest wyłączona. W przypadku ukrycia gracza przez opcję Cull Avatars by View klient nie wyświetla żadnego modelu.

1. W klatce, w której gra zaczyna ukrywać avatar, ustawia parametr podstawowy `IsAnimatorEnabled` na `false`, a komponent Animator wykonuje jeszcze jedną aktualizację z tą wartością. Użyj tego parametru, aby przełączyć avatar w stan odpowiedni do zatrzymania animacji (zobacz [Parametry komponentu Animator](/avatars/animator-parameters)).
2. W następnej klatce gra dezaktywuje obiekt główny GameObject avatara i wyświetla w jego miejscu model Lookalike. Komponent Animator zachowuje swój stan podczas wyłączenia.
3. Podczas ukrycia klient przestaje stosować parametry podstawowe z danych ruchu gracza i odbierać wartości jego ustawień [Advanced Avatar Settings](/avatars/aas-bookkeeping) (AAS).
4. Gdy gra ponownie wyświetla avatar, robi to pod koniec klatki, po zapisaniu pozy ciała z danych sieciowych dla tej klatki. W tym samym momencie znika model Lookalike. Gra ponownie aktywuje obiekt główny, przywraca parametrowi `IsAnimatorEnabled` wartość `true`, stosuje najnowsze wartości AAS, zapisuje na nowo pełny zestaw wartości parametrów podstawowych i wymusza aktywację parametru `CancelEmote` na jedną klatkę.

Ponieważ obiekt główny jest nieaktywny, na avatarze zatrzymuje się działanie wszystkich elementów, w tym komponentu Animator, Dynamic Bones i Magica Cloth (zobacz [Dynamika](/avatars/dynamics)), komponentów typu Constraint w Unity, cząstek, źródeł dźwięku, świateł, skryptów Lua i aktualizacji tekstur Custom Render Texture oraz wszystkiego, co działa tylko wtedy, gdy obiekt GameObject jest aktywny. Poza avatarem nadal działają komunikacja głosowa gracza, jego kolider kapsułowy (wciąż dopasowywany do wysokości gracza), plakietka z nazwą, aktualizacja pozycji obiektu głównego, wyświetlanie modelu Lookalike w miejscu avatara oraz przesył danych sieciowych (zobacz [Poziom zainteresowania danymi Network IK](#network-ik-interest)).

Jeśli avatar pozostaje ukryty z powodu odległości lub limitu liczby dłużej, niż określa opcja Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, domyślnie `60`, wartość `0` pozostawia avatary w pamięci), gra całkowicie zwalnia go z pamięci. Po powrocie w zasięg pobiera go i odtwarza na nowo. Ukrywanie ze względu na pole widzenia nigdy nie powoduje zwolnienia avatara z pamięci. Model Lookalike pozostaje widoczny, a gdy gracz wróci w zasięg, jego plakietka z nazwą pokazuje statusy Queued, Downloading N% i Loading do chwili ponownego pojawienia się avatara. Ponownie wczytany avatar zaczyna działać od początku, z komponentami skonfigurowanymi na nowo. Pobieranie avatara jest wstrzymane, dopóki gracz pozostaje ukryty z dowolnego z trzech powodów. Gracz, który dołączy daleko od oglądającego, pozostaje więc widoczny jako model Lookalike do chwili wejścia w zasięg.

Widoczny avatar innego gracza nadal animuje się, nawet gdy żaden z jego rendererów nie znajduje się na ekranie. Gra ustawia komponent `Animator` każdego avatara, zarówno lokalnego, jak i jego kopii u innych graczy, w tryb Always Animate. Maszyna stanów nadal działa, a transformacje kości są aktualizowane. Dopiero ukrywanie przez samą grę ze względu na odległość, pole widzenia lub limit liczby zatrzymuje animację przez dezaktywację całego avatara.

Gdy opcja Dehumanize Remote Avatars jest włączona (w tej samej sekcji ustawień, domyślnie wyłączona), klient oglądającego usuwa konfigurację szkieletu typu Humanoid z avatarów innych graczy mających najwyżej 256 warstw i 1024 parametry, gdy steruje nimi za pomocą sieciowego IK. Przy odtwarzaniu emotki przywraca tę konfigurację z zachowaniem stanu komponentu Animator. Menu ostrzega, że podczas emotek mogą wystąpić chwilowe zacięcia i może dojść do zresetowania trwających przejść między stanami.

## Poziom zainteresowania danymi Network IK [#network-ik-interest]

Niezależnie od ukrywania klient każdego oglądającego otrzymuje mniej danych śledzenia danego gracza, im dalej gracz znajduje się od uwzględnianych kamer oglądającego. Ilość danych dodatkowo maleje, gdy avatar jest ukryty lub znajduje się poza polem widzenia. Dokładne progi odległości określa serwer.

Klient żąda danych śledzenia twarzy, oczu i palców tylko dla graczy w polu widzenia. W miarę spadku poziomu zainteresowania najpierw przestają docierać dane śledzenia twarzy i oczu, a następnie palców. Na najniższych poziomach przesyłane są głównie dane obiektu głównego, a częstotliwość aktualizacji pozy ciała jest ograniczona. Jeśli gracz z ukrytym avatarem jest wyświetlany jako model Lookalike, aktualizacje pozy ciała nadal docierają z częstotliwością właściwą dla jego odległości, lecz bez danych twarzy, oczu i palców. Obniżony poziom zainteresowania przeznaczony dla ukrytych avatarów dotyczy wyłącznie graczy, dla których klient nie wyświetla żadnego modelu (poza polem widzenia oglądającego przy włączonej opcji Cull Avatars by View).

Gdy poziom zainteresowania danymi avatara innego gracza przestaje obejmować dane twarzy, gra wyłącza w jego kopii synchronizację ruchu ust i ruch oczu. Wizemy, mruganie, ruch oczu i wartości [śledzenia twarzy przez OSC](/avatars/osc-face-tracking) przestają się aktualizować, dopóki gracz znów nie znajdzie się blisko i w polu widzenia. Uwzględnij to przy tworzeniu efektów zależnych od parametrów śledzenia twarzy. Oglądający nie zobaczy ruchu tych efektów na avatarze znajdującym się daleko lub za nim.

## Powiązane strony [#related]

Strona [Parametry komponentu Animator](/avatars/animator-parameters) wymienia `IsAnimatorEnabled` i pozostałe parametry podstawowe, [Lookalikes](/avatars/lookalikes) opisuje modele wyświetlane u innych graczy w miejscu ukrytego avatara, a strona [OSC](/avatars/osc) omawia pozostałe funkcje OSC. Pole View Position znajduje się w komponencie [CVR Avatar](/cck/components/cvr-avatar).
