---
title: "Warstwy"
description: "Warstwy Unity zarezerwowane przez ChilloutVR, warstwy dozwolone w propach, zmiany przy wczytywaniu świata, macierz kolizji i warstwa Camera Only."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR przypisuje większości z 32 warstw Unity określone zadanie i przenosi obiekty z warstw niedozwolonych dla danego rodzaju zawartości. Ma to znaczenie przy konfigurowaniu kolizji w świecie, barier zatrzymujących tylko graczy, propów wymagających określonej warstwy oraz obiektów widocznych jedynie w przenośnej kamerze.

## Wykaz warstw [#the-layer-table]

CCK zapisuje nazwy warstw w menedżerze tagów projektu. Warstwom od 6 do 15 zawsze przywraca nazwy z CCK, a warstwy od 16 do 31 zachowują nazwy nadane w projekcie. Stałe w `ABI_RC.Core.CVRLayers` mają nieco inne nazwy dla warstw od 13 do 15, dlatego tabela podaje obie wersje.

| Indeks | Nazwa w projekcie CCK | Stała w grze | Przeznaczenie | Dozwolona w propach |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | Zwykła geometria. Gra przenosi tu obiekty z niedozwolonych warstw. | tak |
| 1 | `TransparentFX` | `TransparentFX` | Wbudowana warstwa Unity. | tak |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | Promienie nie wykrywają tej warstwy. Używają jej wyzwalacze [Gravity Zone](/cck/components/gravity-zone). Cząsteczki avatarów i propów z nią nie kolidują. | tak |
| 3 | (pusta) | `Layer3` | Gra jej nie używa. | nie |
| 4 | `Water` | `Water` | Warstwa wyzwalaczy [Fluid Volume](/cck/components/fluid-volume). | tak |
| 5 | `UI` | `UI` | Interfejs światów i propów. Przenośna kamera ma dla niej osobny przełącznik. | tak |
| 6 | `PassPlayer` | `PassPlayer` | Zatrzymuje obiekty z `Default`, ale przepuszcza graczy. | tak |
| 7 | `BlockPlayer` | `BlockPlayer` | Zatrzymuje graczy, ale przepuszcza obiekty z `Default`. | tak |
| 8 | `PlayerLocal` | `PlayerLocal` | Avatar lokalnego gracza i jego kolizje. | nie |
| 9 | `PlayerClone` | `PlayerClone` | Warstwa zarezerwowana przez grę. | nie |
| 10 | `PlayerNetwork` | `PlayerNetwork` | Avatary pozostałych graczy. | nie |
| 11 | `MirrorReflection` | `MirrorReflection` | Uwzględniona w ustawieniu luster **Reflect Players**. Renderuje ją także kamera gracza. | tak |
| 12 | `Camera Only` | `CameraOnly` | Widoczna w przenośnej kamerze, z pominięciem widoku gracza. | tak |
| 13 | `CVRReserved1` | `CVRReserved2` | Obszar efektów postprocessingu gry. | nie |
| 14 | `CVRReserved2` | `CVRReserved3` | Lustra świata. Osobna warstwa zapobiega ich wzajemnym odbiciom. | nie |
| 15 | `CVRReserved3` | `UIInternal` | Menu gry i inne wewnętrzne elementy interfejsu. | nie |
| Od 16 do 31 | Od `CVRContent1` do `CVRContent16` | Od `CVRContent1` do `CVRContent16` | Dostępne dla światów, z obsługą własnej macierzy kolizji. | nie |

Działanie `PassPlayer` i `BlockPlayer` wynika z ustawień fizyki gry, niezależnie od komponentów. Te ustawienia nie należą do kodu gry, więc opis opiera się na informacjach o wydaniach. Od wersji 2024r174 `PassPlayer` koliduje także z `Ignore Raycast`, a menu gry nie koliduje z obiema warstwami przejścia, dzięki czemu umieszczone na nich bariery nie zasłaniają dostępu do menu. Kamera trzecioosobowa przechodzi przez `PassPlayer` oraz warstwy 2, 4 i od 8 do 14.

## Avatary [#avatars]

Avatary nie mogą wybierać warstw. Przy filtrowaniu kopii avatara gra przenosi każdy jego obiekt GameObject na `PlayerLocal` (8) dla gracza lokalnego albo na `PlayerNetwork` (10) dla pozostałych graczy. Avatar zastępczy dla zablokowanej zawartości trafia na te same warstwy. Podgląd avatara w menu trafia na `Camera Only` (12), a kamera podglądu renderuje wyłącznie tę warstwę.

## Propy [#props]

Propy mogą korzystać tylko z warstw 0, 1, 2, 4, 5, 6, 7, 11 i 12 (maska `6391` w `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`). Przy filtrowaniu pakietu propa gra przenosi wszystkie obiekty z innych warstw na `Default`. Robi to raz na prefabie, więc zmiana obejmuje cały prop.

Bieżący build gry dopuszcza `MirrorReflection`, choć starsze informacje o wydaniach pomijały tę warstwę.

## Światy [#worlds]

Światy mogą korzystać z każdej warstwy poza czterema wewnętrznymi warstwami gry, czyli 9 (`PlayerClone`), 13, 14 i 15. Tylko dla nich `CVRLayers.IsInternalLayer` zwraca `true`. Podczas wczytywania świata gra przenosi na `Default` wszystkie obiekty z tych warstw, zarówno w scenie, jak i w później przywoływanych prefabach i prototypach drzew terenu. Lustra świata trafiają na warstwę 14 za sprawą samego komponentu lustra (zobacz [CVR Mirror](/cck/components/cvr-mirror)).

Ta sama reguła działa w skryptach Lua podczas gry. Ustawienie wewnętrznej warstwy przez `GameObject.layer` zgłasza `InternalLayerUsedException`. Lua może ustawić każdą inną warstwę, również w propach i avatarach, ponieważ gra sprawdza ich warstwy tylko podczas wczytywania zawartości.

## Macierz kolizji [#the-collision-matrix]

Gra zmienia wyłącznie kolizje, w których uczestniczy co najmniej jedna warstwa zawartości (od 16 do 31). Kolizje między samymi warstwami od 0 do 15 zawsze wynikają z ustawień fizyki gry i nie można ich zmienić.

Bez własnej macierzy z warstwami od 16 do 31 kolidują wszystkie warstwy oprócz `UI` (5) i `UIInternal` (15). Po włączeniu **Use Advanced Settings** i **Use Custom Collision Matrix** w [CVR World](/cck/components/cvr-world) gra stosuje dla tych par wartości `collisionMatrix`. CCK pobiera je z ustawień Physics projektu przez Capture Collision Matrix. Najpierw skonfiguruj macierz w Project Settings w Unity, a przed publikacją kliknij Capture Collision Matrix.

| Wiersz macierzy | Efekt w grze |
|------------|----------------|
| Dowolna warstwa względem warstw od 16 do 31 | Gra ustawia `Physics.IgnoreLayerCollision` według macierzy. |
| `PlayerLocal` (8) względem warstw od 16 do 31 | Określa również, czy kontroler lokalnego gracza i kamera trzecioosobowa kolidują z tą warstwą zawartości. |
| Pary warstw od 0 do 15 | Gra pomija te wpisy i zachowuje własne ustawienia. |

Gra stosuje macierz przy wczytywaniu świata i przywraca domyślną po wczytaniu świata bez ustawień zaawansowanych.

## Kamery i warstwa Camera Only [#cameras-and-the-camera-only-layer]

Jeśli świat ma kamerę referencyjną, gra pomija jej maskę widoczności. Kamera gracza renderuje każdą warstwę z wyjątkiem 12 (`Camera Only`), 13 i 15. Bez kamery referencyjnej gra stosuje maskę domyślną, również z pominięciem tych trzech warstw. Postprocessing kamery gracza zawsze uwzględnia obszar efektów gry na warstwie 13 i pomija obszary efektów na warstwie 12.

Przenośna kamera korzysta z maski kamery gracza, dodaje warstwę 12 i usuwa 15. Ma własne przełączniki dla `UI` (5), `PlayerLocal` (8), `PlayerClone` (9) i `PlayerNetwork` (10), a także uwzględnia obszary efektów postprocessingu na warstwie 12. Kamera poruszająca się po ścieżce również dodaje warstwę 12, a pomija 5 i 15.

Obiekty na `Camera Only` są widoczne w przenośnej kamerze i w trybie ścieżki. Na tej warstwie mogą się znaleźć ukryte obiekty pomocnicze, tła do zdjęć i obszary efektów stosowanych tylko przy fotografowaniu. Lustro odbija warstwę tylko wtedy, gdy zawiera ją jego maska odbicia. CCK ostrzega o takim ustawieniu.

## Powiązane strony [#related]

Strona [Filtrowanie zawartości](/cck/content-filtering) opisuje etapy wczytywania, w których gra przenosi obiekty między warstwami. Strona [CVR Mirror](/cck/components/cvr-mirror) opisuje warstwy związane z lustrami.

## Źródło [#source]

`ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup` i `ABI_RC.Systems.Camera.PortableCamera` w bibliotece `Assembly-CSharp.dll`.
