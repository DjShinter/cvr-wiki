---
title: "طرق ضبط المعاملات"
description: "كل مسار يكتب إلى معاملات Animator للشخصية الافتراضية وقت التشغيل، بما في ذلك OSC وقائمة AAS وملفات الإعدادات وتدفّقات المعاملات وبرامج تشغيل Animator والتلامس والمستشعرات وLua وWASM، وأيّها يزامن القيم."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

يمكنك الكتابة إلى معاملات الشخصية الافتراضية من مواضع عديدة، ويحدّد المسار الذي تسلكه الكتابة ما إذا كانت القيمة ستتزامن. تنتهي معظم المسارات إلى `AvatarAnimatorManager.SetParameter`، التي تتجاوز المعاملات الأساسية والخاضعة لمنحنيات الحركة وتحدّث حمولة مزامنة AAS على عميل اللاعب الذي يستخدم الشخصية. وللشخصية المحلية، تستدعيها `PlayerSetup.ChangeAnimatorParam` وتحدّث القوائم أيضًا. أما مسارات التلامس والمستشعرات وWASM فتستدعي `Animator` في Unity مباشرة، ولذلك لا يتعدّى التغيير Animator المحلي.

## مسارات الكتابة

| الآلية | كود اللعبة | المسار | هل تتزامن القيمة؟ |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)`. يقبل أعدادًا صحيحة وقيمًا عشرية ومنطقية. وتكتب الرسالة التي لا تحمل وسيطة القيمة `1.0`. وتصل القيم العشرية أيضًا إلى وحدات تتبّع الوجه. انظر [تتبّع الوجه عبر OSC](/avatars/osc-face-tracking/). | نعم |
| قائمة AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu)، `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` أو `ChangeAnimatorParam(..., MainMenu)`. | نعم |
| ملفات الإعدادات | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | تستدعي `ApplyAdvancedSettingsFileProfile` الدالة `SetParameter` لكل قيمة محفوظة. | نعم |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | يستدعي الهدف `AvatarAnimator` الدالة `ChangeAnimatorParam` على شخصية اللاعب المحلي وحدها. وتكتب سائر الأهداف إلى `Animator` في Unity أو إلى `CVRVariableBuffer` أو إلى قيمة تخص عنصرًا قابلًا للاستدعاء. انظر [تدفّقات المعاملات](/avatars/parameter-streams/). | للهدف `AvatarAnimator` فقط |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | يستدعي `AvatarAnimatorManager.SetParameter` على Animator للشخصية المحلية، ويستدعي `Animator.SetFloat` أو `SetInteger` أو `SetBool` مباشرة على أي Animator آخر. | على الشخصية المحلية |
| التلامس (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | يكتب قيمة التلامس باستخدام `Animator.SetFloat` أو `SetInteger` أو `SetBool`. | لا |
| المستشعرات (`Sensor`) | `Koneko.Sensors.Sensor` | يكتب `Distance` و`BoxDistance` ومكوّنات المسافة ذات الإشارة ومكوّنات الدوران، والقيم الخاصة بكل هدف، باستخدام `Animator.Set*`. | لا |
| Lua | `ABI_RC.API.Avatar` | تستدعي `Avatar.SetParameter` الدالة `ChangeAnimatorParam` على الشخصية المحلية، و`AvatarAnimatorManager.SetParameter` على النسخ البعيدة (يبقى التغيير محليًا). انظر [AvatarAPI](/lua/api/avatar-api#animator-parameters). | على الشخصية المحلية |
| WASM | نطاق الأسماء `WasmScripting.Bindings.UnityEngine` | تستدعي النصوص البرمجية `Animator.SetBool` أو `SetFloat` أو `SetInteger` أو `SetTrigger` من Unity على مكوّنات Animator التي تستطيع الوصول إليها. | لا |

تعني «لا» أن عملية الكتابة لا تمرّ عبر حمولة AAS. وعادةً ما يكفي ذلك للتلامس والمستشعرات، لأنها تعمل عادةً لدى كل عميل، فيحسب كل عميل قيمته محليًا.

## الدالة المركزية لتوجيه التحديثات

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

تكون قيمة `ParameterChangeSource` واحدة من `Default` أو `QuickMenu` أو `MainMenu` أو `OSC`. ولا تحدّد هذه القيمة إلا القوائم التي تُبلّغ بالتغيير، حتى لا تتلقى القائمة تحديثًا بشأن تغيير أجرته بنفسها. أما الكتابة نفسها فتمرّ دائمًا عبر `AvatarAnimatorManager.SetParameter`.

## حماية المعاملات المخصّصة للقراءة فقط

في مدير Animator، لا تكتب `SetParameter(name, value)` القيمة إلا إذا كان المعامل موجودًا وصالحًا ومتاحًا للكتابة.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

يكون المعامل للقراءة فقط إذا كان خاضعًا لمنحنى حركة أو كان واحدًا من [المعاملات الأساسية](/avatars/animator-parameters/) الـ25، التي تشمل الآن `Swimming` و`AFK` و`IsAnimatorEnabled` (كانت البنى السابقة تتيح الكتابة إليها). تكتب اللعبة المعاملات الأساسية عبر خصائص محدّدة النوع في `AvatarAnimatorManager`، مثل `MovementX = 1f`، وتتجاوز تلك الخصائص هذا الفحص.

## ما يحدث عند المزامنة

يعيد `AvatarAnimatorManager` تعريف دوال كتابة القيم العشرية والصحيحة والمنطقية. بعد الكتابة إلى Animator يطلق الأحداث `OnParameterChangedFloat` و`Int` و`Bool` (يستخدمها OSC لإرسال القيم الصادرة). وعلى عميل اللاعب الذي يستخدم الشخصية، يحدّث أيضًا خانة المعامل في حمولة AAS ويضع عليها علامة تدلّ على تغيّرها. يتخطّى هذه الخطوة للمعاملات التي لا خانات لها في تخطيط المزامنة. ويشمل ذلك المعاملات المحلية ذات البادئة `#` والمشغّلات والمعاملات التي تتجاوز الميزانية، وجميع معاملات أي شخصية لم تُفعّل فيها Advanced Avatar Settings. ولا تدخل المشغّلات في الحمولة مطلقًا. تجد تفاصيل التخطيط في [إدارة المزامنة في AAS](/avatars/aas-bookkeeping/).

:::note[Coming in public-nightly]
منذ البنية 27075534 (2026-12-02)، تتذكّر اللعبة آخر قيمة عشرية أو صحيحة أو منطقية كتبتها لكل معامل، وتتخطّى كتابة القيمة نفسها مرة أخرى دون التحقّق من القيمة الحالية في Animator. ويستمر ذلك حتى تعيد اللعبة نفسها ضبط Animator، مثلما يحدث بعد استبدال مقطع حركة. فإذا غيّر التلامس أو أحد المستشعرات أو دالة ضبط `Animator` من Lua القيمة في هذه الأثناء، فلن يكون لإعادة كتابة القيمة السابقة عبر `SetParameter` أو `ChangeAnimatorParam` أو أحد برامج تشغيل Animator أي أثر. وتُستثنى المشغّلات من هذه القاعدة، فهي تعمل عند كل كتابة.
:::

## توجيه رسائل OSC

تسجّل `OSCAvatarModule` طابورًا لكل نوع من القيم. ويبحث كل طابور عن المعامل وفق قيمة تجزئة اسمه، ثم يستدعي `ChangeAnimatorParam` مع `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

تُرسل القيم المنطقية على هيئة `1` أو `0`. إذا كنت تكتب تعديلًا للعبة وتريد مراقبة عمليات الكتابة الواردة عبر OSC، فاستخدم دوال ردّ النداء الساكنة `OnIncomingAvatarFloatOSCParameter` و`OnIncomingAvatarIntOSCParameter` و`OnIncomingAvatarBoolOSCParameter` و`OnIncomingAvatarNullOSCParameter`.
