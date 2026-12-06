---
title: Visuell roman eller storyboard
description: En liten dialogmotor för visuella romaner i världar. Texten visas tecken för tecken, och vid varje förgrening får spelaren två svarsalternativ.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Den här lilla dialogmotorn hanterar förgrenad dialog i en värld och kan användas för en visuell roman eller en storyboard. Berättelsen redigeras i Inspector som en array med strukturer av typen `DialogNode`. Varje nod anger vem som talar, vad som sägs och vilken nod som följer som standard. Den innehåller också texten för två svarsalternativ, med varsitt index till den nod där berättelsen fortsätter. Skriptet visar texten tecken för tecken. När hela texten är synlig visas en panel med två val om noden har svarsalternativ och annars en knapp för att fortsätta. Hela dialogen körs lokalt i scenen utan fillagring eller nätverkstrafik.

## Scenkonfiguration [#scene-setup]

Följande element behövs på en Canvas i världen.

| Element | Funktion |
| --- | --- |
| `speakerLabel` (TMP) | Anger vem som talar. |
| `textLabel` (TMP) | Visar repliken tecken för tecken. |
| `continuePanel` | Panel med knappen `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Panel med två knappar. Knapparna har etiketterna `choiceALabel` och `choiceBLabel` och är kopplade till `OnChoiceAClicked` respektive `OnChoiceBClicked`. |

Lägg komponenten `VisualNovel` på världens rotobjekt och ordna berättelsens noder i arrayen `nodes[]`. Ange `speaker` och `text` för varje nod. Där berättelsen fortsätter direkt till nästa nod anges den med `nextDefault`. Där den förgrenas anges svarsalternativen och deras mål med `choiceA`, `choiceAGoto`, `choiceB` och `choiceBGoto`.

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

Exemplet visar vilka värden som kan anges för några dialognoder i Unitys Inspector.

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

Om den stegvisa visningen fortfarande pågår visar `OnAdvanceClicked` hela texten direkt. Om texten redan är komplett går metoden vidare till den nod som anges av `nextDefault`. `OnChoiceAClicked` och `OnChoiceBClicked` går till den nod som respektive svarsalternativ pekar på. Eftersom knapparna anropar metoderna via Unity-händelser är alla tre `public` och har attributet `[ExternallyVisible]`.

CCK:s kodgenerator skapar serialiseringskod för `DialogNode` eftersom strukturen innehåller strängar. Strukturen deklareras därför som `partial`, så att den genererade koden kan ingå i samma typ.

Exemplets källfil är `examples/world/VisualNovel.cs`.

## Råd och vanliga misstag [#tips-and-common-mistakes]

All dialog bör samlas i en array av typen `DialogNode[]` i Inspector, så att skriptet varken behöver tolka dialogen vid körning eller läsa från en fil för varje nod. Om den statiska dialogen hämtades från `FileStorage` vid körning skulle det krävas behörighet från användaren och ett värdanrop per läsning.

Med `Time.time` som tidskälla räknar `Update` ut hur lång tid som har gått sedan den sparade starttiden `revealStartTime`. Det kräver lite beräkningstid, och tidsavvikelser under en session påverkar inte textens visningstakt. Unitys korutiner kan inte användas här eftersom `StartCoroutine` saknar en bindning. Medan texten visas stegvis allokerar `Substring` en sträng per bildruta, vilket fungerar för det här exemplet. Ytterligare strängallokeringar bör undvikas.

Om `currentIndex` sparas med attributet `[WasmSerialized]` kan startnoden väljas i Inspector vid testning. Innan skriptet går till en annan nod behöver det kontrollera `nextDefault`, `choiceAGoto` och `choiceBGoto` mot `nodes.Length`, eftersom ogiltiga index ignoreras utan felmeddelande.

Om dialogen förgrenas utifrån vem som spelar ska `Player.GetUsername()` inte användas för identifiering, eftersom användarnamn kan ändras. För spardata per användare kan skriptet använda `Player.GetUserId()`, som kräver behörigheten `AccessUserIdentity`, eller spara direkt med `FileStorage`, där lagringen redan är knuten till användaren.

## Skriptvalideraren [#validator]

Klistra inxten **World** i [Skriptvalideraren](../../validator.mdx) och klistra in `VisualNovel.cs`. Eftersom hela dialogen körs lokalt definierar skriptet inga spelhändelser.

## Möjliga utökningar [#extending-it]

| Utökning | Tillvägagångssätt |
| --- | --- |
| Ljud per replik | Ange ett ljudklipp i ett fält av typen `AudioClip` i `DialogNode` och spela upp det i `ShowNode`. |
| Porträtt | Lägg till ett fält av typen `Sprite` och visa det aktuella porträttet i en separat `UnityEngine.UI.Image`. |
| Sparade framsteg | Använd samma sparmetod som i [idle-spelet](idle.md) så att den senast visade noden kan sparas mellan sessioner. |
| Förgrening med flaggor | Lägg till `bool[] flags` i tillståndet och låt villkor avgöra vilket `goto` som används i `TakeChoice`. |
| Formaterad text | TMP stöder taggar direkt i texten, så enskilda ord kan formateras med `<color>` och `<b>` i nodens text. |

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

[Fillagring](../../file-storage.md) beskriver hur framsteg kan sparas, och [Händelser](../../events.md) listar de händelser som kan användas i stället för korutiner.
