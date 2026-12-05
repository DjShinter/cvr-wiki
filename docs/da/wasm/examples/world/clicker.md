---
title: Klikspil
description: Et klikspil til én spiller, hvor objekter i scenen låses op, når tælleren når bestemte grænser.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

En knap øger en tæller med én. Hver gang tælleren når en af de indstillede grænser, bliver det tilhørende `GameObject` synligt, f.eks. en piedestal, en dekoration eller en dør. Tilstanden er lokal, så hver spiller har sin egen tæller. Du indstiller oplåsningstrinnene i Inspector, tilstanden ligger i felter med `[WasmSerialized]`, og HUD'en opdateres kun, når tilstanden ændrer sig.

## Opsætning af scenen

Opret et Canvas i verdenen med to knapper, "Click" (`onClick` → `OnClicked`) og "Reset" (`onClick` → `OnResetClicked`), samt to `TextMeshProUGUI`-komponenter med navnene `countLabel` og `hintLabel`.

Tilføj en `Clicker`-komponent til verdens rodobjekt, tilknyt de to TMP-felter, og udfyld arrayet `tiers[]` i Inspector. Hvert trin peger på det `GameObject`, der skal slås til eller fra, og angiver en grænse og en tekst, spilleren kan læse. Lad trinnenes GameObjects være deaktiveret fra start. Scriptet aktiverer dem, efterhånden som tælleren når deres grænser.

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

Kildefilen er `examples/world/Clicker.cs`.

`Tier` er en struct med `[Serializable]`, et `GameObject` og en `string`, så CCK's kildegenerator laver serialiseringskode til den. Erklær den slags indlejrede typer som `partial`, så den genererede kode kan indgå i typen.

## Tips og almindelige fejl

Lad `count` beholde attributten `[WasmSerialized]`, så startværdien fra Inspector bruges ved kørsel. Angiv trinnene i Inspector, så du kan sætte tabellen op ved at trække objekter ind i felterne uden at bygge den i koden under kørsel.

Ændr kun scenen, når oplåsningstrinnet ændrer sig. At gennemløbe arrayet med trin ved hvert klik koster kun lidt i gæstekoden, og scriptet kalder kun `SetActive`, når `newUnlocked` afviger fra `unlockedIndex`. Du får dermed ét kald til `SetActive(...)` pr. trinskift. Du behøver heller ikke en `StringBuilder` pr. klik. Én strenginterpolation pr. hændelse er fint, også ved flere tusind klik i sekundet.

Hvis du vil have vedvarende lagring, så undgå at skrive `count` til `FileStorage` ved hvert klik. Gem ved nulstilling, ved oplåsning eller efter en kort pause, som i [Passivt spil](idle.md). Hold også tælleren lokal, medmindre du har en flerspillertilstand. I klikspil har spillerne som regel hver deres fremskridt, og med netværk skal du også håndtere ejerskab.

## Validator

Indsæt `Clicker.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Scriptet kan også køre i en prop, fordi det kun bruger funktioner, der er tilgængelige i begge kontekster.

## Sådan kan du udvide eksemplet

En automatisk klikfunktion, der øger tælleren over tid, kan du se i [Passivt spil](idle.md). Hvis en opgradering skal koste noget, så træk prisen fra `count`, når opgraderingen låses op, og før beløbet tilbage ved nulstilling. Hvis du vil give lydfeedback, kan du tilføje et underobjekt med en `AudioSource` og afspille et lydklip i `OnClicked` (der findes en binding til `AudioSource.Play()`).

## Hele kildekoden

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
