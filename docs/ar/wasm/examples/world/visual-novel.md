---
title: رواية مرئية أو لوحة قصصية
description: محرّك مبسّط لرواية مرئية متفرّعة داخل العالم، يظهر فيه النص محرفًا تلو الآخر ويختار اللاعب بين مسارين عند كل تفرّع.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

يقدّم المثال محرّكًا مبسّطًا للحوار المتفرّع يصلح لرواية مرئية أو لوحة قصصية داخل العالم. تُرتَّب القصة في مصفوفة من بنى `DialogNode` تُحرَّر في لوحة Inspector، وتحدّد كل عقدة اسم المتحدّث ونصّ الحوار والعقدة التالية افتراضيًا، إلى جانب نصّ كل خيار وفهرس العقدة التي يقود إليها. يُظهر النص البرمجي الحوار محرفًا تلو الآخر، ثم يعرض لوحة بخيارين إذا كانت العقدة الحالية تحدّد خيارات، أو زرّ متابعة إذا خلت منها. ويجري ذلك كله محليًا في المشهد، من دون تخزين أو اتصال بالشبكة.

## إعداد المشهد [#scene-setup]

يتطلّب إعداد المشهد مكوّن Canvas في العالم يضمّ العناصر الآتية.

| العنصر | وظيفته |
| --- | --- |
| `speakerLabel` (TMP) | يعرض اسم المتحدّث. |
| `textLabel` (TMP) | يعرض نص الحوار تدريجيًا. |
| `continuePanel` | زرّ المتابعة `Advance` (`onClick` يستدعي `OnAdvanceClicked`). |
| `choicePanel` | زرّان لهما نصّان في `choiceALabel` و`choiceBLabel`، وترتبط نقراتهما بالدالتين `OnChoiceAClicked` و`OnChoiceBClicked` بالترتيب. |

يُضاف مكوّن `VisualNovel` إلى جذر العالم، وتُرتَّب عقد القصة في مصفوفته `nodes[]`. وتضمّ كل عقدة الحقلين `speaker` و`text`، ويُضبط فيها إما `nextDefault` للمتابعة على مسار واحد، أو حقول الخيارات والانتقال `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` للتفرّع.

## بنية عقدة الحوار [#shape]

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

تبيّن الأمثلة الآتية كيف تُملأ حقول عقد الحوار في لوحة Inspector في Unity.

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## الأجزاء الأساسية من الشيفرة [#code-highlights]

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

تعرض `OnAdvanceClicked` النصّ كاملًا على الفور إذا كان لا يزال يظهر تدريجيًا، وتنتقل إلى العقدة التي يحدّدها `nextDefault` إذا كان النص قد ظهر كاملًا. أما الدالتان `OnChoiceAClicked` و`OnChoiceBClicked` فتنقل كلّ منهما الحوار إلى العقدة التي يشير إليها فهرس الخيار المقابل. ولأن الأزرار تستدعي هذه الدوال عبر UnityEvents، تُعرَّف الدوال الثلاث باستخدام `public` وتحمل السمة `[ExternallyVisible]`.

يولّد CCK شيفرة لتسلسل بنية `DialogNode` لأنها تحتوي على سلاسل نصية، لذا تُعرَّف البنية باستخدام `partial` حتى يتمكّن مولّد الشيفرة من إلحاق الجزء المولّد بتعريفها.

ترد الشيفرة في الملف `examples/world/VisualNovel.cs`.

## نصائح وأخطاء شائعة [#tips-and-common-mistakes]

يُجمع الحوار كلّه في مصفوفة `DialogNode[]` واحدة تُضبط في لوحة Inspector، مما يغني عن تحليل النص وقت التشغيل وقراءة ملف لكل عقدة. فالحوار أصل ثابت، وتحميله من `FileStorage` وقت التشغيل يتطلّب إذنًا من المستخدم، فضلًا عن استدعاء المضيف عند كل قراءة.

يعتمد إظهار النص تدريجيًا على الفرق بين `Time.time` الذي يقرأه النص البرمجي في `Update` ووقت البدء المخزّن في `revealStartTime`. وحساب الفرق قليل التكلفة، فيما لا يؤثّر الانحراف الزمني خلال الجلسة في وتيرة عرض النص على نحو يُذكر. ويتعذّر استخدام إجراءات Unity التعاونية هنا لأن `StartCoroutine` ليست ضمن الواجهات المربوطة. وتخصّص `Substring` ذاكرة مرة واحدة لكل إطار أثناء ظهور النص، وهي تكلفة مقبولة ما دام تخصيص الذاكرة للسلاسل النصية يقتصر على ذلك.

تتيح السمة `[WasmSerialized]` على `currentIndex` تحديد عقدة البداية من لوحة Inspector أثناء الاختبار. وقبل الانتقال، يلزم التحقّق من أن قيم `nextDefault` و`choiceAGoto` و`choiceBGoto` تقع ضمن الحدود التي يحدّدها `nodes.Length`، إذ يُتجاهل الفهرس غير الصالح من دون ظهور رسالة.

إذا اختلف مسار الحوار بحسب المستخدم، فلا تصلح `Player.GetUsername()` لتحديد هويته لأن اسم المستخدم قد يتغيّر. ولحفظ تقدّم كل مستخدم على حدة، يمكن استخدام `Player.GetUserId()`، وهو يتطلّب إذن `AccessUserIdentity`، أو الاكتفاء باستخدام `FileStorage` لأن التخزين فيه منفصل لكل مستخدم أصلًا.

## أداة التحقّق [#validator]

للتحقّق من النص البرمجي، يُلصق محتوى `VisualNovel.cs` في [أداة التحقّق](../../validator.mdx) ويُختار سياق **World**. ولأن الحوار يجري محليًا بالكامل، لا يعرّف النص البرمجي أيّ أحداث للعبة.

## توسيع المثال [#extending-it]

| الإضافة | طريقة تنفيذها |
| --- | --- |
| صوت لكل سطر | أضف حقلًا من نوع `AudioClip` إلى `DialogNode` وشغّل المقطع في `ShowNode`. |
| صور الشخصيات | أضف حقلًا من نوع `Sprite` وبدّل الصورة المعروضة في مكوّن `UnityEngine.UI.Image` مخصّص لها. |
| حفظ التقدّم | استخدم طريقة الحفظ من مثال [لعبة التقدّم التلقائي](idle.md) لتذكّر آخر عقدة شاهدها اللاعب بين الجلسات. |
| التفرّع بحسب الأعلام | أضف حالة على هيئة `bool[] flags` ومنطق انتقال شرطي باستخدام `goto` في `TakeChoice`. |
| نص منسّق | يدعم TMP الوسوم داخل النص. ضمّن `<color>` / `<b>` في نص العقدة لتنسيق كلمات بعينها. |

## الشيفرة المصدرية الكاملة [#full-source]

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

## صفحات ذات صلة [#related]

تشرح صفحة [تخزين الملفات](../../file-storage.md) الآلية اللازمة لإضافة حفظ التقدّم، وتورد صفحة [الأحداث](../../events.md) الأحداث التي تصلح للاستخدام عوضًا عن الإجراءات التعاونية.
