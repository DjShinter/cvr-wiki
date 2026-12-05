---
title: Visual Novel und Storyboard
description: Ein kleines System für verzweigte Dialoge in Welten. Der Text erscheint Zeichen für Zeichen, mit zwei Wahlmöglichkeiten pro Verzweigung.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Mit diesem Beispiel baust du verzweigte Dialoge für eine Visual Novel oder ein Storyboard in deiner Welt. Die Geschichte liegt in einem Array aus `DialogNode`-Structs, das du im Inspector bearbeitest. Jeder Dialogknoten enthält die sprechende Figur, den Text, den nächsten Knoten im normalen Ablauf sowie zwei Auswahltexte mit je einem Zielindex. Das Skript blendet den Text Zeichen für Zeichen ein. Je nachdem, ob der aktuelle Knoten eine Auswahl enthält, zeigt es danach einen Button zum Fortfahren oder ein Panel mit zwei Auswahlmöglichkeiten. Der Dialog läuft vollständig lokal in der Szene, ohne Dateispeicher oder Netzwerk.

## Szene einrichten

Du brauchst einen Canvas in der Welt mit den folgenden Elementen.

| Element | Zweck |
| --- | --- |
| `speakerLabel` (TMP) | Zeigt, wer spricht. |
| `textLabel` (TMP) | Zeigt den Dialogtext nach und nach an. |
| `continuePanel` | Enthält einen Button zum Fortfahren über `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Enthält zwei Buttons mit den Anzeigen `choiceALabel` und `choiceBLabel`. Verbinde sie mit `OnChoiceAClicked` und `OnChoiceBClicked`. |

Füge dem Wurzelobjekt der Welt die Komponente `VisualNovel` hinzu und lege die Geschichte im Array `nodes[]` an. Jeder Eintrag enthält `speaker` und `text`. Mit `nextDefault` geht es direkt zum nächsten Dialogknoten, mit `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` verzweigt der Dialog.

## Aufbau der Dialogknoten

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

So kannst du einige Beispielknoten im Unity-Inspector eintragen.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Code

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

Wenn der Text noch eingeblendet wird, zeigt `OnAdvanceClicked` ihn sofort vollständig an. Ist er schon vollständig sichtbar, geht es mit `nextDefault` weiter. `OnChoiceAClicked` und `OnChoiceBClicked` springen zum jeweiligen Zielindex. Alle drei Methoden sind als `public` und `[ExternallyVisible]` deklariert, weil die Buttons sie über UnityEvents aufrufen.

Da `DialogNode` Zeichenketten enthält, erzeugt der Quellcodegenerator des CCK den Code für die Serialisierung. Deklariere den Typ als `partial`, damit der generierte Code ihn ergänzen kann.

Quelldatei `examples/world/VisualNovel.cs`.

## Tipps und häufige Fehler

Hinterlege alle Dialoge als ein einziges `DialogNode[]` im Inspector. So musst du zur Laufzeit weder Text parsen noch für jeden Knoten eine Datei lesen. Würdest du das statische Asset zur Laufzeit aus `FileStorage` laden, bräuchtest du dafür eine Benutzerberechtigung und pro Lesezugriff einen Hostaufruf.

Beim Einblenden berechnet das Skript mit `Time.time` in `Update`, wie viel Zeit seit dem gespeicherten `revealStartTime` vergangen ist. Das braucht wenig Rechenzeit, und Abweichungen über die Sitzung hinweg spielen für das Einblendtempo keine Rolle. Unity-Coroutinen stehen hier nicht zur Verfügung, weil `StartCoroutine` nicht über die Bindungen verfügbar ist. Beim Einblenden erzeugt `Substring` eine neue Zeichenkette pro Frame. Das ist hier vertretbar. Vermeide weitere Speicherzuweisungen für Zeichenketten.

Wenn du `currentIndex` mit `[WasmSerialized]` markierst, kannst du zum Testen den Startknoten im Inspector festlegen. Prüfe `nextDefault`, `choiceAGoto` und `choiceBGoto` vor dem Sprung gegen `nodes.Length`. Bei ungültigen Indizes passiert nichts, und du bekommst keine Fehlermeldung.

Wenn der Dialog je nach Benutzer verzweigt, eignet sich `Player.GetUsername()` nicht als dauerhafte Kennung, weil sich Benutzernamen ändern können. Verwende für einen Spielstand pro Benutzer `Player.GetUserId()` (dafür brauchst du die Berechtigung `AccessUserIdentity`) oder direkt `FileStorage`, das die Daten bereits pro Benutzer speichert.

## Validator

Füge `VisualNovel.cs` in den [Validator](../../validator.mdx) ein und wähle den Kontext **World**. Da der Dialog vollständig lokal läuft, definiert das Skript keine Spielereignisse.

## Erweiterungen

| Erweiterung | Umsetzung |
| --- | --- |
| Audio pro Dialogzeile | Füge ein `AudioClip`-Feld zu `DialogNode` hinzu und spiele den Clip in `ShowNode` ab. |
| Porträts | Füge ein Feld vom Typ `Sprite` hinzu und setze damit das Bild in einer eigenen `UnityEngine.UI.Image`-Komponente. |
| Fortschritt speichern | Übernimm das Speicherverfahren aus dem [Idle-Spiel](idle.md), damit der zuletzt angezeigte Knoten über mehrere Sitzungen hinweg erhalten bleibt. |
| Verzweigung nach Flags | Halte die Flags in `bool[] flags` fest und mache die Sprünge mit `goto` in `TakeChoice` von ihnen abhängig. |
| Rich Text | TMP unterstützt Tags im Text. Mit `<color>` / `<b>` kannst du einzelne Wörter im Dialogtext formatieren. |

## Vollständiger Quellcode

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

## Siehe auch

Unter [Dateispeicher](../../file-storage.md) erfährst du, wie du den Fortschritt speichern kannst. Unter [Ereignisse](../../events.md) findest du die Ereignisse, die du anstelle von Coroutinen verwenden kannst.
