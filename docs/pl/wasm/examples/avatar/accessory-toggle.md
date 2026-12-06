---
title: "Przełączanie akcesoriów avatara"
description: "Dwa sposoby przełączania akcesoriów avatara w obecnym buildzie gry to przełącznik w Advanced Settings i mocowany do avatara prop ze skryptem, który przechodzi kolejno przez akcesoria i synchronizuje wybór u wszystkich graczy."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

W obecnym buildzie gry skrypt na samym avatarze nie może zmieniać widoczności obiektów, dlatego przykład pokazuje dwa działające sposoby przełączania akcesoriów. W wariancie bez kodu widoczność akcesorium zmienia przełącznik w sekcji Advanced Settings komponentu `CVR Avatar`, a jego stan synchronizuje gra. W wariancie ze skryptem akcesoria należą do propa mocowanego do avatara, a gracz, który przywołał prop, wybiera kolejne akcesoria przyciskiem sprintu. Skrypt rozsyła wybór w trybie `Reliable`, a jeśli kopia propa wczyta się u innego gracza później, sama poprosi klienta gracza, który przywołał prop, o bieżący stan.

## Ograniczenia skryptu na avatarze [#why-the-script-is-not-on-the-avatar]

W obecnym buildzie gry przełączanie akcesoriów przez skrypt na avatarze uniemożliwiają trzy ograniczenia, z których każde wystarczyłoby samo w sobie.

Po pierwsze, obiekt główny avatara nie otrzymuje kontekstu właściciela, więc każda składowa, która sprawdza dostęp, zgłasza wyjątek `WasmAccessDeniedException`. Dotyczy to między innymi `GameObject.SetActive`, `Renderer.enabled` i `transform`, przez co skrypt nie może zmieniać nawet obiektów podrzędnych tego avatara.

Po drugie, `WasmUtils.GetOwnerContext()` zwraca `None` u wszystkich klientów, więc tą metodą nie da się ustalić, czy lokalny gracz korzysta z danego avatara. Można to sprawdzić, porównując `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`, ponieważ żadne z tych wywołań nie sprawdza dostępu.

Po trzecie, wiadomości od gracza korzystającego z avatara nie docierają do pozostałych kopii tego avatara. Każda maszyna wirtualna otrzymuje identyfikator sieciowy na podstawie nazwy obiektu głównego. U pozostałych klientów nadrzędny wobec avatara obiekt gracza nosi nazwę zgodną z identyfikatorem użytkownika, a u gracza korzystającego z avatara obiekt ten nazywa się `_PLAYERLOCAL`. W efekcie jego kopia avatara ma inny identyfikator sieciowy niż pozostałe. Partie wiadomości wysłane z tej kopii zawierają jej identyfikator, więc inni klienci je odrzucają albo przekazują do skryptu na własnym avatarze odbiorcy, jeśli taki skrypt istnieje. Zdalne kopie tego samego avatara mają wspólny identyfikator, więc nadal mogą wymieniać wiadomości między sobą.

Wykaz wszystkich wywołań działających w skryptach avatara zawiera strona [Przykłady dla avatarów](index.md#current-state-on-402-preview3-wasm44).

## Przełącznik w Advanced Settings bez skryptu [#without-a-script-advanced-settings-toggle]

Jeśli chodzi wyłącznie o zmianę widoczności, wystarczy przełącznik w Advanced Settings. Można w ten sposób obsłużyć dowolną liczbę akcesoriów bez pisania kodu.

Zaznacz obiekt główny avatara i otwórz komponent `CVR Avatar`. Rozwiń sekcję **Advanced Settings**, dodaj pozycję typu **Toggle** i nadaj jej nazwę, na przykład `Hat`. Jeśli kapelusz ma być początkowo ukryty, pozostaw opcję **Default Value** wyłączoną. W sekcji **Autogeneration Options** dodaj kapelusz do listy **GameObject Targets**. Powtórz te czynności dla każdego akcesorium i kliknij **Create Controller**, aby CCK zapisał warstwy i parametry komponentu Animator.

W grze przełącznik pojawia się w sekcji Advanced Settings avatara w menu Quick Menu. Gra synchronizuje jego parametr, dzięki czemu ten sam stan widzą również gracze, którzy dołączą później. Jeśli w danej chwili ma być widoczne tylko jedno akcesorium, użyj pozycji typu **Dropdown** z osobną opcją dla każdego akcesorium.

## Skrypt na propie mocowanym do avatara [#with-a-script-a-wearable-accessory-prop]

Skrypt sprawdza się, gdy potrzebna jest dodatkowa logika, na przykład przechodzenie przez akcesoria po naciśnięciu przycisku, zmiana po upływie określonego czasu albo reakcja na innych graczy. Prop otrzymuje kontekst właściciela `Self` u gracza, który go przywołał, i `Other` u pozostałych. Metoda `SetActive` działa na obiektach podrzędnych propa u każdego klienta, a wszystkie kopie propa mają wspólny identyfikator sieciowy.

### Konfiguracja sceny i hierarchia propa [#scene-setup-prop-hierarchy]

Utwórz pusty obiekt główny z komponentem `CVR Spawnable` i umieść pod nim akcesoria, na przykład kapelusze, okulary i ogon. Przy przesyłaniu propa pozostaw je nieaktywne, ponieważ skrypt sam włączy akcesorium wskazane przez bieżący indeks. Dodaj do obiektu głównego komponent `CVR Attachment`, w polu **Attachment Type** wybierz Bone, a w polu **Bone Type** wybierz Head albo inną kość, do której mają być mocowane akcesoria. Dodaj także kolider i komponent `CVR Pickup Object`, aby można było chwycić prop i upuścić go przy wybranej kości. Na koniec dodaj do obiektu głównego komponent `AccessoryToggle` i uzupełnij `accessories[]`.

Po przywołaniu chwyć prop i przytrzymaj go przy wybranej kości, aby się do niej przymocował. Od tej chwili prop będzie podążał za avatarem na każdym kliencie.

### Fragment kodu odpowiedzialny za przełączanie [#code-highlights]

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

W obecnym module CCK obie metody, `WasPressedThisFrame` i `WasReleasedThisFrame`, zwracają prawdę zarówno przy naciśnięciu, jak i przy zwolnieniu przycisku. Użycie którejkolwiek z nich oznaczałoby więc dwa przełączenia po jednym naciśnięciu. Skrypt zapisuje w `_wasDown` stan z poprzedniej klatki i na tej podstawie reaguje tylko w klatce, w której wykryje wciśnięcie. Szczegóły opisano w [uwagach do CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Odczyt sterowania na kliencie przywołującym prop [#why-only-the-spawner-reads-input]

W każdej maszynie wirtualnej `CVRInput` udostępnia sygnały sterowania lokalnego gracza, więc kopia propa u innego gracza odczytuje naciśnięcie przycisku sprintu właśnie przez niego. Metoda `Update` kontynuuje działanie tylko przy kontekście właściciela `Self`, który występuje wyłącznie na kliencie gracza przywołującego prop. Dzięki temu tylko ten gracz może przełączać akcesoria.

### Sprawdzanie nadawcy wiadomości [#why-verify-the-sender]

Wiadomość `MSG_SET_INDEX` może wysłać każdy klient, ale każda kopia propa przyjmuje ją wyłącznie od gracza wskazanego przez `Prop.GetCurrentProp().GetSpawner()`. Dzięki temu pozostali gracze nie mogą zmieniać akcesoriów.

### Synchronizacja stanu na żądanie [#why-viewers-ask-for-the-state]

U gracza, który dołącza później, kopia propa wczytuje się już po rozesłaniu ostatniej aktualizacji i jej nie otrzymuje. Gotowość do odbioru sygnalizuje sama kopia, wysyłając żądanie `MSG_REQUEST` z metody `Start` do gracza, który przywołał prop. Odpowiedź trafia wyłącznie do gracza, który wysłał żądanie. Gdy żądanie dociera do adresata, maszyna wirtualna nadawcy jest już gotowa odebrać odpowiedź.

## Wskazówki i częste błędy [#tips-and-common-mistakes]

Odczytaj kontekst właściciela raz w `Start` i uzależnij od niego obsługę sterowania. Wysyłaj wiadomości w trybie `Reliable`, ponieważ brak aktualizacji wyglądu łatwo zauważyć, a ponowne wysłanie wiadomości kosztuje niewiele. Sprawdzaj nadawcę każdej wiadomości `MSG_SET_INDEX`, a przed użyciem indeksu ogranicz go do dozwolonego zakresu. Atrybut `[WasmSerialized]` w polu `activeIndex` pozwala skryptowi zacząć od akcesorium wskazanego w panelu Inspector. Metodę `Cycle` oznaczono atrybutem `[ExternallyVisible]`, dzięki czemu może ją też wywołać komponent `CVR Interactable` lub przycisk interfejsu propa, choć wywołanie odniesie skutek wyłącznie u gracza, który przywołał prop.

W obecnym buildzie gry pozostaw skrypt na propie, ponieważ na obiekcie głównym avatara `SetActive` zgłasza wyjątek, sprawdzanie kontekstu właściciela nigdy nie daje wyniku pozytywnego, a wiadomości gracza korzystającego z avatara są odrzucane. Sprawdzanie zakresu blokuje też przełączanie obiektów spoza hierarchii propa. Ogranicz częstotliwość wysyłania wiadomości na wzór przykładu, w którym skrypt wysyła je wyłącznie z `Cycle` lub w odpowiedzi na żądanie, nigdy przy każdym wywołaniu `Update`. Unikaj `Debug.Log` w często wykonywanych fragmentach kodu, ponieważ każdy wpis w logu wymaga wywołania hosta.

## Walidator [#validator]

Wklej skrypt do [walidatora](../../validator.mdx) i wybierz kontekst **Prop**, ponieważ skrypt nie korzysta z funkcji dostępnych wyłącznie w światach. Po przełączeniu na kontekst **Avatar** walidator zgłosi, że `GameObject.SetActive` powoduje wyjątek. To właśnie dlatego skrypt należy do propa.

## Rozbudowa przykładu [#extending-it]

Aby obsłużyć stroje z własnymi nazwami, zastąp `int activeIndex` numerem stroju przypisanym do grupy obiektów podrzędnych. Do przełączania gestem odczytuj `CVRInput.GripLeft` i `CVRInput.GripRight`, po czym wywołaj `Cycle` po wykryciu wybranej kombinacji chwytów. Jeśli każdemu akcesorium ma towarzyszyć osobny dźwięk, odtwórz go jednokrotnie z komponentu `AudioSource` na obiekcie podrzędnym w metodzie `Apply`.

## Pełny kod źródłowy [#full-source]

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

[Przykłady dla avatarów](/wasm/examples/avatar/) zawierają wykaz wywołań dostępnych obecnie w skryptach avatara, a poradnik [Pisanie skryptów dla propów](/wasm/prop-scripting/) omawia sterowanie i własność propów. Przykład [Rzut kostką](/wasm/examples/prop/dice-roller/) wykorzystuje ten sam mechanizm synchronizacji na żądanie. Zasady odczytu i zapisu sygnałów sterowania opisuje strona [CVR Input](../../api/cvr-input.md), a model dostępu omawiają [Uprawnienia](../../permissions.md).
