---
title: رواية مرئية / لوحة قصصية
description: محرّك صغير لرواية مرئية متفرّعة داخل العالم، يظهر فيه النص محرفًا تلو الآخر ويقدّم خيارين عند كل تفرّع.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

استخدم محرّك الحوار المتفرّع هذا لرواية مرئية أو لوحة قصصية في عالمك. تتألّف القصة من مصفوفة من بنى `DialogNode` التي تعدّلها في Inspector. تحدّد في كل عقدة المتحدّث والنص والعقدة التالية افتراضيًا، وسلسلتين نصيتين للخيارين مع فهرس العقدة التي يقود إليها كلّ خيار. يكشف النص البرمجي نص الحوار محرفًا تلو الآخر، ثم يعرض زرّ متابعة أو لوحة فيها خياران، بحسب ما إذا كنت قد عرّفت خيارات في العقدة الحالية. يجري كلّ شيء محليًا في المشهد، من دون تخزين أو اتصال بالشبكة.

## إعداد المشهد

أنشئ Canvas في العالم وضع فيه العناصر الآتية.

| العنصر | وظيفته |
| --- | --- |
| `speakerLabel` (TMP) | يعرض اسم المتحدّث. |
| `textLabel` (TMP) | يعرض نص الحوار تدريجيًا. |
| `continuePanel` | زرّ المتابعة `Advance` (`onClick` يستدعي `OnAdvanceClicked`). |
| `choicePanel` | زرّان لهما نصّان في `choiceALabel` و`choiceBLabel`، وترتبط نقراتهما بالدالتين `OnChoiceAClicked` و`OnChoiceBClicked` بالترتيب. |

ضع مكوّن `VisualNovel` على جذر العالم ورتّب القصة في مصفوفة `nodes[]`. املأ `speaker` و`text` في كل عقدة. للمتابعة على مسار واحد، اضبط `nextDefault`. وللتفرّع، اضبط `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto`.

## بنية عقدة الحوار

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

إليك أمثلة لعقد يمكنك إدخالها في Inspector في Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## الأجزاء الأساسية من الشيفرة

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

إذا كان النص ما زال يظهر تدريجيًا، تعرضه `OnAdvanceClicked` كاملًا فورًا. وإذا كان ظاهرًا بالفعل، تنتقل إلى `nextDefault`. تنتقل `OnChoiceAClicked` و`OnChoiceBClicked` إلى العقدة التي يشير إليها فهرس الانتقال لكلّ خيار. الدوال الثلاث `public` وتحمل السمة `[ExternallyVisible]` لأن الأزرار تستدعيها عبر UnityEvents.

تحتوي `DialogNode` على سلاسل نصية، لذا يصدر مولّد الشيفرة في CCK شيفرة لحفظها بالتسلسل. صرّح عن البنية باستخدام `partial` حتى يمكن ضمّ الجزء المولّد إليها.

ملف المصدر هو `examples/world/VisualNovel.cs`.

## نصائح وأخطاء شائعة

ضع الحوار كلّه في مصفوفة `DialogNode[]` واحدة في Inspector كي تتجنّب تحليل النص وقت التشغيل وقراءة ملف عند كل عقدة. فتحميل الحوار من `FileStorage` وقت التشغيل يتطلّب إذنًا من المستخدم واستدعاءً للمضيف عند كل قراءة، مع أن الحوار أصل ثابت.

يعتمد إظهار النص على الفرق بين `Time.time` في `Update` وقيمة `revealStartTime` المخزّنة. حساب الفرق قليل التكلفة، والانحراف الزمني خلال الجلسة لا يؤثّر على وتيرة ظهور النص. لا يمكنك استخدام إجراءات Unity التعاونية هنا لأن `StartCoroutine` خارج الواجهات المربوطة. تخصّص `Substring` ذاكرة مرة واحدة لكل إطار أثناء الإظهار. هذه تكلفة مقبولة، لكن تجنّب تخصيص ذاكرة لسلاسل نصية إضافية.

ضع السمة `[WasmSerialized]` على `currentIndex` حتى تتمكّن من ضبط عقدة البداية في Inspector أثناء الاختبار. قارِن `nextDefault` و`choiceAGoto` و`choiceBGoto` بـ`nodes.Length` قبل الانتقال، لأن الفهارس غير الصالحة تمنع الانتقال دون ظهور رسالة.

إذا أردت أن يتفرّع الحوار بحسب المستخدم، فتجنّب `Player.GetUsername()` لأن اسم المستخدم قد يتغيّر. لحفظ تقدّم كل مستخدم على حدة، استخدم `Player.GetUserId()` (يتطلّب إذن `AccessUserIdentity`) أو اكتفِ بـ`FileStorage` الذي يخصّص التخزين لكل مستخدم أصلًا.

## أداة التحقّق

الصق `VisualNovel.cs` في [أداة التحقّق](../../validator.mdx) واختر سياق **World**. يجري الحوار محليًا بالكامل، لذا لا يعرّف النص البرمجي أيّ أحداث للعبة.

## توسيع المثال

| الإضافة | طريقة تنفيذها |
| --- | --- |
| صوت لكل سطر | أضف حقلًا من نوع `AudioClip` إلى `DialogNode` وشغّل المقطع في `ShowNode`. |
| صور الشخصيات | أضف حقلًا من نوع `Sprite` وبدّل الصورة المعروضة في مكوّن `UnityEngine.UI.Image` مخصّص لها. |
| حفظ التقدّم | استخدم طريقة الحفظ من مثال [لعبة التقدّم التلقائي](idle.md) لتذكّر آخر عقدة شاهدها اللاعب بين الجلسات. |
| التفرّع بحسب الأعلام | أضف حالة على هيئة `bool[] flags` ومنطق انتقال شرطي باستخدام `goto` في `TakeChoice`. |
| نص منسّق | يدعم TMP الوسوم داخل النص. ضمّن `<color>` / `<b>` في نص العقدة لتنسيق كلمات بعينها. |

## الشيفرة المصدرية الكاملة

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

## صفحات ذات صلة

راجع [تخزين الملفات](../../file-storage.md) إذا أردت حفظ التقدّم. وتعرض صفحة [الأحداث](../../events.md) الأحداث التي يمكنك استخدامها بدلًا من الإجراءات التعاونية.
