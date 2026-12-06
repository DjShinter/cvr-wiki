---
title: Dialogmotor til visuelle romaner og storyboards
description: En enkel motor til visuelle romaner i verdener, hvor teksten kommer frem tegn for tegn, og spilleren har to valgmuligheder ved hver forgrening.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Eksemplet viser en enkel motor til forgrenet dialog, som kan bruges til en visuel roman eller et storyboard i en verden. Historien ligger i et array af structs af typen `DialogNode`, som du redigerer i Inspector. Hver dialogknude angiver taleren, replikken og den knude, der følger som standard. Den har desuden plads til to valgtekster med hver sit indeks for, hvor valget fører hen. Scriptet lader teksten komme frem tegn for tegn og viser derefter enten en knap til at fortsætte eller et panel med to valgmuligheder, alt efter om spilleren skal træffe et valg. Alt foregår lokalt i scenen uden lagring eller netværk.

## Opsætning af scenen [#scene-setup]

Opsætningen kræver et Canvas i verdenen med følgende elementer.

| Element | Formål |
| --- | --- |
| `speakerLabel` (TMP) | Navnet på den, der taler. |
| `textLabel` (TMP) | Dialogtekst, der kommer frem tegn for tegn. |
| `continuePanel` | Panel med knappen `Advance`, som fortsætter dialogen (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Panel med to knapper, hvis tekster står i `choiceALabel` og `choiceBLabel`. Knapperne kalder henholdsvis `OnChoiceAClicked` og `OnChoiceBClicked`. |

Tilføj komponenten `VisualNovel` til verdenens rodobjekt, og byg historien op i arrayet `nodes[]`. Udfyld `speaker` og `text` for hver dialogknude, og brug enten `nextDefault` til at fortsætte uden et valg eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` til at forgrene historien.

## Dialogknudens struktur [#shape]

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

Eksemplerne viser, hvordan dialogknuderne kan udfyldes i Unitys Inspector.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Tekstvisning og valg [#code-highlights]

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

`OnAdvanceClicked` viser straks hele teksten, hvis den endnu ikke er kommet helt frem, og går ellers videre til den dialogknude, som `nextDefault` angiver. Når spilleren vælger et svar, fører `OnChoiceAClicked` eller `OnChoiceBClicked` dialogen videre til den knude, som svarets indeks peger på. Alle tre metoder er `public` og har attributten `[ExternallyVisible]`, fordi knapperne kalder dem via UnityEvents.

CCK's kildegenerator skriver serialiseringskode til `DialogNode`, fordi typen indeholder strenge. Erklær derfor typen som `partial`, så den genererede kode kan blive en del af den.

Scriptet ligger i `examples/world/VisualNovel.cs`.

## Praktiske råd og typiske fejl [#tips-and-common-mistakes]

Saml hele dialogen i ét `DialogNode[]` i Inspector, så scriptet kan bruge dataene uden at fortolke dem under kørsel eller læse en fil for hver dialogknude. Indlæsning fra `FileStorage` under kørsel ville kræve tilladelse fra brugeren og et kald til værten for hver læsning, selv om dialogen er et statisk asset.

Scriptet beregner ud fra `Time.time` i `Update`, hvor lang tid der er gået siden starttidspunktet i `revealStartTime`, og bruger resultatet til at afgøre, hvor mange tegn der skal vises. Beregningen kræver få ressourcer, og tidsdrift i løbet af en session har ingen praktisk betydning for, hvor hurtigt teksten kommer frem. Unitys korutiner kan ikke bruges her, fordi `StartCoroutine` ikke har en binding i WASM-grænsefladen. Mens teksten kommer frem, allokerer `Substring` én streng pr. billede. Det er acceptabelt, men undgå yderligere strengallokeringer i den periode.

Når feltet `currentIndex` har attributten `[WasmSerialized]`, kan du vælge i Inspector, hvilken dialogknude historien starter med under en test. Kontrollér `nextDefault`, `choiceAGoto` og `choiceBGoto` i forhold til `nodes.Length`, før scriptet går videre, da det ignorerer ugyldige indeks uden at melde fejl.

Hvis historiens forgreninger skal afhænge af den enkelte bruger, er `Player.GetUsername()` uegnet, fordi brugernavnet ikke er en stabil identifikator. Brug `Player.GetUserId()` med tilladelsen `AccessUserIdentity`, hvis du vil gemme for hver bruger, eller brug `FileStorage`, som allerede holder brugernes data adskilt.

## Validator [#validator]

Indsæt `VisualNovel.cs` i [validatoren](../../validator.mdx) med **World** som kontekst. Da dialogen foregår lokalt, definerer scriptet ingen spilhændelser.

## Udvidelsesmuligheder [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Lyd pr. replik | Tilføj et felt af typen `AudioClip` til `DialogNode`, og afspil klippet i `ShowNode`. |
| Portrætter | Tilføj et felt af typen `Sprite`, og vis det aktuelle portræt i en `UnityEngine.UI.Image` beregnet til formålet. |
| Lagring af fremskridt | Brug fremgangsmåden fra [Passivt spil](idle.md), så spillet kan huske, hvilken dialogknude spilleren sidst så, når en ny session begynder. |
| Forgrening styret af flag | Gem flagene i `bool[] flags`, og brug betinget `goto`-logik i `TakeChoice` til at vælge næste dialogknude ud fra flagene. |
| Formateret tekst | TMP understøtter formatering direkte i dialogteksten, så brug `<color>` / `<b>` til at formatere enkelte ord. |

## Komplet kildekode [#full-source]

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

## Relaterede sider [#related]

Siden om [fillager](../../file-storage.md) beskriver, hvordan fremskridt kan gemmes, mens oversigten over [hændelser](../../events.md) viser, hvilke hændelser der kan bruges i stedet for korutiner.
