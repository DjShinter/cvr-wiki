---
title: Visuell roman / storyboard
description: En enkel motor for visuelle romaner i verdener, der teksten vises tegn for tegn og hver forgrening har to valg.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Dette er en enkel motor for forgrenet dialog som du kan bruke til en visuell roman eller et storyboard i en verden. Historien ligger i en tabell med `DialogNode`-strukturer som du redigerer i Inspector. Hver dialognode har en taler, en tekst, en standardverdi for neste node og to valgtekster med hver sin indeks for hvor historien skal fortsette. Skriptet viser teksten tegn for tegn. Deretter viser det enten en knapp for å fortsette eller et panel med to valg, avhengig av om noden har valg. Alt skjer lokalt i scenen, uten lagring eller nettverk.

## Sceneoppsett

Du trenger et Canvas i verdenen med disse elementene.

| Element | Hva det brukes til |
| --- | --- |
| `speakerLabel` (TMP) | Viser hvem som snakker. |
| `textLabel` (TMP) | Viser dialogteksten gradvis. |
| `continuePanel` | En knapp for `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | To knapper med tekstfeltene `choiceALabel` og `choiceBLabel`, koblet til `OnChoiceAClicked` og `OnChoiceBClicked`. |

Legg en `VisualNovel`-komponent på rotobjektet i verdenen og bygg opp historien i tabellen `nodes[]`. Hver oppføring har `speaker` og `text`. Bruk `nextDefault` for å fortsette rett til neste node, eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` for å forgrene historien.

## Dialognodens struktur

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Slik kan du fylle ut noen dialognoder i Inspector i Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Slik håndteres knappetrykk

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

`OnAdvanceClicked` viser hele teksten med én gang hvis den fortsatt vises gradvis. Hvis alt allerede vises, går metoden videre til `nextDefault`. `OnChoiceAClicked` og `OnChoiceBClicked` hopper til indeksen for det valgte alternativet. Alle tre er `public` og merket med `[ExternallyVisible]` fordi knappene kaller dem gjennom UnityEvents.

CCKs kildekodegenerator lager serialiseringskode for `DialogNode` fordi strukturen inneholder strenger. Deklarer derfor strukturen som `partial`, slik at den genererte delen kan utvide den.

Du finner kildekoden i `examples/world/VisualNovel.cs`.

## Tips og vanlige feil

Legg hele dialogen i én `DialogNode[]` i Inspector. Da slipper du å tolke tekst mens skriptet kjører eller å lese fra en fil for hver node. Å laste inn dialogen fra `FileStorage` mens skriptet kjører, ville krevd en brukertillatelse og et vertskall per lesing for en ressurs som er statisk.

For å vise teksten gradvis beregner skriptet i `Update` differansen mellom `Time.time` og den lagrede verdien `revealStartTime`. Det krever lite arbeid, og tidsavvik i løpet av en økt har lite å si for tempoet på teksten. Du kan ikke bruke korutiner fra Unity her fordi det ikke finnes noen binding for `StartCoroutine`. `Substring` tildeler minne én gang per bilde mens teksten vises gradvis. Det går fint, men unngå å opprette flere strenger enn det.

Med `[WasmSerialized]` på `currentIndex` kan du angi startnoden i Inspector under testing. Sjekk `nextDefault`, `choiceAGoto` og `choiceBGoto` mot `nodes.Length` før du hopper, for ugyldige indekser gjør ingenting og gir ingen feilmelding.

Hvis historien forgrener seg etter hvem som spiller, bør du unngå `Player.GetUsername()` fordi brukernavnet kan endres. For lagring per bruker kan du bruke `Player.GetUserId()` (krever tillatelsen `AccessUserIdentity`) eller bare `FileStorage`, som allerede lagrer per bruker.

## Validator

Lim inn `VisualNovel.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Skriptet definerer ingen spillhendelser, siden hele dialogen kjøres lokalt.

## Utvidelser

| Utvidelse | Framgangsmåte |
| --- | --- |
| Lyd per replikk | Legg til et `AudioClip`-felt i `DialogNode` og spill av klippet i `ShowNode`. |
| Portretter | Legg til et `Sprite`-felt og bruk spriten til å bytte portrett i en egen `UnityEngine.UI.Image`. |
| Lagre framdrift | Bruk lagringsmønsteret fra [Spill med passiv framdrift](idle.md) til å huske siste viste node på tvers av økter. |
| Forgrening basert på flagg | Bruk en `bool[] flags` til å holde på tilstanden og legg inn betinget `goto`-logikk i `TakeChoice`. |
| Formatert tekst | TMP støtter tagger i teksten. Bruk `<color>` / `<b>` i nodeteksten for å formatere enkeltord. |

## Fullstendig kildekode

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## Relatert

Se [Fillagring](../../file-storage.md) hvis du vil lagre framdriften. [Hendelser](../../events.md) viser hvilke hendelser du kan bruke i stedet for korutiner.
