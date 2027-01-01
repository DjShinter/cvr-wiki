---
title: "Limity zawartości"
description: "Wszystkie stałe limity stosowane przez bieżący build gry przy wczytywaniu avatarów, propów i światów, wraz z wartościami i skutkami przekroczenia."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "1fb5c03f4cc2"
---

Przed wyświetleniem avatara, propa lub świata gra usuwa niedozwolone komponenty i sprawdza kilka stałych limitów. Zestawienie ograniczeń dla każdego rodzaju zawartości pomaga uniknąć tworzenia obiektów, które działałyby tylko w edytorze.

Wszystkie informacje sprawdzono w publicznym buildzie 27823470 (1 stycznia 2027 r.), a limity uruchamiania skryptów w buildzie skryptowym (public-scripting, build 27823568). Osobny wykaz dopuszczalnych komponentów znajduje się na stronie [Dozwolone komponenty](/cck/allowed-components).

## Stosowanie limitów [#how-limits-are-applied]

Gra sprawdza wszystkie komponenty w hierarchii obiektu głównego zawartości, także na nieaktywnych obiektach, w kolejności zwracanej przez funkcję Unity `GetComponentsInChildren` (w głąb, zgodnie z kolejnością w hierarchii). Usuwa komponent, który nie przejdzie kontroli, oraz wszystkie komponenty na tym samym obiekcie GameObject, które wymagają go przez `[RequireComponent]`. Po osiągnięciu limitu liczbowego gra zachowuje pierwsze komponenty w tej kolejności, a usuwa następne. Zniknie więc źródło dźwięku umieszczone głęboko w hierarchii lub na dalszym obiekcie podrzędnym.

Limity liczbowe obowiązują przy tworzeniu każdej kopii avatara lub propa na każdym kliencie, więc dla wszystkich kopii wartości są takie same. Gra nie informuje gracza o usunięciu komponentu. Aby ustalić, co usunięto, włącz Enable Verbose Logging w sekcji Content Filter ustawień Experimental i sprawdź log, zgodnie z opisem w sekcji [Ustalanie, które komponenty usunięto](/cck/allowed-components#finding-out-what-was-removed).

## Avatary [#avatars]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Źródła dźwięku | 100 na avatar | Gra usuwa 101. i każdy kolejny komponent `AudioSource`. |
| Filtry dźwięku | 100 na avatar | Gra zlicza sześć komponentów filtrów dźwięku Unity oraz `SteamAudioSource` i usuwa nadmiarowe komponenty. |
| Aktywne wskaźniki i wyzwalacze | 256 na lokalnym avatarze, 64 na każdym avatarze innego gracza | Gra zwalnia miejsce, wyrejestrowując najwcześniej zarejestrowany element tego avatara. Zobacz [Wskaźniki i wyzwalacze](#pointers-and-triggers). |
| Kamery | Wymagane Target Texture | Gra usuwa kamerę bez tekstury docelowej i ogranicza wartość Depth do zakresu od 1 do 99. |
| `RectTransform` | Niedozwolony | Gra usuwa cały obiekt GameObject wraz z obiektami podrzędnymi, ponieważ filtr usuwa niedozwolony komponent transformacji przez zniszczenie jego obiektu GameObject. |
| Warstwy | Ustalane przez grę | Gra przenosi każdy obiekt na warstwę 8 (PlayerLocal) w lokalnym avatarze, a w avatarach innych graczy na warstwę 10 (PlayerNetwork). |
| Tagi | Reset | Każdy obiekt GameObject otrzymuje tag `Untagged`. |
| Sortowanie rendererów | Domyślna warstwa sortowania, kolejność najwyżej 1 | Gra resetuje `sortingLayerID` i ogranicza `sortingOrder` do 1. |
| Kolidery bez Is Trigger | Pod kością bioder w lokalnym avatarze | Gra usuwa te kolidery. Zachowane kolidery, które nie mają komponentu `Rigidbody`, otrzymują go w trybie kinematycznym. Reguła nie dotyczy koliderów w trybie Is Trigger w lokalnym avatarze. |
| Kolizje cząsteczek | Bez kolizji z warstwą 2 (Ignore Raycast) | Gra usuwa warstwę z maski `collidesWith` i ogranicza `colliderForce` do 1 000 000. |
| Uruchamianie skryptów | 30 sekund | W buildzie skryptowym skrypty Lua i WASM w avatarze muszą zakończyć inicjalizację w ciągu 30 sekund. W przeciwnym razie avatar nie wczyta się na danym kliencie, a w logu pojawi się `Async tasks of ... did not finish in 30 seconds`. Inny gracz widzi wtedy postać zastępczą jako czerwony hologram i status Failed to load na plakietce z nazwą gracza. Jeśli błąd wystąpi na kliencie gracza korzystającego z avatara, sam gracz także przyjmuje postać tego czerwonego hologramu zastępczego. Wczytanie avatara nie powiedzie się także wtedy, gdy inicjalizacja skryptu Lua zgłosi wyjątek. Błąd inicjalizacji WASM trafia jedynie do logu, a avatar wczytuje się z zatrzymanymi skryptami WASM. |
| Synchronizowane parametry | 3200 bitów | Parametry wykraczające poza budżet pozostają lokalne. Gra nie wyświetla ostrzeżenia. Zobacz [Synchronizacja AAS i profile](/avatars/aas-bookkeeping/). |

Komponenty dopuszczone wyłącznie w lokalnym avatarze, na przykład [FPR Exclusion](/cck/components/fpr-exclusion) i [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), gra usuwa z kopii widocznych u innych graczy.

## Propy [#props]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Źródła dźwięku | 100 na prop | Gra usuwa kolejne komponenty `AudioSource` powyżej limitu. |
| Filtry dźwięku | 100 na prop | Obowiązuje ten sam sposób zliczania co w avatarach. |
| Odtwarzacze wideo | 1 na prop | Gra zachowuje tylko pierwszy komponent [CVR Video Player](/cck/components/cvr-video-player). |
| Aktywne wskaźniki i wyzwalacze | 64 na prop | Gra wyrejestrowuje najwcześniej zarejestrowany element propa. |
| Komponenty Canvas | Tylko World Space | Gra usuwa `Canvas` w trybie Screen Space Overlay lub Screen Space Camera wraz z jego obiektem GameObject i obiektami podrzędnymi. |
| Kamery | Wymagane Target Texture | Gra usuwa kamerę bez tekstury docelowej i ogranicza wartość Depth do zakresu od 1 do 99. |
| Warstwy | 0, 1, 2, 4, 5, 6, 7, 11 i 12 | Gra zastępuje każdą inną warstwę warstwą 0 (Default). |
| Tagi | Reset | Każdy obiekt GameObject otrzymuje tag `Untagged`. |
| Sortowanie rendererów | Domyślna warstwa sortowania, kolejność najwyżej 1 | Tak samo jak w avatarach. |
| Zagnieżdżone obiekty główne zawartości | Niedozwolone | Główny komponent [CVR Spawnable](/cck/components/cvr-spawnable) reprezentuje samego propa. Gra usuwa każdy dodatkowy `CVRSpawnable` lub `CVRAvatar` wewnątrz propa. |
| [CVR Interactable](/cck/components/cvr-interactable) | Tylko wyzwalacze propów | Gra usuwa wyzwalacze spoza listy dla propów, nadaje wszystkim akcjom tryb Local Not Networked i usuwa operacje Spawn Object. |
| Lokalne skrypty Lua | Tylko gracz, który przywołał propa | Gra usuwa komponent [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) z włączoną opcją Local Only u wszystkich graczy poza osobą, która przywołała propa. |
| Kolizje cząsteczek | Tak samo jak w avatarach | Gra wyklucza warstwę 2 i ogranicza `colliderForce` do 1 000 000. |
| Uruchamianie skryptów | 30 sekund | Obowiązuje ta sama reguła co w avatarach, sprawdzana na każdym kliencie. Jeśli wystąpi błąd na kliencie gracza, który przywołał propa, jego HUD wyświetli Prop Failed to Load z przyczyną Async Error, a prop zostanie usunięty u wszystkich. Jeśli błąd wystąpi u innego gracza, prop po prostu się u niego nie pojawi i nikt nie otrzyma komunikatu. Na liście propów w szybkim menu pojawi się przy nim status `Prop failed to load`, gdy lista będzie obejmować wszystkie znane propy, a nie tylko przywołane. |
| Synchronizowane wartości i synchronizacje transformacji obiektów podrzędnych | 160 bajtów, najwyżej 160 wpisów na każdej liście | Gra najpierw zlicza synchronizowane wartości, a następnie synchronizacje transformacji obiektów podrzędnych. Od pierwszego wpisu, który nie mieści się w budżecie, żaden kolejny nie podlega synchronizacji. W logu pojawia się `<prop name> is over the sync limit, only the first <n> of its <total> sync values will sync` (lub odpowiednik dla sub-syncs). Gra odrzuca w całości listę zawierającą ponad 160 wpisów. Zobacz [CVR Spawnable](/cck/components/cvr-spawnable). |

Dozwolone warstwy to Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) i CameraOnly (12).

## Światy [#worlds]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Źródła i filtry dźwięku, odtwarzacze wideo | Brak limitu | W świecie nie obowiązują limity liczbowe tych komponentów. |
| Aktywne wskaźniki i wyzwalacze | Pozostałe miejsca z 4096 | Światy nie mają osobnego limitu i współdzielą limit całej sceny ze wszystkimi avatarami i propami. |
| Warstwy zarezerwowane | 9, 13, 14 i 15 | Gra przenosi obiekty z warstwy PlayerClone (9), dwóch zarezerwowanych warstw CVR (13, 14) oraz UIInternal (15) na warstwę 0. To samo dotyczy prefabów drzew na komponencie `Terrain`. |
| Tagi | Reset | Każdy obiekt GameObject otrzymuje tag `Untagged`. |
| Kamery | Depth od 1 do 99 | Gra ogranicza wartość Depth. Kamerę bez Target Texture zachowuje, ale wyłącza. |
| `CVRWorld` | Wymagany dokładnie jeden | Jeśli scena nie zawiera komponentu [CVR World](/cck/components/cvr-world), wczytanie się nie powiedzie, a w logu pojawi się `The world scene has no CVRWorld!`. |
| [Game Instance Controller](/cck/components/game-instance-controller) | 5 na świat, po 16 drużyn | Gra usuwa kontroler z ponad 16 drużynami podczas wczytywania świata. Po zarejestrowaniu pięciu kontrolerów ignoruje pozostałe i zapisuje w logu `Ignoring game instance controller <id>, the world already has 5`. |
| Współczynnik LOD | 2 przy polu widzenia 60 stopni | Przy każdym wczytaniu świata gra ustala wartość według wzoru `2 * tan(fov / 2) / tan(30)`, zależnie od pola widzenia aktywnej kamery. |
| Rozmiar pobierania i rozmiar po dekompresji | Nie obowiązują | Limity rozmiaru ustawiane przez oglądających dotyczą tylko avatarów i propów. |

## Jednorazowe dźwięki [#one-shot-sounds]

Komponenty [CVR Particle Sound](/cck/components/cvr-particle-sound) i [Gun Controller](/cck/components/gun-controller) odtwarzają klipy jako jednorazowe dźwięki. Gra ogranicza liczbę takich dźwięków odtwarzanych równocześnie przez całą wczytaną zawartość, osobno dla każdej kategorii.

| Kategoria | Dźwięki odtwarzane jednocześnie |
|----------|----------------|
| Avatary | 10 |
| Propy | 25 |
| Światy | 50 |

Gdy limit kategorii zostanie osiągnięty, gra szuka w niej innego avatara, propa lub świata zajmującego więcej miejsc na jednorazowe dźwięki, niż zajmowałby obiekt żądający odtworzenia po uwzględnieniu nowego dźwięku. Jeśli taki obiekt istnieje, gra zatrzymuje najstarszy dźwięk obiektu zajmującego najwięcej miejsc i odtwarza nowy. W przeciwnym razie pomija nowy dźwięk. Dźwięk oczekujący na odtworzenie z opóźnieniem wynikającym z prędkości dźwięku już zajmuje miejsce. Miejsce zwalnia się, gdy dźwięk przestanie grać lub gdy od zaplanowanego momentu odtworzenia upłynie czas równy długości klipu podzielonej przez wartość bezwzględną współczynnika wysokości dźwięku (przyjmowaną jako co najmniej 0,1) i powiększonej o jedną sekundę, zależnie od tego, co nastąpi wcześniej. Zniszczenie komponentu dźwięku cząstek lub broni, który rozpoczął odtwarzanie, zatrzymuje dźwięk.

W praktyce pojedynczy avatar nie może zająć wszystkich miejsc kosztem pozostałych. Na każdym kliencie wszystkie wczytane avatary współdzielą jednak limit 10 jednorazowych dźwięków odtwarzanych równocześnie. Stosuj krótkie klipy i unikaj uruchamiania wielu naraz, ponieważ część może zostać przerwana lub w ogóle się nie odtworzyć.

## Wskaźniki i wyzwalacze [#pointers-and-triggers]

Komponent [CVR Pointer](/cck/components/cvr-pointer) oraz komponenty wyzwalaczy nie korzystają już z koliderów Unity. Gra rejestruje każdy włączony wskaźnik i wyzwalacz we własnym systemie kontaktów, który ma stałe limity pojemności.

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Kontakty w scenie | 4096 | Po zapełnieniu sceny gra w ogóle nie rejestruje nowo włączanych wskaźników i wyzwalaczy. |
| Lokalny avatar | 256 | Po włączeniu kolejnego elementu gra wyrejestrowuje najwcześniej zarejestrowany kontakt tego avatara. |
| Avatary innych graczy | Po 64 | Ta sama reguła wyrejestrowywania. |
| Każdy prop | 64 | Ta sama reguła wyrejestrowywania. |
| Świat | Brak osobnego limitu | Obowiązuje tylko łączny limit 4096. |
| Wskaźniki dodawane graczom przez grę | Poza limitem avatara | Automatyczne wskaźniki Head, Hand, Finger, Foot, Torso i Mouth należą do gracza, więc nie wliczają się do limitu 256 lub 64 na avatarze, ale wliczają się do limitu 4096. |
| Typy na wyzwalacz | 16 | Gra używa tylko pierwszych 16 wpisów listy dozwolonych typów wyzwalacza. Jeśli wyzwalacz ma listę dozwolonych wskaźników, zastępuje ona listę typów i podlega temu samemu limitowi 16. |
| Wskaźniki cząsteczkowe | Po 2 kontakty | Wskaźnik na komponencie Particle System może dotykać wyzwalaczy najwyżej dwiema cząsteczkami naraz. Przy każdym zdarzeniu Enter wyzwalacza systemu cząstek wybiera maksymalnie dwie cząsteczki, umieszcza w położeniu każdej z nich kulę o rozmiarze równym rozmiarowi cząsteczki pomnożonemu przez Radius Scale z modułu Trigger i utrzymuje tę kulę aktywną przez 10 klatek. |
| Sprawdzane pary nakładających się kontaktów | 512 na klatkę | Gra sprawdza najwyżej 512 par nakładających się wskaźników i wyzwalaczy na klatkę w całej scenie. Pary już pozostające w kontakcie zachowują swoje miejsca, a nowe pary powyżej limitu nie są wykrywane w tej klatce. |

Do limitu wliczają się tylko włączone kontakty. Wyrejestrowany wskaźnik pozostaje poza systemem do chwili wyłączenia i ponownego włączenia jego komponentu lub obiektu GameObject. Gra porównuje tagi po zamianie liter na małe, więc `Hand` i `hand` są równoważne.

## Renderowanie i tekstury [#rendering-and-textures]

| Ustawienie | Wartość | Działanie |
|---------|-------|--------|
| Wagi skórowania | 4 kości na wierzchołek | Oba dostępne w grze poziomy jakości (Low PC i High PC) używają czterech wag skórowania. Gra odrzuca wagi powyżej czwartej. |
| Strumieniowanie mipmap | Domyślnie włączone | Budżet tekstur wynosi 80 procent pamięci karty graficznej w MB. Jeśli wynik jest mniejszy niż 2048 MB, gra wyłącza strumieniowanie. Gracz może je wyłączyć w ustawieniach eksperymentalnych. |
| Obniżanie poziomu mipmapy | Najwyżej o 2 poziomy | Ustawienia jakości gry pozwalają mechanizmowi strumieniowania obniżyć rozdzielczość tekstury o najwyżej dwa poziomy mipmapy. |
| Kolejka renderowania plakietek z nazwą gracza | 3010 | Tekst plakietek, tabliczki wskaźników i dymki czatu są renderowane w kolejce 3010. Materiał z wyższym numerem kolejki renderuje się później i może je zasłonić. |
| Głębokość kamery | Od 1 do 99 | Dotyczy kamer we wszystkich rodzajach zawartości. |

Strumieniowanie mipmap obejmuje tylko tekstury zaimportowane z włączoną opcją Streaming Mipmaps. Wagi skórowania i ograniczenie obniżania poziomu mipmapy wynikają z ustawień jakości gry, niezależnie od skryptów.

## Skalowanie gracza i granice świata [#player-scaling-and-world-bounds]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Wysokość avatara ustawiana przez samego gracza | Od 0,2 m do 5 m | Skalowanie gestami lub z menu nie wykracza poza ten zakres. |
| Wysokość avatara ustawiana z innego źródła | Od 0,01 m do 10 000 m | Gra ogranicza do tego zakresu wysokość ustawianą przez OSC lub samą grę. |
| Odległość od początku układu współrzędnych świata | 50 000 m | Gra odrzuca teleportację lub ruch, które zakończyłyby się poza tą granicą. Próba zajęcia siedzenia znajdującego się poza nią nie daje efektu, a gracz, który znajdzie się poza granicą, odradza się. |

Wysokość odradzania podlega osobnej kontroli opisanej na stronie [CVR World](/cck/components/cvr-world).

## Limity ustawiane przez oglądających [#limits-viewers-set]

Usuwanie niektórych elementów zależy od ustawień oglądającego, niezależnie od samej zawartości. W ustawieniach filtra zawartości każdy gracz określa osobno dla znajomych i pozostałych graczy, czy gra ma usuwać z avatarów i propów poszczególne kategorie, takie jak dźwięk, filtry dźwięku, dźwięk dalekiego zasięgu, cząsteczki, kamery, światła, kolidery, kości dynamiczne, skrypty i własne shadery. Przynależność komponentów do kategorii opisuje strona [Dozwolone komponenty](/cck/allowed-components). Kategoria dźwięku dalekiego zasięgu nie powoduje usunięcia elementów. Gra oznacza dźwięk avatarów i propów jako dźwięk krótkiego zasięgu, zgodnie z opisem w sekcji [Filtrowanie zawartości](/cck/content-filtering#audio).

Każdy gracz ma też dwa limity rozmiaru, ustawiane oddzielnie dla avatarów i propów: rozmiar pobierania, domyślnie 200 MB, i rozmiar po dekompresji, domyślnie 500 MB. Rozmiar pobierania to wielkość pliku. Rozmiar po dekompresji to wartość podawana przez serwery ChilloutVR dla przesłanej zawartości, określana w informacjach o wydaniu 2026.6.0 jako szacowane zużycie pamięci. Gra najpierw sprawdza rozmiar pobierania. Zawartość bez podanego rozmiaru po dekompresji zawsze przechodzi drugą kontrolę, a wartość 0 wyłącza dany limit. Gracz, który ustawił limit w starszym ustawieniu pojedynczego rozmiaru (Max Avatar Size lub Max Prop Size), zachowuje tę wartość jako limit rozmiaru pobierania. U pozostałych graczy początkowy limit pobierania wynosi 200 MB, a u wszystkich początkowy limit po dekompresji wynosi 500 MB.

W kilku przypadkach gra pomija te ograniczenia. Własny avatar gracza, w tym avatary z Build & Test, nigdy nie podlega jego limitom. To samo dotyczy avatara lub propa, którego wyświetlanie gracz wymusił w indywidualnych ustawieniach moderacji. Światy w ogóle nie podlegają limitom rozmiaru.

Jeśli avatar przekracza jeden z limitów danego gracza, jego klient go nie pobiera. Zamiast avatara wyświetla model [Lookalike](/avatars/lookalikes), jeśli jest dostępny i gracz ma włączone wyświetlanie modeli Lookalike dla jego użytkownika, a w przeciwnym razie postać zastępczą. Na plakietce z nazwą gracza pojawia się status Download size lub Decompressed size. Aby ustalić, który limit zablokował avatar, wyszukaj w logu oglądającego wpis `Blocked download for <avatar id> - MaxDownloadSize` (lub `MaxDecompressedSize`).

Prop przekraczający limit nie pojawia się na kliencie danego gracza. Na liście propów w jego szybkim menu pojawia się status `Prop was filtered: Blocked by Download Size` (lub `Blocked by Decompressed Size`), gdy lista obejmuje wszystkie znane propy, a nie tylko przywołane. Własne propy gracza podlegają jego limitom, jeśli ma włączone filtrowanie własnych propów (`PlayerLocalPropFiltering`, domyślnie włączone). Żądanie przywołania zawiera wtedy limity propów tego gracza. Gra odrzuca przywołanie propa przekraczającego którykolwiek z nich, a HUD wyświetla Prop spawn refused oraz „Over your max download size” lub „Over your max decompressed size”. Jeśli własny prop mimo to trafi do klienta i przekracza limit, gra go usuwa, a HUD pokazuje Your prop was removed oraz Blocked by Download Size lub Blocked by Decompressed Size. Po wyłączeniu tego ustawienia własne propy omijają oba limity.

Eksperymentalna opcja Advanced Safety nakłada dodatkowe ograniczenia na avatary i propy. Domyślnie jest wyłączona i pomija znajomych, chyba że gracz włączy ją również dla nich. Obowiązują następujące wartości domyślne:

| Limit Advanced Safety | Wartość domyślna |
|-----------------------|---------|
| Komponenty Transform | 3000 |
| Głębokość hierarchii | 50 |
| Źródła dźwięku | 128 |
| Komponenty Rigidbody | 32 |
| Ograniczenia | 512 |
| Kolidery | 256 |
| Komponenty Animator | 64 |
| Światła (z wyłączeniem świateł Not Important) | 2 |
| Cząsteczki | 1 000 000 |
| Wstęgi cząsteczek | 10 000 |
| Siatki | 100 |
| Wielokąty | 2 000 000 |
| Projektory | 20 |

Przy włączonej opcji Advanced Safety gra ogranicza także emisję cząsteczek w seriach do 10 000, kształty kolizji cząsteczek do 256, wielokąty siatek cząsteczek do 100 000, materiały do 750 i wartości połączeń sprężynowych do 512 000. Najpierw zachowuje komponenty na aktywnych obiektach położonych płytko w hierarchii, a pozostałe usuwa.

## Limity ze starszych informacji o wydaniach [#limits-from-older-release-notes]

Niektóre limity ogłoszone przy wcześniejszych wydaniach nie występują w bieżącym buildzie. Limit 1000 rendererów na avatar lub prop (2025r181) już nie obowiązuje. Obecnie gra ogranicza renderery tylko za pomocą opisanych wyżej opcjonalnych limitów Advanced Safety. Zniesiono także regułę RectMask2D dla propów (jeden na prop z najwyżej 250 rendererami pod nim, z wersji 2022r170). Komponent `RectMask2D` jest po prostu dozwolony w propach i światach. Limit 256 wskaźników ogłoszony dla avatarów w wersji 2026r181 dotyczy tylko lokalnego avatara. W avatarach pozostałych graczy limit wynosi 64.

## Powiązane strony [#related]

Wykaz komponentów dopuszczanych przez grę znajduje się na stronie [Dozwolone komponenty](/cck/allowed-components). Ustawienia filtrów gracza opisuje strona [Filtrowanie zawartości](/cck/content-filtering), a budżety skryptów strona [Limity WASM](/wasm/limits).
