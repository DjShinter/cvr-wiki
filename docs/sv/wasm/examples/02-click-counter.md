---
title: "02: Klickräknare"
description: En knapp som ökar talet i en TextMeshPro-etikett genom ett omkopplat beständigt anrop i Unity.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "878594afcfe8"
---

Det här exemplet visar hur en knapp i gränssnittet anropar ett WASM-skript. Det beständiga anropet i `UnityEngine.UI.Button.onClick` har en `public` metod med attributet `[ExternallyVisible]` på skriptkomponenten `ClickCounter` som mål. När CCK bygger innehållet kopplar det om anropet så att klicket når WASM-modulen som `TriggerScriptEvent("OnClicked")`. Antalet klick visas i en `TextMeshProUGUI`-etikett.

## Förbered scenen (världskontext)

Skapa en `Canvas` i världskoordinater och lägg till två barnobjekt, en `Button` (`UnityEngine.UI.Button`) och en `TextMeshProUGUI` som visar antalet. Du kan också lägga till en andra `Button` för nollställning.

Lägg till ett GameObject med komponenten `ClickCounter` och dra etiketten till fältet `Display`. Välj komponenten `ClickCounter` som mål i knappens lista **OnClick ()** och välj `OnClicked`. I nollställningsknappens lista väljer du samma komponent och metoden `OnResetClicked`. Lägg en `CCKWasmProjectDescriptor` på innehållsroten, alltså världens rotobjekt.

Skriptet behöver ingen referens till knappen. Eftersom `UnityEngine.UI.Button` saknar WASM-bindning går kopplingen helt genom systemet för beständiga anrop.

## Kod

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

Källfilen är `examples/02_ClickCounter.cs`.

## Så kopplas anropet om vid bygget

För varje `PersistentCall` i `Button.onClick` med en `WasmBehaviour` som mål kopplas `m_Target` om till den ersättande `WasmRuntimeBehaviour` på samma GameObject. För återanrop som saknar returvärde, till exempel `OnClicked`, ersätts `m_MethodName` med `TriggerScriptEvent`. Det ursprungliga metodnamnet `"OnClicked"` sparas som `m_StringArgument`.

Vid körtid anropar klicket `WasmRuntimeBehaviour.TriggerScriptEvent("OnClicked")`. Metodnamnet skickas till modulens export `scripting_call_trigger_script_event`, och den genererade koden letar upp `OnClicked` på den här skriptkomponenten och anropar metoden. Den koden kommer bara åt metoder som är märkta med `[ExternallyVisible]`. Lägg därför attributet på varje metod som är mål för ett UnityEvent.

[Omkoppling av Unity-händelser](../unity-events-rewiring.md) beskriver hela förloppet, inklusive de två anrop som används för typade argument.

## Exempel med typade argument

| Metod | Omkoppling |
| --- | --- |
| `AddAmount(int)` | Bind metoden med ett statiskt heltalsargument i Inspector. Byggprocessorn lägger in ett anropspar med `set__InternalEventIntArg(42)` och `TriggerScriptEventInt("AddAmount")`. |
| `SetLabel(string)` | Samma princip med `set__InternalEventStringArg` och `TriggerScriptEventString`. |

För att koppla om ett typat anrop måste metoden ta exakt ett argument. Reglerna finns i [Händelser](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings).

## Behörighetsmodell

Anropet går från insignalen i Unity till `Button.onClick`, sedan via det beständiga anropet, `WasmRuntimeBehaviour` och modulens export till din metod. För att skriva till `TextMeshProUGUI.text` måste etiketten finnas i ditt eget innehåll (åtkomstomfång `Self`). En etikett i samma värld uppfyller det kravet.

## Saker att prova

Lägg till en andra `TextMeshProUGUI` som visar tiden sedan senaste klicket genom att beräkna skillnaden mellan `Time.time` och tidpunkten för klicket i `Update`. Du kan också använda ett reglage. Koppla dess `onValueChanged(float)` till en `public` metod märkt med `[ExternallyVisible]` med signaturen `void SetStep(float)`. Ett ensamt flyttalsargument går att koppla om. Om du vill spara räknarens värde mellan sessioner kan du kombinera det här exemplet med [05: Anteckningsblock med fillagring](05-file-storage-notepad.md).

I [Händelser](../events.md) finns de argumenttyper som en skriptmetod kan ta emot.
