---
title: "Avatar: Växling av tillbehör"
description: "Två sätt att växla avatartillbehör i den aktuella spelbuilden. Ett reglage i Advanced Settings fungerar utan skript, medan en prop som fästs på avataren kan växla mellan flera tillbehör med ett skript som synkroniserar valet för alla som ser avataren."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Ett skript på själva avataren kan varken visa eller dölja tillbehör i den aktuella spelbuilden, men det finns två sätt att få samma effekt. Utan skript räcker det med ett reglage i Advanced Settings på komponenten `CVR Avatar`. Reglaget växlar tillbehörets synlighet och spelet synkroniserar inställningen. Med skript ligger tillbehören i en prop som fästs på avataren, där spelaren som spawnade propen kan växla mellan dem med sprintknappen. Skriptet skickar valet med `Reliable`, och om en annan spelares klient läser in propen senare begär den det aktuella tillståndet från spelaren som spawnade propen.

## Begränsningar för skript på avataren [#why-the-script-is-not-on-the-avatar]

I den aktuella spelbuilden finns tre oberoende hinder för att växla tillbehör från ett avatarskript.

Det första hindret är att avatarens rotobjekt saknar ägarkontext, vilket gör att varje medlem med åtkomstkontroll kastar `WasmAccessDeniedException`. Det gäller `GameObject.SetActive`, `Renderer.enabled` och `transform`, så skriptet kan inte ändra avatarens egna barnobjekt.

Det andra är att `WasmUtils.GetOwnerContext()` ger `None` på alla klienter. Anropet kan därför inte avgöra om den lokala spelaren bär avataren eller bara ser den. Det går däremot att jämföra `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, eftersom inget av anropen gör någon åtkomstkontroll.

Det tredje är att meddelanden från spelaren som bär avataren aldrig når de andra kopiorna av den. Varje virtuell maskin får sitt nätverks-ID från rotobjektets namn. På övriga klienter ligger avataren under ett spelarobjekt vars namn bygger på spelarens användar-ID, medan den ligger under `_PLAYERLOCAL` på spelarens egen klient. Den lokala kopian får därför ett annat nätverks-ID än de övriga. Meddelandepaket från den som bär avataren innehåller det ID:t, så de andra klienterna antingen kasserar paketen eller levererar dem till mottagarens eget avatarskript, om ett sådant finns. Spelare som ser avataren kan fortfarande skicka meddelanden till varandra, eftersom deras kopior delar nätverks-ID.

Sidan [Exempel för avatarkontexten](index.md#current-state-on-402-preview3-wasm44) listar alla anrop som fungerar i avatarskript.

## Toggle i Advanced Settings utan skript [#without-a-script-advanced-settings-toggle]

När det räcker att visa och dölja föremål fungerar den här metoden för valfritt antal tillbehör och kräver ingen kod.

Markera avatarens rotobjekt och öppna komponenten `CVR Avatar`. Fäll ut **Advanced Settings**, lägg till en post av typen **Toggle** och ge posten ett namn, till exempel `Hat`. Låt **Default Value** vara avstängt om hatten ska vara dold från början och lägg till hatten i **GameObject Targets** under **Autogeneration Options**. Upprepa för varje tillbehör och klicka sedan på **Create Controller** så att CCK skapar Animator-lagren och parametrarna.

I spelet visas reglaget under avatarens Advanced Settings i Quick Menu. Spelet synkroniserar parametern, så tillbehöret är synligt eller dolt på samma sätt för alla, även för spelare som ansluter senare. Om bara ett tillbehör ska visas åt gången passar i stället en post av typen **Dropdown** med ett alternativ för varje tillbehör.

## Tillbehörsskript på en prop som fästs på avataren [#with-a-script-a-wearable-accessory-prop]

Ett skript behövs för egen logik, exempelvis för att växla tillbehör med en knapp, enligt en timer eller som svar på andra spelares handlingar. En prop får de egenskaper som saknas på avataren. Den har ägarkontexten `Self` på klienten hos spelaren som spawnade propen och `Other` på övriga klienter. `SetActive` fungerar på propens egna barnobjekt på alla klienter, och kopiorna delar nätverks-ID.

### Scenkonfiguration och prophierarki [#scene-setup-prop-hierarchy]

Skapa ett tomt rotobjekt med komponenten `CVR Spawnable` och lägg tillbehören, till exempel hattar, glasögon eller en svans, som barnobjekt. Låt dem vara inaktiva vid uppladdningen, eftersom skriptet aktiverar tillbehöret vid det valda indexet. Lägg till komponenten `CVR Attachment` på rotobjektet och ställ in **Attachment Type** på Bone och **Bone Type** på Head eller det skelettben som tillbehören ska sitta på. Lägg också till en collider och komponenten `CVR Pickup Object` så att propen går att greppa och släppa på skelettbenet. Lägg sedan till komponenten `AccessoryToggle` på rotobjektet och fyll i `accessories[]`.

När propen har spawnats fästs den genom att spelaren greppar den och håller den intill skelettbenet. Därefter följer propen spelarens avatar på alla klienter.

### Kodens centrala delar [#code-highlights]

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

### Skriptets avläsning av knapptryckningar [#why-the-press-is-detected-by-hand]

I den aktuella CCK-modulen returnerar `WasPressedThisFrame` och `WasReleasedThisFrame` båda värdet sant varje gång knappen ändrar tillstånd. Ett enda tryck skulle därför växla tillbehör två gånger, först när knappen trycks in och sedan när den släpps. Skriptet sparar knappens tillstånd från föregående bildruta i `_wasDown` och reagerar bara i den bildruta då knappen trycks in. Se [Begränsningar för CVR:s insignaler](/wasm/api/cvr-input/#caveats-in-module-0086) för en närmare beskrivning.

### Insignaler från spelaren som spawnade propen [#why-only-the-spawner-reads-input]

I varje virtuell maskin innehåller `CVRInput` den lokala spelarens insignaler. På en annan spelares klient motsvarar ett tryck på sprintknappen alltså den spelarens knapptryckning. `Update` fortsätter bara om ägarkontexten är `Self`, vilket bara gäller på klienten hos spelaren som spawnade propen. Därmed kan endast den spelaren växla tillbehör.

### Avsändarkontroll [#why-verify-the-sender]

Alla klienter kan skicka `MSG_SET_INDEX`, men varje kopia godtar bara meddelanden från spelaren som `Prop.GetCurrentProp().GetSpawner()` anger. Det hindrar andra spelare från att ändra tillbehören.

### Begäran om aktuellt tillstånd [#why-viewers-ask-for-the-state]

En spelare som ansluter senare läser in propen efter det senaste utskicket och har därför inte fått tillståndet. I stället för att spelaren som spawnade propen ska behöva avgöra när den nya klienten är redo skickar den nya kopian `MSG_REQUEST` från `Start`. Spelaren som spawnade propen svarar bara den som skickade begäran. Eftersom begäran kommer från den nya spelarens egen virtuella maskin kan den komma fram först när den virtuella maskinen kan ta emot svaret.

## Tips och vanliga misstag [#tips-and-common-mistakes]

Läs ägarkontexten en gång i `Start` och låt den avgöra om skriptet ska läsa av insignaler. Skicka med `Reliable`, eftersom en utebliven ändring syns tydligt och kostar lite att skicka om. Kontrollera avsändaren för varje `MSG_SET_INDEX` och begränsa indexet till giltiga värden före användning. Attributet `[WasmSerialized]` på `activeIndex` gör att tillbehöret som valts i Inspector visas när skriptet startar. Eftersom `Cycle` är märkt med `[ExternallyVisible]` går det också att anropa metoden från en `CVR Interactable` eller en knapp i propens gränssnitt. Bara anrop från spelaren som spawnade propen får effekt.

I den aktuella spelbuilden behöver skriptet ligga kvar på propen. På avatarens rotobjekt kastar `SetActive` ett undantag, kontrollen av ägarkontexten misslyckas varje gång och meddelanden från den som bär avataren kasseras. Kontrollen av åtkomstomfånget hindrar dessutom skriptet från att visa eller dölja objekt utanför propen. Håll nere antalet sändningar. Skriptet skickar bara från `Cycle` och som svar på en begäran, aldrig vid varje `Update`. Undvik även `Debug.Log` i kod som körs ofta, eftersom varje loggmeddelande kräver ett värdanrop.

## Skriptvalideraren [#validator]

Klistra in skriptet i [Skriptvalideraren](../../validator.mdx) och välj kontexten **Prop**, eftersom skriptet inte använder något som är begränsat till världar. Med kontexten **Avatar** visar valideraren att `GameObject.SetActive` kastar ett undantag, vilket förklarar varför skriptet ligger på en prop.

## Vidareutveckling [#extending-it]

För namngivna kläduppsättningar kan `int activeIndex` ersättas med ett nummer som motsvarar en grupp barnobjekt. För att växla tillbehör med en gest läser skriptet av `CVRInput.GripLeft` och `CVRInput.GripRight` och anropar `Cycle` vid en vald kombination. Varje tillbehör kan också få ett eget ljud som spelas upp en gång från ett barnobjekt med `AudioSource` i `Apply`.

## Fullständig källkod [#full-source]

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

## Vidare läsning [#related]

[Exempel för avatarkontexten](/wasm/examples/avatar/) listar anrop som fungerar i avatarskript i den aktuella spelbuilden, medan [Guide till propskript](/wasm/prop-scripting/) beskriver insignaler och ägarskap för props. Exemplet [Tärningskast](/wasm/examples/prop/dice-roller/) synkroniserar tillståndet med samma typ av begäran. Reglerna för läsning och skrivning finns i [CVR:s insignaler](../../api/cvr-input.md) och åtkomstmodellen beskrivs i [Behörigheter](../../permissions.md).
