---
title: "02: Klickräknare"
description: Ett beständigt Unity-anrop kopplas om så att en knapp kan öka en räknare vars värde visas i en TextMeshPro-etikett.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Exemplet visar hur en knapp i gränssnittet kan anropa ett WASM-skript. Målet för det beständiga anropet i `UnityEngine.UI.Button.onClick` är en metod som deklareras med `public` och har attributet `[ExternallyVisible]` på skriptkomponenten `ClickCounter`. När CCK bygger innehållet kopplas anropet om så att klicket når WASM-modulen i form av `TriggerScriptEvent("OnClicked")`. Antalet klick visas i en etikett av typen `TextMeshProUGUI`.

## Scenkonfiguration (världskontext) [#scene-setup-world-context]

Ställ in en `Canvas` för rendering i världskoordinater och lägg till två barnobjekt, en knapp av typen `Button` (`UnityEngine.UI.Button`) och en etikett av typen `TextMeshProUGUI` som visar antalet klick. Det går även att lägga till en andra `Button` för nollställning.

Lägg till ett GameObject med komponenten `ClickCounter` och dra etiketten till fältet `Display`. Ange komponenten `ClickCounter` som mål i knappens lista **OnClick ()** och välj metoden `OnClicked`. Ange samma komponent som mål i nollställningsknappens lista och välj metoden `OnResetClicked`. Lägg slutligen till en komponent av typen `CCKWasmProjectDescriptor` på världens rotobjekt.

Skriptet har ingen referens till knappen, eftersom `UnityEngine.UI.Button` saknar WASM-bindning. Hela kopplingen sker därför genom systemet för beständiga anrop.

## Kod [#code]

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

Källfilen till exemplet är `examples/02_ClickCounter.cs`.

## Omkoppling vid bygget [#what-happens-at-build-time]

För varje `PersistentCall` i `Button.onClick` som har en skriptkomponent av typen `WasmBehaviour` som mål ändras `m_Target` så att det pekar på ersättningskomponenten `WasmRuntimeBehaviour` på samma GameObject. För återanrop utan returvärde, som `OnClicked`, ersätts `m_MethodName` med `TriggerScriptEvent`, och det ursprungliga metodnamnet `"OnClicked"` sparas i `m_StringArgument`.

När spelaren klickar anropas `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`, som skickar metodnamnet vidare till modulens export `scripting_call_trigger_script_event`. Den kod som genererats för att förmedla anropet söker sedan upp `OnClicked` på skriptkomponenten och anropar metoden. Koden gör bara metoder märkta med `[ExternallyVisible]` tillgängliga, så varje metod som ska kunna anropas från ett UnityEvent behöver det attributet.

[Omkoppling av Unity-händelser](../unity-events-rewiring.md) beskriver hela förloppet, inklusive hur två anrop används tillsammans för typade argument.

## Exempel med typade argument [#typed-argument-examples]

| Metod | Omkoppling |
| --- | --- |
| `AddAmount(int)` | Ange ett statiskt heltalsargument när metoden kopplas i Inspector. Byggprocessorn infogar då anropsparet `set__InternalEventIntArg(42)` och `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Samma koppling med `set__InternalEventStringArg` och `TriggerScriptEventString`. |

Omkoppling av anrop med typade argument förutsätter att metoden tar exakt ett argument. Reglerna beskrivs i [Händelser](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Behörighetsmodell [#permission-model]

En insignal i Unity utlöser `Button.onClick`, varefter anropet går via det beständiga anropet, `WasmRuntimeBehaviour` och modulens export till skriptets metod. Skrivning till `TextMeshProUGUI.text` kräver att etiketten finns i samma innehåll som skriptet (åtkomstomfång `Self`), vilket en etikett i samma värld uppfyller.

## Anpassningar av skriptet [#things-to-try]

En andra etikett av typen `TextMeshProUGUI` kan visa hur lång tid som gått sedan det senaste klicket genom att skriptet jämför `Time.time` med tiden för klicket i `Update`. Det går också att använda ett reglage vars `onValueChanged(float)` kopplas till en metod deklarerad med `public`, märkt med `[ExternallyVisible]` och med signaturen `void SetStep(float)`, eftersom ett anrop med ett enda flyttalsargument kan kopplas om. Räknarens värde kan sparas mellan sessioner genom att exemplet kombineras med [05: Anteckningsblock med fillagring](05-file-storage-notepad.md).

De argumenttyper som en skriptmetod kan ta emot listas i [Händelser](../events.md).
