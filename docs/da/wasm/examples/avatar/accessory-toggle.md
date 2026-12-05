---
title: "Avatar: Skift tilbehør"
description: "To måder at skifte avatartilbehør i det nuværende klientbuild. Brug en Toggle i Advanced Settings uden script, eller fastgør en prop med et script, der skifter tilbehør og holder klienterne synkroniseret."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

I det nuværende klientbuild kan et script på selve avataren ikke vise eller skjule objekter. Du kan i stedet bruge en Toggle i Advanced Settings på komponenten `CVR Avatar`. Så klarer spillet synkroniseringen uden kode. Vil du styre skiftet med kode, kan du lægge tilbehøret i en prop, som du fastgør til avataren. Spilleren, der spawnede proppen, skifter til næste stykke tilbehør med sprintknappen, og valget sendes med `Reliable`. En klient, der indlæser proppen senere, beder spilleren om den aktuelle tilstand.

## Derfor ligger scriptet på en prop

I det nuværende klientbuild er der tre begrænsninger, som hver især er nok til at forhindre et avatarscript i at skifte tilbehør.

Avatarens rodobjekt får ingen ejerkontekst, så alle medlemmer med adgangskontrol kaster `WasmAccessDeniedException`. Adgangskontrollen omfatter `GameObject.SetActive`, `Renderer.enabled` og `transform`, så scriptet kan ikke ændre sine egne underobjekter.

`WasmUtils.GetOwnerContext()` returnerer desuden `None` på alle klienter. Scriptet kan derfor ikke bruge metoden til at se, hvem der bærer avataren. Du kan dog sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, da begge kald kører uden adgangskontrol.

Endelig når beskeder fra den spiller, der bærer avataren, aldrig frem til de andre kopier af den. Hver virtuel maskine får sit netværks-id fra rodobjektets navn. Hos alle andre ligger din avatar under et spillerobjekt, der er opkaldt efter dit bruger-id. På din egen klient ligger den under `_PLAYERLOCAL`, så din kopi får et andet id end de øvrige. Beskedpakker, du sender, bruger dit lokale id og afvises hos alle andre, medmindre de ender i modtagerens eget avatarscript, hvis der er et. De andre spillere kan stadig sende beskeder til hinanden, fordi deres kopier har samme id.

[Eksempler til avatarer](index.md#current-state-on-402-preview3-wasm44) viser alle de kald, der virker på en avatar.

## Uden script med en Toggle i Advanced Settings

Brug denne metode, hvis du bare vil vise og skjule tilbehør. Den virker med et vilkårligt antal stykker tilbehør og kræver ingen kode.

Vælg avatarens rodobjekt og åbn komponenten `CVR Avatar`. Udvid **Advanced Settings**, tilføj en indstilling, og vælg **Toggle** som type. Giv den et navn som `Hat`, og lad **Default Value** være slået fra, hvis hatten skal være skjult fra start. Find **Autogeneration Options**, og tilføj hatten til **GameObject Targets**. Gentag for hvert stykke tilbehør, og klik på **Create Controller**, så CCK opretter Animator-lagene og -parametrene.

I spillet finder du indstillingen under avatarens Advanced Settings i Quick Menu. Spillet synkroniserer parameteren, så alle ser samme tilstand, også spillere, der kommer ind senere. Hvis du kun vil vise ét stykke tilbehør ad gangen, skal du bruge en **Dropdown** med én valgmulighed pr. stykke tilbehør.

## Med et script på en prop til avataren

Brug et script, hvis du f.eks. vil bladre med en knap, skifte efter et tidsinterval eller reagere på andre spillere. En prop får ejerkonteksten `Self` hos spilleren, der spawnede den, og `Other` hos alle andre. `SetActive` virker på proppens egne underobjekter på alle klienter, og alle kopier af proppen har samme netværks-id.

### Opsætning af scenen (proppens hierarki)

Opret et tomt rodobjekt med komponenten `CVR Spawnable`, og læg tilbehøret (hatte, briller, en hale) under det som underobjekter. Lad dem være deaktiveret ved upload, så scriptet kan aktivere objektet for det valgte indeks. Tilføj en `CVR Attachment` til rodobjektet, sæt **Attachment Type** til Bone og **Bone Type** til Head (eller den knogle, tilbehøret skal sidde på), og tilføj en collider og en `CVR Pickup Object`, så du kan gribe proppen og slippe den på knoglen. Tilføj derefter komponenten `AccessoryToggle` til rodobjektet, og udfyld `accessories[]`.

Når du har spawnet proppen, skal du gribe den og holde den ved knoglen for at fastgøre den. Derefter følger den din avatar på alle klienter.

### Uddrag af koden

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

### Derfor registrerer scriptet selv, hvornår du trykker

I det nuværende CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` sand, hver gang knappen skifter tilstand, både når du trykker, og når du slipper. Et enkelt kort tryk ville derfor skifte tilbehør to gange. Scriptet gemmer knaptilstanden fra det forrige billede i `_wasDown` og reagerer kun i det billede, hvor knappen trykkes ned. [Begrænsninger i CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) beskriver det nærmere.

### Derfor læser kun spilleren, der spawnede proppen, input

I hver virtuel maskine indeholder `CVRInput` input fra den lokale spiller. Et tryk på sprintknappen hos en anden spiller stammer derfor fra den spiller. `Update` afslutter straks kaldet, medmindre ejerkonteksten er `Self`. Det er den kun hos spilleren, der spawnede proppen, så kun den spiller kan skifte tilbehør.

### Derfor kontrollerer scriptet afsenderen

Alle klienter kan sende `MSG_SET_INDEX`. Hver kopi accepterer kun beskeden fra den spiller, som `Prop.GetCurrentProp().GetSpawner()` returnerer. Det forhindrer andre spillere i at skifte dit tilbehør.

### Derfor beder nye klienter om tilstanden

En spiller, der kommer ind senere, indlæser proppen efter din seneste opdatering og er derfor gået glip af den. Spillerens kopi sender `MSG_REQUEST` fra `Start` til den spiller, der spawnede proppen, som kun svarer den pågældende spiller. Når anmodningen kommer fra den nye spillers egen virtuelle maskine, er den allerede klar til at modtage svaret.

## Tips og typiske fejl

Læs ejerkonteksten én gang i `Start`, og brug den til at afgøre, om du skal reagere på input. Send med `Reliable`. En mistet opdatering af tilbehøret er let at få øje på, og det koster kun lidt trafik at sende den igen. Kontrollér afsenderen for hver `MSG_SET_INDEX`, og begræns indekset til det gyldige interval, før du bruger det. Med `[WasmSerialized]` på `activeIndex` starter scriptet med det tilbehør, du vælger i Inspector. `Cycle` er markeret med `[ExternallyVisible]`, så en `CVR Interactable` eller en knap på proppens brugerflade også kan kalde metoden. Kaldet virker kun hos spilleren, der spawnede proppen.

Lad scriptet blive på proppen i det nuværende klientbuild. På avatarens rodobjekt kaster `SetActive` en undtagelse, ejerkontrollen mislykkes, og beskederne fra spilleren, der bærer avataren, bliver afvist. Du kan heller ikke skifte objekter uden for proppen, fordi kontrollen af adgangsområdet afviser det. Hold antallet af beskeder nede. Scriptet sender kun fra `Cycle` og som svar på en anmodning, aldrig fra hvert `Update`. Undgå `Debug.Log` i kode, der kører ofte, da hver loglinje kræver et værtskald.

## Validator

Indsæt scriptet i [validatoren](../../validator.mdx), og vælg konteksten **Prop**. Scriptet bruger kun kald, der også findes uden for verdener. Hvis du skifter til **Avatar**, viser validatoren, at `GameObject.SetActive` kaster en undtagelse. Derfor ligger scriptet på en prop.

## Udvid eksemplet

Hvis du vil have navngivne sæt tøj, kan du erstatte `int activeIndex` med et nummer, der peger på en gruppe underobjekter for hvert sæt. Vil du skifte med en håndgestus, så læs `CVRInput.GripLeft` og `CVRInput.GripRight`, og kald `Cycle` ved en kombination, du selv vælger. Skal hvert stykke tilbehør have sin egen lyd, så brug et underobjekt med `AudioSource`, og afspil lyden én gang i `Apply`.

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

## Se også

[Eksempler til avatarer](/wasm/examples/avatar/) viser, hvad avatarscripts kan kalde i det nuværende klientbuild, og [guiden til prop-scripting](/wasm/prop-scripting/) gennemgår input og ejerskab for props. [Terningekasteren](/wasm/examples/prop/dice-roller/) bruger også en anmodning til at synkronisere. Se [CVR Input](../../api/cvr-input.md) for reglerne for at læse og skrive input og [Tilladelser](../../permissions.md) for adgangsmodellen.
