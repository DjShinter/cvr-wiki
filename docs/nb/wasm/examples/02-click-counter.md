---
title: "02: Klikkteller"
description: En knapp som øker en teller i et TextMeshPro-tekstfelt ved hjelp av omkobling av vedvarende kall i Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Dette eksemplet viser hvordan en knapp i brukergrensesnittet kaller et WASM-skript. Det vedvarende kallet i `UnityEngine.UI.Button.onClick` peker på en `public` metode merket med `[ExternallyVisible]` i `ClickCounter`-komponenten. Når CCK bygger, skrives kallet om slik at klikket når WASM-gjesten som `TriggerScriptEvent("OnClicked")`. Telleren vises i et `TextMeshProUGUI`-tekstfelt.

## Sceneoppsett (verdenskontekst)

Opprett et `Canvas` som gjengis i verdenskoordinater, med to underobjekter. Bruk en `Button` (`UnityEngine.UI.Button`) for klikk og et `TextMeshProUGUI`-tekstfelt for telleren. Du kan også legge til en ekstra `Button` for å nullstille telleren.

Legg til et GameObject med `ClickCounter`-komponenten, og dra tekstfeltet inn i `Display`. I knappens **OnClick ()**-liste velger du `ClickCounter`-komponenten som mål og deretter `OnClicked`. Velg `OnResetClicked` i listen til nullstillingsknappen. Legg en `CCKWasmProjectDescriptor` på innholdsroten, altså verdensroten.

Skriptet har ingen referanse til knappen. `UnityEngine.UI.Button` har ingen Unity-binding, så hele koblingen ligger i systemet for vedvarende kall.

## Kode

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

Kildefilen er `examples/02_ClickCounter.cs`.

## Hva skjer under byggingen?

For hvert `PersistentCall` i `Button.onClick` som peker på en `WasmBehaviour`, endres `m_Target` slik at det peker på erstatningen `WasmRuntimeBehaviour` på samme GameObject. `m_MethodName` erstattes med `TriggerScriptEvent` for tilbakekall uten returverdi, som `OnClicked`. Det opprinnelige metodenavnet `"OnClicked"` lagres som `m_StringArgument`.

Når du klikker i spillet, kalles `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`. Metodenavnet sendes videre til gjesteeksporten `scripting_call_trigger_script_event`, og den genererte koden slår opp `OnClicked` på komponenten og kaller metoden. Bare metoder merket med `[ExternallyVisible]` er tilgjengelige her, så bruk attributtet på alle metoder som skal kalles av en UnityEvent.

[Omkobling av Unity-hendelser](../unity-events-rewiring.md) beskriver hele mekanismen, også hvordan argumenter med en bestemt type overføres med to kall.

## Eksempler med argumenter av ulike typer

| Metode | Omkobling |
| --- | --- |
| `AddAmount(int)` | Koble den til med et statisk heltallsargument i Inspector. Byggeprosessoren setter inn `set__InternalEventIntArg(42)` + `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Det samme med `set__InternalEventStringArg` + `TriggerScriptEventString`. |

Bare metoder med ett argument kan kobles om på denne måten (se reglene under [Hendelser](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings)).

## Tillatelsesmodell

Kallet går fra inndata i Unity til `Button.onClick`. Derfra går det via det vedvarende kallet, `WasmRuntimeBehaviour` og gjesteeksporten før det når metoden din. For å skrive til `TextMeshProUGUI.text` må tekstfeltet ligge i ditt eget innhold (tilgangsområdet `Self`). Et tekstfelt i samme verden oppfyller kravet.

## Dette kan du prøve

Legg til et ekstra `TextMeshProUGUI`-tekstfelt som viser tiden siden forrige klikk. Beregn differansen med `Time.time` i `Update`. Du kan også koble `onValueChanged(float)` på en glidebryter til en `public` metode merket med `[ExternallyVisible]`, for eksempel `void SetStep(float)`. Omkoblingen støtter et enkelt flyttallsargument. Hvis du vil beholde telleren mellom økter, kan du kombinere eksemplet med [05: Notisblokk med fillagring](05-file-storage-notepad.md).

[Hendelser](../events.md) viser hvilke argumenttyper en skriptmetode kan ta imot.
