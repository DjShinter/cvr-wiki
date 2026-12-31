---
title: "02: Klikteller"
description: Een UI-knop verhoogt de tellerstand in een TextMeshPro-label en is via de lijst On Click van de knop aan het script gekoppeld.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

In dit voorbeeld telt een knop in het wereldcoördinatenstelsel het aantal klikken. Een TextMeshPro-label toont het totaal. Het voorbeeld laat zien hoe een UI-knop of een andere UnityEvent een scriptmethode aanroept. Selecteer de methode in de lijst On Click van de knop. De methode moet `public` zijn en het attribuut `[ExternallyVisible]` hebben. Het voorbeeld is bedoeld voor een wereld, maar werkt ook in een prop.

## Scèneconfiguratie [#scene-setup]

1. Maak in de wereld een `Canvas` aan met de rendermodus World Space.
2. Voeg een `Button` (`UnityEngine.UI.Button`) en een `TextMeshProUGUI`-label toe als onderliggende objecten. Een tweede `Button` om de teller op nul te zetten is optioneel.
3. Maak een GameObject aan, voeg de component `ClickCounter` toe en sleep het label naar `Display`.
4. Voeg een item toe aan de lijst On Click () van de knop, sleep het GameObject met `ClickCounter` naar het item en selecteer `ClickCounter > OnClicked`. Doe hetzelfde voor de resetknop met `OnResetClicked`.

Het script bewaart geen referentie naar de knop. `UnityEngine.UI.Button` is niet beschikbaar voor scripts, waardoor het toevoegen van listeners via code niet mogelijk is. De koppeling wordt in de Inspector ingesteld.

## Code [#code]

Dit script werkt in een wereld of prop.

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

Het script is ook te downloaden als [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Aanroep van de methode bij een klik [#how-the-click-reaches-your-method]

Tijdens de build leidt de CCK alle UnityEvent-items die naar een script verwijzen om, zodat het spel de methode bij naam kan aanroepen. Voor elk verwerkt item verschijnt in de Unity-console een regel met `[RewireUnityEvents]`. In het spel voert een klik de methode uit zoals bij elke andere gebeurtenis.

Daarvoor gelden twee voorwaarden. De methode moet `public` zijn om in de keuzelijst van Unity te verschijnen. Ook moet de methode het attribuut `[ExternallyVisible]` hebben. De CCK maakt alleen methoden met dit attribuut beschikbaar voor gebeurtenissen. Een klik op een knop die aan een methode zonder dit attribuut is gekoppeld, heeft geen effect.

| Methode | Koppeling |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Zonder argument. Selecteer de methode in de lijst On Click (). |
| `AddAmount(int)` | Selecteer de methode en vul een getal in bij het item (een vast argument), bijvoorbeeld `5`. |
| `SetLabel(string)` | Dezelfde werkwijze, met een vaste tekenreeks als argument. |

Een methode kan geen argument of één argument van het type `int`, `float`, `string`, `bool` of `UnityEngine.Object` ontvangen. Naast een vaste waarde die in het item is ingevuld, kan het argument ook afkomstig zijn van de gebeurtenis zelf, bijvoorbeeld de `float` van On Value Changed bij een `Slider` of de `string` van een invoerveld. [Gebeurtenissen](../events.md#calling-your-methods-from-unity-events) beschrijft alle regels.

## Beschikbaarheid [#where-it-works]

In een wereld maakt het label deel uit van de wereldscène, waardoor het script de tekst mag wijzigen. Bij een prop geldt hetzelfde zolang het label zich binnen de prop bevindt. Een wijziging van `text` op een label in andere content leidt tot een uitzondering die meldt dat het doelobject niet tot de eigen content behoort. Op een avatar leidt het wijzigen van het label in de huidige build van het spel tot een uitzondering ([Voorbeelden voor avatars](avatar/index.md)).

Elke client houdt een eigen teller bij. Andere spelers zien de klikken van de lokale speler niet. [06: Gesynchroniseerde teller](06-networked-counter.md) deelt de tellerstand met andere spelers.

## Test [#test-it]

Gebruik Build & Test in de CCK-builder. Klik in het spel met de laser of muis op de knop, controleer of de tellerstand in het label stijgt en druk daarna op de resetknop. Als een klik geen effect heeft, controleer dan of het item in On Click () nog naar `ClickCounter` verwijst en of de methode `[ExternallyVisible]` heeft. Zoek vervolgens in het logbestand van het spel ([Logbestanden van het spel](/logs/)) naar een uitzondering.

## Mogelijke varianten [#things-to-try]

Voeg een tweede `TextMeshProUGUI` toe om de verstreken tijd sinds de laatste klik te tonen. Bereken die aan de hand van `Time.time` in `Update`. Koppel On Value Changed (Single) van een `Slider` aan een nieuwe, als `public` gedeclareerde methode met het attribuut `[ExternallyVisible]` en de signatuur `void SetStep(float)`. Selecteer het dynamische item om de waarde van de schuifregelaar door te geven. Combineer dit voorbeeld met [05: Kladblok met bestandsopslag](05-file-storage-notepad.md) om de tellerstand tussen sessies te bewaren.

[Omleiding van UnityEvent-aanroepen](../unity-events-rewiring.md) gaat dieper in op de verwerking tijdens de build.
