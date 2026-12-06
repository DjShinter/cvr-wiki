---
title: Przenoszenie skryptów z UdonSharp do CVR WASM
description: "Zestawienie klas bazowych, zdarzeń, komunikacji sieciowej, własności i sterowania dla twórców przenoszących skrypty z VRChat do CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Znaczna część doświadczenia z UdonSharp w VRChat przydaje się także przy pisaniu skryptów dla ChilloutVR. UdonSharp kompiluje ograniczony podzbiór C# do kodu bajtowego Udon dla VRChat. CVR WASM obsługuje więcej konstrukcji C#, kompiluje skrypty do WebAssembly za pomocą NativeAOT i wykonuje wynikowy kod w Wasmtime. Oba środowiska wymagają dziedziczenia po klasie bazowej i udostępniają API na wzór `Player`, zdarzenia graczy, propów i światów oraz wiadomości sieciowe.

Największe różnice dotyczą synchronizacji i obsługi C#. Udon automatycznie synchronizuje pola, podczas gdy w WASM za synchronizację wspólnego stanu odpowiada skrypt, który wymienia wiadomości sieciowe. WASM zapewnia też pełną obsługę typów i metod generycznych, LINQ, swobodnego dziedziczenia, try/catch i serializacji binarnej. Udon nie oferuje tych możliwości. Zestawienia pozwalają przenosić kolejne części skryptu, dobierając odpowiedniki dla każdej z nich.

Podstawą porównania są UdonSharp (https://github.com/vrchat-community/UdonSharp) oraz, po stronie CVR, deklaracje API w klasach `CVR` i `WasmScripting` (`Assembly-CSharp.dll`) z pakietu CCK Wasm.

## Zarys architektury [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Klasa bazowa | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (wymagany modyfikator `partial`) |
| Środowisko uruchomieniowe | Własna maszyna wirtualna Udon, oparta na stosie | Wasmtime 34 z mechanizmem przerywania wykonania na podstawie epok |
| Zakres obsługi C# | Podzbiór C# bez typów i metod generycznych, LINQ i try/catch. Delegaty są niedostępne w większości przypadków | Pełny C# dzięki NativeAOT, w tym typy i metody generyczne, LINQ, try/catch i operacje asynchroniczne wykonywane w jednym wątku |
| Wynik kompilacji | Kod w języku asemblera Udon zapisany w zasobie `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Liczba skryptów na obiekt | Jeden `UdonSharpBehaviour` na komponent | Jedna maszyna wirtualna na obiekt główny zawartości (avatara, propa lub świata), współdzielona przez wiele komponentów skryptów |
| Refleksja | Kompilator emuluje ją za pomocą generowanego kodu zastępczego | Domyślnie wyłączona (`<IlcDisableReflection>true</IlcDisableReflection>`), z możliwością włączenia w ustawieniach projektu |
| Model wątków | Jeden wątek | Jeden wątek, ponieważ wątki WASM są wyłączone |

Działanie tych mechanizmów po stronie CVR opisują artykuły [Architektura](architecture.md), [Cykl życia skryptu](runtime-lifecycle.md) i [Pisanie skryptów](authoring.md).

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

Łatwo pominąć modyfikator `partial`, którego wymagają klasy pochodne `WasmBehaviour`. Dzięki niemu generator kodu źródłowego może dodać drugą część klasy z obsługą serializacji (szczegóły w artykule [Pisanie skryptów](authoring.md#create-a-behaviour)).

## Odpowiedniki podstawowych pojęć [#concepts]

| Pojęcie | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokalny gracz | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Inni gracze | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Wyświetlana nazwa gracza | `player.displayName` | `player.GetUsername()` |
| Trwały identyfikator użytkownika | `player.userId` (przestarzały w wersji publicznej, może się zmieniać między sesjami) | `player.GetUserId()` wymaga przyznania światu uprawnienia `AccessUserIdentity` |
| Identyfikator sieciowy | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Świat i scena | `VRC.SDKBase.Utilities.IsValid(...)` | Dla skryptu świata scena zawsze ma zakres „Self”, a metody odczytu danych świata udostępnia `CVR.World` |
| Sprawdzanie własności | `Networking.IsOwner(gameObject)` lub `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | CVR WASM nie przypisuje właścicieli poszczególnym obiektom GameObject. W świecie każdy klient sam wyznacza tego samego gracza do zarządzania stanem, wybierając osobę o najniższym identyfikatorze sieciowym (szczegóły w sekcji [Zarządzanie wspólnym stanem](networking.md#authority-patterns)). W bieżącym buildzie gry `Networking.GetInstanceOwner()` nie zwraca żadnego gracza. W skrypcie propa warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` jest spełniony na kliencie gracza, który przywołał propa |
| Przekazanie własności | `Networking.SetOwner(player, gameObject)` | Brak wbudowanego odpowiednika. Jeśli stanem zarządza gracz o najniższym identyfikatorze sieciowym, obsługa `OnPlayerLeft` automatycznie przekazuje tę rolę po jego wyjściu |
| Zapis do logu | `Debug.Log(...)` | `Debug.Log(...)` (powiązanie zdefiniowane ręcznie w `WasmScripting.Bindings.Manual.DebugLinks`) |

Pełne API gracza opisuje [sekcja Player w wykazie funkcji hosta CVR](api/cvr-bindings.md#player), a reguły sprawdzania właściciela i zakresu omawia artykuł [Uprawnienia i kontrola dostępu](permissions.md).

## Funkcje obsługi zdarzeń [#event-callbacks]

| Zdarzenie UdonSharp | Odpowiednik w CVR WASM | Uwagi |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Nazwy bez zmian | WASM udostępnia też `PostUpdate`, `PostLateUpdate` i `PostFixedUpdate`, które pozwalają wykonać kod po systemach Unity i CVR (szczegóły w sekcji [Kolejność wykonywania](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Nazwy bez zmian | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Zmienia się typ parametru |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Nazwa w CVR ma końcówkę `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR przekazuje tylko gracza, więc nie wskazuje, którego kolidera w trybie Is Trigger dotyczy zdarzenie. Do obsługi poszczególnych koliderów użyj zdarzenia Unity `OnTriggerEnter(Collider)` (szczegóły w sekcji [Zdarzenia graczy](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Bez zmian | Zdarzenie silnika fizyki Unity o tym samym działaniu |
| `OnCollisionEnter(Collision)` | Bez zmian | |
| `OnPickup`, `OnDrop` (VRCPickup) | Brak bezpośredniego odpowiednika | Interakcje w CVR obsługują komponenty `CVRPointer` lub `CVRInteractable` połączone ze skryptem przez trwałe wywołania UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Brak odpowiednika | Udon synchronizuje stan automatycznie, a w CVR skrypt sam obsługuje wysyłanie i odbiór za pomocą `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | CVR udostępnia zdarzenie `OnInstanceOwnerChange(CVR.Player)`, ale w bieżącym buildzie gry `Networking.GetInstanceOwner()` nie zwraca żadnego gracza. Wyznacz do zarządzania stanem gracza o najniższym identyfikatorze sieciowym i przekaż tę rolę w `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | W API `CVRInput` odczytaj wynik `CVRInput.GetButtonDown(CVRButton.Jump)` w `Update` albo zasubskrybuj zdarzenie `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Brak bezpośredniego odpowiednika | Pobierz bieżącą wysokość przez `LocalPlayer.PlayerObject.GetCurrentHeight()` i oblicz różnicę względem poprzedniej wartości |
| `OnStationEntered(VRCPlayerApi)` | Brak bezpośredniego odpowiednika | CVR korzysta z komponentów siedzeń i nie udostępnia wbudowanego API stacji |
| `VRCPlayerApi.IsUserInVR()` | Brak bezpośredniego powiązania, ale `LocalPlayer.GetPlaySpaceOffset()` pozwala w przybliżeniu rozpoznać tryb VR. Ponieważ `PlayerSetup.GetPlayerPlaySpaceOffset` zwraca `Vector3.zero` przy `isUsingVr == false`, w trybie desktopowym wynik zawsze wynosi zero, a w VR staje się niezerowy po przemieszczeniu się gracza w przestrzeni gry. Jeśli gracz VR stoi nieruchomo dokładnie w środku obszaru śledzenia, wynik również wynosi zero. |

Pełny wykaz zdarzeń CVR zawiera artykuł [Zdarzenia](events.md).

## Komunikacja sieciowa [#networking]

Największa różnica między UdonSharp a CVR WASM dotyczy komunikacji sieciowej.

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

Udon określa format danych przesyłanych przez sieć i moment serializacji oraz synchronizuje stan z graczami, którzy dołączają w trakcie sesji. W CVR za każdy z tych mechanizmów odpowiada kod skryptu.

### Synchronizacja stanu w CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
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

Implementacja wymaga zaprojektowania protokołu, wyboru wartości SendType i sprawdzenia, czy nadawca jest graczem zarządzającym stanem. Zespół CVR uważa to za zaletę, ponieważ zużycie pasma można przewidzieć, a ruch sieciowy wynika z operacji jawnie zapisanych w skrypcie. Takie rozwiązanie wymaga jednak więcej kodu pomocniczego. Przykład [Licznik sieciowy](examples/06-networked-counter.md) zawiera kompletną implementację. Artykuł [BufferReader i BufferWriter](api/buffer-reader-writer.md) opisuje pakowanie danych, a [Komunikacja sieciowa](networking.md) podaje limity i warunki odrzucania wiadomości.

### Model własności [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Zakres własności | Osobno dla każdego obiektu `GameObject` | Brak wbudowanego mechanizmu. Skrypt wyznacza jednego gracza do zarządzania stanem całej instancji |
| Przejęcie własności | `Networking.SetOwner(player, gameObject)` | Roli nie można przejąć, ponieważ przypada ona graczowi o najniższym identyfikatorze sieciowym |
| Utrata własności | Wraz z rozłączeniem, bez dodatkowego wywołania | Wraz z rozłączeniem. W `OnPlayerLeft` rolę przejmuje gracz o kolejnym najniższym identyfikatorze sieciowym |
| Sprawdzanie własności | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Funkcja pomocnicza skryptu `GetAuthority()` / `IsAuthority()`, która korzysta z `Player.GetAllPlayers()` |
| Zdarzenie przekazania roli | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | W obsłudze `OnPlayerLeft(Player player)` przekaż wychodzącego gracza jako osobę, którą należy pominąć przy wyborze następcy |

Instancja CVR ma właściciela, ale w bieżącym buildzie gry API nie pozwala skryptowi go odczytać. Metoda `Networking.GetInstanceOwner()` ma pustą implementację i nie zwraca żadnego gracza, a zdarzenie `OnInstanceOwnerChange` występuje tylko przy zmianie właściciela. Żaden z tych mechanizmów nie nadaje się więc do wyboru gracza zarządzającego stanem. Sekcja [Zarządzanie wspólnym stanem](networking.md#authority-patterns) opisuje funkcję pomocniczą, która zamiast nich wybiera gracza o najniższym identyfikatorze sieciowym. Identyfikatory są takie same na wszystkich klientach, lecz `Player.GetAllPlayers()` może zwracać graczy w różnej kolejności. Nigdy nie przydzielaj ról na podstawie pozycji na liście.

Aby ustalić, czy prop należy do lokalnego gracza, sprawdź warunek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, który jest spełniony, gdy ten gracz przywołał propa. W bieżącej wersji klienta skrypty avatarów otrzymują kontekst właściciela `None` (szczegóły w artykule [Uprawnienia i kontrola dostępu](permissions.md)).

### Własne zdarzenia między klientami [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

Aby wysłać wiadomość wyłącznie do gracza zarządzającego stanem, pobierz go za pomocą funkcji pomocniczej `GetAuthority()` i przekaż `new short[] { owner.GetNetworkId() }` jako argument `playerIds`.

## Sterowanie [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (działa w U# mimo ograniczeń VRChat) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Zdarzenia sterowania w VRChat (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Odczytuj sygnały takie jak `CVRInput.Movement`, `CVRInput.Look` i `CVRInput.InteractRight` w metodzie `Update` |
| Zapis sygnału sterowania przez `UdonInputEventArgs.floatValue` | Zapisuj sygnał za pomocą `CVRInput.SetMovement(...)`. Zmiana ma skutek tylko w skrypcie świata |

Artykuł [Sterowanie w CVR](api/cvr-input.md) wyjaśnia, jak działa model pamięci z podwójnym buforowaniem i które skrypty mogą zapisywać sygnały sterowania.

## Przechowywanie danych [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Trwały zapis danych świata | Brak wbudowanego mechanizmu. Obejściem jest użycie URL lub VRCString w połączeniu z zewnętrzną usługą | `WasmScripting.FileStorage` działa tylko w skryptach świata. Każdy świat ma własny limit miejsca, a dane na dysku są zaszyfrowane |
| Trwały zapis danych osobno dla każdego gracza | Brak wbudowanego mechanizmu | Obowiązują te same zasady co przy zapisie danych świata. W pliku zapisu rozdziel dane według identyfikatora zwracanego przez `Player.GetUserId()` |
| Stan podczas sesji | Pola z atrybutem `[UdonSynced]` | Atrybut `[WasmSerialized]` na polach prywatnych oraz `Networking.SendMessage` do synchronizacji między klientami |

Zaletą mechanizmu CVR jest trwały zapis danych w obrębie jednego świata. Jego działanie opisuje artykuł [Przechowywanie plików](file-storage.md), a zastosowanie pokazują przykłady [Idle](examples/world/idle.md) i [RPG](examples/world/rpg.md).

## HTTP i zewnętrzne operacje wejścia i wyjścia [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Żądania sieciowe | `VRCImageDownloader` / `VRCStringDownloader`, z ograniczeniami i wyłącznie dla dozwolonych domen | Bieżący build nie udostępnia funkcji hosta do obsługi HTTP, choć zapisuje już uprawnienia świata `HttpApiAllowed` i `HttpAllowedDomains`. Szczegóły w artykule [Uprawnienia świata](world-permissions.md). |
| Wczytywanie tekstur z adresu URL | `VRCImageDownloader.DownloadImage` | Funkcja jeszcze niedostępna. Na razie dołącz tekstury do świata |
| Surowe gniazda sieciowe | Niedostępne | Niedostępne |

## Zakres obsługi C# [#language-features]

| Funkcja | UdonSharp | CVR WASM |
| --- | --- | --- |
| Typy i metody generyczne (`List<T>`, `Dictionary<K,V>`) | Obsługa częściowa, tylko elementy wbudowane, bez możliwości definiowania własnych | Pełna obsługa dzięki NativeAOT |
| LINQ | Brak obsługi | Pełna obsługa |
| `try` / `catch` / `finally` | Obsługa ograniczona lub wyłączona | Pełna obsługa, w tym przekazywanie wyjątków z modułu WASM z powrotem do hosta |
| `async` / `await` | Brak obsługi | C# obsługuje te konstrukcje w jednym wątku, a wznowienie następuje w ramach tego samego wywołania |
| Własne klasy inne niż klasy komponentów skryptów | Atrybut `[System.Serializable]` z dodatkowymi regułami | Atrybut `[WasmSerialized]` na klasie, ze standardowymi regułami serializacji pól |
| Interfejsy | Brak obsługi | Dostępne |
| Dziedziczenie | Wyłącznie bezpośrednio po `UdonSharpBehaviour`, bez pośrednich klas abstrakcyjnych | Dowolny łańcuch dziedziczenia, także z pośrednimi klasami abstrakcyjnymi |
| `struct` | Obsługa częściowa | Pełna obsługa, łącznie ze strukturami tylko do odczytu i strukturami rekordowymi |
| Delegaty / `Action` / `Func` | Brak obsługi | Dostępne |
| Kod unsafe i wskaźniki | Brak obsługi | Brak obsługi, ponieważ WASM blokuje kod unsafe i nie udostępnia surowych wskaźników |
| Refleksja | Emulowana wyłącznie na potrzeby `GetProgramVariable` / `SendCustomEvent` | Domyślnie wyłączona (`IlcDisableReflection=true`), z możliwością włączenia w ustawieniach projektu |
| `Span<T>` / `ReadOnlySpan<T>` | Brak obsługi | Pełna obsługa. Oba typy są powszechnie stosowane w środowisku izolowanym |

Kod w standardowym C#, który w UdonSharp napotyka ograniczenia, zwykle działa w WASM. Odwrotna sytuacja zdarza się rzadziej.

## Atrybuty [#attributes]

| Atrybut UdonSharp | Odpowiednik w CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Brak odpowiednika. Przesyłaj wartości jawnie w wiadomościach sieciowych |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Nie dotyczy |
| `[FieldChangeCallback("PropertyName")]` | Udostępnij pole przez właściwość, której metoda zapisu przypisuje wartość do pola i wykonuje dodatkowe operacje |
| `[RecursiveMethod]` | Atrybut jest zbędny, ponieważ WASM obsługuje zwykłą rekurencję |
| `[SerializeField]` | Zachowuje się tak samo jak w Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Atrybuty są obsługiwane, lecz pozostają w module WASM tylko wtedy, gdy projekt definiuje symbol preprocesora `UNITY_EDITOR_ATTRIBUTES`. Szczegóły w artykule [Dostępne atrybuty](api/available-attributes.md). |
| `[ExternallyVisible]` | Wymagany dla każdej metody wywoływanej przez hosta po nazwie. Dotyczy to metod trwale przypisanych do UnityEvent (Button.onClick i podobnych) oraz metod uruchamianych przez `CVRInteractable` lub zdarzenia animacji. Bez tego atrybutu wywołanie nie przynosi efektu ani nie zgłasza błędu. Funkcje obsługi zdarzeń cyklu życia (`Start`, `Update`, ...) i zdarzeń gry (`OnPlayerJoined`, `OnPlayerLeft`, ...) nie potrzebują atrybutu, ponieważ mechanizm wyszukuje je według nazw z typu wyliczeniowego. Szczegóły w artykule [Przepinanie zdarzeń Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## Przykłady przenoszenia skryptów [#common-porting-patterns]

### Licznik z ręczną synchronizacją [#manual-sync-counter]

Implementacja w Udon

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

Implementacja w CVR, w której stanem zarządza jeden gracz o najniższym identyfikatorze sieciowym

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

Przykład [Licznik sieciowy](examples/06-networked-counter.md) zawiera pełną implementację w CVR do porównania z wersją Udon.

### Tablica wyników z listą graczy [#player-list-scoreboard]

Implementacja w Udon

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Implementacja w CVR

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

Z `Player.GetAllPlayers()` można korzystać w światach, propach i avatarach. Jeśli skrypt przechowuje listę graczy, aktualizuj ją w odpowiedzi na zdarzenia gry `OnPlayerJoined` / `OnPlayerLeft`, zamiast stale odpytywać API.

### Stacje i siedzenia [#station--chair]

Udon udostępnia wbudowane stacje (`VRCStation`), dla których w CVR nie ma bezpośredniego odpowiednika. Użyj komponentu siedzenia z CCK (`CVRSeat`) i połącz go z `WasmBehaviour` przez zdarzenia UnityEvent. Komponent siedzenia obsługuje zajmowanie miejsca, a skrypt WASM tylko nasłuchuje zdarzenia UnityEvent.

## Funkcje wymagające dostosowania [#things-that-dont-port-cleanly]

| Funkcja Udon | Rozwiązanie w CVR |
| --- | --- |
| Wygładzanie synchronizowanych wartości w Udon | `[UdonSynced(UdonSyncMode.Linear)]` i `Smooth` interpolują synchronizowane wartości zmiennoprzecinkowe. CVR nie ma odpowiednika tego mechanizmu, więc oblicz interpolację w skrypcie na podstawie lokalnego czasu i odebranego stanu. |
| Obsługa interakcji w VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | Interakcje w CVR obsługują komponenty CCK `CVRPointer` / `CVRInteractable` połączone ze skryptem przez trwałe wywołania UnityEvent. |
| Stacje | CVR nie udostępnia wbudowanej obsługi stacji. Użyj komponentów siedzeń z CCK. |
| Zgodność z urządzeniami Quest w VRChat | Skrypty WASM trafiają na wszystkie platformy w tej samej postaci, bez osobnych wariantów. |
| Wczytywanie zasobów z adresu URL | CVR ma flagi uprawnień świata związane z HTTP, ale nie udostępnia jeszcze powiązań HTTP. Na razie dołącz zasoby do pakietu zawartości, aby skrypt nie musiał ich pobierać. |
| `OnPlayerHeldItemPickupDrop` | Brak odpowiednika. |

## Funkcje dostępne tylko w CVR [#things-cvr-has-that-udon-doesnt]

| Funkcja | Zastosowanie |
| --- | --- |
| `FileStorage` | Trwały zapis danych osobno dla każdego świata. |
| Szerszy zakres obsługi C# | Typy i metody generyczne, LINQ, operacje asynchroniczne i pełna obsługa try/catch. |
| Zdarzenia pozwalające precyzyjniej ustalić kolejność wykonania | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` uruchamiają kod po wykonaniu wszystkich systemów Unity i CVR. |
| `BufferWriter` / `BufferReader` | Pakowanie danych wiadomości sieciowych w zwartym formacie binarnym. |
| API `WorldPermissions` | Użytkownik zatwierdza dodatkowe uprawnienia, takie jak dostęp do identyfikatora użytkownika, dostęp do HTTP i limit miejsca na pliki. |
| `CVRInput` z dostępem do zapisu (tylko w skryptach świata) | Programowe ustawianie sygnałów sterowania lokalnego gracza. |
| Jedna maszyna wirtualna na obiekt główny zawartości | Setki współpracujących komponentów skryptów w świecie mogą dzielić stan bez narzutu utrzymywania osobnej maszyny wirtualnej dla każdego komponentu. |
| Serializacja obsługiwana przez generator kodu źródłowego | Mniejszy narzut niż w przypadku synchronizacji wykorzystującej refleksję w Udon. |

## Możliwości automatycznej konwersji kodu [#is-a-translation-layer-feasible]

Bezpośrednia konwersja kodu z UdonSharp na WASM jest mało praktyczna, ponieważ oba środowiska uruchomieniowe różnią się pod względem podstawowych mechanizmów. Własność poszczególnych obiektów GameObject w Udon nie ma prostego odpowiednika w WASM. Dobór rozwiązania zależy od tego, czy stanem ma zarządzać gracz o najniższym identyfikatorze sieciowym, gracz, który przywołał propa, czy też klienci mają dzielić tę rolę w modelu peer-to-peer. W przypadku każdego pola `[UdonSynced]` trzeba określić, jak często rozsyłać dane, czy wysyłać pojedyncze zmiany, czy migawki stanu i jak obsłużyć graczy dołączających w trakcie sesji. Konwerter nie może rozstrzygnąć tych kwestii samodzielnie. Kod Udon nie korzysta z typów i metod generycznych, LINQ ani try/catch, ponieważ środowisko ich nie obsługuje. Użycie tych konstrukcji może więc spowodować błędy przy przenoszeniu skryptu w odwrotnym kierunku.

Przenoś skrypty ręcznie, korzystając z powyższych zestawień i [przykładów](/wasm/examples/), które pokazują rozwiązania znane z Udon, w tym licznik kliknięć, rozgrywkę turową, synchronizację stanu i przechowywanie plików. [Walidator skryptów](validator.mdx) wykrywa typowe błędy przy przenoszeniu z UdonSharp, między innymi odwołania do niewłaściwej właściwości (`player.displayName` zamiast `player.GetUsername()`), wywołania związane z własnością oraz użycie typów bez powiązań.

## Powiązane artykuły [#related]

[Architektura](architecture.md) opisuje budowę środowiska uruchomieniowego WASM, a [Uprawnienia i kontrola dostępu](permissions.md) omawiają podział linkerów oraz sprawdzanie właściciela i zakresu. Artykuł [Zdarzenia](events.md) zawiera pełny wykaz zdarzeń wraz z sygnaturami, a [Komunikacja sieciowa](networking.md) wyjaśnia, jak wysyłać i odbierać wiadomości. Artykuł z [przykładowymi skryptami](/wasm/examples/) zawiera gotowe do wypróbowania rozwiązania często potrzebne podczas tworzenia rozgrywki, a [Niedostępne API](api/not-exposed.md) wymienia ograniczenia środowiska izolowanego w CVR.
