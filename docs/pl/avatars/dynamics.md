---
title: "Dynamika: Dynamic Bones, Magica Cloth i wiatr"
description: "Obsługa ruchu wtórnego avatarów i propów w bieżącym buildzie gry: Dynamic Bones, Magica Cloth 1 i 2, wzajemne kolizje, strefy wiatru, synchronizacja grawitacji, reset po teleportacji i filtry zawartości usuwające te elementy."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Ruch wtórny obejmuje samoczynne kołysanie, podskakiwanie lub falowanie elementów takich jak włosy, ogony, uszy, spódnice i inne tkaniny. ChilloutVR obsługuje go za pomocą trzech systemów: Dynamic Bones, Magica Cloth 1 i Magica Cloth 2. Po wczytaniu avatara lub propa gra może zmieniać ustawienia symulacji zależne od widoczności, uwzględnia kontakt z dłońmi innych graczy, stosuje wiatr i grawitację oraz usuwa elementy dynamiki zgodnie z filtrami zawartości oglądającego.

## Obsługiwane systemy [#supported-systems]

Żaden z trzech systemów nie jest częścią CCK. Zaimportuj pakiet z Unity Asset Store do projektu i korzystaj z jego komponentów w zwykły sposób. CCK nie udostępnia dla nich dodatkowych modułów. Gra zawiera własną kopię każdego systemu i za jej pomocą uruchamia zapisane w projekcie komponenty.

| System | Dozwolony w | Uwagi |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarach, propach i światach | Gra korzysta z własnej implementacji, dlatego niektóre szczegóły różnią się od wersji z Asset Store. Na przykład komponenty z kilkoma kośćmi głównymi stosują krzywe rozkładu do każdej z nich. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarach, propach i światach | Działają wszystkie trzy typy symulacji: tkanina na siatce, tkanina na kościach i sprężyny kości. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` i kolidery tego systemu) | avatarach, propach i światach | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` i komponenty wiatru Magica Cloth 1 są dozwolone tylko w światach. |
| Unity `Cloth` | tylko w światach | Gra usuwa go z avatarów i propów. |

Magica Cloth 2 to płatny zasób kupowany osobno. Gra odwołuje się do niego za pomocą standardowej nazwy zestawu `MagicaClothV2`, więc zaimportuj pakiet w otrzymanej postaci i nie zmieniaj nazwy jego definicji zestawu. Przed aktualizacją pakietu w projekcie sprawdź w informacjach o wydaniu, którą wersję Magica Cloth 2 zawiera gra.

## Ustawienia wstrzymywania symulacji wymuszane przez grę [#culling-settings-the-game-enforces]

Przy wczytywaniu avatara lub propa gra nadpisuje ustawienia wstrzymywania symulacji zależne od widoczności dla kamery w komponentach Magica. Ustawienia obowiązujące w grze mogą więc różnić się od tych w panelu Inspector.

| Komponent | Lokalny avatar | Pozostałe kopie (avatary innych graczy i wszystkie propy) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, tkanina na siatce | Camera Culling `Off` | Camera Culling `Keep` (wstrzymanie po ukryciu), metoda `ManualRenderer`, z własnymi rendererami źródłowymi tkaniny jako rendererami do ustalania widoczności |
| Magica Cloth 2, tkanina na kościach i sprężyny kości | Camera Culling `Off` | Ustawienie z projektu |
| Magica Cloth 1, wszystkie rodzaje tkanin | Gra nadpisuje tryb wstrzymywania symulacji | Gra nadpisuje tryb dla tkaniny na siatce. Pozostałe rodzaje tkanin zachowują ustawienia z projektu. |

Symulacja tkanin lokalnego avatara trwa bez przerwy, również gdy gracz patrzy w inną stronę lub korzysta z lustra. Przy domyślnym trybie `AnimatorLinkage` tkanina na kościach w Magica Cloth 2 korzysta z ustawień komponentu `Animator` avatara. Gra ustawia tryb Always Animate na każdym komponencie `Animator` avatara, także w kopiach u innych graczy. Magica odpowiada na to ustawieniem `Off`, więc tkanina na kościach avatara innego gracza nadal podlega symulacji, nawet gdy żaden z jej rendererów nie jest widoczny. Ukrywanie według odległości, pola widzenia i rangi nadal dezaktywuje cały avatar wraz z tkaniną (zob. [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

Na avatarach gra wyłącza również własny mechanizm obsługi teleportacji systemu Magica (ustawia `teleportMode` w Magica Cloth 2 na brak obsługi i wyłącza `ResetAfterTeleport` w Magica Cloth 1), ponieważ sama resetuje tkaniny. Zobacz sekcję [Teleportacja](#teleports).

## Wzajemne kolizje [#intercollision]

Wzajemne kolizje umożliwiają koliderom jednego gracza oddziaływanie na Dynamic Bones i Magica Cloth 2 drugiego. Zależą w całości od ustawień każdego oglądającego w Settings > Interactions > Dynamic Bone Interaction, więc nie można ich wymusić ani wyłączyć za pomocą avatara. Magica Cloth 1 nie uczestniczy w tym mechanizmie.

| Ustawienie (klucz) | Wartości | Domyślnie | Działanie |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | włączone, wyłączone | włączone | Główny przełącznik. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Określa, na czyją dynamikę mogą oddziaływać kolidery lokalnego gracza. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Określa, czyje kolidery mogą oddziaływać na dynamikę lokalnego gracza. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Kolizje między dwiema innymi stronami. Przy Friends obie muszą należeć do znajomych lokalnego gracza. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Określa udostępniane kolidery na podstawie nadrzędnej kości humanoidalnej. |

O położeniu kolidera decyduje jego najbliższa nadrzędna kość humanoidalna. Gra szuka jej w górę hierarchii, do 20 poziomów. Hands udostępnia kolidery w hierarchii kości lewej lub prawej dłoni, HandAndFingers obejmuje dodatkowo kości palców, a Everything obejmuje wszystkie kolidery, w tym te niezależne od kości humanoidalnych.

Gra uznaje za własny lub należący do znajomego wyłącznie avatar gracza. W przypadku propa uwzględnia status znajomości z graczem, który go przywołał. Prop przywołany przez lokalnego gracza nie należy do żadnej z tych dwóch kategorii. Przy domyślnym ustawieniu Friends dłonie gracza nie oddziałują więc na tkaniny przywołanych przez niego propów. Wymaga to ustawienia Everyone.

### Domyślne kolidery dłoni [#default-hand-colliders]

Aby zapewnić działanie dłoni na każdym avatarze, gra dodaje kolider Dynamic Bone i kolider kapsułowy Magica Cloth 2 na kościach obu dłoni humanoidalnego avatara, jeśli nie znajduje pod daną kością kolidera odpowiedniego typu. Rozmiar wyznacza na podstawie zmierzonej długości kości dłoni. Gdy w hierarchii dłoni istnieje już kolider danego typu, gra wykorzystuje i oznacza go jako kolider dłoni, bez dodawania kolejnego. Umieszczenie własnych koliderów dłoni pozwala kontrolować zasięg, w którym oddziałują one na dynamikę innych graczy.

### Kolidery uwzględniane we wzajemnych kolizjach [#which-colliders-are-shared]

Nie wszystkie kolidery uczestniczą we wzajemnych kolizjach. W Dynamic Bones gra pomija kolider, gdy jego `Bound` ma wartość `Inside`, gdy jest koliderem płaszczyzny lub gdy jego rozmiar przekracza `0.5`. Rozmiar stanowi iloczyn największej składowej skali w układzie współrzędnych świata i największej wartości spośród promienia, drugiego promienia i wysokości. W Magica Cloth 2 kolidery płaszczyzny nigdy nie są udostępniane.

Aby ograniczyć działanie kolidera Dynamic Bone do własnych kości, umieść `NIC` w nawiasach kwadratowych w nazwie jego obiektu GameObject, na przykład `HandCollider [NIC]`. Podczas uruchamiania kolidera gra sprawdza zgodność nazwy ze wzorcem `\[.*NIC.*\]` (z uwzględnieniem wielkości liter) i wyłącza dla niego wzajemne kolizje. Taki kolider nadal oddziałuje na własne kości avatara, ale już nie na kości innych. Kolidery Magica Cloth 2 nie obsługują takiego oznaczenia w nazwie.

### Globalne kolizje Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Od wersji 2026.4.0 wzajemne kolizje Magica Cloth 2 korzystają ze wspólnej puli koliderów, dzięki czemu nie trzeba dodawać każdego dozwolonego kolidera do każdej tkaniny. Poszczególne tkaniny otrzymują tylko kolidery z avatarów i propów, których punkt odniesienia znajduje się w odległości do 3 m od punktu odniesienia danej tkaniny. Gra odświeża pulę mniej więcej raz na sekundę, co zapobiega przycięciom w zatłoczonych instancjach z włączonym Global Interaction. Wzajemne kolizje Dynamic Bones nie mają takiego ograniczenia odległości.

## Wiatr [#wind]

Umieść w propie lub świecie jedno źródło wiatru, na przykład Unity `WindZone` lub `MagicaWindZone` z Magica Cloth 2 (komponenty wiatru Magica Cloth 1 działają tylko w światach). Jedno źródło oddziałuje na wszystkie systemy: wiatr Unity (drzewa na terenie i wszystkie inne elementy korzystające z Wind Zone Unity), Magica Cloth 1, Magica Cloth 2 i Dynamic Bones. Przy wczytywaniu zawartości gra dodaje na tym samym obiekcie odpowiedniki wiatru dla pozostałych systemów zgodnie z ustawieniami z poniższej tabeli, więc wystarczy jeden komponent. Źródło wiatru Magica sprawia też, że wiatr Unity obraca się wraz z obiektem.

Źródła wiatru są dozwolone tylko w propach i światach. Wind Zone Unity i `MagicaWindZone` nie są dozwolone na avatarach, więc avatar nie może sam wytwarzać wiatru poruszającego jego włosami. Dawne ustawienie wiatru Dynamic Bone zostało usunięte. Wiatr zawsze wpływa na Dynamic Bones, a oglądający może usunąć strefy wiatru z propów za pomocą filtra zawartości Wind Zones.

| Umieszczony komponent | Tryb docelowy | Ustawienia kopiowane z komponentu | Ustawienia pomijane |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | Globalny kierunkowy | Main, Turbulence, Pulse Magnitude, Pulse Frequency. Kierunek odpowiada kierunkowi do przodu obiektu. | |
| Unity `WindZone`, Spherical | Kulisty radialny | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. Strefa zawsze otrzymuje promień `10`, a gra ustawia także Radius strefy Unity na `10`. |
| `MagicaWindZone` | Ten sam tryb: globalny, kulisty, prostopadłościenny lub kulisty radialny | Main, turbulencja, kąty kierunku, tłumienie, flaga addytywności oraz promień lub rozmiar prostopadłościanu | Amplituda i częstotliwość pulsowania |
| Wiatr kierunkowy Magica Cloth 1 | Globalny kierunkowy | Main, turbulencja, częstotliwość, kierunek | Amplituda pulsowania |
| Wiatr obszarowy Magica Cloth 1 | Prostopadłościenny kierunkowy lub kulisty kierunkowy | Main, turbulencja, częstotliwość, kierunek, promień i rozmiar obszaru | Tłumienie |

Ustawienia, których gra nie kopiuje, zachowują wartości domyślne: siła `5` (zakres od `0` do `30`), turbulencja `1`, promień `10`, rozmiar prostopadłościanu `10` na każdej osi, kąty kierunku `0`, amplituda pulsowania `0.5`, częstotliwość pulsowania `0.5`, krzywa tłumienia płynnie opadająca od `1` w środku do `0` na krawędzi oraz wyłączona addytywność. Dynamic Bones wyznacza rozmiar strefy kulistej, mnożąc jej promień przez skalę X obiektu, a strefy prostopadłościennej w lokalnym układzie współrzędnych obiektu. Skalowanie obiektu zmienia więc obszar działania wiatru.

| Tryb | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| Globalny kierunkowy | Directional | Global | Wiatr kierunkowy |
| Kulisty kierunkowy | Directional | Sphere | Wiatr obszarowy o podanym promieniu |
| Prostopadłościenny kierunkowy | Directional | Box | Wiatr obszarowy o podanym rozmiarze prostopadłościanu |
| Kulisty radialny | Spherical | Sphere radial | Wiatr obszarowy o podanym promieniu |

### Łączenie stref wiatru w Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones sumuje wpływ wiatru zgodnie z zasadami Magica Cloth 2. W każdej klatce gra próbkuje wiatr w jednym punkcie dla całego zestawu Dynamic Bones (w środku kości danego avatara lub propa), zamiast osobno dla każdej kości. Przy obliczaniu siły obowiązuje następująca kolejność.

1. Uwzględnij każdą strefę wywierającą zauważalną siłę w tym punkcie. Przyjmij, że strefa globalna ma nieskończoną objętość.
2. Jako siłę bazową przyjmij siłę ze strefy nieaddytywnej o najmniejszej objętości. Dzięki temu mała strefa podmuchu zastępuje wiatr obejmujący cały świat.
3. Dodaj siły maksymalnie trzech stref addytywnych w kolejności ich włączenia. Pomiń pozostałe strefy addytywne.

## Grawitacja [#gravity]

Strefy grawitacji i zmiana grawitacji świata wpływają również na dynamikę. Kierunek grawitacji podlega synchronizacji. Klient lokalnego gracza umieszcza kierunek działającej na niego grawitacji w danych ruchu, a klienci pozostałych graczy stosują ten kierunek w Dynamic Bones, Magica Cloth 1 i Magica Cloth 2 na swoich kopiach jego avatara. Dzięki temu wszyscy widzą włosy opadające w tę samą stronę. Same strefy opisuje strona [Gravity Zone](/cck/components/gravity-zone).

## Teleportacja [#teleports]

Przy teleportacji bez interpolacji (np. podczas odradzania) klient lokalny i wszyscy odbiorcy resetują Dynamic Bones, Magica Cloth 1 i Magica Cloth 2 na avatarze gracza, zachowując ich bieżącą pozę. Dzięki temu włosy i tkaniny od razu znajdują się w nowym miejscu, bez rozciągania przez całą mapę czy drgań. Dlatego gra wyłącza własny mechanizm wykrywania teleportacji systemu Magica na avatarach.

## Wyłączanie Dynamic Bones [#disabling-dynamic-bones]

Gdy komponent `DynamicBone` uczestniczący już w symulacji zostaje wyłączony, na przykład przez animację przełączającą aktywność komponentu lub jego obiektu GameObject, gra przywraca kościom lokalną pozycję i obrót z momentu konfiguracji komponentu. Kość główna zachowuje pozycję, a gra przywraca jej obrót tylko wtedy, gdy nie rozgałęzia się na kilka kości podrzędnych. Przed buildem 27541677 (2026-12-20) kości pozostawały w ostatniej pozie uzyskanej podczas symulacji.

## Filtry zawartości [#content-filters]

Filtry oglądającego mogą usunąć elementy dynamiki z avatara lub propa przed jego wyświetleniem. Każdą pozycję w sekcji Removables w Settings > Content Filters można ustawić na Hide, Friends lub Show. Ustawienia domyślne opisuje strona [Filtrowanie zawartości](/cck/content-filtering). Poniższa tabela wskazuje elementy usuwane z systemów dynamiki przez poszczególne filtry.

| Filtr | Usuwane elementy |
|--------|---------|
| Bone Dynamics | `DynamicBone`, tkanina na kościach i sprężyny kości Magica Cloth 2, `MagicaBoneCloth` i `MagicaBoneSpring` z Magica Cloth 1 |
| Cloth Dynamics | Tkanina na siatce Magica Cloth 2, `MagicaMeshCloth` z Magica Cloth 1 |
| Bone Dynamics i Cloth Dynamics razem | `MagicaMeshSpring`, `MagicaRenderDeformer` i `MagicaVirtualDeformer` z Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` i wszystkie kolidery Magica Cloth 1 i 2 |
| Wind Zones (tylko propy) | Unity `WindZone` i `MagicaWindZone` wraz z odpowiednikami wiatru dodanymi przez grę |

Przed wersją 2026.4.0 filtr Cloth Dynamics usuwał tkaninę na siatce Magica Cloth 2 tylko przy jednoczesnym filtrowaniu Bone Dynamics. Teraz każdy z filtrów samodzielnie usuwa przypisany do niego typ tkaniny.

Zbuduj avatar tak, aby po usunięciu dynamiki nadal wyglądał poprawnie. Spódnica, która przypomina spódnicę tylko podczas symulacji tkaniny, u wszystkich graczy z odpowiednim filtrem będzie wyglądać nieprawidłowo. Aby to sprawdzić, ustaw Bone Dynamics i Cloth Dynamics na Hide z włączonym Filter Own Avatar (opcja ta stosuje filtry również do lokalnego avatara i domyślnie jest włączona), wczytaj avatar ponownie i obejrzyj go w lustrze.

## Powiązane strony [#related]

Strona [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling) opisuje działanie dynamiki na ukrywanych avatarach innych graczy. [CVR Avatar](/cck/components/cvr-avatar) to główny komponent avatara, a strona [CVR Pointer](/cck/components/cvr-pointer) wyjaśnia, dlaczego wskaźników nie należy umieszczać w hierarchii pod Magica Cloth.
