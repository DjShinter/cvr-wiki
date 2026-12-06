---
title: Visuell roman og storyboard
description: En liten dialogmotor for visuelle romaner i verdener. Teksten kommer frem tegn for tegn, og ved hver forgrening får spilleren to valg.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Denne lille dialogmotoren passer til visuelle romaner og storyboards med forgrenet dialog i en verden. Historien består av en tabell med `DialogNode`-strukturer som du redigerer i Inspector. Hver node har felt for hvem som snakker, selve replikken og noden dialogen går videre til som standard. Noden har også plass til to valgtekster, med hver sin indeks for hvor dialogen fortsetter. Skriptet viser teksten tegn for tegn før det viser en knapp for å gå videre eller et panel med to alternativer, avhengig av om noden har valg. Hele dialogen foregår lokalt i scenen, uten lagring eller nettverk.

## Sceneoppsett [#scene-setup]

Scenen trenger et Canvas med følgende elementer.

| Element | Funksjon |
| --- | --- |
| `speakerLabel` (TMP) | Navnet på den som snakker. |
| `textLabel` (TMP) | Dialogtekst som kommer frem tegn for tegn. |
| `continuePanel` | Knapp med `Advance`, der `onClick` kaller `OnAdvanceClicked`. |
| `choicePanel` | To knapper med tekstfeltene `choiceALabel` og `choiceBLabel`, koblet til henholdsvis `OnChoiceAClicked` og `OnChoiceBClicked`. |

Legg en `VisualNovel`-komponent på verdenens rotobjekt og bygg opp historien i tabellen `nodes[]`. Fyll ut `speaker` og `text` i hver oppføring. Bruk `nextDefault` når dialogen skal fortsette uten et valg, eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` når den skal forgrene seg.

## Dialognodens struktur [#shape]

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

Her er noen eksempler på hvordan du kan fylle ut dialognodene i Inspector i Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Kode for dialogknappene [#code-highlights]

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

Hvis teksten fortsatt kommer frem tegn for tegn, viser `OnAdvanceClicked` resten med én gang. Er hele teksten allerede synlig, går metoden videre til `nextDefault`. Metodene `OnChoiceAClicked` og `OnChoiceBClicked` går til noden med indeksen for alternativet spilleren valgte. Alle tre metodene er `public` og har attributtet `[ExternallyVisible]` fordi knappene kaller dem gjennom UnityEvents.

CCKs kildekodegenerator lager serialiseringskode for `DialogNode` fordi strukturen inneholder strenger. Deklarer strukturen som `partial`, slik at den genererte koden kan inngå i samme struktur.

Kildekoden ligger i `examples/world/VisualNovel.cs`.

## Råd og vanlige feil [#tips-and-common-mistakes]

Samle hele dialogen i én `DialogNode[]` i Inspector, slik at skriptet slipper å tolke dialogdata under kjøring eller å lese en fil for hver node. Innlasting fra `FileStorage` under kjøring ville krevd tillatelse fra brukeren og et vertskall for hver lesing, selv om dialogen er en statisk ressurs.

I `Update` beregner skriptet hvor mye av teksten som skal vises, ut fra differansen mellom `Time.time` og det lagrede starttidspunktet `revealStartTime`. Beregningen krever lite, og tidsavvik i løpet av en økt har ingen praktisk betydning for tempoet i teksten. Unity-korutiner kan ikke brukes her fordi `StartCoroutine` mangler en binding. Mens teksten kommer frem, reserverer `Substring` minne én gang per bilde. Det går fint, men unngå å opprette flere strenger.

Med `[WasmSerialized]` på `currentIndex` kan du velge startnode i Inspector mens du tester. Kontroller `nextDefault`, `choiceAGoto` og `choiceBGoto` mot `nodes.Length` før skriptet hopper til en annen node, for en ugyldig indeks gir verken et hopp eller en feilmelding.

Hvis historien skal forgrene seg etter hvem som spiller, bør du unngå å bruke `Player.GetUsername()` som identifikator, siden brukernavnet kan endres. Til lagring per bruker kan du bruke `Player.GetUserId()` med tillatelsen `AccessUserIdentity`, eller bruke `FileStorage`, som allerede skiller mellom brukere.

## Validering [#validator]

Lim inn `VisualNovel.cs` i [validatoren](../../validator.mdx) og velg konteksten **World**. Siden hele dialogen foregår lokalt, definerer skriptet ingen spillhendelser.

## Mulige utvidelser [#extending-it]

| Utvidelse | Oppsett |
| --- | --- |
| Lyd per replikk | Legg inn et `AudioClip`-felt i `DialogNode`, og spill av klippet i `ShowNode`. |
| Portretter | Legg inn et `Sprite`-felt, og bruk spriten til å bytte portrett i en egen `UnityEngine.UI.Image`. |
| Lagring av framdrift | Bruk lagringsoppsettet fra [Spill med passiv framdrift](idle.md) til å huske sist viste node fra én økt til den neste. |
| Flaggstyrte forgreninger | Lagre tilstanden i en `bool[] flags` og legg til betinget `goto`-logikk i `TakeChoice`. |
| Formatert tekst | TMP støtter tagger i løpende tekst, så bruk `<color>` / `<b>` i nodeteksten for å formatere enkeltord. |

## Fullstendig kildekode [#full-source]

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

## Videre lesing [#related]

[Fillagring](../../file-storage.md) beskriver hvordan du kan lagre framdriften, og [Hendelser](../../events.md) viser hvilke hendelser som kan brukes til å erstatte korutiner.
