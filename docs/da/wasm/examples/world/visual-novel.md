---
title: Visuel roman eller storyboard
description: En enkel motor til visuelle romaner i verdener, hvor teksten vises tegn for tegn, og læseren kan vælge mellem to veje videre.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Denne lille dialogmotor lader dig lave en visuel roman eller et storyboard i en verden, hvor læserens valg afgør, hvordan historien fortsætter. Historien ligger i et array af `DialogNode`-structs, som du redigerer i Inspector. Hver dialogknude angiver, hvem der taler, hvad de siger, hvilken knude der følger som standard, og to valgtekster med indeks for, hvor de fører hen. Scriptet viser teksten tegn for tegn. Derefter vises enten en knap til at fortsætte eller et panel med to valg, alt efter om den aktuelle knude har valg. Alt foregår lokalt i scenen, uden lagring eller netværk.

## Opsætning af scenen

Du skal bruge et Canvas i verdenen med følgende elementer.

| Element | Formål |
| --- | --- |
| `speakerLabel` (TMP) | Viser, hvem der taler. |
| `textLabel` (TMP) | Viser dialogteksten gradvist. |
| `continuePanel` | Indeholder knappen `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Indeholder to knapper med tekstfelterne `choiceALabel` og `choiceBLabel`. Knyt dem til henholdsvis `OnChoiceAClicked` og `OnChoiceBClicked`. |

Tilføj en `VisualNovel`-komponent til verdens rodobjekt, og byg historien op i arrayet `nodes[]`. Hver knude har `speaker` og `text`. Brug enten `nextDefault` til at fortsætte direkte eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` til at lade historien forgrene sig.

## Dialogknudens struktur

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

Her er nogle eksempler på knuder, som du kan udfylde dem i Unitys Inspector.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Centrale dele af koden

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

`OnAdvanceClicked` viser straks hele teksten, hvis den stadig er ved at blive vist tegn for tegn. Hvis hele teksten allerede er synlig, fortsætter knappen til `nextDefault`. `OnChoiceAClicked` og `OnChoiceBClicked` hopper til indekset for det valgte svar. Alle tre metoder er `public` og `[ExternallyVisible]`, fordi knapperne kalder dem gennem UnityEvents.

Fordi `DialogNode` indeholder strenge, danner CCK's kildegenerator serialiseringskode til typen. Erklær typen `partial`, så den genererede kode kan indgå i den.

Se kildefilen `examples/world/VisualNovel.cs`.

## Tips og almindelige fejl

Læg hele dialogen i ét `DialogNode[]` i Inspector. Så slipper du for at fortolke dialogdata under kørsel eller læse en fil for hver knude. Hvis du indlæste dialogen fra `FileStorage` under kørsel, ville det kræve en brugertilladelse og et værtskald pr. læsning, selv om dialogen er et statisk asset.

Den gradvise visning bruger forskellen mellem `Time.time` og den gemte starttid. Beregningen kører i `Update` med starttiden i `revealStartTime`. Beregningen kræver kun lidt arbejde, og tidsdrift i løbet af en session har ingen praktisk betydning for, hvor hurtigt teksten vises. Unitys korutiner kan ikke bruges her, fordi `StartCoroutine` ikke er en del af API-grænsefladen. `Substring` allokerer en streng pr. billede, mens teksten vises gradvist. Det er fint, men undgå at allokere flere strenge undervejs.

Når `currentIndex` er markeret med `[WasmSerialized]`, kan du vælge startknuden i Inspector til test. Kontrollér `nextDefault`, `choiceAGoto` og `choiceBGoto` mod `nodes.Length`, før du hopper videre. Et ugyldigt indeks gør ingenting og giver ingen fejlbesked.

Hvis historien skal forgrene sig forskelligt fra bruger til bruger, så undgå `Player.GetUsername()`, fordi brugernavne kan ændre sig. Hvis du vil gemme pr. bruger, kan du bruge `Player.GetUserId()` (kræver tilladelsen `AccessUserIdentity`) eller bare `FileStorage`, som i forvejen gemmer pr. bruger.

## Validator

Indsæt `VisualNovel.cs` i [validatoren](../../validator.mdx), og vælg konteksten **World**. Scriptet definerer ingen spilhændelser, fordi hele dialogen foregår lokalt.

## Sådan kan du udvide eksemplet

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Lyd til hver replik | Tilføj et `AudioClip`-felt til `DialogNode`, og afspil klippet i `ShowNode`. |
| Portrætter | Tilføj et `Sprite`-felt, og indsæt det aktuelle portræt i en `UnityEngine.UI.Image`, du bruger til formålet. |
| Gem fremskridt | Gem og indlæs som i [Passivt spil](idle.md), så spillet kan huske den sidst viste knude på tværs af sessioner. |
| Forgrening efter flag | Gem flagene i `bool[] flags`, og brug betinget `goto`-logik i `TakeChoice`. |
| Formateret tekst | TMP understøtter tags i teksten. Brug `<color>` / `<b>` i knudens tekst, hvis du vil formatere enkelte ord. |

## Hele kildekoden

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

## Relaterede sider

Se [fillager](../../file-storage.md), hvis du vil gemme fremskridt, og [hændelser](../../events.md) for de hændelser, du kan bruge i stedet for korutiner.
