---
title: Klikspel
description: Een klikspel voor één speler waarin objecten in de wereld vrijkomen zodra de teller een ingestelde drempelwaarde bereikt.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Elke druk op de knop verhoogt de teller. Bij het bereiken van een ingestelde drempelwaarde verschijnt het bijbehorende `GameObject`, bijvoorbeeld een voetstuk, een decoratie of een deur. Het spel wisselt geen gegevens uit via het netwerk, zodat elke speler een eigen teller heeft. De Inspector bevat de tabel met niveaus, terwijl het script de toestand in velden met `[WasmSerialized]` bijhoudt en de HUD alleen bijwerkt als die toestand verandert.

## Scèneconfiguratie [#scene-setup]

Maak in de wereld een Canvas met de knoppen ‘Click’ (`onClick` → `OnClicked`) en ‘Reset’ (`onClick` → `OnResetClicked`). Voeg ook twee `TextMeshProUGUI`-componenten toe met de namen `countLabel` en `hintLabel`.

Voeg de component `Clicker` toe aan het hoofdobject van de wereld, koppel de twee TMP-velden en vul in de Inspector de array `tiers[]` in. Geef elk niveau een verwijzing naar het `GameObject` dat aan of uit kan worden gezet, een drempelwaarde en een leesbaar label. Schakel de GameObjects in de scène vooraf uit, zodat het script ze pas activeert zodra de teller de bijbehorende drempelwaarden bereikt.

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

De code staat in het bronbestand `examples/world/Clicker.cs`.

Omdat `Tier` een `[Serializable]` struct met een `GameObject` en een `string` is, genereert de CCK-brongenerator er serialisatiecode voor. Declareer zulke geneste typen als `partial`, zodat de generator de typedeclaratie kan aanvullen.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Behoud het attribuut `[WasmSerialized]` op `count`, zodat het script bij het uitvoeren de beginwaarde uit de Inspector overneemt. Stel ook de niveaus in de Inspector in, want het doel van de tabel is juist om de objecten naar de array te kunnen slepen in plaats van de array tijdens het uitvoeren met code op te bouwen.

Pas de scène alleen aan wanneer het niveau verandert. De array bij elke klik doorlopen kost de gastmodule weinig rekentijd, en het script roept `SetActive` alleen aan als `newUnlocked` afwijkt van `unlockedIndex`. De ronde met `SetActive(...)`-aanroepen vindt dus één keer per niveauovergang plaats, in plaats van bij elke klik. Een `StringBuilder` per klik is evenmin nodig. Eén tekenreeksinterpolatie per gebeurtenis kost zo weinig dat zelfs duizenden klikken per seconde binnen het budget passen.

Als de tellerstand bewaard moet blijven, schrijf `count` dan alleen naar `FileStorage` bij een reset, bij het vrijspelen van een niveau of nadat het spel korte tijd geen invoer heeft gekregen, zoals in [Idle-spel](idle.md). Synchroniseer de teller alleen via het netwerk als het spel een multiplayermodus heeft. In een klikspel is voortgang meestal persoonlijk en netwerksynchronisatie brengt de vraag mee welke speler de stand bepaalt.

## Scriptvalidator [#validator]

Plak `Clicker.cs` in de [scriptvalidator](../../validator.mdx) en selecteer de context **World**. Het script zou ook op een prop draaien, omdat het geen functies nodig heeft die alleen in werelden beschikbaar zijn.

## Uitbreidingen [#extending-it]

Een automatische klikker die de teller met de tijd laat oplopen, vormt de overgang naar [Idle-spel](idle.md). Als upgrades een prijs hebben, trek dan bij het vrijspelen van een upgrade de kosten van `count` af en tel ze bij een reset weer op. Voeg voor geluid bij een klik een onderliggende `AudioSource` toe en speel in `OnClicked` een audioclip af via de binding voor `AudioSource.Play()`.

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
