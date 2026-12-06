---
title: Klickspel
description: Ett klickspel för en spelare där antalet klick avgör när objekt i världsscenen låses upp.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

Varje tryck på knappen ökar räknaren, och varje gång den når ett inställt tröskelvärde visas motsvarande `GameObject`, till exempel en piedestal, en dekoration eller en dörr. Tillståndet är helt lokalt och synkroniseras inte över nätverket, så varje spelare har sin egen räknare.

Tabellen med upplåsningsnivåer ställs in i Inspector. Spelets tillstånd ligger i fält märkta med `[WasmSerialized]`, och HUD uppdateras bara när tillståndet ändras.

## Scenkonfiguration [#scene-setup]

Skapa en Canvas i världsscenen och lägg till knapparna ”Klicka” (`onClick` → `OnClicked`) och ”Återställ” (`onClick` → `OnResetClicked`). Lägg också till två komponenter av typen `TextMeshProUGUI` med namnen `countLabel` och `hintLabel`.

Placera komponenten `Clicker` på världens rotobjekt, koppla de två TMP-fälten och fyll i arrayen `tiers[]` i Inspector. Varje upplåsningsnivå anger vilket `GameObject` som ska aktiveras, vilket tröskelvärde som gäller och vilken etikett spelaren ska få se. Låt objekten vara inaktiva från början, så aktiverar skriptet dem när räknaren når respektive tröskelvärde.

## Kodutdrag [#code]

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

Källfilen är `examples/world/Clicker.cs`.

Eftersom `Tier` är en struktur märkt med `[Serializable]` som innehåller ett `GameObject` och en `string`, genererar CCK serialiseringskod för den. Sådana nästlade typer behöver deklareras som `partial` för att den genererade delen ska kunna ingå i samma typ.

## Tips och vanliga misstag [#tips-and-common-mistakes]

När `count` är märkt med `[WasmSerialized]` följer startvärdet från Inspector med när skriptet körs. Poängen med tabellen är att objekten kan dras in direkt i Inspector, så upplåsningsnivåerna ställs in där i stället för att skapas av kod vid körning.

Det räcker att uppdatera scenen när upplåsningsnivån ändras. Att gå igenom arrayen vid varje klick kräver lite arbete i modulen, och anropen till `SetActive` görs först när `newUnlocked` skiljer sig från `unlockedIndex`. Det blir alltså ett `SetActive(...)` per nivåbyte. En `StringBuilder` behövs inte för varje klick, eftersom en stränginterpolering per händelse ryms inom budgeten även vid tusentals klick per sekund.

Om du vill spara framsras mellan sessioner kan `count` sparas via `FileStorage` vid återställning, vid upplåsning eller efter en kort stunds inaktivitet, som i exemplet [Idle-spel](idle.md). Då slipper skriptet skriva till fil vid varje klick. Räknaren bör bara synkroniseras över nätverket i flerspelarläge, eftersom framstegen i ett klickspel vanligtvis är individuella och synkroniseringen kräver att skrivrätten hanteras.

## Skriptvalideraren [#validator]

Klistra in `Clicker.cs` i [Skriptvalideraren](../../validator.mdx) och välj **World**. Eftersom ingen av funktionerna kräver en värld kan skriptet även köras på en prop.

## Möjliga utbyggnader [#extending-it]

En funktion som automatiskt ökar räknaren över tid är ett steg mot ett [idle-spel](idle.md). För uppgraderingar med en kostnad dras beloppet från `count` när uppgraderingen låses upp och läggs tillbaka vid återställning. Ljudåterkoppling kan läggas till med ett barnobjekt med `AudioSource` och ett ljudklipp som spelas upp i `OnClicked` via den bundna metoden `AudioSource.Play()`.

## Fullständig källkod [#full-source]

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
