---
title: "Zdarzenia"
description: "Funkcje obsługi zdarzeń Unity i gry wywoływane w skryptach Lua w ChilloutVR, kolejność ich wykonywania, limity czasu i skutki zgłoszenia błędu."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "daa88b16b4de"
---

Aby obsłużyć zdarzenie, zdefiniuj funkcję globalną o jego nazwie. Gra wywoła ją automatycznie. Zdarzenia dzielą się na dwie grupy. Zdarzenia Unity, takie jak `Start`, `Update` oraz zdarzenia kolizji i koliderów w trybie Is Trigger, pochodzą z samego komponentu `CVR Lua ClientBehaviour`. Zdarzenia gry dotyczą graczy, avatarów, propów, połączenia z instancją oraz przełączania trybu VR.

```lua
function Start()
    print("Started on " .. name)
end

function OnPlayerJoined(player)
    print(player.Username .. " joined")
end
```

## Wyszukiwanie funkcji obsługi zdarzeń [#how-the-game-finds-your-functions]

Gra sprawdza funkcje globalne skryptu tylko raz, zaraz po wykonaniu kodu najwyższego poziomu skryptu. Wywołuje tylko funkcje obsługi zdarzeń, które już wtedy istnieją, więc definiuj je na najwyższym poziomie pliku. Funkcji obsługi zdarzenia, która jeszcze nie istnieje w chwili zakończenia wykonywania kodu najwyższego poziomu, na przykład zdefiniowanej wewnątrz `Start`, gra nigdy nie wywoła. Funkcje obsługi zdarzeń muszą być globalne. Gra nigdy nie wywoła `local function Update()`.

Większość zdarzeń jest obsługiwana tylko wtedy, gdy komponent jest aktywny i włączony. W przypadku `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` i `OnApplicationQuit` obowiązują standardowe zasady Unity. Jeśli obiekt GameObject jest początkowo nieaktywny, skrypt na nim w ogóle się nie wykonuje, łącznie z kodem najwyższego poziomu, aż do pierwszej aktywacji obiektu.

Wiele zdarzeń Unity przekazuje obiekty Unity, takie jak `Collider` w `OnTriggerEnter` lub `Collision` w `OnCollisionEnter`. Wczytaj moduł udostępniający te typy, zwykle za pomocą `UnityEngine = require("UnityEngine")` na początku skryptu, aby gra mogła przekazać obiekty do funkcji.

Zdarzenia gry zaczynają docierać do skryptu po uruchomieniu funkcji `Start` komponentu. Gracze obecni już wtedy w instancji nie powodują wywołania `OnPlayerJoined`. Aby uwzględnić wszystkich, odczytaj `PlayerAPI.RemotePlayers` w funkcji `Start`.

Inny skrypt nie może wywoływać funkcji obsługi zdarzeń przez `CallGlobalFunction`. Próba takiego wywołania zatrzymuje skrypt odbierający z błędem, zgodnie z opisem na stronie [Komponent skryptu Lua](./lua-behaviour#methods).

Komponent CVR Interactable w świecie lub propie również może wywoływać funkcje skryptu. Dodaj akcję Lua Function Call, przeciągnij obiekt GameObject z komponentem `CVR Lua ClientBehaviour` do pola Lua Behaviour i wpisz nazwę funkcji w polu Global Function Name. Gra wywołuje tę funkcję globalną bez argumentów, z takim samym limitem jednej sekundy jak w przypadku zdarzeń. Jeśli skrypt nie definiuje funkcji o podanej nazwie, nic się nie dzieje. Podanie nazwy zdefiniowanej w skrypcie funkcji obsługi zdarzenia zatrzymuje skrypt z błędem `... is a Game Event function, and can't be manually called!`. Strona [CVR Interactable](/cck/components/cvr-interactable) zawiera wykaz wyzwalaczy, które mogą uruchomić tę akcję.

## Kolejność uruchamiania [#startup-order]

1. Kod najwyższego poziomu skryptu wykonuje się tuż przed pierwszym zdarzeniem odebranym przez skrypt (zwykle `Awake`, gdy obiekt staje się aktywny). Umieść tutaj wywołania `require`, stałe i definicje funkcji.
2. Kolejno wykonują się `Awake`, `OnEnable` i `Start`.
3. Dopóki komponent jest włączony, `Update`, `LateUpdate` i `FixedUpdate` wykonują się w każdej klatce lub kroku symulacji fizyki, a pozostałe zdarzenia są przekazywane w chwili ich wystąpienia.
4. `OnDisable` i `OnDestroy` wykonują się po wyłączeniu obiektu lub zwolnieniu zawartości z pamięci.

## Limity czasu [#time-limits]

| Kod | Limit |
| --- | --- |
| Kod najwyższego poziomu skryptu | 5 sekund |
| Każde wywołanie funkcji obsługi zdarzenia, np. pojedyncze wywołanie `Update` | 1 sekunda |
| Każde wywołanie `CallGlobalFunction` | 1 sekunda |

Po przekroczeniu limitu gra przerywa wykonywanie kodu z błędem `Method <name> took too long to execute.` (`RunScript` w przypadku kodu najwyższego poziomu). Obowiązują wtedy zasady opisane w następnej sekcji. W zwykłych skryptach zapas czasu jest duży. Limit osiąga się tylko przy nieskończonej pętli lub bardzo dużym zadaniu wykonywanym w jednej klatce. Rozłóż duże zadania na kilka klatek.

## Problemy podczas wykonywania skryptu [#when-something-goes-wrong]

Błąd Lua wewnątrz funkcji obsługi zdarzenia trwale zatrzymuje skrypt. Dotyczy to odmowy wykonania wywołania, próby wywołania wartości `nil`, wywołania `error(...)`, niespełnionego warunku `assert` i przekroczenia limitu czasu. Gra zapisuje w logu `Script Runtime Exception (Deferred): ` wraz z komunikatem i numerem wiersza, wyłącza komponent i przestaje wywoływać jakiekolwiek funkcje skryptu. Skrypty nie mogą przechwytywać błędów, ponieważ `pcall` i `xpcall` są niedostępne. Skrypt pozostaje zatrzymany do ponownego wczytania zawartości. Przywołaj ponownie propa, wczytaj ponownie avatar lub dołącz jeszcze raz do świata.

Błąd w kodzie najwyższego poziomu trafia do logu jako `Script Runtime Exception: ...` lub, jeśli kodu nie można zinterpretować z powodu błędu składni, jako `Syntax Error: ...`. Po błędzie składni żadna część skryptu się nie wykonuje. Po błędzie wykonania kod najwyższego poziomu zatrzymuje się w wierszu z błędem. Funkcje zdefiniowane powyżej tego wiersza nadal obsługują zdarzenia, a elementy poniżej niego nie istnieją.

Gracze nie widzą komunikatu, gdy skrypt przestaje działać. Błąd pojawia się w pliku `Player.log` w wierszu zaczynającym się od `[Lua]` oraz w konsoli Lua w głównym menu gry. Gdy skrypt wydaje się nie działać, sprawdź jedno z tych miejsc.

## Zdarzenia gry [#game]

### Zdarzenia graczy [#player-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` (argument: [Player](player-api#player)) | Wywoływana, gdy inny gracz dołącza do instancji. |
| `OnPlayerLeft(remotePlayer)` (argument: [Player](player-api#player)) | Wywoływana, gdy inny gracz opuszcza instancję. |

### Zdarzenia avatarów [#avatar-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` (argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wywoływana po wczytaniu avatara lokalnego gracza. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` (argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wywoływana po usunięciu avatara lokalnego gracza. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` (argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wywoływana po wczytaniu avatara innego gracza. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` (argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Wywoływana po usunięciu avatara innego gracza. |

Te cztery zdarzenia występują tylko w przypadku właściwych avatarów. Model [Lookalike](/avatars/lookalikes) ani postać zastępcza, która reprezentuje gracza podczas wczytywania avatara lub gdy klient go zablokował albo nie zdołał wczytać, nie wyzwala tych zdarzeń. Jeżeli avatar nigdy nie zostanie wczytany na danym kliencie, nie wystąpi tam zdarzenie informujące o jego wczytaniu. Przed wersją 2026.6.0 zdarzenia te wyzwalał również model zastępczy wyświetlany po zablokowaniu avatara lub nieudanej próbie wczytania. Avatar innego gracza ukryty ze względu na odległość lub limit wyświetlanych avatarów nadal liczy się jako wczytany, dopóki nie pozostanie ukryty przez 60 sekund (domyślnie). Wtedy gra zwalnia go z pamięci i wywołuje `OnRemotePlayerAvatarClear`. Gdy avatar zostanie ponownie wyświetlony i wczytany, gra ponownie wywoła `OnRemotePlayerAvatarLoaded`.

Avatar innego gracza, który czeka na pierwszą pozę i ustawienia avatara od gracza korzystającego z niego, pozostaje nieaktywny do zakończenia oczekiwania. Dopiero wtedy gra wywołuje `OnRemotePlayerAvatarLoaded`. Pełny zestaw synchronizowanych parametrów otrzymany w trakcie oczekiwania jest sprawdzany pod kątem zgodności z układem danych avatara przed wywołaniem funkcji obsługi zdarzenia. Gra stosuje parametry tylko wtedy, gdy układ jest zgodny, więc samo zdarzenie nie potwierdza, że zostały zsynchronizowane.

### Zdarzenia instancji [#instances-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnInstanceConnected()` | Wywoływana przy nawiązaniu połączenia z instancją online. |
| `OnInstanceDisconnected()` | Wywoływana przy rozłączeniu z instancją online. |
| `OnInstanceConnectionLost()` | Wywoływana po utracie połączenia z instancją online. |
| `OnInstanceConnectionRecovered()` | Wywoływana po odzyskaniu połączenia z instancją. |

### Zdarzenia propów [#spawnable-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` (argumenty: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wywoływana przy przywołaniu propa. |
| `OnSpawnableDestroyed(spawnable, spawner)` (argumenty: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Wywoływana przy usunięciu propa. |

### Zdarzenia zmiany trybu VR [#vr-mode-switch-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Wywoływana w klatce przed rozpoczęciem przełączania między trybem desktopowym a VR. Przełączenie może się jeszcze nie powieść. |
| `OnPostVRModeSwitch(switchingToXR : bool)` | Wywoływana w klatce po pomyślnym przełączeniu. |
| `OnFailedVRModeSwitch(switchingToXR : bool)` | Wywoływana w klatce po nieudanym przełączeniu. |

## Zdarzenia Unity [#unity]

Są to komunikaty `MonoBehaviour` z Unity, przekazywane do skryptu pod tymi samymi nazwami.

### Zdarzenia ogólne [#general-events]

| Zdarzenie | Opis |
| --- | --- |
| `Awake()` | Wywoływana raz przy wczytaniu instancji skryptu. |
| `Start()` | Wywoływana raz przed pierwszym `Update`. |
| `Update()` | Wywoływana w każdej klatce. |
| `FixedUpdate()` | Wywoływana w każdym kroku symulacji fizyki. |
| `LateUpdate()` | Wywoływana w każdej klatce po wszystkich wywołaniach `Update`. |
| `OnEnable()` | Wywoływana, gdy komponent staje się włączony i aktywny. |
| `OnDisable()` | Wywoływana przy wyłączeniu komponentu. |
| `OnDestroy()` | Wywoływana przy niszczeniu komponentu, np. podczas zwalniania zawartości z pamięci. |

:::note
ChilloutVR ustala częstotliwość symulacji fizyki na podstawie częstotliwości odświeżania gogli w VR lub docelowej liczby klatek na sekundę w trybie desktopowym, w zakresie od 30 Hz do 144 Hz. Zmniejsza ją, gdy wydłuża się czas trwania klatki. Funkcja `FixedUpdate` wykonuje się więc z różną częstotliwością u poszczególnych graczy. Zamiast zakładać stały krok, pomnóż wartość przez `UnityEngine.Time.fixedDeltaTime`.
:::

### Zdarzenia o specjalnej kolejności wykonywania [#special-execution-order-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnPostFixedUpdate()` | Działa jak `FixedUpdate()`, ale wykonuje się po wszystkich pozostałych wywołaniach `FixedUpdate()` w klatce. |
| `OnPostUpdate()` | Działa jak `Update()`, ale wykonuje się po wszystkich pozostałych wywołaniach `Update()` w klatce. |
| `OnPostLateUpdate()` | Działa jak `LateUpdate()`, ale wykonuje się po wszystkich pozostałych wywołaniach `LateUpdate()` w klatce. |

### Zdarzenia kolizji [#collision-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnCollisionEnter(collision)` | Kolider lub obiekt z komponentem Rigidbody zaczyna stykać się z innym takim obiektem. |
| `OnCollisionStay(collision)` | Wywoływana w każdym kroku symulacji fizyki, dopóki obiekty się stykają. |
| `OnCollisionExit(collision)` | Obiekty przestają się stykać. |
| `OnCollisionEnter2D(collision)` | Wersja 2D funkcji `OnCollisionEnter`. |
| `OnCollisionStay2D(collision)` | Wersja 2D funkcji `OnCollisionStay`. |
| `OnCollisionExit2D(collision)` | Wersja 2D funkcji `OnCollisionExit`. |
| `OnControllerColliderHit(hit)` | Niedostępna w Lua w obecnym buildzie gry. Gra nie może przekazać danych zderzenia do Lua, więc zdefiniowanie tej funkcji zatrzymuje skrypt, gdy komponent `CharacterController` na tym obiekcie po raz pierwszy zderzy się z koliderem. |

### Zdarzenia koliderów w trybie Is Trigger [#trigger-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnTriggerEnter(other)` | Kolider wchodzi w obszar tego kolidera w trybie Is Trigger. |
| `OnTriggerStay(other)` | Wywoływana w każdym kroku symulacji fizyki dla każdego kolidera znajdującego się w obszarze wyzwalacza. |
| `OnTriggerExit(other)` | Kolider opuszcza obszar wyzwalacza. |
| `OnTriggerEnter2D(collision)` | Wersja 2D funkcji `OnTriggerEnter`. |
| `OnTriggerStay2D(collision)` | Wersja 2D funkcji `OnTriggerStay`. |
| `OnTriggerExit2D(collision)` | Wersja 2D funkcji `OnTriggerExit`. |

### Zdarzenia myszy [#mouse-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnMouseDown()` | Naciśnięcie przycisku myszy, gdy kursor wskazuje kolider. |
| `OnMouseDrag()` | Przytrzymanie przycisku myszy po naciśnięciu go nad koliderem. |
| `OnMouseEnter()` | Kursor myszy wchodzi w obszar kolidera. |
| `OnMouseExit()` | Kursor myszy opuszcza obszar kolidera. |
| `OnMouseOver()` | Wywoływana w każdej klatce, gdy kursor wskazuje kolider. |
| `OnMouseUp()` | Zwolnienie przycisku myszy. |
| `OnMouseUpAsButton()` | Zwolnienie przycisku myszy nad tym samym koliderem, nad którym został naciśnięty. |

### Zdarzenia aplikacji [#application-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnApplicationQuit()` | Wywoływana przed zamknięciem gry. |
| `OnApplicationPause(pause)` | Gra wstrzymuje lub wznawia działanie. |
| `OnApplicationFocus(focus)` | Okno gry uaktywnia się lub traci aktywność. |

### Zdarzenia komponentu Animator [#animator-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnAnimatorMove()` | Wywoływana przy ruchu komponentu `Animator`. |
| `OnAnimatorIK(layerIndex)` | Wywoływana, gdy komponent `Animator` przygotowuje obliczenia IK. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Wejście w stan komponentu Animator, do którego przypisano zachowanie CCK `StateMachineCallbackSender` wskazujące ten skrypt. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Wyjście z tego stanu. |

`StateMachineCallbackSender` wyszukuje skrypt odbierający zdarzenie na podstawie ścieżki względnej względem komponentu Animator. Na avatarach innych graczy i propach przywołanych przez innych graczy przekazuje zdarzenie tylko wtedy, gdy opcja `localOnly` jest wyłączona.

### Zdarzenia systemu cząstek [#particle-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnParticleCollision(other)` | Cząstka uderza w kolider. |
| `OnParticleSystemStopped()` | Wszystkie cząstki w systemie zakończyły swój czas życia i nie powstaną już nowe. |
| `OnParticleTrigger()` | Cząstki spełniają warunki modułu wyzwalania. |
| `OnParticleUpdateJobScheduled()` | Zaplanowano zadanie aktualizacji systemu cząstek. |

### Zdarzenia transformacji [#transform-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnTransformParentChanged()` | Zmienia się bezpośredni lub pośredni obiekt nadrzędny transformacji. |
| `OnTransformChildrenChanged()` | Zmienia się lista obiektów podrzędnych. |
| `OnBeforeTransformParentChanged()` | Wywoływana przed zmianą obiektu nadrzędnego. |

### Zdarzenia renderowania [#rendering-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnBecameVisible()` | Renderer staje się widoczny dla co najmniej jednej kamery. |
| `OnBecameInvisible()` | Renderer przestaje być widoczny dla wszystkich kamer. |
| `OnWillRenderObject()` | Wywoływana dla każdej kamery renderującej obiekt. |
| `OnRenderObject()` | Wywoływana po wyrenderowaniu sceny przez kamerę. |
| `OnPreCull()` | Wywoływana przed odrzuceniem niewidocznych obiektów sceny przez kamerę. |
| `OnPreRender()` | Wywoływana przed renderowaniem sceny przez kamerę. |
| `OnPostRender()` | Wywoływana po zakończeniu renderowania przez kamerę. |
| `OnRenderImage(source, destination)` | Wywoływana po zakończeniu renderowania przez kamerę, z przekazaniem źródłowej i docelowej tekstury renderowania. |
| `OnDrawRuntimeGizmos()` | Wywoływana, gdy gra rysuje gizma podczas działania. Funkcje rysowania [DebugAPI](./debug-api) działają tylko w tej funkcji. |

### Zdarzenia komponentu Canvas [#canvas-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnCanvasGroupChanged()` | Zmienia się komponent `CanvasGroup`. |
| `OnRectTransformRemoved()` | Komponent `RectTransform` zostaje usunięty. |
| `OnRectTransformDimensionsChange()` | Zmienia się rozmiar komponentu `RectTransform`. |

### Zdarzenia połączeń fizycznych [#joint-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnJointBreak(breakForce)` | Połączenie fizyczne na tym samym obiekcie GameObject zostaje zerwane. |
| `OnJointBreak2D(joint)` | Połączenie `Joint2D` na tym samym obiekcie GameObject zostaje zerwane. |
