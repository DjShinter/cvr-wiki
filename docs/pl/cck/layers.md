---
title: "Warstwy"
description: "Warstwy Unity zarezerwowane przez ChilloutVR, warstwy dozwolone w propach, zmiany zarezerwowanych warstw przy wczytywaniu świata, macierz kolizji świata i warstwa Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR wyznacza konkretne zadania większości z 32 warstw Unity i przenosi obiekty z warstw niedostępnych dla danego rodzaju zawartości. Jest to istotne przy tworzeniu kolizji w świecie, barier zatrzymujących jedynie graczy, propów wymagających specjalnej warstwy lub obiektów widocznych tylko w przenośnej kamerze.

## Wykaz warstw [#the-layer-table]

CCK zapisuje nazwy warstw w menedżerze tagów projektu. Warstwom od 6 do 15 zawsze przywraca nazwy CCK, a warstwy od 16 do 31 zachowują nazwy nadane w projekcie. Skrypty pobierają numery warstw z typu `CVRLayers` (`CVR.CVRLayers` w Lua, `CVRLayers` w przestrzeni nazw `CVR` w WASM). Nazwy warstw od 13 do 15 różnią się od nazw stosowanych przez CCK, dlatego tabela zawiera oba warianty.

| Indeks | Nazwa w projekcie CCK | Nazwa w `CVRLayers` w skryptach | Przeznaczenie | Dozwolona w propach |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Zwykła geometria. Trafiają tu obiekty z niedozwolonych warstw. | tak |
| 1 | `TransparentFX` | `TransparentFX` | Wbudowana warstwa Unity. | tak |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Obiektów tej warstwy nie wykrywają zapytania fizyki polegające na rzutowaniu promienia. Znajdują się na niej wyzwalacze [Gravity Zone](/cck/components/gravity-zone). Cząsteczki avatarów i propów nigdy z nią nie kolidują. | tak |
| 3 | (pusta) | `Layer3` | Gra jej nie wykorzystuje. | nie |
| 4 | `Water` | `Water` | Warstwa wyzwalaczy [Fluid Volume](/cck/components/fluid-volume). | tak |
| 5 | `UI` | `UI` | Interfejs światów i propów. Przenośna kamera ma osobny przełącznik tej warstwy. | tak |
| 6 | `PassPlayer` | `PassPlayer` | Zatrzymuje obiekty na warstwie `Default`, ale pozwala graczom przechodzić przez bariery. | tak |
| 7 | `BlockPlayer` | `BlockPlayer` | Zatrzymuje graczy, ale przepuszcza obiekty na warstwie `Default`. | tak |
| 8 | `PlayerLocal` | `PlayerLocal` | Lokalny avatar i kolizje lokalnego gracza. | nie |
| 9 | `PlayerClone` | `PlayerClone` | Zarezerwowana przez grę. | nie |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatary pozostałych graczy. | nie |
| 11 | `MirrorReflection` | `MirrorReflection` | Uwzględniona w ustawieniu lustra Reflect Players. Kamera gracza również ją renderuje. | tak |
| 12 | `Camera Only` | `CameraOnly` | Widoczna w przenośnej kamerze, niewidoczna bezpośrednio dla gracza (zobacz niżej). | tak |
| 13 | `CVRReserved1` | `CVRReserved2` | Własny obszar efektów postprocessingu gry. | nie |
| 14 | `CVRReserved2` | `CVRReserved3` | Lustra świata, umieszczone na tej warstwie, aby nie odbijały się nawzajem. | nie |
| 15 | `CVRReserved3` | `UIInternal` | Menu gry i pozostałe wewnętrzne elementy interfejsu. | nie |
| Od 16 do 31 | Od `CVRContent1` do `CVRContent16` | Od `CVRContent1` do `CVRContent16` | Dostępne do dowolnego wykorzystania w światach, objęte własną macierzą kolizji. | nie |

Zachowanie warstw `PassPlayer` i `BlockPlayer` wynika z ustawień fizyki gry, niezależnie od komponentów. Kamera trzecioosobowa przechodzi przez obiekty na warstwie `PassPlayer` oraz warstwach 2, 4 i od 8 do 14.

## Avatary [#avatars]

W avatarach nie ma możliwości wyboru warstw. Przy filtrowaniu kopii avatara gra przenosi każdy obiekt GameObject na warstwę `PlayerLocal` (8) w lokalnym avatarze lub `PlayerNetwork` (10) w avatarze innego gracza. Model [Lookalike](/avatars/lookalikes) lub postać zastępcza wyświetlana zamiast avatara korzysta z tych samych warstw. Obowiązuje `PlayerLocal` (8) dla modelu zastępczego używanego przez lokalnego gracza podczas wczytywania avatara lub podglądu modelu Lookalike oraz `PlayerNetwork` (10) dla modeli pozostałych graczy. Podgląd avatara w menu znajduje się na warstwie `Camera Only` (12), a kamera podglądu renderuje wyłącznie tę warstwę. Tak samo działa podgląd modelu Lookalike w szczegółach własnego avatara.

## Propy [#props]

W propach dozwolone są tylko warstwy 0, 1, 2, 4, 5, 6, 7, 11 i 12. Podczas wczytywania propa gra przenosi wszystkie obiekty z innych warstw na `Default`. Odbywa się to tylko raz, na propie w postaci przygotowanej przez twórcę, więc warstwa ustawiona później przez skrypt nie podlega ponownej kontroli.

W aktualnym buildzie gry lista obejmuje `MirrorReflection`, choć starsze informacje o wydaniach pomijały tę warstwę.

## Światy [#worlds]

Światy mogą korzystać ze wszystkich warstw poza czterema traktowanymi przez grę jako wewnętrzne: 9 (`PlayerClone`), 13, 14 i 15. W skryptach `CVRLayers.IsInternalLayer(layer)` zwraca `true` dokładnie dla tych czterech warstw. Przy wczytywaniu świata gra przenosi na `Default` wszystkie obiekty z tych warstw, zarówno w scenie, jak i w prefabach przywoływanych później przez świat oraz prototypach drzew terenu. Komponent lustra sam umieszcza lustra świata na warstwie 14 (zobacz [CVR Mirror](/cck/components/cvr-mirror)).

Podczas działania gry Lua stosuje tę samą regułę. Ustawienie warstwy wewnętrznej przez `GameObject.layer` zgłasza wyjątek `InternalLayerUsedException`. Z Lua można ustawić dowolną inną warstwę, również w propach i avatarach, gdyż w ich przypadku gra sprawdza warstwy tylko przy wczytywaniu zawartości. Metoda zapisu właściwości `GameObject.layer` w skrypcie WASM nie wykonuje takiej kontroli. W skryptach światów i propów działa na obiektach zawartości, do której należy skrypt, i przyjmuje dowolną warstwę. Przed ustawieniem warstwy sprawdź ją więc za pomocą `CVRLayers.IsInternalLayer`. W skrypcie avatara metoda zapisu zgłasza wyjątek, podobnie jak każde wywołanie ze sprawdzaniem dostępu (zobacz [Uprawnienia](/wasm/permissions#avatar-scripts)).

## Macierz kolizji [#the-collision-matrix]

Gra zmienia jedynie kolizje obejmujące przynajmniej jedną warstwę zawartości (od 16 do 31). Kolizje między warstwami od 0 do 15 zawsze wynikają z własnych ustawień fizyki gry i nie można ich zmieniać.

Bez własnej macierzy wszystkie warstwy oprócz `UI` (5) i `UIInternal` (15) kolidują z warstwami od 16 do 31. Jeśli w komponencie [CVR World](/cck/components/cvr-world) włączono opcje Use Advanced Settings i Use Custom Collision Matrix, gra dla tych par stosuje wartości z `collisionMatrix` projektu. CCK wypełnia tę macierz na podstawie ustawień Physics projektu za pomocą Capture Collision Matrix. Najpierw skonfiguruj macierz w oknie Project Settings w Unity, a przed przesłaniem świata pobierz jej wartości przyciskiem Capture Collision Matrix.

| Wiersz macierzy | Działanie w grze |
|------------|----------------|
| Dowolna warstwa względem warstw od 16 do 31 | To od macierzy zależy, czy warstwy ze sobą kolidują. |
| `PlayerLocal` (8) względem warstw od 16 do 31 | Określa także, czy kontroler lokalnego gracza i kamera trzecioosobowa kolidują z daną warstwą zawartości. |
| Pary warstw od 0 do 15 | Gra pomija te wpisy i zachowuje własne ustawienia. |

Gra ustawia macierz przy wczytywaniu świata i przywraca domyślną macierz przy wczytywaniu świata bez ustawień zaawansowanych.

## Kamery i warstwa Camera Only [#cameras-and-the-camera-only-layer]

Jeśli w świecie znajduje się kamera referencyjna, gra ignoruje jej maskę renderowania. Kamera gracza renderuje wszystkie warstwy poza 12 (`Camera Only`), 13 i 15. Bez kamery referencyjnej używana jest domyślna maska, która również pomija te trzy warstwy. Postprocessing kamery gracza zawsze obejmuje obszar efektów gry na warstwie 13 i nigdy nie uwzględnia obszarów efektów na warstwie 12.

Przenośna kamera korzysta z maski kamery gracza, dodając warstwę 12 i usuwając warstwę 15. Ma osobne przełączniki dla `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) i `PlayerNetwork` (10) oraz uwzględnia obszary efektów postprocessingu na warstwie 12. Kamera poruszająca się po ścieżce także dodaje warstwę 12, a pomija warstwy 5 i 15.

Elementy na warstwie `Camera Only` są więc widoczne wyłącznie w przenośnej kamerze oraz w jej trybie ścieżki. Mogą to być ukryte obiekty pomocnicze, tło do zdjęć lub obszar postprocessingu działający tylko przy fotografowaniu. Lustra odbijają tę warstwę jedynie wtedy, gdy uwzględnia ją ich maska odbicia. CCK ostrzega o takim ustawieniu lustra.

## Powiązane strony [#related]

Etapy wczytywania, w których gra przenosi obiekty między warstwami, opisuje strona [Filtrowanie zawartości](/cck/content-filtering), a obsługę warstw luster strona [CVR Mirror](/cck/components/cvr-mirror).
