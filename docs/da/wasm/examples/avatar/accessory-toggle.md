---
title: "Til- og fravalg af avatartilbehør"
description: "To måder at vise og skjule avatartilbehør på i det nuværende klientbuild: en Toggle i Advanced Settings uden script eller en prop med et script, der skifter tilbehøret og synkroniserer valget hos de spillere, der kører scriptet."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Eksemplet viser, hvordan du kan vise og skjule tilbehør som hatte, briller og en hale på din avatar. I det nuværende klientbuild kan et script på selve avataren ikke gøre det. Siden gennemgår derfor de to metoder, der virker: en Toggle i avatarens Advanced Settings helt uden kode og en prop, som du bærer på avataren, hvor scriptet skifter tilbehør med sprintknappen og synkroniserer valget hos de spillere, der kører scriptet.

## Begrænsninger for scripts på avataren [#why-the-script-is-not-on-the-avatar]

I det nuværende klientbuild er der tre begrænsninger, som hver især forhindrer et avatarscript i at skifte tilbehør.

For det første fejler alle kald, der læser eller skriver til et Unity-objekt, fra et avatarscript, selv på avatarens egne underobjekter. `GameObject.SetActive`, `Renderer.enabled` og `transform` kaster alle en undtagelse med en begrundelse, f.eks. `requires Self scope, the target object is ExternalContent.` ved skrivning eller `requires Any owner context, this script runs as None.` ved læsning.

For det andet returnerer `WasmUtils.GetOwnerContext()` værdien `None` på alle klienter, så metoden ikke kan skelne mellem spilleren, der bruger avataren, og en anden spiller, der ser den. Det virker dog at sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`.

For det tredje når netværksbeskeder mellem spillerens egen kopi af avataren og alle andres kopier aldrig frem i nogen af retningerne. Kopier på to andre spilleres klienter kan sende beskeder til hinanden, men spilleren, der bruger avataren og skal bestemme tilbehøret, kan ikke deltage.

[Eksempler til avatarer](index.md#what-runs-on-an-avatar-today) viser, hvilke kald et avatarscript stadig kan foretage.

## Tilbehør uden script via Advanced Settings [#without-a-script-advanced-settings-toggle]

Brug denne metode, hvis du blot vil vise og skjule objekter. Den virker med et vilkårligt antal stykker tilbehør uden at kræve kode og fungerer også på spillets standardgren.

1. Vælg avatarens rodobjekt, og åbn komponenten `CVR Avatar`.
2. Udvid Advanced Settings, og tilføj en post. Vælg typen Toggle, giv posten et navn som `Hat`, og lad Default Value være slået fra, hvis hatten skal være skjult fra start.
3. Tilføj hatten til GameObject Targets under Autogeneration Options.
4. Gentag for hvert stykke tilbehør, og tryk derefter på Create Controller, så CCK opretter Animator-lagene og Animator-parametrene.

I spillet vises indstillingen under avatarens Advanced Settings i Quick Menu. Spillet synkroniserer parameteren, så alle ser samme tilstand, også spillere, der kommer ind senere. Hvis kun ét stykke tilbehør skal vises ad gangen, så brug i stedet en post af typen Dropdown med én valgmulighed pr. stykke tilbehør.

## Tilbehør med script på en prop [#with-a-script-a-wearable-accessory-prop]

Brug et script, hvis tilbehøret f.eks. skal skifte med en knap, styres af en timer eller reagere på andre spilleres handlinger. En prop understøtter alle de funktioner, der mangler på avataren. `WasmUtils.GetOwnerContext()` returnerer `Self` på klienten hos spilleren, der spawnede proppen, og `Other` på alle andre klienter. `SetActive` virker på proppens egne underobjekter på alle klienter, og hver kopi af den samme spawnede prop modtager de beskeder, som de øvrige kopier sender.

Kun spillere, hvis indholdsfilter Scripts tillader, at proppens script kører, ser det valgte tilbehør. Med standardfilteret gælder det dig og dine venner. Alle andre har ingen kopi af scriptet og ser proppen, som du byggede den, med alt tilbehør inaktivt. Hvis spillere uden for din venneliste også skal kunne se tilbehøret, så brug indstillingen i Advanced Settings ovenfor.

### Opsætning af scenen (prop) [#scene-setup-prop]

1. Opret et tomt GameObject som proppens rodobjekt, og tilføj komponenten `CVR Spawnable`.
2. Placér tilbehøret som underobjekter, og lad dem være inaktive. Scriptet aktiverer det valgte objekt.
3. Tilføj komponenten `CVR Attachment` til rodobjektet. Sæt Attachment Type til Bone, Bone Type til Head (eller den knogle, tilbehøret skal sidde på), og angiv en lille værdi i Max Attachment Distance, så proppen kun fastgøres, når du holder den ved knoglen.
4. Tilføj en collider og komponenten `CVR Pickup Object` til rodobjektet, så du kan gribe proppen.
5. Tilføj en `CVR Interactable` med en handling for triggeren `OnPickupDrop`, hvor operationen Method Call kalder `CVRAttachment.Attach`, og en handling for `OnPickupGrab`, der kalder `CVRAttachment.DeAttach`. Felterne er beskrevet under [CVR Attachment](/cck/components/cvr-attachment).
6. Tilføj komponenten `AccessoryToggle` til rodobjektet, og træk tilbehørsobjekterne ind i `Accessories`. `Active Index` angiver, hvilket tilbehør der vises ved spawn, hvor `-1` betyder, at intet vises.

Når proppen er spawnet, så grib den, hold den ved hovedet, og slip den. Derefter følger den din avatar på alle klienter.

### Kodeuddrag [#code-highlights]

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

### Registrering af knaptryk i scriptet [#why-the-press-is-detected-by-hand]

`CVRInput.GetButtonDown` er sand, så længe knappen holdes nede, hvor Unitys `Input.GetButtonDown` kun er sand i det billede, hvor knappen trykkes ned. I det nuværende CCK-modul returnerer både `CVRInput.WasPressedThisFrame` og `WasReleasedThisFrame` sand ved enhver ændring af knaptilstanden, både når knappen trykkes ned, og når den slippes. Et kort tryk ville derfor skifte tilbehør to gange. Scriptet gemmer tilstanden fra forrige billede i `_wasDown` og reagerer kun i det billede, hvor knappen trykkes ned. Udtrykket `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` gør det samme uden et felt. Se [begrænsninger i CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) for flere detaljer.

### Input fra spilleren, der spawnede proppen [#why-only-the-spawner-reads-input]

`CVRInput` afspejler altid den lokale spillers input, så et tryk på sprintknappen på en anden spillers klient kommer fra den spiller selv. `Update` afslutter straks, medmindre scriptet kører på klienten hos spilleren, der spawnede proppen. Dermed er det kun dig, der styrer tilbehøret.

### Kontrol af beskedens afsender [#why-verify-the-sender]

Alle klienter kan sende `MSG_SET_INDEX`. Hver kopi accepterer kun beskeden fra den spiller, som `Prop.GetCurrentProp().GetSpawner()` returnerer, så andre spillere ikke kan ændre dit tilbehør.

### Synkronisering ved sen indlæsning [#why-viewers-ask-for-the-state]

En spiller, der kommer ind senere, indlæser proppen efter den seneste udsendelse af tilstanden og er derfor gået glip af den. Den nye spillers kopi sender selv `MSG_REQUEST` fra `Start` til spilleren, der spawnede proppen, som kun svarer den nye spiller. Fordi anmodningen kommer fra den nye spillers egen kopi, kan den først nå frem, når kopien kører og kan modtage svaret.

## Afprøvning [#test-it]

Build & Test spawner ikke props i det nuværende klientbuild (ChilloutVR viser "Loading local test prop", og intet dukker op), så upload proppen. Det er nok at spawne og fastgøre den på din egen klient for at kontrollere, at sprintknappen skifter tilbehør. Afprøv synkroniseringen ved at tilslutte en anden klient til samme instans (en anden spiller eller en anden konto), og spawn og fastgør proppen på den første klient. Den anden spiller skal være din ven eller have indholdsfilteret Scripts for props sat til Show, før spillerens klient kører proppens script.

1. Tryk på sprintknappen på den klient, der spawnede proppen. Tilbehøret skifter på begge klienter.
2. Tryk på sprintknappen på den anden klient. Intet ændrer sig, da kun input fra spilleren, der spawnede proppen, tæller.
3. Lad den anden klient forlade instansen og vende tilbage. Dens kopi anmoder om det aktuelle tilbehør og viser det.

Hvis der ikke sker noget, så åbn spillets log (se [Spillets log](/logs/)), og søg efter undtagelser fra scriptet.

## Anbefalinger og typiske fejl [#tips-and-common-mistakes]

Læs ejerkonteksten én gang i `Start`, og brug den til at afgøre, om scriptet skal reagere på input. Send med `Reliable`, da en manglende opdatering af tilbehøret er let at få øje på og kun koster lidt trafik at sende igen. Kontrollér afsenderen af hver `MSG_SET_INDEX`, og begræns indekset til det gyldige interval, før det bruges. Attributten `[WasmSerialized]` på `activeIndex` bevarer valget af starttilbehør fra Inspector i spillet. `Cycle` har attributten `[ExternallyVisible]`, så en `CVR Interactable` eller en knap i proppens brugerflade også kan kalde metoden. Kun kald fra spilleren, der spawnede proppen, har virkning.

Flyt ikke scriptet til avatarens rodobjekt i det nuværende klientbuild. `SetActive` kaster en undtagelse, ejerkontrollen lykkes aldrig, og beskeder fra spilleren, der bruger avataren, når ikke frem til nogen. Forsøg på at slå objekter uden for proppen til eller fra fejler også, fordi et propscript kun kan ændre objekter i sin egen prop. Begræns antallet af beskeder (scriptet sender kun fra `Cycle` og som svar på en anmodning, aldrig ved hvert kald til `Update`), og undgå `Debug.Log` i kode, der kører i hvert billede.

## Validator [#validator]

Indsæt scriptet i [validatoren](../../validator.mdx), og vælg konteksten Prop. Ingen af kaldene er forbeholdt verdener. Hvis du skifter til konteksten Avatar, markerer validatoren, at `GameObject.SetActive` kaster en undtagelse. Det er netop derfor, scriptet ligger på en prop.

## Mulige udvidelser [#extending-it]

Hvis du vil bruge navngivne tøjsæt, så erstat `int activeIndex` med et nummer, der henviser til en gruppe underobjekter. Skal tilbehøret kunne skiftes med en gestus, så læs `CVRInput.GripLeft` og `CVRInput.GripRight`, og kald `Cycle` ved en kombination, du vælger. Hvis hvert stykke tilbehør skal have sin egen lyd, så afspil den én gang fra et underobjekt med `AudioSource` i `Apply`.

## Komplet kildekode [#full-source]

Scriptet er beregnet til en prop. Du kan også hente det som [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

## Relaterede sider [#related]

[Eksempler til avatarer](/wasm/examples/avatar/) viser, hvilke kald avatarscripts kan foretage i det nuværende klientbuild, og [vejledningen til propscripts](/wasm/prop-scripting/) beskriver input og ejerskab for props. [Terningekasteren](/wasm/examples/prop/dice-roller/) bruger samme form for synkronisering via anmodninger. Reglerne for læsning og skrivning af input står under [CVR Input](../../api/cvr-input.md), og adgangsmodellen er beskrevet under [Tilladelser](../../permissions.md).
