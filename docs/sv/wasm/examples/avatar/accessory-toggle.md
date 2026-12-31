---
title: "Avatar: Växling av tillbehör"
description: "Två sätt att växla avatartillbehör i den aktuella spelbuilden, antingen med en Toggle i Advanced Settings utan skript eller med en skriptstyrd prop som bärs på avataren och synkroniserar valet för de betraktare vars klienter kör skriptet."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Exemplet visar och döljer avatartillbehör som hattar, glasögon och svansar. Ett skript på själva avataren kan inte göra det i den aktuella spelbuilden. Här beskrivs därför två fungerande lösningar, en Toggle i avatarens Advanced Settings helt utan kod och en prop som bärs på avataren, där skriptet växlar mellan tillbehören med sprintknappen och synkroniserar valet för de betraktare vars klienter kör skriptet.

## Begränsningar för skript på avataren [#why-the-script-is-not-on-the-avatar]

Tre omständigheter hindrar avatarskript från att växla tillbehör i den aktuella spelbuilden. Var och en av dem räcker för att funktionen ska misslyckas.

För det första misslyckas varje anrop som läser från eller skriver till ett Unity-objekt i ett avatarskript, även för avatarens egna barnobjekt. `GameObject.SetActive`, `Renderer.enabled` och `transform` kastar alla undantag med en förklaring, exempelvis `requires Self scope, the target object is ExternalContent.` vid skrivning eller `requires Any owner context, this script runs as None.` vid läsning.

För det andra returnerar `WasmUtils.GetOwnerContext()` värdet `None` på alla klienter och kan därmed inte skilja spelaren som bär avataren från en betraktare. En jämförelse mellan `Avatar.GetCurrentAvatar().GetWearer()` och `LocalPlayer.PlayerObject` fungerar däremot.

För det tredje kommer nätverksmeddelanden mellan avatarkopian på klienten där avataren bärs och kopiorna på andra klienter aldrig fram, i någon riktning. Två betraktares klienter kan skicka meddelanden till varandra, men spelaren som bär avataren och ska kunna styra valet kan inte kommunicera med dem.

I [WASM-exempel för avatarer](index.md#what-runs-on-an-avatar-today) anges vilka anrop avatarskript fortfarande kan göra.

## Toggle i Advanced Settings utan skript [#without-a-script-advanced-settings-toggle]

Använd den här lösningen för att enbart visa och dölja objekt. Den fungerar med valfritt antal tillbehör, kräver ingen kod och fungerar även på spelets standardgren.

1. Markera avatarens rotobjekt och öppna komponenten `CVR Avatar`.
2. Expandera Advanced Settings och lägg till en menypost. Välj typen Toggle, ge posten ett namn som `Hat` och låt Default Value vara av om hatten ska vara dold från början.
3. Lägg till hatten i GameObject Targets under Autogeneration Options.
4. Upprepa för varje tillbehör och tryck sedan på Create Controller så att CCK skapar Animator-lagren och parametrarna.

I spelet visas av/på-knappen under avatarens Advanced Settings i Quick Menu. Spelet synkroniserar parametern så att alla betraktare ser samma tillstånd, även spelare som ansluter senare. Om bara ett tillbehör ska visas åt gången används i stället en menypost av typen Dropdown med ett alternativ per tillbehör.

## Skriptstyrd prop med bärbara tillbehör [#with-a-script-a-wearable-accessory-prop]

Använd ett skript när mer styrlogik behövs, exempelvis för att växla tillbehör med en knapp eller timer eller reagera på andra spelare. På en prop fungerar alla de funktioner som saknas på avataren i det här fallet. `WasmUtils.GetOwnerContext()` returnerar `Self` på klienten för spelaren som spawnade propen och `Other` på alla andra klienter. `SetActive` fungerar på propens egna barnobjekt på varje klient och varje kopia av samma spawnade prop tar emot meddelanden från övriga kopior.

Bara betraktare vars innehållsfilter Scripts tillåter att propens skript körs ser det valda tillbehöret. Med standardfiltret gäller det spelaren som spawnade propen och den spelarens vänner. Övriga spelare saknar en kopia av skriptet och ser propen som den byggdes, med alla tillbehör inaktiva. Använd Toggle i Advanced Settings enligt ovan om även spelare utanför vänlistan ska se tillbehöret.

### Scenkonfiguration (prop) [#scene-setup-prop]

1. Skapa ett tomt GameObject som propens rotobjekt och lägg till komponenten `CVR Spawnable`.
2. Lägg till tillbehören som barnobjekt under roten och låt dem vara inaktiva. Skriptet aktiverar det tillbehör som väljs.
3. Lägg till en `CVR Attachment` på rotobjektet. Ange Bone som Attachment Type, Head som Bone Type (eller det skelettben där tillbehören ska sitta) och ett lågt värde för Max Attachment Distance, så att propen bara fästs när den hålls intill det benet.
4. Lägg till en collider och en `CVR Pickup Object` på rotobjektet så att propen går att greppa.
5. Lägg till en `CVR Interactable` med en åtgärd för utlösaren `OnPickupDrop` där operationen Method Call anropar `CVRAttachment.Attach`, och en åtgärd för `OnPickupGrab` som anropar `CVRAttachment.DeAttach`. Fälten beskrivs i [CVR Attachment](/cck/components/cvr-attachment).
6. Lägg till komponenten `AccessoryToggle` på rotobjektet och dra tillbehören till `Accessories`. Fältet `Active Index` anger vilket tillbehör som visas vid spawn. Värdet `-1` innebär att inget visas.

När propen har spawnats, greppa den, håll den vid huvudet och släpp. Därefter följer propen avataren på alla klienter.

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

### Avläsning av knapptryckningar i skriptet [#why-the-press-is-detected-by-hand]

`CVRInput.GetButtonDown` är sant så länge knappen hålls in, till skillnad från Unitys `Input.GetButtonDown` som bara är sant under den bildruta då knappen trycks ned. I den aktuella CCK-modulen returnerar både `CVRInput.WasPressedThisFrame` och `WasReleasedThisFrame` sant varje gång knappens tillstånd ändras, både när den trycks ned och när den släpps. Ett knapptryck skulle därför växla tillbehör två gånger. Skriptet sparar föregående bildrutas tillstånd i `_wasDown` och reagerar bara under den bildruta då knappen trycks ned. Uttrycket `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` gör samma sak utan ett separat fält. Detta beskrivs närmare i [Begränsningar i CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### Insignaler från spelaren som spawnade propen [#why-only-the-spawner-reads-input]

`CVRInput` innehåller alltid den lokala spelarens insignaler. På en betraktares klient motsvarar alltså ett tryck på sprintknappen att betraktaren trycker på sin knapp. `Update` avbryts tidigt om skriptet körs på någon annan klient än den som spawnade propen, så att bara den spelaren kan styra tillbehören.

### Avsändarkontroll [#why-verify-the-sender]

Alla klienter kan skicka `MSG_SET_INDEX`. Varje kopia accepterar bara meddelandet från `Prop.GetCurrentProp().GetSpawner()`, vilket hindrar andra spelare från att växla tillbehören.

### Begäran om aktuellt tillstånd [#why-viewers-ask-for-the-state]

En betraktare som ansluter senare läser in propen efter det senaste utskicket och har därför missat meddelandet. Kopian på den klienten skickar därför `MSG_REQUEST` från `Start` till spelaren som spawnade propen, som svarar enbart till den spelare som begärde tillståndet. Eftersom begäran skickas från betraktarens egen kopia kan den komma fram först när kopian körs och kan ta emot svaret.

## Testning [#test-it]

Build & Test spawnar inga props i den aktuella spelbuilden (ChilloutVR visar "Loading local test prop" utan att någon prop visas). Ladda därför upp propen. Det räcker att spawna och fästa den på den lokala klienten för att kontrollera att sprintknappen växlar mellan tillbehören. För att testa synkroniseringen, anslut till samma instans med en andra klient (en annan spelare eller ett andra konto) och spawna och fäst propen på den första klienten. Den andra spelaren måste vara vän med spelaren som spawnade propen eller ha innehållsfiltret Scripts för props inställt på Show för att skriptet ska köras även på den klienten.

1. Tryck på sprintknappen på klienten som spawnade propen. Tillbehöret växlar på båda klienterna.
2. Tryck på sprintknappen på den andra klienten. Inget ändras eftersom bara insignalerna från klienten som spawnade propen påverkar valet.
3. Låt den andra klienten lämna instansen och ansluta igen. Kopian på den klienten begär uppgift om det aktuella tillbehöret och visar det.

Om inget händer, öppna spelloggen (se [Spelloggar](/logs/)) och leta efter undantag från skriptet.

## Tips och vanliga misstag [#tips-and-common-mistakes]

Läs ägarkontexten en gång i `Start` och använd den för att avgöra om insignaler ska behandlas. Skicka meddelanden med `Reliable`, eftersom en utebliven visuell uppdatering märks lätt och kostar lite att skicka på nytt. Kontrollera avsändaren för varje `MSG_SET_INDEX` och begränsa indexet till tillåtna värden innan det används. Attributet `[WasmSerialized]` på `activeIndex` gör att tillbehöret som valts i Inspector visas vid start i spelet. `Cycle` har attributet `[ExternallyVisible]` och kan därför även anropas från en `CVR Interactable` eller en knapp i propens gränssnitt, men bara anrop från spelaren som spawnade propen får effekt.

Flytta inte skriptet till avatarens rotobjekt i den aktuella spelbuilden. `SetActive` kastar undantag, ägarkontrollen godkänns aldrig och meddelanden från spelaren som bär avataren når inte övriga spelare. Växling av objekt utanför propen misslyckas också eftersom ett propskript bara kan ändra objekt inom den egna propen. Skicka meddelanden sparsamt (skriptet skickar bara från `Cycle` och som svar på en begäran, aldrig vid varje `Update`) och undvik `Debug.Log` i kod som körs varje bildruta.

## Skriptvalideraren [#validator]

Klistra in skriptet i [valideraren](../../validator.mdx) och välj kontexten Prop. Inga anrop är begränsade till världar. Vid byte till kontexten Avatar markerar valideraren att `GameObject.SetActive` kastar undantag, vilket förklarar varför skriptet ligger på en prop.

## Utökningar [#extending-it]

För namngivna klädselalternativ, ersätt `int activeIndex` med ett nummer som motsvarar en grupp barnobjekt. För växling med handgester, läs `CVRInput.GripLeft` och `CVRInput.GripRight` och anropa `Cycle` vid en valfri kombination. För ljud vid varje tillbehörsbyte, spela ett engångsljud via ett barnobjekt med `AudioSource` i `Apply`.

## Fullständig källkod [#full-source]

Skriptet är avsett för props. Det kan även hämtas som [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

I [WASM-exempel för avatarer](/wasm/examples/avatar/) finns en översikt över vilka anrop som fungerar i avatarskript i dag. [Guide till propskript](/wasm/prop-scripting/) beskriver insignaler och ägarskap för props. Exemplet [Tärningskast](/wasm/examples/prop/dice-roller/) använder samma synkronisering baserad på begäran om tillstånd. Reglerna för läsning och skrivning av insignaler finns i [CVR Input](../../api/cvr-input.md) och åtkomstreglerna i [Behörigheter](../../permissions.md).
