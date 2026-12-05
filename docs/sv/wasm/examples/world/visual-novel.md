---
title: Visuell roman eller storyboard
description: En liten motor för visuella romaner i världar. Texten visas tecken för tecken, och där berättelsen förgrenas får spelaren två val.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Den här lilla motorn hanterar förgrenad dialog i en värld. Du kan använda den för en visuell roman eller en storyboard. Berättelsen ligger i en array med `DialogNode`-strukturer som du redigerar i Inspector. Varje nod innehåller vem som talar, dialogtexten, nästa nod som standard och två svarsalternativ med varsitt index för vart berättelsen ska fortsätta. Skriptet visar texten tecken för tecken och visar sedan antingen en knapp för att fortsätta eller en panel med två val, beroende på om den aktuella noden har några svarsalternativ. Allt sker lokalt i scenen, utan fillagring eller nätverk.

## Förbered scenen

Du behöver en Canvas i världen med följande element.

| Element | Syfte |
| --- | --- |
| `speakerLabel` (TMP) | Visar vem som talar. |
| `textLabel` (TMP) | Visar dialogtexten stegvis. |
| `continuePanel` | Innehåller knappen `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Två knappar med etiketterna `choiceALabel` och `choiceBLabel`, kopplade till `OnChoiceAClicked` respektive `OnChoiceBClicked`. |

Lägg till en `VisualNovel`-komponent på världens rotobjekt och lägg in berättelsen i arrayen `nodes[]`. Varje post har `speaker` och `text`. Använd sedan antingen `nextDefault` för att fortsätta direkt till nästa nod eller `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` för att förgrena berättelsen.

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

Så här kan några exempel på noder se ut när du fyller i dem i Unitys Inspector.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Så fungerar koden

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

`OnAdvanceClicked` visar hela texten direkt om den fortfarande håller på att visas tecken för tecken. Om hela texten redan syns går metoden vidare till `nextDefault`. `OnChoiceAClicked` och `OnChoiceBClicked` hoppar till indexet för respektive val. Alla tre metoderna är `public` och har attributet `[ExternallyVisible]` eftersom knapparna anropar dem via UnityEvents.

Eftersom `DialogNode` innehåller strängar tar CCK:s kodgenerator fram serialiseringskod för den. Deklarera därför strukturen som `partial` så att den genererade koden kan ingå i samma typ.

Källkoden finns i `examples/world/VisualNovel.cs`.

## Tips och vanliga misstag

Lägg all dialog i en enda `DialogNode[]` i Inspector. Då behöver skriptet varken tolka dialogen vid körtid eller läsa en fil för varje nod. Om skriptet hämtade dialogen från `FileStorage` vid körtid skulle en statisk resurs kräva behörighet från användaren och ett värdanrop per läsning.

Skriptet använder tidsskillnader från `Time.time` i `Update` och sparar starttiden i `revealStartTime`. Beräkningen är billig, och små tidsavvikelser under en session spelar ingen roll för textens tempo. Unitys korutiner går inte att använda här eftersom `StartCoroutine` saknar en bindning. `Substring` allokerar en sträng per bildruta medan texten visas stegvis. Det räcker här, så undvik att allokera fler strängar.

Spara `currentIndex` med attributet `[WasmSerialized]` så att du kan välja startnod i Inspector när du testar. Kontrollera `nextDefault`, `choiceAGoto` och `choiceBGoto` mot `nodes.Length` innan du hoppar, eftersom ogiltiga index varken flyttar dialogen framåt eller ger något felmeddelande.

Om du förgrenar dialogen per användare ska du undvika `Player.GetUsername()`, eftersom användarnamn kan ändras. För att spara per användare kan du använda `Player.GetUserId()` (kräver behörigheten `AccessUserIdentity`) eller använda `FileStorage` direkt, där lagringen redan är knuten till användaren.

## Skriptvalideraren

Klistra in `VisualNovel.cs` i [Skriptvalideraren](../../validator.mdx) med kontexten **World**. Skriptet definierar inga spelhändelser eftersom hela dialogen körs lokalt.

## Bygg vidare

| Utökning | Så gör du |
| --- | --- |
| Ljud per replik | Lägg till ett `AudioClip`-fält i `DialogNode` och spela upp klippet i `ShowNode`. |
| Porträtt | Lägg till ett `Sprite`-fält och byt bilden i en separat `UnityEngine.UI.Image`. |
| Spara framsteg | Använd samma sparmetod som i [idle-spelet](idle.md) för att komma ihåg den senast visade noden mellan sessioner. |
| Förgrening med flaggor | Lägg till tillståndet `bool[] flags` och låt villkor styra `goto` i `TakeChoice`. |
| Formaterad text | TMP stöder formateringstaggar i löptext. Lägg in `<color>` / `<b>` i nodens text för att formatera enskilda ord. |

## Fullständig källkod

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

## Se även

[Fillagring](../../file-storage.md) beskriver hur du kan spara framsteg, och [Händelser](../../events.md) listar de händelser du kan använda när korutiner saknas.
