---
title: "Awatar: Przełączanie akcesoriów"
description: "Dwa sposoby przełączania akcesoriów awatara w obecnej kompilacji gry. Możesz użyć przełącznika w Advanced Settings bez skryptu albo przymocować do awatara rekwizyt ze skryptem, który zmienia akcesoria po kolei i synchronizuje wybór u wszystkich graczy."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

W obecnej kompilacji gry skrypt na samym awatarze nie może niczego pokazać ani ukryć. W tym przykładzie przełączysz akcesoria na dwa sposoby. Bez kodu wystarczy przełącznik w Advanced Settings komponentu `CVR Avatar`. Zmienia on widoczność akcesorium, a gra synchronizuje jego stan. W wersji ze skryptem akcesoria są częścią rekwizytu mocowanego do awatara. Gracz, który przywołał rekwizyt, przełącza je po kolei przyciskiem sprintu, a skrypt rozsyła wybór w trybie `Reliable`. Gdy kopia rekwizytu wczyta się u innego gracza później, poprosi gracza, który go przywołał, o aktualny stan.

## Dlaczego skrypt działa na rekwizycie

W obecnej kompilacji gry są trzy niezależne powody, dla których skrypt na awatarze nie może przełączać akcesoriów.

Po pierwsze, główny obiekt awatara nie dostaje kontekstu właściciela, więc każda składowa, która sprawdza dostęp, zgłasza `WasmAccessDeniedException`. Dostęp sprawdzają między innymi `GameObject.SetActive`, `Renderer.enabled` i `transform`, przez co skrypt nie może zmieniać obiektów potomnych awatara.

Po drugie, `WasmUtils.GetOwnerContext()` zwraca `None` u każdego klienta, więc nie pozwala odróżnić gracza korzystającego z awatara od pozostałych. Możesz za to porównać `Avatar.GetCurrentAvatar().GetWearer()` z `LocalPlayer.PlayerObject`, bo żadne z tych wywołań nie sprawdza dostępu.

Po trzecie, wiadomości od gracza korzystającego z awatara nie docierają do pozostałych kopii tego awatara. Każda maszyna wirtualna dostaje identyfikator sieciowy wyznaczony z nazwy jej głównego obiektu. U pozostałych klientów twój awatar jest pod obiektem gracza nazwanym twoim identyfikatorem użytkownika. U ciebie jest pod obiektem `_PLAYERLOCAL`, dlatego twoja kopia ma inny identyfikator niż pozostałe. Wysyłane przez ciebie partie wiadomości zawierają ten identyfikator. Pozostali klienci je odrzucają, chyba że odbiorca ma skrypt na własnym awatarze, który może je odebrać. Pozostali gracze mogą wymieniać wiadomości między swoimi kopiami twojego awatara, bo te kopie mają wspólny identyfikator.

Strona [Przykłady dla awatarów](index.md#current-state-on-402-preview3-wasm44) wymienia wszystkie wywołania, które działają na awatarze.

## Bez skryptu z przełącznikiem w Advanced Settings

Jeśli chcesz tylko pokazywać i ukrywać akcesoria, użyj tego sposobu. Działa z dowolną liczbą akcesoriów i nie wymaga kodu.

Wybierz główny obiekt awatara i otwórz komponent `CVR Avatar`. Rozwiń **Advanced Settings**, dodaj pozycję typu **Toggle** i nadaj jej nazwę, na przykład `Hat`. Zostaw **Default Value** wyłączone, jeśli kapelusz ma być początkowo ukryty. W **Autogeneration Options** dodaj kapelusz do **GameObject Targets**. Powtórz to dla każdego akcesorium, a potem kliknij **Create Controller**, żeby CCK zapisał warstwy i parametry komponentu Animator.

W grze znajdziesz przełącznik w Advanced Settings awatara w Quick Menu. Gra synchronizuje parametr, więc wszyscy widzą ten sam stan, także gracze, którzy dołączą później. Jeśli naraz ma być widoczne tylko jedno akcesorium, użyj pozycji **Dropdown** z jedną opcją na każde akcesorium.

## Ze skryptem na rekwizycie mocowanym do awatara

Sięgnij po skrypt, jeśli chcesz przełączać akcesoria po kolei przyciskiem, zmieniać je po upływie określonego czasu albo reagować na innych graczy. Rekwizyt ma kontekst właściciela `Self` u gracza, który go przywołał, i `Other` u pozostałych. `SetActive` działa na obiektach potomnych rekwizytu u każdego klienta, a wszystkie kopie rekwizytu mają ten sam identyfikator sieciowy.

### Konfiguracja sceny (hierarchia rekwizytu)

Utwórz pusty główny obiekt z komponentem `CVR Spawnable` i dodaj akcesoria (kapelusze, okulary, ogon) jako obiekty potomne. Przed przesłaniem zostaw je nieaktywne. Skrypt włączy akcesorium o wybranym indeksie. Dodaj `CVR Attachment` do głównego obiektu, ustaw **Attachment Type** na Bone, a **Bone Type** na Head lub kość, do której mają być przymocowane akcesoria. Dodaj też collider i `CVR Pickup Object`, żeby dało się chwycić rekwizyt i upuścić go na tej kości. Na koniec dodaj komponent `AccessoryToggle` do głównego obiektu i uzupełnij `accessories[]`.

Po przywołaniu rekwizytu chwyć go i przytrzymaj przy kości, żeby go przymocować. Od tej chwili będzie podążał za twoim awatarem u każdego klienta.

### Najważniejszy fragment kodu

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

### Dlaczego skrypt sam wykrywa naciśnięcie

W obecnym module CCK `WasPressedThisFrame` i `WasReleasedThisFrame` zwracają prawdę przy każdej zmianie stanu przycisku, zarówno po naciśnięciu, jak i po puszczeniu. Jedno krótkie naciśnięcie przełączyłoby więc akcesorium dwa razy. Skrypt przechowuje stan z poprzedniej klatki w `_wasDown` i reaguje tylko w klatce, w której przycisk został wciśnięty. Więcej szczegółów znajdziesz w [uwagach do CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Dlaczego liczy się tylko sterowanie gracza, który przywołał rekwizyt

W każdej maszynie wirtualnej `CVRInput` zawiera sygnały sterowania lokalnego gracza. Gdy inny gracz naciśnie przycisk sprintu, jego klient odczyta właśnie to naciśnięcie. `Update` kończy działanie od razu, jeśli kontekst właściciela jest inny niż `Self`. Ten warunek pozwala przełączać akcesoria tylko graczowi, który przywołał rekwizyt.

### Dlaczego skrypt sprawdza nadawcę

Każdy klient może wysłać `MSG_SET_INDEX`. Kopia rekwizytu akceptuje tę wiadomość tylko od gracza zwróconego przez `Prop.GetCurrentProp().GetSpawner()`. Dzięki temu inni gracze nie mogą zmieniać twoich akcesoriów.

### Dlaczego pozostali gracze proszą o stan

Jeśli ktoś dołączy później, jego klient wczyta rekwizyt już po ostatniej wysłanej aktualizacji. Jego kopia wysyła wtedy wiadomość `MSG_REQUEST` do gracza, który przywołał rekwizyt. Wysyła ją w `Start`, a odpowiedź trafia tylko do pytającego. Żądanie wychodzi z maszyny wirtualnej gracza, który dołączył, więc gdy dotrze do adresata, ta maszyna będzie już gotowa odebrać odpowiedź.

## Wskazówki i częste błędy

Odczytaj kontekst właściciela raz w `Start` i na tej podstawie zdecyduj, czy obsługiwać sterowanie. Wysyłaj w trybie `Reliable`, bo brak aktualizacji wyglądu łatwo zauważyć, a jej ponowne wysłanie niewiele kosztuje. Sprawdzaj nadawcę każdego `MSG_SET_INDEX` i ogranicz indeks do dozwolonego zakresu przed użyciem. Dzięki `[WasmSerialized]` na polu `activeIndex` skrypt zacznie od akcesorium wybranego w panelu Inspector. Metoda `Cycle` ma atrybut `[ExternallyVisible]`, więc może ją też wywołać `CVR Interactable` lub przycisk interfejsu rekwizytu. Efekt da tylko wywołanie u gracza, który przywołał rekwizyt.

W obecnej kompilacji gry zostaw skrypt na rekwizycie. Na głównym obiekcie awatara `SetActive` zgłasza wyjątek, sprawdzenie właściciela nigdy się nie udaje, a wiadomości gracza korzystającego z awatara są odrzucane. Przełączanie obiektów poza rekwizytem też nie działa, bo sprawdzanie zakresu je odrzuca. Wysyłaj wiadomości tylko wtedy, gdy trzeba. Skrypt wysyła je wyłącznie z `Cycle` i w odpowiedzi na prośbę, więc nie robi tego przy każdym `Update`. Unikaj `Debug.Log` w często wykonywanym kodzie, bo każdy wpis do logu to wywołanie hosta.

## Walidator

Wklej skrypt do [walidatora](../../validator.mdx) i wybierz kontekst **Prop**. Skrypt nie używa niczego, co byłoby dostępne tylko w świecie. Jeśli wybierzesz kontekst **Avatar**, walidator wskaże, że `GameObject.SetActive` zgłasza wyjątek. Dlatego skrypt działa na rekwizycie.

## Jak rozbudować przykład

Jeśli chcesz nadać nazwy strojom, zastąp `int activeIndex` numerem zestawu, który wskazuje grupę obiektów potomnych. Jeśli chcesz przełączać gestem, odczytuj `CVRInput.GripLeft` i `CVRInput.GripRight`, a po wykryciu wybranej kombinacji wywołaj `Cycle`. Żeby każde akcesorium miało własny dźwięk, odtwórz jednorazowo dźwięk z komponentu `AudioSource` na obiekcie potomnym w `Apply`.

## Pełny kod źródłowy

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

## Powiązane strony

[Przykłady dla awatarów](/wasm/examples/avatar/) wymieniają wywołania, które obecnie działają na awatarach. [Pisanie skryptów dla rekwizytów](/wasm/prop-scripting/) opisuje sterowanie i własność rekwizytów. [Rzut kością](/wasm/examples/prop/dice-roller/) stosuje tę samą synchronizację na żądanie. Zasady odczytu i zapisu sygnałów sterowania znajdziesz na stronie [CVR Input](../../api/cvr-input.md), a model dostępu na stronie [Uprawnienia](../../permissions.md).
