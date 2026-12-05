---
title: "Zdarzenia"
description: "Funkcje Lua obsługujące zdarzenia MonoBehaviour w Unity i zdarzenia gry CVR."
tags: [lua, api, events]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "e488b9d20509"
---

Żeby obsłużyć zdarzenie, zdefiniuj funkcję globalną o jego nazwie. Gra wywoła ją w odpowiednim momencie. Zdarzenia gry dotyczą graczy, awatarów, połączenia z instancją, rekwizytów i przełączania trybu VR. Zdarzenia Unity przekazuje komponent `CVRLuaClientBehaviour` i robi to tylko wtedy, gdy jest aktywny i włączony.

Funkcje obsługi zdarzeń muszą być globalne. Inny skrypt nie może ich wywołać przez `CallGlobalFunction`.

## Gra

### Zdarzenia graczy

| Zdarzenie | Opis |
| --- | --- |
| `OnPlayerJoined(remotePlayer)` <br>(Argumenty: [Player](player-api#player)) | Gdy inny gracz dołącza do instancji. |
| `OnPlayerLeft(remotePlayer)`  <br>(Argumenty: [Player](player-api#player)) | Gdy inny gracz opuszcza instancję. |

### Zdarzenia awatarów

| Zdarzenie | Opis |
| --- | --- |
| `OnLocalPlayerAvatarLoaded(avatar, localPlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy wczyta się awatar lokalnego gracza. |
| `OnLocalPlayerAvatarClear(avatar, localPlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy gra usunie awatar lokalnego gracza. |
| `OnRemotePlayerAvatarLoaded(avatar, remotePlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy wczyta się awatar innego gracza. |
| `OnRemotePlayerAvatarClear(avatar, remotePlayer)` <br>(Argumenty: [Avatar](avatar-api#avatar), [Player](player-api#player)) | Gdy gra usunie awatar innego gracza. |

:::note[Coming in public-nightly]
Od kompilacji 27128313 (2026-12-03) zdalny awatar, który czeka na pierwszą pozę gracza i ustawienia awatara, pozostaje nieaktywny do końca tego oczekiwania. Dopiero wtedy gra wywołuje `OnRemotePlayerAvatarLoaded`. Jeśli w międzyczasie nadejdzie pełny zestaw synchronizowanych parametrów, gra przed wywołaniem zdarzenia sprawdzi, czy zestaw pasuje do układu parametrów awatara, i zastosuje go tylko w razie zgodności. Samo zdarzenie nie potwierdza więc synchronizacji parametrów.
:::

### Zdarzenia instancji

| Zdarzenie | Opis |
| --- | --- |
| `OnInstanceConnected()` | Gdy połączysz się z instancją online. |
| `OnInstanceDisconnected()` | Gdy rozłączysz się z instancją online. |
| `OnInstanceConnectionLost()` | Gdy stracisz połączenie z instancją online. |
| `OnInstanceConnectionRecovered()` | Gdy gra odzyska połączenie z instancją. |

### Zdarzenia rekwizytów

| Zdarzenie | Opis |
| --- | --- |
| `OnSpawnableCreated(spawnable, spawner)` <br>(Argumenty: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Gdy ktoś przywoła rekwizyt. |
| `OnSpawnableDestroyed(spawnable, spawner)` <br>(Argumenty: [Spawnable](spawnable-api#spawnable), [Player](player-api#player)) | Gdy rekwizyt zostanie usunięty. |

### Zdarzenia przełączania trybu VR

| Zdarzenie | Opis |
| --- | --- |
| `OnPreVRModeSwitch(switchingToXR : bool)` | Klatkę przed inicjalizacją modułów ładujących XR. Przełączenie wciąż może się nie udać. |
| `OnPostVRModeSwitch(switchingToXR: bool)` | Klatkę po inicjalizacji modułów ładujących XR. Przełączenie się powiodło. |
| `OnFailedVRModeSwitch(switchingToXR: bool)` | Klatkę po nieudanej próbie przełączenia. |

## Unity

Większość zdarzeń MonoBehaviour w Unity trafia do twojego skryptu Lua. Żeby je obsłużyć, zdefiniuj funkcje o poniższych nazwach.

### Zdarzenia ogólne

| Zdarzenie | Opis |
| --- | --- |
| `Awake()` | Podczas wczytywania włączonej instancji skryptu. |
| `Start()` | W klatce, w której skrypt zostaje włączony, przed pierwszym wywołaniem metod `Update`. |
| `Update()` | W każdej klatce, gdy skrypt jest włączony. |
| `FixedUpdate()` | W kroku obliczeń fizyki. |
| `LateUpdate()` | W każdej klatce, gdy skrypt jest włączony. |
| `OnEnable()` | Gdy obiekt jest już jednocześnie włączony i aktywny. |
| `OnDisable()` | Gdy skrypt zostaje wyłączony. |
| `OnDestroy()` | Gdy skrypt zostaje zniszczony. |

:::note
ChilloutVR ustawia `UnityEngine.Time.fixedDeltaTime` na podstawie docelowej częstotliwości odświeżania, ograniczonej do zakresu od 30 Hz do 144 Hz. W OpenXR bierze częstotliwość odświeżania gogli, a w pozostałych przypadkach docelową liczbę klatek na sekundę. Częstotliwość kroków fizyki zależy więc od konfiguracji gracza.
:::

### Zdarzenia o specjalnej kolejności wykonywania

| Zdarzenie | Opis |
| --- | --- |
| `OnPostFixedUpdate()` | Działa jak `FixedUpdate()`, ale w kolejności wykonywania następuje po wszystkich pozostałych zdarzeniach `FixedUpdate()` w Unity. |
| `OnPostUpdate()` | Działa jak `Update()`, ale w kolejności wykonywania następuje po wszystkich pozostałych zdarzeniach `Update()` w Unity. |
| `OnPostLateUpdate()` | Działa jak `LateUpdate()`, ale w kolejności wykonywania następuje po wszystkich pozostałych zdarzeniach `LateUpdate()` w Unity. |

### Zdarzenia kolizji

| Zdarzenie | Opis |
| --- | --- |
| `OnCollisionEnter(collision)` | Gdy collider lub Rigidbody tego obiektu zacznie stykać się z innym colliderem lub Rigidbody. |
| `OnCollisionStay(collision)` | Raz na klatkę dla każdego collidera lub Rigidbody stykającego się z innym colliderem lub Rigidbody. |
| `OnCollisionExit(collision)` | Gdy collider lub Rigidbody tego obiektu przestanie stykać się z innym colliderem lub Rigidbody. |
| `OnCollisionEnter2D(collision)` | Gdy collider innego obiektu zetknie się z colliderem tego obiektu (tylko fizyka 2D). |
| `OnCollisionStay2D(collision)` | W każdej klatce, w której collider innego obiektu styka się z colliderem tego obiektu (tylko fizyka 2D). |
| `OnCollisionExit2D(collision)` | Gdy collider innego obiektu przestanie stykać się z colliderem tego obiektu (tylko fizyka 2D). |
| `OnControllerColliderHit(hit)` | Gdy `CharacterController` na tym obiekcie uderzy w collider podczas ruchu. |

### Zdarzenia triggerów

| Zdarzenie | Opis |
| --- | --- |
| `OnTriggerEnter(other)` | Gdy jeden obiekt GameObject zderzy się z innym obiektem GameObject. |
| `OnTriggerStay(other)` | Raz na krok fizyki dla każdego innego collidera, który styka się z triggerem. |
| `OnTriggerExit(other)` | Gdy inny collider przestanie stykać się z triggerem. |
| `OnTriggerEnter2D(collision)` | Gdy inny obiekt wejdzie w obszar collidera typu trigger przypisanego do tego obiektu (tylko fizyka 2D). |
| `OnTriggerStay2D(collision)` | W każdej klatce, w której inny obiekt znajduje się w obszarze collidera typu trigger przypisanego do tego obiektu (tylko fizyka 2D). |
| `OnTriggerExit2D(collision)` | Gdy inny obiekt opuści obszar collidera typu trigger przypisanego do tego obiektu (tylko fizyka 2D). |

### Zdarzenia myszy

| Zdarzenie | Opis |
| --- | --- |
| `OnMouseDown()` | Gdy gracz naciśnie przycisk myszy, wskazując Collider. |
| `OnMouseDrag()` | Gdy gracz kliknie Collider i nadal trzyma przycisk myszy. |
| `OnMouseEnter()` | Gdy kursor znajdzie się nad Colliderem. |
| `OnMouseExit()` | Gdy kursor znajdzie się poza Colliderem. |
| `OnMouseOver()` | W każdej klatce, gdy kursor jest nad Colliderem. |
| `OnMouseUp()` | Gdy gracz puści przycisk myszy. |
| `OnMouseUpAsButton()` | Gdy gracz puści przycisk myszy nad tym samym Colliderem, który wskazywał przy naciśnięciu. |

### Zdarzenia aplikacji

| Zdarzenie | Opis |
| --- | --- |
| `OnApplicationQuit()` | Przed zamknięciem aplikacji. |
| `OnApplicationPause(pause)` | Gdy aplikacja wstrzymuje działanie po utracie fokusu lub je wznawia po jego odzyskaniu. |
| `OnApplicationFocus(focus)` | Gdy okno gry zyskuje lub traci fokus. |

### Zdarzenia komponentu Animator

| Zdarzenie | Opis |
| --- | --- |
| `OnAnimatorMove()` | Przy aktualizacji ruchu przez komponent `Animator`. |
| `OnAnimatorIK(layerIndex)` | Podczas przygotowywania kinematyki odwrotnej (IK) animacji. |
| `OnStateMachineEnter(animator, stateInfo, layerIndex)` | Gdy Animator wchodzi w stan z przypisanym zachowaniem CCK `StateMachineCallbackSender`, które wskazuje ten skrypt. |
| `OnStateMachineExit(animator, stateInfo, layerIndex)` | Przy wyjściu z tego stanu. |

`StateMachineCallbackSender` wyszukuje skrypt odbierający zdarzenie według ścieżki względem komponentu Animator. Na zdalnych awatarach i rekwizytach przywołanych przez innego gracza przekazuje wywołanie tylko wtedy, gdy opcja `localOnly` jest wyłączona.

### Zdarzenia cząstek

| Zdarzenie | Opis |
| --- | --- |
| `OnParticleCollision(other)` | Gdy cząstka uderzy w Collider. |
| `OnParticleSystemStopped()` | Gdy wszystkie cząstki w systemie znikną i nie powstaną już nowe. |
| `OnParticleTrigger()` | Gdy dowolna cząstka w komponencie Particle System spełni warunki w module Triggers. |
| `OnParticleUpdateJobScheduled()` | Gdy zostanie zaplanowane wbudowane zadanie aktualizacji komponentu Particle System. |

### Zdarzenia komponentu Transform

| Zdarzenie | Opis |
| --- | --- |
| `OnTransformParentChanged()` | Gdy zmieni się bezpośredni lub pośredni obiekt nadrzędny komponentu Transform. |
| `OnTransformChildrenChanged()` | Gdy zmieni się lista obiektów potomnych komponentu Transform. |
| `OnBeforeTransformParentChanged()` | Przed zmianą obiektu nadrzędnego komponentu Transform. |

### Zdarzenia renderowania

| Zdarzenie | Opis |
| --- | --- |
| `OnBecameVisible()` | Gdy komponent renderujący stanie się widoczny dla dowolnej kamery. |
| `OnBecameInvisible()` | Gdy komponent renderujący przestanie być widoczny dla wszystkich kamer. |
| `OnWillRenderObject()` | Dla każdej kamery, dla której obiekt jest widoczny, o ile obiekt nie jest elementem interfejsu. |
| `OnRenderObject()` | Po wyrenderowaniu sceny przez kamerę. |
| `OnPreCull()` | Zanim kamera odrzuci obiekty sceny niewidoczne w jej kadrze. |
| `OnPreRender()` | Zanim kamera wyrenderuje scenę. |
| `OnPostRender()` | Gdy kamera zakończy renderowanie sceny. |
| `OnRenderImage(source, destination)` | Po zakończeniu renderowania przez kamerę. Możesz wtedy zmienić końcowy obraz komponentu Camera. |
| `OnDrawRuntimeGizmos()` | Gdy gra rysuje gizma. Wywołania metod rysujących z [DebugAPI](./debug-api) działają tylko w tym zdarzeniu. |

### Zdarzenia komponentu Canvas

| Zdarzenie | Opis |
| --- | --- |
| `OnCanvasGroupChanged()` | Gdy zmieni się CanvasGroup. |
| `OnRectTransformRemoved()` | Gdy RectTransform zostanie usunięty. |
| `OnRectTransformDimensionsChange()` | Gdy zmienią się wymiary komponentu RectTransform. |

### Zdarzenia połączeń fizycznych

| Zdarzenie | Opis |
| --- | --- |
| `OnJointBreak(breakForce)` | Gdy zerwie się połączenie przypisane do tego samego obiektu GameObject. |
| `OnJointBreak2D(joint)` | Gdy zerwie się `Joint2D` przypisany do tego samego obiektu GameObject. |
