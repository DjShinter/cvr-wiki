---
title: Przenoszenie skryptów między UdonSharp a CVR WASM
description: "Zestawienie dla twórców z VRChat przenoszących skrypty: odpowiedniki klas bazowych, zdarzeń, komunikacji sieciowej, własności i sterowania w CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

Większość wiedzy o UdonSharp zdobytej w VRChat przydaje się przy tworzeniu zawartości w ChilloutVR. UdonSharp kompiluje ograniczony podzbiór C# do kodu bajtowego Udon dla VRChat. W CVR WASM kompilacja obejmuje niemal cały język C#, a wynikowy kod WebAssembly gra wykonuje w środowisku izolowanym z limitem czasu na każde wywołanie. W obu przypadkach skrypty dziedziczą po klasie bazowej i mają dostęp do API w rodzaju `Player`, zdarzeń graczy, propów i światów oraz wiadomości sieciowych.

Najistotniejsze różnice dotyczą dwóch obszarów. Udon automatycznie synchronizuje pola, a w WASM synchronizacja dowolnego wspólnego stanu wymaga jawnego wysyłania wiadomości. WASM obsługuje także typy i metody generyczne, LINQ, dziedziczenie, try/catch i serializację binarną, których Udon nie obsługuje. Poniższe zestawienia pozwalają przenosić skrypty po kawałku, dobierając odpowiedniki poszczególnych funkcji.

Porównanie opiera się na UdonSharp (https://github.com/vrchat-community/UdonSharp) oraz udostępnianych z modułem WASM w CCK klasach `CVR` i `WasmScripting`, z których skrypty CVR korzystają przy kompilacji.

## Zarys architektury [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Klasa bazowa | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (wymagany modyfikator `partial`) |
| Środowisko uruchomieniowe | Własna maszyna wirtualna Udon, oparta na stosie | WebAssembly w środowisku izolowanym, z limitem czasu na każde wywołanie (zob. [Limity](limits.md#compute-budget)) |
| Zakres obsługi języka | Podzbiór C# bez typów i metod generycznych, LINQ i try/catch, w większości przypadków także bez delegatów | Niemal pełny C# kompilowany z wyprzedzeniem (typy i metody generyczne, LINQ, try/catch, operacje asynchroniczne w jednym wątku) |
| Wynik kompilacji | Kod w języku asemblera Udon zapisany w zasobie `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Liczba skryptów na obiekt | Jeden `UdonSharpBehaviour` na komponent | Jeden moduł skryptów na całą zawartość (świat, prop lub avatar), współdzielony przez wszystkie jej komponenty skryptów, ze wspólnym budżetem czasu i kanałem sieciowym |
| Refleksja | Emulowana przez kod zastępczy generowany przez kompilator | Domyślnie wyłączona. Włącz `enableReflection` w `CCKWasmProjectDescriptor`, jeśli większy rozmiar modułu jest akceptowalny |
| Model wątków | Jeden wątek | Jeden wątek, bez wątków roboczych |

Działanie tych mechanizmów w CVR omawiają szczegółowo artykuły [Architektura](architecture.md), [Cykl życia skryptu](runtime-lifecycle.md) i [Pisanie skryptów](authoring.md).

## Odpowiedniki klas bazowych [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

Łatwo przeoczyć modyfikator `partial`. Jest obowiązkowy w klasach pochodnych `WasmBehaviour`, ponieważ CCK generuje drugą część klasy odpowiedzialną za odtwarzanie wartości z panelu Inspector i przekazywanie zdarzeń (zob. [Pisanie skryptów](authoring.md#create-a-behaviour)).

## Podstawowe pojęcia [#concepts]

| Pojęcie | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokalny gracz | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Inni gracze | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Wyświetlana nazwa gracza | `player.displayName` | `player.GetUsername()` |
| Trwały identyfikator użytkownika | `player.userId` (przestarzały w wersji publicznej, zmienny między sesjami) | `player.GetUserId()` wymaga uprawnienia świata `AccessUserIdentity` |
| Identyfikator sieciowy | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Zniszczone obiekty | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` lub `obj.IsDestroyed()`. Skrypt świata może zmieniać wszystko na scenie własnego świata. |
| Sprawdzanie własności | `Networking.IsOwner(gameObject)` lub `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Brak własności na poziomie pojedynczego obiektu GameObject. W świecie każdy klient samodzielnie wyznacza tego samego gracza zarządzającego stanem, o najniższym identyfikatorze sieciowym (zob. [Zarządzanie wspólnym stanem](networking.md#authority-patterns)). W bieżącym buildzie gry `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza. W propie `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (gracz, który przywołał propa) |
| Przekazanie własności | `Networking.SetOwner(player, gameObject)` | Brak wbudowanego odpowiednika. Jeśli stanem zarządza gracz o najniższym identyfikatorze sieciowym, jego rola jest przekazywana automatycznie w `OnPlayerLeft` po jego wyjściu. |
| Zapis do logu | `Debug.Log(...)` | `Debug.Log(...)`, zapis do pliku `Player.log` gry (zob. [Błędy kompilatora i debugowanie](errors-and-debugging.md#where-the-log-is)) |

Pełne API gracza opisuje [sekcja Player na stronie API CVR](api/cvr-bindings.md#player), a reguły własności i zakresu dostępu przedstawia artykuł [Uprawnienia](permissions.md).

## Funkcje obsługi zdarzeń [#event-callbacks]

| Zdarzenie UdonSharp | Odpowiednik w CVR WASM | Uwagi |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Te same nazwy | WASM udostępnia także `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate` do wykonywania kodu po systemach Unity i CVR (zob. [Kolejność wykonywania](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Te same nazwy | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Inny typ parametru |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Nazwa ma dodatkową końcówkę `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR przekazuje tylko jeden argument, który nie wskazuje kolidera, do którego wszedł gracz. Zdarzenie Unity `OnTriggerEnter(Collider)` nigdy nie występuje dla koliderów gracza. Umieść każdy obszar wyzwalania na osobnym obiekcie GameObject z własnym skryptem (zob. [Zdarzenia graczy](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Bez zmian | Zdarzenie silnika fizyki Unity o identycznym działaniu |
| `OnCollisionEnter(Collision)` | Bez zmian | |
| `OnPickup`, `OnDrop` (VRCPickup) | Brak bezpośredniego odpowiednika | W CVR interakcje obsługują komponenty `CVRPointer` / `CVRInteractable` powiązane ze skryptem przez trwałe wywołania UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Brak odpowiednika | Udon synchronizuje stan automatycznie, a CVR wymaga jawnego wysyłania i odbierania wiadomości przez `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Istnieje zdarzenie `OnInstanceOwnerChange(CVR.Player)`, ale `Networking.GetInstanceOwner()` nie zwraca rzeczywistego gracza w bieżącym buildzie gry, więc powierz zarządzanie stanem graczowi o najniższym identyfikatorze sieciowym i przekaż tę rolę w `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: odczytaj wynik `CVRInput.GetButtonDown(CVRButton.Jump)` w `Update` lub zasubskrybuj `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Brak bezpośredniego odpowiednika | Odczytaj `LocalPlayer.PlayerObject.GetCurrentHeight()` i oblicz różnicę względem poprzedniej wartości |
| `OnStationEntered(VRCPlayerApi)` | Brak bezpośredniego odpowiednika | CVR korzysta z komponentów siedzeń i nie udostępnia wbudowanego API stacji |
| `VRCPlayerApi.IsUserInVR()` | Brak bezpośredniego odpowiednika. `LocalPlayer.GetPlaySpaceOffset()` pozwala w przybliżeniu rozpoznać tryb VR. Gra w trybie desktopowym zawsze zwraca przesunięcie równe zero, a w VR zwraca wartość niezerową, gdy użytkownik przemieści się w przestrzeni gry. W przypadku użytkownika VR stojącego nieruchomo dokładnie na środku obszaru śledzenia wynik również wynosi zero. |

Pełny wykaz zdarzeń CVR zawiera artykuł [Zdarzenia](events.md).

## Komunikacja sieciowa [#networking]

Największe różnice między tymi środowiskami dotyczą komunikacji sieciowej.

### Synchronizacja stanu w Udon [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

Udon sam obsługuje format binarny wiadomości, harmonogram serializacji i synchronizację z graczami, którzy dołączają później. W CVR tę część trzeba zaimplementować samodzielnie.

### Synchronizacja stanu w CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

Skrypt wymaga zaprojektowania protokołu, wyboru SendType i sprawdzania, czy nadawca zarządza wspólnym stanem. Zespół CVR uważa to za zaletę, ponieważ zużycie pasma jest przewidywalne i skrypt nie generuje ukrytego ruchu sieciowego, choć wymaga to napisania większej ilości powtarzalnego kodu. Przykład [Licznika sieciowego](examples/06-networked-counter.md) zawiera pełną implementację, artykuł [BufferReader i BufferWriter](api/buffer-reader-writer.md) omawia pakowanie danych, a [Komunikacja sieciowa](networking.md) opisuje limity i reguły odrzucania wiadomości.

### Model własności [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Zakres własności | Każdy `GameObject` osobno | Brak wbudowanego mechanizmu. Skrypt wyznacza jednego gracza zarządzającego stanem całej instancji |
| Przejęcie własności | `Networking.SetOwner(player, gameObject)` | Niemożliwe. Stanem zarządza gracz o najniższym identyfikatorze sieciowym |
| Zrzeczenie się własności | Automatycznie po rozłączeniu | Automatycznie po rozłączeniu. Gracz o kolejnym najniższym identyfikatorze sieciowym przejmuje rolę w `OnPlayerLeft` |
| Sprawdzanie | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Własna metoda pomocnicza `GetAuthority()` / `IsAuthority()` korzystająca z `Player.GetAllPlayers()` |
| Zdarzenie przekazania roli | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`, z przekazaniem wychodzącego gracza jako osoby do pominięcia |

CVR ma właściciela instancji, ale API skryptów nie pozwala go odczytać w bieżącym buildzie gry. `Networking.GetInstanceOwner()` to funkcja zastępcza, która nie zwraca rzeczywistego gracza, a `OnInstanceOwnerChange` występuje tylko przy zmianie właściciela, więc żadna z tych funkcji nie pozwala wyznaczyć gracza zarządzającego stanem. Sekcja [Zarządzanie wspólnym stanem](networking.md#authority-patterns) opisuje zastępującą je metodę pomocniczą wybierającą gracza o najniższym identyfikatorze sieciowym. Identyfikatory sieciowe są identyczne na wszystkich klientach, ale kolejność elementów `Player.GetAllPlayers()` może być inna, więc nigdy nie przydzielaj ról na podstawie pozycji na liście.

W przypadku propów warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` odpowiada na pytanie, czy prop należy do lokalnego gracza, czyli czy to on go przywołał. W obecnym kliencie kontekst właściciela skryptów avatarów ma wartość `None` (zob. [Uprawnienia](permissions.md)).

### Własne zdarzenia przesyłane między klientami [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Aby wysłać wiadomość tylko do gracza zarządzającego stanem, pobierz go za pomocą własnej metody pomocniczej `GetAuthority()` i przekaż `new short[] { owner.GetNetworkId() }` jako argument `playerIds`.

## Sterowanie [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (działa w U# mimo ograniczeń VRC) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` w porównaniu z `WasButtonDown` pozwala wykryć naciśnięcie (`WasPressedThisFrame` reaguje również na zwolnienie przycisku w obecnym module CCK) |
| Zdarzenia sterowania VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Odczytaj `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` itd. w `Update` |
| Ustawianie sygnału sterowania przez `UdonInputEventArgs.floatValue` | Zapis przez `CVRInput.SetMovement(...)` działa wyłącznie w skryptach świata |

Artykuł [Sterowanie CVR](api/cvr-input.md) opisuje, kiedy wartości sygnałów sterowania są aktualizowane i które skrypty mogą je zapisywać.

## Przechowywanie danych [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Trwały zapis danych świata | Brak wbudowanego mechanizmu, obchodzenie ograniczeń za pomocą URL/VRCString i usług zewnętrznych | `WasmScripting.FileStorage`: tylko skrypty świata, po uzyskaniu zgody gracza, w ramach wybranego przez niego limitu miejsca |
| Trwały zapis danych poszczególnych graczy | Brak wbudowanego mechanizmu | Zapewnia go powyższy mechanizm. Pliki znajdują się na komputerze każdego gracza, więc każdy zapis jest już przypisany do konkretnego gracza |
| Stan w trakcie sesji | Pola `[UdonSynced]` | Zwykłe pola przechowywane osobno przez każdego klienta oraz `Networking.SendMessage` do udostępniania ich wartości |

Mechanizm przechowywania danych w CVR daje dużą przewagę przy trwałym zapisie danych w obrębie danego świata. Zobacz artykuł [Przechowywanie plików](file-storage.md) oraz przykłady [gry typu idle](examples/world/idle.md) i [RPG](examples/world/rpg.md).

## HTTP i zewnętrzne operacje wejścia-wyjścia [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Żądania internetowe | `VRCImageDownloader` / `VRCStringDownloader`, ograniczone funkcjonalnie i do określonych domen | Brak API HTTP dla skryptów w bieżącym buildzie gry. Uprawnienia świata `HttpApiAllowed` i `HttpAllowedDomains` istnieją, ale są jedynie zapisywane. Zob. [Uprawnienia świata](world-permissions.md). |
| Wczytywanie tekstur z adresu URL | `VRCImageDownloader.DownloadImage` | Jeszcze niedostępne. Dołącz tekstury do świata |
| Bezpośredni dostęp do gniazd sieciowych | Niemożliwy | Niemożliwy |

## Funkcje języka [#language-features]

| Funkcja | UdonSharp | CVR WASM |
| --- | --- | --- |
| Typy i metody generyczne (`List<T>`, `Dictionary<K,V>`) | Częściowa obsługa, tylko wbudowane, bez własnych typów i metod generycznych | Pełna obsługa (dzięki NativeAOT) |
| LINQ | Brak obsługi | Pełna obsługa |
| `try` / `catch` / `finally` | Ograniczone lub wyłączone | Pełna obsługa. Przechwytuj `Exception` i odczytuj `e.GetBaseException()`, ponieważ błędy gry i buildy Debug zmieniają typ wyjątku (zob. [Wyjątki w skrypcie](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | Brak obsługi | Kod się kompiluje, ale wszystko działa w jednym wątku, więc operacje nie wykonują się równolegle |
| Własne klasy (poza klasami komponentów skryptów) | Za pomocą `[System.Serializable]`, z dodatkowymi ograniczeniami | Oznacz klasę lub strukturę atrybutem `[System.Serializable]` i modyfikatorem `partial`. Każde pole musi nadawać się do serializacji, w przeciwnym razie CCK pomija cały typ (zob. [Serializacja](serialization.md#your-own-classes-and-structs)). Klasa z atrybutem `[WasmSerialized]` również przechodzi budowanie, lecz Unity wtedy nie wyświetla ani nie zapisuje pola. |
| Interfejsy | Brak obsługi | Obsługiwane |
| Dziedziczenie | Tylko bezpośrednie dziedziczenie po `UdonSharpBehaviour` (bez pośrednich typów abstrakcyjnych) | Dowolny łańcuch dziedziczenia, również z pośrednimi klasami abstrakcyjnymi |
| `struct` | Częściowa obsługa | Pełna obsługa, w tym readonly struct i record struct |
| Delegaty / `Action` / `Func` | Brak obsługi | Obsługiwane |
| Unsafe / wskaźniki | Brak obsługi | Dozwolone. Wskaźniki odnoszą się do własnej pamięci skryptu |
| Refleksja | Emulowana tylko dla `GetProgramVariable` / `SendCustomEvent` | Domyślnie wyłączona. Włącza ją `enableReflection` w `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | Brak obsługi | Pełna obsługa. Wiadomości sieciowe i zawartość plików są przekazywane jako zakresy bajtów |

Jeśli UdonSharp nakłada jakieś ograniczenie, zwykły kod C# najprawdopodobniej zadziała w WASM. Odwrotna sytuacja zdarza się rzadziej.

## Atrybuty [#attributes]

| Atrybut UdonSharp | Odpowiednik w CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Brak odpowiednika. Zaimplementuj komunikację sieciową jawnie |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Nie dotyczy |
| `[FieldChangeCallback("PropertyName")]` | Zaimplementuj własną właściwość dla pola, której metoda zapisu wykonuje dodatkowe operacje |
| `[RecursiveMethod]` | Zbędny, WASM obsługuje zwykłą rekurencję |
| `[SerializeField]` | Działa jak w Unity. Prywatne pole pojawia się w panelu Inspector, a jego wartość trafia do skryptu |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Obsługiwane, ale usuwane z modułu WASM, jeśli w projekcie nie dodano symbolu preprocesora `UNITY_EDITOR_ATTRIBUTES`. Zob. [Dostępne atrybuty](api/available-attributes.md). |
| `[ExternallyVisible]` | Wymagany dla każdej metody wywoływanej przez grę po nazwie, czyli metod trwale przypisanych do UnityEvent (Button.onClick itd.) oraz akcji Method Call komponentu `CVRInteractable`. Metoda musi być publiczna i przyjmować zero argumentów lub jeden typu `int`, `float`, `string`, `bool` albo `Object`. Bez atrybutu wywołanie nie przynosi efektu ani nie zgłasza błędu. Zdarzenia animacji nie mogą wywoływać skryptu bezpośrednio, ponieważ gra usuwa wszystkie takie zdarzenia poza krótką listą wbudowanych. Nadaj zdarzeniu nazwę `CustomTrigger` i dodaj do obiektu z komponentem Animator komponent `CVRInteractable` z akcją On Custom Trigger wykonującą operację Method Call. Gra znajduje funkcje obsługi zdarzeń cyklu życia (`Start`, `Update`, ...) i zdarzeń gry (`OnPlayerJoined`, `OnPlayerLeft`, ...) po nazwie i nie wymaga dla nich atrybutu. Zob. [Wywoływanie skryptów ze zdarzeń Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Typowe sposoby przenoszenia skryptów [#common-porting-patterns]

### Licznik z ręczną synchronizacją [#manual-sync-counter]

Udon:

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR (jeden gracz zarządzający stanem, o najniższym identyfikatorze sieciowym):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

Przykład [Licznika sieciowego](examples/06-networked-counter.md) przedstawia krok po kroku sposób zarządzania wspólnym stanem przez jednego gracza.

### Tablica wyników z listą graczy [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` działa w światach, propach i avatarach. Jeśli skrypt przechowuje listę graczy, aktualizuj ją w odpowiedzi na zdarzenia gry `OnPlayerJoined` / `OnPlayerLeft` zamiast stale odpytywać API.

### Stacje i siedzenia [#station--chair]

Udon udostępnia wbudowane stacje (`VRCStation`), których w CVR nie ma. W CVR stosuje się własne komponenty krzeseł i siedzeń (`CVRSeat` z CCK), powiązane z `WasmBehaviour` przez zdarzenia UnityEvent. Skrypt WASM jedynie nasłuchuje zdarzenia UnityEvent, a za samo zajmowanie miejsca odpowiada komponent siedzenia.

## Funkcje wymagające dostosowania [#things-that-dont-port-cleanly]

| Funkcja Udon | Rozwiązanie w CVR |
| --- | --- |
| Wygładzanie synchronizowanych wartości w Udon | `[UdonSynced(UdonSyncMode.Linear)]` i `Smooth` interpolują synchronizowane liczby zmiennoprzecinkowe. CVR nie ma odpowiednika, więc oblicz interpolację samodzielnie na podstawie lokalnego czasu i odebranego stanu. |
| Obsługa interakcji w VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR korzysta z komponentów CCK `CVRPointer` / `CVRInteractable` powiązanych przez trwałe wywołania UnityEvent. |
| Stacje | Brak wbudowanego odpowiednika w CVR. Użyj komponentów siedzeń z CCK. |
| Zgodność z urządzeniami Quest w VRChat | Skrypty WASM trafiają na wszystkie platformy w identycznej postaci, bez wariantów dla poszczególnych platform. |
| Wczytywanie zasobów z adresu URL | CVR nie udostępnia jeszcze API HTTP dla skryptów, jedynie odpowiednie flagi uprawnień świata. Na razie zastąp pobieranie zasobów dołączeniem ich do pakietu zawartości. |
| `OnPlayerHeldItemPickupDrop` | Brak odpowiednika. |

## Funkcje dostępne w CVR, a niedostępne w Udon [#things-cvr-has-that-udon-doesnt]

| Funkcja | Zastosowanie |
| --- | --- |
| `FileStorage` | Trwały zapis danych osobno dla każdego świata. |
| Szeroki zakres obsługi C# | Typy i metody generyczne, LINQ, operacje asynchroniczne i pełna obsługa try/catch. |
| Zdarzenia o precyzyjnie określonej kolejności wykonania | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` wykonują się po wszystkich systemach Unity i CVR. |
| `BufferWriter` / `BufferReader` | Pakowanie wiadomości sieciowych w zwartym formacie binarnym. |
| API `WorldPermissions` | Uprawnienia zatwierdzane przez gracza osobno dla każdego świata, takie jak dostęp do rzeczywistych identyfikatorów użytkowników, przechowywanie plików i limit miejsca na nie. |
| `CVRInput` z dostępem do zapisu (tylko skrypty świata) | Programowe sterowanie lokalnym graczem. |
| Jeden moduł skryptów dla całej zawartości (zamiast osobnego modułu na komponent) | Komponenty skryptów w świecie mogą bezpośrednio współdzielić stan, bez osobnego programu na każdy komponent. |
| Wartości z panelu Inspector zapisane podczas budowania | Wartości pól z panelu Inspector trafiają do skryptu bez użycia refleksji. |

## Możliwość automatycznej konwersji kodu [#is-a-translation-layer-feasible]

Automatyczna konwersja kodu bezpośrednio z UdonSharp na WASM jest mało praktyczna ze względu na zasadnicze różnice między środowiskami uruchomieniowymi. Mechanizm własności poszczególnych obiektów GameObject z Udon nie ma prostego odpowiednika w WASM, a wybór rozwiązania zależy od tego, czy stanem ma zarządzać jeden gracz (o najniższym identyfikatorze sieciowym), gracz, który przywołał propa, czy też klienci mają współdzielić tę rolę w modelu peer-to-peer. Każde pole `[UdonSynced]` wymaga ustalenia częstotliwości rozsyłania danych, wyboru między przesyłaniem zmian a migawkami stanu i sposobu obsługi graczy dołączających w trakcie sesji. Konwerter nie może samodzielnie podjąć tych decyzji. Ponieważ Udon wyłącza typy i metody generyczne, LINQ oraz try/catch, kod Udon nigdy z nich nie korzysta, a przy przenoszeniu w odwrotnym kierunku istnieje ryzyko błędów.

Praktycznym rozwiązaniem jest ręczne przenoszenie skryptów na podstawie tej strony i towarzyszących jej przykładów. [Przykłady](/wasm/examples/) prezentują rozwiązania znane z Udon (licznik kliknięć, rozgrywka turowa, synchronizacja stanu, przechowywanie plików), a [walidator skryptów](validator.mdx) sygnalizuje najczęstsze pomyłki przy przenoszeniu z UdonSharp, w tym odwołania do właściwości (`player.displayName` zamiast `player.GetUsername()`), wywołania związane z własnością i użycie typów bez powiązań.

## Powiązane artykuły [#related]

[Architektura](architecture.md) przedstawia budowę środowiska uruchomieniowego WASM, a [Uprawnienia](permissions.md) opisują wywołania i obiekty dostępne dla światów, propów i avatarów. Artykuł [Zdarzenia](events.md) zawiera pełny wykaz zdarzeń wraz z sygnaturami, a [Komunikacja sieciowa](networking.md) omawia wysyłanie i odbieranie wiadomości. [Przykłady](/wasm/examples/) zawierają gotowe do wypróbowania rozwiązania typowych potrzeb związanych z rozgrywką, a [Niedostępne API](api/not-exposed.md) wymienia ograniczenia środowiska izolowanego w CVR.
