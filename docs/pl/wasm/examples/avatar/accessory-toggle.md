---
title: "Avatar: przełącznik akcesoriów"
description: "Dwa sposoby przełączania akcesoriów avatara w obecnym buildzie gry: przełącznik Advanced Settings bez skryptu oraz prop mocowany do avatara ze skryptem, który zmienia akcesoria po kolei i synchronizuje stan u oglądających uruchamiających ten skrypt."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Przykład pokazuje, jak pokazywać i ukrywać akcesoria avatara (czapki, okulary, ogon). Skrypt umieszczony na samym avatarze nie może tego robić w obecnym buildzie gry, dlatego strona omawia dwa działające rozwiązania. Pierwsze wykorzystuje przełącznik Advanced Settings na avatarze i nie wymaga żadnego kodu. Drugie polega na zamocowaniu do avatara propa, którego skrypt przełącza kolejne akcesoria przyciskiem sprintu i synchronizuje stan u oglądających, którzy uruchamiają ten skrypt.

## Ograniczenia skryptu na avatarze [#why-the-script-is-not-on-the-avatar]

W obecnym buildzie gry przełączanie akcesoriów za pomocą skryptu avatara uniemożliwiają trzy ograniczenia. Każde z nich z osobna wystarcza, aby skrypt nie zadziałał.

Po pierwsze, każde wywołanie odczytujące lub modyfikujące obiekt Unity ze skryptu avatara kończy się niepowodzeniem, nawet w przypadku jego własnych obiektów podrzędnych. `GameObject.SetActive`, `Renderer.enabled` i `transform` zgłaszają wyjątki, których komunikaty wyjaśniają przyczynę, na przykład `requires Self scope, the target object is ExternalContent.` przy zapisie lub `requires Any owner context, this script runs as None.` przy odczycie.

Po drugie, `WasmUtils.GetOwnerContext()` zwraca `None` na każdym kliencie, więc nie pozwala odróżnić gracza korzystającego z avatara od oglądającego. Działa natomiast porównanie `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`.

Po trzecie, wiadomości sieciowe między kopią avatara u gracza korzystającego z niego a kopiami u wszystkich pozostałych graczy nie docierają w żadnym kierunku. Kopie u dwóch oglądających mogą się komunikować ze sobą, ale gracz korzystający z avatara, który powinien decydować o wyborze akcesorium, nie może uczestniczyć w tej komunikacji.

Strona [Przykłady dla avatarów](index.md#what-runs-on-an-avatar-today) wymienia wywołania nadal dostępne skryptom avatarów.

## Przełącznik Advanced Settings bez skryptu [#without-a-script-advanced-settings-toggle]

To rozwiązanie sprawdza się przy samym pokazywaniu i ukrywaniu obiektów. Działa z dowolną liczbą akcesoriów, nie wymaga kodu i działa również na domyślnej gałęzi gry.

1. Wybierz obiekt główny avatara i otwórz komponent `CVR Avatar`.
2. Rozwiń Advanced Settings i dodaj wpis. Ustaw typ Toggle, nadaj mu nazwę, na przykład `Hat`, i pozostaw Default Value wyłączone, jeśli czapka ma być początkowo ukryta.
3. W sekcji Autogeneration Options dodaj czapkę do GameObject Targets.
4. Powtórz czynność dla każdego akcesorium, a następnie naciśnij Create Controller, aby CCK utworzył warstwy i parametry komponentu Animator.

W grze przełącznik pojawia się w Advanced Settings avatara w menu Quick Menu. Gra synchronizuje parametr, więc wszyscy oglądający widzą ten sam stan, w tym gracze dołączający później. Jeśli w danym momencie ma być widoczne tylko jedno akcesorium, użyj wpisu Dropdown z osobną opcją dla każdego akcesorium.

## Skrypt na propie mocowanym do avatara [#with-a-script-a-wearable-accessory-prop]

Skrypt przydaje się, gdy potrzebna jest dodatkowa logika, na przykład zmiana akcesorium przyciskiem, timerem lub w reakcji na innych graczy. Prop umożliwia wszystkie operacje niedostępne tu na avatarze. `WasmUtils.GetOwnerContext()` zwraca `Self` na kliencie gracza, który przywołał prop, i `Other` u wszystkich pozostałych. `SetActive` działa na własnych obiektach podrzędnych propa na każdym kliencie, a każda kopia tego samego przywołanego propa odbiera wiadomości wysyłane przez pozostałe kopie.

Wybrane akcesorium widzą tylko oglądający, u których filtr zawartości Scripts zezwala na uruchomienie skryptu propa. Przy domyślnym ustawieniu filtra są to gracz, który przywołał prop, i jego znajomi. Pozostali nie mają kopii skryptu i widzą prop w stanie z momentu budowania, ze wszystkimi akcesoriami nieaktywnymi. Jeśli akcesorium ma być widoczne także dla osób spoza listy znajomych, użyj opisanego wyżej przełącznika Advanced Settings.

### Konfiguracja sceny (prop) [#scene-setup-prop]

1. Utwórz pusty obiekt GameObject jako obiekt główny propa i dodaj komponent `CVR Spawnable`.
2. Umieść akcesoria pod nim jako obiekty podrzędne i pozostaw je nieaktywne. Skrypt włącza wybrane akcesorium.
3. Dodaj `CVR Attachment` do obiektu głównego. Ustaw Attachment Type na Bone, Bone Type na Head (lub kość, do której mają być mocowane akcesoria) i niewielką wartość Max Attachment Distance, aby prop mocował się tylko po przytrzymaniu go przy danej kości.
4. Dodaj kolider i `CVR Pickup Object` do obiektu głównego, aby można było go chwycić.
5. Dodaj `CVR Interactable` z akcją dla wyzwalacza `OnPickupDrop`, której operacja Method Call wywołuje `CVRAttachment.Attach`, oraz akcją dla `OnPickupGrab`, która wywołuje `CVRAttachment.DeAttach`. Pola opisano na stronie [CVR Attachment](/cck/components/cvr-attachment).
6. Dodaj do obiektu głównego komponent `AccessoryToggle` i przeciągnij akcesoria do `Accessories`. `Active Index` określa akcesorium widoczne po przywołaniu propa. Wartość `-1` oznacza brak akcesorium.

Po przywołaniu propa chwyć go, przytrzymaj przy głowie i puść. Od tej chwili podąża za avatarem na każdym kliencie.

### Najważniejsze fragmenty kodu [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Wykrywanie naciśnięcia przycisku w skrypcie [#why-the-press-is-detected-by-hand]

`CVRInput.GetButtonDown` zwraca prawdę przez cały czas przytrzymywania przycisku, podczas gdy `Input.GetButtonDown` z Unity zwraca ją tylko w klatce naciśnięcia. W obecnym module CCK zarówno `CVRInput.WasPressedThisFrame`, jak i `WasReleasedThisFrame` zwracają prawdę przy każdej zmianie stanu przycisku, przy naciśnięciu i ponownie przy zwolnieniu, więc jedno krótkie naciśnięcie przełączyłoby akcesorium dwa razy. Skrypt przechowuje stan z poprzedniej klatki w `_wasDown` i reaguje tylko w klatce naciśnięcia. Wyrażenie `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` pozwala uzyskać ten sam efekt bez dodatkowego pola. Więcej szczegółów zawiera opis [ograniczeń CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Odczyt sterowania przez klienta przywołującego prop [#why-only-the-spawner-reads-input]

`CVRInput` zawsze zawiera sygnały sterowania gracza na danym kliencie, więc naciśnięcie sprintu u oglądającego odpowiada naciśnięciu przycisku przez oglądającego. `Update` kończy działanie przedwcześnie na wszystkich klientach poza klientem gracza, który przywołał prop, dzięki czemu tylko ten gracz steruje akcesoriami.

### Weryfikacja nadawcy [#why-verify-the-sender]

Każdy klient może wysłać `MSG_SET_INDEX`. Każda kopia przyjmuje tę wiadomość tylko od gracza zwracanego przez `Prop.GetCurrentProp().GetSpawner()`, co uniemożliwia innym graczom zmianę akcesoriów.

### Synchronizacja stanu na żądanie oglądających [#why-viewers-ask-for-the-state]

Oglądający, który dołącza później, wczytuje prop po ostatnim rozesłaniu stanu i nie otrzymuje tej wiadomości. Zamiast zgadywać, kiedy jego kopia będzie gotowa, kopia ta wysyła `MSG_REQUEST` do gracza, który przywołał prop, z metody `Start`. Gracz odpowiada tylko osobie, która wysłała żądanie. Ponieważ wiadomość wychodzi z kopii oglądającego, może dotrzeć dopiero wtedy, gdy kopia już działa i może odebrać odpowiedź.

## Testowanie [#test-it]

Build & Test w obecnym buildzie gry nie przywołuje propów (ChilloutVR wyświetla komunikat "Loading local test prop", po którym nic się nie pojawia), więc prześlij prop. Przywołanie i zamocowanie go na lokalnym kliencie wystarcza, aby sprawdzić, czy przycisk sprintu przełącza akcesoria po kolei. Aby sprawdzić synchronizację, dołącz do instancji z drugim klientem (innym graczem lub drugim kontem), a na pierwszym przywołaj i zamocuj prop. Drugi gracz musi być znajomym gracza, który przywołał prop, lub mieć filtr Scripts dla propów ustawiony na Show, aby jego klient uruchomił skrypt.

1. Naciśnij sprint na kliencie gracza, który przywołał prop. Akcesorium zmienia się na obu klientach.
2. Naciśnij sprint na drugim kliencie. Nic się nie zmienia, ponieważ liczy się tylko sterowanie gracza, który przywołał prop.
3. Opuść instancję na drugim kliencie i dołącz ponownie. Jego kopia prosi o aktualny stan akcesorium i wyświetla je.

Jeśli nic się nie dzieje, otwórz log gry (patrz [Logi gry](/logs/)) i poszukaj wyjątków zgłaszanych przez skrypt.

## Wskazówki i częste błędy [#tips-and-common-mistakes]

Odczytaj kontekst właściciela raz, w `Start`, i uzależnij od niego reakcję na sterowanie. Wysyłaj wiadomości w trybie `Reliable`, ponieważ utrata aktualizacji wyglądu jest łatwa do zauważenia, a koszt ponownego wysłania wiadomości jest niewielki. Weryfikuj nadawcę każdej wiadomości `MSG_SET_INDEX` i ogranicz indeks do dozwolonego zakresu przed jego użyciem. Atrybut `[WasmSerialized]` na `activeIndex` przenosi do gry początkowy wybór akcesorium z panelu Inspector. Metoda `Cycle` ma atrybut `[ExternallyVisible]`, więc może ją też wywołać `CVR Interactable` lub przycisk interfejsu na propie, choć skutek ma wyłącznie wywołanie przez gracza, który przywołał prop.

W obecnym buildzie gry nie przenoś skryptu na obiekt główny avatara. `SetActive` zgłasza wyjątek, sprawdzenie właściciela nigdy się nie powodzi, a wiadomości gracza korzystającego z avatara nie docierają do nikogo. Przełączanie obiektów poza propem również się nie powiedzie, ponieważ skrypt propa może zmieniać tylko obiekty w obrębie własnego propa. Ogranicz częstotliwość wysyłania wiadomości (skrypt wysyła je tylko z `Cycle` i w odpowiedzi na żądanie, nigdy w każdym `Update`) oraz unikaj `Debug.Log` w kodzie wykonywanym w każdej klatce.

## Walidator [#validator]

Wklej skrypt do [walidatora](../../validator.mdx) i wybierz kontekst Prop. Skrypt nie zawiera wywołań dostępnych tylko w światach. Po zmianie kontekstu na Avatar walidator wskazuje, że `GameObject.SetActive` zgłasza wyjątek. Z tego powodu skrypt znajduje się na propie.

## Rozbudowa przykładu [#extending-it]

Aby obsłużyć nazwane stroje, zastąp `int activeIndex` numerem stroju przypisanym do grup obiektów podrzędnych. Aby przełączać akcesoria gestem, odczytaj `CVRInput.GripLeft` i `CVRInput.GripRight` i wywołaj `Cycle` po wykryciu wybranej kombinacji. Aby przypisać dźwięk do każdego akcesorium, odtwórz jednorazowy dźwięk z podrzędnego komponentu `AudioSource` w `Apply`.

## Pełny kod źródłowy [#full-source]

Skrypt jest przeznaczony do propa. Można go również pobrać z [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Powiązane strony [#related]

Strona [Przykłady dla avatarów](/wasm/examples/avatar/) wymienia wywołania dostępne obecnie w skryptach avatarów, a [Pisanie skryptów dla propów](/wasm/prop-scripting/) opisuje sterowanie i własność propów. Przykład [Rzut kostką](/wasm/examples/prop/dice-roller/) korzysta z tej samej synchronizacji na żądanie. Zasady odczytu i zapisu sterowania opisano na stronie [CVR Input](../../api/cvr-input.md), a model dostępu na stronie [Uprawnienia](../../permissions.md).
