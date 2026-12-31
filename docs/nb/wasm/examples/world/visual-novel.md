---
title: Visuell roman og storyboard
description: En liten motor for visuelle romaner med forgrenet dialog i verdener, der teksten vises tegn for tegn og hver forgrening har to valg.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Denne lille motoren for forgrenet dialog kan brukes til en visuell roman eller et storyboard i en verden. Historien ligger i en tabell med `DialogNode`-strukturer som du redigerer i Inspector. Hver node inneholder navnet på den som snakker, teksten, neste node som standard og to valgtekster med hver sin indeks for hvilken node historien skal gå videre til. Skriptet viser teksten tegn for tegn før det viser enten en knapp for å fortsette eller et panel med to valg, avhengig av om den gjeldende noden har valg. Alt skjer lokalt i scenen, uten lagring eller nettverkskommunikasjon, slik at hver spiller kan lese historien i sitt eget tempo. Skriptet er laget for verdener, men bruker ingen funksjoner som er forbeholdt verdener, så det kan også kjøres i en prop.

## Sceneoppsett [#scene-setup]

Verdenen trenger en Canvas-komponent med følgende elementer.

| Element | Funksjon |
| --- | --- |
| `speakerLabel` (TMP) | Navnet på den som snakker. |
| `textLabel` (TMP) | Dialogtekst som vises gradvis. |
| `continuePanel` | En knapp med `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | To knapper med tekstfeltene `choiceALabel` og `choiceBLabel`, koblet til henholdsvis `OnChoiceAClicked` og `OnChoiceBClicked`. |

Koble opp knappene i listene On Click (), legg en `VisualNovel`-komponent på et GameObject i verdenen, dra inn tekstfeltene og panelene og bygg opp historien i tabellen `Nodes`. Hver oppføring har `speaker` og `text`, og enten `nextDefault` for å fortsette lineært eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` for å forgrene historien.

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

Her er noen eksempler på noder slik du kan fylle dem ut i Inspector i Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Sentrale deler av koden [#code-highlights]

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

`OnAdvanceClicked` viser hele teksten med en gang hvis den fortsatt er i ferd med å vises, og går ellers videre til `nextDefault`. `OnChoiceAClicked` og `OnChoiceBClicked` hopper til noden med indeksen for det valgte alternativet. Alle tre metodene er `public` og har attributtet `[ExternallyVisible]` fordi knappene kaller dem gjennom UnityEvents.

CCK genererer koden som lagrer verdiene for `DialogNode` fra Inspector, så deklarer strukturen som `partial`, på samme måte som selve skriptkomponenten. Uten `partial` kompilerer skriptet fortsatt, men CCK genererer ingen lagringskode for strukturen. Så snart `Nodes` har en oppføring, stopper CCK-builden med et `InvalidCastException`-unntak under lagring av verdiene fra Inspector.

Du kan også laste ned skriptet fra [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Råd og vanlige feil [#tips-and-common-mistakes]

Samle hele dialogen i én `DialogNode[]` i Inspector, slik at skriptet slipper å tolke data under kjøring eller lese fra en fil for hver node. Innlasting fra `FileStorage` under kjøring ville krevd tillatelse fra spilleren og én fillesing per node, selv om dialogen egentlig er en statisk ressurs.

Skriptet beregner hvor mye tekst som skal vises, ut fra endringen i `Time.time` i `Update`, med det lagrede starttidspunktet `revealStartTime` som referanse. Beregningen krever lite, og tidsavvik i løpet av en økt har ingen betydning for tempoet i teksten. Unity-korutiner kan ikke brukes her fordi `StartCoroutine` er utilgjengelig for skript. Mens teksten vises gradvis, allokerer `Substring` minne én gang per bilde. Det går fint, men unngå å allokere minne til flere strenger.

Deklarer `currentIndex` med `[SerializeField]` hvis du vil velge startnode i Inspector under testing. I eksemplet har feltet attributtet `[WasmSerialized]`, som Unity ikke viser, så historien starter alltid ved node 0. Kontroller `nextDefault`, `choiceAGoto` og `choiceBGoto` mot `nodes.Length` før du hopper til en annen node, fordi en ugyldig indeks verken fører til et hopp eller en feilmelding.

Hvis historien skal forgrene seg etter hvem som spiller, bør du unngå `Player.GetUsername()` fordi brukernavnet ikke er en stabil identifikator. Til lagring per bruker kan du bruke `Player.GetUserId()` (krever tillatelsen `AccessUserIdentity`) eller ganske enkelt `FileStorage`, som allerede skiller mellom brukere.

## Testing [#test-it]

Bruk Build & Test i CCKs byggeverktøy. Teksten i den første noden kommer fram tegn for tegn. Trykk på fortsettknappen én gang for å vise hele teksten med en gang, og én gang til for å gå videre. Når en node har valg, vises begge valgknappene, som hver fører til sin egen node. Hvis en knapp ikke har noen virkning, kontroller at indeksen for noden ligger innenfor tabellen.

## Validering [#validator]

Lim inn `VisualNovel.cs` i [validatoren](../../validator.mdx) med konteksten **World**. Skriptet definerer ingen spillhendelser, siden dialogen foregår helt lokalt.

## Mulige utvidelser [#extending-it]

| Utvidelse | Framgangsmåte |
| --- | --- |
| Lyd per replikk | Legg til et `AudioClip`-felt i `DialogNode` og spill av klippet i `ShowNode`. |
| Portretter | Legg til et `Sprite`-felt og vis den valgte spriten i en egen `UnityEngine.UI.Image`. |
| Lagring av framdrift | Kombiner med lagringsmønsteret fra [Spill med passiv framdrift](idle.md) for å huske sist viste node på tvers av økter. |
| Flaggstyrte forgreninger | Legg til en `bool[] flags` for tilstanden og betinget `goto`-logikk i `TakeChoice`. |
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

[Fillagring](../../file-storage.md) er nyttig hvis du legger til lagring av framdriften, og [Hendelser](../../events.md) gir en oversikt over hendelsene du kan bruke i stedet for korutiner.
