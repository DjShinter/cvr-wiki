---
title: Visual Novel / Storyboard
description: A small branching visual novel engine for worlds, with text revealed character by character and two-choice branches.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
---

This is a small engine for branching dialog, the kind you would use for a visual novel or a storyboard in a world. The story is an array of `DialogNode` structs you edit in the inspector, each with a speaker, text, a default next node, and two choice strings with goto indexes. The script reveals the text character by character, then shows either a continue button or a two-choice panel, depending on whether the current node defines choices. Everything happens locally in the scene, with no storage or networking, so every player reads the story at their own pace. It is written for a world and uses nothing world-only, so it also runs in a prop.

## Scene setup

You need a world Canvas with these elements.

| Element | Purpose |
| --- | --- |
| `speakerLabel` (TMP) | Who's talking. |
| `textLabel` (TMP) | Dialog text (revealed over time). |
| `continuePanel` | A button hosting `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Two buttons with labels `choiceALabel`, `choiceBLabel`, wired to `OnChoiceAClicked` and `OnChoiceBClicked`. |

Wire the buttons in their On Click () lists, then put a `VisualNovel` component on a GameObject in the world, drag in the labels and panels, and lay out the story in its `Nodes` array. Each entry has `speaker`, `text`, and either `nextDefault` to continue in a line or `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` for a branch.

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

A few example nodes, as you would fill them out in the Unity inspector:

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

`OnAdvanceClicked` snaps to the full text if the reveal is still running, and otherwise moves to `nextDefault`. `OnChoiceAClicked` and `OnChoiceBClicked` jump to the goto index. All three are `public` and `[ExternallyVisible]` because buttons call them through UnityEvents.

The CCK generates the code that saves `DialogNode`'s inspector values, so declare it `partial` like the behaviour itself. Without `partial` the script still compiles, but no saving code is generated for the struct, and as soon as `Nodes` has an entry the CCK build stops with an `InvalidCastException` while it saves the inspector values.

You can also download it as [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Tips and common mistakes

Keep all the dialog in the inspector as a single `DialogNode[]`, with no runtime parsing and no file reads per node. Loading it from `FileStorage` at runtime would need the player's permission and a file read per node for what is really a static asset.

The reveal uses `Time.time` deltas in `Update` with a stored `revealStartTime`. That is cheap, and drift across a session doesn't matter for text pacing. Unity coroutines are not an option here, since `StartCoroutine` is not available to scripts. `Substring` allocates once per frame during a reveal, which is fine, but avoid allocating strings beyond that.

To pick the starting node in the inspector while testing, declare `currentIndex` with `[SerializeField]`. As written it is `[WasmSerialized]`, which Unity does not show, so the story always starts at node 0. Check `nextDefault`, `choiceAGoto` and `choiceBGoto` against `nodes.Length` before jumping, because invalid indexes silently do nothing.

If you branch per user, don't use `Player.GetUsername()`, which is not a stable identity. For a per-user save, use `Player.GetUserId()` (needs the `AccessUserIdentity` permission) or simply `FileStorage`, which is already per user.

## Test it

Use Build & Test in the CCK's builder. The first node's text types itself out; press the continue button once to skip the reveal and again to move on. On a node with choices, both choice buttons appear and each jumps to its own node. If a button does nothing, check its goto index is inside the array.

## Validator

Paste `VisualNovel.cs` into the [validator](../../validator.mdx) with the **World** context. The script defines no game events, since the dialog is fully local.

## Extending it

| Extension | How |
| --- | --- |
| Audio per line | Add an `AudioClip` field to `DialogNode` and play it in `ShowNode`. |
| Portraits | Add a `Sprite` field and swap it into a dedicated `UnityEngine.UI.Image`. |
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

[File Storage](../../file-storage.md) helps if you add saved progress, and [Events](../../events.md) lists the events you can use instead of coroutines.
