---
title: "Avatar: accessoires aan- en uitzetten"
description: "Zo zet je in de huidige build avataraccessoires aan en uit met een Toggle in Advanced Settings of met een draagbare prop waarvan het script tussen accessoires wisselt en de keuze met andere spelers synchroniseert."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

In de huidige build kan een script op de avatar zelf niets zichtbaar maken of verbergen. Dit voorbeeld laat twee manieren zien die wel werken. Met een Toggle onder Advanced Settings op de component `CVR Avatar` zet je het accessoire aan of uit en synchroniseert het spel de keuze. Gebruik je een script, dan plaats je de accessoires in een prop die je aan je avatar vastmaakt. De speler die de prop heeft gespawnd, wisselt van accessoire met de sprintknop. Het script verstuurt de keuze via `Reliable`. Als een andere speler de prop later laadt, vraagt diens client de huidige schakelstand op bij de speler die de prop gespawnd heeft.

## Waarom het script op een prop staat

Een avatarscript loopt in de huidige build tegen drie beperkingen aan. Elk daarvan is op zichzelf al genoeg om het wisselen van accessoires te blokkeren.

Ten eerste heeft het hoofdobject van de avatar geen eigenaarscontext. Daardoor geeft elk lid dat een toegangscontrole uitvoert een `WasmAccessDeniedException`. De toegangscontrole geldt voor `GameObject.SetActive`, `Renderer.enabled` en `transform`, dus het script kan de eigen onderliggende objecten niet wijzigen.

Ten tweede geeft `WasmUtils.GetOwnerContext()` op elke client `None` terug. Daarmee kan het script de speler die de avatar draagt niet onderscheiden van andere spelers. Vergelijk `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject`. Die aanroepen werken allebei zonder toegangscontrole.

Ten derde bereiken berichten van de speler die de avatar draagt de andere kopieën van die avatar niet. Elke VM krijgt een netwerk-ID op basis van de naam van het hoofdobject. Op je eigen client hangt je avatar onder `_PLAYERLOCAL`, terwijl dat spelerobject op andere clients naar je gebruikers-ID is genoemd. Jouw kopie krijgt daardoor een ander netwerk-ID. Als jouw client een bundel berichten met dat ID verstuurt, negeren andere clients die of levert de ontvanger de bundel af bij het script van zijn eigen avatar, als daarop een script draait. Andere spelers kunnen elkaar wel bereiken, omdat hun kopieën van je avatar hetzelfde ID delen.

In [Voorbeelden voor avatars](index.md#current-state-on-402-preview3-wasm44) staan de aanroepen die op een avatar werken.

## Zonder script: een Toggle in Advanced Settings

Wil je accessoires alleen tonen of verbergen, gebruik dan Advanced Settings. Dat kan met zoveel accessoires als je wilt, zonder code.

Selecteer het hoofdobject van de avatar en open de component `CVR Avatar`. Klap **Advanced Settings** open en voeg een item toe. Stel het type in op **Toggle** en geef het een naam, bijvoorbeeld `Hat`. Laat **Default Value** uit als de hoed aan het begin verborgen moet zijn. Voeg de hoed onder **Autogeneration Options** toe aan **GameObject Targets**. Herhaal dit voor elk accessoire en klik vervolgens op **Create Controller**. De CCK maakt dan de Animator-lagen en Animator-parameters aan.

In het spel verschijnt de schakelaar onder Advanced Settings van de avatar in het Quick Menu. Het spel synchroniseert de parameter, zodat iedereen dezelfde stand ziet, ook spelers die later binnenkomen. Wil je hooguit één accessoire tegelijk tonen, gebruik dan een **Dropdown** met één optie per accessoire.

## Met een script: een draagbare prop met accessoires

Gebruik een script als je bijvoorbeeld met een knop of timer tussen accessoires wilt wisselen of op andere spelers wilt reageren. Op de client die de prop heeft gespawnd, heeft de prop de eigenaarscontext `Self`. Op andere clients is die `Other`. `SetActive` werkt op elke client voor de onderliggende objecten van de prop en alle kopieën delen hetzelfde netwerk-ID.

### Scène instellen (hiërarchie van de prop)

Maak een leeg hoofdobject met een component `CVR Spawnable` en zet de accessoires (hoeden, brillen of een staart) eronder. Laat de accessoires bij het uploaden uitgeschakeld. Het script activeert het accessoire met de gekozen index. Voeg een `CVR Attachment` toe aan het hoofdobject, zet **Attachment Type** op Bone en **Bone Type** op Head (of op de bone waar de accessoires thuishoren). Voeg een collider en een `CVR Pickup Object` toe zodat je de prop kunt vastpakken en bij die bone kunt loslaten. Zet ten slotte de component `AccessoryToggle` op het hoofdobject en vul `accessories[]` in.

Pak de prop na het spawnen vast en houd hem bij de bone om hem vast te maken. Vanaf dat moment volgt hij je avatar op elke client.

### Belangrijkste deel van de code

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

### Waarom het script zelf een druk op de knop detecteert

In de huidige CCK-module geven `WasPressedThisFrame` en `WasReleasedThisFrame` beide true terug bij elke verandering van de knop, zowel bij indrukken als bij loslaten. Eén keer drukken zou daardoor twee keer van accessoire wisselen. Het script bewaart de stand van het vorige frame in `_wasDown` en wisselt alleen in het frame waarin je de knop indrukt. Zie de [kanttekeningen bij CVR-invoer](/wasm/api/cvr-input/#caveats-in-module-0086) voor meer details.

### Waarom alleen de speler die de prop spawnt invoer uitleest

In elke VM bevat `CVRInput` de invoer van de lokale speler. Op de client van iemand die je prop ziet, hoort een druk op de sprintknop dus bij die andere speler. `Update` gaat alleen verder als de eigenaarscontext `Self` is. Dat geldt alleen op de client van de speler die de prop heeft gespawnd, zodat alleen jij je accessoires kunt bedienen als je de prop zelf hebt gespawnd.

### Waarom het script de afzender controleert

Elke client kan `MSG_SET_INDEX` versturen. Elke kopie van de prop accepteert het bericht alleen van `Prop.GetCurrentProp().GetSpawner()`. Zo kunnen andere spelers je accessoires niet wijzigen.

### Waarom andere clients de schakelstand opvragen

Een speler die later binnenkomt, laadt de prop pas nadat je laatste update al is verstuurd. De kopie van die speler stuurt daarom vanuit `Start` een `MSG_REQUEST` naar de speler die de prop heeft gespawnd. Het antwoord gaat alleen naar de aanvrager. Omdat het verzoek uit de eigen VM van de aanvrager komt, kan het pas aankomen zodra die VM het antwoord kan ontvangen.

## Tips en veelgemaakte fouten

Lees de eigenaarscontext één keer in `Start` en gebruik die om te bepalen of je de invoer verwerkt. Verstuur updates met `Reliable`. Als een update verloren gaat, valt dat op aan het accessoire, terwijl opnieuw versturen weinig kost. Controleer de afzender bij elk `MSG_SET_INDEX` en begrens de index vóór gebruik. Met `[WasmSerialized]` op `activeIndex` neemt de runtime het startaccessoire over dat je in de Inspector kiest. `Cycle` heeft het attribuut `[ExternallyVisible]`, dus ook een `CVR Interactable` of een UI-knop op de prop kan de methode aanroepen. De aanroep heeft alleen effect bij de speler die de prop heeft gespawnd.

Laat het script in de huidige build op het hoofdobject van de prop staan. Op de avatar geeft `SetActive` een uitzondering, faalt de controle op de eigenaarscontext en komen de berichten van de speler die de avatar draagt niet aan. De scopecontrole blokkeert ook wijzigingen aan objecten buiten de prop. Verstuur alleen berichten wanneer dat nodig is. Het script verstuurt alleen vanuit `Cycle` en als antwoord op een verzoek, dus niet bij elke `Update`. Gebruik `Debug.Log` zo min mogelijk in code die vaak draait, want elke logregel kost een hostaanroep.

## Validator

Plak het script in de [scriptvalidator](../../validator.mdx) en kies de context **Prop**. Alle gebruikte aanroepen zijn beschikbaar buiten wereldscripts. Als je **Avatar** kiest, meldt de validator dat `GameObject.SetActive` een uitzondering geeft. Daarom draait het script op een prop.

## Het voorbeeld uitbreiden

Wil je outfits een naam geven, vervang `int activeIndex` dan door een outfitnummer dat bij een groep onderliggende objecten hoort. Wil je wisselen met een gebaar, lees dan `CVRInput.GripLeft` en `CVRInput.GripRight` uit en roep `Cycle` aan bij een combinatie die je zelf kiest. Wil je per accessoire een geluid afspelen, speel dan in `Apply` één keer het geluid van een onderliggende `AudioSource` af.

## Volledige broncode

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

## Zie ook

[Voorbeelden voor avatars](/wasm/examples/avatar/) geeft aan welke aanroepen vandaag op avatars werken. De [handleiding voor propscripts](/wasm/prop-scripting/) gaat over invoer en eigendom bij props. Het voorbeeld [Dobbelsteen](/wasm/examples/prop/dice-roller/) vraagt op dezelfde manier de huidige toestand op. Zie [CVR-invoer](../../api/cvr-input.md) voor de regels voor het lezen en schrijven van invoer en [Rechten](../../permissions.md) voor het toegangsmodel.
