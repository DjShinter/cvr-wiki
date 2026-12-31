---
title: "Avatar: schakelaar voor accessoires"
description: "Twee manieren om avataraccessoires aan of uit te zetten in de huidige build van het spel: een schakelaar in Advanced Settings zonder script, of een draagbare prop met een script dat tussen accessoires wisselt en de keuze synchroniseert voor spelers bij wie het script draait."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Dit voorbeeld toont en verbergt accessoires op een avatar, zoals hoeden, brillen en een staart. Een script op de avatar zelf kan dat in de huidige build van het spel niet. Er zijn twee manieren die wel werken: een schakelaar in Advanced Settings op de avatar, waarvoor geen code nodig is, en een draagbare prop waarvan het script met de sprintknop tussen de accessoires wisselt en de keuze synchroniseert voor spelers bij wie het script draait.

## Beperkingen van een script op de avatar [#why-the-script-is-not-on-the-avatar]

In de huidige build van het spel zijn er drie beperkingen die elk op zich verhinderen dat een avatarscript accessoires aan- of uitzet.

Ten eerste mislukt elke aanroep die een Unity-object uitleest of wijzigt, zelfs bij onderliggende objecten van de eigen avatar. Bij `GameObject.SetActive`, `Renderer.enabled` en `transform` treedt telkens een uitzondering op. De melding geeft de reden aan, bijvoorbeeld `requires Self scope, the target object is ExternalContent.` bij een schrijfactie of `requires Any owner context, this script runs as None.` bij een leesactie.

Ten tweede geeft `WasmUtils.GetOwnerContext()` op elke client `None` terug, waardoor het script geen onderscheid kan maken tussen de speler die de avatar draagt en andere spelers die de avatar zien. Een vergelijking van `Avatar.GetCurrentAvatar().GetWearer()` met `LocalPlayer.PlayerObject` werkt wel.

Ten derde komen netwerkberichten tussen de kopie van de avatar bij de speler die deze draagt en de kopieën bij alle andere spelers in beide richtingen niet aan. De kopieën op de clients van twee andere spelers kunnen elkaar wel bereiken, maar de speler die de avatar draagt en de keuze moet bepalen, kan niet met die spelers communiceren.

De pagina [Voorbeelden voor avatars](index.md#what-runs-on-an-avatar-today) vermeldt welke aanroepen een avatarscript nog kan doen.

## Schakelaar in Advanced Settings zonder script [#without-a-script-advanced-settings-toggle]

Gebruik deze aanpak als accessoires alleen zichtbaar of onzichtbaar moeten zijn. Dit werkt voor een willekeurig aantal accessoires, vereist geen code en werkt ook op de standaardbranch van het spel.

1. Selecteer het hoofdobject van de avatar en open de component `CVR Avatar`.
2. Klap Advanced Settings uit en voeg een item toe. Kies Toggle als type, geef het item een naam zoals `Hat` en laat Default Value uitgeschakeld als de hoed in eerste instantie verborgen moet zijn.
3. Voeg onder Autogeneration Options de hoed toe aan GameObject Targets.
4. Herhaal dit voor elk accessoire en klik daarna op Create Controller, zodat de CCK de Animator-lagen en parameters aanmaakt.

In het spel verschijnt de schakelaar onder Advanced Settings van de avatar in het Quick Menu. Het spel synchroniseert de parameter, zodat alle spelers dezelfde stand zien, ook spelers die later aansluiten. Gebruik een Dropdown met één optie per accessoire als er maar één accessoire tegelijk zichtbaar mag zijn.

## Draagbare prop met een script [#with-a-script-a-wearable-accessory-prop]

Een script is geschikt voor complexere logica, bijvoorbeeld om met een knop of timer tussen accessoires te wisselen of op andere spelers te reageren. Een prop ondersteunt alle functies die daarvoor op een avatar ontbreken. `WasmUtils.GetOwnerContext()` geeft `Self` terug op de client van de speler die de prop heeft gespawnd en `Other` op alle overige clients. `SetActive` werkt op elke client voor onderliggende objecten van de prop en alle kopieën van dezelfde gespawnde prop ontvangen de berichten die andere kopieën verzenden.

Alleen spelers bij wie het contentfilter Scripts toestaat dat het propscript draait, zien het geselecteerde accessoire. Met het standaardfilter geldt dat voor de speler die de prop heeft gespawnd en diens vrienden. Bij alle overige spelers ontbreekt een kopie van het script en verschijnt de prop zoals die is gebouwd, met alle accessoires inactief. Gebruik de bovenstaande schakelaar in Advanced Settings als ook spelers buiten de vriendenlijst het accessoire moeten zien.

### Scèneconfiguratie (prop) [#scene-setup-prop]

1. Maak een leeg GameObject als hoofdobject van de prop en voeg de component `CVR Spawnable` toe.
2. Plaats alle accessoires als onderliggende objecten en laat ze inactief. Het script activeert het geselecteerde accessoire.
3. Voeg een `CVR Attachment` toe aan het hoofdobject. Stel Attachment Type in op Bone, Bone Type op Head (of de bone waaraan de accessoires horen) en kies een kleine Max Attachment Distance, zodat de prop alleen aan die bone wordt bevestigd als de speler de prop erbij houdt.
4. Voeg een collider en een `CVR Pickup Object` toe aan het hoofdobject, zodat de speler de prop kan oppakken.
5. Voeg een `CVR Interactable` toe met een actie voor de trigger `OnPickupDrop` die via Method Call de methode `CVRAttachment.Attach` aanroept, en een actie voor `OnPickupGrab` die `CVRAttachment.DeAttach` aanroept. [CVR Attachment](/cck/components/cvr-attachment) beschrijft de velden.
6. Voeg de component `AccessoryToggle` toe aan het hoofdobject en sleep de accessoires naar `Accessories`. `Active Index` bepaalt welk accessoire bij het spawnen zichtbaar is. Bij `-1` zijn alle accessoires verborgen.

Pak na het spawnen de prop op, houd deze bij het hoofd en laat los. Vanaf dat moment volgt de prop de avatar op elke client.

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

`CVRInput.GetButtonDown` blijft true zolang de knop ingedrukt is. Bij `Input.GetButtonDown` van Unity geldt dat alleen voor het frame waarin de knop wordt ingedrukt. In de huidige CCK-module geven zowel `CVRInput.WasPressedThisFrame` als `WasReleasedThisFrame` true terug bij iedere verandering van de knopstand, dus zowel bij indrukken als bij loslaten. Een korte druk op de knop zou daardoor twee keer naar het volgende accessoire gaan. Het script bewaart de stand van het vorige frame in `_wasDown` en reageert alleen in het frame waarin de knop wordt ingedrukt. Met `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` kan hetzelfde zonder veld. De [aandachtspunten bij CVR-invoer](/wasm/api/cvr-input/#caveats-in-module-0086) gaan hier verder op in.

### Invoerverwerking op de client van de speler die de prop heeft gespawnd [#why-only-the-spawner-reads-input]

`CVRInput` bevat altijd de invoer van de speler op de betreffende client. Op de client van een andere speler komt een druk op de sprintknop dus van die speler zelf. `Update` keert meteen terug als het script op een andere client draait dan die van de speler die de prop heeft gespawnd. Zo bepaalt alleen die laatste speler welke accessoires zichtbaar zijn.

### Controle van de afzender [#why-verify-the-sender]

Elke client kan `MSG_SET_INDEX` verzenden. Elke kopie van de prop accepteert dit bericht alleen van de speler uit `Prop.GetCurrentProp().GetSpawner()`, zodat andere spelers de accessoires niet kunnen veranderen.

### Synchronisatie op verzoek [#why-viewers-ask-for-the-state]

Een speler die later aansluit, laadt de prop nadat de laatste update is rondgestuurd en heeft die dus gemist. De lokale kopie stuurt een `MSG_REQUEST` naar de speler die de prop heeft gespawnd vanuit `Start`. Die speler antwoordt alleen de aanvrager. Omdat het verzoek uit de kopie van de prop op de ontvangende client komt, kan het pas aankomen als die kopie draait en het antwoord kan ontvangen. Zo hoeft het script het laadmoment niet te voorspellen.

## Testen [#test-it]

In de huidige build van het spel spawnt Build & Test geen props (ChilloutVR toont "Loading local test prop" en er verschijnt niets). Upload daarom de prop. Om te controleren of de sprintknop tussen de accessoires wisselt, volstaat het om de prop op de eigen client te spawnen en te bevestigen. Test de synchronisatie door met een tweede client (een andere speler of een tweede account) dezelfde instantie binnen te gaan, en spawn en bevestig de prop op de eerste client. De tweede speler moet bevriend zijn met de speler die de prop heeft gespawnd of het filter Scripts voor props op Show hebben staan, zodat het propscript op de tweede client draait.

1. Druk op de sprintknop op de client van de speler die de prop heeft gespawnd. Op beide clients verandert het accessoire.
2. Druk op de sprintknop op de tweede client. Er verandert niets, omdat alleen de invoer van de speler die de prop heeft gespawnd meetelt.
3. Laat de tweede client de instantie verlaten en opnieuw binnengaan. De kopie vraagt het huidige accessoire op en toont dit.

Als er niets gebeurt, open dan het logbestand van het spel (zie [Logbestanden van het spel](/logs/)) en zoek naar uitzonderingen van het script.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Lees de eigenaarscontext eenmalig uit in `Start` en laat invoer alleen in de juiste context verwerken. Verzend berichten met `Reliable`, omdat een gemiste cosmetische wijziging gemakkelijk opvalt en weinig kost om opnieuw te verzenden. Controleer de afzender bij elke `MSG_SET_INDEX` en begrens de index vóór gebruik. Door `[WasmSerialized]` op `activeIndex` neemt het spel het in de Inspector gekozen startaccessoire over. `Cycle` is `[ExternallyVisible]`, zodat ook een `CVR Interactable` of een UI-knop op de prop die methode kan aanroepen. Alleen een aanroep op de client van de speler die de prop heeft gespawnd heeft effect.

Plaats dit script in de huidige build van het spel niet op het hoofdobject van de avatar. Bij `SetActive` treedt een uitzondering op, de eigenaarscontrole slaagt nooit en de berichten van de speler die de avatar draagt bereiken niemand. Het aan- en uitzetten van objecten buiten de prop mislukt eveneens, omdat een propscript alleen objecten binnen de eigen prop kan wijzigen. Houd het aantal berichten laag (het script verzendt alleen vanuit `Cycle` en als antwoord op een verzoek, nooit bij elke `Update`) en gebruik `Debug.Log` niet in code die elk frame draait.

## Scriptvalidator [#validator]

Plak het script in de [scriptvalidator](../../validator.mdx) en selecteer de context Prop. Het script bevat geen aanroepen die uitsluitend in werelden werken. Bij de context Avatar geeft de validator aan dat `GameObject.SetActive` een uitzondering veroorzaakt. Daarom staat het script op een prop.

## Mogelijke uitbreidingen [#extending-it]

Vervang voor outfits met een eigen naam `int activeIndex` door een outfitnummer dat bij een groep onderliggende objecten hoort. Lees voor een schakelaar op basis van handgebaren `CVRInput.GripLeft` en `CVRInput.GripRight` uit en roep `Cycle` aan bij een gekozen combinatie. Laat voor een geluid per accessoire een onderliggende `AudioSource` in `Apply` een eenmalig geluid afspelen.

## Volledige broncode [#full-source]

Het script is bedoeld voor een prop en is ook te downloaden via [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

De pagina [Voorbeelden voor avatars](/wasm/examples/avatar/) vermeldt welke aanroepen avatarscripts momenteel kunnen doen. De [Handleiding voor propscripts](/wasm/prop-scripting/) behandelt invoer en eigenaarschap van props. De [Dobbelsteen](/wasm/examples/prop/dice-roller/) gebruikt op dezelfde manier synchronisatie op verzoek. Zie [CVR-invoer](../../api/cvr-input.md) voor de regels voor het lezen en schrijven van invoer en [Rechten](../../permissions.md) voor het toegangsmodel.
