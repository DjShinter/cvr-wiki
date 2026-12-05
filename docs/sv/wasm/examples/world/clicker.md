---
title: Klickspel
description: Ett klickspel för en spelare där objekt i världens scen låses upp när räknaren når olika tröskelvärden.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

En knapp ökar en räknare. När räknaren når ett inställt tröskelvärde visas motsvarande `GameObject`, till exempel en piedestal, en dekoration eller en dörr. Allt tillstånd är lokalt, så varje spelare har sin egen räknare. Du ställer in upplåsningsnivåerna i Inspector. Tillståndet ligger i fält märkta med `[WasmSerialized]` och HUD uppdateras bara när tillståndet ändras.

## Förbered scenen

Skapa en Canvas i världen med två knappar, ”Klicka” (`onClick` → `OnClicked`) och ”Återställ” (`onClick` → `OnResetClicked`), samt två `TextMeshProUGUI` med namnen `countLabel` och `hintLabel`.

Lägg till en `Clicker`-komponent på världens rotobjekt, koppla de två TMP-fälten och fyll i arrayen `tiers[]` i Inspector. Varje nivå har en referens till det `GameObject` som ska visas, ett tröskelvärde och en etikett som spelaren kan läsa. Låt nivåernas GameObjects vara inaktiva från början. Skriptet aktiverar dem när räknaren når respektive tröskelvärde.

## Kod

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

Koden finns i `examples/world/Clicker.cs`.

`Tier` är en `[Serializable]`-struktur med ett `GameObject` och en `string`. CCK:s kodgenerator tar därför fram serialiseringskod för strukturen. Deklarera sådana nästlade typer som `partial` så att den genererade delen kan ingå i samma typ.

## Tips och vanliga misstag

Låt `count` vara märkt med `[WasmSerialized]` så att startvärdet från Inspector följer med till körtid. Lägg upp nivåerna i Inspector så att du kan dra in objekten i tabellen direkt.

Ändra bara scenen när upplåsningsnivån ändras. Att gå igenom arrayen vid varje klick kostar lite i modulen, och anropen till `SetActive` körs bara när `newUnlocked` skiljer sig från `unlockedIndex`. Det blir ett `SetActive(...)` per nivåbyte. En stränginterpolering per händelse räcker och ryms inom budgeten även vid tusentals klick per sekund. Du behöver ingen `StringBuilder` per klick.

Om du vill spara framstegen skriver du `count` till `FileStorage` vid återställning, vid upplåsning eller efter en kort stunds inaktivitet, som i [Idle-spel](idle.md). Synkronisera räknaren över nätverket bara om du har ett flerspelarläge. I klickspel brukar framstegen vara personliga, och nätverkssynkronisering kräver att du bestämmer vem som har skrivrätt.

## Skriptvalideraren

Klistra in `Clicker.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **World**. Skriptet fungerar också på en prop eftersom det bara använder funktioner som finns i båda kontexterna.

## Bygg vidare

En automatisk klickfunktion som ökar räknaren över tid är ett första steg mot ett [idle-spel](idle.md). Om uppgraderingar ska kosta något drar du av kostnaden från `count` när en uppgradering låses upp och lägger tillbaka den vid återställning. För ljudåterkoppling lägger du till ett barnobjekt med `AudioSource` och spelar upp ett ljudklipp i `OnClicked` (`AudioSource.Play()` har en bindning).

## Fullständig källkod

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
