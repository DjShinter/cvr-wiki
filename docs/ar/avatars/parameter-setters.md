---
title: "طرق ضبط المعاملات"
description: "مسارات الكتابة إلى معاملات Animator للأفاتار وقت التشغيل عبر OSC وقائمة AAS وملفات الإعدادات وتدفّقات المعاملات وبرامج تشغيل Animator والتلامس والمستشعرات وLua وWASM، وبيان المسارات التي تزامن القيم."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

تتعدّد طرق ضبط معاملات الأفاتار، وتتوقّف مزامنة القيمة على مسار الكتابة. وتستدعي معظم المسارات الدالة `AvatarAnimatorManager.SetParameter`، التي تستبعد المعاملات الأساسية والخاضعة لمنحنيات الحركة وتحدّث حمولة بيانات مزامنة AAS لدى عميل اللاعب الذي يستخدم الأفاتار. وفي الأفاتار المحلي تستدعيها الدالة `PlayerSetup.ChangeAnimatorParam`، التي تتولّى أيضًا تحديث القوائم. أمّا مسارات التلامس والمستشعرات وWASM فتستدعي دوال مكوّن `Animator` في Unity مباشرة، فيقتصر أثر الكتابة على المكوّن لدى العميل المحلي.

## مسارات الكتابة [#mechanisms]

| الآلية | كود اللعبة | المسار | هل تتزامن القيمة؟ |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. يقبل أعدادًا صحيحة وقيمًا عشرية ومنطقية. وتكتب الرسالة التي لا تحمل وسيطة القيمة `1.0`. وتصل القيم العشرية أيضًا إلى وحدات تتبّع الوجه. انظر [تتبّع الوجه عبر OSC](/avatars/osc-face-tracking/). | نعم |
| قائمة AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu)، `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` أو `ChangeAnimatorParam(..., MainMenu)`. | نعم |
| ملفات الإعدادات | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | تستدعي `ApplyAdvancedSettingsFileProfile` الدالة `SetParameter` لكل قيمة محفوظة. | نعم |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | يستدعي الهدف `AvatarAnimator` الدالة `ChangeAnimatorParam` على شخصية اللاعب المحلي وحدها. وتكتب سائر الأهداف إلى `Animator` في Unity أو إلى `CVRVariableBuffer` أو إلى قيمة تخص عنصرًا قابلًا للاستدعاء. انظر [تدفّقات المعاملات](/avatars/parameter-streams/). | للهدف `AvatarAnimator` فقط |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | يستدعي `AvatarAnimatorManager.SetParameter` على Animator للشخصية المحلية، ويستدعي `Animator.SetFloat` أو `SetInteger` أو `SetBool` مباشرة على أي Animator آخر. | على الشخصية المحلية |
| [سلوك الحالة Animator Driver](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | في مكوّن Animator الرئيسي للأفاتار المحلي، تستدعي مهام الدخول والخروج `PlayerSetup.ChangeAnimatorParam` عبر المسار نفسه الذي تستخدمه القائمة. وفي النسخ البعيدة والعناصر القابلة للاستدعاء ومكوّنات Animator في العالم، يكتب السلوك القيمة مباشرة في المكوّن. | تتزامن في مكوّن Animator الرئيسي للأفاتار المحلي، وتبقى محلية لكل عميل في سائر الحالات. |
| التلامس (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | يكتب قيمة التلامس باستخدام `Animator.SetFloat` أو `SetInteger` أو `SetBool`. | لا |
| المستشعرات (`Sensor`) | `Koneko.Sensors.Sensor` | يكتب `Distance` و`BoxDistance` ومكوّنات المسافة ذات الإشارة ومكوّنات الدوران، والقيم الخاصة بكل هدف، باستخدام `Animator.Set*`. | لا |
| Lua | `ABI_RC.API.Avatar` | تستدعي `Avatar.SetParameter` الدالة `ChangeAnimatorParam` على الشخصية المحلية، و`AvatarAnimatorManager.SetParameter` على النسخ البعيدة (يبقى التغيير محليًا). انظر [AvatarAPI](/lua/api/avatar-api#animator-parameters). | على الشخصية المحلية |
| WASM | نطاق الأسماء `WasmScripting.Bindings.UnityEngine` | تستدعي النصوص البرمجية `Animator.SetBool` أو `SetFloat` أو `SetInteger` أو `SetTrigger` من Unity على مكوّنات Animator التي تستطيع الوصول إليها. | لا |

تشير «لا» في الجدول إلى أن كتابة القيمة لا تحدّث حمولة بيانات AAS. ويكفي ذلك عادةً للتلامس والمستشعرات، إذ تجري العادة أن تعمل مكوّناتها لدى جميع العملاء، فيحسب كلّ عميل قيمته محليًا.

## توجيه تحديثات المعاملات إلى القوائم [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

تقتصر وظيفة `ParameterChangeSource`، بقيمها `Default` و`QuickMenu` و`MainMenu` و`OSC`، على تحديد القوائم التي يصلها إشعار التغيير كي لا يُرسل التحديث إلى القائمة التي صدر عنها. وتتمّ الكتابة نفسها دائمًا عبر `AvatarAnimatorManager.SetParameter`.

## حماية المعاملات المقيّدة بالقراءة فقط [#read-only-protection]

لا تكتب الدالة `SetParameter(name, value)` في مدير Animator إلا إلى معامل موجود وصالح ومتاح للكتابة.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

يصبح المعامل للقراءة فقط إذا تحكّم فيه منحنى حركة أو كان من بين [المعاملات الأساسية](/avatars/animator-parameters/) الخمسة والعشرين، التي باتت تضمّ `Swimming` و`AFK` و`IsAnimatorEnabled` بعدما كانت النسخ السابقة تتيح الكتابة إليها. وتكتب اللعبة المعاملات الأساسية عبر خصائص محدّدة النوع في `AvatarAnimatorManager`، كما في `MovementX = 1f`، وتتجاوز هذه الخصائص فحص قابلية الكتابة.

## تحديث حمولة بيانات المزامنة [#sync-side-effects]

يعيد `AvatarAnimatorManager` تعريف دوال كتابة الأعداد ذات الفاصلة العائمة والأعداد الصحيحة والقيم المنطقية. فبعد أن يكتب القيمة في مكوّن Animator، يطلق الأحداث `OnParameterChangedFloat` و`Int` و`Bool`، التي يستخدمها نظام OSC لإرسال القيم. ويحدّث أيضًا خانة المعامل في حمولة بيانات AAS لدى عميل اللاعب الذي يستخدم الأفاتار ويؤشّر إلى تغيّرها. ويقتصر تحديث الحمولة على المعاملات التي لها خانة في تخطيط المزامنة، فتُستثنى المعاملات المحلية ذات البادئة `#` والمعاملات التي تتجاوز الميزانية وجميع معاملات الأفاتار الذي لا تكون فيه Advanced Avatar Settings مفعّلة. ولا تُكتب معاملات الإطلاق في الحمولة في أيّ حال. وترد تفاصيل التخطيط في [إدارة المزامنة في AAS](/avatars/aas-bookkeeping/).

## تجاوز القيم المكرّرة [#repeated-values-are-skipped]

تحتفظ اللعبة بآخر قيمة كتبتها لكل معامل من نوع Float أو Int أو Bool، وتتجاوز أي محاولة لكتابة القيمة نفسها من غير فحص القيمة الحالية في Animator، إلى أن تعيد اللعبة نفسها ضبط المكوّن، كما يحدث بعد استبدال مقطع حركة. وعند تجاوز الكتابة، لا تطلق اللعبة حدث تغيير ولا تعدّل حمولة AAS. فإذا غيّر أحد مكوّنات التلامس أو المستشعرات أو دالة ضبط `Animator` من Lua القيمة في الأثناء، فلن تؤثّر إعادة كتابة القيمة السابقة عبر `SetParameter` أو `ChangeAnimatorParam` أو أحد برامج تشغيل Animator. وتُستثنى معاملات الإطلاق، إذ تُطلَق عند كل كتابة. قبل 2026.4.0، كانت كل عملية كتابة تصل إلى Animator.

## توجيه رسائل OSC [#osc-dispatch]

تسجّل وحدة `OSCAvatarModule` طابورًا مستقلًا لكلّ نوع من القيم. وعند معالجة قيمة في أيّ من هذه الطوابير، يبحث معالج الطابور عن المعامل المطابق لقيمة تجزئة اسمه، ثم يستدعي `ChangeAnimatorParam` مع `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

تُرسل القيم المنطقية في صورة `1` أو `0`. وتتيح دوال الاستدعاء الراجع الساكنة `OnIncomingAvatarFloatOSCParameter` و`OnIncomingAvatarIntOSCParameter` و`OnIncomingAvatarBoolOSCParameter` و`OnIncomingAvatarNullOSCParameter` لتعديلات اللعبة مراقبة عمليات الكتابة الواردة عبر OSC.
