---
title: Visual novel o storyboard
description: Maliit na engine para sa mga visual novel sa world na nagpapakita ng teksto nang paisa-isang character at nagbibigay ng dalawang pagpipilian sa bawat sangay ng kuwento.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

Gamit ang maliit na engine na ito, maaaring maglagay sa world ng visual novel o storyboard na may dialog na nagsasanga ayon sa pinipili ng manlalaro. Sa Inspector, maaaring i-edit ang kuwento na nakaayos bilang array ng mga struct na `DialogNode`. Sa bawat node, nakatala kung sino ang nagsasalita, ang teksto ng dialog, ang susunod na node bilang default, at ang dalawang string para sa mga pagpipilian kasama ang index na pupuntahan ng bawat isa. Ipinapakita ng script ang teksto nang paisa-isang character. Kapag nakalabas na ang buong teksto, ipinapakita ng script ang panel na may dalawang pagpipilian kung may nakatakdang pagpipilian sa node, o ang button para magpatuloy kung wala. Lokal sa scene ang buong proseso at hindi ito gumagamit ng storage o networking.

## Pag-set up ng scene [#scene-setup]

Gumamit ng Canvas sa world na may mga sumusunod na elemento.

| Elemento | Gamit |
| --- | --- |
| `speakerLabel` (TMP) | Label ng kasalukuyang nagsasalita. |
| `textLabel` (TMP) | Label para sa tekstong unti-unting lumalabas sa dialog. |
| `continuePanel` | Panel na may button na `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Panel na may dalawang button na may mga label na `choiceALabel` at `choiceBLabel`, na nakakabit sa `OnChoiceAClicked` at `OnChoiceBClicked`, ayon sa pagkakasunod. |

Sa root ng world, idagdag ang component na `VisualNovel` at ayusin ang mga bahagi ng kuwento sa array nitong `nodes[]`. May `speaker` at `text` ang bawat entry, kasama ang `nextDefault` kung tuloy sa kasunod na node, o ang `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` kung may dalawang pagpipilian na tutukoy sa susunod na node.

## Istruktura ng mga node [#shape]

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

Ganito inilalagay sa Inspector ng Unity ang ilang halimbawang node.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## Mahahalagang bahagi ng code [#code-highlights]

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

Kung lumalabas pa ang teksto, ipinapakita agad ng `OnAdvanceClicked` ang kabuuan nito. Kung nakikita na ang buong teksto, inililipat ng method ang dialog sa `nextDefault`. Dinadala naman ng `OnChoiceAClicked` at `OnChoiceBClicked` ang dialog sa index na nakatalaga sa napiling sagot. Ang tatlong method ay `public` at may `[ExternallyVisible]` dahil tinatawag ang mga ito ng mga button sa pamamagitan ng UnityEvents.

Bumubuo ang CCK source generator ng code para sa serialization ng `DialogNode` dahil may mga string ito. Ideklara itong `partial` upang maidagdag ang nabuong bahagi sa struct.

Makikita ang source code sa `examples/world/VisualNovel.cs`.

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Ilagay sa Inspector ang buong dialog bilang iisang `DialogNode[]` upang hindi na kailangang mag-parse sa runtime o magbasa ng file sa bawat node. Kung ilo-load ang dialog mula sa `FileStorage` sa runtime, kakailanganin ang pahintulot ng user at isang tawag sa host sa bawat pagbasa ng static na asset.

Ibinabawas sa `Time.time` sa bawat `Update` ang nakaimbak na `revealStartTime` upang matukoy kung ilang character ang ipapakita. Magaan ang kalkulasyong ito, at hindi naaapektuhan ang bilis ng paglabas ng teksto ng unti-unting paglihis ng orasan sa loob ng session. Hindi magagamit dito ang mga coroutine ng Unity dahil hindi kasama ang `StartCoroutine` sa saklaw ng mga binding. Katanggap-tanggap na maglaan ng memory ang `Substring` nang isang beses bawat frame habang lumalabas ang teksto, pero iwasan ang dagdag na allocation para sa ibang string.

Maaaring gamitin ang `currentIndex` na may `[WasmSerialized]` upang itakda sa Inspector ang panimulang node habang sinusubukan ang dialog. Bago lumipat ng node, suriin kung pasok ang `nextDefault`, `choiceAGoto` at `choiceBGoto` sa saklaw ng `nodes.Length`. Kapag wala sa saklaw ang index, hindi lilipat ang script at wala itong ilalabas na mensahe.

Kung nakadepende sa user ang sangay ng kuwento, huwag gamitin ang `Player.GetUsername()` dahil maaaring magbago ang username. Para sa hiwalay na save ng bawat user, gamitin ang `Player.GetUserId()` (kailangan ang pahintulot na `AccessUserIdentity`) o ang `FileStorage`, na nakahiwalay na para sa bawat user.

## Validator ng Script [#validator]

I-paste ang `VisualNovel.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Walang idinedeklarang event sa laro ang script dahil lokal sa scene ang buong dialog.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Audio sa bawat linya | Magdagdag ng field na `AudioClip` sa `DialogNode` at i-play ang clip sa `ShowNode`. |
| Mga portrait | Magdagdag ng field na `Sprite` at ipakita ang sprite bilang kapalit ng kasalukuyang larawan sa nakalaang `UnityEngine.UI.Image`. |
| Pag-save ng progreso | Gamitin ang paraan ng pag-save sa [Larong idle](idle.md) upang maibalik sa susunod na session ang huling node na nakita. |
| Mga sangay ng kuwento batay sa mga flag | Magdagdag ng state na `bool[] flags` at ibatay sa mga flag ang mga kondisyon ng `goto` sa `TakeChoice`. |
| Rich text | Sinusuportahan ng TMP ang mga inline tag, kaya maaaring gumamit ng `<color>` / `<b>` sa teksto ng node upang baguhin ang estilo ng mga piling salita. |

## Buong source code [#full-source]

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

## Mga kaugnay na pahina [#related]

Para sa pag-save ng progreso, tingnan ang [Storage ng File](../../file-storage.md). Nasa [Mga Event](../../events.md) ang mga event na maaaring gamitin bilang kapalit ng mga coroutine.
