---
title: Klikkespill
description: Et klikkespill for én spiller i en verden der objekter i scenen låses opp når telleren når bestemte terskler.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Dette er et klikkespill for én spiller i en verden. En knapp øker en teller, og hver gang telleren når en terskel du har angitt, blir det tilhørende `GameObject` synlig (for eksempel en sokkel, en dekorasjon eller en dør). All tilstand er lokal, uten nettverkssynkronisering, så hver spiller har sin egen teller. Terskeltabellen settes opp i Inspector, skriptets tilstand ligger i felt, og HUD-en oppdateres bare når tilstanden endres. Skriptet bruker ingen funksjoner som er forbeholdt verdener, så det fungerer også på en prop.

## Sceneoppsett [#scene-setup]

1. Opprett en Canvas i verdenskoordinater med to knapper, Click og Reset, samt to `TextMeshProUGUI`-tekstfelt for telleren og ledeteksten.
2. Legg til en `Clicker`-komponent på et GameObject i verdenen, og dra tekstfeltene inn i `Count Label` og `Hint Label`.
3. Koble On Click () på Click-knappen til `OnClicked` og tilsvarende på Reset-knappen til `OnResetClicked`.
4. Fyll ut tabellen `Tiers`. Hvert nivå har en `Threshold`, et GameObject i `Unlock` som skal vises, og en `Label` for ledeteksten.
5. Deaktiver GameObject-ene for nivåene. Skriptet aktiverer dem etter hvert som telleren når tersklene.

## Kode [#code]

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

Skriptet kan også lastes ned som [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` er en struktur merket med `[Serializable]`, og CCK genererer koden som lagrer verdiene fra Inspector. Deklarer derfor slike nøstede typer som `partial`, i likhet med selve skriptkomponenten. Uten `partial` kompilerer skriptet fortsatt, men CCK genererer ingen lagringskode for strukturen. Så snart `Tiers` inneholder en oppføring, stopper CCK-byggingen med en `InvalidCastException` under lagring av verdiene fra Inspector.

## Praktiske råd og vanlige feil [#tips-and-common-mistakes]

`count` starter på `0` ved hver innlasting. Hvis du vil velge startverdien i Inspector, deklarer feltet som `[SerializeField] private int count;`, fordi Unity ikke viser et privat felt med `[WasmSerialized]`. Sett opp nivåene i Inspector, slik at du kan dra og slippe objektene i tabellen. Da slipper du å bygge opp tabellen med kode under kjøring.

Endre scenen bare når spilleren når et nytt nivå. Det krever lite arbeid å gå gjennom nivåtabellen ved hvert klikk. Kallene til `SetActive` utføres bare når `newUnlocked` er forskjellig fra `unlockedIndex`, så det blir ett kall til `SetActive(...)` per nivåpassering fremfor per klikk. Du trenger heller ikke en `StringBuilder` per klikk. Én strenginterpolering per hendelse er tilstrekkelig, også ved flere tusen klikk i sekundet.

Hvis du vil ha varig lagring, unngå å skrive `count` til `FileStorage` ved hvert klikk. Lagre ved nullstilling, når noe låses opp eller etter et kort opphold uten aktivitet, som i [Spill med passiv framdrift](idle.md). Hold telleren lokal med mindre du har en flerspillermodus. Framdriften i klikkespill er som regel individuell, og nettverkssynkronisering medfører problemer rundt eierskap.

## Testing [#test-it]

Bruk Build & Test i CCKs byggepanel. Klikk til telleren passerer den første terskelen, og sjekk at objektet for første nivå dukker opp og ledeteksten går videre til neste nivå. Trykk på Reset for å skjule alt igjen. Telleren starter på null ved hver innlasting, siden ingenting lagres.

## Validering [#validator]

Lim inn `Clicker.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Det bruker ingen funksjoner som er forbeholdt verdener, så det fungerer også på en prop.

## Mulige utvidelser [#extending-it]

Med en automatisk klikker som øker telleren over tid, får spillet passiv framdrift som i [Spill med passiv framdrift](idle.md). Hvis en oppgradering skal koste noe, trekk kostnaden fra `count` når oppgraderingen låses opp, og legg den tilbake ved nullstilling. For å gi tilbakemelding med lyd kan du legge til en `AudioSource` på et underordnet objekt og spille av et lydklipp i `OnClicked` (`AudioSource.Play()` har en binding).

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
