---
title: "Tilbehørsvalg for avatarer"
description: "Veksle avatartilbehør i CVR med vekslevalg i Advanced Settings uten skript eller med en bærbar prop der et skript synkroniserer valget for andre spillere."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "5f06f12b4ab4"
---

Eksemplet viser hvordan du kan vise og skjule tilbehør som hatter, briller og en hale på avataren. I gjeldende spillbuild kan et skript på selve avataren ikke gjøre dette. Det finnes to løsninger som fungerer: et vekslevalg i Advanced Settings på avataren, helt uten kode, eller en prop som festes til avataren. Skriptet på proppen veksler mellom tilbehøret med sprintknappen og synkroniserer valget for dem som kjører skriptet.

## Begrensninger for skript på avataren [#why-the-script-is-not-on-the-avatar]

I gjeldende spillbuild er det tre begrensninger som hver for seg hindrer avatarskript i å vise og skjule tilbehør.

Alle kall som leser eller skriver til et Unity-objekt, mislykkes i avatarskript, også på avatarens egne underordnede objekter. Både `GameObject.SetActive`, `Renderer.enabled` og `transform` kaster unntak med en melding som forklarer årsaken, for eksempel `requires Self scope, the target object is ExternalContent.` ved skriving eller `requires Any owner context, this script runs as None.` ved lesing.

Dessuten returnerer `WasmUtils.GetOwnerContext()` verdien `None` på alle klienter og kan dermed ikke skille spilleren som bruker avataren, fra dem som ser den. Det går derimot an å sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`.

Til slutt kommer nettverksmeldinger mellom spillerens egen avatarkopi og de andre spillernes kopier aldri frem, uansett retning. Kopier på klientene til to spillere som ser avataren, kan kommunisere med hverandre. Spilleren som bruker avataren og skal bestemme tilbehøret, kan ikke delta.

[Eksempler for avatarer](index.md#what-runs-on-an-avatar-today) viser hvilke kall som fortsatt fungerer i avatarskript.

## Vekslevalg uten skript i Advanced Settings [#without-a-script-advanced-settings-toggle]

Velg denne løsningen hvis du bare skal vise og skjule objekter. Den krever ingen kode, fungerer med et valgfritt antall tilbehørsobjekter og fungerer også på standardgrenen av spillet.

1. Velg avatarens rotobjekt og åpne `CVR Avatar`-komponenten.
2. Utvid Advanced Settings og legg til en oppføring. Sett typen til Toggle, gi den et navn som `Hat`, og la Default Value stå av hvis hatten skal være skjult i utgangspunktet.
3. Legg til hatten i GameObject Targets under Autogeneration Options.
4. Gjenta for hvert tilbehørsobjekt, og trykk deretter på Create Controller slik at CCK oppretter Animator-lagene og Animator-parameterne.

I spillet finner du vekslevalget under avatarens Advanced Settings i Quick Menu. Spillet synkroniserer parameteren slik at alle ser samme tilstand, også spillere som blir med senere. Hvis bare ett tilbehørsobjekt skal vises om gangen, bruker du en oppføring av typen Dropdown med ett alternativ per tilbehørsobjekt.

## Tilbehørsskript på en prop som festes til avataren [#with-a-script-a-wearable-accessory-prop]

Bruk et skript hvis du vil veksle mellom tilbehørsobjekter med en knapp eller et tidsur, eller reagere på andre spillere. En prop har funksjonene avataren mangler. `WasmUtils.GetOwnerContext()` returnerer `Self` på klienten til spilleren som satte ut proppen, og `Other` på alle andre klienter. `SetActive` fungerer på proppens egne underordnede objekter på alle klienter, og hver kopi av den samme proppen mottar meldingene de andre kopiene sender.

Bare spillere som tillater proppens skript gjennom innholdsfilteret Scripts, ser valget. Med standardfilteret gjelder det deg og vennene dine. Alle andre får proppen uten en kopi av skriptet og ser den slik du bygde den, med alt tilbehøret inaktivt. Bruk vekslevalget i Advanced Settings ovenfor hvis spillere som ikke er vennene dine, også skal se tilbehøret.

### Sceneoppsett for proppen [#scene-setup-prop]

1. Opprett et tomt GameObject som rotobjekt for proppen og legg til en `CVR Spawnable`-komponent.
2. Legg tilbehøret under rotobjektet og la objektene være inaktive. Skriptet aktiverer objektet som er valgt.
3. Legg en `CVR Attachment` på rotobjektet. Sett Attachment Type til Bone, Bone Type til Head (eller beinet der tilbehøret skal sitte) og Max Attachment Distance til en liten verdi, slik at proppen bare festes når du holder den ved det aktuelle beinet.
4. Legg til en collider og en `CVR Pickup Object` på rotobjektet slik at du kan gripe proppen.
5. Legg til en `CVR Interactable` med en handling for utløseren `OnPickupDrop`, der operasjonen Method Call kaller `CVRAttachment.Attach`, og en handling for `OnPickupGrab` som kaller `CVRAttachment.DeAttach`. [CVR Attachment](/cck/components/cvr-attachment) forklarer feltene.
6. Legg til `AccessoryToggle`-komponenten på rotobjektet og dra tilbehørsobjektene inn i `Accessories`. `Active Index` angir hvilket tilbehørsobjekt som vises når proppen settes ut. Med `-1` vises ingen.

Grip proppen etter at du har satt den ut, hold den inntil hodet og slipp den. Deretter følger den avataren på alle klienter.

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

`CVRInput.GetButtonDown` returnerer sann så lenge knappen holdes inne, mens Unitys `Input.GetButtonDown` bare gjør det i bildet der knappen trykkes inn. I gjeldende CCK-modul returnerer både `CVRInput.WasPressedThisFrame` og `WasReleasedThisFrame` sann hver gang knappens tilstand endres, både når den trykkes inn og når den slippes. Ett trykk ville derfor byttet tilbehør to ganger. Skriptet lagrer tilstanden fra forrige bilde i `_wasDown` og reagerer bare i bildet der knappen trykkes inn. Uttrykket `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` gjør det samme uten et eget felt. [Begrensninger i CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) beskriver dette nærmere.

### Inndata fra spilleren som satte ut proppen [#why-only-the-spawner-reads-input]

`CVRInput` inneholder alltid inndata fra den lokale spilleren. På klienten til en som ser proppen, kommer et trykk på sprintknappen derfor fra denne spilleren. `Update` returnerer straks med mindre skriptet kjører på klienten til spilleren som satte ut proppen. Dermed er det bare du som styrer tilbehøret ditt.

### Kontroll av meldingsavsender [#why-verify-the-sender]

Alle klienter kan sende `MSG_SET_INDEX`. Hver kopi godtar bare meldingen fra spilleren som `Prop.GetCurrentProp().GetSpawner()` returnerer. Dermed kan andre spillere ikke bytte tilbehøret ditt.

### Tilstandsforespørsler ved senere innlasting [#why-viewers-ask-for-the-state]

En spiller som blir med senere, laster inn proppen etter at du sendte den siste meldingen og har gått glipp av den. Spillerens kopi sender derfor `MSG_REQUEST` fra `Start` til spilleren som satte ut proppen, som svarer bare spilleren som spurte. Siden forespørselen kommer fra denne spillerens egen kopi, kan den først komme frem når kopien kjører og kan ta imot svaret.

## Testing [#test-it]

I gjeldende spillbuild setter Build & Test ikke ut propper (ChilloutVR viser "Loading local test prop", men ingenting dukker opp). Last derfor opp proppen. For å sjekke at sprintknappen veksler mellom tilbehørsobjektene, holder det å sette ut og feste proppen på din egen klient. Test synkroniseringen ved å bli med i en instans med en annen klient (en annen spiller eller en annen konto), og sett ut og fest proppen på den første klienten. Den andre spilleren må være vennen din eller ha satt Scripts-filteret for propper til Show for at klienten deres skal kjøre proppens skript.

1. Trykk på sprintknappen på klienten til spilleren som satte ut proppen. Tilbehøret byttes på begge klientene.
2. Trykk på sprintknappen på den andre klienten. Ingenting endres, siden bare inndata fra spilleren som satte ut proppen, har virkning.
3. La den andre klienten forlate instansen og bli med igjen. Kopien ber om gjeldende tilbehør og viser det.

Hvis ingenting skjer, åpner du spilloggen (se [Spillogger](/logs/)) og ser etter unntak fra skriptet.

## Råd og vanlige feil [#tips-and-common-mistakes]

Les eierkonteksten én gang i `Start` og bruk den til å avgjøre om skriptet skal behandle inndata. Send med `Reliable`, for spillere legger lett merke til at et tilbehørsbytte uteblir, og det koster lite å sende meldingen på nytt. Kontroller avsenderen av hver `MSG_SET_INDEX`-melding og begrens indeksen til det gyldige området før du bruker den. Med `[WasmSerialized]` på `activeIndex` begynner skriptet med tilbehøret du velger i Inspector. Siden `Cycle` er merket med `[ExternallyVisible]`, kan også en `CVR Interactable` eller en knapp i proppens brukergrensesnitt kalle metoden, men bare kall fra spilleren som satte ut proppen, får virkning.

I gjeldende spillbuild må du unngå å flytte skriptet til avatarens rotobjekt. Der kaster `SetActive` unntak, kontrollen av eierkonteksten mislykkes hver gang, og meldingene fra spilleren som bruker avataren, når ingen andre. Det går heller ikke an å vise og skjule objekter utenfor proppen, fordi et propskript bare kan endre objekter i sin egen prop. Send meldinger sjelden (skriptet sender bare fra `Cycle` og som svar på forespørsler, aldri ved hvert kall til `Update`). Unngå `Debug.Log` i kode som kjøres for hvert bilde.

## Validering [#validator]

Lim inn skriptet i [validatoren](../../validator.mdx) og velg konteksten Prop. Ingen av funksjonene er forbeholdt verdener. Bytter du til konteksten Avatar, melder validatoren at `GameObject.SetActive` kaster unntak. Det er nettopp derfor skriptet ligger på en prop.

## Mulige utvidelser [#extending-it]

Hvis du vil ha navngitte antrekk, kan du erstatte `int activeIndex` med et antrekksnummer som svarer til grupper av underordnede objekter. For å bytte tilbehør med en håndbevegelse leser du `CVRInput.GripLeft` og `CVRInput.GripRight` og kaller `Cycle` ved en kombinasjon du selv velger. Hvis hvert tilbehørsobjekt skal ha en egen lyd, spiller du av lyden én gang på en underordnet `AudioSource` i `Apply`.

## Fullstendig kildekode [#full-source]

Skriptet er laget for en prop. Du kan også laste det ned fra [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

## Relaterte emner [#related]

[Eksempler for avatarer](/wasm/examples/avatar/) viser hvilke kall avatarskript kan bruke i dag, mens [Veiledning i propskripting](/wasm/prop-scripting/) beskriver inndata og eierskap for propper. [Terningkast](/wasm/examples/prop/dice-roller/) bruker samme synkronisering med forespørsler. Reglene for lesing og skriving av inndata står under [CVR Input](../../api/cvr-input.md), og tilgangsmodellen er beskrevet under [Tillatelser](../../permissions.md).
