---
title: Visual novel / storyboard
description: Een klein systeem voor vertakkende visual novels in werelden. Tekst verschijnt teken voor teken en elke vertakking biedt twee keuzes.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Met dit voorbeeld maak je vertakkende dialogen voor een visual novel of storyboard in een wereld. Het verhaal staat in een array van `DialogNode`-structs die je in de Inspector bewerkt. Elk dialoogknooppunt heeft een spreker, tekst, een standaard volgend knooppunt en twee keuzeteksten met elk een bestemmingsindex. Het script toont de tekst teken voor teken. Daarna verschijnt een knop om verder te gaan of een paneel met twee opties, afhankelijk van de keuzes in het huidige knooppunt. Alles gebeurt lokaal in de scène, zonder opslag of netwerkcommunicatie.

## De scène instellen

Maak een Canvas in de wereld met de volgende onderdelen.

| Onderdeel | Functie |
| --- | --- |
| `speakerLabel` (TMP) | Toont wie er aan het woord is. |
| `textLabel` (TMP) | Toont de dialoogtekst geleidelijk. |
| `continuePanel` | Bevat de knop `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Bevat twee knoppen met de labels `choiceALabel` en `choiceBLabel`. Koppel ze respectievelijk aan `OnChoiceAClicked` en `OnChoiceBClicked`. |

Zet een `VisualNovel`-component op het hoofdobject van de wereld en zet het verhaal in de array `nodes[]`. Vul per knooppunt `speaker` en `text` in. Gebruik `nextDefault` om het verhaal zonder keuze voort te zetten of `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` om het te laten vertakken.

## Opbouw van een dialoogknooppunt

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

Hier zie je hoe je enkele knooppunten in de Inspector van Unity kunt invullen.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Belangrijke delen van de code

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

Als de tekst nog aan het verschijnen is, toont `OnAdvanceClicked` direct de volledige tekst. Anders gaat de methode naar `nextDefault`. `OnChoiceAClicked` en `OnChoiceBClicked` springen naar de bestemmingsindex van de gekozen optie. Alle drie de methoden zijn `public` en hebben het attribuut `[ExternallyVisible]`, omdat knoppen ze via UnityEvents aanroepen.

Omdat `DialogNode` tekenreeksen bevat, maakt de brongenerator van de CCK er serialisatiecode voor. Declareer de struct daarom als `partial`, zodat de generator die code aan hetzelfde type kan toevoegen.

Bronbestand `examples/world/VisualNovel.cs`.

## Tips en veelgemaakte fouten

Bewaar de hele dialoog als één `DialogNode[]` in de Inspector. Zo hoef je tijdens het uitvoeren geen tekst te ontleden of per knooppunt een bestand te lezen. Als je zo'n statische asset tijdens het uitvoeren via `FileStorage` zou laden, heb je toestemming van de gebruiker nodig en kost elke leesactie een hostaanroep.

Met `Time.time` berekent het script in `Update` hoeveel tijd er sinds de opgeslagen begintijd `revealStartTime` is verstreken. Dat kost weinig rekenwerk en een afwijking die tijdens een sessie oploopt, maakt voor het tempo van de tekst weinig uit. Unity-coroutines zijn hier niet beschikbaar, want er is geen binding voor `StartCoroutine`. Terwijl de tekst verschijnt, maakt `Substring` per frame één tekenreeks aan. Dat is prima, zolang je verder geen extra tekenreeksen aanmaakt.

Markeer `currentIndex` met `[WasmSerialized]` om tijdens het testen het startknooppunt in de Inspector te kunnen instellen. Controleer `nextDefault`, `choiceAGoto` en `choiceBGoto` aan de hand van `nodes.Length` voordat je springt. Bij een ongeldige index gebeurt er niets en krijg je geen melding.

Gebruik bij vertakkingen per gebruiker geen `Player.GetUsername()`. Een gebruikersnaam kan veranderen. Gebruik voor opslag per gebruiker `Player.GetUserId()` (vereist het recht `AccessUserIdentity`) of gewoon `FileStorage`, waar de opslag al per gebruiker gescheiden is.

## Scriptvalidator

Plak `VisualNovel.cs` in de [scriptvalidator](../../validator.mdx) en kies **World** als context. De dialoog blijft volledig lokaal, dus het script definieert geen spelgebeurtenissen.

## Uitbreidingen

| Uitbreiding | Aanpak |
| --- | --- |
| Audio per tekstregel | Voeg een veld van het type `AudioClip` toe aan `DialogNode` en speel de clip af in `ShowNode`. |
| Portretten | Voeg een veld van het type `Sprite` toe en toon de sprite in een aparte `UnityEngine.UI.Image`. |
| Voortgang opslaan | Gebruik de opslagaanpak van het [Idle-spel](idle.md) om tussen sessies te onthouden welk knooppunt je het laatst hebt gezien. |
| Vertakkingen op basis van vlaggen | Houd de vlaggen bij in `bool[] flags` en maak de `goto` in `TakeChoice` afhankelijk van die vlaggen. |
| Tekstopmaak | TMP ondersteunt richtext-tags. Gebruik `<color>` / `<b>` in de tekst van een knooppunt om losse woorden op te maken. |

## Volledige broncode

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

## Zie ook

[Bestandsopslag](../../file-storage.md) komt van pas als je voortgang wilt opslaan. In [Gebeurtenissen](../../events.md) vind je gebeurtenissen die je in plaats van coroutines kunt gebruiken.
