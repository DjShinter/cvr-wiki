---
title: "سلوكيات الحالات"
description: "سلوكيات StateMachineBehaviour التي يوفّرها CCK لحالات Animator، وهي Animator Driver وBodyControl وStateMachineCallbackSender، والقواعد المشتركة بينها."
tags: [cck, animator, state-behaviours]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "fb239cfa2177"
---

سلوكيات الحالات نصوص برمجية تُضاف إلى حالة أو آلة حالات فرعية في Animator Controller عوضًا عن إضافتها إلى GameObject. وتعمل عند دخول Animator إلى الحالة أو خروجه منها، فتناسب العمليات التي يلزم تنفيذها مرة واحدة لكل انتقال.

لإضافة سلوك، يُفتح المتحكّم في نافذة Animator في Unity، ثم تُحدّد الحالة ويُختار Add Behaviour في Inspector. ويسري السلوك المضاف إلى آلة حالات فرعية على جميع الحالات داخلها.

## سلوكيات CCK [#behaviours-in-the-cck]

يوفّر CCK ثلاثة سلوكيات للحالات، تندرج كلّها ضمن مساحة الأسماء `ABI.CCK.Components` وتُصرّف في `Assembly-CSharp.dll`.

| السلوك | الوظيفة | الأفاتارات | العناصر القابلة للاستدعاء | العوالم |
| --- | --- | --- | --- | --- |
| [Animator Driver](/cck/state-behaviours/animator-driver) | يضبط معاملات Animator أو ينسخها أو يولّد قيمها عشوائيًا أو يحسبها عند الدخول والخروج. | نعم | نعم | نعم |
| [BodyControl](/cck/state-behaviours/body-control) | يفعّل أو يعطّل الحركيات العكسية للرأس والحوض والذراعين والساقين والمشي لدى اللاعب المحلي. | للاعب الذي يستخدم الأفاتار فقط | لا | لا |
| [StateMachineCallbackSender](/cck/state-behaviours/state-machine-callback-sender) | يمرّر أحداث الدخول والخروج إلى CVR Interactable أو نص Lua. | مستقبِلات Lua | نعم | نعم |

يختلف سلوك الحالة Animator Driver عن مكوّن [CVR Animator Driver](/cck/components/cvr-animator-driver). يُضاف المكوّن إلى GameObject وينسخ في كل إطار 16 خانة متحركة من قيم الفاصلة العائمة إلى مكوّنات Animator أخرى. أمّا السلوك فيُضاف إلى إحدى حالات Animator وينفّذ قائمة مهام المعاملات مرة عند الدخول ومرة عند الخروج.

## دخول الحالة والخروج منها [#enter-and-exit]

تستخدم اللعبة استدعاءَي Unity المعتادين `OnStateEnter` و`OnStateExit`. تستدعي Unity الدخول عند بدء الانتقال إلى الحالة الجديدة، والخروج عند انتهاء الانتقال من الحالة السابقة. ولهذا يكون استدعاء الدخول قد وقع أثناء الانتقال بينما لم يقع استدعاء الخروج بعد، وهو ترتيب يؤثّر في النتيجة إذا كتبت الحالتان إلى المعامل نفسه.

## نوع Animator [#which-animator-is-running]

يحدّد Animator Driver وStateMachineCallbackSender نوع Animator المرتبط بهما عند أول تشغيل، ويجريان الفحوص بالترتيب نفسه.

| النوع | معيار التحديد |
| --- | --- |
| الأفاتار المحلي | مكوّن Animator الرئيسي لأفاتار اللاعب المحلي. |
| أفاتار بعيد | مكوّن Animator الرئيسي لأفاتار لاعب آخر على العميل المحلي. |
| عنصر قابل للاستدعاء | مكوّن Animator في أي موضع تابع لـ `CVRSpawnable`. |
| غير ذلك | مكوّنات Animator في العالم، والمكوّنات الفرعية على أي أفاتار. |

يقتصر أثر Local Only على الأفاتارات البعيدة والعناصر القابلة للاستدعاء. ففي حالة الأفاتار، لا يعمل السلوك إلا لدى اللاعب الذي يستخدمه، وفي حالة العنصر لا يعمل إلا لدى اللاعب الذي استدعاه. ويتجاهل السلوك Local Only مع سائر مكوّنات Animator، بما فيها مكوّنات العالم والمكوّنات الفرعية على الأفاتار، فيعمل على كل عميل لديه المكوّن.

أما BodyControl فيكتفي بالتحقّق من أن Animator تابع للاعب المحلي، فلا يعمل في غير تلك الحالة.

## صفحات ذات صلة [#related]

تعرض صفحة [دوال ضبط المعاملات](/avatars/parameter-setters) سائر مسارات الكتابة إلى معاملات الأفاتار، وتسرد صفحة [معاملات Animator](/avatars/animator-parameters) المعاملات الأساسية التي تقيّدها اللعبة بالقراءة فقط.
