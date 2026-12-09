---
title: "Dynamika: Dynamic Bones, Magica Cloth i wiatr"
description: "Ruch wtórny avatarów i propów w bieżącym buildzie gry: Dynamic Bones, Magica Cloth 1 i 2, wzajemne kolizje, wiatr CVRWindZone, synchronizacja grawitacji, reset po teleportacji i filtrowanie zawartości."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Ruch wtórny obejmuje między innymi kołysanie włosów, ogonów i uszu oraz falowanie spódnic i innych tkanin. ChilloutVR obsługuje go za pomocą Dynamic Bones, Magica Cloth 1 i Magica Cloth 2. Po wczytaniu avatara lub propa gra może zmienić ustawienia wstrzymywania symulacji, uwzględnić kontakt z dłońmi innych graczy, przyłożyć wiatr i grawitację lub usunąć komponenty zgodnie z filtrem oglądającego.

## Obsługiwane systemy [#supported-systems]

Żaden z tych systemów nie wchodzi w skład CCK. Zaimportuj odpowiedni pakiet z Unity Asset Store i użyj jego komponentów w projekcie. CCK nie wymaga dodatkowego modułu, ponieważ gra ma własną kopię każdego systemu i za jej pomocą uruchamia zserializowane komponenty.

| System | Dozwolony w | Uwagi |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | avatarach, propach i światach | Gra używa własnej implementacji opartej na zadaniach (`Zettai.DbJobsAvatarManager`). Komponenty z kilkoma kośćmi głównymi stosują krzywe rozkładu do każdej z nich. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | avatarach, propach i światach | Działa bez modułu CCK. Obsługuje tkaninę na siatce, tkaninę na kościach i sprężyny kości. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` i kolidery tego systemu) | avatarach, propach i światach | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` i komponenty wiatru Magica Cloth 1 są dozwolone tylko w światach. |
| Unity `Cloth` | tylko w światach | Gra usuwa go z avatarów i propów. |

Magica Cloth 2 to osobno kupowany pakiet. Gra odwołuje się do niego po standardowej nazwie zestawu `MagicaClothV2`, więc zaimportuj pakiet bez zmiany nazwy definicji zestawu. Bieżący build gry nie zapisuje wersji Magica Cloth 2, z którą go wydano. Przed aktualizacją pakietu w projekcie sprawdź informacje o wydaniu gry.

## Ustawienia wstrzymywania symulacji [#culling-settings-the-game-enforces]

Podczas wczytywania avatara lub propa gra zmienia ustawienia zależne od widoczności dla kamery w komponentach Magica. W rezultacie ustawienia używane w grze mogą różnić się od ustawień w panelu Inspector.

| Komponent | Lokalny avatar | Pozostałe kopie (avatary innych graczy i wszystkie propy) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, tkanina na siatce | Tryb `Off` | Tryb `Keep` (wstrzymanie poza widokiem), metoda `ManualRenderer`, z rendererami źródłowymi tkaniny używanymi do oceny widoczności |
| Magica Cloth 2, tkanina na kościach i sprężyny kości | Tryb `Off` | Ustawienie z projektu |
| Magica Cloth 1, wszystkie rodzaje tkanin | Gra nadpisuje tryb ustalania widoczności | Gra nadpisuje tryb dla tkaniny na siatce. Pozostałe zachowują ustawienia z projektu. |

Symulacja tkanin na lokalnym avatarze trwa także wtedy, gdy gracz patrzy w inną stronę lub korzysta z lustra. Jeśli tkanina na kościach w Magica Cloth 2 ma domyślny tryb `AnimatorLinkage`, korzysta z ustawień komponentu `Animator`. Gra ustawia na zdalnych avatarach tryb Cull Update Transforms, któremu odpowiada `Reset`. Dlatego tkanina na kościach zdalnego avatara resetuje się, gdy żaden z jej rendererów nie jest widoczny.

Na avatarach gra wyłącza też obsługę teleportacji w komponentach Magica. Ustawia `teleportMode` w Magica Cloth 2 na brak obsługi, a w Magica Cloth 1 wyłącza `ResetAfterTeleport`, ponieważ sama resetuje tkaniny. Zobacz [Teleportacja](#teleports).

## Wzajemne kolizje [#intercollision]

Wzajemne kolizje pozwalają koliderom jednego gracza oddziaływać na Dynamic Bones i Magica Cloth 2 innego gracza. Obsługuje je `CVRDynamicsManager` zgodnie z ustawieniami oglądającego. Avatar nie może ich wymusić ani wyłączyć. Magica Cloth 1 nie uczestniczy w tych kolizjach.

| Klucz ustawienia | Wartości | Wartość po migracji ustawień | Działanie |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | włączone, wyłączone | włączone | Główny przełącznik. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Określa, na czyją symulację mogą oddziaływać kolidery lokalnego gracza. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Określa, czyje kolidery mogą oddziaływać na symulację lokalnego gracza. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Kolizje między dwiema pozostałymi stronami. Przy `Friends` obie muszą należeć do znajomych lokalnego gracza. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Udostępniane kolidery według nadrzędnej kości humanoidalnej. |

Grę interesuje najbliższa kość humanoidalna w hierarchii nad koliderem, najwyżej 20 poziomów w górę. `Hands` udostępnia kolidery pod kośćmi dłoni, `HandAndFingers` obejmuje dodatkowo kości palców, a `Everything` obejmuje wszystkie kolidery, również bez nadrzędnej kości humanoidalnej.

Gra traktuje avatar jako własny lub należący do znajomego na podstawie jego właściciela. W przypadku propa sprawdza, czy przywołał go znajomy, a prop przywołany przez lokalnego gracza nie zalicza się ani do własnych, ani do należących do znajomych. Przy domyślnym `Friends` dłonie gracza nie oddziałują więc na tkaniny jego własnych propów. Wymaga to `Everyone`.

### Domyślne kolidery dłoni [#default-hand-colliders]

Jeśli pod kością dłoni humanoidalnego avatara nie ma odpowiedniego kolidera, gra dodaje kolider Dynamic Bone lub kapsułę Magica Cloth 2, zależnie od tego, którego typu brakuje. Stosuje tę zasadę dla obu dłoni, a rozmiar wyznacza z długości ich kości. Jeśli odpowiedni kolider już istnieje w hierarchii dłoni, gra oznacza go jako kolider dłoni i nie dodaje następnego. Dodaj własne kolidery dłoni, aby określić ich zasięg oddziaływania na symulację innych graczy.

### Kolidery uwzględniane we wzajemnych kolizjach [#which-colliders-are-shared]

W Dynamic Bones gra pomija kolider z `Bound` ustawionym na `Inside`, każdy kolider płaszczyzny i każdy kolider o rozmiarze większym od `0.5`. Rozmiar to iloczyn największej składowej skali w świecie oraz największej wartości spośród promienia, drugiego promienia i wysokości. W Magica Cloth 2 gra nie udostępnia koliderów płaszczyzny.

Aby ograniczyć działanie kolidera Dynamic Bone do własnych kości, umieść `NIC` między nawiasami kwadratowymi w nazwie jego obiektu GameObject, na przykład `HandCollider [NIC]`. Przy uruchamianiu kolidera gra dopasowuje wzorzec `\[.*NIC.*\]` z uwzględnieniem wielkości liter i wyłącza dla niego wzajemne kolizje. Kolidery Magica Cloth 2 nie obsługują takiego oznaczenia.

### Globalne kolizje Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Od wersji 2026.4.0 wzajemne kolizje Magica Cloth 2 korzystają ze wspólnej puli koliderów. Każda tkanina otrzymuje tylko kolidery z avatarów i propów, których punkt odniesienia leży w promieniu 3 m od jej punktu odniesienia. Gra odświeża pulę mniej więcej raz na sekundę, dzięki czemu globalne kolizje nie powodują przycięć w zatłoczonych instancjach. Wzajemne kolizje Dynamic Bones nie mają takiego ograniczenia odległości.

## Wiatr [#wind]

Wiatr w grze obsługuje komponent `ABI.CCK.Components.CVRWindZone` w bibliotece `Assembly-CSharp.dll`. Komponent nie należy do CCK. Przy wczytywaniu świata lub propa gra dodaje `CVRWindZone` obok każdego znalezionego `WindZone` Unity, `MagicaWindZone` z Magica Cloth 2 i komponentu wiatru Magica Cloth 1. Kopiuje do niego ustawienia i tworzy na tym samym obiekcie brakujące odpowiedniki. Jedna strefa steruje więc jednocześnie wiatrem Unity, z którego korzystają na przykład drzewa terenu, oraz wiatrem Magica Cloth 1, Magica Cloth 2 i Dynamic Bones.

Źródła wiatru są dozwolone tylko w propach i światach. Gra usuwa z avatarów zarówno Wind Zone Unity, jak i `MagicaWindZone` oraz `CVRWindZone`, więc avatar nie może sam wytwarzać wiatru poruszającego jego włosami. Dawne ustawienie wiatru Dynamic Bone usunięto. Wiatr zawsze oddziałuje na Dynamic Bones, a gracz może usunąć strefy wiatru z propów odpowiednim filtrem zawartości.

| Pole `CVRWindZone` | Wartość domyślna | Zakres | Uwagi |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Tryby opisano poniżej. |
| `windMain` | `5` | od `0` do `30` | Siła. |
| `windTurbulence` | `1` | od `0` do `1` | |
| `radius` | `10` | | Tryby kuliste. |
| `boxSize` | `(10, 10, 10)` | | Tryb prostopadłościanu. |
| `directionAngleX`, `directionAngleY` | `0` | od `-180` do `180` | Kierunek w trybach kierunkowych względem obiektu. |
| `windPulseMagnitude` | `0.5` | od `0` do `1` | Przekazywane do wiatru Unity. |
| `windPulseFrequency` | `0.5` | od `0` do `10` | Przekazywane do wiatru Unity i Magica Cloth 1. |
| `attenuation` | łagodne przejście od `1` do `0` | | Osłabienie od środka do krawędzi strefy. |
| `isAddition` | `false` | | Strefa addytywna, opisana poniżej. |

| Tryb | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` z `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` z `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` z `radius` |

Przy konwersji istniejących komponentów Wind Zone Unity w trybie Directional staje się `GlobalDirectional`, a w trybie Spherical staje się `SphereRadial`. Gra zachowuje siłę, turbulencję i obie wartości pulsowania. Dla `MagicaWindZone` zachowuje tryb, siłę, turbulencję, kierunek, tłumienie, rozmiar i flagę addytywności. Wiatr kierunkowy Magica Cloth 1 staje się `GlobalDirectional`, a wiatr obszarowy przyjmuje `BoxDirectional` lub `SphereDirectional`. Pola bez odpowiednika w źródle zachowują wartości domyślne z tabeli.

### Łączenie stref wiatru w Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones sumuje wpływ wiatru tak samo jak Magica Cloth 2. W każdej klatce gra próbkuje jeden punkt dla całego zestawu Dynamic Bones, czyli środek kości avatara lub propa. Przy analizie sił w tym punkcie zastosuj następującą kolejność.

1. Uwzględnij każdą strefę, która w tym punkcie wywiera zauważalną siłę. Traktuj strefę globalną jako nieskończenie dużą.
2. Jako siłę bazową przyjmij siłę z najmniejszej objętościowo strefy nieaddytywnej. Dzięki temu mała strefa podmuchu zastępuje wiatr obejmujący cały świat.
3. Dodaj siły najwyżej trzech stref addytywnych w kolejności ich włączania. Pomiń pozostałe strefy addytywne.

## Grawitacja [#gravity]

Strefy grawitacji i zmiany grawitacji świata wpływają również na dynamikę avatara. Klient gracza umieszcza kierunek działającej na niego grawitacji w pakiecie ruchu. Pozostali klienci stosują ten sam kierunek w Dynamic Bones, Magica Cloth 1 i Magica Cloth 2 na swojej kopii avatara. Dzięki temu każdy widzi włosy opadające w tę samą stronę, bez próbkowania grawitacji osobno dla każdego avatara w instancji. Same strefy opisuje strona [Gravity Zone](/cck/components/gravity-zone).

## Teleportacja [#teleports]

Przy teleportacji bez interpolacji, na przykład przy odrodzeniu, klient zwiększa licznik ciągłości przekazywany w pakiecie ruchu. Klient lokalny i pozostali klienci resetują wtedy Dynamic Bones, Magica Cloth 1 i Magica Cloth 2 na avatarze, zachowując ich bieżącą pozę. Dzięki temu włosy i tkaniny przeskakują na nową pozycję bez rozciągania się po mapie i drgania. Dlatego gra wyłącza wykrywanie teleportacji w samych komponentach Magica na avatarach.

## Filtry zawartości [#content-filters]

Filtr oglądającego może usunąć komponenty dynamiki z avatara lub propa przed jego wyświetleniem. Filtry i ich wartości domyślne opisuje strona [Filtrowanie zawartości](/cck/content-filtering). Tabela wskazuje elementy dynamiki usuwane przez każdy filtr.

| Flaga `Removable` | Usuwane elementy |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, tkanina na kościach i sprężyny kości Magica Cloth 2, `MagicaBoneCloth` i `MagicaBoneSpring` z Magica Cloth 1 |
| `DynamicMesh` | Tkanina na siatce Magica Cloth 2 oraz `MagicaMeshCloth` z Magica Cloth 1 |
| `DynamicBones` i `DynamicMesh` razem | `MagicaMeshSpring`, `MagicaRenderDeformer` i `MagicaVirtualDeformer` z Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` i wszystkie kolidery Magica Cloth 1 i 2 |
| `WindZone` | `WindZone` Unity, `MagicaWindZone` i `CVRWindZone` na propach |

Przed wersją 2026.4.0 filtr Dynamic Mesh usuwał tkaninę na siatce Magica Cloth 2 tylko przy jednoczesnym filtrowaniu Dynamic Bones. Teraz każdy filtr niezależnie usuwa przypisany mu typ tkaniny.

Zbuduj avatar tak, aby wyglądał poprawnie po usunięciu dynamiki. Jeśli spódnica zachowuje właściwy kształt wyłącznie podczas symulacji, u osób z włączonym filtrem będzie wyglądać nieprawidłowo.

## Powiązane strony [#related]

Strona [Skalowanie i ukrywanie avatarów](/avatars/scaling-and-culling) opisuje działanie dynamiki na ukrywanych zdalnych avatarach. [CVR Avatar](/cck/components/cvr-avatar) to główny komponent avatara, a strona [CVR Pointer](/cck/components/cvr-pointer) wyjaśnia, dlaczego wskaźników nie należy umieszczać pod komponentem Magica Cloth.
