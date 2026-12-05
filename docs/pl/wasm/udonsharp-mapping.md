---
title: Odpowiedniki UdonSharp w CVR WASM
description: "Ściąga dla twórców z VRChat, którzy przenoszą skrypty do CVR WASM. Obejmuje klasy bazowe, zdarzenia, komunikację sieciową, własność i sterowanie."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

Jeśli znasz VRChat, większość tego, co wiesz o UdonSharp, przyda ci się też w ChilloutVR. UdonSharp kompiluje ograniczony podzbiór C# do kodu bajtowego Udon dla VRChat. CVR WASM obsługuje więcej elementów C#, kompiluje kod do WebAssembly przez NativeAOT i uruchamia go w Wasmtime. W obu przypadkach tworzysz klasę pochodną wspólnej klasy bazowej i masz do dyspozycji API w rodzaju `Player`, zdarzenia graczy, rekwizytów i świata oraz wiadomości sieciowe.

Są dwie ważne różnice. Udon synchronizuje pola automatycznie, a w WASM każdy współdzielony stan przesyłasz samodzielnie w wiadomościach. WASM obsługuje też typy i metody generyczne, LINQ, dziedziczenie, try/catch oraz serializację binarną. W Udon tych możliwości brakuje. W tabelach znajdziesz odpowiedniki, dzięki którym możesz przenosić skrypt po kawałku.

Porównanie opiera się na UdonSharp (https://github.com/vrchat-community/UdonSharp), a po stronie CVR na klasach zastępczych `CVR` i `WasmScripting` (`Assembly-CSharp.dll`) dostarczanych w pakiecie CCK Wasm.

## Architektura w skrócie

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Klasa bazowa | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (klasa musi mieć modyfikator `partial`) |
| Środowisko uruchomieniowe | Maszyna wirtualna Udon (własna, oparta na stosie) | Wasmtime 34 z wywłaszczaniem według epok |
| Zakres języka | Podzbiór C# bez elementów generycznych, LINQ i try/catch, w większości także bez delegatów | Pełny C# przez NativeAOT (elementy generyczne, LINQ, try/catch, async na jednym wątku) |
| Wynik kompilacji | Kod asemblera Udon zapisany w zasobie `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| Liczba skryptów na obiekt | Jeden `UdonSharpBehaviour` na komponent | Jedna maszyna wirtualna na główny obiekt zawartości (awatar, rekwizyt lub świat), wspólna dla wielu skryptów |
| Refleksja | Emulowana przez kod zastępczy generowany przez kompilator | Domyślnie wyłączona (`<IlcDisableReflection>true</IlcDisableReflection>`). Możesz ją włączyć dla projektu |
| Obsługa wątków | Jeden wątek | Jeden wątek (wątki WASM są wyłączone) |

Szczegóły po stronie CVR znajdziesz w artykułach [Architektura](architecture.md), [Cykl życia skryptu](runtime-lifecycle.md) i [Pisanie skryptów](authoring.md).

## Odpowiedniki klas bazowych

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

Łatwo zapomnieć o modyfikatorze `partial`. Klasy pochodne `WasmBehaviour` go wymagają, bo generator kodu źródłowego tworzy drugą część klasy z kodem odpowiedzialnym za serializację (zobacz [Pisanie skryptów](authoring.md#create-a-behaviour)).

## Pojęcia

| Pojęcie | UdonSharp | CVR WASM |
| --- | --- | --- |
| Lokalny gracz | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| Inni gracze | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| Wyświetlana nazwa gracza | `player.displayName` | `player.GetUsername()` |
| Trwały identyfikator użytkownika | `player.userId` (wycofany w wersji publicznej, może się zmieniać między sesjami) | `player.GetUserId()` wymaga uprawnienia świata `AccessUserIdentity` |
| Identyfikator sieciowy | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| Świat / scena | `VRC.SDKBase.Utilities.IsValid(...)` | Scena zawsze ma zakres „Self” z poziomu skryptu świata. Metody odczytu danych świata są w `CVR.World` |
| Czy gracz jest właścicielem? | `Networking.IsOwner(gameObject)` lub `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | Poszczególne obiekty GameObject nie mają właścicieli. W świecie każdy klient sam wybiera tego samego gracza, który ma rozstrzygać o stanie. Jest nim gracz o najniższym identyfikatorze sieciowym (zobacz [Sposoby wyboru klienta rozstrzygającego o stanie](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` w obecnej kompilacji gry nie zwraca żadnego gracza. W rekwizycie użyj `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` (gracz, który przywołał rekwizyt) |
| Przekazanie własności | `Networking.SetOwner(player, gameObject)` | Brak wbudowanego odpowiednika. Jeśli o stanie rozstrzyga gracz o najniższym identyfikatorze sieciowym, po jego wyjściu wywołanie `OnPlayerLeft` powoduje automatyczne przekazanie tej roli. |
| Log | `Debug.Log(...)` | `Debug.Log(...)` (powiązanie zdefiniowane ręcznie w `WasmScripting.Bindings.Manual.DebugLinks`) |

Pełne API gracza znajdziesz w sekcji [Player w funkcjach hosta CVR](api/cvr-bindings.md#player), a reguły własności i zakresu w artykule [Uprawnienia](permissions.md).

## Funkcje obsługi zdarzeń

| Zdarzenie UdonSharp | Odpowiednik w CVR WASM | Uwagi |
| --- | --- | --- |
| `Start`, `Update`, `LateUpdate`, `FixedUpdate` | Te same nazwy | WASM udostępnia też `PostUpdate`, `PostLateUpdate`, `PostFixedUpdate`, które uruchamiają się po systemach Unity i CVR (zobacz [Kolejność wykonywania](events.md#execution-order)) |
| `OnEnable`, `OnDisable`, `OnDestroy` | Te same nazwy | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | Inny typ parametru |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | Zwróć uwagę na końcówkę `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | CVR przekazuje tylko jeden argument, więc nie dowiesz się, którego triggera dotyczy zdarzenie. Jeśli chcesz obsłużyć każdy trigger osobno, użyj zdarzenia Unity `OnTriggerEnter(Collider)` (zobacz [Zdarzenia graczy](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | Tak samo | Zdarzenie fizyki Unity, działa tak samo |
| `OnCollisionEnter(Collision)` | Tak samo | |
| `OnPickup`, `OnDrop` (VRCPickup) | Brak bezpośredniego odpowiednika | W CVR interakcje działają przez `CVRPointer` lub `CVRInteractable` i trwałe wywołania UnityEvent |
| `OnPreSerialization`, `OnDeserialization` | Brak odpowiednika | Udon synchronizuje pola automatycznie. W CVR wysyłasz i odbierasz dane przez `Networking.SendMessage` / `OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | Zdarzenie `OnInstanceOwnerChange(CVR.Player)` istnieje, ale `Networking.GetInstanceOwner()` w obecnej kompilacji gry nie zwraca żadnego gracza. Powierz rozstrzyganie o stanie graczowi z najniższym identyfikatorem sieciowym i przekaż tę rolę w `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | `CVRInput`: odczytaj `CVRInput.GetButtonDown(CVRButton.Jump)` w `Update` albo zasubskrybuj `OnInputReady` |
| `OnAvatarEyeHeightChanged` | Brak bezpośredniego odpowiednika | Odczytaj `LocalPlayer.PlayerObject.GetCurrentHeight()` i samodzielnie oblicz różnicę |
| `OnStationEntered(VRCPlayerApi)` | Brak bezpośredniego odpowiednika | W CVR użyj komponentu siedzenia. Wbudowanego API stacji tu nie ma |
| `VRCPlayerApi.IsUserInVR()` | Brak bezpośredniego powiązania. `LocalPlayer.GetPlaySpaceOffset()` pozwala oszacować, czy gracz używa VR, bo `PlayerSetup.GetPlayerPlaySpaceOffset` zwraca `Vector3.zero`, gdy `isUsingVr == false`. W trybie desktopowym wynik zawsze wynosi zero. W VR wynik przestaje być zerowy, gdy gracz przemieści się w obszarze gry. Nieruchomy gracz VR stojący dokładnie w środku obszaru śledzenia też daje wynik zerowy. |

Pełną listę zdarzeń CVR znajdziesz w artykule [Zdarzenia](events.md).

## Komunikacja sieciowa

Komunikacja sieciowa to obszar, w którym UdonSharp i CVR WASM różnią się najbardziej.

### Synchronizacja stanu w Udon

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

Udon sam ustala format danych przesyłanych przez sieć i moment serializacji. Synchronizuje też stan dla graczy, którzy dołączyli później. W CVR piszesz tę część samodzielnie.

### Synchronizacja stanu w CVR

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

Projektujesz protokół, wybierasz SendType i sprawdzasz, czy nadawca jest graczem wyznaczonym do rozstrzygania o stanie. Zespół CVR uważa to za zaletę, bo zużycie pasma jest przewidywalne i masz kontrolę nad tym, co dzieje się w sieci. Wymaga to jednak więcej kodu. Pełną wersję znajdziesz w przykładzie [Licznik synchronizowany przez sieć](examples/06-networked-counter.md). Sposób pakowania danych opisuje artykuł [BufferReader i BufferWriter](api/buffer-reader-writer.md), a limity i reguły odrzucania wiadomości znajdziesz w artykule [Komunikacja sieciowa](networking.md).

### Model własności

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Poziom własności | Osobno dla każdego `GameObject` | Brak wbudowanej własności. Twój skrypt wybiera gracza, który ma rozstrzygać o stanie całej instancji |
| Przejęcie własności | `Networking.SetOwner(player, gameObject)` | Nie można jej przejąć. O stanie rozstrzyga gracz z najniższym identyfikatorem sieciowym |
| Oddanie własności | Automatycznie po rozłączeniu | Automatycznie po rozłączeniu. W `OnPlayerLeft` rolę przejmuje gracz z kolejnym najniższym identyfikatorem sieciowym |
| Sprawdzanie własności | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | Własna funkcja `GetAuthority()` / `IsAuthority()`, która korzysta z `Player.GetAllPlayers()` |
| Zdarzenie przekazania roli | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`. Przy wyborze następcy pomiń gracza, który wychodzi |

CVR ma właściciela instancji, ale w obecnej kompilacji gry skrypt nie może go odczytać przez API. `Networking.GetInstanceOwner()` to tymczasowa implementacja, która nie zwraca żadnego gracza. Z kolei `OnInstanceOwnerChange` uruchamia się tylko przy zmianie właściciela. Żaden z tych mechanizmów nie nadaje się do wyboru gracza, który ma rozstrzygać o stanie. Funkcję wybierającą gracza o najniższym identyfikatorze sieciowym znajdziesz w sekcji [Sposoby wyboru klienta rozstrzygającego o stanie](networking.md#authority-patterns). Identyfikatory sieciowe są takie same na każdym kliencie, ale kolejność wyników `Player.GetAllPlayers()` może się różnić. Nie przydzielaj ról według pozycji na liście.

Jeśli chcesz sprawdzić, czy rekwizyt jest twój, użyj `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Warunek jest spełniony, jeśli to ty go przywołałeś. W obecnym kliencie skrypty awatarów mają kontekst właściciela `None` (zobacz [Uprawnienia](permissions.md)).

### Własne zdarzenia przesyłane między klientami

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

Jeśli chcesz wysłać wiadomość tylko do gracza, który rozstrzyga o stanie, pobierz go przez własną funkcję `GetAuthority()` i przekaż `new short[] { owner.GetNetworkId() }` jako `playerIds`.

## Sterowanie

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (działa w U#, choć VRC ogranicza użycie) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| Zdarzenia sterowania VRC (`OnInputJump`, `OnInputMoveHorizontal`, ...) | Odczytuj `CVRInput.Movement`, `CVRInput.Look`, `CVRInput.InteractRight` i inne w `Update` |
| Ustawianie sygnału sterowania przez `UdonInputEventArgs.floatValue` | Zapisuj przez `CVRInput.SetMovement(...)`. Zapis działa tylko w skryptach świata |

Artykuł [Sterowanie w CVR](api/cvr-input.md) opisuje podwójne buforowanie pamięci i wskazuje, które skrypty mogą zapisywać sygnały sterowania.

## Zapis danych

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Trwały zapis danych świata | Brak wbudowanego mechanizmu. Obejście polega na użyciu URL/VRCString w połączeniu z zewnętrzną usługą | `WasmScripting.FileStorage`: tylko w skryptach świata, osobny limit dla każdego świata, szyfrowanie na dysku |
| Trwały zapis danych poszczególnych graczy | Brak wbudowanego mechanizmu | Jak wyżej. Podziel dane w pliku zapisu według `Player.GetUserId()` |
| Stan w trakcie sesji | Pola z atrybutem `[UdonSynced]` | `[WasmSerialized]` na polach prywatnych oraz `Networking.SendMessage` do synchronizacji między klientami |

W CVR możesz zapisywać dane na stałe w obrębie jednego świata. Zobacz [Zapis plików](file-storage.md) oraz przykłady [Idle](examples/world/idle.md) i [RPG](examples/world/rpg.md).

## HTTP i zewnętrzne operacje wejścia/wyjścia

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| Żądania sieciowe | `VRCImageDownloader` / `VRCStringDownloader`, z ograniczeniami i tylko dla dozwolonych domen | W tej kompilacji host nie udostępnia funkcji HTTP. Uprawnienia świata `HttpApiAllowed` i `HttpAllowedDomains` są już zapisywane. Zobacz [Uprawnienia światów](world-permissions.md). |
| Wczytywanie tekstur z adresu URL | `VRCImageDownloader.DownloadImage` | Na razie dołącz tekstury do świata |
| Surowe gniazda sieciowe | Niedostępne | Niedostępne |

## Możliwości języka

| Funkcja | UdonSharp | CVR WASM |
| --- | --- | --- |
| Typy i metody generyczne (`List<T>`, `Dictionary<K,V>`) | Częściowa obsługa, tylko wbudowane typy generyczne | Pełna obsługa przez NativeAOT |
| LINQ | Brak obsługi | Pełna obsługa |
| `try` / `catch` / `finally` | Ograniczone lub wyłączone | Pełna obsługa. Wyjątki przechodzą przez granicę WASM z powrotem do hosta |
| `async` / `await` | Brak obsługi | Obsługiwane w C#, ale jednowątkowo. Wznowienie następuje w tym samym wywołaniu |
| Własne klasy poza klasami zachowań | Przez `[System.Serializable]`, zgodnie z określonymi regułami | Przez `[WasmSerialized]` na klasie. Pola podlegają zwykłym regułom serializacji |
| Interfejsy | Brak obsługi | Obsługiwane |
| Dziedziczenie | Tylko bezpośrednio po `UdonSharpBehaviour`, bez pośrednich klas abstrakcyjnych | Dowolny łańcuch dziedziczenia, także z pośrednimi klasami abstrakcyjnymi |
| `struct` | Częściowa obsługa | Pełna obsługa, w tym struktur tylko do odczytu i struktur rekordowych |
| Delegaty / `Action` / `Func` | Brak obsługi | Obsługiwane |
| Kod unsafe i wskaźniki | Brak obsługi | Brak obsługi. WASM blokuje kod unsafe i nie udostępnia surowych wskaźników |
| Refleksja | Emulowana tylko dla `GetProgramVariable` / `SendCustomEvent` | Domyślnie wyłączona (`IlcDisableReflection=true`). Możesz ją włączyć dla projektu |
| `Span<T>` / `ReadOnlySpan<T>` | Brak obsługi | Pełna obsługa. Oba typy są powszechnie używane w piaskownicy |

Jeśli trafisz na ograniczenie w UdonSharp, w WASM prawdopodobnie zadziała zwykły kod C#. W drugą stronę zdarza się to rzadziej.

## Atrybuty

| Atrybut UdonSharp | Odpowiednik w CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | Brak odpowiednika. Synchronizuj wartości przez wiadomości sieciowe |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | Nie dotyczy |
| `[FieldChangeCallback("PropertyName")]` | Dodaj właściwość, której metoda zapisu zmienia pole i wykonuje dodatkowe operacje |
| `[RecursiveMethod]` | Zbędny, bo WASM obsługuje zwykłą rekurencję |
| `[SerializeField]` | Działa tak samo jak w Unity |
| `[HideInInspector]`, `[Header]`, `[Tooltip]`, `[Range]`, `[Space]` | Obsługiwane, ale usuwane z modułu WASM, jeśli nie dodasz symbolu `UNITY_EDITOR_ATTRIBUTES` do definicji projektu. Zobacz [Dostępne atrybuty](api/available-attributes.md). |
| `[ExternallyVisible]` | Wymagany na każdej metodzie, którą host wywołuje po nazwie. Dotyczy to trwałych wywołań UnityEvent (Button.onClick i podobnych), `CVRInteractable` i zdarzeń animacji. Bez atrybutu wywołanie nic nie zrobi i nie zgłosi błędu. Funkcje obsługi zdarzeń cyklu życia (`Start`, `Update`, ...) i zdarzeń gry (`OnPlayerJoined`, `OnPlayerLeft`, ...) są wyszukiwane po nazwach z typu wyliczeniowego i nie wymagają atrybutu. Zobacz [Przepinanie wywołań UnityEvent](unity-events-rewiring.md#externallyvisible-is-required). |

## Typowe sposoby przenoszenia skryptów

### Licznik z ręczną synchronizacją

Wersja Udon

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

Wersja CVR, w której stan ustala jeden gracz o najniższym identyfikatorze sieciowym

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

Pełną wersję CVR do porównania znajdziesz w przykładzie [Licznik synchronizowany przez sieć](examples/06-networked-counter.md).

### Tablica wyników z listą graczy

Wersja Udon

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

Wersja CVR

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

`Player.GetAllPlayers()` działa w światach, rekwizytach i awatarach. Jeśli przechowujesz listę, aktualizuj ją przy zdarzeniach gry `OnPlayerJoined` / `OnPlayerLeft` i unikaj ciągłego odpytywania.

### Stacja / siedzenie

Udon ma wbudowane stacje (`VRCStation`). W CVR użyj komponentu siedzenia z CCK (`CVRSeat`) i połącz go z `WasmBehaviour` przez UnityEvents. Komponent obsługuje samo siadanie, a twój skrypt WASM nasłuchuje UnityEvent.

## Co wymaga przeróbek

| Funkcja Udon | Rozwiązanie w CVR |
| --- | --- |
| Wygładzanie synchronizacji w Udon | `[UdonSynced(UdonSyncMode.Linear)]` i `Smooth` interpolują synchronizowane wartości zmiennoprzecinkowe. W CVR oblicz interpolację samodzielnie na podstawie lokalnego czasu i odebranego stanu. |
| Mechanizm interakcji VRChat (`OnInteract`, `OnPickup`, `OnPickupUseDown`) | CVR korzysta z komponentów CCK `CVRPointer` / `CVRInteractable`, połączonych przez trwałe wywołania UnityEvent. |
| Stacje | CVR nie ma odpowiednika stacji. Użyj komponentów siedzeń z CCK. |
| Zgodność z Questem w VRChat | Na każdą platformę trafia ten sam skrypt WASM. |
| Wczytywanie z adresu URL | CVR ma już flagi uprawnień świata związane z HTTP, ale nie udostępnia jeszcze powiązań HTTP. Na razie dołącz pobierane zasoby do zawartości. |
| `OnPlayerHeldItemPickupDrop` | Brak odpowiednika. |

## Co daje CVR, czego nie ma w Udon

| Funkcja | Do czego służy |
| --- | --- |
| `FileStorage` | Trwały zapis danych osobno dla każdego świata. |
| Szeroka obsługa C# | Typy i metody generyczne, LINQ, async i pełna obsługa try/catch. |
| Zdarzenia z dokładniejszą kontrolą kolejności | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate` wykonują się po wszystkich systemach Unity i CVR. |
| `BufferWriter` / `BufferReader` | Zapisywanie danych wiadomości sieciowych w zwartym formacie binarnym. |
| API `WorldPermissions` | Gracz zatwierdza uprawnienia, takie jak dostęp do tożsamości, HTTP i limit zapisu. |
| `CVRInput` z dostępem do zapisu (tylko skrypty świata) | Programowe sterowanie lokalnym graczem. |
| Jedna maszyna wirtualna na główny obiekt zawartości | Setki skryptów w świecie mogą współdzielić stan bez kosztu utrzymywania osobnej maszyny wirtualnej dla każdego komponentu. |
| Serializacja z kodem generowanym na podstawie źródła | Ma mniejszy narzut niż synchronizacja wykorzystująca refleksję w Udon. |

## Czy da się automatycznie tłumaczyć kod?

Bezpośredni konwerter kodu z UdonSharp na WASM jest mało praktyczny, bo te środowiska uruchomieniowe działają inaczej. Własność poszczególnych obiektów GameObject z Udon nie ma prostego odpowiednika w WASM. Zależnie od potrzeb możesz powierzyć rozstrzyganie o stanie graczowi z najniższym identyfikatorem sieciowym lub graczowi, który przywołał rekwizyt. Możesz też rozdzielić tę rolę między klientów w modelu peer-to-peer. Dla każdego pola `[UdonSynced]` musisz zdecydować, jak często rozsyłać dane, czy wysyłać same zmiany, czy pełny stan, i jak obsłużyć graczy dołączających w trakcie. Konwerter sam tego nie ustali. Udon nie obsługuje elementów generycznych, LINQ ani try/catch, więc kod Udon z nich nie korzysta. Przy przenoszeniu skryptu w drugą stronę te konstrukcje mogą sprawić problemy.

Przenoś kod ręcznie, korzystając z tej strony i przykładów. W [przykładach](/wasm/examples/) znajdziesz rozwiązania znane z Udon, takie jak licznik kliknięć, rozgrywka turowa, synchronizacja stanu i zapis plików. [Walidator skryptów](validator.mdx) wykrywa typowe pomyłki przy przenoszeniu kodu z UdonSharp, takie jak dostęp do niewłaściwej właściwości (`player.displayName` zamiast `player.GetUsername()`), wywołania związane z własnością i użycie typów bez powiązań.

## Zobacz też

Artykuł [Architektura](architecture.md) opisuje budowę środowiska uruchomieniowego WASM. W artykule [Uprawnienia](permissions.md) znajdziesz podział linkerów oraz zasady sprawdzania właściciela i zakresu. Artykuł [Zdarzenia](events.md) zawiera pełną listę zdarzeń z sygnaturami, a [Komunikacja sieciowa](networking.md) opisuje wysyłanie i odbieranie wiadomości. W [przykładach](/wasm/examples/) znajdziesz gotowe do wypróbowania rozwiązania typowych problemów z rozgrywką. Artykuł [Niedostępne API](api/not-exposed.md) opisuje ograniczenia piaskownicy w CVR.
