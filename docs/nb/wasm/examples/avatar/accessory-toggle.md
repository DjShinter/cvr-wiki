---
title: "Avatar: Vis og skjul tilbehør"
description: "To måter å vise og skjule avatartilbehør i gjeldende spillbygg. Bruk et vekslevalg i Advanced Settings eller en rekvisitt du kan feste til avataren, med et skript som blar gjennom tilbehøret og synkroniserer valget for alle."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

I gjeldende spillbygg kan et skript på selve avataren verken vise eller skjule objekter. Eksemplet viser to måter du likevel kan bytte tilbehør på. Med et vekslevalg i Advanced Settings på `CVR Avatar` viser eller skjuler du tilbehøret uten kode, og spillet synkroniserer valget. Bruker du skript, legger du tilbehøret i en rekvisitt som festes til avataren. Spilleren som setter den ut, blar gjennom tilbehøret med sprintknappen. Valget sendes med `Reliable`, og spillere som laster inn sin kopi senere, ber om gjeldende tilstand.

## Hvorfor skriptet ligger på rekvisitten

I gjeldende spillbygg er det tre ting som hindrer et avatarskript i å vise og skjule tilbehør. Hver av dem er nok alene.

For det første får avatarroten ingen eierkontekst. Alle medlemmer som kjører en tilgangskontroll, kaster derfor `WasmAccessDeniedException`. Både `GameObject.SetActive`, `Renderer.enabled` og `transform` har tilgangskontroll, så skriptet kan ikke endre sine egne underobjekter.

For det andre returnerer `WasmUtils.GetOwnerContext()` verdien `None` på alle klienter. Skriptet kan derfor ikke bruke den til å avgjøre hvem som har på seg avataren. Du kan sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, siden begge kallene kjører uten tilgangskontroll.

For det tredje kommer meldingene fra spilleren som har på seg avataren, aldri fram til de andre kopiene. Hver virtuelle maskin får en nettverks-ID fra navnet på rotobjektet. På andre klienter ligger avataren din under et spillerobjekt med bruker-ID-en din som navn. På din egen klient ligger avataren under `_PLAYERLOCAL`, så din kopi får en annen nettverks-ID enn de andres. Meldingspakkene du sender, får denne ID-en. Andre klienter forkaster dem, eller så havner de i skriptet på mottakerens egen avatar hvis den har et. Spillere som ser avataren din, kan fortsatt nå hverandre, siden kopiene deres har samme ID.

[Eksempler for avatarer](index.md#current-state-on-402-preview3-wasm44) viser hvilke kall som fungerer på en avatar.

## Vekslevalg i Advanced Settings uten skript

Bruk denne løsningen hvis du bare vil vise og skjule objekter. Den fungerer uansett hvor mange tilbehørsobjekter du har, og krever ingen kode.

Velg avatarroten og åpne komponenten `CVR Avatar`. Utvid **Advanced Settings** og legg til en oppføring. Sett typen til **Toggle**, gi oppføringen et navn som `Hat`, og la **Default Value** være av hvis hatten skal være skjult når avataren lastes inn. Under **Autogeneration Options** legger du hatten til i **GameObject Targets**. Gjenta for hvert tilbehørsobjekt og trykk på **Create Controller**, slik at CCK oppretter Animator-lagene og Animator-parameterne.

I spillet finner du vekslevalget under avatarens Advanced Settings i Quick Menu. Spillet synkroniserer parameteren, så alle ser det samme, også spillere som blir med senere. Hvis du bare vil vise ett tilbehørsobjekt om gangen, bruker du en **Dropdown**-oppføring med ett alternativ per objekt.

## Skript på en rekvisitt du kan feste til avataren

Bruk et skript hvis du trenger logikk, for eksempel for å bla gjennom tilbehøret med en knapp eller et tidsur, eller reagere på andre spillere. Rekvisitten får eierkonteksten `Self` på klienten til spilleren som satte den ut, og `Other` på de andre klientene. `SetActive` fungerer på rekvisittens egne underobjekter på alle klienter, og alle kopiene av rekvisitten har samme nettverks-ID.

### Sceneoppsett (rekvisittens hierarki)

Lag et tomt rotobjekt med en `CVR Spawnable`-komponent, og legg tilbehøret (hatter, briller, en hale) under det. La objektene være inaktive når du laster opp. Skriptet aktiverer objektet som svarer til gjeldende indeks. Legg til en `CVR Attachment` på rotobjektet, sett **Attachment Type** til Bone og **Bone Type** til Head (eller beinet der tilbehøret skal sitte). Gi rotobjektet en kolliderer og en `CVR Pickup Object` slik at du kan gripe rekvisitten og slippe den på beinet. Legg deretter komponenten `AccessoryToggle` til på rotobjektet og fyll ut `accessories[]`.

Når du har satt ut rekvisitten, griper du den og holder den inntil beinet for å feste den. Deretter følger den avataren din på alle klienter.

### Utdrag fra koden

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

### Hvorfor skriptet selv registrerer knappetrykket

I gjeldende CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` sann hver gang knappen endrer tilstand, både når du trykker den inn og når du slipper den. Ett trykk ville dermed ha byttet tilbehør to ganger. Skriptet lagrer knappetilstanden fra forrige bilde i `_wasDown` og bytter bare tilbehør i bildet der knappen trykkes inn. [Begrensninger i CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) beskriver dette nærmere.

### Hvorfor bare spilleren som satte ut rekvisitten, styrer den

På hver klient inneholder `CVRInput` inndataene fra brukeren på den aktuelle klienten. Et trykk på sprintknappen på en annen spillers klient kommer derfor fra den spilleren. `Update` avsluttes tidlig hvis eierkonteksten ikke er `Self`. Bare klienten din har den konteksten når du har satt ut rekvisitten, så det er du som styrer tilbehøret.

### Hvorfor avsenderen sjekkes

Alle klienter kan sende `MSG_SET_INDEX`. Hver kopi godtar meldinger bare fra spilleren som `Prop.GetCurrentProp().GetSpawner()` returnerer. Det hindrer andre spillere i å bytte tilbehøret ditt.

### Hvorfor andre spillere ber om tilstanden

Spillere som blir med senere, laster inn rekvisitten etter den siste utsendingen og går glipp av den. Kopien deres sender `MSG_REQUEST` fra `Start` til spilleren som satte ut rekvisitten, som svarer bare den som spurte. Siden forespørselen kommer fra mottakerens egen virtuelle maskin, kan den først komme fram når den virtuelle maskinen kan ta imot svaret.

## Tips og vanlige feil

Les eierkonteksten én gang i `Start` og bruk den til å avgjøre om skriptet skal lese inndata. Send med `Reliable`. Det er lett å legge merke til en kosmetisk oppdatering som uteblir, og det koster lite å sende den på nytt. Sjekk avsenderen av hver `MSG_SET_INDEX` og hold indeksen innenfor gyldig område før du bruker den. Med `[WasmSerialized]` på `activeIndex` får skriptet startverdien du velger i Inspector. `Cycle` er merket med `[ExternallyVisible]`, så en `CVR Interactable` eller en knapp i brukergrensesnittet på rekvisitten kan også kalle den. Bare kallet fra spilleren som satte ut rekvisitten, får effekt.

La skriptet ligge på rekvisitten i gjeldende spillbygg. På avatarroten kaster `SetActive` et unntak, eierkontrollen slipper aldri gjennom og meldingene fra spilleren som har på seg avataren, forkastes. Tilgangskontrollen avviser også endringer på objekter utenfor rekvisitten. Send meldinger sjelden. Skriptet sender bare fra `Cycle` og som svar på en forespørsel, aldri ved hver `Update`. Unngå `Debug.Log` i kode som kjører ofte, for hver logglinje krever et vertskall.

## Validator

Lim inn skriptet i [validatoren](../../validator.mdx) og velg konteksten **Prop**. Skriptet bruker ingen funksjoner som er forbeholdt verdener. Bytter du til **Avatar**, viser validatoren at `GameObject.SetActive` kaster et unntak. Derfor ligger skriptet på en rekvisitt.

## Bygg videre

Hvis du vil ha antrekk med navn, kan du erstatte `int activeIndex` med et antrekksnummer som svarer til en gruppe underobjekter. Vil du bytte tilbehør med en håndbevegelse, leser du `CVRInput.GripLeft` og `CVRInput.GripRight` og kaller `Cycle` når du får kombinasjonen du har valgt. Hvis hvert tilbehørsobjekt skal ha sin egen lyd, kan du spille den av én gang fra en `AudioSource` på et underobjekt i `Apply`.

## Hele kildekoden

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

## Relatert

[Eksempler for avatarer](/wasm/examples/avatar/) viser hvilke kall avatarskript kan bruke i dag, og [Skripting for rekvisitter](/wasm/prop-scripting/) beskriver inndata og eierskap for rekvisitter. [Terningkast](/wasm/examples/prop/dice-roller/) bruker samme synkronisering med forespørsler. Se [CVR Input](../../api/cvr-input.md) for reglene for lesing og skriving av inndata og [Tillatelser](../../permissions.md) for tilgangsmodellen.
