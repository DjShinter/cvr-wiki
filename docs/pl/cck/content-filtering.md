---
title: "Filtrowanie zawartości"
description: "Filtrowanie przy wczytywaniu avatarów, propów i światów: ustawienia gracza, blokowanie i avatar zastępczy, podmiana shaderów, obsługa zawartości bez SPI, poprawki zgodności i kopie materiałów."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Każdy avatar, prop i świat przechodzi przez filtr zawartości przed pojawieniem się w scenie. Filtr usuwa niedozwolone komponenty i komponenty wyłączone przez oglądającego, a w razie potrzeby podmienia shadery i tworzy osobne kopie materiałów. Znajomość tych reguł pozwala ustalić, dlaczego element widoczny w edytorze znika w grze i jak zachować zamierzony wygląd zawartości u innych graczy.

## Etapy wczytywania [#the-load-pipeline]

1. Zacznij od kontroli przed pobraniem avatara. Gra sprawdza powody blokady dotyczące gracza korzystającego z avatara (indywidualne ustawienia moderacji, tagi zawartości i widoczność) oraz maksymalny rozmiar pobierania. Jeśli nikt w instancji nie wyświetliłby avatara, gra go nie pobiera i pokazuje graczowi avatar zastępczy.
2. Uwzględnij montowanie pakietu i kontrolę zgodności. Gra odczytuje wersję zgodności z API, a z nagłówka pakietu ustala, czy zawartość zbudowano w Unity 2019. Oba wyniki decydują o zastosowaniu poprawek zgodności opisanych poniżej.
3. Sprawdź **etap filtrowania źródła**, który gra wykonuje raz na prefabie z danego pakietu. Gra usuwa typy komponentów bez reguły dla tego rodzaju zawartości (zobacz [Dozwolone komponenty](/cck/allowed-components)), wyłącza niedozwolone wywołania UnityEvent, ustawia tagi obiektów GameObject na `Untagged`, poprawia warstwy i przygotowuje siatki koliderów w formie dostępnej do odczytu.
4. Sprawdź **etap filtrowania kopii**. Gra tworzy każdą kopię w stanie nieaktywnym, stosuje ustawienia oglądającego, sprawdza limity kopii, przenosi obiekty avatarów na warstwy graczy i w razie potrzeby kopiuje materiały. Wszystkie operacje wczytywania mają wspólny budżet 3 ms na klatkę.
5. Rozróżnij błąd etapu filtrowania kopii od błędu pojedynczego komponentu. Jeśli etap zgłosi wyjątek, gra wyświetla avatar zastępczy z napisem `Error`. Jeśli zawiedzie filtrowanie jednego komponentu, gra usuwa ten komponent i przetwarza pozostałe.

W świecie oba etapy przebiegają razem dla całej sceny i ponownie dla każdego prefabu utworzonego później. Gra nie stosuje do światów ustawień filtra oglądającego, więc żaden z poniższych przełączników nie usuwa elementów świata.

## Ustawienia filtra [#filter-settings]

Każdy gracz ustawia filtry osobno dla avatarów i propów. Każdy filtr przyjmuje jedną z trzech wartości całkowitych.

| Wartość | Znaczenie |
|-------|---------|
| `0` | Usuwanie dla wszystkich. |
| `1` | Usuwanie z wyjątkiem zawartości znajomych, czyli avatarów, z których korzystają znajomi, i propów, które przywołali. Własny avatar i własne propy są traktowane tak samo jak zawartość znajomych. |
| `2` | Bez usuwania. |

Tabela podaje elementy usuwane przez każdy filtr, flagę `Removable` ustawianą w regule komponentu i wartości domyślne. Klucze mają postać `ContentFilter<Name>` dla avatarów i `ContentFilterProps<Name>` dla propów, z wyjątkami oznaczonymi w tabeli.

| Filtr (`Name`) | Flaga `Removable` | Filtrowane elementy | Domyślnie dla avatarów | Domyślnie dla propów |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), także `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) i wszystkie filtry dźwięku | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Filtry dźwięku Unity (chorus, przesterowanie, echo, górnoprzepustowy, dolnoprzepustowy i pogłos) oraz `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Każdy `AudioSource` ze Spatial Blend poniżej `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, jego renderer i pola sił | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light` oraz wyłączenie modułu Lights w systemach cząsteczek | 2 | 2 |
| `Collider` | `Colliders` (64) | Kolidery prostopadłościenne, kapsułowe, kuliste i siatkowe, a na avatarach także kolidery kół | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | W avatarach wszystkie kolidery poza wyzwalaczami lokalnego avatara. W propach kolidery fizyczne. Wyzwalacze i kolidery kół propów pozostają, ale nie kolidują z lokalnym graczem. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Kolidery fizyczne lokalnego avatara | tylko lokalny avatar | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Kolizje cząsteczek z warstwą lokalnego gracza | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone oraz tkanina na kościach i sprężyny kości Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Tkanina na siatce Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Kolidery Dynamic Bone i Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (wspólny klucz) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | tylko propy | 1 |
| `WindZones` | `WindZone` (32768) | Strefy wiatru Unity i Magica | tylko propy | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | tylko propy | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | tylko propy | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Podmiana shaderów bez usuwania komponentów, zgodnie z opisem poniżej | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Wstrzymanie uruchamiania skryptów Lua | 1 | 1 |

Gdy gracz wybierze **Show** dla avatara w indywidualnych ustawieniach moderacji, gra zachowuje kamery, światła, kości dynamiczne, dynamiczne siatki, kolidery dynamiki i skrypty, nawet jeśli filtr nakazuje je usunąć. Filtry dźwięku, cząsteczek, koliderów i shaderów nadal obowiązują.

Skrypty mają znaczenie tylko w gałęziach z obsługą skryptów. W domyślnej gałęzi `public` komponenty Lua i WASM nie mają reguł na liście dozwolonych, więc gra usuwa je ze wszystkich avatarów, propów i światów.

Zachowany kolider avatara otrzymuje kinematyczny `Rigidbody` bez grawitacji, jeśli jeszcze nie ma takiego komponentu. Z lokalnego avatara gra zawsze usuwa kolidery fizyczne w hierarchii pod kością bioder, aby nie mogły odpychać gracza. Cząsteczki avatarów i propów nie kolidują z warstwą 2 (`Ignore Raycast`), a siła kolizji ma limit `1000000`.

## Limity sprawdzane podczas filtrowania [#limits-applied-while-filtering]

Gra zlicza niektóre komponenty osobno dla każdej wczytanej kopii i usuwa nadmiarowe. Na avatar lub prop przypada do 100 źródeł dźwięku i 100 filtrów dźwięku, a na prop także jeden odtwarzacz wideo. Pozostałe limity oraz eksperymentalne limity Advanced Safety opisuje strona [Limity zawartości](/cck/content-limits).

## Zablokowana zawartość i avatar zastępczy [#blocked-content-and-the-fallback-avatar]

Gdy gra nie może wczytać avatara lub blokuje jego wczytanie, wyświetla graczowi avatar zastępczy z tekstem podającym przyczynę. Powody określa typ wyliczeniowy flag `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Powód | Wartość | Tekst na avatarze zastępczym | Przyczyna |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Avatar gracza w pomieszczeniu logowania. |
| `AvatarRemoved` | 2 | Avatar Removed | Avatar nie jest już dostępny. |
| `LoadFailed` | 4 | Failed to load Avatar | Nie udało się utworzyć avatara z pakietu. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Nie udało się wczytać pakietu zasobów. |
| `AsyncError` | 16 | Async Error | Zadanie konfiguracji nie powiodło się po filtrowaniu. |
| `FilterError` | 32 | Error | Filtr zawartości zgłosił wyjątek. |
| `Incompatible` | 64 | Content Incompatible | API oznacza avatar jako niezgodny z powodu niewłaściwej platformy, nieobsługiwanej wersji lub braku prawidłowego klucza. |
| `MaxSize` | 128 | Blocked by Max Size | Plik przekracza `ContentFilterMaxDLSize` gracza (w MB, `0` oznacza brak limitu). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Oglądający zablokował gracza lub ten avatar. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Oglądający wymusił ukrycie avatara. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Avatar ma tag `Explicit` lub `Gore`, a oglądający nie włączył zawartości dla dorosłych. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | `ContentFilterVisibility` oglądającego ukrywa avatary osób spoza listy znajomych lub wszystkich graczy. |
| Od `Explicit` do `Jumpscare` | Od 8192 do 1048576 | Avatar Blocked by (nazwy tagów) | Avatar ma tag filtrowany przez oglądającego, zgodnie z opisem poniżej. |

Avatar zastępczy korzysta z tych samych warstw gracza co zwykły avatar i przechodzi ten sam etap filtrowania kopii. Propy nie mają modelu zastępczego. Gra pomija utworzenie zablokowanego propa i pokazuje powód na HUD, na przykład „Prop Blocked by Self Moderation”, „Blocked by Max Size” lub nazwy tagów. Limit rozmiaru propa korzysta z `ContentFilterPropsMaxDLSize`. Własne propy gracza omijają filtr widoczności, a prop utworzony przez system nie podlega blokadzie.

## Zawartość dla dorosłych i tagi zawartości [#mature-content-and-content-tags]

Tagi pochodzą z metadanych ustawianych podczas publikacji zawartości. Dostępne są `Gore`, `Horror`, `Jumpscare`, `Explicit` (nagość), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` i `LongRangeAudio`. Przy ustalaniu przyczyny blokady sprawdź reguły w kolejności używanej przez grę.

1. Sprawdź, czy wymuszono ukrycie avatara lub propa. Gra blokuje taką zawartość jako `Hidden`.
2. Sprawdź tagi `Explicit` i `Gore`, które oznaczają zawartość dla dorosłych. Gra blokuje ją jako `MatureContent`, jeśli konto gracza nie ma odblokowanej i włączonej tej opcji. Wymuszenie widoczności w indywidualnych ustawieniach moderacji nie omija tej blokady.
3. Sprawdź, czy wymuszono wyświetlanie. Od tego etapu gra pokazuje zawartość objętą tym wyjątkiem.
4. Sprawdź filtry `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` i `Jumpscare`. Każdy z nich blokuje zawartość, jeśli nakazuje ją usunąć dla gracza korzystającego z avatara lub przywołującego propa. Domyślna wartość `Explicit` i `Gore` to `0`, a pozostałych filtrów `2`.
5. Na końcu sprawdź filtr widoczności.

Tagi `LoudAudio` i `LongRangeAudio` nie blokują całego avatara ani propa. Filtry dźwięku z tabeli działają bezpośrednio na komponentach, niezależnie od tagów.

Ustawienie [Advanced Tagging](/cck/components/cvr-avatar) pozwala oznaczać pojedyncze obiekty GameObject avatara. Na etapie filtrowania kopii gra usuwa każdy element z tagami odrzucanymi przez oglądającego i włącza jego `fallbackGameObject`. Usuwa także wpisy z `Explicit` lub `Gore`, gdy oglądający wyłączył zawartość dla dorosłych. Jeśli konto jej nie odblokowało, robi to już na etapie filtrowania źródła.

## Filtrowanie niestandardowych shaderów [#custom-shader-filtering]

Gdy filtr `CustomShaders` obejmuje avatar lub prop, gra tworzy kopię każdego materiału w danej instancji i ponownie szuka shadera po nazwie za pomocą `Shader.Find`. Materiał korzysta ze znalezionego shadera, a gdy wyszukiwanie się nie powiedzie, używa `Standard` z Unity. Gra obejmuje tym procesem materiały używane tylko przez animacje zmieniające materiał, więc animacja nie przywróci pierwotnego shadera. W podglądzie avatara w menu gra stosuje tylko filtry cząsteczek i niestandardowych shaderów.

Shader `Standard` zachowuje właściwości o zgodnych nazwach, więc po podmianie w przybliżeniu zachowuje wygląd materiału, który przechowuje główną teksturę w `_MainTex`, a kolor w `_Color`.

## Shadery bez obsługi Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR renderuje obraz VR w trybie stereo Single Pass Instanced (SPI). Shadery napisane dla starszego trybu stereo double wide mogą być widoczne tylko w jednym oku. API przypisuje wersję zgodności każdemu avatarowi, propowi i światu, a zawartość oznaczoną `NotSpi` obejmuje poprawka `ShaderReplacement`. Dalszy przebieg zależy od świata i jest obsługiwany przez `ABI_RC.Core.LegacyMitigation.NonSpiHelper`.

| Bieżący świat | Tryb gry | Metoda | Działanie |
|---------------|-----------|----------|--------|
| Bez SPI | VR lub Desktop | Ręczny tryb wieloprzebiegowy | W VR każde oko renderuje osobna kamera i działa globalne słowo kluczowe shadera `CVR_NON_SPI_HACK`. Avatary i propy bez SPI zachowują shadery. Gra nie podmienia shaderów samego świata. |
| SPI | VR | Podmiana shaderów | Gra wyszukuje shadery avatarów i propów bez SPI według nazwy, tak samo jak przy filtrowaniu niestandardowych shaderów. |
| SPI | Desktop | Brak | Gra niczego nie zmienia. |

Przy przejściu między trybami Desktop i VR gra ponownie wybiera metodę i podmienia shadery, które nadal czekają na podmianę. API może oznaczyć pakiet bez SPI jako niewymagający poprawek zgodności, na przykład po przetworzeniu na serwerze. Gra traktuje go wtedy jak współczesną zawartość. W trybie Desktop te poprawki nie są potrzebne, więc testuj zawartość bez SPI w VR w aktualnym świecie.

## Poprawki zgodności starszej zawartości [#legacy-content-fixes]

Przy zamontowaniu pakietu gra przypisuje mu zestaw flag `ContentFixes`.

| Poprawka | Wartość | Zakres | Działanie |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Każdy pakiet | Jeśli siatka `MeshCollider` nie jest dostępna do odczytu, gra tworzy dostępną kopię, chyba że kolider używa domyślnych opcji przetwarzania siatki i jednakowej skali w każdej osi. |
| `ShaderReplacement` | 2 | Wersja zgodności `NotSpi` | Umożliwia opisaną wyżej podmianę shaderów. |
| `TerrainFoliage` | 4 | Pakiety zbudowane w Unity 2019 | W światach z terenem gra przywraca trawie shader pakietu `Hidden/TerrainEngine/Details/WavingDoublePass`, jeśli wczytała się z `Legacy Shaders/Diffuse`. |

W światach zbudowanych przed Unity 6 gra ponownie wyszukuje też shadery materiałów TextMeshPro według nazwy.

## Tworzenie kopii materiałów [#material-instancing]

Przy domyślnie włączonym eksperymentalnym ustawieniu `ExperimentalContentFilterMinimalInstancing` kopia avatara lub propa otrzymuje własny materiał wtedy, gdy materiał ma teksturę renderowania. Gra kopiuje wszystkie materiały, gdy zawartość ma skrypt Lua lub WASM, gdy podmienia shadery (przez filtr niestandardowych shaderów albo z powodu braku SPI) lub gdy gracz wyłączy to ustawienie. W pozostałych przypadkach wszystkie wczytane kopie avatara albo propa korzystają z tego samego materiału z pakietu.

Kopie otrzymują również tekstury renderowania używane przez skopiowane materiały, cele kamer i wyjścia odtwarzaczy wideo. Aktualizację Custom Render Texture w trybie Realtime przejmuje gra. Po skopiowaniu dowolnego materiału gra kopiuje także kontroler animacji, aby animacje podmieniające materiały wskazywały kopie. Światy nie otrzymują osobnych materiałów dla poszczególnych kopii.

Zapis do współdzielonego materiału zmienia wszystkie kopie w instancji. Ponieważ [CVR Material Driver](/cck/components/cvr-material-driver) zapisuje do współdzielonego materiału, animuj właściwości materiału na rendererze, jeśli zmiana ma dotyczyć tylko jednego avatara. Unity zastosuje ją do renderera bez zmiany zasobu.

## Pozostałe stałe reguły filtra [#other-things-the-filter-always-does]

| Zawartość | Zmiana |
|----|--------|
| Cała zawartość | Każdy tag obiektu GameObject przyjmuje wartość `Untagged`. Gra wyłącza wywołania UnityEvent bez celu, wywołania typu lub metody niedozwolonej dla danego rodzaju zawartości i wywołania obiektów spoza zawartości. |
| Avatary i propy | Renderery otrzymują warstwę sortowania `0` i kolejność najwyżej `1`. Gra usuwa `Camera` bez tekstury docelowej i ogranicza głębokość kamery do zakresu od `1` do `99`. Przetwarza przestrzennie źródła dźwięku ze Spatial Blend równym `1`. |
| Światy | Gra wyłącza `Camera` bez tekstury docelowej i przenosi obiekty z zarezerwowanych warstw na `Default` (zobacz [Warstwy](/cck/layers)). W scenie bez `CVRWorld` wyłącza wszystkie wywołania UnityEvent. |
| Propy | Gra przenosi obiekty z warstw niedozwolonych dla propów na `Default` (zobacz [Warstwy](/cck/layers)). |
| Avatary | Gra przenosi każdy obiekt na warstwę lokalnego albo zdalnego gracza. |

## Przygotowanie zawartości do filtrowania [#making-your-content-survive-the-filter]

| Element | Konfiguracja |
|------------|---------|
| Dźwięk | Ustaw Spatial Blend na `1`, chyba że dźwięk rzeczywiście ma być słyszalny wszędzie, i użyj mniej niż 100 źródeł. Unikaj uzależniania działania od filtrów dźwięku, ponieważ większość graczy dopuszcza je tylko u znajomych. |
| Kamery i projektory | Przypisz każdej kamerze docelową teksturę renderowania i sprawdź wygląd zawartości po odfiltrowaniu kamer. |
| Niestandardowe shadery | Uzupełnij `_MainTex` i `_Color`, aby materiał wyglądał poprawnie po przejściu na `Standard`, i użyj shaderów obsługujących SPI. |
| Starsza zawartość | Opublikuj ponownie przy użyciu aktualnej wersji CCK. Zawartość bez SPI lub zbudowana w Unity 2019 podlega opisanym wyżej poprawkom zgodności. |
| Oznaczone części | Oznacz avatar zgodnie z jego treścią i dodaj wpisy Advanced Tagging z `fallbackGameObject`, aby odfiltrowane części otrzymały zamienniki. |
| Kolidery, tkaniny i światła | Traktuj je jako opcjonalne. Oglądający może wyłączyć każdy z tych elementów. |
| Skrypty | Zapewnij podstawowe działanie zawartości bez skryptów, ponieważ ustawienie domyślne umożliwia ich działanie tylko dla znajomych, a stabilna gałąź je usuwa. |
| Rozmiar pliku | Ogranicz rozmiar pakietu, ponieważ gracze mogą ustawić maksymalny rozmiar pobierania. |
| Tagi GameObject | Unikaj zależności od tagów obiektów. Gra ustawia je wszystkie na `Untagged`. |
| UnityEvents | Wywołuj wyłącznie dozwolone cele w obrębie tej samej zawartości. |
| Współdzielone materiały | Uwzględnij, że zmiana materiału będzie widoczna na każdej kopii, chyba że materiał ma osobną instancję. |

## Kamery renderujące do tekstury [#cameras-that-render-to-a-texture]

Gdy dowolna kamera po raz pierwszy renderuje do `targetTexture`, gra dodaje `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` (w bibliotece `Assembly-CSharp.dll`) do obiektu GameObject kamery. Po dezaktywacji obiektu komponent ochronny wyłącza kamerę, jeśli była włączona, a po ponownej aktywacji obiektu ją włącza, nawet jeśli w międzyczasie wyłączył ją skrypt lub animacja. Jeśli komponent kamery zostanie wyłączony podczas nieaktywności obiektu GameObject, po ponownej aktywacji obiektu kamera znów się włączy.

## Powiązane strony [#related]

Strona [Dozwolone komponenty](/cck/allowed-components) podaje typy dopuszczane dla poszczególnych rodzajów zawartości, [Limity zawartości](/cck/content-limits) opisują limity, a [Warstwy](/cck/layers) przedstawiają reguły warstw. Strony [komponentów CCK](/cck/components/) wskazują kategorię filtra danego komponentu.

## Źródło [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` i `ABI_RC.Core.LegacyMitigation.NonSpiHelper` w bibliotece `Assembly-CSharp.dll`.
