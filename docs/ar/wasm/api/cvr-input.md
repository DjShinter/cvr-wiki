---
title: إدخال CVR
description: "يتيح لك CVR.CVRInput قراءة حركة اللاعب المحلي واتجاه نظره وحالة أزراره من أي نص برمجي، واستبدال مدخلاته من نص برمجي للعالم."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

استخدم `CVR.CVRInput` لقراءة مدخلات اللاعب المحلي، من الحركة والنظر إلى التفاعل والإمساك وحالة الأزرار. ويمكنك أيضًا قراءة قيم الإطار السابق والفروق بين الإطارين. تعمل القراءة في العوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية. يمكنك استبدال المدخلات بدوال `Set*`، ولا تصل القيم البديلة إلى اللعبة إلا من آلة العالم الافتراضية، وفقط حين يعرّف العالم `OnInputReady`.

تتم القراءة مباشرةً من ذاكرة وحدتك دون استدعاء أي دالة مضيف. ينسخ المضيف بنية `CVRInputStruct` إلى تلك الذاكرة في كل إطار إدخال، فلا تترتّب على القراءة كلفة استدعاء.

## آلية العمل

في كل إطار، يبني `CVRInputModuleWasm` في اللعبة بنية `CVRInputStruct` من بيانات مدير المدخلات داخل `Update_Interaction`، ثم يطلق الحدث `OnInputReady`. تعالج كل آلة `WasmVM` الحدث داخل `CallOnInputReady` وفق الخطوات الآتية.

1. عند التهيئة، تستدعي الآلة الافتراضية الدالة التي يصدّرها الضيف `CVR_Input_GetInputPointer()` مرة واحدة لتعرف أين يحفظ الضيف حالة المدخلات.
2. في كل إطار إدخال، إذا كانت الآلة الافتراضية تعمل وفيها مكوّنات تشغيل نشطة، ينقل المضيف البنية السابقة إلى خانتها بعد البنية الحالية مباشرةً، ثم يكتب البنية الجديدة.
3. إذا عرّفت مكوّنات التشغيل في الآلة الافتراضية `OnInputReady`، يستدعي المضيف `CVR_WasmBehaviour_OnInputReady` لكل مكوّنات التشغيل النشطة.
4. بعد الاستدعاء، يقرأ المضيف البنية مجددًا من آلة العالم الافتراضية وحدها (`ScriptContext.RunningInWorld`) ويسندها إلى `CVRInputModuleWasm.Instance.Input`. تكتب الوحدة تلك القيم في مدير المدخلات، فيتحرّك اللاعب وفق القيم التي ضبطتها.

تنفّذ الآلات الافتراضية للعناصر القابلة للاستدعاء والشخصيات الافتراضية الخطوات من 1 إلى 3 فقط، فيبقى ما تكتبه في ذاكرتها ولا يصل إلى اللعبة. تظلّ القراءة متاحة، وهي طريقة قراءة النقرات في نصوص العناصر القابلة للاستدعاء، إذ يخلو هذا النوع من المحتوى من ربط `UnityEngine.Input` وتعيد استدعاءاته فيه دائمًا `0` أو `false`.

## الأزرار وما يقابلها

| الحقل وبتّ الزر | وضع سطح المكتب (تعيينات الأزرار الافتراضية) | الواقع الافتراضي |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | زر الفأرة الأيسر (الإجراء Interact) | زناد وحدة التحكّم اليمنى |
| `GripRight`, `CVRButton.GripRight` | زر الفأرة الأيمن (الإجراء Grab) | زر الإمساك في وحدة التحكّم اليمنى |
| `InteractLeft`, `GripLeft` | لا تتحكّم فيهما الفأرة | الزناد وزر الإمساك في وحدة التحكّم اليسرى |

يحدّد `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` تعيينات وضع سطح المكتب. فهو يملأ حقلي التفاعل والإمساك في مدير المدخلات من الإجراءين `Interact` و`Grab` في `DesktopControls`، المعيّنين إلى `<Mouse>/leftButton` و`<Mouse>/rightButton` على الترتيب. تجد هذه الرموز كلها في `Assembly-CSharp.dll`. في وضع سطح المكتب، تكون كل قيمة `0` أو `1`، وفي الواقع الافتراضي تكون القيم متدرّجة.

لا يحمل `CVRInput` حالة تشير إلى فتح قائمة أو إلى الكتابة، ولم يُتحقّق مما إذا كانت اللعبة تصفّر قيم التفاعل والإمساك عندما يكون التركيز على قائمة. إذا احتجت إلى تجاهل النقرات الموجّهة إلى قائمة في نص برمجي لعنصر قابل للاستدعاء، فراجع [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md#read-clicks-on-desktop-and-in-vr).

## قراءة المدخلات

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| القيمة الحالية | قيمة الإطار السابق | الفرق |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

تأتي القيم من أحدث إطار إدخال، لذا تجدها محدّثة داخل `Update` والأحداث اللاحقة.

## سلوك الدوال في الوحدة 0.0.86

قد توحي أسماء الدوال المساعدة في وحدة WASM 0.0.86 من CCK بسلوك مختلف عما تفعله. يبيّن الجدول ما تعيده فعليًا.

| العضو | القيمة التي يعيدها فعليًا |
| --- | --- |
| `GetButtonDown(b)` | `true` طوال بقاء الزر مضغوطًا، بما في ذلك الإطارات التي تلي إطار الضغط الأول |
| `WasButtonDown(b)` | `true` إذا كان الزر مضغوطًا في إطار الإدخال السابق |
| `WasPressedThisFrame(b)` | `true` إذا تغيّرت حالة الزر في هذا الإطار، سواء ضغطته أم أفلتّه |
| `WasReleasedThisFrame(b)` | القيمة نفسها التي تعيدها `WasPressedThisFrame(b)` |
| `MovementDelta` و`LookDelta` و`InteractRightDelta` وبقية الفروق | قيمة الإطار السابق مطروحًا منها قيمة الإطار الحالي، فتكون الإشارة معاكسة لإشارة الفرق المعتاد |

لاكتشاف لحظتي الضغط والإفلات، قارن حالة الزر في الإطارين كما يلي.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## الأزرار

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

يستخدم تعداد `CVRButton` في اللعبة القيم نفسها.

## استبدال المدخلات (نصوص العوالم)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

تكتب دوال الضبط في البنية الموجودة في ذاكرة الضيف. لكي تستخدم اللعبة القيم الجديدة، شغّل النص البرمجي في آلة العالم الافتراضية وعرّف `OnInputReady` في مكوّن تشغيل واحد على الأقل، لأن المضيف يقرأ البنية بعد إرسال ذلك الحدث فقط.

اضبط القيم داخل `OnInputReady` أيضًا. يكتب المضيف المدخلات الجديدة فوق البنية قبل كل إرسال للحدث، فتُمحى أي قيمة تضبطها في `Update` عند وصول إطار الإدخال التالي.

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

تستنتج وحدة الإدخال ضغط زري التفاعل والإمساك وإفلاتهما من تغيّر حالتهما. فإذا جعلت الزر مضغوطًا في إطار وغير مضغوط في الإطار التالي، سجّلت الوحدة ضغطة ثم إفلاتًا.

## OnInputReady

تُستدعى `void OnInputReady()` مرة في كل إطار إدخال لكل مكوّن تشغيل يعرّفها في أي آلة افتراضية. فهي تتكرّر طوال التشغيل ولا تقتصر على التهيئة. أبقِ تنفيذها قصيرًا، فهي تعمل أثناء تحديث المدخلات وتخضع لميزانية الحوسبة نفسها المخصّصة لكل استدعاء في الأحداث الأخرى (راجع [الحدود](../limits.md)).

## CVRInputStruct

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

هذه هي البنية التي ينسخها المضيف إلى ذاكرة الضيف، وتليها نسخة الإطار السابق مباشرةً. في العادة، اقرأ المدخلات من خصائص `CVRInput` بدلًا من قراءة البنية مباشرةً.

## صفحات ذات صلة

تشرح صفحة [الأحداث](../events.md) الحدث `OnInputReady` وكيفية إرساله. لتغيير فيزياء الحركة نفسها، استخدم [LocalPlayer.CharacterController](character-controller.md). وتبيّن صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) أن ربط `UnityEngine.Input` يقتصر على نصوص العوالم.
