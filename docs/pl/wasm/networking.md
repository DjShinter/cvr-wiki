---
title: Komunikacja sieciowa
description: Przesyłanie danych w postaci bajtów między kopiami skryptu WASM w ChilloutVR, grupowanie wiadomości przez grę, limity wysyłania i przyczyny odrzucania wiadomości.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Skrypt używa `Networking.SendMessage`, aby przesłać dane do swoich kopii działających na innych klientach. Wywołanie umieszcza dane w kolejce w postaci bajtów i kieruje je do wszystkich pozostałych graczy albo do graczy o podanych identyfikatorach sieciowych. W każdym kroku sieciowym CVR grupuje zawartość kolejki danej maszyny wirtualnej w wiadomości sieciowe modów. Każda maszyna wirtualna może stale wysyłać 8 KB/s i chwilowo wysłać do 32 KB, a jej kolejka mieści 256 KB. W pojedynczej wiadomości mieści się do 8113 bajtów danych.

Oba linkery udostępniają ten interfejs, więc mogą z niego korzystać skrypty światów, propów i avatarów. W bieżącym buildzie gry wiadomości wysłane z kopii avatara na kliencie gracza, który go używa, nie docierają jednak do pozostałych kopii. Przyczynę opisuje [sekcja o grupowaniu i wysyłaniu wiadomości z kolejki](#batching-and-flushing).

## API modułu WASM [#guest-api]

Interfejs modułu WASM to `WasmScripting.Networking` (`WasmScripting.Networking`).

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static Player GetInstanceOwner();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
```

Do pakowania danych wiadomości zwykle służą narzędzia opisane na stronie [BufferWriter i BufferReader](api/buffer-reader-writer.md).

## Importy hosta [#host-imports]

W module `CVR` poniższe importy udostępnia `NetworkingBindings`. Żaden z nich nie wywołuje `CheckAccess`.

| Import | Sygnatura | Uwagi |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` to tablica identyfikatorów sieciowych typu `short`. Długość 0 oznacza wysyłkę do wszystkich pozostałych graczy |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Zobacz [Limity rozmiaru i wysyłania](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | W tej kompilacji funkcja zwraca surowy uchwyt `0`, więc gość dostaje obiekt opakowujący `Player`, który nie wskazuje żadnego gracza. Działające rozwiązanie opisuje sekcja [Kto może zmieniać wspólny stan](#authority-patterns) |
| `Networking_get_Ping_1` | `() -> i32` | Ping połączenia z serwerem gry w milisekundach |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | W tej kompilacji zwraca 0 |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Bieżący czas uniksowy w milisekundach pomniejszony o czas uruchomienia serwera. W tej kompilacji zwraca więc bieżący czas |

Flagę `loopback` obsługuje sam moduł WASM, więc jej wartość nigdy nie trafia do hosta.

## Tryby dostarczania [#delivery-modes]

Dostępne tryby dostarczania określa typ wyliczeniowy `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Host rozróżnia tylko dwa przypadki. W trybie `Reliable` wysyła wiadomości z gwarancją dostarczenia, a w obu pozostałych trybach bez tej gwarancji. Do odrębnych zdarzeń, takich jak ukończenie okrążenia czy naciśnięcie przycisku, użyj `Reliable`, a do częstych aktualizacji stanu, w których liczy się tylko najnowsza wartość, wybierz `Unreliable`. Jeśli kolejność wiadomości przesyłanych bez gwarancji dostarczenia ma znaczenie, dyjny.

## Wysyłanie wiadomości [#sending]

`WasmNetworkManager.SendMessage` odrzuca wiadomość bez zgłaszania błędu, gdy klient nie może w danej chwili wysyłać (`TempNetworkManager.CanSendMessage()` zwraca fałsz), gdy dane wraz z 15 bajtami nagłówków przekraczają 8128 bajtów lub gdy dodanie wiadomości zwiększyłoby rozmiar kolejki maszyny wirtualnej ponad 262144 bajty. Wiadomość przepada również wtedy, gdy podano listę adresatów, ale nadawca nie rozpoznaje na niej identyfikatora żadnego innego gracza.

Gra usuwa z listy adresatów identyfikator klienta wysyłającego wiadomość. Gdy lista obejmuje ponad 28 graczy, dzieli ją na części i umieszcza w kolejce osobną kopię wiadomości dla każdej części.

## Grupowanie i wysyłanie wiadomości z kolejki [#batching-and-flushing]

`FlushMessages` działa w fazie `Initialization` głównej pętli Unity i wykonuje po kolei następujące operacje dla każdej maszyny wirtualnej.

1. Obniża stan licznika wysłanych bajtów o 8192 bajty na sekundę.
2. Czeka, aż od poprzedniej wysyłki upłynie `1 / MetaPort.SystemTickRate` sekundy.
3. Opróżnia całą kolejkę, jeśli klient nie może wysłać wiadomości.
4. Łączy kolejne wiadomości o tych samych adresatach, jeśli wszystkie mają być dostarczone na tych samych zasadach (z gwarancją dostarczenia albo bez niej). Partia mieści do 8128 bajtów, w tym 11 bajtów nagłówka partii i po 4 bajty nagłówka na wiadomość.
5. Odkłada wysyłkę partii i kończy obsługę kolejki w tym kroku sieciowym, jeśli po doliczeniu jej rozmiaru licznik przekroczyłby 32768 bajtów.

Każda partia zawiera `NetworkId` maszyny wirtualnej, dzięki któremu inni klienci kierują ją wyłącznie do maszyny o tym samym identyfikatorze. Identyfikator powstaje jako skrót nazwy obiektu głównego zawartości (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` w `Assembly-CSharp.dll`). W przypadku światów i propów nazwa tego obiektu jest identyczna na wszystkich klientach, więc ich kopie otrzymują ten sam identyfikator.

W bieżącym buildzie gry kopia avatara u gracza, który z niego korzysta, otrzymuje inny identyfikator niż wszystkie pozostałe kopie. Za obiekt główny avatara służy obiekt gracza, pod którym avatar znajduje się w hierarchii. Na klientach innych graczy obiekt ten nosi nazwę odpowiadającą identyfikatorowi użytkownika, a na kliencie gracza używającego avatara nazywa się `_PLAYERLOCAL`. Zanim gra wczyta avatar, tag obiektu zmienia się z `Player` na `LocalPlayer`, dlatego gra pomija gałąź kodu, która korzysta z identyfikatora użytkownika.

Wiadomość wysłana z lokalnej kopii nie dociera do pozostałych kopii tego avatara. Klient odbiorcy ją odrzuca albo przekazuje skryptowi avatara, którego używa sam odbiorca, jeśli taki skrypt istnieje. Wiadomości kierowane do lokalnej kopdocierają, ale kopie tego samego avatara na klientach dwóch innych graczy mają wspólny identyfikator i mogą się ze sobą komunikować. Jeśli logika avatara wymaga komunikacji sieciowej, umieść ją w dołączonym propie, jak w przykładzie [Przełącznik akcesorium](/wasm/examples/avatar/accessory-toggle/).

## Odbiór wiadomości [#receiving]

Klient odbiorcy wyszukuje maszynę wirtualną na podstawie `NetworkId` i ustala, który obiekt typu `Player` reprezentuje nadawcę. Dla każdej wiadomości wywołuje raz eksportowaną przez moduł WASM funkcję `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`. Funkcja ta wyzwala w module zdarzenie `Networking.OnReceiveMessage`.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Klient odbiorcy pomija wiadomości od graczy, których jeszcze nie rozpoznaje.

## Limity rozmiaru i wysyłania [#size-budget]

Wartości limitów określają stałe zdefiniowane w `WasmNetworkManager`.

| Stała | Wartość | Znaczenie |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Stałe tempo wysyłania na maszynę wirtualną, w bajtach na sekundę |
| `MaxBytesSendSpike` | 32768 | Górna granica licznika wysłanych bajtów |
| `MaxBytesQueued` | 262144 | Maksymalna pojemność kolejki na maszynę wirtualną |
| `MaxBatchBytes` | 8128 | Maksymalny rozmiar partii. Dane pojedynczej wiadomości mogą mieć najwyżej 8113 bajtów |

`WillMessageBeDropped(size)` zwraca prawdę, jeśli dodanie wiadomości przepełniłoby kolejkę lub jeśli `size + 15 > 8128`. Funkcja nie uwzględnia licznika wysłanych bajtów, od którego zależy chwiltopień wykorzystania tego limitu sprawdzaj przez `NetworkCloggedPercentage()` i ograniczaj wysyłanie, dopóki wynik jest wysoki. Wynik może przekroczyć 1, ponieważ funkcja nie ogranicza go do tej wartości.

Przy częstych aktualizacjach wysyłaj krótkie wiadomości bez gwarancji dostarczenia, a dane większe niż około 8 KB dziel na oznaczone fragmenty, aby odbiorca mógł je złożyć w całość. Gdy wynik `NetworkCloggedPercentage()` rośnie, pomijaj aktualizacje, które nie są konieczne.

## Adresowanie wiadomości [#addressing]

Adresata wskazuje identyfikator sieciowy typu `short`, który zwraca `Player.GetNetworkId()`. Listę graczy zwraca `Player.GetAllPlayers()` lub `Player.GetRemotePlayers()`. Gdy lista identyfikatorów jest pusta lub ma wartość null, gra rozsyła wiadomość do wszystkich pozostałych graczy w instancji. Nadawca otrzymuje własną wiadomość tylko po przekazaniu `loopback: true`.

## Zarządzanie wspólnym stanem [#authority-patterns]

W najprostszym wariancie wspólny stan zapisuje jeden wyznaczony gracz, a pozostali mogą go tylko odczytać. W świecie tę rolę naturalnie przejąłby właściciel instancji, ale w bieżącym buildzie gry `Networking.GetInstanceOwner()` ma jedynie tymczasową implementację. Funkcja hosta w `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) zwraca bezpośrednio uchwyt `0`, więc obiekt opakowujący typu `Player`, który otrzymuje moduł WASM, nie wskazuje rzeczywistego gracza, a wyrażenie `GetInstanceOwner() == LocalPlayer.PlayerObject` ma wartość fałszywą na każdym kliencie. Zdarzenie `OnInstanceOwnerChange` występuje wyłącznie przy zmianie właściciela, więc do pierwszej zmiany skrypt nie otrzymuje informacji o tym, kto nim jest.

Każdy klient może samodzielnie wyznaczyć tego samego gracza do zarządzania stanem. `Player.GetAllPlayers()` zwraca gracza lokalnego i pozostałych graczy, a ponieważ identyfikatory sieciowe nadaje serwer, na każdym kliencie mają one te same wartości. Wystarczy więc, aby każdy klient wybrał gracza o najniższym identyfikatorze sieciowym. Wybór będzie wszędzie taki sam, bez wymiany wiadomości.

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }
```

Zapisuj stan lokalnie tylko wtedy, gdy `IsAuthority()` zwraca prawdę, a przy odbiorze przyjmuj stan wyłącznie, gdy `sender == GetAuthority()`. W obsłudze `OnPlayerJoined` gracz zarządzający stanem wysyła aktualny stan osobie, która właśnie dołączyła. W `OnPlayerLeft` odchodzący gracz może jeszcze występować w wyniku `GetAllPlayers()`, więc przekaż go jako argument `ignore`. Jeśli zarządzał stanem, sprawdzenie od razu wskaże gracza o najniższym identyfikatorze spośród pozostałych.ześle stan ze swojej kopii, dzięki czemu wszyscy gracze nadal będą mieli ten sam stan.

`GetAllPlayers()` zwraca graczy w różnej kolejności na poszczególnych klientach, więc przy przydzielaniu ról, na przykład przy podziale na drużyny lub ustalaniu kolejności tur, zawsze sortuj lub porównuj graczy według identyfikatorów sieciowych. Pełny wzorzec stosują przykłady [Licznik sieciowy](examples/06-networked-counter.md), [Gra turowa](examples/world/turn-based.md) i [Sieciowe RPG](examples/world/networked-rpg.md).

W przypadku propa nie trzeba wybierać gracza, bo jego naturalnym właścicielem jest gracz, który go przywołał. Ustal, czy to gracz lokalny, za pomocą `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, a przy odbiorze porównaj nadawcę z graczem zwróconym przez `Prop.GetCurrentProp().GetSpawner()`.

W drugim wariancie każdy gracz zapisuje wyłącznie swój stan. Taki zapis ma niski koszt, ale wynik może zależeć od kolejności operacji, więc dodaj znacznik czasu lub numer sekwencyjny. W trzecim wariancie skrypty wysyłają poszczególne akcje z gwarancją dostarczenia, a każdy klient wykonuje je lokalnie.

Niezależnie od wybranego wariantu skrypty propów i avatarów działają na każdym kliencie, który wczytał daną zawartość. Jeśli w propie wiadomości ma wysyłać wyłącznie gracz, który go przywołał, sprawdź w skrypcie `WasmUtils.GetOwnerContext()`. W skrypcie avatara ta metoda zwraca w bieżącym buildzie gry `None`, więc porównaj wynik `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`.

## Komunikacja sieciowa propów [#props]

W bieżącym buildzie gry komunikacja sieciowa propów przebiega tak samo jak w światach. Maszyny wirtualne korzystają z tego samego kodu `WasmScripting.WasmNetworkManager` i tych samych stałych. Ponieważ żaden z importów sieciowych nie sprawdza dostępu, wiadomości może wysyłać zarówno kopia propa na kliencie gracza, który go przywołał, jak i kopie na klientach pozostałych graczy.

| Pytanie | Odpowiedź dla bieżącej kompilacji gry |
| --- | --- |
| Limity | Osobne dla każdej maszyny wirtualnej, czyli każdej wczytanej instancji rekwizytu. Stałe tempo to 8192 bajty na sekundę, chwilowy limit to 32768 bajtów, kolejka mieści 262144 bajty, a jedna wiadomość 8113 bajtów |
| Kto odbiera | Kopie tej samej instancji rekwizytu na innych klientach. Partia przenosi `NetworkId` maszyny wirtualnej, czyli skrót nazwy głównego obiektu zawartości |
| Gracze, którzy dołączają później | Host nie przechowuje historii. Później wczytana kopia dostaje tylko wiadomości wysłane po jej wczytaniu. W `Start` poproś gracza, który przywołał rekwizyt, o aktualny stan |
| Przesuwanie rekwizytu | Gra synchronizuje rekwizyty osobnym mechanizmem, poza `WasmNetworkManager` i jego limitami. Nie wiadomo, czy obejmuje to główny obiekt przesuwany wyłącznie przez skrypt. Twórcy zgłaszają, że synchronizacja działa, jeśli na kliencie gracza, który przywołał rekwizyt, działa na nim też `CVRParameterStream`. Sprawdź to u siebie przed użyciem |
| Odrzucanie bez błędu | `SendMessage` kończy się bez błędu, gdy klient nie może wysyłać, wiadomość przekracza 8113 bajtów, kolejka przekroczyłaby 262144 bajty albo lista zawiera wyłącznie twój identyfikator lub nieznane identyfikatory. Rozłączenie czyści kolejkę |

Ponieważ każda kopia propa może wysyłać wiadomości, uzależnij wysłanie wiadomości ustalającej wspólny stan od warunku `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Przy odbiorze porównuj nadawcę z graczem zwróconym przez `Prop.GetCurrentProp().GetSpawner()`. Przykład [Rzut kością](examples/prop/dice-roller.md) wykorzystuje oba sprawdzenia.

## Źródła [#source]

| Źródło | Zakres |
| --- | --- |
| `NetworkingBindings` | Importy hosta |
| `WasmNetworkManager` | Kolejka, grupowanie, limity i odbieranie |
| `SendType` | Tryby dostarczania |
| `WasmScripting.Networking` | API gościa |

## Powiązane strony [#related]

Strona [BufferWriter i BufferReader](api/buffer-reader-writer.md) wyjaśnia, jak pakować dane wiadomości, a [Zdarzenia](events.md) omawiają `OnPlayerJoined` i `OnPlayerLeft`, które służą do przekazywania roli gracza zarządzającego wspólnym stanem. Zestawienie wszystkich limitów zawiera strona [Limity](limits.md).
