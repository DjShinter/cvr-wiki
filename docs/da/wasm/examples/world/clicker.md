---
title: Klikspil
description: Et klikspil for én spiller til verdener, hvor objekter i scenen låses op ved et bestemt antal klik.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

Dette klikspil til en verden er beregnet til én spiller. En knap øger en tæller, og hver gang tælleren når en oplåsningsgrænse, du har angivet, bliver det tilhørende `GameObject` synligt (en piedestal, en dekoration eller en dør). Hele tilstanden er lokal uden netværkssynkronisering, så hver spiller har sin egen tæller. Tabellen med oplåsningstrin indstilles i Inspector, scriptet holder sin tilstand i felter, og HUD'en opdateres kun, når tilstanden ændrer sig. Scriptet bruger ingen funktioner, der er forbeholdt verdener, og kører derfor også på en prop.

## Sceneopsætning [#scene-setup]

1. Opret et Canvas i verdensrummet med de to knapper Click og Reset samt to `TextMeshProUGUI`-tekstfelter til henholdsvis tælleren og et tip.
2. Tilføj komponenten `Clicker` til et GameObject i verdenen, og træk tekstfelterne ind i `Count Label` og `Hint Label`.
3. Sæt On Click () på knappen Click til at kalde `OnClicked` og på Reset til at kalde `OnResetClicked`.
4. Udfyld arrayet `Tiers`. Hvert oplåsningstrin har en `Threshold`, et GameObject i `Unlock`, der skal vises, og en `Label` til tippets tekst.
5. Deaktivér oplåsningstrinnenes GameObjects. Scriptet aktiverer dem, efterhånden som tælleren når de respektive grænser.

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

Koden kan også hentes som [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs).

`Tier` er en struct markeret med `[Serializable]`, og CCK genererer koden, der gemmer dens værdier fra Inspector. Erklær derfor den slags indlejrede typer som `partial`, ligesom selve scriptkomponenten. Uden `partial` kompilerer scriptet stadig, men CCK genererer ingen kode til at gemme structen. Så snart `Tiers` har et element, stopper CCK-buildet med en `InvalidCastException`, mens værdierne fra Inspector gemmes.

## Implementering og typiske fejl [#tips-and-common-mistakes]

`count` starter ved `0` ved hver indlæsning. Erklær feltet som `[SerializeField] private int count;` for at vælge en startværdi i Inspector, da Unity ikke viser et privat felt med `[WasmSerialized]`. Indstil oplåsningstrinnene i Inspector, så du kan trække og slippe objekterne direkte i tabellen uden at opbygge den i kode under kørsel.

Foretag kun ændringer i scenen ved skift mellem oplåsningstrin. Det kræver få beregninger at gennemløbe arrayet ved hvert klik, og kaldene til `SetActive` udføres kun, når `newUnlocked` afviger fra `unlockedIndex`. Dermed foretages ét kald til `SetActive(...)` pr. trinskift frem for pr. klik. En `StringBuilder` ved hvert klik er heller ikke nødvendig. Én strenginterpolation pr. hændelse er tilstrækkelig, og selv tusindvis af klik i sekundet holder sig inden for budgettet.

Hvis spillet skal have vedvarende lagring, så undgå at skrive `count` til `FileStorage` ved hvert klik. Gem ved nulstilling, ved oplåsning eller efter et kort tidsrum uden aktivitet, som vist i [Passivt spil](idle.md). Synkronisér kun tælleren over netværket, hvis spillet har en flerspillertilstand. Klikspil handler som regel om den enkelte spillers fremskridt, og netværkssynkronisering medfører problemer med ejerskab.

## Afprøvning [#test-it]

Brug Build & Test i CCK's buildpanel. Klik, indtil tælleren når den første oplåsningsgrænse, og kontrollér, at objektet på første trin dukker op, og at tippet viser næste trin. Tryk på Reset for at skjule det hele igen. Tælleren starter ved nul ved hver indlæsning, fordi intet gemmes.

## Validering [#validator]

Indsæt `Clicker.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Scriptet bruger ingen funktioner, der er forbeholdt verdener, så det kan også køre på en prop.

## Udvidelser af eksemplet [#extending-it]

En automatisk klikfunktion, der øger tælleren over tid, fører videre til [Passivt spil](idle.md). Hvis en opgradering skal koste noget, så træk prisen fra `count`, når opgraderingen låses op, og læg beløbet til igen ved nulstilling. Tilføj et underobjekt med en `AudioSource`, og afspil et klip i `OnClicked` for at give spilleren lyd som feedback (`AudioSource.Play()` er bundet).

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
