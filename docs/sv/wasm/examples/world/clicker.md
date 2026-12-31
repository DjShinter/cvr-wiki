---
title: Klickspel
description: Ett klickspel för en spelare i en värld där objekt i scenen låses upp vid bestämda antal klick.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Det här är ett klickspel för en spelare i en värld. En knapp ökar en räknare, och varje gång räknaren når ett inställt tröskelvärde visas motsvarande `GameObject` (en piedestal, en dekoration eller en dörr). Hela tillståndet är lokalt utan nätverkssynkronisering, så varje spelare har sin egen räknare. Tabellen med upplåsningsnivåer ställs in i Inspector, skriptets tillstånd lagras i fält och HUD uppdateras bara när tillståndet ändras. Skriptet använder inga funktioner som bara finns i världar och kan därför även köras på en prop.

## Scenkonfiguration [#scene-setup]

1. Skapa en Canvas i världskoordinater med två knappar, Click och Reset, och två `TextMeshProUGUI`-etiketter för räknaren och ledtråden.
2. Lägg till komponenten `Clicker` på ett GameObject i världen och dra in etiketterna i `Count Label` respektive `Hint Label`.
3. Koppla On Click () på knappen Click till `OnClicked` och motsvarande händelse på knappen Reset till `OnResetClicked`.
4. Fyll i arrayen `Tiers`. Varje upplåsningsnivå har ett tröskelvärde i `Threshold`, ett GameObject i `Unlock` som ska visas och text för ledtråden i `Label`.
5. Inaktivera upplåsningsnivåernas GameObject. Skriptet aktiverar dem när räknaren når respektive tröskelvärde.

## Kod [#code]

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

Skriptet kan även laddas ner som [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` är en struktur märkt med `[Serializable]`, och CCK genererar koden som sparar strukturens värden från Inspector. Deklarera därför sådana nästlade typer som `partial`, precis som själva skriptkomponenten. Utan `partial` går skriptet fortfarande att kompilera, men ingen kod för att spara strukturen genereras. Så snart `Tiers` har en post avbryts CCK-builden med undantaget `InvalidCastException` när värdena från Inspector ska sparas.

## Tips och vanliga misstag [#tips-and-common-mistakes]

`count` börjar på `0` vid varje inläsning. För att kunna välja startvärdet i Inspector ska fältet deklareras som `[SerializeField] private int count;`, eftersom Unity inte visar ett privat fält märkt med `[WasmSerialized]`. Ställ in upplåsningsnivåerna i Inspector i stället för att skapa dem genom kod vid körning. Syftet med tabellen är att objekten ska kunna dras in direkt i fälten.

Uppdatera scenen bara när upplåsningsnivån ändras. Att gå igenom arrayen vid varje klick kräver lite beräkningsarbete, och anropen till `SetActive` sker bara när `newUnlocked` skiljer sig från `unlockedIndex`. Det blir alltså ett `SetActive(...)` per nivåbyte i stället för per klick. En `StringBuilder` för varje klick behövs inte heller. En stränginterpolering per händelse fungerar bra även vid tusentals klick per sekund.

Om framstegen ska sparas mellan körningar bör `count` inte skrivas till `FileStorage` vid varje klick. Spara vid återställning, vid upplåsning eller efter en kort stunds inaktivitet, som i [Idle-spel](idle.md). Synkronisera bara räknaren över nätverket om spelet har ett flerspelarläge. Framstegen i klickspel är vanligtvis individuella och nätverkssynkronisering medför frågor om ägarskap.

## Testning [#test-it]

Använd Build & Test i CCK:s byggverktyg. Klicka tills räknaren når det första tröskelvärdet och kontrollera att objektet för den första upplåsningsnivån visas och att ledtråden går vidare till nästa nivå. Tryck på Reset för att dölja alla objekt igen. Räknaren börjar på noll vid varje inläsning eftersom inget sparas.

## Skriptvalideraren [#validator]

Klistra in `Clicker.cs` i [valideraren](../../validator.mdx) och välj kontexten **World**. Skriptet använder inga funktioner som bara finns i världar och kan därför även köras på en prop.

## Utökningar [#extending-it]

En automatisk klickfunktion som ökar räknaren över tid leder vidare till [Idle-spel](idle.md). För uppgraderingar som kostar något dras kostnaden från `count` när uppgraderingen låses upp och återbetalas vid återställning. För ljudåterkoppling kan ett barnobjekt med en `AudioSource` läggas till och ett ljudklipp spelas upp i `OnClicked` (metoden `AudioSource.Play()` har en bindning).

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
