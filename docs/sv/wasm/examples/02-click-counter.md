---
title: "02: Klickräknare"
description: En knapp i gränssnittet ökar en räknare vars värde visas i en TextMeshPro-etikett. Kopplingen till skriptet görs i knappens On Click-lista.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

I exemplet skapas en knapp i världskoordinater som räknar klick och visar summan i en TextMeshPro-etikett. En knapp i gränssnittet eller vilken UnityEvent-händelse som helst kan anropa en skriptmetod. Metoden väljs i knappens On Click-lista och måste vara `public` samt märkt med `[ExternallyVisible]`. Exemplet är skrivet för en värld och fungerar även i en prop.

## Scenkonfiguration [#scene-setup]

1. Skapa en `Canvas` i världen med renderingsläget World Space.
2. Lägg till en `Button` (`UnityEngine.UI.Button`) och en etikett av typen `TextMeshProUGUI` som barnobjekt. En andra `Button` för nollställning är valfri.
3. Skapa ett GameObject, lägg till komponenten `ClickCounter` och dra etiketten till fältet `Display`.
4. Lägg till en post i knappens lista On Click (), dra dit det GameObject som har `ClickCounter` och välj `ClickCounter > OnClicked`. Gör samma sak på nollställningsknappen med `OnResetClicked`.

Skriptet har aldrig någon referens till knappen. Eftersom `UnityEngine.UI.Button` inte är tillgänglig för skript går det inte att lägga till händelsehanterare från koden. Kopplingen görs i Inspector.

## Kod [#code]

Skriptet körs i en värld eller prop.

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

Skriptet kan även laddas ner som [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Kopplingen mellan klick och metodanrop [#how-the-click-reaches-your-method]

Vid bygget kopplar CCK om varje UnityEvent-post som pekar på ett av skripten, så att spelet kan anropa metoden via dess namn. I Unitys Console skrivs en rad med `[RewireUnityEvents]` för varje post som hanterats. I spelet körs sedan metoden vid ett klick, precis som vid andra händelser.

Två regler avgör om kopplingen fungerar. Metoden måste vara `public`, annars visas den inte i Unitys listruta. Den måste också ha attributet `[ExternallyVisible]`. CCK gör bara metoder med det attributet anropsbara från händelser, och en knapp som kopplats till en metod utan attributet reagerar inte på klick.

| Metod | Koppling |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Inget argument. Välj metoden i listan On Click (). |
| `AddAmount(int)` | Välj metoden och skriv in talet i posten (ett statiskt argument), exempelvis `5`. |
| `SetLabel(string)` | Samma förfarande, med ett statiskt strängargument. |

En metod kan ta antingen inget argument eller ett argument av typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Förutom ett statiskt värde som anges i posten kan argumentet även komma från själva händelsen, till exempel ett `float` från On Value Changed på en `Slider` eller en `string` från ett inmatningsfält. [Händelser](../events.md#calling-your-methods-from-unity-events) beskriver alla regler.

## Innehållstyper [#where-it-works]

I en värld ingår etiketten i världens scen, så skriptet får ändra den. I en prop fungerar det på samma sätt så länge etiketten ligger i propen. Om skriptet skriver till `text` på en etikett som tillhör annat innehåll kastas ett undantag som anger att målet inte tillhör skriptets eget innehåll. På en avatar kastas ett undantag när etiketten ändras i den aktuella spelbuilden ([WASM-exempel för avatarer](avatar/index.md)).

Räknaren är lokal för varje klient. Varje spelare har ett eget värde och ingen annan ser spelarens klick. [06: Nätverkssynkroniserad räknare](06-networked-counter.md) delar värdet mellan spelarna.

## Testning [#test-it]

Använd Build & Test i CCK:s byggverktyg. Klicka på knappen i spelet med laserpekaren eller musen och se hur värdet på etiketten ökar. Tryck sedan på nollställningsknappen. Om inget händer vid klick, kontrollera att posten i On Click () fortfarande pekar på `ClickCounter` och att metoden har attributet `[ExternallyVisible]`. Sök sedan efter undantag i spelloggen ([Spelloggar](/logs/)).

## Anpassningar av skriptet [#things-to-try]

Lägg till ytterligare en `TextMeshProUGUI` som visar tiden sedan föregående klick, beräknad utifrån `Time.time` i `Update`. Koppla On Value Changed (Single) på en `Slider` till en ny metod, `public`, `[ExternallyVisible]` `void SetStep(float)`, och välj den dynamiska posten så att reglagets värde skickas med. För att spara räknarens värde mellan sessioner kan exemplet kombineras med [05: Anteckningsblock med fillagring](05-file-storage-notepad.md).

[Omkoppling av Unity-händelser](../unity-events-rewiring.md) beskriver vad som sker vid bygget mer ingående.
