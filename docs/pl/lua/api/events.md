---
title: "Zdarzenia"
description: "Funkcje obsługi zdarzeń Lua wywoływane w odpowiedzi na zdarzenia MonoBehaviour z Unity i zdarzenia gry ChilloutVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Aby obsłużyć zdarzenie, zdefiniuj funkcję globalną o jego nazwie, a gra wywoła ją, gdy zdarzenie nastąpi. Zdarzenia gry dotyczą graczy, avatarów, połączenia z instancją, propów oraz przełączania trybu VR. Drugą grupę stanowią zdarzenia Unity, które komponent `CVRLuaClientBehaviour` przekazuje tylko wtedy, gdy jest aktywny i włączony.

Funkcja obsługi zdarzenia musi być globalna, choć inne skrypty nie mogą jej wywołać metodą `CallGlobalFunction`.

## Zdarzenia gry [#game]

### Zdarzenia graczy [#player-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumenty: [Player](player-api#player)) | Gdy do instancji dołączy inny gracz. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumenty: [Player](player-api#player)) | Gdy instancję opuści inny gracz. |

### Zdarzenia avatarów [#avatar-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy gra wczyta avatar lokalnego gracza. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy gra usunie avatar lokalnego gracza. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy gra wczyta avatar innego gracza. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy gra usunie avatar innego gracza. |

:::note[Nowości w gałęzi public-nightly]
Od buildu 27128313 (2026-12-03), gdy gra czeka na pierwszą pozę gracza i ustawienia jego avatara, zdalna kopia avatara pozostaje nieaktywna przez cały czas oczekiwania. Gra wywołuje `OnRemotePlayerAvatarLoaded` dopiero po zakończeniu oczekiwania. Jeśli w tym czasie dotrze pełny zestaw synchronizowanych parametrów, gra przed wywołaniem zdarzenia sprawdzi, czy zestaw odpowiada układowi parametrów avatara, i zastosuje go tylko w razie zgodności. Samo zdarzenie nie potwierdza więc, że parametry zostały zsynchronizowane.
:::

### Zdarzenia instancji [#instances-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnInstanceConnected()` | Po nawiązaniu połączenia z instancją online. |
| `OnInstanceDisconnected()` | Po rozłączeniu z instancją online. |
| `OnInstanceConnectionLost()` | Po utracie połączenia z instancją online. |
| `OnInstanceConnectionRecovered()` | Po przywróceniu połączenia z instancją. |

### Zdarzenia propów [#spawnable-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumenty: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Przy przywołaniu propa. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumenty: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Przy usunięciu propa. |

### Zdarzenia zmiany trybu VR [#vr-mode-switch-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | W klatce poprzedzającej inicjalizację modułów ładujących XR, gdy przełączenie może się jeszcze nie powieść. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | W klatce następującej po inicjalizacji modułów ładujących XR, co oznacza, że przełączenie się powiodło. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | W następnej klatce po nieudanym przełączeniu trybu. |

## Zdarzenia Unity [#unity]

Większość zdarzeń MonoBehaviour w Unity jest przekazywana do skryptu Lua. Aby obsłużyć wybrane zdarzenie, zdefiniuj funkcję o nazwie podanej w tabeli.

### Zdarzenia cyklu życia skryptu [#general-events]

| Zdarzenie | Opis |
| --- | --- |
| `Awake()` | Gdy gra wczytuje włączoną instancję skryptu. |
| `Start()` | W klatce, w której następuje włączenie skryptu, zanim gra po raz pierwszy wywoła metody `Update`. |
| `Update()` | W każdej klatce, dopóki skrypt pozostaje włączony. |
| `FixedUpdate()` | Na potrzeby obliczeń w kroku symulacji fizyki. |
| `LateUpdate()` | W każdej klatce, dopóki skrypt pozostaje włączony. |
| `OnEnable()` | Gdy obiekt staje się zarazem włączony i aktywny. |
| `OnDisable()` | Przy wyłączeniu skryptu. |
| `OnDestroy()` | Przy zniszczeniu skryptu. |

:::note
ChilloutVR wyznacza `UnityEngine.Time.fixedDeltaTime` na podstawie częstotliwości odświeżania gogli w OpenXR lub docelowej liczby klatek na sekundę w pozostałych przypadkach, po ograniczeniu tej częstotliwości do przedziału od 30 do 144 Hz. To, jak często gra wykonuje krok symulacji fizyki, zależy więc od konfiguracji gracza.
:::

### Zdarzenia o specjalnej kolejności wykonywania [#special-execution-order-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnPostFixedUpdate()` | Działa jak `FixedUpdate()` i wykonuje się po wszystkich pozostałych zdarzeniach `FixedUpdate()` w kolejności ustalonej przez Unity. |
| `OnPostUpdate()` | Działa jak `Update()` i wykonuje się po wszystkich pozostałych zdarzeniach `Update()` w kolejności ustalonej przez Unity. |
| `OnPostLateUpdate()` | Działa jak `LateUpdate()` i wykonuje się po wszystkich pozostałych zdarzeniach `LateUpdate()` w kolejności ustalonej przez Unity. |

### Zdarzenia kolizji [#collision-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnCollisionEnter(collision)` | Gdy kolider lub obiekt z komponentem Rigidbody zaczyna się stykać z innym koliderem lub obiektem z komponentem Rigidbody. |
| `OnCollisionStay(collision)` | Raz na klatkę dla każdego kolidera lub obiektu z komponentem Rigidbody, który pozostaje w kontakcie z innym koliderem lub obiektem z komponentem Rigidbody. |
| `OnCollisionExit(collision)` | Gdy ustaje kontakt kolidera lub obiektu z komponentem Rigidbody z innym koliderem lub obiektem z komponentem Rigidbody. |
| `OnCollisionEnter2D(collision)` | Gdy kolider innego obiektu zetknie się z koliderem bieżącego obiektu (tylko fizyka 2D). |
| `OnCollisionStay2D(collision)` | W każdej klatce, w której trwa kontakt kolidera innego obiektu z koliderem bieżącego obiektu (tylko fizyka 2D). |
| `OnCollisionExit2D(collision)` | Gdy ustaje kontakt kolidera innego obiektu z koliderem bieżącego obiektu (tylko fizyka 2D). |
| `OnControllerColliderHit(hit)` | Gdy komponent `CharacterController` tego obiektu natrafi na kolider podczas ruchu. |

### Zdarzenia koliderów w trybie Is Trigger [#trigger-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnTriggerEnter(other)` | Przy zetknięciu dwóch obiektów GameObject. |
| `OnTriggerStay(other)` | Raz na krok symulacji fizyki dla każdego innego kolidera, który pozostaje w kontakcie z koliderem w trybie Is Trigger. |
| `OnTriggerExit(other)` | Gdy inny kolider traci kontakt z koliderem w trybie Is Trigger. |
| `OnTriggerEnter2D(collision)` | Gdy inny obiekt wejdzie w obszar kolidera w trybie Is Trigger przypisanego do bieżącego obiektu (tylko fizyka 2D). |
| `OnTriggerStay2D(collision)` | W każdej klatce, w której inny obiekt pozostaje w obszarze kolidera w trybie Is Trigger przypisanego do bieżącego obiektu (tylko fizyka 2D). |
| `OnTriggerExit2D(collision)` | Gdy inny obiekt opuści obszar kolidera w trybie Is Trigger przypisanego do bieżącego obiektu (tylko fizyka 2D). |

### Zdarzenia myszy [#mouse-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnMouseDown()` | Gdy gracz naciśnie przycisk myszy w chwili, gdy kursor wskazuje kolider. |
| `OnMouseDrag()` | Gdy po naciśnięciu przycisku myszy nad koliderem gracz nadal przytrzymuje ten przycisk. |
| `OnMouseEnter()` | Gdy kursor zaczyna wskazywać kolider. |
| `OnMouseExit()` | Gdy kursor przestaje wskazywać kolider. |
| `OnMouseOver()` | W każdej klatce, w której kursor wskazuje kolider. |
| `OnMouseUp()` | Przy zwolnieniu przycisku myszy. |
| `OnMouseUpAsButton()` | Gdy w chwili zwolnienia przycisku myszy kursor wskazuje ten sam kolider co w chwili naciśnięcia. |

### Zdarzenia aplikacji [#application-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnApplicationQuit()` | Zanim aplikacja zakończy działanie. |
| `OnApplicationPause(pause)` | Gdy aplikacja wstrzymuje działanie po utracie fokusu lub wznawia je po odzyskaniu fokusu. |
| `OnApplicationFocus(focus)` | Gdy okno gry uzyskuje lub traci fokus. |

### Zdarzenia komponentu Animator [#animator-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnAnimatorMove()` | Gdy komponent `Animator` aktualizuje ruch. |
| `OnAnimatorIK(layerIndex)` | Podczas przygotowywania kinematyki odwrotnej (IK) na potrzeby animacji. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Gdy komponent Animator przechodzi do stanu, do którego przypisano zachowanie CCK `StateMachineCallbackSender` wskazujące bieżący skrypt. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Gdy komponent Animator wychodzi z tego stanu. |

`StateMachineCallbackSender` odszukuje skrypt, który ma odebrać zdarzenie, na podstawie ścieżki liczonej od komponentu Animator. W przypadku avatarów innych graczy i propów przywołanych przez innych graczy przekazuje zdarzenie wyłącznie przy wyłączonej opcji `localOnly`.

### Zdarzenia systemu cząstek [#particle-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnParticleCollision(other)` | Przy zderzeniu cząstki z koliderem. |
| `OnParticleSystemStopped()` | Gdy zniknie ostatnia cząstka i system nie będzie już emitować nowych. |
| `OnParticleTrigger()` | Gdy co najmniej jedna cząstka w systemie spełni warunki ustawione w module Triggers komponentu Particle System. |
| `OnParticleUpdateJobScheduled()` | Po zaplanowaniu wykonania wbudowanego zadania aktualizacji komponentu Particle System. |

### Zdarzenia komponentu Transform [#transform-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnTransformParentChanged()` | Przy zmianie bezpośredniego lub pośredniego obiektu nadrzędnego w hierarchii komponentu Transform. |
| `OnTransformChildrenChanged()` | Przy zmianie listy obiektów podrzędnych komponentu Transform. |
| `OnBeforeTransformParentChanged()` | Zanim zmieni się obiekt nadrzędny komponentu Transform. |

### Zdarzenia renderowania [#rendering-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnBecameVisible()` | Gdy renderer staje się widoczny dla co najmniej jednej kamery. |
| `OnBecameInvisible()` | Gdy żadna kamera nie widzi już renderera. |
| `OnWillRenderObject()` | Osobno dla każdej kamery, dla której obiekt jest widoczny, o ile nie jest elementem interfejsu. |
| `OnRenderObject()` | Gdy kamera wyrenderuje scenę. |
| `OnPreCull()` | Zanim kamera odrzuci obiekty sceny, których nie musi renderować. |
| `OnPreRender()` | Przed rozpoczęciem renderowania sceny przez kamerę. |
| `OnPostRender()` | Po zakończeniu renderowania sceny przez kamerę. |
| `OnRenderImage(source, destination)` | Po zakończeniu renderowania przez kamerę, gdy można zmodyfikować jej końcowy obraz. |
| `OnDrawRuntimeGizmos()` | Przy rysowaniu gizm podczas działania gry. Metody rysujące z [DebugAPI](./debug-api) działają wyłącznie w funkcji obsługi tego zdarzenia. |

### Zdarzenia komponentu Canvas [#canvas-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnCanvasGroupChanged()` | Przy zmianie komponentu CanvasGroup. |
| `OnRectTransformRemoved()` | Przy usunięciu komponentu RectTransform. |
| `OnRectTransformDimensionsChange()` | Przy zmianie wymiarów komponentu RectTransform. |

### Zdarzenia połączeń fizycznych [#joint-events]

| Zdarzenie | Opis |
| --- | --- |
| `OnJointBreak(breakForce)` | Przy zerwaniu połączenia fizycznego przypisanego do tego samego obiektu GameObject. |
| `OnJointBreak2D(joint)` | Przy zerwaniu połączenia `Joint2D` przypisanego do tego samego obiektu GameObject. |
