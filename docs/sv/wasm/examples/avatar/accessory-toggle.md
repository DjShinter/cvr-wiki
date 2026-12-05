---
title: "Avatar: Visa och dölj tillbehör"
description: "Två sätt att växla avatartillbehör i det aktuella spelbygget. Använd Toggle i Advanced Settings utan skript eller fäst en prop vars skript växlar tillbehör och synkroniserar valet för alla som ser avataren."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

I det aktuella spelbygget kan ett skript på själva avataren varken visa eller dölja föremål. Det här exemplet visar två sätt som fungerar. Utan skript växlar du tillbehöret med Toggle under Advanced Settings på komponenten `CVR Avatar`, och spelet synkroniserar valet. Med ett skript lägger du tillbehören i en prop som fästs på avataren. Spelaren som spawnade propen bläddrar bland tillbehören med sprintknappen. Valet skickas med `Reliable`. Om en annan spelare laddar propen senare begär den klienten det aktuella tillståndet från spelaren som spawnade propen.

## Därför sitter skriptet på en prop

I det aktuella spelbygget finns tre hinder för att växla tillbehör med ett avatarskript. Vart och ett räcker för att stoppa det.

Avatarens rotobjekt saknar ägarkontext, så varje medlem som gör en åtkomstkontroll kastar `WasmAccessDeniedException`. `GameObject.SetActive`, `Renderer.enabled` och `transform` gör alla den kontrollen, så skriptet kan inte ändra sina egna barnobjekt.

`WasmUtils.GetOwnerContext()` returnerar `None` på alla klienter, så det anropet kan inte skilja den som bär avataren från andra spelare. Du kan däremot jämföra `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, eftersom båda anropen går igenom utan åtkomstkontroll.

Meddelanden från den som bär avataren når heller aldrig de andra kopiorna av avataren. Varje virtuell maskin får ett nätverks-ID från rotobjektets namn. På alla andra klienter ligger din avatar under ett spelarobjekt som är döpt efter ditt användar-ID. På din egen klient ligger den under `_PLAYERLOCAL`, så din kopia får ett annat nätverks-ID än de andras. Meddelandepaketen du skickar innehåller det ID:t. De andra klienterna slänger dem, eller så når de mottagarens eget avatarskript om det finns ett. Andra som ser din avatar kan fortfarande nå varandra, eftersom deras kopior har samma ID.

[Exempel för avatarkontexten](index.md#current-state-on-402-preview3-wasm44) listar alla anrop som fungerar på en avatar.

## Utan skript med Toggle i Advanced Settings

Om du bara vill visa och dölja föremål räcker det här. Du kan lägga till hur många tillbehör du vill utan att skriva kod.

Markera avatarens rotobjekt och öppna komponenten `CVR Avatar`. Fäll ut **Advanced Settings** och lägg till en post. Välj **Toggle** som typ, ge den ett namn som `Hat` och låt **Default Value** vara av om hatten ska vara dold från början. Gå till **Autogeneration Options** och lägg till hatten i **GameObject Targets**. Upprepa för varje tillbehör och klicka sedan på **Create Controller** så att CCK skriver Animator-lagren och parametrarna.

I spelet hittar du reglaget under avatarens Advanced Settings i Quick Menu. Spelet synkroniserar parametern så att alla ser samma tillstånd, även de som ansluter senare. Om du vill visa ett tillbehör åt gången kan du använda en **Dropdown**-post med ett alternativ per tillbehör.

## Med skript på en prop som du bär

Använd ett skript om du vill bläddra med en knapp eller en timer, eller reagera på andra spelare. En prop får ägarkontexten `Self` på klienten som spawnade den och `Other` på övriga klienter. `SetActive` fungerar på propens egna barnobjekt på alla klienter, och alla kopior delar samma nätverks-ID.

### Förbered scenen (propens hierarki)

Skapa ett tomt rotobjekt med komponenten `CVR Spawnable` och lägg tillbehören (hattar, glasögon eller en svans) under det som barnobjekt. Låt dem vara inaktiva när du laddar upp. Skriptet aktiverar tillbehöret vid det valda indexet. Lägg till `CVR Attachment` på rotobjektet, välj Bone under **Attachment Type** och Head under **Bone Type**, eller välj det skelettben där tillbehöret hör hemma. Lägg till en collider och ett `CVR Pickup Object` så att du kan greppa propen och släppa den på skelettbenet. Lägg sedan till komponenten `AccessoryToggle` på rotobjektet och fyll i `accessories[]`.

När du har spawnat propen, greppa den och håll den intill skelettbenet för att fästa den. Då följer den din avatar på alla klienter.

### Viktiga delar av koden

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

### Därför känner skriptet av knapptryckningen självt

I den aktuella CCK-modulen returnerar både `WasPressedThisFrame` och `WasReleasedThisFrame` sant varje gång knappens tillstånd ändras, både när du trycker och när du släpper. Ett enda tryck skulle alltså stega fram två gånger. Skriptet sparar tillståndet från föregående bildruta i `_wasDown` och reagerar bara i den bildruta då knappen trycks in. Läs mer under [Begränsningar för CVR:s insignaler](/wasm/api/cvr-input/#caveats-in-module-0086).

### Därför läser bara spelaren som spawnade propen insignalerna

I varje virtuell maskin innehåller `CVRInput` den lokala spelarens insignaler. En tryckning på sprintknappen på en annan klients kopia är alltså den spelarens knapptryckning. `Update` avslutas direkt om ägarkontexten inte är `Self`. Villkoret uppfylls bara på klienten som spawnade propen, så bara du kan växla tillbehör på din prop.

### Därför kontrollerar skriptet avsändaren

Alla klienter kan skicka `MSG_SET_INDEX`. Varje kopia godtar det bara från `Prop.GetCurrentProp().GetSpawner()`, så andra spelare kan inte byta dina tillbehör.

### Därför frågar andra klienter efter tillståndet

En spelare som ansluter senare laddar propen efter ditt senaste utskick och har därför missat det. Spelarens kopia skickar `MSG_REQUEST` från `Start` till den som spawnade propen, som svarar enbart den spelaren. Begäran kommer från den nya spelarens egen virtuella maskin och kan därför komma fram först när den virtuella maskinen kan ta emot svaret.

## Tips och vanliga misstag

Läs ägarkontexten en gång i `Start` och använd den för att avgöra om du ska läsa insignaler. Skicka med `Reliable`, eftersom en utebliven visuell ändring är lätt att upptäcka och billig att skicka om. Kontrollera avsändaren för varje `MSG_SET_INDEX` och begränsa indexet till giltiga värden innan du använder det. Med `[WasmSerialized]` på `activeIndex` blir tillbehöret du väljer i Inspector också det som visas när skriptet startar. `Cycle` är märkt med `[ExternallyVisible]`, så en `CVR Interactable` eller en knapp i propens gränssnitt kan också anropa metoden. Bara anrop från spelaren som spawnade propen får effekt.

Låt skriptet sitta kvar på propen i det aktuella spelbygget. På avatarens rotobjekt kastar `SetActive` ett undantag, kontrollen av ägarkontexten går aldrig igenom och meddelanden från den som bär avataren slängs. Du kan heller inte växla objekt utanför propen, eftersom kontrollen av åtkomstomfånget stoppar det. Skicka sparsamt (skriptet skickar bara från `Cycle` eller som svar på en begäran, aldrig vid varje `Update`). Undvik `Debug.Log` i kod som körs ofta, eftersom varje loggning är ett värdanrop.

## Skriptvalideraren

Klistra in skriptet i [Skriptvalideraren](../../validator.mdx) och välj kontexten **Prop**. Skriptet behöver inga funktioner som bara fungerar i världar. Om du väljer **Avatar** visar valideraren att `GameObject.SetActive` kastar ett undantag, vilket är anledningen till att skriptet sitter på en prop.

## Bygg vidare

För namngivna kläduppsättningar kan du ersätta `int activeIndex` med ett nummer som motsvarar en grupp barnobjekt. Om du vill växla med en gest, läs `CVRInput.GripLeft` och `CVRInput.GripRight` och anropa `Cycle` när du känner igen den kombination du vill ha. Om varje tillbehör ska ha ett ljud kan du spela upp det en gång från ett barnobjekt med `AudioSource` i `Apply`.

## Fullständig källkod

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

## Se även

[Exempel för avatarkontexten](/wasm/examples/avatar/) listar vilka anrop avatarskript kan göra i dag. [Skript för props](/wasm/prop-scripting/) tar upp insignaler och ägarskap för props. [Tärningskastare](/wasm/examples/prop/dice-roller/) synkroniserar tillståndet med samma slags begäran. Se [CVR:s insignaler](../../api/cvr-input.md) för reglerna för läsning och skrivning och [Behörigheter](../../permissions.md) för åtkomstmodellen.
