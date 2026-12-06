---
title: "Tilbehørsvalg for avatarer"
description: "To måter å bytte avatartilbehør på i gjeldende spillbuild. Bruk et vekslevalg i Advanced Settings uten skript, eller fest en prop med et skript som veksler mellom tilbehørsobjektene og synkroniserer valget for alle som ser avataren."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Et skript på selve avataren kan verken vise eller skjule objekter i gjeldende spillbuild, men eksemplet viser to løsninger som fungerer. Med et vekslevalg i Advanced Settings på `CVR Avatar` kan du vise og skjule tilbehør uten kode, mens spillet synkroniserer valget. Skriptløsningen legger tilbehøret i en prop som kan festes til avataren. Spilleren som setter ut proppen, bruker sprintknappen til å bla gjennom tilbehøret, og skriptet sender valget med `Reliable`. Når en annen spiller laster inn sin kopi senere, ber kopien om gjeldende tilstand fra spilleren som satte ut proppen.

## Begrensninger for skript på avataren [#why-the-script-is-not-on-the-avatar]

I gjeldende spillbuild er det tre begrensninger som hver for seg hindrer avatarskript i å vise og skjule tilbehør.

For det første får avatarens rotobjekt ingen eierkontekst, så alle medlemmer som kontrollerer tilgangen, kaster `WasmAccessDeniedException`. Tilgangskontrollen gjelder `GameObject.SetActive`, `Renderer.enabled` og `transform`, og skriptet kan derfor ikke endre sine egne underordnede objekter.

For det andre returnerer `WasmUtils.GetOwnerContext()` verdien `None` på alle klienter, slik at skriptet ikke kan bruke eierkonteksten til å skille mellom spilleren som bruker avataren, og dem som ser den. Skriptet kan derimot sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, siden ingen av kallene kontrollerer tilgangen.

For det tredje når meldingene fra spilleren som bruker avataren, aldri frem til avatarkopiene på de andre klientene. Hver VM får en nettverks-ID basert på navnet på rotobjektet. På de andre klientene ligger avataren under et spillerobjekt som har spillerens bruker-ID som navn. På spillerens egen klient ligger den under `_PLAYERLOCAL`, så denne kopien får en annen nettverks-ID. Når spilleren sender meldinger i puljer, følger denne ID-en med. De andre klientene forkaster meldingene eller leverer dem til skriptet på mottakerens egen avatar hvis den har et slikt skript. De som ser avataren, kan fortsatt sende meldinger til hverandre fordi kopiene deres deler nettverks-ID.

[Eksempler på avatarskript](index.md#current-state-on-402-preview3-wasm44) har en fullstendig oversikt over kall som fungerer i avatarskript.

## Vekslevalg uten skript i Advanced Settings [#without-a-script-advanced-settings-toggle]

Et vekslevalg passer når du bare skal vise og skjule objekter. Oppsettet krever ingen kode og fungerer uansett hvor mange tilbehørsobjekter du har.

Velg avatarens rotobjekt og åpne `CVR Avatar`-komponenten. Utvid **Advanced Settings**, legg til en oppføring av typen **Toggle** og gi den et navn, for eksempel `Hat`. La **Default Value** stå av hvis hatten skal være skjult i utgangspunktet. Finn **GameObject Targets** under **Autogeneration Options**, legg til hatten og gjenta oppsettet for hvert tilbehørsobjekt. Klikk til slutt på **Create Controller**, slik at CCK oppretter Animator-lagene og Animator-parameterne.

I spillet ligger vekslevalget i avatarens Advanced Settings i Quick Menu. Spillet synkroniserer parameteren slik at alle ser samme tilstand, også spillere som blir med senere. Skal bare ett tilbehørsobjekt vises om gangen, bruker du en oppføring av typen **Dropdown** med ett valg per objekt.

## Tilbehørsskript på en prop [#with-a-script-a-wearable-accessory-prop]

Bruk et skript hvis du vil veksle mellom tilbehørsobjektene med en knapp eller et tidsur, eller la skriptet reagere på andre spillere. Proppen får eierkonteksten `Self` på klienten til spilleren som satte den ut, og `Other` på alle andre klienter. På alle klienter kan skriptet bruke `SetActive` på proppens egne underordnede objekter, og alle kopiene av proppen deler nettverks-ID.

### Sceneoppsett og objekthierarki [#scene-setup-prop-hierarchy]

Opprett et tomt rotobjekt med en `CVR Spawnable`-komponent, og legg tilbehøret, for eksempel hatter, briller eller en hale, inn som underordnede objekter. La objektene være inaktive ved opplasting, siden skriptet aktiverer objektet som svarer til gjeldende indeks. Legg en `CVR Attachment`-komponent på rotobjektet, velg Bone under **Attachment Type** og sett **Bone Type** til Head eller beinet der tilbehøret skal sitte. Gi rotobjektet en collider og en `CVR Pickup Object`-komponent, slik at du kan gripe proppen og slippe den på beinet. Legg deretter til `AccessoryToggle`-komponenten på rotobjektet og fyll ut `accessories[]`.

Når du har satt ut proppen, griper du den og holder den inntil beinet for å feste den. Fra da av følger proppen avataren på alle klienter.

### Sentrale kodeutdrag [#code-highlights]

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

### Registrering av knappetrykk i skriptet [#why-the-press-is-detected-by-hand]

I gjeldende CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` sann når knappen trykkes inn og når den slippes, så ett trykk ville ha byttet tilbehør to ganger. Skriptet lagrer tilstanden fra forrige bilde i `_wasDown` og bytter bare i bildet der knappen trykkes inn. [Begrensninger i CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) beskriver dette nærmere.

### Inndata fra spilleren som satte ut proppen [#why-only-the-spawner-reads-input]

I hver VM inneholder `CVRInput` inndata fra den lokale spilleren, så et trykk på sprintknappen på en annen spillers klient kommer fra den spilleren. `Update` returnerer straks hvis eierkonteksten ikke er `Self`. Det er den bare på klienten til spilleren som satte ut proppen, og dermed er det bare denne spilleren som kan bytte tilbehør.

### Kontroll av meldingsavsender [#why-verify-the-sender]

Selv om alle klienter kan sende `MSG_SET_INDEX`, godtar hver kopi bare meldinger fra spilleren som `Prop.GetCurrentProp().GetSpawner()` returnerer. Dermed kan andre spillere ikke bytte tilbehøret.

### Tilstandsforespørsler ved senere innlasting [#why-viewers-ask-for-the-state]

Spillere som blir med senere, har gått glipp av den siste meldingen om valgt tilbehør når de laster inn proppen. Kopien deres sender derfor `MSG_REQUEST` fra `Start` til spilleren som satte ut proppen, og svaret går bare til spilleren som ba om det. Forespørselen kommer fra denne spillerens egen VM og kan dermed først nå frem når den virtuelle maskinen er klar til å ta imot svaret.

## Råd og vanlige feil [#tips-and-common-mistakes]

Les eierkonteksten én gang i `Start` og bruk den til å avgjøre om skriptet skal lese inndata. Bruk `Reliable`, for spillere legger lett merke til at et tilbehørsbytte uteblir, og det koster lite å sende meldingen på nytt. Kontroller avsenderen av hver `MSG_SET_INDEX`-melding, og begrens indeksen til det gyldige området før du bruker den. Med `[WasmSerialized]` på `activeIndex` starter skriptet med tilbehøret du velger i Inspector. Siden `Cycle` er merket med `[ExternallyVisible]`, kan også en `CVR Interactable`-komponent eller en knapp i proppens brukergrensesnitt kalle metoden, men bare kall fra spilleren som satte ut proppen, får virkning.

Skriptet må ligge på proppen i gjeldende spillbuild. På avatarens rotobjekt kaster `SetActive` et unntak, kontrollen av eierkonteksten mislykkes hver gang, og de andre klientene forkaster meldingene fra spilleren som bruker avataren. Skriptet kan heller ikke veksle objekter utenfor proppen, fordi de faller utenfor tilgangsområdet. Send meldinger så sjelden som mulig. Skriptet sender bare meldinger fra `Cycle` eller som svar på en forespørsel, aldri ved hvert kall til `Update`. Unngå `Debug.Log` i kode som kjøres ofte, siden hver loggmelding krever et vertskall.

## Validering [#validator]

Lim inn skriptet i [validatoren](../../validator.mdx) og velg konteksten **Prop**, siden ingen av funksjonene er forbeholdt verdener. Bytter du til **Avatar**, melder validatoren at `GameObject.SetActive` kaster et unntak. Det er derfor skriptet ligger på en prop.

## Mulige utvidelser [#extending-it]

Hvis du vil bruke navngitte antrekk, kan du erstatte `int activeIndex` med et antrekksnummer som svarer til en gruppe underordnede objekter. For å bytte tilbehør med en håndbevegelse kan du lese `CVRInput.GripLeft` og `CVRInput.GripRight` og kalle `Cycle` ved en kombinasjon du selv velger. Hvis hvert tilbehørsobjekt skal ha en egen lyd, kan du bruke en `AudioSource` på et underordnet objekt og spille av lyden én gang i `Apply`.

## Fullstendig kildekode [#full-source]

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

## Videre lesing [#related]

[Eksempler på avatarskript](/wasm/examples/avatar/) har en oversikt over kall som fungerer i avatarskript i gjeldende spillbuild, mens [Veiledning i propskripting](/wasm/prop-scripting/) beskriver inndata og eierskap for propper. [Terningkast](/wasm/examples/prop/dice-roller/) bruker samme synkronisering med forespørsler. Reglene for å lese og skrive inndata står under [CVR Input](../../api/cvr-input.md), og tilgangsmodellen er beskrevet under [Tillatelser](../../permissions.md).
