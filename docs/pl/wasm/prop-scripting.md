---
title: "Pisanie skryptów do rekwizytów"
description: "Funkcje dostępne dla skryptów WASM w rekwizytach ChilloutVR oraz przykłady celowania z widoku gracza, odczytu kliknięć, rzutowania promieni, działania po stronie właściciela i synchronizacji."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Skrypty rekwizytów korzystają z linkera rekwizytów, który udostępnia zapytania fizyczne, `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` i `Networking`. Najłatwiej pomylić się przy odczycie sterowania. Odczyty z `UnityEngine.Input` zwracają `0` lub `false` bez błędu, a gra w ogóle nie przekazuje skryptom zdarzeń `OnMouse*`. Kierunek celowania odczytuj z `Camera.main`, a w razie braku kamery użyj `GetViewPoint()`. Kliknięcia odczytuj z `CVRInput.InteractRight` (lewy przycisk myszy w trybie desktopowym) i `CVRInput.GripRight` (prawy przycisk). Obsługuj sterowanie tylko wtedy, gdy `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Informacje na tej stronie sprawdzono w kompilacji gry z gałęzi public-scripting z 2026-11-28 (identyfikator kompilacji 27001621) oraz w CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86). Skrypty awatarów korzystają z tego samego linkera co rekwizyty, więc kolumna z funkcjami dostępnymi tylko w świecie dotyczy także awatarów. Niemal nic z kolumny „Działa w rekwizycie” nie zadziała jednak na awatarze. W tej kompilacji gry skrypty awatara nie mają kontekstu właściciela, więc każda składowa sprawdzająca dostęp zgłasza wyjątek. Dotyczy to wszystkich składowych Unity poza `Debug.Log*`, `Object.ToString` i `Object.GetHashCode`. W przypadku API ChilloutVR na awatarach działają tylko metody odczytu bez sprawdzania dostępu, `Networking` i `WasmUtils.GetOwnerContext`. Szczegóły kontekstu właściciela znajdziesz na stronie [Uprawnienia](/wasm/permissions/).

## Co znaczy, że wywołanie nic nie robi

`WasmScripting.BindingManager.BindProp` rejestruje powiązania dostępne dla rekwizytów. Przed uruchomieniem modułu `WasmScripting.WasmVM` zastępuje każdy import, którego linker rekwizytów nie definiuje, pustą implementacją zwracającą wyzerowany wynik. Może to być `0`, `false`, wektor zerowy, pusty ciąg znaków albo surowy uchwyt `0`, jeśli wywołanie ma zwrócić obiekt. Moduł WASM interpretuje tylko uchwyt `-1` jako `null`, więc obiekt zwrócony przez pustą implementację nie jest równy `null` i pierwsza próba użycia go się nie powiedzie. Sama pusta implementacja nie zgłasza wyjątku ani nie zapisuje niczego w logu. Dlatego gdy wywołasz w rekwizycie funkcję dostępną tylko w świecie, wygląda to tak, jakby nic się nie stało.

Jeśli składowa ma powiązanie, ale sprawdzenie dostępu odrzuci wywołanie, skrypt zgłosi `WasmAccessDeniedException`, a host zapisze błąd w `Player.log`. Zobacz [Błędy i debugowanie](/wasm/errors-and-debugging/).

## Co jest dostępne w rekwizycie

Odczyt w tabeli oznacza metody odczytu właściwości i inne metody tylko do odczytu. Przyjmują one dowolny obiekt ze sceny poza zasobami typu prefab (zakres `Self` lub `ExternalContent`). Zapis obejmuje metody zapisu właściwości i inne metody zmieniające stan. Przyjmują one tylko obiekty wewnątrz twojego rekwizytu (zakres `Self`). Oznaczenia poszczególnych składowych znajdziesz na stronach typów w [Dokumentacji typów](/wasm/api/types/).

| Typ | Działa w rekwizycie | Tylko w świecie (w rekwizycie pusta implementacja) | Brak działającego powiązania |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Wszystkie zapytania: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Przy `IgnoreCollision` oba kolidery muszą należeć do twojego rekwizytu. Możesz odczytać `gravity` i pozostałe ustawienia. | Zapis `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (brakuje ich w module CCK, więc kod się nie skompiluje) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Każdy odczyt to wywołanie hosta. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, wszystkie metody odczytu właściwości, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` i pozostałe przeliczenia. Zapis tylko w kamerze wewnątrz twojego rekwizytu. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, bufory poleceń | `CVR.CVRCamera` (zobacz [Kamery CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Odczyt dowolnego obiektu sceny (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Zapis wewnątrz rekwizytu (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktory | Wartości i obiekty pomocnicze: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`. | `new Material(...)`, `new Mesh()`, wszystkie warianty `new Texture2D(...)`, `new PhysicMaterial(...)` (nie ma już żadnego powiązania), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Pusta implementacja konstruktora zwraca uchwyt `0`, który nie jest wartością null i nie wskazuje na prawdziwy obiekt. | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` na dowolnym komponencie Animator w scenie. `SetFloat`, `SetBool`, `SetTrigger` na komponentach Animator w twoim rekwizycie. | | |
| `UnityEngine.Input` | | Wszystkie składowe. Zwracają `0`, `false` lub pusty ciąg znaków. | |
| `CVR.CVRInput` | Wszystkie odczyty: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Zobacz uwagi na stronie [Sterowanie w CVR](/wasm/api/cvr-input/). | Metody `Set*` zmieniają tylko twoją kopię. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` i `SetOriginRotation` mają powiązania, ale zgłaszają `NotImplementedException`. |
| `CVR.AvatarPoint` | Wszystkie dziesięć metod odczytu właściwości (zobacz [Funkcje hosta CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` działa tylko na kliencie gracza, który przywołał rekwizyt. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Zdarzenia Unity | `Start`, `Update`, `FixedUpdate`, zdarzenia wyzwalaczy, kolizji, `OnInputReady` oraz zdarzenia graczy i rekwizytów | | Gra nie wysyła zdarzeń `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ani pozostałych zdarzeń `OnMouse*` (zobacz [Zdarzenia](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Wszystkie składowe | |

Działają też przeciążenia przyjmujące promień. Dostępne są zarówno `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, jak i warianty przyjmujące punkt początkowy i kierunek. `Ray` i `RaycastHit` to zwykłe struktury kopiowane przez pamięć liniową. Każde zapytanie, które w Unity przyjmuje `QueryTriggerInteraction`, przyjmuje ten parametr także tutaj i przekazuje go bez zmian.

## Celowanie z widoku gracza

`Camera.main` jest dostępna w rekwizytach i zwraca główną kamerę gry, czyli widok lokalnego gracza. Gra używa `Camera.main` do celowania wskaźnikiem w trybie desktopowym (`ABI_RC.Core.InteractionSystem.ControllerRay`). W tym trybie wektor kierunku kamery przechodzi przez celownik. Kamera jest poza twoim rekwizytem, więc ma zakres `ExternalContent`. Możesz odczytać `transform.position` i `transform.forward`, ale każda próba zapisu zgłosi wyjątek.

Gdy kamera jest niedostępna, użyj `LocalPlayer.PlayerObject.GetViewPoint()`. Zwraca ono transformację podpiętą w hierarchii do kości głowy, w punkcie widoku awatara, więc jej kierunek obraca się razem z głową. To, czy pochylenie kości głowy jest dokładnie takie samo jak pochylenie kamery w trybie desktopowym, zależy od awatara i IK. Zgodności nie potwierdzono. Bez awatara humanoidalnego punkt widoku wypada 1,6 m nad głównym obiektem gracza i jest skierowany w tę samą stronę co ten obiekt, bez pochylenia. Jeśli celowanie ma się pokrywać z celownikiem, użyj `Camera.main`.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Odczyt kliknięć w trybie desktopowym i w VR

W trybie desktopowym domyślne przypisania gry wiążą lewy przycisk myszy z akcją Interact, a prawy z akcją Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, z akcjami z `DesktopControls`). Stan tych akcji trafia do pól `CVRInput.InteractRight` i `CVRInput.GripRight` i ustawia bity `CVRButton.InteractRight` i `CVRButton.GripRight`. W VR te same pola otrzymują sygnał ze spustu i chwytu prawego kontrolera. Gra zapisuje `CVRInput` w każdej maszynie wirtualnej, również w rekwizytach, raz na klatkę odczytu sterowania.

Wykrywaj naciśnięcia, porównując stan bieżącej i poprzedniej klatki. W obecnym module CCK zarówno `WasPressedThisFrame`, jak i `WasReleasedThisFrame` zwracają true przy każdej zmianie, więc nie rozróżniają naciśnięcia od puszczenia przycisku. Zobacz [Sterowanie w CVR](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` nie ma flagi otwartego menu ani trwającego wpisywania tekstu. Jeśli chcesz ignorować kliknięcia przeznaczone dla menu, dodaj do rekwizytu `CVRParameterStream`, który zapisze `IsAnyMenuOpen`, `ChatBoxIsTyping` i `GrippedObjectRight` w komponencie Animator. Odczytaj je w skrypcie za pomocą `Animator.GetFloat`. Ten sam strumień może też zapisywać `TriggerRightValue` i `GripRightValue`. Gra odczytuje je z tych samych pól menedżera sterowania co `CVRInput.InteractRight` i `CVRInput.GripRight`. Nie potwierdzono, czy gra sama zeruje te sygnały, gdy menu przejmuje sterowanie.

`UnityEngine.Input.GetMouseButton` nic nie robi w rekwizycie. Linker rekwizytów nie udostępnia żadnej składowej `Input`, więc wywołanie zawsze zwraca `false`.

## Rzutowanie promienia z rekwizytu

Ten przykład łączy odczyt przycisków z celowaniem. Sterowanie obsługuje tylko kopia rekwizytu u gracza, który go przywołał. Kierunek celowania pochodzi z widoku gracza, a skrypt sprawdza każde trafienie, zanim sięgnie do hierarchii obiektów.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Sprawdzenie zakresu chroni przed sytuacjami brzegowymi. W tej kompilacji gry każdy istniejący obiekt sceny, w tym gracze i obiekty samej gry oznaczone tagiem `ABI_INTERNAL_OBJECT`, dostaje zakres `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Możesz więc odczytać jego transformację. Uchwyt o zakresie `None` (zasób typu prefab) zostanie odrzucony przy każdym odczycie. Jeśli kolider zostanie zniszczony już po zarejestrowaniu trafienia, kolejne wywołanie na nim zgłosi `WasmInvalidHandleException`, a `GetScopeContext` zwróci dla niego `None`. Sprawdzenie kosztuje jedno wywołanie hosta i zapobiega wyjątkowi w trakcie obsługi sterowania, gdy trafisz w nieoczekiwany obiekt. Zapis nadal wymaga zakresu `Self`, więc sprawdź ten bit, zanim przesuniesz lub włączysz bądź wyłączysz trafiony obiekt.

Typ wyliczeniowy zakresu w grze deklaruje też `GameInternal` (wartość 4), ale w tej kompilacji żadna ścieżka w kodzie go nie przypisuje, a wersja typu w module CCK go nie wymienia. Niektórzy twórcy rekwizytów zgłaszają błędy dostępu przy próbie użycia transformacji gracza lub obiektu trafionego promieniem. W tej kompilacji gry odczyty nie powodują tego błędu. Jeśli go zobaczysz, sprawdź, czy wywołanie próbowało coś zapisać albo czy obiekt został już zniszczony.

## Logika tylko po stronie właściciela

Skrypt rekwizytu działa na każdym kliencie, który wczytał rekwizyt. `WasmUtils.GetOwnerContext()` zwraca `CVRScriptOwnerContext.Self` na kliencie gracza, który przywołał rekwizyt, a `Other` na wszystkich pozostałych. Odczytuj więc sterowanie, przesuwaj rekwizyt i wysyłaj wiadomości rozstrzygające o stanie tylko przy `Self`. Wywołanie `Prop.Destroy()` i tak zostanie odrzucone na klientach z kontekstem `Other`. Pełną listę sprawdzeń znajdziesz na stronie [Uprawnienia](/wasm/permissions/).

## Synchronizacja stanu dla graczy dołączających później

Wbudowana synchronizacja rekwizytów w grze działa niezależnie od komunikacji sieciowej skryptów i nie obciąża twojego skryptu. Kod gry nie potwierdza, czy synchronizacja uwzględnia ruch głównego obiektu, jeśli przesuwa go wyłącznie twój skrypt. Twórcy zgłaszają, że działa to wtedy, gdy rekwizyt uruchamia również `CVRParameterStream` u gracza, który go przywołał. Sprawdź to w instancji, zanim na tym oprzesz swój skrypt.

Pozostałe elementy stanu ustalane przez twój skrypt (wybór, wynik, kolejność) zostają lokalne, dopóki nie wyślesz ich przez `Networking.SendMessage`. Każda maszyna wirtualna rekwizytu ma własny limit 8 KB/s przy ciągłym wysyłaniu, 32 KB chwilowo i kolejkę 256 KB. Host nie przechowuje historii, więc klient, który wczyta rekwizyt później, nie dostanie wcześniejszych wiadomości. Niech później wczytana kopia poprosi w `Start` gracza, który przywołał rekwizyt, o aktualny stan, tak jak w przykładzie [Rzut kością](/wasm/examples/prop/dice-roller/). Szczegóły i zasady odrzucania wiadomości bez powiadomienia znajdziesz na stronie [Komunikacja sieciowa](/wasm/networking/#props).

## Dlaczego wywołanie nic nie robi i nie zgłasza błędu

Sprawdź po kolei najbardziej prawdopodobne przyczyny.

1. Wywołanie działa tylko w świecie, więc linker rekwizytów podstawia pustą implementację (`Input`, zapis `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Gra nie wysyła zdarzenia (`OnMouse*`).
3. Próbujesz zmienić obiekt spoza twojego rekwizytu. Takie wywołanie zgłasza wyjątek, więc zajrzyj do `Player.log`.
4. Wiadomość odrzucono po przekroczeniu limitu sieciowego (`Networking.WillMessageBeDropped` pozwala to sprawdzić z wyprzedzeniem).
5. Kod działa na kopii rekwizytu u innego gracza, więc sprawdzenie kontekstu właściciela kończy wykonywanie funkcji.

Problemy na etapie kompilacji opisuje strona [Rozwiązywanie problemów](/wasm/troubleshooting/).

## Koszt na klatkę

Maszyna wirtualna rekwizytu dostaje od 2 do 50 ms na wywołanie z puli 500 ms, uzupełnianej o 50 ms na sekundę. Zobacz [Limity](/wasm/limits/). Użycie każdej składowej Unity oznacza wywołanie hosta, również przy odczycie właściwości `RaycastHit`. Odczytaj więc `hit.point` raz i zapisz wynik w zmiennej lokalnej. `Physics.OverlapSphere`, `OverlapBox` i `OverlapCapsule` przy każdym wywołaniu tworzą nową tablicę. Zapytania o nakładanie się obiektów nie mają wariantów NonAlloc, więc w miarę możliwości wykonuj je w odstępach czasu, zamiast w każdej klatce. Gdy potrzebujesz wielu trafień na klatkę, masz do dyspozycji `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` i `CapsuleCastNonAlloc`.

Zachowuj w pamięci podręcznej `Camera.main`, `LocalPlayer.PlayerObject` i punkt widoku, ale odświeżaj je co sekundę lub dwie. Główna kamera może się zmienić, gdy gracz przełączy się między trybem desktopowym a VR. Pełny opis kosztów znajdziesz na stronie [Wydajność](/wasm/performance/).

## Zobacz też

Na stronie [Przykłady skryptów rekwizytów](/wasm/examples/prop/) znajdziesz wskazówki z przykładami. W [Wykazie powiązań](/wasm/api/bindings-surface/) możesz wyszukać dowolną składową, a strona [Tworzenie skryptów z pomocą AI](/wasm/ai-assisted-authoring/) zawiera instrukcje dla asystentów programowania.
