---
title: "Skrypty WASM w propach"
description: "Zakres API WASM w propach ChilloutVR oraz przykłady celowania z widoku gracza, odczytu kliknięć, rzutowania promieni, działania po stronie właściciela i synchronizacji stanu."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Linker propa udostępnia skryptom zapytania do silnika fizyki oraz `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` i `Networking`. Najwięcej trudności sprawia odczyt sterowania, ponieważ wywołania `UnityEngine.Input` zwracają `0` lub `false` bez zgłaszania błędu, a gra nie przekazuje skryptom zdarzeń `OnMouse*`. Sprawdzony sposób polega na wyznaczeniu kierunku celowania z `Camera.main` lub, gdy kamera jest niedostępna, z `GetViewPoint()`. Skrypt odczytuje kliknięcia z `CVRInput.InteractRight` (lewy przycisk myszy w trybie desktopowym) i `CVRInput.GripRight` (prawy przycisk myszy), a sterowanie obsługuje tylko wtedy, gdy zachodzi warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Całą stronę zweryfikowano w aktualnym buildzie gry (public-scripting 2026-12-08, build 27217775, stabilne wydanie 2026.4.0 z obsługą skryptów) oraz w CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86). Skrypty avatarów i propów korzystają z tego samego linkera, więc kolumna „Obsługa tylko w światach” dotyczy również avatarów. Niemal żadna ze składowych obsługiwanych w propach nie działa jednak na avatarze, ponieważ w tym buildzie skrypty avatara nie mają kontekstu właściciela i każde sprawdzenie dostępu kończy się wyjątkiem. Spośród składowych Unity sprawdzeniu dostępu nie podlegają jedynie `Debug.Log*`, `Object.ToString` i `Object.GetHashCode`. Poza tym na avatarach działają jedynie metody odczytu CVR, które nie sprawdzają dostępu, oraz `Networking` i `WasmUtils.GetOwnerContext`. Ograniczenie dotyczące kontekstu właściciela avatara opisano na stronie [Uprawnienia](/wasm/permissions/).

## Wywołania bez widocznego skutku [#what-does-nothing-means]

Metoda `WasmScripting.BindingManager.BindProp` rejestruje zestaw powiązań dla propów. Przed uruchomieniem modułu `WasmScripting.WasmVM` podstawia pustą implementację wszędzie tam, gdzie linker propa nie definiuje importu. Taka implementacja zwraca wyzerowany wynik. Zależnie od typu jest to `0`, `false`, wektor zerowy, pusty ciąg znaków albo surowy uchwyt `0`, jeśli wynikiem ma być obiekt. Tylko uchwyt `-1` oznacza dla modułu WASM wartość `null`. Obiekt zwrócony przez pustą implementację nie jest więc równy `null`, lecz już pierwsza próba jego użycia kończy się niepowodzeniem. Sama pusta implementacja nie zgłasza wyjątku ani nie zostawia wpisu w logu, dlatego wywołanie w propie funkcji dostępnej wyłącznie w światach pozornie nie daje żadnego efektu.

Jeżeli powiązanie istnieje, lecz sprawdzenie dostępu odrzuci wywołanie, w skrypcie zostaje zgłoszony wyjątek `WasmAccessDeniedException`, a host zapisuje błąd w `Player.log`. Ten przypadek omawia strona [Błędy i debugowanie](/wasm/errors-and-debugging/).

## Zakres API w propach [#capability-matrix-for-props]

Odczyt w tabeli obejmuje metody odczytu właściwości i pozostałe metody, które nie zmieniają stanu. Działają one na dowolnym obiekcie sceny (zakres `Self` lub `ExternalContent`), więc nie obejmują prefabów zapisanych jako zasoby. Zapis obejmuje metody zapisu właściwości oraz inne metody zmieniające stan i jest możliwy wyłącznie w obrębie propa, do którego należy skrypt (zakres `Self`). Wyróżniki poszczególnych składowych znajdują się na stronach typów w rozdziale [Dokumentacja typów](/wasm/api/types/).

| Typ | Obsługa w propach | Obsługa tylko w światach (w propach pusta implementacja) | Brak działającego powiązania |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Pełny zakres zapytań (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). Metoda `IgnoreCollision` wymaga, aby oba kolidery należały do propa, w którym działa skrypt. Możliwy jest też odczyt `gravity` i pozostałych ustawień. | Zmiana wartości `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (moduł CCK ich nie zawiera, więc kompilacja kodu kończy się błędem) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Odczyt każdej z tych właściwości wymaga wywołania hosta. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, wszystkie metody odczytu właściwości oraz `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` i pozostałe metody przeliczania współrzędnych. Zmiana ustawień jest możliwa tylko w kamerze należącej do propa ze skryptem. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` oraz bufory poleceń | `CVR.CVRCamera`, opisane na stronie [Kamery CVR](/wasm/api/cvr-camera/) |
| `UnityEngine.Transform`, `GameObject` | Odczyt na dowolnym obiekcie sceny (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`), a zapis wyłącznie na obiektach należących do propa ze skryptem (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktory | Konstruktory wartości i obiektów pomocniczych (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`). Importy zapewniające zgodność z Unity 2022 udostępniają też `new PhysicMaterial(...)` i przeciążenie `new Texture2D(...)` z ośmioma argumentami. | `new Material(...)`, `new Mesh()`, pozostałe przeciążenia `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Pusta implementacja konstruktora zwraca obiekt z uchwytem `0`. Obiekt ten nie ma wartości null, ale uchwyt nie wskazuje na rzeczywisty obiekt Unity. | |
| `UnityEngine.Rigidbody` | Odczyt z dowolnego ciała sztywnego w scenie, również przez `velocity`, `drag` i `angularDrag`, które gra mapuje odpowiednio na `linearVelocity`, `linearDamping` i `angularDamping` z Unity 6. Zapis i wywołanie `AddForce` są dostępne dla ciał sztywnych w hierarchii propa, do którego należy skrypt. | | `linearVelocity`, `linearDamping` i pozostałe nazwy z Unity 6 (moduł CCK ich nie zawiera, więc ich użycie powoduje błąd kompilacji). |
| `UnityEngine.Animator` | Metody `GetFloat`, `GetBool` i `GetInteger` działają na każdym komponencie Animator w scenie, a `SetFloat`, `SetBool` i `SetTrigger` tylko na komponentach Animator w propie ze skryptem. | | |
| `UnityEngine.Input` | | Każda składowa zwraca w propie `0`, `false` lub pusty ciąg znaków. | |
| `CVR.CVRInput` | Wszystkie metody odczytu i pola (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Ograniczenia opisano na stronie [Sterowanie w CVR](/wasm/api/cvr-input/). | Metody `Set*` zmieniają wyłącznie lokalną kopię danych sterowania. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Istnieją powiązania dla `SetOriginPosition` i `SetOriginRotation`, lecz wywołania tych metod kończą się wyjątkiem `NotImplementedException`. |
| `CVR.AvatarPoint` | Komplet dziesięciu metod odczytu właściwości opisanych na stronie [Funkcje hosta CVR](/wasm/api/cvr-bindings/#avatarpoint) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. Metodę `Destroy` może wykonać tylko klient gracza, który przywołał propa. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Zdarzenia Unity | `Start`, `Update`, `FixedUpdate`, zdarzenia koliderów w trybie Is Trigger, zdarzenia kolizji, `OnInputReady` oraz zdarzenia dotyczące graczy i propów | | Gra nigdy nie przekazuje `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ani pozostałych zdarzeń `OnMouse*`. Szczegóły na stronie [Zdarzenia](/wasm/events/#mouse-events). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Wszystkie składowe | |

Zapytania działają zarówno w wariancie z gotowym promieniem, takim jak `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, jak i w wariantach z punktem początkowym i kierunkiem. Typy `Ray` i `RaycastHit` to zwykłe struktury, których kopie przechodzą przez pamięć liniową. Jeśli zapytanie przyjmuje w Unity parametr `QueryTriggerInteraction`, powiązanie WASM również go przyjmuje i przekazuje bez zmian.

## Celowanie z widoku gracza [#aim-from-the-players-view]

W propie właściwość `Camera.main` zwraca główną kamerę gry, z której pochodzi widok lokalnego gracza. Gra wyznacza kierunek własnego wskaźnika w trybie desktopowym na podstawie `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`). W tym trybie kierunek na wprost z kamery odpowiada położeniu celownika. Kamera znajduje się poza propem, więc ma zakres `ExternalContent`. Skrypt może odczytać `transform.position` i `transform.forward`, lecz każda próba zapisu kończy się wyjątkiem.

Zastępczym źródłem położenia i kierunku jest `LocalPlayer.PlayerObject.GetViewPoint()`. Zwracana transformacja znajduje się w punkcie widoku avatara, bezpośrednio pod kością głowy w hierarchii, więc obraca się razem z tą kością. To, czy kąt pochylenia kości głowy pokrywa się dokładnie z kątem pochylenia kamery w trybie desktopowym, zależy od avatara i IK. Dokładnej zgodności nie potwierdzono. Gdy nie ma humanoidalnego avatara, punkt widoku znajduje się 1,6 m nad obiektem głównym gracza i jest skierowany tak samo jak ten obiekt, bez pochylenia w pionie. Użyj `Camera.main`, jeśli celowanie ma odpowiadać położeniu celownika.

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

## Odczyt kliknięć w trybie desktopowym i w VR [#read-clicks-on-desktop-and-in-vr]

W domyślnym układzie sterowania w trybie desktopowym lewy przycisk myszy uruchamia akcję Interact, a prawy akcję Grab. Przypisania obsługuje `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` z akcjami zdefiniowanymi w `DesktopControls`. Sygnały trafiają do pól `CVRInput.InteractRight` i `CVRInput.GripRight` oraz odpowiadających im bitów `CVRButton.InteractRight` i `CVRButton.GripRight`. W VR te same pola odzwierciedlają stan spustu i chwytu prawego kontrolera. Raz na klatkę sterowania gra zapisuje `CVRInput` w każdej maszynie wirtualnej, także w maszynach obsługujących propy.

Porównaj stan przycisku w bieżącej i poprzedniej klatce, aby wykryć moment naciśnięcia. W obecnym module CCK metody `WasPressedThisFrame` i `WasReleasedThisFrame` zwracają true przy każdej zmianie stanu, więc żadna z nich nie pozwala odróżnić naciśnięcia przycisku od jego zwolnienia. Szczegóły opisano na stronie [Sterowanie w CVR](/wasm/api/cvr-input/#caveats-in-module-0086).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

Interfejs `CVRInput` nie udostępnia flag informujących o otwartym menu ani o wpisywaniu tekstu. Aby pomijać kliknięcia przeznaczone dla menu, dodaj do propa komponent `CVRParameterStream`, który zapisuje `IsAnyMenuOpen`, `ChatBoxIsTyping` i `GrippedObjectRight` jako parametry komponentu Animator, po czym odczytaj je w skrypcie za pomocą `Animator.GetFloat`. Ten sam strumień może zapisywać również `TriggerRightValue` i `GripRightValue`, których wartości gra pobiera z tych samych pól menedżera sterowania co `CVRInput.InteractRight` i `CVRInput.GripRight`. Nie ustalono, czy gra sama zeruje te sygnały, gdy menu przejmuje sterowanie.

Wywołanie `UnityEngine.Input.GetMouseButton` w propie nie odczytuje stanu myszy. Linker propa nie udostępnia składowych `Input`, dlatego metoda zawsze zwraca `false`.

## Rzutowanie promienia z propa [#raycasting-from-a-prop]

Przykład łączy odczyt sterowania z rzutowaniem promienia. Kliknięcia obsługuje wyłącznie kopia propa na kliencie gracza, który go przywołał. Kierunek celowania wynika z widoku gracza, a skrypt sprawdza każde trafienie, zanim odwoła się do hierarchii obiektów.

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

Sprawdzenie zakresu uwzględnia przypadki, w których trafionego obiektu nie da się odczytać. W obecnym buildzie gry każdy istniejący obiekt sceny, w tym gracze i obiekty samej gry oznaczone tagiem `ABI_INTERNAL_OBJECT`, otrzymuje zakres `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`), który pozwala odczytać jego transformację. Każda próba odczytu przez uchwyt o zakresie `None` (prefab zapisany jako zasób) zostanie odrzucona. Jeśli kolider zostanie zniszczony po zarejestrowaniu trafienia, następne wywołanie na tym koliderze zgłosi `WasmInvalidHandleException`, a `GetScopeContext` zwróci dla niego `None`. Sprawdzenie zakresu wymaga jednego wywołania hosta i zapobiega wyjątkowi w trakcie obsługi sterowania, gdy promień trafi w nieoczekiwany obiekt. Zapis nadal wymaga zakresu `Self`, więc sprawdź ten bit przed przesunięciem trafionego obiektu lub zmianą jego aktywności.

Typ wyliczeniowy zakresu w grze zawiera również `GameInternal` (wartość 4), choć w obecnym buildzie gra nie przypisuje tego zakresu w żadnym przypadku, a odpowiednik typu w module CCK nie zawiera tej pozycji. Niektórzy twórcy propów zgłaszają błędy dostępu przy odwołaniach do transformacji graczy lub obiektów trafionych promieniem. Odczyt w obecnym buildzie nie powoduje takiego błędu, więc w razie jego wystąpienia sprawdź, czy wywołanie dotyczyło zapisu albo czy obiekt nie został już zniszczony.

## Logika ograniczona do klienta właściciela [#owner-only-logic]

Skrypt działa na każdym kliencie, który wczytał propa, ale funkcja `WasmUtils.GetOwnerContext()` zwraca `CVRScriptOwnerContext.Self` tylko na kliencie gracza, który go przywołał. Na wszystkich pozostałych zwraca `Other`. Odczyt sterowania, przesuwanie propa i wysyłanie wiadomości ustalających stan ogranicz do kontekstu `Self`. Gra odrzuca wywołania `Prop.Destroy()` na klientach z kontekstem `Other` niezależnie od tego, czy skrypt sprawdza kontekst. Pełną listę sprawdzeń dostępu zawiera strona [Uprawnienia](/wasm/permissions/).

## Synchronizacja stanu i obsługa graczy dołączających później [#syncing-state-and-late-joiners]

Gra synchronizuje propy niezależnie od komunikacji sieciowej skryptów, więc wbudowany mechanizm nie obciąża skryptu. Na podstawie kodu gry nie udało się potwierdzić, czy synchronizacja obejmuje ruch obiektu głównego, gdy przesuwa go wyłącznie skrypt. Według twórców działa to, jeśli na kliencie gracza, który przywołał propa, działa również komponent `CVRParameterStream`. Sprawdź to w instancji przed oparciem skryptu na tym mechanizmie.

Pozostałe dane ustalane przez skrypt, takie jak wybór, wynik czy kolejność, pozostają lokalne do chwili wysłania przez `Networking.SendMessage`. Każda maszyna wirtualna propa ma osobny limit 8 KB/s przy ciągłym wysyłaniu, chwilowy limit wysyłania 32 KB oraz kolejkę o pojemności 256 KB. Ponieważ host nie przechowuje historii wiadomości, klient, który wczyta propa później, nie otrzyma wcześniejszych wiadomości. W obsłudze `Start` dodaj żądanie bieżącego stanu, które później wczytana kopia wyśle do klienta gracza, który przywołał propa. Tak działa przykład [Rzut kością](/wasm/examples/prop/dice-roller/). Limity i warunki odrzucania wiadomości bez powiadomienia opisano na stronie [Komunikacja sieciowa](/wasm/networking/#props).

## Dlaczego wywołanie nie daje efektu i nie zgłasza błędu? [#why-a-call-silently-does-nothing]

Poniższa kolejność pozwala zacząć od najbardziej prawdopodobnych przyczyn.

1. Sprawdź, czy wywołanie jest dostępne wyłącznie w światach. W takim przypadku linker propa podstawia pustą implementację (`Input`, zapis `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Ustal, czy gra przekazuje dane zdarzenie. Zdarzenia `OnMouse*` nie trafiają do skryptu.
3. Sprawdź, czy metoda zapisu dotyczy obiektu spoza propa, do którego należy skrypt. Takie wywołanie zgłasza wyjątek, więc poszukaj przyczyny w `Player.log`.
4. Sprawdź, czy limit sieciowy spowodował odrzucenie wiadomości. Metoda `Networking.WillMessageBeDropped` pozwala przewidzieć odrzucenie przed wysłaniem.
5. Ustal, czy kod działa na kopii propa u innego gracza niż ten, który go przywołał. Jeśli tak, sprawdzenie kontekstu właściciela kończy wykonywanie funkcji przed właściwym działaniem.

Przyczyny związane z budowaniem opisano na stronie [Rozwiązywanie problemów](/wasm/troubleshooting/).

## Koszt obliczeń na klatkę [#cost-per-frame]

Na każde wywołanie maszyna wirtualna propa otrzymuje od 2 do 50 ms z puli 500 ms, która uzupełnia się w tempie 50 ms na sekundę. Zasady przydziału opisano na stronie [Limity](/wasm/limits/). Dostęp do każdej składowej Unity, w tym każdej właściwości struktury `RaycastHit`, wymaga wywołania hosta, więc odczytaj `hit.point` tylko raz i zachowaj wynik w zmiennej lokalnej. Metody `Physics.OverlapSphere`, `OverlapBox` i `OverlapCapsule` tworzą przy każdym wywołaniu nową tablicę, a ponieważ zapytania o nakładanie się obiektów nie mają wariantów NonAlloc, w miarę możliwości wykonuj je w odmierzanych odstępach czasu zamiast w każdej klatce. Jeśli skrypt potrzebuje wielu trafień w jednej klatce, dostępne są metody `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` i `CapsuleCastNonAlloc`.

Przechowuj w pamięci podręcznej `Camera.main`, `LocalPlayer.PlayerObject` i punkt widoku, a zapisane wartości odświeżaj co sekundę lub dwie, ponieważ po przełączeniu między trybem desktopowym a VR główna kamera może się zmienić. Pełny model kosztów opisano na stronie [Wydajność](/wasm/performance/).

## Powiązana dokumentacja [#related]

Rozdział [Przykłady skryptów propów](/wasm/examples/prop/) pokazuje, które rozwiązania sprawdzają się w propach i których należy unikać. [Wykaz powiązań](/wasm/api/bindings-surface/) pozwala wyszukać dowolną składową, a strona [Tworzenie skryptów z pomocą AI](/wasm/ai-assisted-authoring/) zawiera wskazówki dla asystentów programowania.
