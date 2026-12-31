---
title: Visual novel / storyboard
description: Een compact systeem voor vertakkende visual novels in werelden, waarin tekst teken voor teken verschijnt en elke vertakking twee keuzes biedt.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Dit voorbeeld biedt een compact systeem voor vertakkende dialogen, bijvoorbeeld voor een visual novel of storyboard in een wereld. Het verhaal bestaat uit een array van `DialogNode`-structs die in de Inspector te bewerken is. Elk dialoogknooppunt bevat de spreker, de tekst, het knooppunt dat standaard volgt en twee tekenreeksen met keuzeteksten en de bijbehorende indices van de doelknooppunten. Het script laat de tekst teken voor teken verschijnen. Daarna toont het een knop om verder te gaan of een paneel met twee opties als er keuzes voor het huidige knooppunt zijn ingesteld. Alles verloopt lokaal in de scène, zonder opslag of netwerkcommunicatie, zodat iedere speler het verhaal in eigen tempo leest. Het script is bedoeld voor een wereld en gebruikt geen functies die uitsluitend in werelden beschikbaar zijn. Het werkt daarom ook in een prop.

## Scèneconfiguratie [#scene-setup]

Voeg aan de wereld een Canvas toe met de volgende onderdelen.

| Onderdeel | Functie |
| --- | --- |
| `speakerLabel` (TMP) | De naam van de spreker. |
| `textLabel` (TMP) | Dialoogtekst die geleidelijk verschijnt. |
| `continuePanel` | Een knop met `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Twee knoppen met de labels `choiceALabel`, `choiceBLabel`, gekoppeld aan respectievelijk `OnChoiceAClicked` en `OnChoiceBClicked`. |

Stel de aanroepen bij On Click () van de knoppen in. Voeg vervolgens de component `VisualNovel` toe aan een GameObject in de wereld, sleep de labels en panelen naar de bijbehorende velden en stel het verhaal samen in de array `Nodes`. Vul per element `speaker` en `text` in, met daarnaast `nextDefault` voor een rechtlijnig verhaalverloop of `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` voor een vertakking.

## Opbouw van een dialoogknooppunt [#shape]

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

De volgende voorbeelden tonen hoe enkele dialoogknooppunten in de Inspector van Unity kunnen worden ingevuld.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Tekstweergave en overgangen [#code-highlights]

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

`OnAdvanceClicked` toont onmiddellijk de volledige tekst als die nog bezig is te verschijnen. Is de tekst al volledig zichtbaar, dan gaat de dialoog verder naar `nextDefault`. `OnChoiceAClicked` en `OnChoiceBClicked` gaan naar het knooppunt op de bijbehorende index. Alle drie de methoden zijn `public` en hebben het attribuut `[ExternallyVisible]`, omdat de knoppen ze via UnityEvents aanroepen.

De CCK genereert code om de waarden van `DialogNode` uit de Inspector op te slaan. Declareer de struct daarom net als het script als `partial`. Zonder `partial` compileert het script wel, maar genereert de CCK geen code om de struct op te slaan. Zodra `Nodes` een element bevat, stopt de CCK-build met een `InvalidCastException` bij het opslaan van de waarden uit de Inspector.

Het bestand is ook beschikbaar als download via [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Bewaar de volledige dialoog in de Inspector als één `DialogNode[]`. Zo hoeft het script tijdens het uitvoeren geen tekst te ontleden of per knooppunt bestanden te lezen. Om deze statische asset tijdens het uitvoeren via `FileStorage` te laden, zou toestemming van de speler nodig zijn en zou het script voor elk knooppunt een bestand moeten lezen.

De tekstweergave werkt met het tijdsverschil op basis van `Time.time` in `Update` en de opgeslagen begintijd `revealStartTime`. Dat kost weinig rekenkracht en eventuele tijdsafwijkingen in de loop van een sessie maken voor het tempo van de tekstweergave niet uit. Coroutines van Unity zijn hier niet bruikbaar omdat `StartCoroutine` niet beschikbaar is voor scripts. Tijdens de geleidelijke tekstweergave reserveert `Substring` eenmaal per frame geheugen. Dat is aanvaardbaar, maar vermijd in deze fase de aanmaak van extra tekenreeksen.

Declareer `currentIndex` met `[SerializeField]` om tijdens het testen het startknooppunt in de Inspector te kiezen. Het voorbeeld gebruikt `[WasmSerialized]`, dat Unity niet toont, waardoor het verhaal altijd bij knooppunt 0 begint. Controleer `nextDefault`, `choiceAGoto` en `choiceBGoto` aan de hand van `nodes.Length` voordat de dialoog naar een ander knooppunt overgaat. Bij een ongeldige index gebeurt er namelijk niets en verschijnt er geen melding.

Gebruik voor vertakkingen per gebruiker geen `Player.GetUsername()`, omdat de gebruikersnaam kan veranderen. Gebruik voor opslag per gebruiker `Player.GetUserId()` (met het recht `AccessUserIdentity`) of eenvoudigweg `FileStorage`, dat de opslag al per gebruiker scheidt.

## Testprocedure [#test-it]

Gebruik Build & Test in de builder van de CCK. De tekst van het eerste knooppunt verschijnt teken voor teken. Druk eenmaal op de vervolgknop om direct de volledige tekst te zien en nogmaals om naar het volgende knooppunt te gaan. Bij een knooppunt met keuzes verschijnen beide keuzeknoppen, die elk naar hun eigen doelknooppunt leiden. Controleer bij een knop die niets doet of de bijbehorende doelindex binnen de grenzen van de array valt.

## Scriptvalidator [#validator]

Plak `VisualNovel.cs` in de [scriptvalidator](../../validator.mdx) met de context **World**. Het script definieert geen spelgebeurtenissen, omdat de dialoog volledig lokaal verloopt.

## Uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Audio per dialoogregel | Voeg een veld van het type `AudioClip` toe aan `DialogNode` en speel de clip af in `ShowNode`. |
| Portretten | Voeg een veld van het type `Sprite` toe en laat een aparte `UnityEngine.UI.Image` de bijbehorende sprite tonen. |
| Voortgangsopslag | Combineer dit voorbeeld met de opslagmethode uit het [Idle-spel](idle.md) om het laatst getoonde knooppunt tussen sessies te onthouden. |
| Vertakkingen op basis van vlaggen | Voeg `bool[] flags` toe om de toestand van de vlaggen bij te houden en maak de `goto`-logica in `TakeChoice` afhankelijk van die waarden. |
| Tekstopmaak | TMP ondersteunt richtext-tags. Gebruik `<color>` / `<b>` in de tekst van het knooppunt om afzonderlijke woorden op te maken. |

## Volledige broncode [#full-source]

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

## Verwante onderwerpen [#related]

[Bestandsopslag](../../file-storage.md) komt van pas bij het toevoegen van voortgangsopslag. [Gebeurtenissen](../../events.md) beschrijft de gebeurtenissen die als alternatief voor coroutines kunnen dienen.
