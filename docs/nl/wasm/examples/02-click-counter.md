---
title: "02: Klikteller"
description: Een UI-knop verhoogt een teller in een TextMeshPro-label via een omgeleide opgeslagen Unity-aanroep.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Dit voorbeeld laat zien hoe een UI-knop een WASM-script aanroept. De opgeslagen aanroep van `UnityEngine.UI.Button.onClick` verwijst naar een `public` methode met `[ExternallyVisible]` op de behaviour `ClickCounter`. Tijdens de build leidt de CCK die aanroep om, zodat de klik als `TriggerScriptEvent("OnClicked")` in de WASM-gastmodule terechtkomt. De teller verschijnt in een `TextMeshProUGUI`-label.

## Scène instellen (wereldcontext)

Maak een `Canvas` in de wereldruimte met twee onderliggende objecten, een `Button` (`UnityEngine.UI.Button`) en een `TextMeshProUGUI` voor de teller. Voeg eventueel een tweede `Button` toe om de teller op nul te zetten.

Voeg een GameObject met de component `ClickCounter` toe en sleep het tekstlabel naar het veld `Display`. Selecteer in de lijst **OnClick ()** van de knop de component `ClickCounter` en kies `OnClicked`. Kies bij de resetknop `OnResetClicked`. Zet een `CCKWasmProjectDescriptor` op het hoofdobject van de content, in dit geval de wereld.

Het script heeft geen referentie naar de knop. De beschikbare Unity-API heeft geen binding voor `UnityEngine.UI.Button`, dus de koppeling loopt volledig via opgeslagen aanroepen.

## Code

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

Het bronbestand is `examples/02_ClickCounter.cs`.

## Wat er tijdens de build gebeurt

Bij elke `PersistentCall` van `Button.onClick` die naar een `WasmBehaviour` verwijst, laat de build `m_Target` naar de vervangende `WasmRuntimeBehaviour` op hetzelfde GameObject wijzen. Voor callbacks zonder retourwaarde, zoals `OnClicked`, wordt `m_MethodName` vervangen door `TriggerScriptEvent` en wordt de oorspronkelijke methodenaam `"OnClicked"` opgeslagen als `m_StringArgument`.

Tijdens het uitvoeren roept een klik `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")` aan. De methodenaam gaat naar de gastexport `scripting_call_trigger_script_event`. De gegenereerde dispatcher zoekt `OnClicked` vervolgens op de behaviour op en roept die methode aan. De dispatcher stelt alleen methoden met `[ExternallyVisible]` beschikbaar. Geef dus elke methode die je via UnityEvent wilt aanroepen dat attribuut.

[Unity-gebeurtenissen omleiden](../unity-events-rewiring.md) beschrijft het hele mechanisme, inclusief de variant met twee aanroepen voor argumenten met een type.

## Voorbeelden met getypeerde argumenten

| Methode | Omleiding |
| --- | --- |
| `AddAmount(int)` | Koppel de methode in de Inspector met een statisch argument van het type int. De processor voegt twee aanroepen toe, `set__InternalEventIntArg(42)` en `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Hetzelfde, met `set__InternalEventStringArg` en `TriggerScriptEventString`. |

Bij methoden die een argument krijgen, werkt omleiden alleen met één argument. De regels staan bij [Gebeurtenissen](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Rechtenmodel

De invoer van Unity gaat naar `Button.onClick` en bereikt je methode via de opgeslagen aanroep, `WasmRuntimeBehaviour` en de gastexport. Je kunt `TextMeshProUGUI.text` alleen schrijven als het label in je eigen content staat (scope `Self`). Een label in dezelfde wereld voldoet daaraan.

## Zelf proberen

Voeg een tweede `TextMeshProUGUI` toe die de tijd sinds de laatste klik toont. Bereken daarvoor de verschillen in `Time.time` in `Update`. Een Slider werkt ook. Koppel `onValueChanged(float)` aan een `public` methode `void SetStep(float)` met `[ExternallyVisible]`. De build kan die aanroep met één floatargument omleiden. Wil je de teller tussen sessies bewaren, combineer dit voorbeeld dan met [05: Kladblok met bestandsopslag](05-file-storage-notepad.md).

Bij [Gebeurtenissen](../events.md) vind je de argumenttypen die een scriptmethode kan ontvangen.
