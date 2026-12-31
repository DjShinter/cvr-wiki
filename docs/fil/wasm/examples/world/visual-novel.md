---
title: Visual novel o storyboard
description: "Maliit na branching visual novel engine para sa world, na nagpapakita ng text nang paisa-isang character at may dalawang pagpipilian sa bawat branch."
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

Isa itong maliit na engine para sa dialog na nagsasanga, gaya ng ginagamit sa visual novel o storyboard sa isang world. Nakaayos ang kuwento bilang array ng mga struct na `DialogNode` na maaaring i-edit sa Inspector. Nakasaad sa bawat node kung sino ang nagsasalita, ang teksto, ang susunod na node bilang default, at ang dalawang string para sa mga pagpipilian kasama ang index na pupuntahan ng bawat isa. Paisa-isang character na ipinapakita ng script ang teksto, saka ito nagpapakita ng button para magpatuloy o panel na may dalawang pagpipilian, depende kung may nakatakdang pagpipilian sa kasalukuyang node. Lokal sa scene ang buong proseso at walang ginagamit na storage o networking, kaya nababasa ng bawat manlalaro ang kuwento sa sarili niyang bilis. Ginawa ang script para sa world at wala itong ginagamit na feature na para lamang sa world, kaya tumatakbo rin ito sa prop.

## Pag-set up ng scene [#scene-setup]

Kailangan ng Canvas sa world na may mga sumusunod na elemento.

| Elemento | Gamit |
| --- | --- |
| `speakerLabel` (TMP) | Kung sino ang nagsasalita. |
| `textLabel` (TMP) | Teksto ng dialog (unti-unting lumalabas). |
| `continuePanel` | Button na gumagamit ng `Advance` (`onClick` → `OnAdvanceClicked`). |
| `choicePanel` | Dalawang button na may mga label na `choiceALabel`, `choiceBLabel`, na nakakabit sa `OnChoiceAClicked` at `OnChoiceBClicked`. |

Ikabit ang mga button sa kani-kanilang listahan ng On Click (), saka ilagay ang component na `VisualNovel` sa isang GameObject sa world. I-drag ang mga label at panel sa mga kaukulang field at ayusin ang kuwento sa array nitong `Nodes`. May `speaker` at `text` ang bawat entry, kasama ang `nextDefault` para sa tuloy-tuloy na kuwento o ang `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` para sa sangay ng kuwento.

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

Narito ang ilang halimbawang node na maaaring ilagay sa Inspector ng Unity.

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

Agad na ipinapakita ng `OnAdvanceClicked` ang buong teksto kung lumalabas pa ito. Kung nakikita na ang buong teksto, lilipat ang method sa `nextDefault`. Lumilipat naman ang `OnChoiceAClicked` at `OnChoiceBClicked` sa nakatalagang goto index. Ang tatlo ay `public` at may `[ExternallyVisible]` dahil tinatawag sila ng mga button sa pamamagitan ng UnityEvents.

Bumubuo ang CCK ng code na nagse-save ng mga value ng `DialogNode` sa Inspector, kaya ideklara itong `partial` gaya ng behaviour mismo. Kapag walang `partial`, nagko-compile pa rin ang script pero walang nabubuong code para sa pag-save ng struct. Sa sandaling may entry ang `Nodes`, hihinto ang CCK build dahil sa `InvalidCastException` habang sine-save ang mga value mula sa Inspector.

Maaari rin itong i-download bilang [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## Mga tip at karaniwang pagkakamali [#tips-and-common-mistakes]

Ilagay ang buong dialog sa Inspector bilang iisang `DialogNode[]` upang hindi kailangang mag-parse sa runtime o magbasa ng file sa bawat node. Kung ilo-load ang dialog mula sa `FileStorage` sa runtime, kakailanganin ang pahintulot ng manlalaro at pagbasa ng file sa bawat node kahit static na asset lamang ito.

Ginagamit sa unti-unting pagpapakita ng teksto ang diperensiya ng `Time.time` sa `Update` at ng nakaimbak na `revealStartTime`. Magaan ang kalkulasyong ito, at hindi mahalaga sa bilis ng paglabas ng teksto ang paglihis ng oras sa loob ng session. Hindi magagamit dito ang mga coroutine ng Unity dahil hindi available sa mga script ang `StartCoroutine`. Katanggap-tanggap na maglaan ng memory ang `Substring` nang isang beses bawat frame habang lumalabas ang teksto, pero iwasan ang karagdagang paglalaan ng memory para sa mga string.

Upang mapili sa Inspector ang panimulang node habang sinusubukan ang dialog, ideklara ang `currentIndex` na may `[SerializeField]`. Sa kasalukuyang code, may `[WasmSerialized]` ito, na hindi ipinapakita ng Unity, kaya laging nagsisimula ang kuwento sa node 0. Suriin kung pasok ang `nextDefault`, `choiceAGoto` at `choiceBGoto` sa saklaw ng `nodes.Length` bago lumipat dahil walang nangyayari at walang abiso kapag wala sa saklaw ang index.

Kung nakadepende sa user ang sangay ng kuwento, huwag gamitin ang `Player.GetUsername()` dahil maaaring magbago ang username. Para sa hiwalay na save ng bawat user, gamitin ang `Player.GetUserId()` (kailangan ang pahintulot na `AccessUserIdentity`) o ang `FileStorage`, na nakahiwalay na para sa bawat user.

## Pagsubok sa script [#test-it]

Gamitin ang Build & Test sa builder ng CCK. Unti-unting lalabas ang teksto ng unang node na parang tina-type. Pindutin nang isang beses ang button para magpatuloy upang agad makita ang buong teksto, at pindutin ulit ito upang lumipat sa susunod na node. Sa node na may mga pagpipilian, lalabas ang parehong button para sa mga pagpipilian, at bawat isa ay magdadala sa nakatalaga nitong node. Kung walang epekto ang isang button, suriin kung pasok sa array ang goto index nito.

## Validator ng Script [#validator]

I-paste ang `VisualNovel.cs` sa [Validator ng Script](../../validator.mdx) sa context na **World**. Walang idinedeklarang event sa laro ang script dahil ganap na lokal ang dialog.

## Mga posibleng dagdag [#extending-it]

| Dagdag | Paraan |
| --- | --- |
| Audio sa bawat linya | Magdagdag ng field na `AudioClip` sa `DialogNode` at i-play ito sa `ShowNode`. |
| Mga portrait | Magdagdag ng field na `Sprite` at ipalit ang sprite sa kasalukuyang larawan sa nakalaang `UnityEngine.UI.Image`. |
| Pag-save ng progreso | Isama ang paraan ng pag-save sa [Larong idle](idle.md) upang matandaan ang huling node na nakita sa pagitan ng mga session. |
| Mga sangay ng kuwento batay sa mga flag | Magdagdag ng state na `bool[] flags` at logic para sa kondisyunal na `goto` sa `TakeChoice`. |
| Rich text | Sinusuportahan ng TMP ang mga inline tag, kaya maglagay ng `<color>` / `<b>` sa teksto ng node upang baguhin ang estilo ng mga piling salita. |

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

Makatutulong ang [Storage ng File](../../file-storage.md) kung magdaragdag ng pag-save ng progreso, at nakalista sa [Mga Event](../../events.md) ang mga event na maaaring gamitin bilang kapalit ng mga coroutine.
