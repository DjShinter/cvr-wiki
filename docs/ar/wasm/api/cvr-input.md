---
title: إدخال CVR
description: "يقرأ CVR.CVRInput حركة اللاعب المحلي ونظره وأزراره في نصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات، ويتيح لنص العالم استبدال المدخلات."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

تتيح واجهة `CVR.CVRInput` للنص البرمجي قراءة مدخلات اللاعب الذي يستخدم هذا الحاسوب، ومنها الحركة والنظر والتفاعل والقبضة والقفز والركض، إلى جانب قيم إطار الإدخال السابق. تتاح القراءة في نصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات دون كلفة إضافية، إذ تمرّر اللعبة القيم إلى النص البرمجي مرة واحدة في كل إطار إدخال. ويمكن لنص العالم استبدال المدخلات أيضًا.

## اللاعب الذي تُقرأ مدخلاته [#whose-input-you-read]

تعرض `CVRInput` دائمًا مدخلات اللاعب الذي يستخدم الحاسوب المحلي. يعمل نص العنصر القابل للاستدعاء أو الأفاتار على كل عميل حمّل العنصر أو الأفاتار ويسمح بتشغيل نصوصه البرمجية، فتقرأ كل نسخة مدخلات اللاعب المحلي لديها. لذلك يلزم تحديد النسخة التي ينبغي أن تستجيب للمدخلات قبل التعامل معها، إذ لا تُقرأ بالضرورة مدخلات اللاعب الذي استدعى العنصر أو يستخدم الأفاتار.

| موضع النص البرمجي | اللاعب المطلوب الاستجابة له وحده | طريقة التحقّق |
| --- | --- | --- |
| عنصر قابل للاستدعاء | اللاعب الذي استدعى العنصر | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| أفاتار | اللاعب الذي يستخدم الأفاتار | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| عالم | كل لاعب على عميله المحلي | لا يلزم التحقّق |

يعدّ النص التالي نقرات الزناد في عنصر قابل للاستدعاء لدى اللاعب الذي استدعاه وحده.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## تعيينات الأزرار [#which-button-is-which]

| الحقل والزر | وضع سطح المكتب | الواقع الافتراضي |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | زر الفأرة الأيسر (Interact) | زناد وحدة التحكّم اليمنى |
| `GripRight`, `CVRButton.GripRight` | زر الفأرة الأيمن (Grab) | زر القبضة في وحدة التحكّم اليمنى |
| `InteractLeft`, `GripLeft` | لا تتحكّم فيهما الفأرة | الزناد وزر القبضة في وحدة التحكّم اليسرى |
| `CVRButton.Jump` | مفتاح Space | الزر المعيّن للقفز في وحدة التحكّم |
| `CVRButton.Sprint` | مفتاح Shift | الزر المعيّن للركض في وحدة التحكّم |
| `Movement` | مفاتيح الحركة | عصا الحركة |
| `Look` | حركة الفأرة | عصا الدوران |

تكون قيم التفاعل والقبضة `0` أو `1` في وضع سطح المكتب، بينما تتدرّج بين 0 و1 في الواقع الافتراضي. يبيّن عمود سطح المكتب تعيينات لوحة المفاتيح والفأرة الثابتة في اللعبة، إذ لا تتيح نسخة اللعبة الحالية تغييرها. عند ضبط خيار Keyboard Sprint Mode على Always، يظلّ إجراء Sprint مفعّلًا، ولذلك قد تشير قيمة `CVRButton.Sprint` إلى استمرار الضغط دون الضغط على Shift. ولا تتضمّن `CVRInput` حالة تدلّ على فتح قائمة أو كتابة نص. يوضّح [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md) كيفية منع العنصر من الاستجابة للنقرات الموجّهة إلى القوائم.

## قراءة المدخلات [#reading]

تأتي القيم من أحدث إطار إدخال، فتكون محدّثة عند تنفيذ `Update` والأحداث التي تليه.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| القيمة الحالية | إطار الإدخال السابق | الفرق |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## ملاحظات على سلوك الوحدة 0.0.86 [#caveats-in-module-0086]

يختلف سلوك دوال الأزرار المساعدة وخصائص الفروق في الإصدار 0.0.86 من وحدة WASM في CCK عمّا توحي به أسماؤها.

| العضو | القيمة التي يعيدها فعليًا |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | `true` طوال بقاء الزر مضغوطًا، بما في ذلك الإطارات التي تلي إطار الضغط الأول |
| `bool WasButtonDown(CVRButton button)` | `true` إذا كان الزر مضغوطًا في إطار الإدخال السابق |
| `bool WasPressedThisFrame(CVRButton button)` | `true` عند تغيّر حالة الزر في هذا الإطار، سواء عند الضغط عليه أو إفلاته |
| `bool WasReleasedThisFrame(CVRButton button)` | القيمة نفسها التي تعيدها `WasPressedThisFrame` |
| `MovementDelta` و`LookDelta` و`InteractRightDelta` وبقية الفروق | القيمة السابقة مطروحًا منها القيمة الحالية، فتكون الإشارة معاكسة لإشارة الفرق المعتاد |

يمكن رصد الضغط على الزر وإفلاته بمقارنة حالته الحالية بحالته السابقة.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## الأزرار [#buttons]

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

## استبدال المدخلات (نصوص العوالم) [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

تحلّ القيم المضبوطة محلّ مدخلات اللاعب الفعلية في إطار الإدخال المعني، وتشمل الحركة والنظر والقفز والركض وقيم التفاعل والقبضة. ويخضع الاستبدال لثلاثة شروط. يجب أن يكون النص البرمجي تابعًا لعالم، وأن يعرّف مكوّن تشغيل واحد على الأقل من مكوّنات العالم الحدث `OnInputReady`، وأن تُضبط القيم داخل `OnInputReady` نفسه، لأن اللعبة تكتب المدخلات الجديدة قبل كل استدعاء للحدث ولا تأخذ بالقيم البديلة إلا بعده مباشرةً. تُصرّف دوال الضبط في العناصر القابلة للاستدعاء والأفاتارات، لكنها لا تغيّر إلا نسخة القيم الخاصة بالنص البرمجي دون أن تصل إلى اللعبة.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

تحوّل اللعبة تغيّرات حالة زرّي التفاعل والقبضة إلى عمليات ضغط وإفلات. لذا يؤدّي فرض حالة الضغط في إطار ثم إلغاؤها في الإطار التالي إلى نقرة.

## OnInputReady [#oninputready]

يُنفّذ `void OnInputReady()` مرة واحدة في كل إطار إدخال لكل مكوّن تشغيل مفعّل يعرّفه، في جميع نصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات العاملة لدى العميل. ولذلك فهو حدث متكرّر رغم ما قد يوحي به اسمه من أنه مخصّص للتهيئة. يُنفّذ أثناء تحديث اللعبة للمدخلات ويخضع للميزانية الزمنية نفسها التي تخضع لها الأحداث الأخرى (راجع [الحدود](../limits.md))، لذا يُفضّل أن يكون تنفيذه قصيرًا.

## CVRInputStruct [#cvrinputstruct]

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

تصف هذه البنية شكل بيانات إطار إدخال واحد. وتكفي عادةً قراءة خصائص `CVRInput` مباشرةً.

## صفحات ذات صلة [#related]

تتناول صفحة [الأحداث](../events.md) الحدث `OnInputReady` مع بقية الأحداث. لتغيير فيزياء الحركة بدلًا من المدخلات، تتاح واجهة [LocalPlayer.CharacterController](character-controller.md). يعمل `UnityEngine.Input` في نصوص العوالم فقط، وترد التفاصيل في صفحة [الواجهات المربوطة من UnityEngine](unity-surface.md#input).
