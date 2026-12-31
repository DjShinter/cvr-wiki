---
title: رواية مرئية أو لوحة قصصية
description: محرّك مبسّط لرواية مرئية متفرّعة في العوالم، يُظهر النص محرفًا تلو الآخر ويتيح خيارين عند كل تفرّع.
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

يوفّر هذا المثال محرّكًا مبسّطًا للحوار المتفرّع يصلح لإعداد رواية مرئية أو لوحة قصصية في العالم. تتكوّن القصة من مصفوفة من بنى `DialogNode` تُضبط في لوحة Inspector، وتضمّ كل بنية اسم المتحدّث والنصّ والعقدة التالية افتراضيًا ونصّي الخيارين مع فهرس العقدة التي يؤدّي إليها كلّ منهما. يُظهر النص البرمجي الحوار محرفًا تلو الآخر، ثم يعرض زرّ متابعة أو لوحة بخيارين بحسب ما إذا كانت العقدة الحالية تتضمّن خيارات. يجري ذلك كله محليًا في المشهد دون تخزين أو اتصال عبر الشبكة، فيقرأ كل لاعب القصة بالوتيرة التي تناسبه. صُمّم النص البرمجي للعالم، وجميع استدعاءاته متاحة أيضًا للعناصر القابلة للاستدعاء، لذا يعمل فيها كذلك.

## إعداد المشهد [#scene-setup]

يتطلّب المثال مكوّن Canvas في العالم يضمّ العناصر التالية.

| العنصر | الغرض |
| --- | --- |
| `speakerLabel` (TMP) | عرض اسم المتحدّث. |
| `textLabel` (TMP) | عرض نصّ الحوار تدريجيًا. |
| `continuePanel` | زرّ للمتابعة يحمل `Advance` (يستدعي `onClick` الدالة `OnAdvanceClicked`). |
| `choicePanel` | زرّان يحملان النصّين `choiceALabel` و`choiceBLabel`، ويرتبطان بالدالتين `OnChoiceAClicked` و`OnChoiceBClicked`. |

تُربط الأزرار من قوائم On Click () الخاصة بها، ثم يُضاف مكوّن `VisualNovel` إلى كائن GameObject في العالم، وتُسحب مكوّنات عرض النص واللوحات إلى حقولها، وتُرتّب القصة في مصفوفته `Nodes`. يضمّ كل مدخل الحقلين `speaker` و`text`، بالإضافة إلى `nextDefault` لمتابعة الحوار على مسار واحد، أو `choiceA` / `choiceAGoto` / `choiceB` / `choiceBGoto` للتفرّع.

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

فيما يلي أمثلة لعقد حوار بالشكل الذي تُملأ به حقولها في لوحة Inspector في Unity.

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

تعرض الدالة `OnAdvanceClicked` النصّ كاملًا على الفور إذا كان لا يزال يظهر تدريجيًا، وإلا فإنها تنتقل إلى `nextDefault`. وتنتقل الدالتان `OnChoiceAClicked` و`OnChoiceBClicked` إلى العقدة التي يحدّدها فهرس الانتقال للخيار المقابل. الدوال الثلاث معرّفة باستخدام `public` وتحمل السمة `[ExternallyVisible]` لأن الأزرار تستدعيها عبر UnityEvents.

يولّد CCK الشيفرة اللازمة لحفظ قيم `DialogNode` المضبوطة في لوحة Inspector، لذا يلزم تعريف البنية باستخدام `partial` كما في تعريف السلوك نفسه. ينجح تصريف النص البرمجي في غياب `partial`، لكن لا تُولّد شيفرة حفظ البنية، وبمجرّد أن تضمّ `Nodes` مدخلًا واحدًا يتوقّف البناء في CCK باستثناء `InvalidCastException` أثناء حفظ قيم لوحة Inspector.

يمكن أيضًا تنزيل الملف [/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs).

## نصائح وأخطاء شائعة [#tips-and-common-mistakes]

يُفضّل جمع الحوار كله في مصفوفة `DialogNode[]` واحدة في لوحة Inspector، دون الحاجة إلى تحليل البيانات وقت التشغيل أو قراءة ملف لكل عقدة. فتحميل الحوار من `FileStorage` وقت التشغيل يتطلّب إذن اللاعب وقراءة ملف عند كل عقدة، مع أن الحوار في الواقع أصل ثابت.

يعتمد الإظهار التدريجي للنص على الفرق بين `Time.time` في `Update` ووقت البدء المحفوظ في `revealStartTime`. تكلفة ذلك منخفضة، وليس للانحراف الزمني على مدى الجلسة أثر مهمّ في وتيرة عرض النص. ويتعذّر استخدام إجراءات Unity التعاونية هنا لأن `StartCoroutine` غير متاحة للنصوص البرمجية. تخصّص `Substring` ذاكرة مرة واحدة في كل إطار أثناء الإظهار التدريجي، وهو أمر مقبول، لكن يُفضّل تجنّب أي تخصيص إضافي للذاكرة للسلاسل النصية.

لتحديد عقدة البداية من لوحة Inspector أثناء الاختبار، يُعرّف `currentIndex` بالسمة `[SerializeField]`. أما في الشيفرة الحالية فهو موسوم بالسمة `[WasmSerialized]` التي لا يعرض Unity حقولها في لوحة Inspector، لذا تبدأ القصة دائمًا من العقدة 0. ويلزم التحقّق من حدود فهارس `nextDefault` و`choiceAGoto` و`choiceBGoto` بالرجوع إلى `nodes.Length` قبل الانتقال، إذ لا يكون للفهارس غير الصالحة أي أثر ولا تظهر رسالة بشأنها.

إذا تفرّع الحوار بحسب المستخدم، فلا يصحّ الاعتماد على `Player.GetUsername()` لتحديد هويته لأن اسم المستخدم قد يتغيّر. ويمكن لحفظ التقدّم الخاص بكل مستخدم استخدام `Player.GetUserId()` (يتطلّب إذن `AccessUserIdentity`) أو الاكتفاء باستخدام `FileStorage`، لأن التخزين فيه منفصل لكل مستخدم أصلًا.

## اختبار الرواية [#test-it]

يُستخدم خيار Build & Test في أداة البناء في CCK. يظهر نصّ العقدة الأولى تدريجيًا، ويؤدّي ضغط زر المتابعة مرة واحدة إلى إظهار النص كاملًا فورًا، ثم يؤدّي الضغط مجددًا إلى الانتقال إلى العقدة التالية. عند الوصول إلى عقدة تتضمّن خيارات، يظهر زرّا الخيارين وينقل كلّ منهما الحوار إلى العقدة المخصّصة له. إذا لم يكن لأحد الأزرار أي أثر، يلزم التأكّد من أن فهرس الانتقال الخاص به يقع ضمن حدود المصفوفة.

## أداة التحقّق [#validator]

يُلصق محتوى `VisualNovel.cs` في [أداة التحقّق](../../validator.mdx) مع اختيار سياق **World**. لا يعرّف النص البرمجي أيًا من أحداث اللعبة لأن الحوار يجري محليًا بالكامل.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| صوت لكل سطر | إضافة حقل من نوع `AudioClip` إلى `DialogNode` وتشغيل المقطع في `ShowNode`. |
| صور الشخصيات | إضافة حقل من نوع `Sprite` وتبديل الصورة في مكوّن `UnityEngine.UI.Image` مخصّص لذلك. |
| حفظ التقدّم | دمج طريقة الحفظ من مثال [لعبة التقدّم التلقائي](idle.md) للاحتفاظ بآخر عقدة شاهدها اللاعب بين الجلسات. |
| التفرّع بحسب مؤشّرات الحالة | إضافة حالة ممثّلة بالمصفوفة `bool[] flags` ومنطق انتقال شرطي باستخدام `goto` في `TakeChoice`. |
| نصّ منسّق | يدعم TMP الوسوم المضمّنة في النص، لذا يمكن إدراج `<color>` / `<b>` في نصّ العقدة لتنسيق كلمات بعينها. |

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

تفيد صفحة [تخزين الملفات](../../file-storage.md) عند إضافة ميزة حفظ التقدّم، وتورد صفحة [الأحداث](../../events.md) الأحداث التي يمكن استخدامها بدلًا من الإجراءات التعاونية.
