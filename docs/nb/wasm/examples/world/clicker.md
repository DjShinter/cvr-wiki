---
title: Klikkespill
description: Et klikkespill for én spiller i en verden, der bestemte antall klikk låser opp objekter i scenen.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Hvert trykk på knappen øker telleren med ett. Når telleren når en terskel du har satt, viser skriptet det tilhørende `GameObject`, for eksempel en sokkel, en dekorasjon eller en dør. Tilstanden er lokal og synkroniseres ikke over nettverket, så hver spiller har sin egen teller. Du setter opp terskeltabellen i Inspector, mens tilstanden ligger i felt merket med `[WasmSerialized]`. Skriptet oppdaterer HUD-en bare når tilstanden endres.

## Sceneoppsett [#scene-setup]

Opprett et GameObject med en Canvas-komponent i verdenen. Legg til knappene «Klikk» (`onClick` → `OnClicked`) og «Nullstill» (`onClick` → `OnResetClicked`), samt to `TextMeshProUGUI`-komponenter med navnene `countLabel` og `hintLabel`.

Legg til en `Clicker`-komponent på verdenens rotobjekt, koble til de to TMP-feltene og fyll ut terskeltabellen `tiers[]` i Inspector. For hver oppføring velger du et `GameObject` som skriptet kan aktivere eller deaktivere, og angir en terskel og en lesbar ledetekst. La objektene være inaktive fra start, slik at skriptet kan aktivere dem etter hvert som telleren når tersklene deres.

## Sentrale deler av koden [#code]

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

Utdraget er fra `examples/world/Clicker.cs`.

`Tier` er en struktur merket med `[Serializable]`, med et felt av typen `GameObject` og et av typen `string`. CCKs kildekodegenerator lager derfor serialiseringskode for strukturen. Deklarer slike nøstede typer som `partial`, slik at den genererte koden kan inngå i samme type.

## Praktiske råd og vanlige feil [#tips-and-common-mistakes]

La `count` beholde attributtet `[WasmSerialized]`, slik at startverdien fra Inspector følger med når skriptet kjører. Sett opp terskeltabellen i Inspector, slik at du kan dra objektene rett inn i tabellen og slipper å bygge den i kode under kjøring.

La skriptet endre scenen bare når en terskel passeres. For hvert klikk går gjestekoden gjennom terskeltabellen, noe som krever lite arbeid. Kallene til `SetActive` skjer først når `newUnlocked` avviker fra `unlockedIndex`, så det blir ett kall til `SetActive(...)` per terskelpassering. Skriptet klarer seg uten en `StringBuilder` per klikk, siden én strenginterpolering per hendelse er tilstrekkelig, selv ved flere tusen klikk i sekundet.

Hvis du vil lagre framdriften, la skriptet skrive `count` til `FileStorage` ved nullstilling, når et objekt låses opp eller etter et kort opphold, slik [Spill med passiv framdrift](idle.md) gjør. Hold telleren lokal med mindre spillet har en flerspillermodus. Framdriften i klikkespill er som regel individuell, og nettverkssynkronisering gjør at skriptet også må håndtere eierskap.

## Validering [#validator]

Lim inn `Clicker.cs` i [validatoren](../../validator.mdx) og velg konteksten **World**. Skriptet kan også kjøre på en prop, siden det ikke trenger bindinger som er forbeholdt verdener.

## Mulige utvidelser [#extending-it]

Hvis en automatisk klikker øker telleren over tid, får spillet passiv framdrift som i [Spill med passiv framdrift](idle.md). Hvis oppgraderinger skal koste noe, trekk kostnaden fra `count` når oppgraderingen låses opp, og legg beløpet tilbake ved nullstilling. For å gi tilbakemelding med lyd kan du legge til en `AudioSource`-komponent på et underordnet objekt og spille av et lydklipp i `OnClicked`. Metoden `AudioSource.Play()` har en binding.

## Full kildekode [#full-source]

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
