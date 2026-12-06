---
title: "Til- og fravalg af avatartilbehør"
description: "I det nuværende klientbuild kan en Toggle i Advanced Settings styre tilbehør uden et script. En prop fastgjort til avataren kan også skifte tilbehør via et script og synkronisere valget hos alle, der ser avataren."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Et script på selve avataren kan ikke vise eller skjule objekter i det nuværende klientbuild, så eksemplet viser de to metoder, der virker. En Toggle under Advanced Settings på komponenten `CVR Avatar` skifter tilbehøret, og spillet synkroniserer valget, uden at der skal skrives kode. Hvis du vil styre skiftet med et script, kan du lægge tilbehøret i en prop, der fastgøres til avataren. Spilleren, der spawnede proppen, bruger sprintknappen til at gå videre til næste stykke tilbehør, hvorefter scriptet sender valget med `Reliable`. Hvis en anden spillers klient først indlæser proppen senere, beder den spilleren, der spawnede proppen, om den aktuelle tilstand.

## Hvorfor kan et avatarscript ikke skifte tilbehør? [#why-the-script-is-not-on-the-avatar]

I det nuværende klientbuild er hver af de følgende tre begrænsninger i sig selv nok til at forhindre et avatarscript i at skifte tilbehør.

For det første får avatarens rodobjekt ingen ejerkontekst, så alle medlemmer med adgangskontrol kaster `WasmAccessDeniedException`. Det gælder også `GameObject.SetActive`, `Renderer.enabled` og `transform`, og derfor kan scriptet ikke ændre sine egne underobjekter.

For det andet returnerer `WasmUtils.GetOwnerContext()` værdien `None` på alle klienter, så metoden ikke kan skelne mellem spilleren, der bruger avataren, og de spillere, der ser den. Scriptet kan dog sammenligne `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, fordi begge kald kører uden adgangskontrol.

For det tredje når beskeder fra spilleren, der bruger avataren, aldrig frem til de andre kopier af den. Hver virtuel maskine får sit netværks-id fra rodobjektets navn. Avatarens rodobjekt ligger under et spillerobjekt, der på spillerens egen klient hedder `_PLAYERLOCAL`, mens det på de andre klienter er opkaldt efter spillerens bruger-id. Spillerens egen kopi får derfor et andet netværks-id end de øvrige. Grupper af beskeder fra den kopi har det lokale netværks-id, så de andre klienter enten afviser dem eller leverer dem til deres egen spillers avatarscript, hvis der findes et. De spillere, der ser avataren, kan stadig sende beskeder til hinandens kopier, fordi deres kopier har samme id.

[Eksempler til avatarer](index.md#current-state-on-402-preview3-wasm44) gennemgår alle de kald, der virker fra et avatarscript.

## Tilbehør uden script via Advanced Settings [#without-a-script-advanced-settings-toggle]

Hvis tilbehøret blot skal kunne vises og skjules, kan du bruge Advanced Settings til så mange stykker tilbehør, som du har brug for, uden at skrive kode.

Vælg avatarens rodobjekt, og åbn komponenten `CVR Avatar`. Udvid **Advanced Settings**, og tilføj en indstilling af typen **Toggle**. Giv indstillingen et navn, f.eks. `Hat`, og lad **Default Value** være slået fra, hvis hatten skal være skjult fra start. Gå til **Autogeneration Options**, og tilføj hatten til **GameObject Targets**. Gentag opsætningen for hvert stykke tilbehør, og vælg derefter **Create Controller**, så CCK opretter de tilhørende Animator-lag og Animator-parametre.

I spillet vises indstillingen under avatarens Advanced Settings i Quick Menu. Spillet synkroniserer parameteren, så alle ser samme tilbehør, også spillere, der kommer ind senere. Skal kun ét stykke tilbehør kunne vises ad gangen, så vælg typen **Dropdown** med én valgmulighed for hvert stykke tilbehør.

## Tilbehør med script på en prop [#with-a-script-a-wearable-accessory-prop]

Brug et script, hvis tilbehøret f.eks. skal skifte i rækkefølge ved tryk på en knap eller styres af en timer eller andre spilleres handlinger. På klienten hos spilleren, der spawnede proppen, får den ejerkonteksten `Self`, mens den får `Other` på de andre klienter. `SetActive` virker på proppens egne underobjekter på alle klienter, og det fælles netværks-id gør, at alle kopier kan udveksle beskeder.

### Opsætning af scenen (proppens hierarki) [#scene-setup-prop-hierarchy]

Opret et tomt rodobjekt med komponenten `CVR Spawnable`, og placér tilbehøret, f.eks. hatte, briller eller en hale, som underobjekter. Lad alle tilbehørsobjekter være inaktive ved upload, da scriptet aktiverer det objekt, der svarer til det aktuelle indeks. Tilføj komponenten `CVR Attachment` til rodobjektet, sæt **Attachment Type** til Bone, og vælg Head under **Bone Type** eller den knogle, tilbehøret skal sidde på. Tilføj en collider og komponenten `CVR Pickup Object`, så du kan gribe proppen og slippe den på knoglen. Sæt til sidst komponenten `AccessoryToggle` på rodobjektet, og udfyld `accessories[]`.

Når proppen er spawnet, så grib den, og hold den ved knoglen for at fastgøre den. Den følger derefter din avatar på alle klienter.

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

I det nuværende CCK-modul returnerer både `WasPressedThisFrame` og `WasReleasedThisFrame` sand, uanset om knappen trykkes ned eller slippes. Et kort tryk ville derfor skifte tilbehør to gange. Scriptet gemmer i stedet knaptilstanden fra forrige billede i `_wasDown`, så det kun reagerer i det billede, hvor knappen trykkes ned. [Begrænsninger i CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) uddyber denne adfærd.

### Input fra spilleren, der spawnede proppen [#why-only-the-spawner-reads-input]

I hver virtuel maskine afspejler `CVRInput` den lokale spillers input, så når en spiller, der ser avataren, trykker på sprintknappen, registreres trykket på den spillers egen klient. `Update` afslutter straks, medmindre ejerkonteksten er `Self`. Kun klienten hos spilleren, der spawnede proppen, har den ejerkontekst, så kun den spiller kan skifte tilbehøreren
### Kontrol af beskedens afsender [#why-verify-the-sender]

Alle klienter kan sende `MSG_SET_INDEX`, men hver kopi af proppen accepterer kun beskeden fra den spiller, som `Prop.GetCurrentProp().GetSpawner()` returnerer. Dermed kan andre spillere ikke skifte tilbehøret.

### Synkronisering ved sen indlæsning [#why-viewers-ask-for-the-state]

En spiller, der kommer ind senere, går glip af den seneste opdatering, fordi klienten først indlæser proppen, efter at opdateringen er sendt. Spillerens kopi af proppen sender derfor `MSG_REQUEST` fra `Start` til spilleren, der spawnede proppen. Svaret sendes kun til den nye spiller. Når anmodningen når frem, er den nye spillers virtuelle maskine allerede klar til at modtage svaret, fordi det var den, der sendte anmodningen.

## Anbefalinger og typiske fejl [#tips-and-common-mistakes]

Læs ejerkonteksten én gang i `Start`, så scriptet kan bruge den til at afgøre, om det skal reagere på input. Send med `Reliable`, da det er let at se, når en opdatering af tilbehøret mangler, og det kun koster lidt trafik at sende den igen. Kontrollér afsenderen af hver `MSG_SET_INDEX`, og sørg for, at scriptet afgrænser indekset til det gyldige interval, før det bruger værdien. Med `[WasmSerialized]` på `activeIndex` starter scriptet med det tilbehør, der svarer til det indeks, du vælger i Inspector. Metoden `Cycle` har attributten `[ExternallyVisible]`, så komponenten `CVR Interactable` eller en knap i proppens brugerflade også kan kalde den, selv om kaldet kun har virkning hos spilleren, der spawnede proppen.

Lad scriptet blive på proppen i det nuværende klientbuild, da `SetActive` kaster en undtagelse på avatarens rodobjekt, ejerkontrollen altid fejler, og de andre klienter afviser beskeder fra spilleren, der bruger avataren. Kontrollen af adgangsområdet afviser også forsøg på at slå objekter uden for proppen til eller fra. Begræns antallet af beskeder. I eksemplet sender scriptet kun fra `Cycle` eller som svar på en anmodning, aldrig ved hvert kald til `Update`. Undgå `Debug.Log` i kode, der kører ofte, fordi hver besked til loggen kræver et værtskald.

## Validator [#validator]

Indsæt scriptet i [validatoren](../../validator.mdx), og vælg **Prop**, da ingen af kaldene er forbeholdt verdener. Hvis du vælger **Avatar**, markerer validatoren, at `GameObject.SetActive` kaster en undtagelse, hvilket er grunden til, at scriptet ligger på en prop.

## Mulige udvidelser [#extending-it]

Hvis du vil bruge navngivne tøjsæt, så erstat `int activeIndex` med et sætnummer, der svarer til en gruppe underobjekter. Læs `CVRInput.GripLeft` og `CVRInput.GripRight`, hvis tilbehøret skal kunne skiftes med en håndgestus, og kald `Cycle`, når scriptet registrerer den kombination, du har valgt. Hvis hvert stykke tilbehør skal have sin egen lyd, så afspil den én gang fra et underobjekt med en komponent af typen `AudioSource`, når `Apply` kører.

## Komplet kildekode [#full-source]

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

[Eksempler til avatarer](/wasm/examples/avatar/) gennemgår de kald, der virker fra avatarscripts i det nuværende klientbuild, mens [vejledningen til propscripts](/wasm/prop-scripting/) beskriver input og ejerskab for props. [Terningekasteren](/wasm/examples/prop/dice-roller/) bruger samme form for synkronisering via anmodninger. Reglerne for læsning og skrivning af input står i [CVR Input](../../api/cvr-input.md), og adgangsmodellen er beskrevet under [Tilladelser](../../permissions.md).
