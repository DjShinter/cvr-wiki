---
title: "Filtrowanie zawartości"
description: "Wczytywanie avatarów, propów i światów ChilloutVR: ustawienia filtrów, limity rozmiaru, blokowanie, Lookalike, przetwarzanie na serwerze i filtry shaderów."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

Każdy avatar, prop i świat przechodzi przez filtr zawartości, zanim pojawi się na scenie. Gra usuwa niedozwolone komponenty oraz te, które oglądający wyłączył w ustawieniach, w razie potrzeby podmienia shadery i tworzy osobne kopie materiałów dla wczytywanych obiektów. Znajomość działania filtra pozwala ustalić, dlaczego coś działa w edytorze, a znika w grze, i dostosować zawartość tak, aby zachowała zamierzony wygląd u innych graczy.

## Etapy wczytywania zawartości [#what-happens-when-content-loads]

1. Uwzględnij przetwarzanie przesłanej zawartości na serwerach ChilloutVR. Jeśli jeszcze trwa, gra czeka na jego zakończenie (zobacz [Przetwarzanie na serwerze](#server-processing)).
2. Przed pobraniem avatara uwzględnij indywidualne ustawienia moderacji, tagi zawartości, ustawienie Show Avatars for oraz limity rozmiaru pliku i rozmiaru po dekompresji. Gra sprawdza na ich podstawie, czy w ogóle wyświetli avatar oglądającemu. Jeśli nie, pomija pobieranie i pokazuje model Lookalike gracza korzystającego z avatara lub postać zastępczą, a przyczynę podaje jako status na jego plakietce z nazwą (zobacz [Zablokowana zawartość, modele Lookalike i status na plakietce](#blocked-content-lookalikes-and-the-nameplate-status)). Gra zawsze pobiera własny avatar lokalnego gracza i pomija jego własne limity rozmiaru. Przy wczytywaniu nadal stosuje ustawienie zawartości dla dorosłych, a przy włączonej opcji Filter Own Avatar także filtry tagów (zobacz [Zawartość dla dorosłych i tagi zawartości](#mature-content-and-content-tags)). Jeśli zablokują avatar, lokalny gracz przyjmuje postać zastępczą w formie czerwonego hologramu.
3. Przy wczytywaniu pakietu uwzględnij oznaczenie zawartości jako nieobsługującej SPI. Gra odczytuje tę flagę, która nie zmienia już avatarów ani propów, a w przypadku świata decyduje jedynie o zastosowaniu ręcznego trybu wieloprzebiegowego w VR (zobacz [Shadery bez obsługi Single Pass Instanced](#shaders-without-single-pass-instanced-support)). Gra nie stosuje już [poprawek zgodności](#legacy-content-fixes) do starszych pakietów.
4. Uwzględnij filtrowanie wykonywane raz dla każdego pakietu. Gra usuwa wszystkie typy komponentów niedozwolone dla danego rodzaju zawartości (wykazy na stronie [Dozwolone komponenty](/cck/allowed-components)), wyłącza niedozwolone wywołania Unity Event, przywraca wszystkim obiektom GameObject tag `Untagged` i poprawia warstwy.
5. Uwzględnij przygotowanie każdej tworzonej kopii do wyświetlenia u oglądającego. Gra stosuje jego ustawienia filtrów, sprawdza limity liczby elementów w kopii, przenosi avatary na warstwy graczy i w razie potrzeby kopiuje materiały. Gdy wiele obiektów wczytuje się jednocześnie, gra rozkłada te operacje na kilka klatek, więc zawartość może pojawić się z niewielkim opóźnieniem.
6. Rozróżnij błąd przygotowania całej kopii od błędu pojedynczego komponentu. W pierwszym przypadku gra usuwa avatar, a oglądający widzą postać zastępczą w formie czerwonego hologramu i status Failed to load na plakietce z nazwą gracza. Jeśli zawiedzie tylko jeden komponent, gra go usuwa i kontynuuje przetwarzanie pozostałych.

W przypadku światów gra wykonuje etapy 4 i 5 razem podczas wczytywania sceny, a potem ponownie dla każdego prefabu, którego instancję utworzy. Ustawienia filtrów oglądającego nie dotyczą światów. Żadne z poniższych ustawień nie usuwa elementów świata.

## Ustawienia filtrów [#filter-settings]

Każdy gracz ustawia filtry w menu Settings na karcie Content Filters, osobno dla avatarów i propów. Niektóre ustawienia kolizji avatarów znajdują się na karcie Interactions. Każdy filtr ma trzy opcje.

| Opcja | Znaczenie |
|--------|---------|
| Hide (Disable w ustawieniach kolizji) | Usuwanie dla wszystkich. |
| Friends | Usuwanie z wyjątkiem zawartości znajomych (avatarów, z których korzystają znajomi, i propów, które przywołali). Własny avatar i własne propy są traktowane jak zawartość znajomych. |
| Show (Everyone w ustawieniach kolizji) | Brak usuwania. |

Tabela podaje elementy usuwane przez poszczególne ustawienia oraz wartości domyślne. Pusta komórka z wartością domyślną dla propów oznacza, że dane ustawienie ich nie dotyczy.

| Ustawienie w menu | Usuwane elementy | Domyślnie dla avatarów | Domyślnie dla propów |
|--------------|-----------|----------------|--------------|
| Loud Audio | Wszystkie komponenty `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) i filtry dźwięku, niezależnie od głośności | Show | Show |
| Audio Filters | Filtry dźwięku Unity (chorus, przesterowanie, echo, górnoprzepustowy, dolnoprzepustowy i pogłos) oraz `SteamAudioSource` | Friends | Friends |
| Long Range Audio | Brak usuwania. Komponenty `AudioSource` i [CVR Particle Sound](/cck/components/cvr-particle-sound) avatara lub propa otrzymują ograniczenie do krótkiego zasięgu (zobacz [Dźwięk](#audio)) | Show | Show |
| Particle Systems | `ParticleSystem`, jego renderer i pola sił | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light` oraz wyłączenie modułu Lights w systemach cząsteczek | Show | Show |
| Collider/Trigger (dla propów w sekcji Prop Animator Triggers Interaction) | Kolidery prostopadłościenne, kapsułowe, kuliste i siatkowe (na avatarach również kolidery kół) | Show | Show |
| Enable Colliders (karta Interactions dla avatarów, Prop Physics Intercollision dla propów) | Avatary: wszystkie kolidery oprócz koliderów w trybie Is Trigger na własnym avatarze. Propy: kolidery fizyczne. Kolidery w trybie Is Trigger i kolidery kół pozostają, ale przestają kolidować z lokalnym graczem. | Everyone | Everyone |
| Enable Selfcollision (przełącznik na karcie Interactions) | Kolidery fizyczne własnego avatara po wyłączeniu opcji | On | |
| Enable Particle Collision (karta Interactions dla avatarów, Prop Physics Intercollision dla propów) | Kolizje cząsteczek z warstwą lokalnego gracza | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone oraz tkanina na kościach i sprężyny kości Magica Cloth | Show | Show |
| Cloth Dynamics | Tkanina na siatce Magica Cloth | Show | Show |
| Dynamics Colliders | Kolidery Dynamic Bone i Magica Cloth | Show | Show |
| Enable Movement Parent (karta Interactions, wspólne ustawienie dla avatarów i propów) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Strefy wiatru Unity i Magica | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | Podmiana shaderów bez usuwania komponentów (zgodnie z opisem poniżej) | Show | Show |
| Scripts | Skrypty Lua nie uruchamiają się. W gałęzi z obsługą skryptów gra usuwa również skrypty WASM. | Friends | Friends |

Niektóre podpowiedzi w menu opisują działanie filtrów nieprecyzyjnie. Loud Audio usuwa wszystkie źródła dźwięku, niezależnie od głośności, a Long Range Audio ogranicza zasięg dźwięku bez usuwania źródeł.

W gałęzi z obsługą skryptów (public-scripting) filtr Scripts usuwa skrypty WASM z avatarów i propów. Oglądający, który je ukrywa, nie otrzymuje żadnej kopii skryptu. Przy domyślnych ustawieniach skrypty działają u gracza korzystającego z avatara lub przywołującego propa oraz u jego znajomych. Ustawienia filtrów nie dotyczą światów, więc skrypty światów działają u wszystkich.

Na liście graczy w Quick Menu ustawienie Avatar Visibility ma opcje Force Hide, Force Lookalike, Use Content Filter (domyślną) i Force Show, a Prop Visibility ma opcje Force Hide, Use Content Filter i Force Show. Gdy gracz wymusi wyświetlanie avatara w indywidualnych ustawieniach moderacji (opcja Force Show dla gracza lub konkretnego avatara), gra zachowuje kamery, światła, kości dynamiczne, dynamiczną siatkę, kolidery dynamiki i skrypty, nawet jeśli filtr nakazuje je usunąć. Filtry dźwięku, cząsteczek, koliderów i shaderów nadal obowiązują. W przypadku propa opcja Force Show nie chroni żadnego z tych elementów przed filtrowaniem.

Opcja Filter Own Avatar (domyślnie włączona) stosuje te filtry również do własnego avatara gracza, tak jak do avatara znajomego. Po jej wyłączeniu gra traktuje własny avatar tak, jakby gracz wybrał dla niego Force Show. Uwzględnij to podczas testów, ponieważ wygląd własnego avatara zależy od ustawień filtrów dla znajomych.

W domyślnej gałęzi `public` skrypty Lua i WASM nie znajdują się na liście dozwolonych, więc gra usuwa je ze wszystkich avatarów, propów i światów. Działają tylko w gałęzi z obsługą skryptów (public-scripting).

Każdy zachowany kolider avatara otrzymuje kinematyczny komponent `Rigidbody` bez grawitacji, jeśli jeszcze go nie ma. Z własnego avatara gra zawsze usuwa kolidery fizyczne znajdujące się pod kością bioder w hierarchii, aby nie mogły odpychać lokalnego gracza. Cząsteczki avatarów i propów nigdy nie kolidują z warstwą 2 (`Ignore Raycast`), a siła kolizji jest ograniczona do `1000000`.

Ustawienie Show Lookalikes for (Nobody, Friends lub Everyone, domyślnie Everyone, zapisywane jako `ContentFilterLookalikes`) nie usuwa żadnych elementów. Decyduje, u których graczy zamiast niewyświetlanego avatara oglądający zobaczy model Lookalike. W przypadku pozostałych graczy zobaczy postać zastępczą (zobacz [Lookalikes](/avatars/lookalikes)).

### Limity rozmiaru [#size-limits]

Każdy gracz ustawia też po dwa limity rozmiaru dla avatarów i propów: limit rozmiaru pobierania, domyślnie `200` MB (`ContentFilterMaxDownloadSize`, dla propów `ContentFilterPropsMaxDownloadSize`), oraz limit rozmiaru po dekompresji, domyślnie `500` MB (`ContentFilterMaxDecompressedSize` i `ContentFilterPropsMaxDecompressedSize`). Jeden MB oznacza tutaj 1 048 576 bajtów. Rozmiar pobierania to rozmiar pliku. Rozmiar po dekompresji jest wartością zwracaną dla przesłanej zawartości przez serwery ChilloutVR, którą opis wydania 2026.6.0 określa jako szacowane użycie pamięci. Gra najpierw sprawdza rozmiar pobierania. Limit `0` oznacza brak ograniczenia, a zawartość bez podanego rozmiaru po dekompresji zawsze przechodzi tę kontrolę. Wartość ustawiona wcześniej jako jedyny limit rozmiaru pozostaje limitem rozmiaru pobierania gracza.

Gra pomija oba limity dla własnego avatara gracza, avatara Build & Test, avatara lub propa z wymuszonym wyświetlaniem w indywidualnych ustawieniach moderacji oraz świata. Własne propy gracza podlegają jego limitom, gdy włączone jest ich filtrowanie (`PlayerLocalPropFiltering`, domyślnie włączone). Próba przywołania propa przekraczającego limit kończy się komunikatem Prop spawn refused, „Over your max download size” lub „Over your max decompressed size”. Jeśli mimo to prop pojawi się w grze i przekroczy limit, gra usuwa go z komunikatem Your prop was removed.

## Limity sprawdzane podczas filtrowania [#limits-applied-while-filtering]

Grę obowiązują limity liczby niektórych komponentów w każdej wczytanej kopii. Nadmiarowe komponenty są usuwane. Na avatar lub prop przypada do 100 źródeł dźwięku i 100 filtrów dźwięku, a na prop także jeden odtwarzacz wideo. Pozostałe wartości oraz eksperymentalne limity Advanced Safety, które gracz może włączyć, opisuje strona [Limity zawartości](/cck/content-limits).

## Dźwięk [#audio]

Przy przygotowywaniu każdej kopii gra kieruje każdy komponent `AudioSource` do grupy miksera dla avatarów, propów lub światów i nadaje mu początkowy priorytet: 64 dla światów, 128 dla avatarów i 192 dla propów. Gra ustawia priorytet raz podczas wczytywania i nie przywraca tej wartości później.

Źródła dźwięku avatarów i propów zawsze mają włączoną opcję Spatialize, niezależnie od wartości Spatial Blend, i korzystają z mechanizmu uprzestrzenniania dźwięku w grze. Mechanizm ogranicza zasięg do 40 m dla źródeł na avatarach, 80 m dla źródeł w propach i 15 m dla źródeł krótkiego zasięgu. Źródło otrzymuje krótki zasięg, gdy ustawienie Long Range Audio oglądającego ukrywa dźwięk dalekiego zasięgu dla danego avatara lub propa. Samo źródło pozostaje. Źródła w światach zachowują ustawioną przez twórcę wartość Spatialize. Dźwięki z komponentu [CVR Particle Sound](/cck/components/cvr-particle-sound) podlegają tym samym regułom, zależnie od rodzaju zawartości, do której należą.

## Zablokowana zawartość, modele Lookalike i status na plakietce z nazwą gracza [#blocked-content-lookalikes-and-the-nameplate-status]

Gdy gra nie może lub nie powinna wczytać avatara dla oglądającego, nie wyświetla już avatara zastępczego z wypisaną na nim przyczyną. Oglądający widzi model [Lookalike](/avatars/lookalikes) gracza lub postać zastępczą, czyli wbudowany w grę model zabarwiony kolorami tego gracza. Przyczyna pojawia się jako status na plakietce z nazwą gracza. Jeśli gracz korzysta z avatara typu Generic, humanoidalny model Lookalike lub postać zastępczą zastępuje wbudowany model zastępczy dla avatarów typu Generic.

Gra wyświetla model Lookalike tylko wtedy, gdy każda z przyczyn należy do następujących: niezgodna zawartość, avatar Build & Test lub podgląd modelu Lookalike, jeden z limitów rozmiaru, ustawienie Show Avatars for, tagi Flashing Effects, Screen Effects lub Jumpscare, przetwarzanie na serwerze albo Force Lookalike. Jeśli twórca oznaczył model Lookalike jako pozbawiony wszystkich tagów avatara, dopuszczają go również blokada zawartości dla dorosłych oraz tagi Explicit, Suggestive, Violence, Gore i Horror. Z wyjątkiem opcji Force Lookalike ustawienie Show Lookalikes for oglądającego musi obejmować gracza korzystającego z avatara. Oglądający, który wymusił ukrycie avatara, zawsze widzi postać zastępczą. Pojawia się ona również wtedy, gdy nie udało się wczytać kopii u oglądającego, lecz w formie czerwonego hologramu.

Dawnym tekstom na avatarze zastępczym odpowiadają poniższe statusy na plakietce z nazwą gracza.

| Dawny tekst na avatarze zastępczym | Status na plakietce |
|---------------------------------|------------------|
| Not Logged In | Not logged in, na własnej plakietce gracza w pomieszczeniu logowania |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, także w razie nieudanego przetwarzania na serwerze lub gdy klient gracza korzystającego z avatara nie zdołał go wczytać |
| Content Incompatible | Incompatible, również dla avatarów Build & Test, a obecnie także dla podglądów modeli Lookalike |
| Blocked by Max Size | Download size lub Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, również przy wymuszonym ukryciu |
| Avatar Blocked by Visibility | Visibility, wynik ustawienia Show Avatars for |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (tag names) | Nazwa tagu, po której pojawia się ` +`, gdy występują też inne przyczyny |

Nowe statusy informują o postępie wczytywania i indywidualnych ustawieniach moderacji: Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike i Shown. Strona [Lookalikes](/avatars/lookalikes#the-nameplate-status) podaje znaczenie każdego statusu.

Gdy gra nie może wczytać własnego avatara lokalnego gracza, gracz przyjmuje postać zastępczą w formie czerwonego hologramu. Modele Lookalike i postacie zastępcze nie przechodzą filtrowania ani przygotowania takiego jak avatary. Gra renderuje je na tych samych warstwach gracza: `PlayerLocal` (8) dla lokalnego gracza i `PlayerNetwork` (10) dla pozostałych.

Propy nie mają modelu zastępczego. Gra po prostu pomija przywołanie zablokowanego propa. W przypadku własnego propa na HUD pojawia się komunikat Your prop was removed z przyczyną („Prop Blocked by Self Moderation”, „Blocked by Download Size”, „Blocked by Decompressed Size” lub nazwy tagów). Własne propy omijają filtr widoczności, a prop przywołany przez system nigdy nie podlega blokadzie.

## Zawartość dla dorosłych i tagi zawartości [#mature-content-and-content-tags]

Tagi pochodzą z metadanych ustawianych podczas przesyłania zawartości: `Gore`, `Horror`, `Jumpscare`, `Explicit` (nagość), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` i `LongRangeAudio`. Aby ustalić przyczynę blokady, sprawdź je w kolejności stosowanej przez grę.

1. Sprawdź opcję Force Lookalike w indywidualnych ustawieniach moderacji dla gracza lub konkretnego avatara. Gra wyświetla model Lookalike avatara (lub postać zastępczą, jeśli nie ma modelu) przed wszystkimi pozostałymi kontrolami, ze statusem Lookalike. Jeśli avatar ma tag `Explicit` lub `Gore`, a oglądający nie ma włączonej zawartości dla dorosłych, gra blokuje go z tego powodu (status Mature). Własny avatar nigdy nie podlega wymuszeniu tej opcji.
2. Sprawdź, czy wymuszono ukrycie avatara lub propa. Gra blokuje taką zawartość. W przypadku avatara wyświetla status Self Moderation, a w przypadku propa komunikat Prop Blocked by Self Moderation.
3. Sprawdź tagi `Explicit` i `Gore`, które oznaczają zawartość dla dorosłych. Jeśli gracz nie ma włączonej tej opcji (konto musi mieć odblokowany dostęp, a opcja musi być włączona), gra blokuje zawartość ze statusem Mature (Prop Blocked for Mature Content dla propa). Wymuszenie wyświetlania w indywidualnych ustawieniach moderacji nie omija blokady.
4. Sprawdź, czy wymuszono wyświetlanie zawartości. Od tego etapu gra wyświetla ją niezależnie od dalszych kontroli.
5. Sprawdź tagi `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` i `Jumpscare`. Każdy z nich blokuje zawartość, jeśli odpowiednie ustawienie w Avatar Tag Blocking lub Prop Tag Blocking ukrywa ją w przypadku gracza korzystającego z avatara lub przywołującego propa. Ustawienia Explicit i Gore, Death, Cruelty mają domyślną wartość Hide, a pozostałe Show.
6. Sprawdź ustawienie Show Avatars for lub Show Props for (status Visibility). Gra pomija je dla własnego avatara i własnych propów lokalnego gracza.
7. W przypadku avatarów i propów, które przeszły dotychczasowe kontrole, sprawdź najpierw limit rozmiaru pobierania, a potem limit rozmiaru po dekompresji. Gra pomija oba limity dla zawartości z wymuszonym wyświetlaniem oraz własnego avatara.

Warunki z punktów 5 i 6 mogą wystąpić jednocześnie. Status wskazuje wówczas najpierw Visibility i dodaje ` +`. W przypadku avatarów gra nadal wyświetla model Lookalike przy następujących wynikach: Force Lookalike, Visibility, przekroczenie limitu rozmiaru oraz tagi Flashing Effects, Screen Effects i Jumpscare. Poza Force Lookalike wymaga to również, aby ustawienie Show Lookalikes for oglądającego obejmowało danego gracza. W przypadku zawartości dla dorosłych i pozostałych tagów gra pokazuje model Lookalike tylko wtedy, gdy twórca oznaczył go jako pozbawiony wszystkich tagów avatara. Wymuszenie ukrycia avatara zawsze powoduje wyświetlenie postaci zastępczej. Szczegóły opisuje strona [Lookalikes](/avatars/lookalikes#content-tags-and-filters).

Tagi `LoudAudio` i `LongRangeAudio` nigdy nie blokują całego avatara ani propa. Filtry dźwięku z powyższej tabeli działają na komponentach, niezależnie od tagów.

Opcja [Advanced Tagging](/cck/components/cvr-avatar) pozwala oznaczać pojedyncze obiekty GameObject avatara. Wpisy mają znaczenie tylko przy włączonej opcji Enable Advanced Tagging (`enableAdvancedTagging`). Gdy jest wyłączona, nawet uzupełniona lista nie ma wpływu na żadną z poniższych kontroli. Podczas przygotowywania kopii gra niszczy każdy element, którego tagi oglądający odfiltrowuje, i aktywuje jego `fallbackGameObject`. Usuwa również elementy oznaczone tagiem `Explicit` lub `Gore`, gdy oglądający ma wyłączoną zawartość dla dorosłych. Jeśli konto nie ma odblokowanego dostępu, gra usuwa je już przy wczytywaniu pakietu.

## Przetwarzanie na serwerze [#server-processing]

Serwery ChilloutVR przetwarzają przesłane avatary, propy i światy. Jeśli API informuje o trwającym przetwarzaniu, gra czeka na zakończenie zadania przed pobraniem pliku, bez limitu czasu. Według opisu wydania 2026.6.0 przetwarzanie dostosowuje zawartość do bieżącej wersji Unity i poprawia shadery bez obsługi SPI, aby renderowały się w VR. Gra wczytuje pakiet Build & Test z lokalnego dysku, więc nie podlega on przetwarzaniu.

| Zawartość | W trakcie przetwarzania | Błąd przetwarzania | Wstrzymane przetwarzanie |
|---------|-----------------------|-------------------|-------------------|
| Świat | Wskaźnik wczytywania wyświetla Server Processing World. | Powiadomienie na HUD World unavailable, „Processing it failed, job <id>”. Wskaźnik wyświetla Processing Failed. | Powiadomienie na HUD World unavailable, „Processing is paused for maintenance”. Wskaźnik wyświetla Processing Paused. |
| Własny avatar | Gracz przyjmuje postać zastępczą, a status na jego plakietce to Processing. | Komunikat na HUD Avatar unavailable, „Processing it failed, job <id>”, a gracz przyjmuje postać zastępczą w formie czerwonego hologramu. | Komunikat na HUD Avatar unavailable, „Processing is paused for maintenance”, a gracz przyjmuje postać zastępczą w formie czerwonego hologramu. |
| Avatar innego gracza | Status gracza to Processing, a oglądający widzi jego model Lookalike lub postać zastępczą. | Failed to load, postać zastępcza w formie czerwonego hologramu | Processing paused, postać zastępcza |
| Prop w instancji | Prop pozostaje w stanie wczytywania u wszystkich graczy i wczytuje się po zakończeniu przetwarzania. | Gracz, który przywołał propa, widzi Your prop was removed, „Processing it failed, job <id>”, a gra usuwa prop. | Prop nie wczytuje się. |
| Prop przywołany offline | Komunikat na HUD Prop is being processed, „It spawns once it's ready”. Prop pojawia się tylko wtedy, gdy gracz nadal przebywa w tym samym świecie. | Komunikat na HUD Cannot spawn prop, „Processing it failed, job <id>”. | Komunikat na HUD Cannot spawn prop, „Processing is paused for maintenance”. |

Przy odmowie przywołania propa może pojawić się też komunikat Prop spawn refused z tekstem „Prop is being processed”, „Processing it failed” lub „Processing is paused for maintenance”. Błąd przetwarzania świata trafia do logu jako `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, wstrzymanie przetwarzania świata jako `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes`, a błąd przetwarzania propa jako `Prop <prop id> (<instance id>) failed processing, job <id>`. Podaj identyfikator zadania przy zgłaszaniu problemu z przetwarzaniem przesłanej zawartości.

## Filtrowanie niestandardowych shaderów [#custom-shader-filtering]

Jeśli ustawienie Custom Shaders ukrywa shadery avatara lub propa, gra tworzy osobną instancję każdego materiału danej kopii i ponownie wyszukuje shader materiału według nazwy za pomocą `Shader.Find`. Jeśli znajdzie shader o tej nazwie, materiał go użyje. W przeciwnym razie korzysta z shadera Unity `Standard`. Gra obejmuje tym również materiały używane wyłącznie przez animacje podmiany materiałów, więc animacja nie może przywrócić pierwotnego shadera. W podglądzie avatara w menu gra stosuje tylko filtry cząsteczek i niestandardowych shaderów.

Shader `Standard` zachowuje właściwości materiału o zgodnych nazwach. Jeśli materiał przechowuje główną teksturę w `_MainTex`, a kolor w `_Color`, po podmianie zachowuje wygląd zbliżony do pierwotnego.

## Shadery bez obsługi Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR renderuje obraz VR w trybie stereo Single Pass Instanced (SPI). Shadery napisane dla starszego trybu stereo double wide mogą być widoczne tylko w jednym oku. API nadal może oznaczyć przesłaną zawartość jako nieobsługującą SPI, ale strony ze szczegółami już o tym nie ostrzegają, a gra w żadnym świecie nie podmienia już shaderów takich avatarów i propów. Według opisu wydania 2026.6.0 serwery ChilloutVR poprawiają teraz zawartość bez SPI, aby renderowała się w trybie SPI.

W świecie, który gra nadal traktuje jako nieobsługujący SPI, stosuje ręczny tryb wieloprzebiegowy w VR. Każde oko renderuje osobna kamera i włączone jest globalne słowo kluczowe shadera `CVR_NON_SPI_HACK`. W logu pojawia się wpis `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.` Przejście do VR w takim świecie nie wymaga już potwierdzenia. Zmiana nie wpływa na tryb desktopowy, więc testuj starszą zawartość w VR.

## Poprawki zgodności starszej zawartości [#legacy-content-fixes]

Obecny build gry nie naprawia już starszych pakietów podczas wczytywania. Gra pozostawia `MeshCollider` bez zmian, nawet gdy jego siatka nie jest dostępna do odczytu. Zawartość oznaczona jako nieobsługująca SPI zachowuje shadery. W światach z Unity 2019 gra nie przywraca trawie na terenie shadera falującej trawy z pakietu. Tekst TextMeshPro w zawartości zbudowanej przed Unity 6 nie otrzymuje już `keepGammaVertexColors`. Według opisu wydania 2026.6.0 dostosowanie przesłanej zawartości do aktualnej wersji Unity odbywa się teraz na serwerach ChilloutVR (zobacz [Przetwarzanie na serwerze](#server-processing)). W światach zbudowanych przed Unity 6 gra nadal ponownie wyszukuje shadery materiałów TextMeshPro według nazwy.

Unity musi odczytać siatkę, aby utworzyć z niej Mesh Collider z niestandardowymi ustawieniami Cooking Options lub niejednakową skalą w poszczególnych osiach. Włącz więc Read/Write dla takich siatek, ponieważ gra nie tworzy już kopii dostępnej do odczytu.

## Tworzenie kopii materiałów [#material-instancing]

Avatary i propy nie zawsze otrzymują osobną kopię każdego materiału. Przy włączonej opcji Minimal Instancing (Settings, Experimental, Content Filter, domyślnie włączona) wczytana kopia zawartości otrzymuje własną instancję tylko tych materiałów, które zawierają teksturę renderowania. Gra kopiuje wszystkie materiały, gdy zawartość ma skrypt Lua lub WASM, gdy filtr niestandardowych shaderów podmienia jej shadery albo gdy gracz wyłączy to ustawienie. Pozostałe materiały są współdzielonymi zasobami z pakietu, z których korzystają wszystkie wczytane kopie danego avatara lub propa.

Tekstury renderowania używane przez skopiowane materiały, cele kamer i wyjścia odtwarzaczy wideo również otrzymują osobne kopie, a za aktualizację niestandardowych tekstur renderowania w trybie Realtime odpowiada gra zamiast Unity. Gdy gra kopiuje choć jeden materiał, kopiuje również kontroler animacji, aby animacje podmiany materiałów wskazywały kopie. Światy nigdy nie otrzymują osobnych materiałów dla poszczególnych kopii.

W praktyce każdy zapis do współdzielonego materiału zmienia wszystkie kopie w instancji. Komponent [CVR Material Driver](/cck/components/cvr-material-driver) zapisuje do współdzielonego materiału. Aby zmienić wygląd pojedynczego avatara, animuj właściwości materiału bezpośrednio na rendererze. Unity stosuje je osobno dla każdego renderera, bez zmiany zasobu.

## Pozostałe stałe reguły filtrowania [#other-things-the-filter-always-does]

| Zawartość | Zmiana |
|----|--------|
| Cała zawartość | Każdy tag obiektu GameObject przyjmuje wartość `Untagged`. Gra wyłącza wywołania UnityEvent bez celu, wywołania typów lub metod niedozwolonych dla danego rodzaju zawartości i wywołania obiektów spoza zawartości. |
| Avatary i propy | Renderery otrzymują warstwę sortowania `0` i kolejność sortowania najwyżej `1`. Gra usuwa `Camera` bez tekstury docelowej i ogranicza głębokość kamery do zakresu od `1` do `99`. Włącza Spatialize dla wszystkich źródeł dźwięku (zobacz [Dźwięk](#audio)). |
| Światy | Gra wyłącza `Camera` bez tekstury docelowej i przenosi obiekty z zarezerwowanych warstw na `Default` (zobacz [Warstwy](/cck/layers)). |
| Propy | Gra przenosi obiekty z warstw niedozwolonych dla propów na `Default` (zobacz [Warstwy](/cck/layers)). |
| Avatary | Gra przenosi każdy obiekt na warstwę lokalnego lub innego gracza. |

## Przygotowanie zawartości do filtrowania [#making-your-content-survive-the-filter]

| Element | Zalecana konfiguracja |
|------------|---------|
| Dźwięk | Użyj mniej niż 100 źródeł i dostosuj dźwięki do limitów zasięgu mechanizmu uprzestrzenniania dźwięku (zobacz [Dźwięk](#audio)). Zmiana Spatial Blend nie wystarczy, aby dźwięk był słyszalny wszędzie. Unikaj zależności od filtrów dźwięku, ponieważ większość graczy dopuszcza je tylko u znajomych. |
| Kamery i projektory | Przypisz każdej kamerze docelową teksturę renderowania i sprawdź, czy zawartość nadal wygląda poprawnie po odfiltrowaniu kamer. |
| Niestandardowe shadery | Uzupełnij `_MainTex` i `_Color`, aby materiał zachował odpowiedni wygląd po przejściu na `Standard`, i używaj shaderów obsługujących SPI. |
| Starsza zawartość | Prześlij ją ponownie przy użyciu aktualnej wersji CCK. Gra nie poprawia już samodzielnie starszej zawartości podczas wczytywania. |
| Kolidery siatkowe | Włącz Read/Write dla siatek używanych przez Mesh Collider z niestandardowymi ustawieniami Cooking Options lub niejednakową skalą w poszczególnych osiach. |
| Oznaczone części avatara | Oznacz avatar zgodnie z jego treścią i dodaj wpisy Advanced Tagging z `fallbackGameObject`, aby odfiltrowane części miały zamienniki. |
| Kolidery, tkaniny i światła | Traktuj je jako opcjonalne. Oglądający może wyłączyć każdy z tych elementów. |
| Skrypty | Zapewnij działanie zawartości bez skryptów. Domyślnie skrypty Lua uruchamiają się, a skrypty WASM w gałęzi z obsługą skryptów pozostają dostępne tylko u gracza korzystającego z avatara lub przywołującego propa i u jego znajomych. Gałąź public usuwa wszystkie skrypty Lua i WASM. |
| Rozmiar pliku | Utrzymuj rozmiar avatarów i propów poniżej 200 MB do pobrania i 500 MB po dekompresji, czyli domyślnych limitów każdego gracza. Ogranicz go jeszcze bardziej ze względu na graczy, którzy zmniejszają te limity. |
| Wygląd gracza bez wyświetlanego avatara | Sprawdź model [Lookalike](/avatars/lookalikes) avatara, który inni gracze widzą po odfiltrowaniu, ukryciu lub przed wczytaniem avatara. |
| Tagi obiektów GameObject | Unikaj zależności od tagów obiektów. Gra przywraca wszystkim wartość `Untagged`. |
| UnityEvents | Wywołuj wyłącznie dozwolone cele w obrębie własnej zawartości. |
| Współdzielone materiały | Uwzględnij, że zmiana materiału będzie widoczna na każdej kopii, chyba że materiał ma osobną instancję (zobacz powyższy opis). |

## Kamery renderujące do tekstury [#cameras-that-render-to-a-texture]

Gdy kamera zacznie renderować do `targetTexture`, gra wiąże jej działanie z obiektem GameObject, do którego należy. Po dezaktywacji obiektu gra wyłącza kamerę, jeśli była włączona, a po ponownym aktywowaniu obiektu włącza ją, nawet jeśli w międzyczasie skrypt lub animacja wyłączyły kamerę. Jeśli komponent takiej kamery zostanie wyłączony, gdy jego obiekt GameObject jest nieaktywny, kamera włączy się ponownie po aktywowaniu obiektu.

## Powiązane strony [#related]

Strona [Dozwolone komponenty](/cck/allowed-components) podaje komponenty zachowywane dla poszczególnych typów zawartości oraz sposób sprawdzenia, które zostały usunięte. [Limity zawartości](/cck/content-limits) opisują ograniczenia dla danej zawartości, [Warstwy](/cck/layers) reguły warstw, a [Lookalikes](/avatars/lookalikes) to, co gracze widzą zamiast niewyświetlanego avatara. Poszczególne strony w dziale [Komponenty CCK](/cck/components/) wskazują kategorię filtra danego komponentu.
