---
title: "04: نظام سباق من عدّة لفّات"
description: "نظام سباق في العالم يتضمّن نقاط مرور مرتّبة، وعدّاد لفّات، وتتبعًا لأفضل زمن للّفة، وشاشة عرض، وإمكانية إعادة الضبط."
tags: [wasm, examples, world, racing]
source: docs/examples/04_RaceController.cs
sourceHash: "fa615f53d727"
---

يمكنك إعداد سباق من عدّة لفّات في عالمك باستخدام مكوّني تشغيل يعملان معًا. ضع `Checkpoint` على حيّز التشغيل لكل نقطة مرور. يستخدم المكوّن حدث اللعبة `OnPlayerTriggerEnter` لإبلاغ مكوّن `RaceController` واحد بمرور اللاعب المحلي. يتحقّق مكوّن التحكّم من ترتيب المرور، ويتتبّع اللفّة الحالية وأفضل زمن للّفة، ويحدّث شاشة العرض باستخدام TMP.

## إعداد المشهد (سياق العالم)

1. أنشئ التسلسل الهرمي للحلبة. أنشئ كائن GameObject جذريًا باسم `Race` في العالم، وأضف إليه `RaceController`. ثم أضف كائنات GameObject فرعية بأسماء `Checkpoint_Start` و`Checkpoint_1` و`Checkpoint_2` وهكذا، بواقع كائن لكل نقطة مرور على الحلبة. أضف إلى كائن كل نقطة مكوّن `BoxCollider` (أو مكوّن Collider بشكل هندسي بسيط آخر) مع `Is Trigger = true`، واضبط حجمه بحيث يمرّ اللاعب من خلاله. ثم أضف المكوّن `Checkpoint`. اربط `Race Controller` بالكائن الجذري واضبط `Index` على `0` لخط البداية والنهاية، ثم على `1` و`2` وهكذا بحسب ترتيب مرور اللاعبين بها خلال اللفّة.

2. أضف شاشة العرض. ضع `Canvas` بإحداثيات العالم في جذر الحلبة (أو على لوحة قربها). أضف إليه مكوّنات `TextMeshProUGUI` فرعية لعرض اللفّة والوقت وأفضل زمن للّفة، ويمكنك إضافة سطر للحالة. اربط هذه المكوّنات بالحقول `lapLabel` و`timeLabel` و`bestLabel` و`statusLabel` في `RaceController`. املأ `orderedCheckpoints` بسحب مكوّنات نقاط المرور حسب ترتيبها في السباق، بدءًا بخط البداية والنهاية، واضبط `totalLaps` (القيمة الافتراضية `3`).

3. ضع مكوّن `CCKWasmProjectDescriptor` على جذر العالم.

## نقطة المرور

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

في مكوّن تشغيل WASM، لا تتسبّب مكوّنات Collider الخاصة باللاعبين في إطلاق حدث Unity `OnTriggerEnter(Collider)`. عندما يدخل حيّز التشغيل مكوّن Collider يحمل الوسم `LocalPlayer` أو `NetworkPlayer`، يتخطّى `WasmRuntimeBehaviour` حدث Unity ويوجّه العبور إلى حدث اللعبة `OnPlayerTriggerEnter(Player)` في مكوّن التشغيل المعني. تجد التوقيع في صفحة [الأحداث](../events.md). وبما أن الحدث يصل إلى كل مكوّن تشغيل على حدة، يكفي `this.index` لإبلاغ `RaceController` بنقطة المرور التي عُبرت. ويتجاهل النص البرمجي أي عبور لم ينفّذه اللاعب المحلي.

## RaceController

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

لا يحدّث `Update` نصّ الوقت إلا عند تغيّر قيمة أجزاء المئة من الثانية الظاهرة، لتقليل عدد مرات الكتابة إلى TMP.

## آلة الحالات

```mermaid
stateDiagram-v2
  direction LR
  Idle --> Racing: checkpoint 0
  Racing --> Racing: next checkpoint
  Racing --> LapDone: checkpoint 0 again
  LapDone --> Racing: laps left
  LapDone --> Finished: last lap
```

| من | شرط الانتقال | إلى | ما يتغيّر |
| --- | --- | --- | --- |
| خمول (قيمة كلّ من `raceActive` و`raceFinished` هي false) | يعبر اللاعب نقطة المرور 0 | السباق جارٍ | `raceActive = true`، `currentLap = 1`، `expectedIndex = 1`، `lapStartTime = now` |
| السباق جارٍ | يعبر اللاعب نقطة المرور المتوقّعة (من 1 إلى N-1) | السباق جارٍ | ينتقل `expectedIndex` إلى الفهرس التالي |
| السباق جارٍ | قيمة `expectedIndex` هي 0 واللاعب يعبر نقطة المرور 0 | اكتملت اللفّة | يتحدّث `bestLapTime` إذا كان زمن هذه اللفّة أقصر |
| اكتملت اللفّة | قيمة `currentLap` أقلّ من `totalLaps` | السباق جارٍ | `currentLap++`، `lapStartTime = now`، `expectedIndex = 1` |
| اكتملت اللفّة | قيمة `currentLap` تساوي `totalLaps` | انتهى السباق | `raceFinished = true`، `raceActive = false` |

عند عبور نقطة خارج ترتيبها، تظهر رسالة في سطر الحالة (`"Missed checkpoint N -- go back!"`) وتستمرّ اللفّة. إذا أردت قواعد أشدّ، فعدّل `ReportCheckpoint` لإعادة اللفّة من البداية أو إلغاء زمنها.

## نموذج الأذونات

يرسل المضيف `OnPlayerTriggerEnter` مباشرةً إلى مكوّن التشغيل على حيّز التشغيل دون التحقّق من صلاحية الوصول. ولا تُجري `LocalPlayer.PlayerObject` هذا التحقّق أيضًا. تتطلّب الكتابة إلى نص TMP أن يكون مكوّن عرض النص في محتواك (النطاق `Self`)، وهو شرط يتحقّق في مكوّنات العرض داخل العالم.

## لماذا يجري السباق محليًا لدى كل عميل

يُستدعى `ReportCheckpoint` للاعب المحلي وحده، ويشغّل كل عميل مؤقّت السباق الخاص به دون مزامنة. بهذه الطريقة يحسم عميل اللاعب نفسه ما إذا كان قد عبر نقطة المرور، فلا تحتاج إلى معالجة مشكلات ترتيب الأحداث أو تحديد صاحب سلطة التحكّم.

إذا أردت لوحة ترتيب لعدّة لاعبين، فأرسل في اللفّة الأخيرة رسالة من نوع `Reliable` تفيد بأنك أنهيت السباق، باستخدام `WasmScripting.Networking.SendMessage`. اجمع الرسائل على كل عميل واعرضها في مكوّن نصّي آخر. تشرح صفحة [الشبكة](../networking.md) كيفية الإرسال والاستقبال.

## توسيع المثال

| الإضافة | طريقة التنفيذ |
| --- | --- |
| وضع الشبح | سجّل `LocalPlayer.CharacterController.GetPosition()` عند كل `FixedUpdate` في مخزن حلقي أثناء اللفّة التي تحقّق فيها أفضل زمن. أعد تشغيل التسجيل في المحاولة التالية باستخدام كائن GameObject شبه شفاف يمثّل الشبح. |
| العدّ التنازلي | أضف مرحلة 3-2-1-GO قبل أن تصبح قيمة `raceActive` صحيحة، بالاعتماد على فروق `Time.time`. يثبّت `LocalPlayer.CharacterController.SetImmobilized(true)` اللاعب في موقع الانطلاق حتى إشارة GO. |
| أزمنة المقاطع | سجّل `Time.time - lapStartTime` عند كل نقطة مرور واعرض الفرق عن أفضل محاولة بإشارة `+/-`. |
| زر إعادة السباق | أضف زر واجهة بإحداثيات العالم يستدعي من خلال `OnClick ()` الدالة `RaceController.ResetRace()`. |

لإعداد زر إعادة السباق، راجع [ربط UnityEvent بدالة في النص البرمجي](../events.md#script-defined-events-reachable-from-unityevent-ui-bindings) لمعرفة كيف يعالج CCK إدخال `OnClick ()` عند البناء.
