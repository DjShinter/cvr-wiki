---
title: Visual Novel und Storyboard
description: Kompaktes Dialogsystem für Welten, das Text Zeichen für Zeichen einblendet und an jeder Verzweigung zwei Auswahlmöglichkeiten bietet.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Das Beispiel zeigt ein kompaktes System für verzweigte Dialoge, wie sie in einer Visual Novel oder einem Storyboard in einer Welt vorkommen. Die Geschichte lässt sich im Inspector als Array aus `DialogNode`-Structs bearbeiten. In jedem Dialogknoten sind die sprechende Figur, der Dialogtext und der reguläre Folgeknoten hinterlegt, ebenso die Beschriftungen für zwei Auswahlmöglichkeiten mit je einem Zielindex. Sobald der Text vollständig eingeblendet ist, richtet sich die weitere Anzeige nach den Angaben im aktuellen Knoten. Sind Auswahlmöglichkeiten definiert, erscheint ein Bereich mit beiden Optionen, andernfalls eine Schaltfläche zum Fortfahren. Der Dialog läuft vollständig lokal in der Szene, ohne Dateispeicher oder Netzwerk.

## Szeneneinrichtung [#scene-setup]

Die folgende Tabelle zeigt, welche Elemente das Canvas für die Dialogoberfläche in der Welt enthält.

| Element | Zweck |
| --- | --- |
| `speakerLabel` (TMP) | Anzeige der gerade sprechenden Figur. |
| `textLabel` (TMP) | Anzeige des Dialogtexts, der nach und nach eingeblendet wird. |
| `continuePanel` | Bereich mit der Schaltfläche `Advance` zum Fortfahren (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Bereich mit zwei Schaltflächen, deren Beschriftungen in `choiceALabel` und `choiceBLabel` stehen. Die Schaltflächen werden mit `OnChoiceAClicked` und `OnChoiceBClicked` verknüpft. |

Die Komponente `VisualNovel` wird am Wurzelobjekt der Welt hinzugefügt und die Geschichte im Array `nodes[]` der Komponente hinterlegt. Jeder Eintrag enthält `speaker` und `text` sowie entweder `nextDefault` für einen linearen Verlauf oder `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` für eine Verzweigung.

## Aufbau der Dialogknoten [#shape]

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

Die folgenden Dialogknoten zeigen, wie die Felder im Unity-Inspector ausgefüllt werden.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Texteinblendung und Navigation [#code-highlights]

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

Während die Texteinblendung noch läuft, zeigt `OnAdvanceClicked` den vollständigen Text sofort an. Ist der Text bereits vollständig sichtbar, wechselt die Methode zum in `nextDefault` angegebenen Dialogknoten. `OnChoiceAClicked` und `OnChoiceBClicked` wechseln jeweils zum Dialogknoten mit dem zugehörigen Zielindex. Da die Schaltflächen alle drei Methoden über UnityEvents aufrufen, sind diese `public` und tragen das Attribut `[ExternallyVisible]`.

Da `DialogNode` Zeichenketten enthält, erzeugt der Quellcodegenerator des CCK den Serialisierungscode. Der Typ muss als `partial` deklariert sein, damit der generierte Code ihn ergänzen kann.

Die Quelldatei liegt unter `examples/world/VisualNovel.cs`.

## Hinweise zur Umsetzung und häufige Fehler [#tips-and-common-mistakes]

Der gesamte Dialog wird als ein einziges `DialogNode[]` im Inspector hinterlegt. Dadurch entfällt zur Laufzeit sowohl das Parsen der Dialogdaten als auch das Lesen einer Datei für jeden Knoten. Würde das statische Asset zur Laufzeit aus `FileStorage` geladen, wären dafür eine Benutzerberechtigung und für jeden Lesezugriff ein Hostaufruf nötig.

Für die Texteinblendung ermittelt das Skript anhand von `Time.time` in `Update` die seit dem gespeicherten Startzeitpunkt `revealStartTime` vergangene Zeit. Die Berechnung ist wenig aufwendig, und zeitliche Abweichungen im Verlauf einer Sitzung sind für das Einblendtempo unerheblich. Unity-Coroutinen lassen sich hier nicht einsetzen, weil `StartCoroutine` über die WASM-Bindungen nicht verfügbar ist. Während der Einblendung legt `Substring` pro Frame eine neue Zeichenkette an. Das ist hier vertretbar, sofern keine weiteren Zeichenketten angelegt werden.

Wird `currentIndex` mit `[WasmSerialized]` markiert, lässt sich der Startknoten zum Testen im Inspector festlegen. Vor einem Wechsel muss geprüft werden, ob `nextDefault`, `choiceAGoto` und `choiceBGoto` innerhalb der durch `nodes.Length` bestimmten Array-Grenzen liegen. Bei einem ungültigen Index bleibt der Dialog ohne Fehlermeldung am aktuellen Knoten.

Für benutzerabhängige Verzweigungen eignet sich `Player.GetUsername()` nicht als Kennung, da sich Benutzernamen ändern können. Ein Spielstand lässt sich über `Player.GetUserId()` einem Benutzer zuordnen, wofür die Berechtigung `AccessUserIdentity` erforderlich ist. Alternativ lässt sich der Spielstand direkt in `FileStorage` ablegen, das die Daten bereits pro Benutzer speichert.

## Validator [#validator]

Zur Prüfung wird `VisualNovel.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. Da der Dialog vollständig lokal abläuft, definiert das Skript keine Spielereignisse.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Audiowiedergabe pro Dialogzeile | Ein Feld vom Typ `AudioClip` in `DialogNode` legt fest, welchen Clip `ShowNode` abspielt. |
| Porträts | Ein zusätzliches Feld vom Typ `Sprite` liefert das Bild, das in einer eigenen `UnityEngine.UI.Image`-Komponente ausgetauscht wird. |
| Sitzungsübergreifender Dialogfortschritt | Mit dem Speicherverfahren aus dem [Idle-Spiel](idle.md) lässt sich festhalten, welcher Dialogknoten zuletzt angezeigt wurde, damit die Information auch in späteren Sitzungen erhalten bleibt. |
| Verzweigungen anhand von Flags | Der Zustand wird in `bool[] flags` festgehalten. Anhand dieser Flags wird entschieden, ob ein Sprung mit `goto` in `TakeChoice` erfolgt. |
| Rich Text | Da TMP Tags im Text unterstützt, lassen sich einzelne Wörter im Dialogtext mit `<color>` / `<b>` formatieren. |

## Vollständiger Quellcode [#full-source]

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

## Verwandte Themen [#related]

Die Seite [Dateispeicher](../../file-storage.md) beschreibt die Funktionen, mit denen sich der Dialogfortschritt speichern lässt. Die Übersicht [Ereignisse](../../events.md) führt die Ereignisse auf, die sich anstelle von Coroutinen einsetzen lassen.
