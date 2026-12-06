---
title: "04: نظام سباق متعدّد اللفّات"
description: "نظام سباق داخل عالم، يضبط ترتيب عبور نقاط المرور، ويعدّ اللفّات، ويتتبّع أفضل زمن للّفة، ويعرض بيانات السباق ويتيح إعادة ضبطه."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

يقوم هذا السباق متعدّد اللفّات داخل عالم على تعاون مكوّنَي تشغيل. عند كل نقطة مرور، يُثبَّت مكوّن `Checkpoint` على حيّز التشغيل ويستخدم حدث اللعبة `OnPlayerTriggerEnter` للإبلاغ عن عبور اللاعب المحلي. وتتلقّى البلاغات نسخة واحدة من مكوّن `RaceController`، فتتحقّق من ترتيب العبور وتتابع اللفّة الحالية وأفضل زمن للّفة وتحدّث شاشة العرض التي تستخدم TMP.

## إعداد المشهد (سياق العالم) [#scene-setup-world-context]

1. أنشئ GameObject جذريًا باسم `Race` في موضع من العالم، وأضف إليه `RaceController`. ثم أضف تحته GameObject فرعيًا لكل نقطة مرور فعلية في الحلبة، بدءًا بالأسماء `Checkpoint_Start` و`Checkpoint_1` و`Checkpoint_2` وهكذا. أضف إلى كلّ منها مكوّن `BoxCollider` (أو مكوّن تصادم آخر بشكل هندسي بسيط) مع `Is Trigger = true`، واضبط أبعاده بحيث يمرّ اللاعب من خلاله، ثم أضف مكوّن `Checkpoint`. اربط حقل `Race Controller` بالجذر، واضبط حقل `Index` على `0` عند خط البداية والنهاية، ثم على `1` و`2` وهكذا بحسب ترتيب عبور النقاط في اللفّة.

2. أضف شاشة العرض بوضع مكوّن `Canvas` بإحداثيات العالم في جذر الحلبة أو على لوحة بجوارها، ثم أضف تحته مكوّنات `TextMeshProUGUI` لعرض اللفّة والوقت وأفضل زمن للّفة، مع سطر اختياري للحالة. اربط مكوّنات عرض النص بالحقول `lapLabel` و`timeLabel` و`bestLabel` و`statusLabel` في `RaceController`، واملأ حقل `orderedCheckpoints` بسحب مكوّنات نقاط المرور إليه بترتيب عبورها، على أن يأتي خط البداية والنهاية أولًا، ثم اضبط `totalLaps`، وقيمته الافتراضية `3`.

3. أضف مكوّن `CCKWasmProjectDescriptor` إلى جذر العالم.

## Checkpoint [#checkpoint]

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

في مكوّنات تشغيل WASM، لا يؤدي دخول مكوّنات Collider الخاصة باللاعبين إلى إرسال حدث Unity `OnTriggerEnter(Collider)`. فعند دخول مكوّن Collider يحمل الوسم `LocalPlayer` أو `NetworkPlayer` إلى حيّز التشغيل، يتجاوز `WasmRuntimeBehaviour` حدث Unity ويرسل حدث اللعبة `OnPlayerTriggerEnter(Player)` إلى مكوّن التشغيل المعني تحديدًا، وتورد صفحة [الأحداث](../events.md) توقيعه. ولأن كل مكوّن يتلقّى الحدث على حدة، تكفي قيمة `this.index` لإبلاغ `RaceController` بنقطة المرور التي جرى عبورها، ويتجاهل النص البرمجي أي عبور لا يعود إلى اللاعب المحلي.

## RaceController [#racecontroller]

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

لا يعيد `Update` كتابة نصّ الوقت إلا عند تغيّر القيمة المعروضة بأجزاء المئة من الثانية، ما يقلّل عدد مرات الكتابة إلى TMP.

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
| انتظار البداية (قيمة كلّ من `raceActive` و`raceFinished` هي false) | عبور نقطة المرور 0 | سباق جارٍ | `raceActive = true`، `currentLap = 1`، `expectedIndex = 1`، `lapStartTime = now` |
| سباق جارٍ | عبور نقطة المرور المنتظرة (من 1 إلى N-1) | سباق جارٍ | ينتقل `expectedIndex` إلى الفهرس التالي |
| سباق جارٍ | عبور نقطة المرور 0 عندما يكون `expectedIndex` مساويًا للصفر | لفّة مكتملة | تُحدَّث قيمة `bestLapTime` إذا كان زمن اللفّة أقصر |
| لفّة مكتملة | قيمة `currentLap` أقلّ من `totalLaps` | سباق جارٍ | `currentLap++`، `lapStartTime = now`، `expectedIndex = 1` |
| لفّة مكتملة | قيمة `currentLap` تساوي `totalLaps` | سباق منتهٍ | `raceFinished = true`، `raceActive = false` |

إذا عبر اللاعب إحدى النقاط في غير ترتيبها، يعرض النظام رسالة حالة (`"Missed checkpoint N -- go back!"`) وتستمرّ اللفّة من دون إعادة ضبطها. ولتطبيق قواعد أشدّ، يمكن تعديل `ReportCheckpoint` ليعيد اللفّة من بدايتها أو يستبعد زمنها.

## نموذج الأذونات [#permission-model]

يرسل المضيف `OnPlayerTriggerEnter` مباشرةً إلى مكوّن التشغيل المرتبط بحيّز التشغيل من دون التحقّق من صلاحية الوصول، ولا تتطلّب `LocalPlayer.PlayerObject` هذا التحقّق أيضًا. أمّا تحديث النص في TMP فيشترط أن يقع مكوّن عرض النص ضمن المحتوى الذي ينتمي إليه النص البرمجي، أي ضمن النطاق `Self`، وهو شرط تستوفيه مكوّنات العرض في العالم.

## أسباب تشغيل السباق محليًا لدى كل عميل [#why-this-is-client-local]

يُستدعى `ReportCheckpoint` للاعب المحلي وحده، ويشغّل كل عميل مؤقّت السباق الخاص به من دون مزامنة أيّ بيانات. بهذا التصميم، يبتّ عميل اللاعب نفسه في ما إذا كان قد عبر نقطة المرور، فلا تنشأ مشكلات في ترتيب الأحداث أو في تحديد صاحب سلطة التحكّم.

لإضافة لوحة ترتيب لعدّة لاعبين، تُرسل عند اللفّة الأخيرة رسالة من نوع `Reliable` تفيد بأن اللاعب أنهى السباق للتوّ، وذلك باستخدام `WasmScripting.Networking.SendMessage`. ويجمع كل عميل الرسائل ويعرض نتائجها في مكوّن عرض نص آخر. وتشرح صفحة [الاتصال عبر الشبكة](../networking.md) آليتَي الإرسال والاستقبال.

## إضافات إلى المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| وضع الشبح | تُسجَّل نتيجة `LocalPlayer.CharacterController.GetPosition()` عند كل `FixedUpdate` في مخزن حلقي أثناء اللفّة صاحبة أفضل زمن، ثم يُعاد تشغيل التسجيل في المحاولة التالية على GameObject شبه شفّاف يمثّل الشبح. |
| العدّ التنازلي | تسبق تفعيل `raceActive` مرحلة عدّ تنازلي «3، 2، 1، انطلاق» تُحسب بفروق `Time.time`. ويثبّت `LocalPlayer.CharacterController.SetImmobilized(true)` اللاعب في موقع الانطلاق حتى صدور الإشارة. |
| أزمنة المقاطع | تُسجَّل قيمة `Time.time - lapStartTime` عند كل نقطة مرور، ويُعرض الفرق عن أفضل محاولة بإشارة `+/-`. |
| زر إعادة السباق | زر في واجهة بإحداثيات العالم، يستدعي الحدث `OnClick ()` فيه الدالة `RaceController.ResetRace()`. |

بالنسبة إلى زر إعادة السباق، تبيّن صفحة [ربط UnityEvent بدالة في النص البرمجي](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) كيف تعالج عملية البناء الإدخال `OnClick ()`.
