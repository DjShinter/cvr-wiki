---
title: إدخال CVR
description: "قراءة حركة اللاعب المحلي واتجاه نظره وحالة الأزرار عبر CVR.CVRInput في أي نص برمجي، مع إمكان استبدال المدخلات في نصوص العوالم."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

تتيح واجهة `CVR.CVRInput` لنصوص العوالم والعناصر القابلة للاستدعاء والأفاتارات قراءة مدخلات اللاعب المحلي، بما فيها الحركة واتجاه النظر وقيم التفاعل والقبضة وحالة الأزرار، إلى جانب قيم إطار الإدخال السابق والفروق بين الإطارين. وتتيح دوال `Set*` لنصوص العوالم استبدال تلك المدخلات، لكن اللعبة لا تأخذ بالقيم البديلة إلا من الآلة الافتراضية للعالم، وبشرط أن يعرّف العالم `OnInputReady`.

ينسخ المضيف بنية `CVRInputStruct` إلى ذاكرة الوحدة في كل إطار إدخال، فتُقرأ القيم مباشرةً من الذاكرة من دون استدعاء أي دالة مضيف أو تحمّل كلفة الاستدعاء.

## آلية العمل [#how-it-works]

في كل إطار، ينشئ `CVRInputModuleWasm` في اللعبة بنية `CVRInputStruct` من القيم التي يوفّرها مدير المدخلات أثناء تنفيذ `Update_Interaction`، ثم يطلق الحدث `OnInputReady`، فتتولّى كل آلة افتراضية من نوع `WasmVM` معالجته عبر `CallOnInputReady` وفق التسلسل الآتي.

1. تستدعي الآلة الافتراضية عند التهيئة الدالة `CVR_Input_GetInputPointer()` التي يصدّرها الضيف، وذلك مرة واحدة لتحديد موضع حالة المدخلات في ذاكرته.
2. في كل إطار إدخال، ما دامت الآلة الافتراضية تعمل وفيها مكوّنات تشغيل نشطة، ينقل المضيف محتويات البنية الحالية إلى الخانة التي تليها مباشرةً ليحفظها بوصفها قيم الإطار السابق، ثم يكتب البنية الجديدة في الخانة الحالية.
3. إذا عرّفت مكوّنات التشغيل في الآلة الافتراضية الحدث `OnInputReady`، استدعى المضيف `CVR_WasmBehaviour_OnInputReady` لكل مكوّن تشغيل نشط.
4. بعد الاستدعاء، يعيد المضيف قراءة البنية من الآلة الافتراضية للعالم وحدها (`ScriptContext.RunningInWorld`) ويسندها إلى `CVRInputModuleWasm.Instance.Input`. ثم تكتب وحدة الإدخال تلك القيم في مدير المدخلات، فتحدّد القيم البديلة حركة اللاعب وأفعاله في اللعبة.

تقتصر معالجة الحدث في الآلات الافتراضية للعناصر القابلة للاستدعاء والأفاتارات على الخطوات من 1 إلى 3، ولذلك تبقى أي قيم تكتبها النصوص البرمجية في ذاكرة آلتها الافتراضية من دون أن تصل إلى اللعبة. وتظلّ قراءة المدخلات متاحة، ومنها تقرأ نصوص العناصر القابلة للاستدعاء نقرات الفأرة، إذ لا ربط لـ `UnityEngine.Input` في هذه العناصر، وتعيد استدعاءاته فيها دائمًا `0` أو `false`.

## تعيينات الأزرار [#which-button-is-which]

| الحقل وبتّ الزر | وضع سطح المكتب (تعيينات الأزرار الافتراضية) | الواقع الافتراضي |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | زر الفأرة الأيسر (الإجراء Interact) | زناد وحدة التحكّم اليمنى |
| `GripRight`, `CVRButton.GripRight` | زر الفأرة الأيمن (الإجراء Grab) | زر الإمساك في وحدة التحكّم اليمنى |
| `InteractLeft`, `GripLeft` | لا تتحكّم فيهما الفأرة | الزناد وزر الإمساك في وحدة التحكّم اليسرى |

في وضع سطح المكتب، يكتب `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse` في حقلي التفاعل والقبضة لدى مدير المدخلات القيم الواردة من الإجراءين `Interact` و`Grab` في `DesktopControls`، المرتبطين على الترتيب بزرّي `<Mouse>/leftButton` و`<Mouse>/rightButton`. وترد هذه التعريفات كلّها في `Assembly-CSharp.dll`. لكل حقل إحدى القيمتين `0` أو `1` في وضع سطح المكتب، أما في الواقع الافتراضي فتتدرّج القيم مع مقدار الضغط على الزر.

لا يتضمّن `CVRInput` مؤشّر حالة يدلّ على فتح قائمة أو إدخال نص، ولم يتأكّد ما إذا كانت اللعبة تصفّر قيم التفاعل والقبضة حين يكون التركيز على قائمة. ويوضّح [دليل برمجة العناصر القابلة للاستدعاء](../prop-scripting.md#read-clicks-on-desktop-and-in-vr) طريقة التعامل مع الحالات التي يلزم فيها أن يتجاهل النص البرمجي النقرات الموجّهة إلى القائمة.

## قراءة المدخلات [#reading]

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

تُقرأ القيم من أحدث إطار إدخال، فتكون محدّثة عند تنفيذ `Update` وعند معالجة الأحداث التي تليه.

## سلوك الدوال في الوحدة 0.0.86 [#caveats-in-module-0086]

يختلف سلوك الدوال المساعدة في الإصدار 0.0.86 من وحدة WASM في CCK عمّا توحي به أسماؤها، وترد قيمها الفعلية في الجدول.

| العضو | القيمة التي يعيدها فعليًا |
| --- | --- |
| `GetButtonDown(b)` | `true` طوال بقاء الزر مضغوطًا، بما في ذلك الإطارات التي تلي إطار الضغط الأول |
| `WasButtonDown(b)` | `true` إذا كان الزر مضغوطًا في إطار الإدخال السابق |
| `WasPressedThisFrame(b)` | `true` إذا تغيّرت حالة الزر في هذا الإطار، سواء ضغطته أم أفلتّه |
| `WasReleasedThisFrame(b)` | القيمة نفسها التي تعيدها `WasPressedThisFrame(b)` |
| `MovementDelta` و`LookDelta` و`InteractRightDelta` وبقية الفروق | قيمة الإطار السابق مطروحًا منها قيمة الإطار الحالي، فتكون الإشارة معاكسة لإشارة الفرق المعتاد |

يتبيّن الضغط على الزر أو إفلاته بمقارنة حالته في إطار الإدخال الحالي بحالته في الإطار السابق، كما في المثال التالي.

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

تطابق هذه القيم قيم تعداد `CVRButton` في اللعبة.

## استبدال المدخلات (نصوص العوالم) [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

تعدّل دوال الضبط البنية في ذاكرة الضيف. ولا تصل القيم البديلة إلى اللعبة إلا إذا نُفّذ النص البرمجي في الآلة الافتراضية للعالم وعرّف مكوّن تشغيل واحد على الأقل `OnInputReady`، لأن المضيف لا يعيد قراءة البنية إلا بعد إرسال هذا الحدث.

يجب أيضًا ضبط القيم داخل `OnInputReady`، إذ يستبدل المضيف محتويات البنية بالمدخلات الجديدة قبل كل إرسال للحدث، فتضيع عند إطار الإدخال التالي أي قيمة ضُبطت في `Update`.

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

تستدلّ وحدة الإدخال على الضغط أو الإفلات من تغيّر حالة زرّ التفاعل أو القبضة. فإذا جعل النص البرمجي الزر في حالة الضغط لإطار واحد ثم ألغى هذه الحالة في الإطار التالي، سجّلت الوحدة ضغطةً ثم إفلاتًا.

## OnInputReady [#oninputready]

على الرغم من اسمها، تُستدعى `void OnInputReady()` في كل إطار إدخال، مرة واحدة لكل مكوّن تشغيل يعرّفها في أي آلة افتراضية، ولا تقتصر على التهيئة. ويُفضّل أن يكون تنفيذها قصيرًا، إذ يجري أثناء تحديث المدخلات ويخضع لميزانية الحوسبة نفسها المخصّصة لكل استدعاء من استدعاءات الأحداث الأخرى، كما توضّح صفحة [الحدود](../limits.md).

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

تبيّن البنية ترتيب الحقول التي ينسخها المضيف إلى ذاكرة الضيف، حيث تأتي نسخة إطار الإدخال السابق بعد النسخة الحالية مباشرةً. وتُقرأ المدخلات عادةً من خصائص `CVRInput` من دون الرجوع إلى البنية نفسها.

## صفحات ذات صلة [#related]

تشرح صفحة [الأحداث](../events.md) متى يُرسَل `OnInputReady` وكيف، وتوضّح صفحة [LocalPlayer.CharacterController](character-controller.md) طريقة تغيير فيزياء الحركة نفسها. وتبيّن صفحة [الأنواع والأعضاء المربوطة](bindings-surface.mdx) أن ربط `UnityEngine.Input` يقتصر على نصوص العوالم.
