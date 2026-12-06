---
title: Visual novel / storyboard
description: Een compact systeem voor visual novels in werelden, waarin de tekst teken voor teken verschijnt en elke vertakking twee keuzes biedt.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Dit compacte systeem voor vertakkende dialogen is bedoeld voor een visual novel of storyboard in een wereld. Het verhaal bestaat uit een array van `DialogNode`-structs die in de Inspector te bewerken is. Elk dialoogknooppunt vermeldt wie er spreekt, wat diegene zegt en welk knooppunt standaard volgt. Verder bevat het twee keuzes met elk een tekst en de index van het knooppunt waar die keuze naartoe leidt. Het script toont de tekst teken voor teken en laat daarna een knop zien om verder te gaan of, als het huidige knooppunt keuzes bevat, een paneel met twee opties. De dialoog verloopt volledig lokaal in de scène, zonder opslag of netwerkcommunicatie.

## Scèneconfiguratie [#scene-setup]

Voeg aan de wereld een Canvas toe dat de onderstaande onderdelen bevat.

| Onderdeel | Functie |
| --- | --- |
| `speakerLabel` (TMP) | Naam van de spreker die aan het woord is. |
| `textLabel` (TMP) | Dialoogtekst die geleidelijk verschijnt. |
| `continuePanel` | Paneel met de knop `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Paneel met twee knoppen. Koppel de knoppen met de labels `choiceALabel` en `choiceBLabel` in die volgorde aan `OnChoiceAClicked` en `OnChoiceBClicked`. |

Voeg de component `VisualNovel` toe aan het hoofdobject van de wereld en zet het verhaal in de array `nodes[]` van die component. Vul voor elk knooppunt `speaker` en `text` in. Geef het volgende knooppunt op met `nextDefault` als het verhaal zonder keuze verdergaat, of vul `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` in voor een vertakking.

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

De voorbeelden hieronder tonen de veldwaarden voor enkele dialoogknooppunten in de Inspector van Unity.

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

Zolang de tekst nog niet volledig zichtbaar is, toont `OnAdvanceClicked` meteen de volledige tekst. Was die bij het klikken al volledig in beeld, dan gaat de methode verder naar `nextDefault`. `OnChoiceAClicked` en `OnChoiceBClicked` gaan naar het knooppunt op de index die bij de gekozen optie hoort. De drie methoden zijn gedeclareerd als `public` en dragen het attribuut `[ExternallyVisible]`, omdat de knoppen ze via UnityEvents aanroepen.

De brongenerator van de CCK genereert serialisatiecode voor `DialogNode` omdat de struct tekenreeksen bevat. Declareer de struct als `partial`, zodat de gegenereerde code deel kan uitmaken van hetzelfde type.

Het bronbestand is `examples/world/VisualNovel.cs`.

## Tips en veelgemaakte fouten [#tips-and-common-mistakes]

Bewaar de volledige dialoog in de Inspector als één `DialogNode[]`, zodat het script tijdens het uitvoeren geen tekst hoeft te ontleden of per knooppunt een bestand hoeft te lezen. Het laden van zo'n statische asset via `FileStorage` zou tijdens het uitvoeren toestemming van de gebruiker vereisen en per leesbewerking een hostaanroep kosten.

Het script bepaalt met `Time.time` in `Update` hoeveel tijd er sinds de opgeslagen begintijd `revealStartTime` verstreken is. Die berekening vraagt weinig rekenwerk en tijdsafwijkingen die in de loop van een sessie ontstaan, zijn voor het tempo van de tekstweergave niet van belang. Coroutines van Unity zijn hier niet beschikbaar, omdat er geen binding is voor `StartCoroutine`. Terwijl de tekst geleidelijk verschijnt, maakt `Substring` per frame één tekenreeks aan. Dat is aanvaardbaar zolang het script in die fase geen extra tekenreeksen aanmaakt.

Geef `currentIndex` het attribuut `[WasmSerialized]`, zodat het startknooppunt tijdens het testen in de Inspector instelbaar is. Controleer `nextDefault`, `choiceAGoto` en `choiceBGoto` aan de hand van `nodes.Length` voordat het script naar een ander knooppunt gaat, want bij een ongeldige index blijft de overgang zonder melding uit.

Gebruik voor vertakkingen per gebruiker nooit `Player.GetUsername()`, omdat een gebruikersnaam kan veranderen. Gebruik voor opslag per gebruiker `Player.GetUserId()`, waarvoor het recht `AccessUserIdentity` nodig is, of kies `FileStorage`, dat de opslag al per gebruiker scheidt.

## Scriptvalidator [#validator]

Plak `VisualNovel.cs` voor validatie in de [scriptvalidator](../../validator.mdx) en stel de context in op **World**. Omdat de dialoog volledig lokaal verloopt, definieert het script geen spelgebeurtenissen.

## Uitbreidingen [#extending-it]

| Uitbreiding | Aanpak |
| --- | --- |
| Audio per dialoogregel | Voeg een veld van het type `AudioClip` toe aan `DialogNode` en laat `ShowNode` de clip afspelen. |
| Portretten | Voeg een veld toe van het type `Sprite` en laat een aparte `UnityEngine.UI.Image` de bijbehorende sprite tonen. |
| Voortgangsopslag | Neem het opslagpatroon uit het [Idle-spel](idle.md) over, zodat het laatst getoonde knooppunt tussen sessies bewaard blijft. |
| Vertakkingen op basis van vlaggen | Leg de toestand van de vlaggen vast in `bool[] flags` en laat de `goto`-logica in `TakeChoice` afhangen van die waarden. |
| Tekstopmaak | Gebruik de door TMP ondersteunde richtext-tags `<color>` / `<b>` in de tekst van een knooppunt om afzonderlijke woorden op te maken. |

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

De pagina [Bestandsopslag](../../file-storage.md) beschrijft de opslagmogelijkheden voor een uitbreiding die de voortgang bewaart. [Gebeurtenissen](../../events.md) geeft een overzicht van de gebeurtenissen die als alternatief voor coroutines kunnen dienen.
