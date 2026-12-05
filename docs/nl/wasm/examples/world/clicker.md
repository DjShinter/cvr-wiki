---
title: Klikspel
description: Een klikspel voor één speler in een wereld, met objecten die zichtbaar worden zodra de teller een drempelwaarde bereikt.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Met elke druk op een knop loopt een teller op. Zodra die een ingestelde drempelwaarde bereikt, wordt het bijbehorende `GameObject` zichtbaar, bijvoorbeeld een voetstuk, een versiering of een deur. De toestand blijft lokaal, dus elke speler heeft een eigen teller. Je stelt de niveaus in de Inspector in en bewaart de toestand in velden met `[WasmSerialized]`. De HUD verandert alleen als de toestand verandert.

## De scène instellen

Maak een Canvas in de wereld met twee knoppen, "Click" (`onClick` → `OnClicked`) en "Reset" (`onClick` → `OnResetClicked`), en twee `TextMeshProUGUI`-componenten met de namen `countLabel` en `hintLabel`.

Zet een `Clicker`-component op het hoofdobject van de wereld, koppel beide TMP-velden en vul de array `tiers[]` in de Inspector. Elk niveau verwijst naar een `GameObject` en heeft een drempelwaarde en een leesbaar label. Zet de GameObjects voor de niveaus bij aanvang uit. Het script zet ze aan zodra de teller de bijbehorende drempelwaarden bereikt.

## Code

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

Het bronbestand is `examples/world/Clicker.cs`.

`Tier` is een `[Serializable]` struct met een `GameObject` en een `string`. De CCK-brongenerator maakt er serialisatiecode voor. Declareer zulke geneste typen als `partial`, zodat de generator het andere deel kan toevoegen.

## Tips en veelgemaakte fouten

Laat `[WasmSerialized]` op `count` staan, zodat de beginwaarde uit de Inspector tijdens het uitvoeren beschikbaar is. Stel de niveaus in de Inspector in. Zo kun je objecten naar de array slepen en hoef je die tijdens het uitvoeren niet via code op te bouwen.

Pas de scène alleen aan wanneer het niveau verandert. De array bij elke klik doorlopen kost weinig rekentijd in de gastmodule. De aanroepen naar `SetActive` gebeuren alleen wanneer `newUnlocked` verschilt van `unlockedIndex`. Zo heb je één aanroep naar `SetActive(...)` per niveauovergang. Een `StringBuilder` per klik is overbodig. Eén tekenreeks samenstellen met interpolatie per gebeurtenis kost zo weinig dat ook duizenden klikken per seconde binnen het budget passen.

Wil je de stand bewaren, schrijf `count` dan naar `FileStorage` bij een reset, als een niveau vrijkomt of na een korte pauze, zoals in [Idle-spel](idle.md). Synchroniseer de teller alleen via het netwerk als je een multiplayermodus hebt. In een klikspel houdt elke speler meestal de eigen voortgang bij, en bij netwerksynchronisatie moet je ook regelen wie de stand beheert.

## Scriptvalidator

Plak `Clicker.cs` in de [scriptvalidator](../../validator.mdx) met de context **World**. Het script heeft geen functies nodig die alleen in werelden werken, dus het draait ook op een prop.

## Uitbreiden

Een automatische klikker die de teller met de tijd laat oplopen, is de volgende stap in [Idle-spel](idle.md). Wil je dat upgrades iets kosten, trek dan bij het vrijspelen van een upgrade de kosten af van `count` en geef ze bij een reset terug. Voor geluid bij een klik voeg je een onderliggende `AudioSource` toe en speel je een audioclip af in `OnClicked` (er is een binding voor `AudioSource.Play()`).

## Volledige broncode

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
