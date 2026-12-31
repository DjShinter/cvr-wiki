---
title: Visual Novel und Storyboard
description: "Kleine Engine für verzweigte Visual Novels in Welten mit zeichenweiser Texteinblendung und jeweils zwei Auswahlmöglichkeiten an Verzweigungen."
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Dieses Beispiel implementiert ein kompaktes System für verzweigte Dialoge in einer Visual Novel oder einem Storyboard in einer Welt. Die Geschichte wird im Inspector als Array von Structs des Typs `DialogNode` bearbeitet. Jeder Dialogknoten enthält eine sprechende Figur, den Dialogtext, einen regulären Folgeknoten und die Texte für zwei Auswahlmöglichkeiten mit den jeweiligen Zielindizes. Das Skript blendet zuerst den Text Zeichen für Zeichen ein. Je nachdem, ob der aktuelle Dialogknoten Auswahlmöglichkeiten definiert, erscheint anschließend entweder eine Schaltfläche zum Fortfahren oder ein Bereich mit zwei Schaltflächen zur Auswahl. Der gesamte Ablauf findet lokal in der Szene statt, ohne Datenspeicherung oder Netzwerkkommunikation, sodass jeder Spieler die Geschichte im eigenen Tempo lesen kann. Das Beispiel wurde für Welten entwickelt und läuft auch in Props, da es keine ausschließlich in Welten verfügbaren Funktionen nutzt.

## Aufbau der Szene [#scene-setup]

Für die Dialogoberfläche wird in der Welt ein Canvas mit folgenden Elementen benötigt.

| Element | Zweck |
| --- | --- |
| `speakerLabel` (TMP) | Name der sprechenden Figur. |
| `textLabel` (TMP) | Dialogtext, der nach und nach eingeblendet wird. |
| `continuePanel` | Schaltfläche `Advance` zum Fortfahren (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Zwei Schaltflächen mit den Beschriftungen `choiceALabel` und `choiceBLabel`, die mit `OnChoiceAClicked` und `OnChoiceBClicked` verknüpft sind. |

Die Schaltflächen werden über ihre jeweiligen Listen On Click () verknüpft. Anschließend wird die Komponente `VisualNovel` einem GameObject in der Welt hinzugefügt. Die Textanzeigen und Bereiche werden per Drag-and-drop zugewiesen, und der Dialogverlauf wird im Array `Nodes` festgelegt. Jeder Eintrag enthält `speaker` und `text` sowie entweder `nextDefault` zur linearen Fortsetzung oder `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` für eine Verzweigung.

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

Die folgenden Beispiele zeigen die Einträge für einige Dialogknoten im Unity-Inspector.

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

`OnAdvanceClicked` zeigt den vollständigen Text sofort an, falls die Texteinblendung noch läuft. Andernfalls erfolgt der Wechsel zu dem in `nextDefault` angegebenen Dialogknoten. `OnChoiceAClicked` und `OnChoiceBClicked` wechseln zum jeweiligen Zielindex. Alle drei Methoden sind `public` und mit `[ExternallyVisible]` gekennzeichnet, da die Schaltflächen sie über UnityEvents aufrufen.

Das CCK erzeugt den Code zum Speichern der Inspector-Werte von `DialogNode`. Daher muss der Typ ebenso wie das Behaviour als `partial` deklariert sein. Ohne `partial` lässt sich das Skript zwar kompilieren, für das Struct wird jedoch kein Serialisierungscode erzeugt. Sobald `Nodes` einen Eintrag enthält, bricht der CCK-Build beim Speichern der Inspector-Werte mit einer `InvalidCastException` ab.

Der Quellcode steht auch unter [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs) zum Download bereit.

## Hinweise und häufige Fehler [#tips-and-common-mistakes]

Der gesamte Dialog sollte im Inspector in einem einzigen `DialogNode[]` hinterlegt werden, sodass zur Laufzeit weder Daten geparst noch Dateien für einzelne Knoten gelesen werden müssen. Das Laden aus `FileStorage` zur Laufzeit würde für diese statischen Daten die Berechtigung des Spielers und einen Dateilesezugriff pro Dialogknoten erfordern.

Für die Texteinblendung berechnet das Skript anhand von `Time.time` in `Update` die seit dem gespeicherten Startzeitpunkt `revealStartTime` verstrichene Zeit. Die Berechnung erfordert wenig Rechenaufwand, und zeitliche Abweichungen im Verlauf einer Sitzung sind für das Einblendtempo unerheblich. Unity-Coroutinen lassen sich hier nicht verwenden, da `StartCoroutine` für Skripte nicht verfügbar ist. Während der Einblendung legt `Substring` pro Frame eine neue Zeichenkette an. Das ist für diesen Zweck vertretbar, die Allokation weiterer Zeichenketten sollte jedoch vermieden werden.

Für die Auswahl eines Startknotens im Inspector während des Tests lässt sich `currentIndex` mit `[SerializeField]` deklarieren. Im Beispiel ist das Feld mit `[WasmSerialized]` gekennzeichnet und wird von Unity nicht angezeigt, sodass die Geschichte stets bei Knoten 0 beginnt. Vor einem Wechsel müssen `nextDefault`, `choiceAGoto` und `choiceBGoto` anhand von `nodes.Length` geprüft werden, da ungültige Indizes ohne Fehlermeldung wirkungslos bleiben.

Bei benutzerabhängigen Verzweigungen darf `Player.GetUsername()` nicht zur Identifikation verwendet werden, da sich der Benutzername ändern kann. Für einen benutzerspezifischen Spielstand eignet sich `Player.GetUserId()` (erfordert die Berechtigung `AccessUserIdentity`) oder direkt `FileStorage`, das die Daten bereits pro Benutzer speichert.

## Funktionstest [#test-it]

Im CCK-Builder wird Build & Test ausgeführt. Der Text des ersten Dialogknotens erscheint Zeichen für Zeichen. Beim ersten Betätigen der Schaltfläche zum Fortfahren wird die verbleibende Texteinblendung übersprungen, beim erneuten Betätigen der nächste Dialogknoten aufgerufen. Bei einem Knoten mit Auswahlmöglichkeiten erscheinen beide Schaltflächen, die jeweils zum zugehörigen Dialogknoten führen. Bleibt ein Klick ohne Wirkung, ist zu prüfen, ob der Zielindex innerhalb der Array-Grenzen liegt.

## Validator [#validator]

Zur Prüfung wird `VisualNovel.cs` in den [Validator](../../validator.mdx) eingefügt und der Kontext **World** ausgewählt. Da der Dialog vollständig lokal abläuft, definiert das Skript keine Spielereignisse.

## Erweiterungen [#extending-it]

| Erweiterung | Umsetzung |
| --- | --- |
| Audiowiedergabe pro Dialogzeile | Ein Feld vom Typ `AudioClip` wird in `DialogNode` ergänzt und der Clip in `ShowNode` abgespielt. |
| Porträts | Ein zusätzliches Feld vom Typ `Sprite` enthält das Bild, das in einer eigens dafür vorgesehenen Komponente `UnityEngine.UI.Image` ausgetauscht wird. |
| Fortschritt speichern | Mit dem Speicherverfahren aus dem [Idle-Spiel](idle.md) lässt sich der zuletzt angezeigte Dialogknoten sitzungsübergreifend speichern. |
| Verzweigungen anhand von Flags | Der Zustand wird um `bool[] flags` ergänzt. Die Sprunglogik mit `goto` in `TakeChoice` wird von diesen Flags abhängig gemacht. |
| Rich Text | TMP unterstützt Tags im Text, sodass sich mit `<color>` / `<b>` einzelne Wörter im Dialogtext formatieren lassen. |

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

Die Seite [Dateispeicher](../../file-storage.md) hilft bei der Umsetzung der Fortschrittsspeicherung. Die Übersicht [Ereignisse](../../events.md) führt die Ereignisse auf, die sich anstelle von Coroutinen verwenden lassen.
