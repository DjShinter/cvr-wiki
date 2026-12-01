---
title: Visual Novel / Storyboard
description: Branching visual-novel / storyboard engine with character-by-character text reveal and two-choice branching. World context.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
---

TL;DR: Dialog nodes are an inspector-edited array of `DialogNode` structs (speaker, text, default next node, two choice strings + goto indexes). The script reveals text character-by-character, then shows either a continue button or a two-choice panel depending on whether the current node defines choices. Pure local, no networking.

**Context**: World. Purely scene-based; no storage or networking required.

## Scene setup

You need a world Canvas with these elements:

| Element | Purpose |
| --- | --- |
| `speakerLabel` (TMP) | Who's talking. |
| `textLabel` (TMP) | Dialog text (revealed over time). |
| `continuePanel` | A button hosting `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Two buttons with labels `choiceALabel`, `choiceBLabel`, wired to `OnChoiceAClicked` and `OnChoiceBClicked`. |

Put a `VisualNovel` component on the world root and lay out the story in its `nodes[]` array. Each entry has `speaker`, `text`, and either `nextDefault` (for linear continuation) or `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` (for a branch).

## Shape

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

Example nodes (you fill these out in the Unity inspector):

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Code highlights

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

`OnAdvanceClicked` snaps to the full text if mid-reveal, otherwise moves to `nextDefault`. `OnChoiceAClicked` and `OnChoiceBClicked` jump to the goto index. All three are `public` and `[ExternallyVisible]` because buttons call them through UnityEvents.

`DialogNode` holds strings, so the CCK source generator emits serialization code for it; declare it `partial` so the generated half can attach.

Source: `examples/world/VisualNovel.cs`.

## Dos

**Pre-load all dialog** in the inspector as a single `DialogNode[]`. No runtime parsing, no file reads per node.

**Use `Time.time` deltas** for the reveal animation. It is cheap, and drift across a session doesn't matter for text pacing.

**Store `currentIndex`** as `[WasmSerialized]` so you can set the starting node in the inspector while testing.

**Validate `nextDefault` / `choiceAGoto` / `choiceBGoto`** against `nodes.Length` before jumping. Invalid indexes silently do nothing.

## Don'ts

**Don't load dialog from `FileStorage` at runtime.** Keep it in the inspector. File storage needs a user permission and a host call per read, which is wasteful for what is a static asset.

**Don't allocate strings beyond what you need.** `Substring` allocates once per frame during a reveal, which is fine; avoid more than that.

**Don't use Unity coroutines** for reveal timing. Use `Update` and a stored `revealStartTime`; `StartCoroutine` is not part of the bound surface.

**Don't branch on `Player.GetUsername()`.** A username is not a stable identity. For a per-user save, use `Player.GetUserId()` (needs the `AccessUserIdentity` permission) or simply `FileStorage`, which is already per user.

## Validator

Paste `VisualNovel.cs` into the [validator](../../validator.mdx) with the **World** context. The script defines no game events; dialog is fully local.

## Extensions

| Extension | How |
| --- | --- |
| Audio per line | Add an `AudioClip` field to `DialogNode` and play in `ShowNode`. |
| Portraits | A `Sprite` field and a dedicated `UnityEngine.UI.Image` swap. |
| Save progress | Combine with the [Idle](idle.md) save pattern to remember the last-seen node across sessions. |
| Flag-based branching | Add a `bool[] flags` state and conditional `goto` logic in `TakeChoice`. |
| Rich text | TMP supports inline tags, so embed `<color>` / `<b>` in node text to style individual words. |

## Full source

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

## Related

See [File Storage](../../file-storage.md) for save progress extensions and [Events](../../events.md) for the events you can use instead of coroutines.
