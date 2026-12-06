---
title: "Avatar: schakelaar voor accessoires"
description: "Avataraccessoires aan- en uitzetten in de huidige build kan zonder script met een Toggle in Advanced Settings, of met een draagbare prop waarvan het script tussen accessoires wisselt en de keuze met alle andere spelers synchroniseert."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

Een script op de avatar zelf kan in de huidige build geen objecten tonen of verbergen. Het voorbeeld toont twee manieren om accessoires toch aan en uit te zetten. Zonder script volstaat een Toggle in Advanced Settings van de component `CVR Avatar`, waarmee het accessoire aan of uit gaat en het spel de gekozen stand synchroniseert. Bij de variant met script zitten de accessoires in een prop die aan de avatar wordt bevestigd. Met de sprintknop schakelt de speler die de prop heeft gespawnd telkens naar het volgende accessoire, waarna het script de keuze via `Reliable` verstuurt. Laadt een andere client zijn kopie van de prop later, dan vraagt die de huidige schakelstand op bij de speler die de prop heeft gespawnd.

## Beperkingen van een script op de avatar [#why-the-script-is-not-on-the-avatar]

In de huidige build zijn er drie beperkingen die elk op zichzelf al verhinderen dat een avatarscript accessoires aan- of uitzet.

Omdat het hoofdobject van een avatar geen eigenaarscontext krijgt, leidt elke aanroep met een toegangscontrole tot `WasmAccessDeniedException`. Die controle geldt onder meer voor `GameObject.SetActive`, `Renderer.enabled` en `transform`, waardoor het script zelfs de onderliggende objecten van de eigen avatar niet kan wijzigen.

Verder geeft `WasmUtils.GetOwnerContext()` op elke client `None` terug, zodat die methode geen onderscheid maakt tussen de speler die de avatar draagt en andere spelers. Vergelijk daarvoor `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject`, want die twee aanroepen voeren geen toegangscontrole uit.

Ook berichten van de speler die de avatar draagt, bereiken de andere kopieën van die avatar niet. Elke VM krijgt een netwerk-ID op basis van de naam van het hoofdobject. Op de eigen client hangt de avatar onder `_PLAYERLOCAL`, terwijl het spelerobject op alle andere clients naar het gebruikers-ID van de speler is genoemd. Daardoor krijgt de eigen kopie een ander netwerk-ID dan de overige kopieën. Als de client van de speler een bundel berichten met dat ID verstuurt, verwerpen de overige clients de bundel of leveren ze die af bij het script op hun eigen avatar, als daar een script op draait. Via hun kopieën kunnen die clients elkaar wel bereiken, omdat die kopieën hetzelfde netwerk-ID hebben.

[Voorbeelden voor avatars](index.md#current-state-on-402-preview3-wasm44) geeft een overzicht van alle aanroepen die op een avatar werken.

## Schakelaar in Advanced Settings [#without-a-script-advanced-settings-toggle]

Voor accessoires die alleen zichtbaar of onzichtbaar hoeven te worden, volstaat Advanced Settings. Deze aanpak vereist geen code en werkt voor elk aantal accessoires.

Selecteer het hoofdobject van de avatar en open de component `CVR Avatar`. Klap **Advanced Settings** open, voeg een item toe en kies **Toggle** als type. Geef het item een naam, bijvoorbeeld `Hat`, en laat **Default Value** uit als de hoed aanvankelijk verborgen moet blijven. Voeg de hoed onder **Autogeneration Options** toe aan **GameObject Targets**. Herhaal dit voor elk accessoire en klik daarna op **Create Controller**, zodat de CCK de Animator-lagen en Animator-parameters aanmaakt.

In het spel staat de schakelaar bij Advanced Settings van de avatar in het Quick Menu. Het spel synchroniseert de parameter, zodat alle spelers dezelfde schakelstand zien, ook als ze later aansluiten. Gebruik een **Dropdown** met één optie per accessoire als er telkens maar één accessoire zichtbaar mag zijn.

## Draagbare prop met een script [#with-a-script-a-wearable-accessory-prop]

Gebruik een script voor extra logica, bijvoorbeeld om met een knop of timer telkens het volgende accessoire te tonen of om op andere spelers te reageren. Een prop biedt daarvoor de mogelijkheden die op de avatar ontbreken. De eigenaarscontext is `Self` op de client van de speler die de prop heeft gespawnd en `Other` op de overige clients. Bovendien kan `SetActive` op elke client de onderliggende objecten van de prop aan- of uitzetten en hebben alle kopieën hetzelfde netwerk-ID.

### Scèneconfiguratie (hiërarchie van de prop) [#scene-setup-prop-hierarchy]

Maak een leeg hoofdobject met de component `CVR Spawnable` en plaats de accessoires, bijvoorbeeld hoeden, brillen of een staart, als onderliggende objecten. Laat de accessoires bij het uploaden uitgeschakeld. Het script activeert het accessoire met de gekozen index. Voeg de component `CVR Attachment` toe aan het hoofdobject en stel **Attachment Type** in op Bone en **Bone Type** op Head of op de bone waarvoor de accessoires bedoeld zijn. Voeg een collider en de component `CVR Pickup Object` toe om de prop te kunnen vastpakken en bij de gekozen bone los te laten. Voeg tot slot de component `AccessoryToggle` toe aan het hoofdobject en vul `accessories[]` in.

Pak de prop na het spawnen vast en houd die bij de bone om de prop te bevestigen. Vanaf dat moment volgt de prop de avatar op alle clients.

### Uitgelichte code [#code-highlights]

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

### Detectie van het indrukken van de knop [#why-the-press-is-detected-by-hand]

In de huidige CCK-module geven `WasPressedThisFrame` en `WasReleasedThisFrame` allebei true terug zodra de knop van stand verandert, zowel bij indrukken als bij loslaten. Eén druk op de knop zou daardoor twee wisselingen veroorzaken. Het script bewaart de stand van het vorige frame in `_wasDown`, zodat het alleen wisselt in het frame waarin de knop wordt ingedrukt. De [kanttekeningen bij CVR-invoer](/wasm/api/cvr-input/#caveats-in-module-0086) beschrijven dit gedrag in meer detail.

### Invoerverwerking op de client die de prop heeft gespawnd [#why-only-the-spawner-reads-input]

In elke VM bevat `CVRInput` de invoer van de lokale speler. Als een andere speler op de sprintknop drukt, ziet de kopie van de prop op die client dus de invoer van die speler. `Update` keert direct terug tenzij de eigenaarscontext `Self` is, zodat alleen de speler die de prop heeft gespawnd de accessoires kan bedienen.

### Controle van de afzender [#why-verify-the-sender]

Elke client kan `MSG_SET_INDEX` versturen, maar een kopie van de prop accepteert het bericht alleen van de speler die `Prop.GetCurrentProp().GetSpawner()` teruggeeft. Andere spelers kunnen de accessoires daardoor niet wijzigen.

### Synchronisatie op verzoek [#why-viewers-ask-for-the-state]

Een speler die later aansluit, laadt de prop pas na de laatste update en heeft die dus gemist. De kopie op die client vraagt de schakelstand daarom vanuit `Start` met `MSG_REQUEST` op bij de speler die de prop heeft gespawnd, zodat die niet hoeft te bepalen wanneer de nieuwe client klaar is. Het antwoord gaat alleen naar de aanvrager. Omdat het verzoek uit de eigen VM van de aanvrager komt, kan het pas aankomen wanneer die VM ook het antwoord kan ontvangen.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Lees de eigenaarscontext één keer uit in `Start` en gebruik die om te bepalen of het script invoer mag verwerken. Gebruik `Reliable` voor de updates, omdat het direct opvalt als een accessoire niet wisselt en opnieuw versturen weinig kost. Controleer de afzender bij elk `MSG_SET_INDEX` en begrens de index vóór gebruik. Dankzij `[WasmSerialized]` op `activeIndex` gebruikt het script bij het starten het accessoire dat in de Inspector is ingesteld. Doordat `Cycle` het attribuut `[ExternallyVisible]` heeft, kan ook een `CVR Interactable` of een UI-knop op de prop de methode aanroepen. Die aanroep heeft alleen effect op de client van de speler die de prop heeft gespawnd.

Laat het script in de huidige build op het hoofdobject van de prop staan. Op een avatar leidt `SetActive` tot een uitzondering, slaagt de controle op de eigenaarscontext nooit en bereiken berichten van de speler die de avatar draagt de andere kopieën niet. Ook objecten buiten de prop zijn niet te wijzigen, omdat de scopecontrole die aanroepen weigert. Verstuur zo min mogelijk berichten. Het voorbeeld verstuurt ze alleen vanuit `Cycle` en als antwoord op een verzoek, dus niet bij elke `Update`. Vermijd `Debug.Log` in code die vaak draait, want elke logregel vereist een hostaanroep.

## Scriptvalidator [#validator]

Plak het script in de [scriptvalidator](../../validator.mdx) en selecteer de context **Prop**, want geen van de aanroepen is voorbehouden aan werelden. Bij de context **Avatar** meldt de validator dat `GameObject.SetActive` tot een uitzondering leidt. Om die reden staat het script op een prop.

## Mogelijke uitbreidingen [#extending-it]

Vervang voor outfits met een naam `int activeIndex` door een outfitnummer dat naar een groep onderliggende objecten verwijst. Lees voor bediening met een gebaar `CVRInput.GripLeft` en `CVRInput.GripRight` uit en roep `Cycle` aan bij een zelfgekozen combinatie. Speel voor een afzonderlijk geluid per accessoire in `Apply` eenmalig het geluid van een onderliggende `AudioSource` af.

## Volledige broncode [#full-source]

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

## Verwante onderwerpen [#related]

[Voorbeelden voor avatars](/wasm/examples/avatar/) vermeldt welke aanroepen op avatars werken in de huidige build. De [handleiding voor propscripts](/wasm/prop-scripting/) behandelt invoer en eigenaarschap bij props. Het voorbeeld [Dobbelsteen](/wasm/examples/prop/dice-roller/) synchroniseert de toestand op dezelfde manier, door die op te vragen. Raadpleeg [CVR-invoer](../../api/cvr-input.md) voor de regels voor het lezen en schrijven van invoer en [Rechten](../../permissions.md) voor het toegangsmodel.
