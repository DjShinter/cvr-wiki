---
title: Visual Novel o Storyboard
description: Maliit na visual novel engine para sa mga world na nagpapakita ng text nang paisa-isang character at may dalawang pagpipilian sa bawat branch.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Puwede mong gamitin ang engine na ito para sa visual novel o storyboard sa world na nag-iiba ang takbo ng kuwento ayon sa pinipili ng manlalaro. Nasa array ng mga `DialogNode` struct ang kuwento, at puwede mo itong i-edit sa Inspector. Nasa bawat node ang nagsasalita, ang text, ang default na susunod na node at dalawang string para sa mga pagpipilian, kasama ang index na pupuntahan ng bawat isa. Isa-isang ipinapakita ng script ang mga character sa text. Kapag lumabas na ang buong text, makikita mo ang button para magpatuloy o ang panel na may dalawang pagpipilian kung may mga pagpipilian sa kasalukuyang node. Lokal na nangyayari ang lahat sa scene. Walang ginagamit na storage o networking.

## Pag-set up ng scene

Kailangan mo ng Canvas sa world na may mga elementong ito.

| Elemento | Gamit |
| --- | --- |
| `speakerLabel` (TMP) | Ipinapakita kung sino ang nagsasalita. |
| `textLabel` (TMP) | Unti-unting ipinapakita ang text ng dialog. |
| `continuePanel` | May button na `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | May dalawang button na may label na `choiceALabel` at `choiceBLabel`, na nakakabit sa `OnChoiceAClicked` at `OnChoiceBClicked`. |

Idagdag ang `VisualNovel` component sa root ng world at ilagay ang kuwento sa array nitong `nodes[]`. May `speaker` at `text` ang bawat entry. Gamitin ang `nextDefault` para dumiretso sa kasunod na node o ang `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para magbigay ng dalawang pagpipilian.

## Istruktura ng dialog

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

Ganito mo ilalagay ang ilang halimbawang node sa Inspector ng Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Mahahalagang bahagi ng code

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

Agad na ipinapakita ng `OnAdvanceClicked` ang buong text kung lumalabas pa ito. Kung buo na ang text, lilipat ito sa `nextDefault`. Dumidiretso ang `OnChoiceAClicked` at `OnChoiceBClicked` sa index na nakatalaga sa napili. Lahat ng tatlong method ay `public` at may `[ExternallyVisible]` dahil tinatawag sila ng mga button gamit ang UnityEvents.

Dahil may mga string ang `DialogNode`, gumagawa ang CCK source generator ng code para sa serialization nito. Ideklara ito bilang `partial` para maidagdag ang na-generate na bahagi.

Nasa `examples/world/VisualNovel.cs` ang source code.

## Mga tip at karaniwang pagkakamali

Ilagay ang buong dialog sa Inspector bilang iisang `DialogNode[]` para hindi mo na kailangang mag-parse sa runtime o magbasa ng file sa bawat node. Kung ilo-load mo ito mula sa `FileStorage` sa runtime, kailangan mo pa ng pahintulot mula sa user at isang tawag sa host sa bawat pagbasa ng static na asset.

Para malaman kung gaano karaming text ang ipapakita, kinukuha ang diperensiya ng `Time.time` sa `Update` at ng nakaimbak na `revealStartTime`. Magaan lang ang kalkulasyong ito, at walang epekto sa bilis ng paglabas ng text ang unti-unting paglihis ng orasan sa loob ng session. Hindi magagamit ang mga coroutine ng Unity dahil hindi kasama ang `StartCoroutine` sa saklaw ng mga binding. Naglalaan ng memory ang `Substring` isang beses bawat frame habang lumalabas ang text. Katanggap-tanggap iyon, pero iwasang maglaan pa ng memory para sa ibang string.

Kapag may `currentIndex` kang naka-tag na `[WasmSerialized]`, puwede mong itakda sa Inspector kung saang node magsisimula habang nagte-test ka. Suriin ang `nextDefault`, `choiceAGoto` at `choiceBGoto` ayon sa `nodes.Length` bago lumipat ng node. Kapag invalid ang index, walang mangyayari at wala ring lalabas na mensahe.

Kung nag-iiba ang direksiyon ng kuwento depende sa user, iwasang gamitin ang `Player.GetUsername()` dahil puwedeng magbago ang username. Para sa save ng bawat user, gamitin ang `Player.GetUserId()` (kailangan ang pahintulot na `AccessUserIdentity`) o ang `FileStorage`, na hiwalay para sa bawat user.

## Validator

I-paste ang `VisualNovel.cs` sa [validator](../../validator.mdx) gamit ang context na **World**. Walang dinedefine na event sa laro ang script dahil lokal lang ang dialog.

## Mga puwedeng idagdag

| Puwedeng idagdag | Paano |
| --- | --- |
| Audio sa bawat linya | Magdagdag ng field na `AudioClip` sa `DialogNode` at i-play ito sa `ShowNode`. |
| Mga portrait | Magdagdag ng field na `Sprite` at gamitin ito bilang kapalit ng kasalukuyang sprite sa nakalaang `UnityEngine.UI.Image`. |
| Pag-save ng progreso | Gamitin ang paraan ng pag-save sa [Larong Idle](idle.md) para matandaan ang huling node na nakita sa nakaraang session. |
| Direksiyon ng kuwento batay sa mga flag | Magdagdag ng state na `bool[] flags` at gumamit ng mga kondisyon sa `goto` logic sa `TakeChoice`. |
| Rich text | Sinusuportahan ng TMP ang mga inline tag, kaya puwede mong gamitin ang `<color>` / `<b>` sa text ng node para baguhin ang estilo ng mga piling salita. |

## Buong source code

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

## Kaugnay na mga page

Tingnan ang [Storage ng File](../../file-storage.md) kung magdadagdag ka ng pag-save ng progreso. Nakalista sa [Mga Event](../../events.md) ang mga event na puwede mong gamitin bilang kapalit ng mga coroutine.
