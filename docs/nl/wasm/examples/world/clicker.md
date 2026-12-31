---
title: Klikspel
description: Een klikspel voor één speler in een wereld, waarin objecten in de scène vrijkomen zodra de teller een drempelwaarde bereikt.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Dit is een klikspel voor één speler in een wereld. Een knop verhoogt een teller. Telkens wanneer de teller een ingestelde drempelwaarde bereikt, verschijnt het bijbehorende `GameObject`, bijvoorbeeld een voetstuk, een decoratie of een deur. De volledige toestand blijft lokaal, zonder netwerkcommunicatie, zodat elke speler een eigen teller heeft. De tabel met niveaus wordt ingesteld in de Inspector, het script bewaart zijn toestand in velden en de HUD wordt alleen bijgewerkt wanneer de toestand verandert. Het script gebruikt geen functies die uitsluitend in werelden beschikbaar zijn en draait dus ook op een prop.

## Scèneconfiguratie [#scene-setup]

1. Maak een Canvas in World Space met twee knoppen, Click en Reset, en twee `TextMeshProUGUI`-labels voor de tellerstand en de hint.
2. Plaats de component `Clicker` op een GameObject in de wereld en sleep de labels naar `Count Label` en `Hint Label`.
3. Koppel On Click () van de knop Click aan `OnClicked` en die van de knop Reset aan `OnResetClicked`.
4. Vul de array `Tiers` in. Elk niveau heeft een `Threshold`, een `Unlock`-GameObject dat zichtbaar moet worden en een `Label` voor de hinttekst.
5. Schakel de GameObjects van de niveaus uit. Het script activeert ze zodra de teller de bijbehorende drempelwaarden bereikt.

## Code [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

Het script is ook te downloaden als [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` is een `[Serializable]`-struct. De CCK genereert de code die de waarden uit de Inspector opslaat. Declareer zulke geneste typen daarom net als de scriptklasse zelf als `partial`. Zonder `partial` compileert het script wel, maar wordt er geen opslagcode voor de struct gegenereerd. Zodra `Tiers` een element bevat, breekt de CCK-build tijdens het opslaan van de Inspector-waarden af met een `InvalidCastException`.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

`count` begint bij elke laadbeurt op `0`. Declareer het veld als `[SerializeField] private int count;` om een beginwaarde in de Inspector te kiezen, omdat Unity een privéveld met `[WasmSerialized]` niet toont. Stel de niveaus in de Inspector in. Het doel van de tabel is juist dat de objecten ernaartoe gesleept kunnen worden, in plaats van de tabel tijdens het uitvoeren met code op te bouwen.

Wijzig de scène alleen als het niveau verandert. De array met niveaus bij elke klik doorlopen kost weinig rekentijd en de aanroepen van `SetActive` vinden alleen plaats als `newUnlocked` afwijkt van `unlockedIndex`. Zo zijn er alleen `SetActive(...)`-aanroepen bij niveauovergangen en niet bij elke klik. Een `StringBuilder` per klik is evenmin nodig. Eén tekenreeksinterpolatie per gebeurtenis volstaat en zelfs duizenden klikken per seconde passen nog binnen het budget.

Als de tellerstand bewaard moet blijven, schrijf `count` dan niet bij elke klik naar `FileStorage`. Sla de stand op bij een reset, bij het vrijspelen van een niveau of nadat het spel korte tijd geen invoer heeft gekregen, zoals in [Idle-spel](idle.md). Synchroniseer de teller alleen via het netwerk als het spel een multiplayermodus heeft. In klikspellen is de voortgang meestal persoonlijk en netwerksynchronisatie brengt vraagstukken rond eigenaarschap met zich mee.

## Test [#test-it]

Gebruik Build & Test in de builder van de CCK. Klik totdat de teller de eerste drempelwaarde bereikt en controleer of het object van het eerste niveau verschijnt en de hint nu naar het volgende niveau verwijst. Druk op Reset om alles weer te verbergen. De teller begint bij elke laadbeurt op nul, omdat er niets wordt opgeslagen.

## Scriptvalidator [#validator]

Plak `Clicker.cs` in de [scriptvalidator](../../validator.mdx) met de context **World**. Het script gebruikt geen functies die uitsluitend in werelden beschikbaar zijn en draait dus ook op een prop.

## Uitbreidingen [#extending-it]

Een automatische klikker die de teller met de tijd laat oplopen, vormt de overgang naar [Idle-spel](idle.md). Trek voor een upgrade met kosten de prijs af van `count` zodra de upgrade wordt vrijgespeeld en tel deze bij een reset weer op. Voeg voor geluid bij een klik een onderliggende `AudioSource` toe en speel in `OnClicked` een clip af (`AudioSource.Play()` is beschikbaar).

## Volledige broncode [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
