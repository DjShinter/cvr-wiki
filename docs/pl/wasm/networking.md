---
title: Komunikacja sieciowa
description: Jak skrypty WASM w ChilloutVR wysyłają wiadomości bajtowe do innych graczy oraz jak gra grupuje wiadomości, stosuje limity i odrzuca dane.
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "9178d37f6309"
---

Za pomocą `Networking.SendMessage` skrypt może komunikować się ze swoimi kopiami na innych klientach. Metoda dodaje dane w postaci bajtów do kolejki dla wszystkich pozostałych graczy lub dla graczy wskazanych przez listę identyfikatorów sieciowych. Raz na krok sieciowy CVR pakuje kolejkę każdej maszyny wirtualnej do wiadomości sieciowych modów. Maszyna ma do dyspozycji stałe tempo wysyłania 8 KB/s, chwilowy limit 32 KB i kolejkę o pojemności 256 KB. Limit danych w pojedynczej wiadomości to 8113 bajtów.

API jest dostępne w obu linkerach, więc mogą z niego korzystać światy, rekwizyty i awatary. W bieżącej kompilacji gry wiadomości z kopii awatara działającej u gracza, który go używa, nie docierają do pozostałych kopii (zobacz [Grupowanie i wysyłanie wiadomości z kolejki](#batching-and-flushing)).

## API gościa

Interfejs po stronie gościa udostępnia `WasmScripting.Networking` (`WasmScripting.Networking`).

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

Dane wiadomości zwykle pakuje się za pomocą narzędzi opisanych na stronie [BufferWriter i BufferReader](api/buffer-reader-writer.md).

## Importy hosta

Wszystkie te importy są w module `CVR` i pochodzą z `NetworkingBindings`. Żaden nie wywołuje `CheckAccess`.

| Import | Sygnatura | Uwagi |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `(msgPtr, msgLen, idsPtr, idsLen, sendType)` | `ids` to tablica identyfikatorów sieciowych typu `short`. Długość 0 oznacza wysyłkę do wszystkich pozostałych graczy |
| `Networking_fn_WillMessageBeDropped_1` | `(size) -> i32` | Zobacz [Limity rozmiaru i wysyłania](#size-budget) |
| `Networking_fn_NetworkCloggedPercentage_1` | `() -> f32` | `bytesSent / 32768` |
| `Networking_fn_GetInstanceOwner_1` | `() -> i64` | W tej kompilacji funkcja zwraca surowy uchwyt `0`, więc gość dostaje obiekt opakowujący `Player`, który nie wskazuje żadnego gracza. Działające rozwiązanie opisuje sekcja [Kto może zmieniać wspólny stan](#authority-patterns) |
| `Networking_get_Ping_1` | `() -> i32` | Ping połączenia z serwerem gry w milisekundach |
| `Networking_fn_GetServerStartTime_1` | `() -> i64` | W tej kompilacji zwraca 0 |
| `Networking_fn_GetServerUptime_1` | `() -> i64` | Bieżący czas uniksowy w milisekundach pomniejszony o czas uruchomienia serwera. W tej kompilacji zwraca więc bieżący czas |

Host nie otrzymuje flagi `loopback`. Obsługuje ją moduł gościa.

## Tryby dostarczania

Tryby określa typ wyliczeniowy `SendType`.

```csharp
public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

Host rozróżnia tylko dostarczanie niezawodne i zawodne. `Reliable` włącza niezawodne dostarczanie, a dwa pozostałe tryby go nie zapewniają. Używaj `Reliable` do pojedynczych zdarzeń, takich jak ukończenie okrążenia czy naciśnięcie przycisku. Do częstych aktualizacji stanu, w których liczy się tylko najnowsza wartość, używaj `Unreliable`. Jeśli zależy ci na kolejności w trybie zawodnym, dodaj własny numer sekwencyjny.

## Wysyłanie

`WasmNetworkManager.SendMessage` odrzuca wiadomość bez błędu w czterech przypadkach. Dzieje się tak, gdy klient nie może teraz wysyłać (`TempNetworkManager.CanSendMessage()` zwraca fałsz), dane z 15 bajtami nagłówków przekraczają 8128 bajtów, kolejka maszyny wirtualnej przekroczyłaby 262144 bajty albo żaden identyfikator z podanej listy adresatów nie należy do innego gracza znanego klientowi.

Gra usuwa identyfikator twojego klienta z listy adresatów. Jeśli lista obejmuje ponad 28 graczy, gra dzieli ją na części i dopisuje do kolejki po jednej kopii wiadomości na część.

## Grupowanie i wysyłanie wiadomości z kolejki [#batching-and-flushing]

`FlushMessages` działa w fazie `Initialization` pętli Unity. Dla każdej maszyny wirtualnej wykonuje następujące kroki.

1. Zmniejsza licznik wysłanych bajtów w tempie 8192 bajtów na sekundę.
2. Czeka na kolejny termin wysyłki, który przypada po `1 / MetaPort.SystemTickRate` sekundy od poprzedniego.
3. Czyści całą kolejkę, jeśli klient nie może wysyłać.
4. Łączy kolejne wiadomości z tym samym trybem niezawodności i tymi samymi adresatami w jedną partię o rozmiarze do 8128 bajtów. Nagłówek partii zajmuje 11 bajtów, a każda wiadomość ma dodatkowe 4 bajty nagłówka.
5. Wstrzymuje partię i kończy pracę w tym kroku, jeśli wysyłka podniosłaby licznik powyżej 32768 bajtów.

Każda partia zawiera `NetworkId` maszyny wirtualnej i trafia na innych klientach wyłącznie do maszyn o tym samym identyfikatorze. Identyfikator to skrót nazwy głównego obiektu zawartości (`ABI_RC.Systems.WasmScripting.WasmScriptingBridge` w `Assembly-CSharp.dll`). Nazwy głównych obiektów światów i rekwizytów są takie same na wszystkich klientach, więc identyfikatory kopii się zgadzają.

W bieżącej kompilacji gry identyfikatory awatarów mogą się różnić. Za główny obiekt awatara służy obiekt gracza, pod którym awatar znajduje się w hierarchii. U innych graczy obiekt nosi nazwę odpowiadającą identyfikatorowi użytkownika awatara. Na jego własnym kliencie obiekt nazywa się `_PLAYERLOCAL`. Zanim awatar się załaduje, tag obiektu zmienia się już z `Player` na `LocalPlayer`, więc gra pomija gałąź kodu korzystającą z identyfikatora użytkownika. Lokalna kopia awatara ma przez to inny identyfikator niż wszystkie pozostałe. Inni klienci odrzucają wiadomości od tej kopii lub przekazują je skryptowi własnego awatara odbiorcy, jeśli taki skrypt istnieje. Wiadomości kierowane do lokalnej kopii także nie docierają. Kopie tego samego awatara u dwóch obserwujących graczy mają wspólny identyfikator i mogą się komunikować. Jeśli logika awatara wymaga komunikacji sieciowej, umieść ją w dołączonym rekwizycie, tak jak w przykładzie [Przełącznik akcesorium](/wasm/examples/avatar/accessory-toggle/).

## Odbieranie

Na kliencie odbiorcy gra odszukuje maszynę wirtualną po `NetworkId`, ustala, który obiekt `Player` odpowiada nadawcy, i dla każdej wiadomości raz wywołuje funkcję eksportowaną przez gościa `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)`. Ta funkcja wyzwala zdarzenie `Networking.OnReceiveMessage` po stronie gościa.

```csharp
void Start()
{
    Networking.OnReceiveMessage += (sender, message) => {
        var reader = new BufferReader(message);
        reader.Read(out int score);
    };
}
```

Gra pomija wiadomości od gracza, którego klient odbiorcy jeszcze nie zna.

## Limity rozmiaru i wysyłania [#size-budget]

Limity w `WasmNetworkManager` określają poniższe stałe.

| Stała | Wartość | Znaczenie |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | Stałe tempo wysyłania na maszynę wirtualną, w bajtach na sekundę |
| `MaxBytesSendSpike` | 32768 | Górna granica licznika wysłanych bajtów |
| `MaxBytesQueued` | 262144 | Maksymalna pojemność kolejki na maszynę wirtualną |
| `MaxBatchBytes` | 8128 | Maksymalny rozmiar partii. Dane pojedynczej wiadomości mogą mieć najwyżej 8113 bajtów |

`WillMessageBeDropped(size)` zwraca prawdę, gdy kolejka by się przepełniła lub gdy zachodzi `size + 15 > 8128`. Aby uwzględnić chwilowe obciążenie, sprawdzaj `NetworkCloggedPercentage()` i ograniczaj wysyłanie, dopóki wynik jest wysoki. Wynik może przekroczyć 1.

Częste wiadomości wysyłaj w niewielkim rozmiarze i w trybie zawodnym. Dane większe niż około 8 KB dziel na oznaczone fragmenty, które odbiorca poskłada. Pomijaj zbędne aktualizacje, gdy wynik `NetworkCloggedPercentage()` rośnie.

## Adresowanie

Adresatem jest gracz o identyfikatorze sieciowym typu `short`, który otrzymasz z `Player.GetNetworkId()`. Listę graczy pobierzesz przez `Player.GetAllPlayers()` lub `Player.GetRemotePlayers()`. Pusta lista identyfikatorów lub wartość null oznacza wysyłkę do wszystkich pozostałych graczy w instancji. Jeśli chcesz, by nadawca też dostał własną wiadomość, przekaż `loopback: true`.

## Kto może zmieniać wspólny stan [#authority-patterns]

W najprostszym podejściu tylko jeden wyznaczony gracz zapisuje wspólny stan, a pozostali go odczytują. W świecie naturalnym kandydatem jest właściciel instancji, ale `Networking.GetInstanceOwner()` w bieżącej kompilacji gry zwraca wartość zastępczą. Funkcja hosta w `WasmScripting.NetworkingBindings` (`Assembly-CSharp.dll`) zwraca surowy uchwyt `0`. Gość dostaje więc obiekt opakowujący `Player`, który nie wskazuje żadnego gracza, a porównanie `GetInstanceOwner() == LocalPlayer.PlayerObject` jest fałszywe na każdym kliencie. `OnInstanceOwnerChange` uruchamia się dopiero przy zmianie właściciela. Do tego momentu skrypt nie ma jak ustalić, kto nim jest.

Każdy klient może sam wyznaczyć tego samego gracza. `Player.GetAllPlayers()` zwraca innych graczy i gracza lokalnego. Identyfikatory sieciowe nadaje serwer, więc są takie same na wszystkich klientach. Wybierz gracza z najniższym identyfikatorem sieciowym, a każdy klient uzyska ten sam wynik bez wysyłania wiadomości.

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

Przed każdym lokalnym zapisem sprawdź `IsAuthority()`. Po stronie odbiorcy przyjmij stan tylko wtedy, gdy zachodzi `sender == GetAuthority()`. W `OnPlayerJoined` wyznaczony gracz wysyła bieżący stan nowemu graczowi. W `OnPlayerLeft` gracz opuszczający instancję może wciąż figurować w wyniku `GetAllPlayers()`, więc przekaż go jako `ignore`. Jeśli to on rozsyłał stan, gracz z następnym najniższym identyfikatorem od razu przejdzie sprawdzenie i roześle stan swojej kopii. Dzięki temu wszyscy zachowają wspólny stan. `GetAllPlayers()` zwraca graczy w różnej kolejności na różnych klientach. Przy ustalaniu ról, na przykład przydziału do drużyn czy kolejności tur, sortuj lub porównuj graczy według identyfikatora sieciowego. Pełne zastosowanie tego podejścia pokazują przykłady [Licznik sieciowy](examples/06-networked-counter.md), [Gra turowa](examples/world/turn-based.md) i [Sieciowe RPG](examples/world/networked-rpg.md).

W rekwizycie zapis możesz powierzyć graczowi, który go przywołał. Sprawdź to przez `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, a po stronie odbiorcy porównaj nadawcę z wynikiem `Prop.GetCurrentProp().GetSpawner()`.

W drugim podejściu każdy gracz zapisuje tylko własny stan. To tanie rozwiązanie, ale wynik może zależeć od kolejności operacji, więc dodaj znacznik czasu lub numer sekwencyjny. Trzecie podejście polega na wysyłaniu poszczególnych akcji w trybie niezawodnym i wykonywaniu ich osobno na każdym kliencie.

Skrypty rekwizytów i awatarów działają na każdym kliencie, na którym wczytano zawartość. Jeśli wiadomości ma wysyłać tylko gracz, który przywołał rekwizyt, sprawdź w jego skrypcie `WasmUtils.GetOwnerContext()`. W awatarze ta metoda zwraca `None` w bieżącej kompilacji gry. Tam porównaj wynik `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`.

## Rekwizyty [#props]

W bieżącej kompilacji gry rekwizyty korzystają z tego samego mechanizmu komunikacji co światy. Maszyna wirtualna rekwizytu używa tego samego kodu `WasmScripting.WasmNetworkManager` i tych samych stałych co maszyna świata. Żaden import nie sprawdza dostępu, więc wysyłać może i kopia gracza, który przywołał rekwizyt, i kopie pozostałych graczy.

| Pytanie | Odpowiedź dla bieżącej kompilacji gry |
| --- | --- |
| Limity | Osobne dla każdej maszyny wirtualnej, czyli każdej wczytanej instancji rekwizytu. Stałe tempo to 8192 bajty na sekundę, chwilowy limit to 32768 bajtów, kolejka mieści 262144 bajty, a jedna wiadomość 8113 bajtów |
| Kto odbiera | Kopie tej samej instancji rekwizytu na innych klientach. Partia przenosi `NetworkId` maszyny wirtualnej, czyli skrót nazwy głównego obiektu zawartości |
| Gracze, którzy dołączają później | Host nie przechowuje historii. Później wczytana kopia dostaje tylko wiadomości wysłane po jej wczytaniu. W `Start` poproś gracza, który przywołał rekwizyt, o aktualny stan |
| Przesuwanie rekwizytu | Gra synchronizuje rekwizyty osobnym mechanizmem, poza `WasmNetworkManager` i jego limitami. Nie wiadomo, czy obejmuje to główny obiekt przesuwany wyłącznie przez skrypt. Twórcy zgłaszają, że synchronizacja działa, jeśli na kliencie gracza, który przywołał rekwizyt, działa na nim też `CVRParameterStream`. Sprawdź to u siebie przed użyciem |
| Odrzucanie bez błędu | `SendMessage` kończy się bez błędu, gdy klient nie może wysyłać, wiadomość przekracza 8113 bajtów, kolejka przekroczyłaby 262144 bajty albo lista zawiera wyłącznie twój identyfikator lub nieznane identyfikatory. Rozłączenie czyści kolejkę |

Każda kopia może wysyłać wiadomości. Jeśli wiadomość ma ustalać wspólny stan, wysyłaj ją tylko po spełnieniu warunku `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Przy odbiorze porównaj nadawcę z wynikiem `Prop.GetCurrentProp().GetSpawner()`. Oba sprawdzenia pokazuje przykład [Rzut kością](examples/prop/dice-roller.md).

## Źródła

| Źródło | Zakres |
| --- | --- |
| `NetworkingBindings` | Importy hosta |
| `WasmNetworkManager` | Kolejka, grupowanie, limity i odbieranie |
| `SendType` | Tryby dostarczania |
| `WasmScripting.Networking` | API gościa |

## Zobacz też

[BufferWriter i BufferReader](api/buffer-reader-writer.md) opisuje pakowanie danych wiadomości. Strona [Zdarzenia](events.md) opisuje `OnPlayerJoined` i `OnPlayerLeft`, które służą do przekazania odpowiedzialności za wspólny stan. Wszystkie limity zbiera strona [Limity](limits.md).
