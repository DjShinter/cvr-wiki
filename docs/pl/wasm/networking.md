---
title: Komunikacja sieciowa
description: "Wiadomości bajtowe między kopiami WASM ChilloutVR na innych klientach: gwarancja dostarczenia lub jej brak, limity, zarządzanie stanem, późne dołączanie."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

U każdego gracza w instancji działa osobna kopia skryptu, a zmiany wprowadzane przez skrypt nie są automatycznie synchronizowane. `Networking.SendMessage` przesyła bajty z jednej kopii do tego samego skryptu na klientach innych graczy, a `Networking.OnReceiveMessage` przekazuje kopii dane wysłane przez pozostałych. Od twórcy zależy, jakie dane są wysyłane, kto zarządza poszczególnymi elementami stanu i jak gracz dołączający później otrzymuje aktualny stan. Mechanizm działa tak samo w światach, propach i avatarach i nie wymaga uprawnień. W przypadku avatarów występuje jednak problem opisany w sekcji [Skrypty avatarów](#avatar-scripts).

## API [#the-api]

W grze statyczne składowe należą do `CVR.Networking`, a `SendType` również znajduje się w przestrzeni nazw `CVR`. W kopii API z CCK, z którą Unity kompiluje skrypty, oba znajdują się w `WasmScripting`. Umieść więc `using CVR;` oraz `using WasmScripting;` na początku skryptu korzystającego z komunikacji sieciowej i nie kwalifikuj nazw pełną nazwą żadnej z tych przestrzeni.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| Składowa | Działanie |
| --- | --- |
| `SendMessage` | Umieszcza bajty w kolejce do wysłania do pozostałych kopii. Przeciążenie z `BufferWriter` wysyła dotychczas zapisane dane. Nie zwraca wartości i nigdy nie zgłasza wyjątku z powodu odrzucenia wiadomości. |
| `OnReceiveMessage` | Wywoływane raz dla każdej odebranej wiadomości wraz z graczem, który ją wysłał. |
| `WillMessageBeDropped(size)` | Zwraca `true`, gdy wiadomość o rozmiarze `size` bajtów jest zbyt duża lub w tej chwili przepełniłaby kolejkę. |
| `NetworkCloggedPercentage()` | Stopień wykorzystania chwilowego limitu wysyłania, od 0 do 1. |
| `Ping` | Ping klienta do serwera gry w milisekundach. |
| `GetServerStartTime()` | W bieżącym buildzie gry zwraca 0. |
| `GetServerUptime()` | W bieżącym buildzie gry zwraca bieżący czas uniksowy w milisekundach według zegara danego gracza, więc nie stanowi wspólnego zegara. |
| `GetInstanceOwner()` | W bieżącym buildzie gry ma tymczasową implementację. Zwraca obiekt, który nie reprezentuje rzeczywistego gracza. Patrz [Zarządzanie wspólnym stanem](#authority-patterns). |

Do pakowania i rozpakowywania danych wiadomości służą [BufferWriter i BufferReader](api/buffer-reader-writer.md). `BufferWriter.Position` oznacza liczbę zapisanych bajtów, natomiast `Length` oznacza rozmiar bufora, zwykle większy od liczby zapisanych bajtów. Rozmiar wiadomości sprawdzaj więc za pomocą `Position`.

## Wysyłanie i odbieranie [#sending-and-receiving]

Zarejestruj funkcję obsługi w `Start`, wyrejestruj ją w `OnDestroy` i rozpocznij każdą wiadomość od bajtu znacznika, który pozwala odbiorcy rozpoznać dalsze dane:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

`OnReceiveMessage` to jeden kanał dla całej zawartości. Każdy komponent skryptu świata zarejestrowany w tym zdarzeniu otrzymuje wszystkie wiadomości kierowane do świata, co jest dodatkowym powodem stosowania bajtu znacznika. Prop lub avatar ma własny kanał, niezależny od kanału świata.

Zakres bajtów `message` jest ważny tylko podczas działania funkcji obsługi, ponieważ pamięć jest zwalniana po jej zakończeniu. Odczytaj potrzebne dane od razu lub zachowaj kopię za pomocą `message.ToArray()`. Jeśli funkcja obsługi zgłosi wyjątek, gra przechwytuje go i zapisuje w logu, pomijając pozostałe funkcje obsługi tej wiadomości. Wiadomość od gracza, którego klient jeszcze nie rozpoznaje, zostaje odrzucona przed przekazaniem jej do skryptu.

## Adresaci wiadomości [#who-receives-a-message]

Wiadomość trafia do tej samej zawartości na pozostałych klientach w instancji. W przypadku świata jest to skrypt świata, a w przypadku propa jego konkretne przywołane kopie. Dwa oddzielnie przywołane egzemplarze tego samego propa nie odbierają wiadomości od siebie nawzajem.

| `playerIds` | Adresaci |
| --- | --- |
| `null` lub pusta tablica | Wszyscy pozostali gracze w instancji, którzy mają wczytaną zawartość i uruchamiają jej skrypt. |
| Identyfikatory sieciowe z `Player.GetNetworkId()` | Tylko wskazani gracze. Gra najpierw usuwa identyfikator nadawcy i identyfikatory graczy spoza instancji. Jeśli żaden nie pozostanie, odrzuca wiadomość. Przy ponad 28 identyfikatorach wysyła kilka kopii wiadomości, a każda obciąża budżet. |

Jeśli filtr zawartości Scripts na kliencie usunął skrypt avatara lub propa, klient nie ma kopii, której mógłby przekazać wiadomość, więc niczego nie odbiera (patrz [Uruchamianie skryptów u graczy](runtime-lifecycle.md#who-runs-your-code)). Przygotuj prop lub avatar tak, aby bez skryptu nadal wyglądał i działał w akceptowalny sposób.

Kopia nadawcy otrzymuje wiadomość tylko po przekazaniu `loopback: true`. Wówczas funkcja obsługi jest wywoływana natychmiast, wewnątrz `SendMessage`, z `LocalPlayer.PlayerObject` jako nadawcą, nawet jeśli wiadomość zostanie odrzucona dla wszystkich pozostałych graczy.

## Tryby dostarczania [#reliable-or-unreliable]

| `SendType` | Dostarczanie w bieżącym buildzie gry |
| --- | --- |
| `Reliable` | Mechanizm dostarczania z gwarancją dostarczenia. Użyj go do zdarzeń i stanu, które muszą dotrzeć, na przykład naciśnięcia przycisku, wyniku rundy lub stanu dla nowego gracza. |
| `Unreliable` | Dostarczanie bez gwarancji dostarczenia. Wiadomość może zaginąć. Użyj tego trybu do częstych aktualizacji, w których kolejna zastępuje poprzednią, na przykład pozycji wysyłanej kilka razy na sekundę. |
| `UnreliableSequenced` | Wysyłanie przebiega dokładnie tak samo jak w trybie `Unreliable`. Gra nie kontroluje kolejności wiadomości. |

Jeśli kolejność danych przesyłanych bez gwarancji dostarczenia ma znaczenie, umieść licznik w każdej wiadomości i pomijaj wiadomości starsze od już odebranych.

## Limity rozmiaru i tempa wysyłania [#size-and-rate-limits]

Budżet jest osobny dla każdej wczytanej kopii zawartości, czyli świata, każdego przywołanego propa i każdego avatara.

| Limit | Wartość | Skutek przekroczenia |
| --- | --- | --- |
| Rozmiar wiadomości | 8113 bajtów danych wiadomości | Gra odrzuca wiadomość podczas wywołania `SendMessage`, bez błędu i bez wpisu w logu. |
| Stałe tempo wysyłania | 8 KB na sekundę | Wiadomości czekają w kolejce, aż ponownie będzie dostępne miejsce w budżecie. |
| Chwilowy limit wysyłania | 32 KB | Wysyłanie również zostaje wstrzymane do czasu uzupełnienia puli. |
| Kolejka | 256 KB | Gra odrzuca nowe wiadomości podczas wywołania `SendMessage`, bez komunikatu. |

Oczekujące wiadomości zachowują kolejność, więc zaległe częste aktualizacje opóźniają również dostarczenie zdarzenia z gwarancją dostarczenia umieszczonego po nich w kolejce. `WillMessageBeDropped(size)` pozwala z wyprzedzeniem wykryć przekroczenie pierwszego i ostatniego limitu z tabeli, ale nie uwzględnia chwilowego limitu wysyłania. Sprawdzaj go przez `NetworkCloggedPercentage()` i pomijaj zbędne aktualizacje, dopóki wynik jest wysoki. Gra czyści kolejkę również przy rozłączeniu i wyładowaniu zawartości.

Częste wiadomości powinny być krótkie i przesyłane bez gwarancji dostarczenia. Wysyłaj stan po zmianie zamiast w każdej klatce, a dane większe niż około 8 KB dziel na ponumerowane fragmenty, które odbiorca składa w całość.

## Grupowanie i wysyłanie wiadomości z kolejki [#batching-and-flushing]

`SendMessage` jedynie umieszcza wiadomość w kolejce. Raz na krok sieciowy (40 razy na sekundę, o ile instancja nie działa z inną częstotliwością) gra wysyła zawartość kolejki, grupując kolejne wiadomości o tym samym trybie dostarczania i tych samych adresatach w partie o rozmiarze do około 8 KB. Każda wiadomość ma 4 dodatkowe bajty, a każda partia 11 dodatkowych bajtów, które wliczają się do budżetu.

Każda partia trafia do tej samej zawartości na pozostałych klientach, rozpoznawanej po nazwie głównego obiektu zawartości. Światy i propy mają obiekt główny o tej samej nazwie na każdym kliencie, więc ich kopie mogą się odnaleźć.

### Skrypty avatarów [#avatar-scripts]

W bieżącym buildzie gry kopie avatarów nie odnajdują się w ten sposób. Avatar znajduje się pod obiektem gracza, który z niego korzysta. Inni klienci nadają temu obiektowi nazwę odpowiadającą identyfikatorowi użytkownika tego gracza, natomiast jego własny klient nazywa go `_PLAYERLOCAL`. Kopia na kliencie gracza korzystającego z avatara ma więc inny adres niż wszystkie pozostałe kopie. Wiadomości wysłane z avatara przez tego gracza nigdy nie docierają do pozostałych kopii, a wiadomości adresowane do jego kopii nigdy do niej nie trafiają. Kopie na klientach dwóch oglądających mają wspólny adres i mogą się komunikować.

Każdy klient nadaje obiektowi własnego gracza taką samą nazwę, więc wiadomości wysłane z kopii avatara u gracza, który z niego korzysta, jednak gdzieś trafiają. Na każdym innym kliencie docierają do avatara używanego przez tamtego gracza, jeśli ma skrypty, nawet gdy jest to zupełnie inny avatar. Skrypt avatara zarejestrowany w `OnReceiveMessage` może więc otrzymywać wiadomości z avatarów innych osób. Rozpocznij każdą wiadomość avatara od znacznika używanego wyłącznie przez ten avatar, sprawdź długość wiadomości i pomijaj nierozpoznane dane. Jeśli logika avatara wymaga komunikacji sieciowej, umieść ją w propie przywoływanym przez avatar, jak w przykładzie [Przełącznik akcesorium](/wasm/examples/avatar/accessory-toggle/).

## Zarządzanie wspólnym stanem [#authority-patterns]

Najprościej zarządzać wspólnym stanem, gdy jeden wyznaczony gracz go zapisuje, a wszyscy pozostali jedynie odczytują. W świecie naturalnym wyborem byłby właściciel instancji, jednak w bieżącym buildzie gry `Networking.GetInstanceOwner()` zwraca obiekt, który nie reprezentuje rzeczywistego gracza. Wyrażenie `GetInstanceOwner() == LocalPlayer.PlayerObject` ma więc wartość fałszywą na każdym kliencie. `OnInstanceOwnerChange` również nie pomaga, ponieważ występuje tylko przy zmianie właściciela, a wcześniej skrypt nie otrzymuje informacji o tym, kto nim jest.

Działającym rozwiązaniem jest samodzielny wybór tego samego gracza zarządzającego stanem przez każdego klienta. `Player.GetAllPlayers()` zwraca wszystkich innych graczy i gracza lokalnego, a identyfikatory sieciowe nadaje serwer, więc mają identyczne wartości na każdym kliencie. Wystarczy wybrać gracza o najniższym identyfikatorze sieciowym, aby każdy klient dokonał takiego samego wyboru bez wysyłania wiadomości:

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

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

Uzależnij każdy zapis stanu od wyniku `IsAuthority()`, a po stronie odbiorcy przyjmuj stan tylko wtedy, gdy `sender == GetAuthority()`. W `OnPlayerLeft` odchodzący gracz może wciąż znajdować się na liście, więc przekaż go jako `ignore`. Jeśli zarządzał stanem, gracz o kolejnym najniższym identyfikatorze natychmiast spełni warunek i wyśle posiadany stan, dzięki czemu u wszystkich pozostanie on zgodny. Kolejność graczy zwracanych przez `GetAllPlayers()` różni się między klientami, więc przy podziale na drużyny lub ustalaniu kolejności tur nigdy nie przydzielaj ról według pozycji na liście. Sortuj lub porównuj graczy według identyfikatorów sieciowych.

| Zawartość | Gracz zarządzający stanem | Sprawdzenie |
| --- | --- | --- |
| Świat | Gracz o najniższym identyfikatorze sieciowym | Powyższe metody pomocnicze. |
| Prop | Gracz, który go przywołał | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` na kliencie gracza, który przywołał prop. Przy odbiorze porównaj `sender` z `Prop.GetCurrentProp().GetSpawner()`. |
| Avatar | Gracz korzystający z avatara, z uwzględnieniem opisanego wyżej problemu | W bieżącym buildzie gry `WasmUtils.GetOwnerContext()` zwraca `None` dla avatarów, więc porównaj `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`. |

W przypadku niektórych rodzajów stanu lepiej sprawdzają się dwa inne rozwiązania. Jeśli każdy gracz zapisuje tylko własny wpis (swój wynik lub zajęte siedzenie), wyznaczony gracz zarządzający stanem jest zbędny. Każdy gracz wysyła własną wartość, a odbiorcy przyjmują dany wpis wyłącznie od gracza, do którego należy. Jeśli gracze wysyłają poszczególne akcje („dodaj punkt”), przesyłaj je z gwarancją dostarczenia do gracza zarządzającego stanem. Niech wykona je w kolejności odbioru i odeśle wynik. Tak działa przykład na końcu strony.

## Gracze dołączający później [#late-joiners]

Gra nie odtwarza historii wiadomości. Klient, który dołącza, lub kopia propa wczytana później otrzymuje tylko wiadomości wysłane po wczytaniu, a wiadomości kierowane do zawartości, której klient jeszcze nie wczytał, są odrzucane. Ktoś musi więc wysłać aktualny stan, gdy dołączy nowy gracz.

W świecie gracz zarządzający stanem robi to w `OnPlayerJoined`, które jest wywoływane u każdego klienta znajdującego się już w instancji, jak pokazano w metodzie pomocniczej wyżej. Kopia propa na kliencie nowego gracza często wczytuje się chwilę po dołączeniu, czyli zbyt późno na odbiór takiej wiadomości. Niech później wczytana kopia sama poprosi o stan. Wyślij żądanie z `Start` do gracza, który przywołał prop, a następnie odeślij z jego kopii odpowiedź nadawcy. Przykład propa poniżej korzysta z tego rozwiązania.

## Sprawdzanie odebranych danych [#checking-what-you-receive]

Każdy gracz w instancji, który ma wczytaną zawartość, może wysłać do niej dowolne bajty. Traktuj więc każdą wiadomość jako dane wejściowe wymagające sprawdzenia.

| Co sprawdzać | Przyczyna |
| --- | --- |
| Nadawca | Przyjmuj wspólny stan wyłącznie od gracza zarządzającego stanem lub gracza, który przywołał prop, a indywidualne dane gracza tylko od tego gracza. |
| Długość i znacznik | `BufferReader` zgłasza `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain."), gdy wiadomość jest krótsza od oczekiwanej. Sprawdź `Remaining` przed odczytem lub umieść odczyt w bloku `try`/`catch (Exception)`. |
| Każda wartość | Ograniczaj liczby do używanego zakresu i odrzucaj indeksy spoza zakresu tablic. Nie alokuj tablic ani ciągów znaków o rozmiarze podanym w wiadomości bez ustalonego limitu. |
| Działanie dozwolone dla wiadomości | Nigdy nie pozwalaj, aby wiadomość przyznawała nadawcy coś, czego nie powinien otrzymać. |

## Testowanie [#testing]

Świat uruchomiony przez Build & Test działa offline. Gra rozłącza klienta przed wczytaniem świata i umieszcza go w lokalnej instancji testowej (w szczegółach instancji widnieje "You are currently in a local test instance."). Nikt inny nie może do niej dołączyć, a wysłane wiadomości nie opuszczają klienta. Testuj więc komunikację sieciową w przesłanym świecie.

Uruchom dwie kopie klienta w tej samej instancji, drugą na osobnym koncie. Zapisuj w logu każde wysłanie i odebranie wiadomości wraz z identyfikatorem sieciowym nadawcy (`sender.GetNetworkId()`). Następnie sprawdź przypadki, które powodują problemy w skryptach sieciowych: dołączenie gracza po zmianie stanu, opuszczenie instancji przez gracza zarządzającego stanem, przywołanie propa przed dołączeniem drugiego klienta, a w przypadku skryptów avatarów także to, czy kopia na kliencie gracza korzystającego z avatara w ogóle uczestniczy w komunikacji.

## Przykłady [#examples]

Ten skrypt świata przechowuje jeden wspólny wynik. Każdy gracz może nacisnąć przycisk. Gracz zarządzający stanem wprowadza zmianę i wysyła nowy wynik wszystkim, aktualizuje stan u nowych graczy i przekazuje swoją rolę przy opuszczeniu instancji.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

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
}
```

Ten skrypt propa pozwala graczowi, który go przywołał, przełączać obiekty podrzędne. Tylko kopia u tego gracza zmienia stan, a później wczytana kopia prosi go o aktualny stan.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

Przykłady [Licznik sieciowy](examples/06-networked-counter.md), [Gra turowa](examples/world/turn-based.md), [Sieciowe RPG](examples/world/networked-rpg.md) i [Rzut kością](examples/prop/dice-roller.md) stosują te same rozwiązania w większych skryptach.

## Powiązane strony [#related]

Strona [BufferWriter i BufferReader](api/buffer-reader-writer.md) omawia pakowanie danych, [Zdarzenia](events.md) wymienia `OnPlayerJoined` i `OnPlayerLeft`, [Skrypty WASM w propach](prop-scripting.md) opisuje gracza przywołującego prop i pozostałe kopie propa, a [Limity](limits.md) zbiera wszystkie budżety w jednym miejscu.
