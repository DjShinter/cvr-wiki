---
title: Klikspil
description: WASM-eksempel til verdener, hvor spilleren låser objekter i scenen op ved at nå et bestemt antal klik.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Hvert klik på knappen øger en tæller med én. Når tælleren når en af de angivne oplåsningsgrænser, bliver det tilhørende `GameObject` synligt, f.eks. en piedestal, en dekoration eller en dør. Hele spillets tilstand er lokal, så hver spiller har sin egen tæller, der ikke synkroniseres over netværket. Oplåsningstrinnene angives i Inspector, og scriptet holder tilstanden i felter med `[WasmSerialized]` og opdaterer kun HUD'en, når tilstanden ændrer sig.

## Sceneopsætning [#scene-setup]

Opret et Canvas i verdenen med knapperne »Klik« (`onClick` → `OnClicked`) og »Nulstil« (`onClick` → `OnResetClicked`) samt to `TextMeshProUGUI`-komponenter med navnene `countLabel` og `hintLabel`.

Tilføj komponenten `Clicker` til verdenens rodobjekt, tilknyt de to TMP-felter, og udfyld arrayet `tiers[]` i Inspector. Angiv for hvert oplåsningstrin, hvilket `GameObject` scriptet skal slå til eller fra, hvor mange klik der kræves, og hvilken tekst spilleren skal se. Lad objekterne være deaktiveret fra start, så scriptet kan aktivere dem, efterhånden som tælleren når de respektive grænser.

## Scriptets opbygning [#code]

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

Koden findes i `examples/world/Clicker.cs`.

Fordi `Tier` er en struct markeret med `[Serializable]`, kan CCK's kildegenerator generere kode til at serialisere dens felter, herunder et `GameObject` og en `string`. Erklær den slags indlejrede typer som `partial`, så den genererede definition kan indgå som en del af typen.

## Implementering og typiske fejl [#tips-and-common-mistakes]

Behold `[WasmSerialized]` på `count`, så scriptet starter med den værdi, der er angivet i Inspector. Pointen med at angive oplåsningstrinnene i Inspector er, at du kan trække objekterne direkte ind i tabellen og dermed undgå at bygge den i kode under kørsel.

Begræns ændringer i scenen til skift mellem oplåsningstrin. Det kræver kun lidt arbejde i gæstekoden at gennemløbe arrayet ved hvert klik, og scriptet kalder kun `SetActive`, når `newUnlocked` afviger fra `unlockedIndex`. Dermed foretager det ét kald til `SetActive(...)` pr. trinskift. Der er heller ikke brug for en `StringBuilder` ved hvert klik, da én strenginterpolation pr. hændelse holder sig inden for budgettet selv ved flere tusind klik i sekundet.

Hvis spillet skal have vedvarende lagring, så skriv kun `count` til `FileStorage` ved nulstilling, ved oplåsning eller efter et kort tidsrum uden aktivitet, som vist i [Passivt spil](idle.md). Klikspil handler som regel om den enkelte spillers fremskridt, og netværkssynkronisering kræver, at scriptet også håndterer ejerskab. Synkronisér derfor kun tælleren over netværket, hvis spillet har en flerspillertilstand.

## Validering [#validator]

Indsæt `Clicker.cs` i [validatoren](../../validator.mdx), og vælg **World**. Scriptet bruger ingen funktioner, der er forbeholdt verdener, så det kan også køre som propscript.

## Udvidelser af eksemplet [#extending-it]

En automatisk klikfunktion, der øger tælleren over tid, følger samme princip som [Passivt spil](idle.md). Hvis en opgradering skal koste noget, kan du trække prisen fra `count`, når opgraderingen låses op, og lægge beløbet til igen ved nulstilling. Hvis et klik skal give en lyd, så tilføj et underobjekt med en `AudioSource`-komponent, og afspil et lydklip i `OnClicked` ved hjælp af bindingen til `AudioSource.Play()`.

## Komplet kildekode [#full-source]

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
