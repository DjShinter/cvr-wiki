---
title: Klikkespill
description: Et klikkespill for én spiller, der du låser opp objekter i verdenen etter et bestemt antall klikk.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Når du trykker på en knapp, øker telleren. Hver gang telleren når en terskel du har satt, blir det tilhørende `GameObject` synlig. Det kan være en sokkel, en dekorasjon eller en dør. Tilstanden er lokal, så hver spiller har sin egen teller. Du setter opp nivåtabellen i Inspector. Tilstanden ligger i felt merket med `[WasmSerialized]`, og HUD-en oppdateres bare når tilstanden endres.

## Sceneoppsett

Lag et Canvas i verdenen med to knapper, "Click" (`onClick` → `OnClicked`) og "Reset" (`onClick` → `OnResetClicked`), og to `TextMeshProUGUI`-komponenter kalt `countLabel` og `hintLabel`.

Legg en `Clicker`-komponent på verdensroten, koble de to TMP-feltene og fyll ut tabellen `tiers[]` i Inspector. Hvert nivå peker på et `GameObject` og har en terskel og en lesbar tekst. La nivåobjektene være inaktive fra start. Skriptet aktiverer dem når telleren når tersklene deres.

## Kode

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

Kildefil `examples/world/Clicker.cs`.

`Tier` er en struktur merket med `[Serializable]` som inneholder et `GameObject` og en `string`. CCKs kildekodegenerator lager serialiseringskode for strukturen. Deklarer slike nøstede typer som `partial` slik at den genererte delen kan legges til.

## Tips og vanlige feil

Behold `count` merket med `[WasmSerialized]` slik at startverdien fra Inspector blir med inn i kjøremiljøet. Sett opp nivåene i Inspector, der du kan dra objekter rett inn i tabellen.

Endre scenen bare når nivået endres. Å gå gjennom nivåtabellen ved hvert klikk krever lite av gjestekoden. Kallene til `SetActive` kjører bare når `newUnlocked` er forskjellig fra `unlockedIndex`, så du får ett kall til `SetActive(...)` per nivåovergang. Du trenger heller ingen `StringBuilder` per klikk. Én strenginterpolering per hendelse holder, selv ved flere tusen klikk i sekundet.

Vil du ta vare på framdriften, trenger du ikke skrive `count` til `FileStorage` for hvert klikk. Lagre når du nullstiller telleren, låser opp noe, eller etter et kort opphold, slik [Spill med passiv framdrift](idle.md) gjør. Uten flerspillermodus kan du holde telleren lokal. I et klikkespill har hver spiller vanligvis sin egen framdrift, og nettverkssynkronisering vil kreve at du håndterer eierskap.

## Validator

Lim inn `Clicker.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Skriptet bruker ingen kall som er forbeholdt verdener, så det kan også kjøre på en rekvisitt.

## Bygg videre

Med en automatisk klikker som øker telleren over tid, nærmer du deg [Spill med passiv framdrift](idle.md). Hvis en oppgradering skal koste noe, trekker du kostnaden fra `count` når oppgraderingen låses opp, og legger den tilbake når du nullstiller. Vil du gi tilbakemelding med lyd, legger du til en `AudioSource` på et underobjekt og spiller et lydklipp i `OnClicked` (`AudioSource.Play()` har en binding).

## Full kildekode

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
