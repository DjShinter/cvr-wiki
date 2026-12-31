---
title: Visuell roman eller storyboard
description: En liten motor för visuella romaner i världar med förgrenad handling, där texten visas tecken för tecken och varje förgrening har två svarsalternativ.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Den här dialogmotorn passar för en visuell roman eller storyboard med förgrenad handling i en värld. Berättelsen består av en array med strukturer av typen `DialogNode` som redigeras i Inspector. Varje nod innehåller talare, text, nästa nod som standard och två svarsalternativ i form av strängar med varsitt målindex. Texten visas tecken för tecken innan skriptet visar en knapp för att fortsätta eller en panel med två val, beroende på om den aktuella noden har svarsalternativ. Allt sker lokalt i scenen utan lagring eller nätverkstrafik, så varje spelare läser berättelsen i egen takt. Skriptet är avsett för världar men använder inga funktioner som är begränsade till världar och fungerar därför även i en prop.

## Scenkonfiguration [#scene-setup]

En Canvas i världen behöver följande element.

| Element | Funktion |
| --- | --- |
| `speakerLabel` (TMP) | Visar vem som talar. |
| `textLabel` (TMP) | Visar dialogtexten successivt. |
| `continuePanel` | En knapp med `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Två knappar med etiketterna `choiceALabel`, `choiceBLabel`, kopplade till `OnChoiceAClicked` respektive `OnChoiceBClicked`. |

Koppla knapparna i respektive lista On Click (). Lägg sedan komponenten `VisualNovel` på ett GameObject i världen, dra in referenser till etiketterna och panelerna och lägg upp berättelsen i arrayen `Nodes`. Varje post innehåller `speaker`, `text` och antingen `nextDefault` för en linjär fortsättning eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` för en förgrening.

## Dialognodens fält [#shape]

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

Här är några exempel på noder med värden som kan anges i Unitys Inspector.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Centrala metoder [#code-highlights]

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

Om texten fortfarande håller på att visas tecken för tecken visar `OnAdvanceClicked` genast hela texten. Annars går metoden vidare enligt `nextDefault`. `OnChoiceAClicked` och `OnChoiceBClicked` hoppar till respektive målindex. Alla tre metoder är `public` och har attributet `[ExternallyVisible]` eftersom knapparna anropar dem via Unity-händelser.

CCK genererar kod för att spara de värden som anges i Inspector för `DialogNode`. Strukturen behöver därför deklareras som `partial`, precis som själva skriptkomponenten. Utan `partial` kompileras skriptet ändå, men ingen kod genereras för att spara strukturens värden. Så snart det finns en post i `Nodes` avbryts CCK-builden med ett `InvalidCastException` när värdena från Inspector ska sparas.

Skriptet finns också att ladda ner som [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Råd och vanliga misstag [#tips-and-common-mistakes]

Samla hela dialogen i en enda `DialogNode[]` i Inspector, så behövs varken tolkning av dialogen vid körning eller filläsning för varje nod. Att läsa in dialogen från `FileStorage` vid körning skulle kräva spelarens behörighet och en filläsning per nod, trots att dialogen är en statisk resurs.

Med `Time.time` som tidskälla beräknar `Update` hur länge textvisningen har pågått sedan den sparade starttiden `revealStartTime`. Beräkningen kräver få resurser och tidsavvikelser under en session spelar ingen roll för textens visningstakt. Unitys korutiner kan inte användas eftersom `StartCoroutine` inte är tillgänglig för skript. Under den successiva textvisningen allokerar `Substring` en sträng per bildruta, vilket fungerar bra, men ytterligare strängallokeringar bör undvikas.

För att kunna välja startnod i Inspector under testning behöver `currentIndex` deklareras med `[SerializeField]`. I exemplet används `[WasmSerialized]`, som Unity inte visar, så berättelsen börjar alltid vid nod 0. Kontrollera `nextDefault`, `choiceAGoto` och `choiceBGoto` mot `nodes.Length` innan ett hopp, eftersom ogiltiga index inte leder till någon åtgärd eller något felmeddelande.

Om berättelsen förgrenas per användare ska `Player.GetUsername()` undvikas eftersom metoden inte ger en stabil identitet. För att spara framsteg per användare går det att använda `Player.GetUserId()` (kräver behörigheten `AccessUserIdentity`) eller helt enkelt `FileStorage`, där lagringen redan är knuten till användaren.

## Testning [#test-it]

Använd Build & Test i CCK:s byggverktyg. Den första nodens text visas tecken för tecken. Ett tryck på fortsättningsknappen visar hela texten direkt, och nästa tryck för berättelsen vidare. Vid en nod med svarsalternativ visas båda knapparna, som leder till varsin nod. Om en knapp inte har någon effekt, kontrollera att dess målindex ligger inom arrayens gränser.

## Skriptvalideraren [#validator]

Klistra in `VisualNovel.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **World**. Skriptet definierar inga spelhändelser eftersom dialogen är helt lokal.

## Utökningar [#extending-it]

| Utökning | Tillvägagångssätt |
| --- | --- |
| Ljud per replik | Lägg till ett fält av typen `AudioClip` i `DialogNode` och spela upp klippet i `ShowNode`. |
| Porträtt | Lägg till ett fält av typen `Sprite` och byt ut porträttet som visas i en separat `UnityEngine.UI.Image`. |
| Sparade framsteg | Kombinera med sparmetoden i [idle-spelet](idle.md) för att komma ihåg den senast visade noden mellan sessioner. |
| Förgrening med flaggor | Lägg till ett tillstånd i form av `bool[] flags` och villkorsstyrd `goto`-logik i `TakeChoice`. |
| Formaterad text | TMP stöder taggar i löptexten. Lägg in `<color>` / `<b>` i nodens text för att formatera enskilda ord. |

## Fullständig källkod [#full-source]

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

## Vidare läsning [#related]

[Fillagring](../../file-storage.md) beskriver hur framsteg kan sparas, och [Händelser](../../events.md) listar händelserna som kan användas i stället för korutiner.
