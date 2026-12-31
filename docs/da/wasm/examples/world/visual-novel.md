---
title: Visuel roman / storyboard
description: En lille motor til visuelle romaner i verdener med forgrenet dialog, tekst, der vises tegn for tegn, og to valgmuligheder ved hver forgrening.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Eksemplet viser en lille motor til forgrenet dialog, som kan bruges til en visuel roman eller et storyboard i en verden. Historien ligger i et array af structs af typen `DialogNode`, som du redigerer i Inspector. Hver dialogknude indeholder taleren, replikken, den næste knude som standard samt to valgtekster med hver sit indeks for, hvor valget fører hen. Scriptet viser teksten tegn for tegn og viser derefter enten en knap til at fortsætte eller et panel med to valgmuligheder, alt efter om den aktuelle knude indeholder valg. Alt foregår lokalt i scenen uden lagring eller netværk, så hver spiller læser historien i sit eget tempo. Scriptet er skrevet til en verden og bruger ingen funktioner, der er forbeholdt verdener, så det kører også i en prop.

## Sceneopsætning [#scene-setup]

Opret et Canvas i verdenen med følgende elementer.

| Element | Formål |
| --- | --- |
| `speakerLabel` (TMP) | Navnet på den, der taler. |
| `textLabel` (TMP) | Dialogtekst, der vises gradvist. |
| `continuePanel` | En knap med funktionen `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | To knapper med tekstfelterne `choiceALabel`, `choiceBLabel`, som kalder henholdsvis `OnChoiceAClicked` og `OnChoiceBClicked`. |

Tilknyt knappernes kald i deres On Click ()-lister, tilføj derefter komponenten `VisualNovel` til et GameObject i verdenen, træk tekstfelter og paneler ind i komponenten, og byg historien op i dens array `Nodes`. Hver post har `speaker`, `text` og enten `nextDefault` til at fortsætte ad samme vej eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` til en forgrening.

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

Her er nogle eksempler på dialogknuder, som du kan udfylde dem i Unitys Inspector.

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

`OnAdvanceClicked` viser straks hele replikken, hvis teksten stadig er ved at komme frem, og fortsætter ellers til `nextDefault`. `OnChoiceAClicked` og `OnChoiceBClicked` springer til det indeks, som valget angiver. Alle tre metoder er `public` og har attributten `[ExternallyVisible]`, fordi knapperne kalder dem via UnityEvents.

CCK genererer koden, der gemmer værdierne fra Inspector for `DialogNode`. Erklær derfor typen som `partial`, ligesom selve scriptklassen. Uden `partial` kompilerer scriptet stadig, men CCK genererer ingen kode til at gemme structens værdier. Så snart `Nodes` indeholder en post, stopper CCK-buildet med en `InvalidCastException`, mens det gemmer værdierne fra Inspector.

Scriptet kan også hentes som [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Praktiske råd og typiske fejl [#tips-and-common-mistakes]

Saml hele dialogen i ét `DialogNode[]` i Inspector, så scriptet hverken skal fortolke data under kørsel eller læse en fil for hver dialogknude. Indlæsning fra `FileStorage` under kørsel ville kræve spillerens tilladelse og en fillæsning for hver knude, selv om dialogen er et statisk asset.

Scriptet bruger forskellen i `Time.time` i `Update` i forhold til det gemte starttidspunkt i `revealStartTime` til at beregne, hvor lang tid der er gået. Det kræver få ressourcer, og tidsdrift i løbet af en session har ingen betydning for tekstens tempo. Unitys korutiner er ikke en mulighed her, da `StartCoroutine` ikke er tilgængelig for scripts. Under tekstvisningen allokerer `Substring` én gang pr. billede. Det er acceptabelt, men undgå yderligere strengallokeringer.

Erklær `currentIndex` med `[SerializeField]`, hvis du under test vil vælge startknuden i Inspector. I eksemplet er feltet markeret med `[WasmSerialized]`, som Unity ikke viser, så historien starter altid ved knude 0. Kontrollér `nextDefault`, `choiceAGoto` og `choiceBGoto` i forhold til `nodes.Length`, før scriptet springer videre, da ugyldige indeks ignoreres uden fejlmeddelelse.

Hvis historien forgrener sig efter den enkelte bruger, bør du undgå `Player.GetUsername()`, da brugernavnet ikke er en stabil identifikator. Brug `Player.GetUserId()` (kræver tilladelsen `AccessUserIdentity`) til at gemme data for den enkelte bruger, eller brug blot `FileStorage`, som allerede holder brugernes data adskilt.

## Afprøvning [#test-it]

Brug Build & Test i CCK's buildpanel. Den første dialogknudes tekst vises tegn for tegn. Tryk én gang på knappen til at fortsætte for at vise resten af teksten straks og igen for at gå videre. Ved en knude med valgmuligheder vises begge valgknapper, som fører videre til hver sin knude. Hvis en knap ikke gør noget, skal du kontrollere, at dens målindeks ligger inden for arrayets grænser.

## Validator [#validator]

Indsæt `VisualNovel.cs` i [validatoren](../../validator.mdx) med **World** som kontekst. Scriptet definerer ingen spilhændelser, eftersom dialogen foregår helt lokalt.

## Mulige udvidelser [#extending-it]

| Udvidelse | Fremgangsmåde |
| --- | --- |
| Lyd pr. replik | Tilføj et felt af typen `AudioClip` til `DialogNode`, og afspil klippet i `ShowNode`. |
| Portrætter | Tilføj et felt af typen `Sprite`, og udskift billedet i en `UnityEngine.UI.Image` beregnet til portrættet. |
| Lagring af fremskridt | Kombinér med lagringsmetoden fra [Passivt spil](idle.md), så scriptet husker den sidst viste dialogknude på tværs af sessioner. |
| Forgrening styret af flag | Tilføj en tilstand i `bool[] flags` og betinget `goto`-logik i `TakeChoice`. |
| Formateret tekst | TMP understøtter formateringskoder i teksten, så brug `<color>` / `<b>` i dialogknudens tekst til at formatere enkelte ord. |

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

Siden om [fillager](../../file-storage.md) hjælper, hvis du tilføjer lagring af fremskridt, og siden om [hændelser](../../events.md) gennemgår de hændelser, du kan bruge i stedet for korutiner.
