---
title: "04: نظام سباق متعدّد اللفّات"
description: "نظام سباق داخل عالم يضبط ترتيب نقاط المرور، ويعدّ اللفّات، ويتتبّع أفضل زمن للّفة، ويعرض بيانات السباق على شاشة مع إمكانية إعادة ضبطه."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "27b7f819629b"
---

يعتمد هذا السباق متعدّد اللفّات داخل عالم على نصّين برمجيين يعملان معًا. يُضاف مكوّن `Checkpoint` إلى حيّز التشغيل عند كل نقطة مرور ليبلّغ عن عبور اللاعب المحلي، ويتحقّق مكوّن واحد من نوع `RaceController` من ترتيب العبور ويعدّ اللفّات ويقيس أزمنتها ويحدّث شاشة العرض باستخدام TextMeshPro. يوضّح المثال كيفية رصد دخول اللاعبين إلى حيّز تشغيل واستدعاء دوال نص برمجي من نص آخر.

## إعداد المشهد [#scene-setup]

1. أنشئ GameObject باسم `Race` في العالم وأضف إليه `RaceController`.
2. أنشئ تحته GameObject فرعيًا لكل نقطة مرور، مثل `Checkpoint_Start` و`Checkpoint_1` و`Checkpoint_2`. أضف إلى كلّ منها مكوّن `BoxCollider` (أو مكوّن Collider آخر) مع تفعيل Is Trigger، واضبط حجمه بحيث يمرّ اللاعب من خلاله، ثم أضف مكوّن `Checkpoint`. يجب أن يكون مكوّن Collider ومكوّن `Checkpoint` على GameObject نفسه.
3. في كل مكوّن `Checkpoint`، اضبط حقل `Race Controller` ليشير إلى الكائن `Race`، واضبط حقل `Index` على `0` عند خط البداية والنهاية، ثم على `1` و`2` وهكذا حسب ترتيب عبور اللاعبين للنقاط.
4. أضف مكوّن `Canvas` بإحداثيات العالم بالقرب من الحلبة، مع مكوّنات `TextMeshProUGUI` لعرض اللفّة والوقت وأفضل زمن للّفة، وسطر اختياري للحالة. اسحب مكوّنات عرض النص إلى الحقول `Lap Label` و`Time Label` و`Best Label` و`Status Label` في `RaceController`.
5. املأ حقل `Ordered Checkpoints` بسحب مكوّنات نقاط المرور إليه بترتيب السباق، بدءًا بخط البداية والنهاية، واضبط حقل `Total Laps` (قيمته الافتراضية `3`).

## Checkpoint [#checkpoint]

هذا النص البرمجي مخصّص للعوالم.

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Checkpoint : WasmBehaviour
{
    public RaceController raceController;
    public int index;

    // Game event: fires on this behaviour when a player enters this trigger.
    // Player colliders never reach Unity's OnTriggerEnter(Collider).
    public void OnPlayerTriggerEnter(Player player)
    {
        if (raceController == null || player == null) return;
        Player me = LocalPlayer.PlayerObject;
        if (me == null || player != me) return;
        raceController.ReportCheckpoint(index);
    }
}
```

لا يؤدّي دخول مكوّنات Collider الخاصة باللاعبين إلى إطلاق حدث Unity `OnTriggerEnter(Collider)` في نصوص WASM. عند دخول لاعب إلى حيّز تشغيل، تستدعي اللعبة بدلًا من ذلك `OnPlayerTriggerEnter(Player)` في النصوص البرمجية المرتبطة بذلك الكائن، وتمرّر اللاعب الذي دخل، ثم تستدعي `OnPlayerTriggerExit` عند خروجه (ترد التوقيعات في صفحة [الأحداث](../events.md)). وبما أنّ الحدث يصل إلى النص البرمجي الخاص بنقطة المرور نفسها، تكفي قيمة `this.index` لإبلاغ `RaceController` بالنقطة التي عبرها اللاعب. يطلق عبور اللاعبين الآخرين الحدث أيضًا، لذا يتجاهل النص البرمجي كل عبور إلا عبور اللاعب المحلي.

الاستدعاء `raceController.ReportCheckpoint(index)` استدعاء عادي بلغة C#. تُبنى جميع النصوص البرمجية في العالم الواحد ضمن الوحدة نفسها، لذا يمكنها الاحتفاظ بمراجع إلى بعضها في الحقول واستدعاء دوال بعضها مباشرةً.

## RaceController [#racecontroller]

هذا النص البرمجي مخصّص للعوالم.

```csharp
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class RaceController : WasmBehaviour
{
    public Checkpoint[] orderedCheckpoints;
    public int totalLaps = 3;

    public TextMeshProUGUI lapLabel;
    public TextMeshProUGUI timeLabel;
    public TextMeshProUGUI bestLabel;
    public TextMeshProUGUI statusLabel;

    [WasmSerialized] private int currentLap;
    [WasmSerialized] private int expectedIndex;
    [WasmSerialized] private float lapStartTime;
    [WasmSerialized] private float bestLapTime = float.MaxValue;
    [WasmSerialized] private bool raceActive;
    [WasmSerialized] private bool raceFinished;

    [WasmSerialized] private int lastRenderedHundredthsSecond;

    void Start()
    {
        ResetState();
        RefreshHud();
    }

    void Update()
    {
        if (!raceActive || raceFinished || timeLabel == null) return;

        float t = Time.time - lapStartTime;
        int hundredths = (int)(t * 100f);
        if (hundredths == lastRenderedHundredthsSecond) return;
        lastRenderedHundredthsSecond = hundredths;

        timeLabel.text = FormatTime(t);
    }

    [ExternallyVisible]
    public void ReportCheckpoint(int checkpointIndex)
    {
        if (raceFinished) return;
        if (orderedCheckpoints == null || orderedCheckpoints.Length == 0) return;

        bool atStartLine = (checkpointIndex == 0);

        if (!raceActive)
        {
            if (atStartLine)
            {
                StartRace();
                RefreshHud();
            }
            return;
        }

        if (checkpointIndex == expectedIndex)
        {
            if (atStartLine)
            {
                CompleteLap();
            }
            else
            {
                AdvanceExpectedIndex();
            }
            RefreshHud();
            return;
        }

        SetStatus($"Missed checkpoint {expectedIndex} -- go back!");
    }

    private void StartRace()
    {
        currentLap = 1;
        expectedIndex = 1;
        lapStartTime = Time.time;
        raceActive = true;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"GO! Lap 1 of {totalLaps}");
    }

    private void CompleteLap()
    {
        float lapTime = Time.time - lapStartTime;
        if (lapTime < bestLapTime) bestLapTime = lapTime;

        if (currentLap >= totalLaps)
        {
            raceActive = false;
            raceFinished = true;
            if (timeLabel != null) timeLabel.text = FormatTime(lapTime);
            SetStatus($"Finished! Best lap: {FormatTime(bestLapTime)}");
            return;
        }

        currentLap++;
        expectedIndex = 1;
        lapStartTime = Time.time;
        lastRenderedHundredthsSecond = 0;
        SetStatus($"Lap {currentLap} of {totalLaps}");
    }

    private void AdvanceExpectedIndex()
    {
        expectedIndex++;
        if (expectedIndex >= orderedCheckpoints.Length) expectedIndex = 0;
    }

    [ExternallyVisible]
    public void ResetRace()
    {
        ResetState();
        RefreshHud();
        SetStatus("Cross the start line to begin.");
    }

    private void ResetState()
    {
        currentLap = 0;
        expectedIndex = 0;
        lapStartTime = 0f;
        bestLapTime = float.MaxValue;
        raceActive = false;
        raceFinished = false;
        lastRenderedHundredthsSecond = 0;
    }

    private void RefreshHud()
    {
        if (lapLabel != null)
        {
            lapLabel.text = raceActive
                ? $"Lap {currentLap} / {totalLaps}"
                : (raceFinished ? "Finished" : "Ready");
        }
        if (bestLabel != null)
        {
            bestLabel.text = bestLapTime < float.MaxValue
                ? $"Best: {FormatTime(bestLapTime)}"
                : "Best: --:--.---";
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }

    private static string FormatTime(float t)
    {
        if (t < 0f) t = 0f;
        int minutes = (int)(t / 60f);
        float secondsAndMs = t - (minutes * 60f);
        int seconds = (int)secondsAndMs;
        int millis = (int)((secondsAndMs - seconds) * 1000f);
        return $"{minutes:D2}:{seconds:D2}.{millis:D3}";
    }
}
```

يتوفّر النصّان البرمجيان أيضًا للتنزيل من [/assets/examples/04_Checkpoint.cs](/assets/examples/04_Checkpoint.cs) و[/assets/examples/04_RaceController.cs](/assets/examples/04_RaceController.cs).

لا يعيد `Update` كتابة نص الوقت إلا عند تغيّر القيمة المعروضة بأجزاء المئة من الثانية، ما يقلّل عدد مرات تحديث النص.

## آلة الحالات [#the-state-machine]

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| الحالة السابقة | شرط الانتقال | الحالة التالية | التغيير |
| --- | --- | --- | --- |
| انتظار (قيمة كلّ من `raceActive` و`raceFinished` هي false) | يعبر اللاعب نقطة المرور 0 | سباق جارٍ | `raceActive = true`، `currentLap = 1`، `expectedIndex = 1`، `lapStartTime = now` |
| سباق جارٍ | يعبر اللاعب نقطة المرور المنتظرة (من 1 إلى N-1) | سباق جارٍ | ينتقل `expectedIndex` إلى الفهرس التالي |
| سباق جارٍ | قيمة `expectedIndex` هي 0 ويعبر اللاعب نقطة المرور 0 | لفّة مكتملة | تُحدَّث قيمة `bestLapTime` إذا كان زمن هذه اللفّة أقصر |
| لفّة مكتملة | قيمة `currentLap` أقل من `totalLaps` | سباق جارٍ | `currentLap++`، `lapStartTime = now`، `expectedIndex = 1` |
| لفّة مكتملة | قيمة `currentLap` تساوي `totalLaps` | سباق منتهٍ | `raceFinished = true`، `raceActive = false` |

عند عبور نقطة مرور في غير ترتيبها، تظهر رسالة حالة (`"Missed checkpoint N -- go back!"`)، وتستمرّ اللفّة. ولتطبيق قواعد أشدّ، يمكن تعديل `ReportCheckpoint` لإعادة ضبط اللفّة أو استبعاد زمنها.

## أسباب تشغيل السباق محليًا لدى كل عميل [#why-this-is-client-local]

يشغّل كل عميل نسخته الخاصة من النصّين البرمجيين ويسجّل عبور لاعبه وحده ويحتفظ بمؤقّت مستقلّ للسباق، من دون مزامنة أي بيانات. وهذا مقصود، فعميل اللاعب وحده يعرف على وجه اليقين متى عبر اللاعب نقطة المرور، وبذلك لا تنشأ مشكلات في ترتيب الأحداث أو تحديد صاحب سلطة التحكّم.

لإضافة لوحة ترتيب مشتركة للجميع، يمكن إرسال رسالة تفيد بأن اللاعب أنهى السباق للتوّ عند إكمال اللفّة الأخيرة باستخدام `Networking.SendMessage` و`SendType.Reliable`، وجمع الرسائل لدى كل عميل وعرض النتائج في مكوّن عرض نص آخر. تشرح صفحة [الاتصال عبر الشبكة](../networking.md) الإرسال والاستقبال، ويقدّم مثال [06: عدّاد متزامن عبر الشبكة](06-networked-counter.md) تطبيقًا بسيطًا لذلك.

## أنواع المحتوى المدعومة [#where-it-works]

السباق مصمّم للعوالم. تعمل أحداث حيّز التشغيل أيضًا في العناصر القابلة للاستدعاء، لكن كتابة بيانات شاشة العرض ممكنة فقط في مكوّنات عرض النص التابعة للمحتوى الذي ينتمي إليه النص البرمجي. ولا تؤثّر التعديلات عبر `LocalPlayer.CharacterController`، مثل فكرة العدّ التنازلي أدناه، إلا في اللاعب لدى العميل المحلي.

## اختبار المثال [#test-it]

يُستخدم خيار Build & Test في أداة البناء ضمن CCK. عند اجتياز خط البداية داخل اللعبة، يتغيّر نص اللفّة إلى `Lap 1 / 3` ويبدأ المؤقّت. تكتمل اللفّة بعبور نقاط المرور بالترتيب ثم اجتياز خط البداية مجددًا. ويمكن تجاوز إحدى النقاط عمدًا لرؤية رسالة "Missed checkpoint". إذا لم تحدث أي استجابة، فيلزم التحقّق من تفعيل Is Trigger في مكوّن Collider عند كل نقطة مرور، ووجوده على GameObject نفسه الذي يحمل مكوّن `Checkpoint`، والبحث عن الاستثناءات في سجل اللعبة (صفحة [سجلات اللعبة](/logs/)).

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| وضع الشبح | تُسجَّل قيمة `LocalPlayer.CharacterController.GetPosition()` عند كل `FixedUpdate` في مخزن حلقي أثناء اللفّة ذات أفضل زمن، ثم تُعاد الحركة المسجّلة في المحاولة التالية باستخدام GameObject شبه شفّاف يمثّل الشبح. |
| العدّ التنازلي | تُضاف مرحلة عدّ تنازلي «3، 2، 1، انطلاق» قبل أن تصبح قيمة `raceActive` هي true، بالاعتماد على فروق `Time.time`. ويثبّت `LocalPlayer.CharacterController.SetImmobilized(true)` اللاعب في موقع الانطلاق حتى صدور الإشارة. |
| أزمنة المقاطع | تُسجَّل قيمة `Time.time - lapStartTime` عند كل نقطة مرور، ويُعرض الفرق عن أفضل محاولة بإشارة `+/-`. |
| زر إعادة السباق | زر في واجهة بإحداثيات العالم، يستدعي الحدث On Click () فيه الدالة `RaceController.ResetRace()`. |

بالنسبة إلى زر إعادة السباق، توضّح صفحة [ربط UnityEvent بدالة في النص البرمجي](../events.md#calling-your-methods-from-unity-events) متطلّبات الدالة.
