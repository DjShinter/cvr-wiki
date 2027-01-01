---
title: "Pisanie skryptów propów"
description: "WASM w propach ChilloutVR: możliwości, właściciel, skutki wyjścia gracza przywołującego propa, celowanie, kliknięcia, rzutowanie promieni i synchronizacja."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "dadb70bfd1c1"
---

Skrypt propa działa na każdym kliencie, który wczytał propa i zezwala na wykonywanie jego skryptów (domyślnie u gracza, który go przywołał, i jego znajomych). Może wykonywać zapytania do silnika fizyki, korzystać z `Camera.main`, punktu widoku gracza, `CVRInput` i `Networking` oraz zmieniać obiekty należące do tego propa. Najczęściej problemy sprawia obsługa sterowania, ponieważ odczyty z `UnityEngine.Input` zwracają `0` lub `false` bez błędu, a gra nigdy nie przekazuje skryptom zdarzeń `OnMouse*`. Sprawdzonym rozwiązaniem jest celowanie na podstawie `Camera.main` z zastępczym odczytem przez `GetViewPoint()`, odczyt kliknięć z `CVRInput.InteractRight` (lewy przycisk myszy w trybie desktopowym) i `CVRInput.GripRight` (prawy przycisk myszy) oraz obsługa sterowania wyłącznie w kopii na kliencie gracza, który przywołał propa.

Wszystkie informacje na tej stronie sprawdzono w aktualnym buildzie gry (public-scripting z 2027-01-01, build 27823568) i CCK 4.0.3-Preview.2-WASM (moduł WASM 0.0.86). Skrypty avatarów mają dostęp do tego samego zestawu wywołań co skrypty propów, lecz w obecnym buildzie gry nie mają właściciela. W avatarze niemal każde wywołanie Unity zgłasza więc wyjątek (działają tylko `Debug.Log*`, `Object.ToString` i `Object.GetHashCode`), a poza tym działają jedynie metody odczytu CVR, `Networking` i `WasmUtils.GetOwnerContext` (zob. [Zakres dostępu skryptu](/wasm/permissions/)).

## Właściciel propa [#who-owns-a-prop]

Metoda `WasmUtils.GetOwnerContext()` określa kontekst właściciela każdej kopii.

| Kopia | `GetOwnerContext()` | Dozwolone operacje |
| --- | --- | --- |
| Na kliencie gracza, który przywołał propa | `CVRScriptOwnerContext.Self` | Wszystko, co opisano poniżej, oraz wywołania zastrzeżone dla właściciela, np. `Prop.Destroy()`. |
| Na każdym pozostałym kliencie | `CVRScriptOwnerContext.Other` | Te same operacje odczytu i zapisu we własnej kopii propa. Wywołania zastrzeżone dla właściciela zgłaszają wyjątek z komunikatem `requires Self owner context, this script runs as Other`. |

Każda kopia wykonuje `Start`, `Update` i pozostałe metody oraz może przesuwać obiekty we własnej kopii propa lub zmieniać ich aktywność. Zmiany pozostają na danym kliencie, chyba że przekaże je wbudowana synchronizacja propów w grze lub skrypt wyśle je przez `Networking`. Odczytuj więc sygnały sterowania, zmieniaj wspólny stan i wysyłaj wiadomości ustalające stan tylko w kopii na kliencie gracza, który przywołał propa. Pozostałe kopie powinny stosować otrzymane od niej dane. Metoda `Prop.GetCurrentProp().GetSpawner()` zwraca gracza, który przywołał propa, jako obiekt typu `Player`. Pozostałe kopie porównują go z nadawcą wiadomości.

Gra ustala właściciela przy wczytaniu kopii i nie zmienia go podczas jej działania. Ma to znaczenie, gdy gracz, który przywołał propa, opuszcza instancję.

## Wyjście gracza, który przywołał propa [#when-the-spawner-leaves]

Gra usuwa propy gracza po otrzymaniu polecenia od serwera. Jeśli prop pozostanie w instancji po wyjściu gracza, który go przywołał, pozostałe kopie nadal działają w kontekście `Other`. Żadna z nich nie przejmuje roli właściciela, kod wymagający tego kontekstu przestaje działać na każdym kliencie, a `GetSpawner()` zwraca obiekt gracza, który w porównaniu jest równy `null`. Kopie nadal otrzymują zdarzenie `OnPlayerLeft` dotyczące tego gracza. W jego obsłudze można zatrzymać działanie propa lub ukryć elementy sterujące, które przestały działać.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## API dostępne w propie [#what-works-in-a-prop]

Odczyt obejmuje metody odczytu właściwości i pozostałe metody, które nie zmieniają stanu. Działają na dowolnym obiekcie sceny z wyjątkiem prefabów jako zasobów projektu. Zapis obejmuje metody zapisu właściwości i metody zmieniające stan. Działają tylko na obiektach propa, do którego należy skrypt, a dla pozostałych obiektów zgłaszają wyjątek. Wywołanie oznaczone jako dostępne wyłącznie w świecie kompiluje się i wczytuje w propie, ale nie daje efektu. Zwraca `0`, `false`, pustą wartość albo obiekt różny od `null`, którego pierwsze użycie kończy się błędem. Samo wywołanie nie zgłasza wyjątku ani nie zostawia wpisu w logu. Oznaczenia poszczególnych składowych znajdują się na stronach typów w [Dokumentacji typów](/wasm/api/types/).

| Typ | Działa w propie | Tylko w świecie (bez efektu w propie) | Niedostępne |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Wszystkie zapytania: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. Metoda `IgnoreCollision` wymaga, aby oba kolidery należały do propa ze skryptem. Odczyt `gravity` i pozostałych ustawień | Zapis `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (brak w module CCK, więc kod się nie kompiluje) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Każdy odczyt to osobne wywołanie do gry | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, wszystkie metody odczytu właściwości, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` i pozostałe metody przeliczania współrzędnych. Zapis właściwości tylko w kamerze należącej do propa ze skryptem | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, bufory poleceń | `CVR.CVRCamera` (zob. [Kamery CVR](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Odczyt na dowolnym obiekcie sceny (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Zapis na obiektach propa ze skryptem (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktory | Wartości i obiekty pomocnicze: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, a także `new PhysicMaterial(...)` i jeden konstruktor tekstury, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (przekaż `false` jako `createUninitialized`, ponieważ gra odrzuca niezainicjalizowane tekstury) | `new Material(...)`, `new Mesh()`, wszystkie pozostałe przeciążenia `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. Zwracają obiekt różny od `null`, który nie odpowiada rzeczywistemu obiektowi | |
| `UnityEngine.Rigidbody` | Odczyt z dowolnego obiektu z komponentem Rigidbody w scenie, w tym `velocity`, `drag` i `angularDrag`, które gra mapuje odpowiednio na `linearVelocity`, `linearDamping` i `angularDamping` z Unity 6. Zapis i `AddForce` na obiektach z komponentem Rigidbody należących do propa ze skryptem | | `linearVelocity`, `linearDamping` i pozostałe nazwy z Unity 6 (brak w module CCK, więc kod się nie kompiluje) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` na dowolnym komponencie Animator w scenie. `SetFloat`, `SetBool`, `SetTrigger` na komponentach Animator w propie ze skryptem | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, wszystkie metody odczytu właściwości oraz metody zapisu takich właściwości jak `volume`, `pitch`, `spatialBlend` i `spread` na komponentach AudioSource należących do propa ze skryptem | Zapis `priority` i `spatialize`. Odczyt obu działa | `SetSpatializerFloat` (wszędzie zwraca `false`) |
| `UnityEngine.Input` | | Wszystkie składowe. Zwracają `0`, `false` lub pusty ciąg znaków | |
| `CVR.CVRInput` | Wszystkie odczyty: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Ograniczenia opisano na stronie [Sterowanie w CVR](/wasm/api/cvr-input/) | Metody `Set*` zmieniają tylko lokalną kopię danych | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` i `SetOriginRotation` zgłaszają `NotImplementedException` |
| `CVR.AvatarPoint` | Wszystkie dziesięć metod odczytu właściwości (zob. [API CVR](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` tylko na kliencie gracza, który przywołał propa | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Zdarzenia Unity | `Start`, `Update`, `FixedUpdate`, zdarzenia koliderów w trybie Is Trigger, zdarzenia kolizji, `OnInputReady`, zdarzenia graczy i propów | | Gra nigdy nie przekazuje `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` ani pozostałych zdarzeń `OnMouse*` (zob. [Zdarzenia](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Wszystkie składowe (zob. [Uprawnienia świata](world-permissions.md#props-and-avatars)) | |

Przeciążenia przyjmujące promień również działają. Dostępna jest zarówno metoda `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, jak i warianty przyjmujące punkt początkowy oraz kierunek. Każde zapytanie, które w Unity przyjmuje `QueryTriggerInteraction`, przyjmuje go również tutaj i przekazuje bez zmian.

Metody `Player.GetUserId()` nie ujęto w tabeli, ponieważ jej wynik zależy od świata. Zwraca rzeczywiste identyfikatory użytkowników dopiero po udzieleniu bieżącemu światu odpowiedniego uprawnienia, a w przeciwnym razie zwraca identyfikator złożony z samych zer.

## Celowanie z widoku gracza [#aim-from-the-players-view]

W propach `Camera.main` zwraca główną kamerę gry, która odpowiada za widok lokalnego gracza. Gra ustala za jej pomocą kierunek własnego wskaźnika w trybie desktopowym. W tym trybie wektor kierunku na wprost kamery przechodzi przez celownik. Kamera znajduje się poza propem, więc skrypt może odczytać `transform.position` i `transform.forward`, lecz każda próba zapisu zgłasza wyjątek.

Zastępczym źródłem jest `LocalPlayer.PlayerObject.GetViewPoint()`, czyli punkt na kości głowy w miejscu punktu widoku avatara. Jego wektor kierunku obraca się razem z kością głowy. Bez humanoidalnego avatara punkt widoku znajduje się 1,6 m nad obiektem głównym gracza i jest skierowany tak samo jak ten obiekt, bez pochylenia w pionie. Jeśli celowanie ma odpowiadać położeniu celownika, użyj `Camera.main`.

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

W domyślnym układzie sterowania w trybie desktopowym lewy przycisk myszy uruchamia akcję Interact, a prawy akcję Grab. Sygnały trafiają do `CVRInput.InteractRight` i `CVRInput.GripRight` oraz bitów `CVRButton.InteractRight` i `CVRButton.GripRight`. W VR te same pola odzwierciedlają stan spustu i chwytu prawego kontrolera. Każdy skrypt, w tym skrypt propa, otrzymuje aktualne wartości `CVRInput` raz na klatkę sterowania.

Aby wykryć moment naciśnięcia, porównaj stan w bieżącej klatce ze stanem z poprzedniej. W obecnym module CCK zarówno `WasPressedThisFrame`, jak i `WasReleasedThisFrame` zwracają true przy każdej zmianie stanu, więc nie pozwalają odróżnić naciśnięcia od zwolnienia przycisku (zob. [Sterowanie w CVR](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` nie zawiera flag informujących o otwartym menu lub wpisywaniu tekstu przez gracza. Aby pomijać kliknięcia przeznaczone dla menu, dodaj w propie komponent `CVRParameterStream`, który zapisuje `IsAnyMenuOpen`, `ChatBoxIsTyping` i `GrippedObjectRight` jako parametry komponentu Animator, a następnie odczytaj je w skrypcie za pomocą `Animator.GetFloat`. Ten sam strumień może też zapisywać `TriggerRightValue` i `GripRightValue`, które pochodzą z tych samych sygnałów sterowania co `CVRInput.InteractRight` i `CVRInput.GripRight`. Gra nie zeruje tych sygnałów przy otwartym menu, więc kliknięcie w menu trafia również do `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` w propie nie daje efektu i zawsze zwraca `false`.

## Rzutowanie promienia z propa [#raycasting-from-a-prop]

Poniższy przykład łączy te mechanizmy. Sterowanie obsługuje wyłącznie kopia na kliencie gracza, który przywołał propa. Kierunek celowania wynika z widoku gracza, a skrypt sprawdza każde trafienie przed przejściem po hierarchii obiektów.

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

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Zapisuj pełną nazwę `UnityEngine.Object`, tak jak w przykładzie. Podczas budowania CCK dodaje do każdego skryptu `using System;` i kilka innych przestrzeni nazw, więc samo `Object` jest niejednoznaczne i kod się nie kompiluje.

Sprawdzanie zakresu dostępu uwzględnia przypadki szczególne. W obecnym buildzie gry każdy istniejący obiekt sceny, w tym gracze i obiekty samej gry, zwraca `ExternalContent`, co pozwala odczytać jego transformację. Prefab jako zasób projektu zwraca `None`, a każda próba jego odczytu zgłasza wyjątek. Kolider zniszczony po zarejestrowaniu trafienia nadal zwraca poprzedni zakres dostępu przez `GetScopeContext`, a następne wywołanie na nim zgłasza wyjątek (w logu pojawia się `NullReferenceException`). Dla zniszczonego obiektu wyrażenie `o == null` ma wartość true, dlatego `Readable` sprawdza je w pierwszej kolejności. Sprawdzenie kosztuje jedno wywołanie i zapobiega zgłoszeniu wyjątku w trakcie obsługi sterowania, gdy promień trafi w nieoczekiwany obiekt. Zapis nadal wymaga zakresu `Self`, więc sprawdź ten bit przed przesunięciem trafionego obiektu lub zmianą jego aktywności.

Niektórzy twórcy propów zgłaszają błędy dostępu przy odwołaniach do transformacji graczy lub obiektów GameObject trafionych promieniem. W obecnym buildzie gry odczyt nie powoduje takiego błędu, więc w razie jego wystąpienia sprawdź, czy wywołanie dotyczyło zapisu. Obiekt zniszczony po trafieniu powoduje inny wyjątek, `NullReferenceException`.

## Synchronizacja stanu i gracze dołączający później [#syncing-state-and-late-joiners]

Wbudowana synchronizacja propów w grze działa niezależnie od komunikacji sieciowej skryptów i nie obciąża skryptu. Przed oparciem na niej synchronizacji ruchu wywołanego przez skrypt sprawdź jej działanie na dwóch klientach. Jeśli inni gracze muszą widzieć położenie propa, skrypt może również samodzielnie przesyłać pozycję przez `Networking`.

Pozostałe dane ustalane przez skrypt (wybór, wynik, kolejność) pozostają na jednym kliencie do chwili wysłania przez `Networking.SendMessage`. Każdy przywołany prop ma własny limit ciągłego wysyłania 8 KB/s, chwilowy limit wysyłania 32 KB i kolejkę o pojemności 256 KB. Jego wiadomości trafiają wyłącznie do kopii tego konkretnego propa. Gra nie odtwarza wcześniejszych wiadomości, więc klient, który wczyta propa później, nie otrzyma żadnych przesłanych wcześniej danych. Dodaj w `Start` żądanie bieżącego stanu, które później wczytana kopia wyśle do gracza, który przywołał propa. W kopii u tego gracza obsłuż żądanie i odpowiedz nadawcy. Strona [Komunikacja sieciowa](networking.md#late-joiners) zawiera kompletny przykład propa, a [Rzut kością](/wasm/examples/prop/dice-roller/) pokazuje to samo w większym skrypcie.

## Dlaczego wywołanie nie daje efektu i nie zgłasza błędu? [#why-a-call-silently-does-nothing]

Sprawdź prawdopodobne przyczyny w następującej kolejności.

1. Ustal, czy wywołanie działa tylko w świecie i dlatego nie daje efektu w propie (`Input`, zapis `Physics.gravity`, zapis `AudioSource.priority` i `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`), czy też gra w ogóle go nie udostępnia (`AudioSource.SetSpatializerFloat`).
2. Sprawdź, czy gra przekazuje dane zdarzenie. Nie przekazuje zdarzeń `OnMouse*`.
3. Ustal, czy metoda zapisu dotyczy obiektu spoza propa ze skryptem. Takie wywołanie zgłasza wyjątek, więc poszukaj przyczyny w `Player.log`.
4. Sprawdź, czy wiadomość została odrzucona przez limity sieciowe (`Networking.WillMessageBeDropped` pozwala to przewidzieć przed wysłaniem).
5. Ustal, czy kod działa na kopii, w której sprawdzenie kontekstu właściciela kończy wykonywanie metody przed wykonaniem właściwej operacji, lub czy gracz, który przywołał propa, opuścił instancję i żadna kopia nie jest już właścicielem.

Przyczyny związane z budowaniem opisano na stronie [Rozwiązywanie problemów](/wasm/troubleshooting/).

## Koszt obliczeń na klatkę [#cost-per-frame]

Skrypt propa otrzymuje od 2 do 50 ms na wywołanie z puli 500 ms uzupełnianej w tempie 50 ms na sekundę (zob. [Limity](/wasm/limits/)). Dostęp do każdej składowej Unity, w tym każdej właściwości `RaycastHit`, wymaga wywołania do gry, więc odczytaj `hit.point` raz do zmiennej lokalnej. `Physics.OverlapSphere`, `OverlapBox` i `OverlapCapsule` alokują nową tablicę przy każdym wywołaniu. Nie mają tu wariantów NonAlloc, więc w miarę możliwości wykonuj je w odmierzanych odstępach czasu zamiast w każdej klatce. Jeśli skrypt potrzebuje wielu trafień w jednej klatce, dostępne są `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` i `CapsuleCastNonAlloc`.

Zachowuj w pamięci podręcznej `Camera.main`, `LocalPlayer.PlayerObject` i punkt widoku, lecz odświeżaj wartości co sekundę lub dwie, ponieważ główna kamera może się zmienić przy przejściu gracza między trybem desktopowym a VR. Więcej szczegółów zawiera strona [Wydajność](/wasm/performance/).

## Testowanie skryptu propa [#testing-a-prop-script]

W trybie testowym CCK w edytorze każdy skrypt działa w kontekście właściciela. `GetOwnerContext()` zawsze zwraca tam `Self`, dlatego kod przeznaczony dla pozostałych kopii nigdy się nie wykonuje. Przetestuj te części w grze, korzystając z przesłanego propa i drugiego klienta na innym koncie w tej samej instancji. Konta muszą znajdować się na swoich listach znajomych lub drugie konto musi mieć ustawiony filtr Scripts dla propów na Show. Przy domyślnym filtrze klient nieznajomego nie ma bowiem kopii skryptu propa.

1. Przywołaj propa na pierwszym kliencie i sprawdź, czy kopia na drugim kliencie stosuje stan przesyłany przez kopię gracza, który przywołał propa.
2. Przywołaj propa przed dołączeniem drugiego klienta i sprawdź, czy później wczytana kopia prosi o stan i go otrzymuje.
3. Jeśli prop obsługuje wyjście gracza, który go przywołał, opuść instancję na jego kliencie, gdy drugi klient nadal ma wczytanego propa.

Zapisz wynik `WasmUtils.GetOwnerContext()` w logu w metodzie `Start` z etykietą, aby w `Player.log` każdego klienta było widać kontekst danej kopii.

## Powiązana dokumentacja [#related]

Rozdział [Przykłady skryptów propów](/wasm/examples/prop/) pokazuje sprawdzone rozwiązania i przykłady błędów, [Wykaz powiązań](/wasm/api/bindings-surface/) pozwala wyszukać każdą składową, [Komunikacja sieciowa](networking.md) omawia wiadomości między kopiami, a [Tworzenie skryptów z pomocą AI](/wasm/ai-assisted-authoring/) zawiera wskazówki dla asystentów programowania.
