---
title: "02: Klikteller"
description: Een UI-knop verhoogt de tellerstand in een TextMeshPro-label via een omgeleide opgeslagen aanroep van Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

In dit voorbeeld roept een UI-knop een WASM-script aan dat de teller bijhoudt. De opgeslagen aanroep van `UnityEngine.UI.Button.onClick` verwijst naar een `public` methode met het attribuut `[ExternallyVisible]` in de scriptinstantie `ClickCounter`. De CCK leidt die aanroep tijdens de build om, zodat een klik via `TriggerScriptEvent("OnClicked")` de WASM-gastmodule bereikt. Het script toont de tellerstand in een `TextMeshProUGUI`-label.

## Scèneconfiguratie (wereldcontext) [#scene-setup-world-context]

Maak een `Canvas` dat in het wereldcoördinatenstelsel wordt gerenderd en voeg twee onderliggende objecten toe, een `Button` (`UnityEngine.UI.Button`) en een `TextMeshProUGUI` voor de weergave van de teller. Voeg desgewenst een tweede `Button` toe om de teller op nul te kunnen zetten.

Voeg een GameObject met de component `ClickCounter` toe en sleep het tekstlabel naar het veld `Display`. Wijs in de lijst **OnClick ()** van de knop de component `ClickCounter` als doel aan en kies `OnClicked`. Kies in de overeenkomstige lijst van de resetknop `OnResetClicked`. Voeg aan het hoofdobject van de wereld een `CCKWasmProjectDescriptor` toe.

Omdat de beschikbare Unity-API geen binding voor `UnityEngine.UI.Button` bevat, loopt de koppeling volledig via opgeslagen aanroepen en bewaart het script zelf geen referentie naar de knop.

## Code [#code]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Bronbestand `examples/02_ClickCounter.cs`.

## Omleiding van aanroepen tijdens de build [#what-happens-at-build-time]

Voor elke `PersistentCall` op `Button.onClick` met een `WasmBehaviour` als doel stelt de CCK `m_Target` zo in dat het naar de vervangende `WasmRuntimeBehaviour` op hetzelfde GameObject verwijst. De CCK vervangt `m_MethodName` door `TriggerScriptEvent` bij callbacks zonder retourwaarde, zoals `OnClicked`, en bewaart de oorspronkelijke methodenaam `"OnClicked"` in `m_StringArgument`.

Bij een klik tijdens het uitvoeren geeft `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` de methodenaam door aan de gastexport `scripting_call_trigger_script_event`. De gegenereerde dispatcher zoekt vervolgens in de scriptinstantie naar `OnClicked` en voert die methode uit. Voorzie elke methode die als doel van een UnityEvent dient van `[ExternallyVisible]`, omdat de dispatcher alleen methoden met dat attribuut beschikbaar stelt.

[Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) beschrijft het volledige mechanisme, waaronder de variant die voor getypeerde argumenten twee aanroepen gebruikt.

## Voorbeelden met getypeerde argumenten [#typed-argument-examples]

| Methode | Omleiding |
| --- | --- |
| `AddAmount(int)` | Koppel de methode in de Inspector aan een vast argument van het type int, zodat de buildprocessor de aanroepen `set__InternalEventIntArg(42)` en `TriggerScriptEventInt("AddAmount")` invoegt. |
| `SetLabel(string)` | Dezelfde werkwijze levert de aanroepen `set__InternalEventStringArg` en `TriggerScriptEventString` op. |

Bij methoden met parameters kan de CCK alleen aanroepen met één argument omleiden. De voorwaarden staan bij [Gebeurtenissen](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Rechtenmodel [#permission-model]

Unity verwerkt de invoer via `Button.onClick`, waarna de opgeslagen aanroep via `WasmRuntimeBehaviour` en de gastexport bij de gekoppelde methode terechtkomt. Het script kan `TextMeshProUGUI.text` alleen wijzigen als het label tot dezelfde content behoort als het script (scope `Self`). Een label in dezelfde wereld voldoet aan die voorwaarde.

## Mogelijke varianten [#things-to-try]

Voeg desgewenst een tweede `TextMeshProUGUI` toe om de verstreken tijd sinds de laatste klik te tonen. Bereken het verschil met de waarde van `Time.time` bij de laatste klik telkens in `Update`. Een Slider is ook geschikt, omdat de CCK een aanroep met één floatargument kan omleiden. Koppel daarvoor `onValueChanged(float)` aan een `public` methode `void SetStep(float)` met `[ExternallyVisible]`. Combineer dit voorbeeld met [05: Kladblok met bestandsopslag](05-file-storage-notepad.md) om de teller tussen sessies te bewaren.

[Gebeurtenissen](../events.md) geeft aan welke argumenttypen een scriptmethode kan ontvangen.
