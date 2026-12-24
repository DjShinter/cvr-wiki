---
title: "Limity zawartości"
description: "Limity sprawdzane przez bieżący build gry podczas wczytywania avatarów, propów i światów oraz skutki ich przekroczenia."
tags: [cck, avatars, props, worlds, limits, reference]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "42c587c92313"
---

Przed wyświetleniem avatara, propa lub świata gra przepuszcza go przez filtr zawartości, który usuwa niedozwolone komponenty i egzekwuje stałe limity. Warto sprawdzić limity danego rodzaju zawartości przed zbudowaniem konfiguracji, która mogłaby działać tylko w edytorze.

Limity zweryfikowano w stabilnym wydaniu 2026.4.0 (public, build 27217636) i odpowiadającym mu wydaniu skryptowym (public-scripting, build 27217775). Wykaz typów dopuszczanych przez filtr znajduje się na stronie [Dozwolone komponenty](/cck/allowed-components).

## Stosowanie limitów przez filtr [#how-the-filter-applies-limits]

Filtr (`ABI_RC.Core.Util.ContentFiltering.ContentFilter`) sprawdza wszystkie komponenty w hierarchii zawartości, także na nieaktywnych obiektach, w kolejności zwracanej przez `GetComponentsInChildren` Unity. Gra usuwa komponent, który nie przejdzie kontroli, oraz każdy komponent z tego samego obiektu GameObject, który wymaga go przez `[RequireComponent]`. Po osiągnięciu limitu filtr zachowuje wcześniejsze komponenty, a usuwa późniejsze. Może więc zniknąć na przykład źródło dźwięku umieszczone głęboko w hierarchii lub na dalszym obiekcie podrzędnym.

Avatary i propy przechodzą filtrowanie dwukrotnie, przy przygotowaniu prefabu z pakietu, a potem osobno dla każdej tworzonej kopii. W światach oba etapy odbywają się przy wczytaniu sceny. Tworzenie kopii materiałów i sprawdzanie limitów liczbowych gra rozkłada na kilka klatek, ze wspólnym budżetem 3 ms na klatkę dla wszystkich trwających operacji wczytywania. Jeśli w grze brakuje komponentu, włącz eksperymentalne szczegółowe logowanie filtra zawartości, aby szybko ustalić przyczynę. Gra zapisze w dzienniku każdy usuwany komponent i powód usunięcia.

## Avatary [#avatars]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Źródła dźwięku | 100 na avatar | Gra usuwa 101. i każde kolejne źródło `AudioSource`. |
| Filtry dźwięku | 100 na avatar | Gra zlicza sześć typów filtrów dźwięku Unity oraz `SteamAudioSource` i usuwa nadmiarowe komponenty. |
| Aktywne wskaźniki i wyzwalacze | 256 na lokalnym avatarze, 64 na avatarze innego gracza | Gra zwalnia miejsce, wyrejestrowując najwcześniej zarejestrowany element tego avatara. Zobacz [Wskaźniki i wyzwalacze](#pointers-and-triggers). |
| Kamery | Wymagane Target Texture | Gra usuwa kamerę bez tekstury docelowej i ogranicza jej głębokość do zakresu od 1 do 99. |
| `RectTransform` | Niedozwolony | Przy usuwaniu niedozwolonej transformacji filtr usuwa cały jej obiekt GameObject wraz z obiektami podrzędnymi. |
| Warstwy | Ustalane przez grę | Na lokalnym avatarze gra przenosi każdy obiekt na warstwę 8 (PlayerLocal), a na avatarze innego gracza na warstwę 10 (PlayerNetwork). |
| Tagi | Reset | Gra przypisuje `Untagged` każdemu obiektowi GameObject. |
| Sortowanie rendererów | Domyślna warstwa sortowania, kolejność najwyżej 1 | Gra resetuje `sortingLayerID` i ogranicza `sortingOrder` do 1. |
| Kolidery bez Is Trigger | Pod kością bioder w lokalnym avatarze | Gra usuwa te kolidery. Jeśli zachowany kolider nie ma komponentu `Rigidbody`, gra dodaje mu wariant kinematyczny. Reguła pomija kolidery z Is Trigger na lokalnym avatarze. |
| Kolizje cząsteczek | Bez kolizji z warstwą 2 (Ignore Raycast) | Gra usuwa warstwę z maski `collidesWith` i ogranicza `colliderForce` do 1 000 000. |
| Uruchamianie skryptów | 30 sekund | W buildzie skryptowym skrypty Lua avatara muszą zakończyć uruchamianie w czasie `ContentLoadMeta.TaskTimeoutSeconds`. Po przekroczeniu czasu wczytanie avatara kończy się komunikatem „Async Error”. |

Komponenty dozwolone tylko na lokalnym avatarze, na przykład [FPR Exclusion](/cck/components/fpr-exclusion) i [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger), gra usuwa z kopii widocznych dla innych graczy.

## Propy [#props]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Źródła dźwięku | 100 na prop | Gra usuwa nadmiarowe komponenty `AudioSource`. |
| Filtry dźwięku | 100 na prop | Gra zlicza je tak samo jak na avatarach. |
| Odtwarzacze wideo | 1 na prop | Gra zachowuje tylko pierwszy [CVR Video Player](/cck/components/cvr-video-player). |
| Aktywne wskaźniki i wyzwalacze | 64 na prop | Gra wyrejestrowuje najwcześniej zarejestrowany element propa. |
| Płótna | Tylko World Space | Gra usuwa `Canvas` w trybie Screen Space Overlay lub Screen Space Camera wraz z obiektem GameObject i jego obiektami podrzędnymi. |
| Kamery | Wymagane Target Texture | Gra usuwa kamerę bez tekstury docelowej i ogranicza głębokość do zakresu od 1 do 99. |
| Warstwy | 0, 1, 2, 4, 5, 6, 7, 11 i 12 | Gra zamienia każdą inną warstwę na 0 (Default). |
| Tagi | Reset | Gra przypisuje `Untagged` każdemu obiektowi GameObject. |
| Sortowanie rendererów | Domyślna warstwa sortowania, kolejność najwyżej 1 | Tak samo jak w avatarach. |
| Zagnieżdżone obiekty główne zawartości | Niedozwolone | Główny [CVR Spawnable](/cck/components/cvr-spawnable) reprezentuje sam prop. Gra usuwa dodatkowy `CVRSpawnable` lub `CVRAvatar` z wnętrza propa. |
| [CVR Interactable](/cck/components/cvr-interactable) | Tylko wyzwalacze propów | Gra usuwa wyzwalacze spoza listy dla propów i operacje Spawn Object, a każdej akcji nadaje tryb Local Not Networked. |
| Lokalne skrypty Lua | Tylko gracz, który przywołał propa | Gra usuwa `CVRLuaClientBehaviour` z włączonym Local Only u wszystkich pozostałych graczy. |
| Kolizje cząsteczek | Tak samo jak w avatarach | Gra wyklucza warstwę 2 i ogranicza `colliderForce` do 1 000 000. |
| Uruchamianie skryptów | 30 sekund | Tak samo jak w avatarach. Po przekroczeniu czasu wczytanie propa kończy się komunikatem „Async Error”. |

Dozwolone warstwy to Default (0), TransparentFX (1), Ignore Raycast (2), Water (4), UI (5), PassPlayer (6), BlockPlayer (7), MirrorReflection (11) i CameraOnly (12).

## Światy [#worlds]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Źródła i filtry dźwięku, odtwarzacze wideo | Brak limitu | Profil świata nie nakłada limitów liczbowych. |
| Aktywne wskaźniki i wyzwalacze | Pozostałe miejsca z 4096 | Świat nie ma własnego limitu. Współdzieli limit sceny ze wszystkimi avatarami i propami. |
| Warstwy zarezerwowane | 9, 13, 14 i 15 | Gra przenosi na warstwę 0 obiekty z warstwy PlayerClone (9), dwóch zarezerwowanych warstw CVR (13 i 14) oraz UIInternal (15). Dotyczy to także prefabów drzew w `Terrain`. |
| Tagi | Reset | Gra przypisuje `Untagged` każdemu obiektowi GameObject. |
| Kamery | Głębokość od 1 do 99 | Gra ogranicza głębokość, a kamerę bez Target Texture zachowuje w stanie wyłączonym. |
| `CVRWorld` | Wymagany dokładnie jeden | Jeśli scena nie zawiera [CVR World](/cck/components/cvr-world), wczytanie się nie powiedzie. |
| Współczynnik LOD | 2 przy polu widzenia 60 stopni | Przy każdym wczytaniu świata gra ustawia `2 * tan(fov / 2) / tan(30)` według pola widzenia aktywnej kamery. |

## Wskaźniki i wyzwalacze [#pointers-and-triggers]

[CVR Pointer](/cck/components/cvr-pointer) i komponenty wyzwalaczy nie korzystają już z koliderów Unity. Gra zamienia każdy z nich w nadajnik lub odbiornik kontaktu w `NAK.Contacts.ContactManager`, który stosuje stałe limity z `NAK.Contacts.ContactLimits`.

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Kontakty w scenie | 4096 | Po zapełnieniu sceny gra przestaje rejestrować nowo włączane wskaźniki i wyzwalacze. |
| Lokalny avatar | 256 | Po włączeniu kolejnego kontaktu gra wyrejestrowuje najwcześniej zarejestrowany kontakt avatara. |
| Avatary innych graczy | 64 na avatar | Gra wyrejestrowuje najwcześniej zarejestrowany kontakt. |
| Każdy prop | 64 | Gra wyrejestrowuje najwcześniej zarejestrowany kontakt. |
| Świat | Brak osobnego limitu | Obowiązuje tylko łączny limit 4096. |
| Wskaźniki dodawane graczom przez grę | Poza limitem avatara | Automatyczne wskaźniki Head, Hand, Finger, Foot, Torso i Mouth należą do gracza, więc nie wliczają się do limitu 256 lub 64 na avatarze. Wliczają się do limitu 4096. |
| Typy na wyzwalacz | 16 | Gra używa tylko pierwszych 16 wpisów listy dozwolonych typów. Jeśli wyzwalacz ma listę dozwolonych wskaźników, zastępuje ona listę typów i podlega temu samemu limitowi. |
| Wskaźniki cząsteczkowe | Po 2 kontakty | Wskaźnik na Particle System korzysta z puli dwóch kulistych nadajników. Na zdarzenie wyzwalacza przejmuje najwyżej 2 cząsteczki wchodzące do strefy, a każdy nadajnik pozostaje aktywny przez 10 klatek. |
| Nowe pary kolizji | 512 na klatkę | Gra pomija nadmiarowe pary w danej klatce. |

Gra zlicza tylko włączone kontakty. Wyrejestrowany wskaźnik wraca do systemu dopiero po wyłączeniu i ponownym włączeniu jego komponentu lub obiektu GameObject. Porównywanie tagów odbywa się po zamianie liter na małe, więc `Hand` i `hand` są równoważne.

## Renderowanie i tekstury [#rendering-and-textures]

| Ustawienie | Wartość | Działanie |
|---------|-------|--------|
| Wagi skórowania | 4 kości na wierzchołek | Oba poziomy jakości w grze (Low PC i High PC) stosują cztery wagi skórowania. Gra odrzuca pozostałe. |
| Strumieniowanie mipmap | Domyślnie włączone | Budżet tekstur wynosi 80 procent pamięci karty graficznej w MB. Jeśli wynik jest mniejszy niż 2048 MB, gra wyłącza strumieniowanie. Można je też wyłączyć w ustawieniach eksperymentalnych. |
| Obniżanie poziomu mipmapy | Najwyżej o 2 poziomy | Ustawienia jakości pozwalają mechanizmowi strumieniowania zmniejszyć rozdzielczość tekstury najwyżej o dwa poziomy mipmapy. |
| Kolejka renderowania plakietek | 3010 | Tekst plakietek, wskaźniki i dymki czatu korzystają z kolejki 3010. Materiał z wyższym numerem kolejki renderuje się później i może je zasłonić. |
| Głębokość kamery | Od 1 do 99 | Dotyczy kamer we wszystkich rodzajach zawartości. |

Strumieniowanie mipmap działa tylko na teksturach zaimportowanych z włączonym Streaming Mipmaps. Wagi skórowania i ograniczenie poziomu mipmapy wynikają z ustawień jakości gry, niezależnie od skryptów.

## Skala gracza i granice świata [#player-scaling-and-world-bounds]

| Limit | Wartość | Skutek przekroczenia |
|-------|-------|----------------------|
| Wysokość avatara ustawiana przez gracza | Od 0,2 m do 5 m | Przy skalowaniu gestem lub z menu wartości ograniczają `UniversalScaling.UserMinHeight` i `UserMaxHeight`. |
| Wysokość avatara z innych źródeł | Od 0,01 m do 10 000 m | `AbsoluteMinHeight` i `AbsoluteMaxHeight` ograniczają wysokość ustawianą przez OSC i samą grę. |
| Odległość od początku układu współrzędnych świata | 50 000 m | `CVRTools.MaxWorldBounds`. Gra odrzuca teleportację lub ruch kończący się poza tą granicą. Gracz odradza się, gdy usiądzie na siedzeniu poza granicą lub sam znajdzie się poza nią. |

Wysokość odradzania podlega osobnej kontroli opisanej na stronie [CVR World](/cck/components/cvr-world).

## Limity ustawiane przez oglądających [#limits-viewers-set]

Część reguł usuwania zależy od ustawień oglądającego. Każdy gracz ustala osobno dla znajomych i pozostałych graczy, które kategorie gra usuwa z avatarów i propów, na przykład źródła i filtry dźwięku, dźwięk dalekiego zasięgu, cząsteczki, kamery, światła, kolidery, kości dynamiczne, skrypty i niestandardowe shadery. Kategorie przypisane do komponentów opisuje strona [Dozwolone komponenty](/cck/allowed-components). Dźwięk dalekiego zasięgu oznacza źródło ze Spatial Blend poniżej 1.

Gracz może ustawić maksymalny rozmiar pobierania avatarów. Domyślnie limit jest wyłączony (0) i nigdy nie obejmuje lokalnego avatara. Avatar przekraczający limit otrzymuje komunikat „Blocked by Max Size”.

Eksperymentalna opcja Advanced Safety nakłada dodatkowe limity na avatary i propy. Domyślnie jest wyłączona. Omija znajomych, chyba że gracz włączy ją także dla nich. Tabela podaje wartości domyślne.

| Limit Advanced Safety | Wartość domyślna |
|-----------------------|---------|
| Transformacje | 3000 |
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

Przy włączonym Advanced Safety gra ogranicza także emisję cząsteczek w serii do 10 000, kształty kolizji cząsteczek do 256, wielokąty siatek cząsteczek do 100 000, materiały do 750 i wartości połączeń sprężynowych do 512 000. Zachowuje w pierwszej kolejności komponenty na aktywnych obiektach położonych płytko w hierarchii i usuwa pozostałe.

## Limity ze starszych informacji o wydaniach [#limits-from-older-release-notes]

Bieżący build nie stosuje części limitów ogłoszonych przy wcześniejszych wydaniach. Podczas wczytywania i filtrowania gra nie liczy już rendererów, więc limit 1000 na avatar lub prop z wersji 2025r181 nie obowiązuje. Usunięto też regułę z wersji 2022r170, która dopuszczała jeden RectMask2D na prop z maksymalnie 250 rendererami pod nim. `RectMask2D` jest dozwolony w propach i światach. Limit 256 wskaźników, ogłoszony dla avatarów w wersji 2026r181, dotyczy wyłącznie lokalnego avatara. Avatary pozostałych graczy mają limit 64.

## Powiązane strony [#related]

Za opisane działanie odpowiadają `ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI_RC.Core.Util.ContentFiltering.ContentProfiles`, `ABI_RC.Core.Util.ContentFiltering.ContentPermissions`, `ABI_RC.Core.Util.ContentFiltering.AdvancedSafety`, `ABI_RC.Systems.ContentLoading.ContentLoadMeta`, `NAK.Contacts.ContactManager`, `NAK.Contacts.ContactLimits`, `ABI_RC.Systems.AvatarScaling.UniversalScaling` i `ABI_RC.Core.CVRTools` w bibliotece `Assembly-CSharp.dll`. Reguły dopuszczania komponentów opisuje strona [Dozwolone komponenty](/cck/allowed-components), a budżety skryptów strona [Limity WASM](/wasm/limits).
