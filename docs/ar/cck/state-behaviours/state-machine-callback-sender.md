---
title: "StateMachineCallbackSender"
description: "سلوك حالة يمرّر أحداث دخول حالة Animator والخروج منها إلى CVR Interactable أو نص Lua يُحدّد بمسار نسبي إلى Animator."
tags: [cck, animator, state-behaviours, interactable, lua]
source: "ABI.CCK.Components.StateMachineCallbackSender (Assembly-CSharp.dll)"
sourceHash: "45e4d01e23eb"
---

يتيح StateMachineCallbackSender لحالة Animator تشغيل منطق خارج المكوّن. فعند دخول الحالة أو الخروج منها، يستدعي السلوك `OnStateMachineEnter` أو `OnStateMachineExit` على كائن مستقبِل تابع لـ Animator. ويُستخدم لتنفيذ إجراءات كائن تفاعلي أو شيفرة Lua عند نقطة محدّدة من الحركة، مثل اكتمال فتح باب أو انتهاء حالة مؤقّت.

## الحقول [#fields]

| الاسم | النوع | الافتراضي | الوصف |
| --- | --- | --- | --- |
| `localOnly` | `bool` | `true` | يتجاوز السلوك الاستدعاء في نسخ الأفاتار البعيدة والعناصر التي استدعاها لاعب آخر. ترد التفاصيل في [قواعد المزامنة](#sync-rules). |
| `receiverPath` | `string` | فارغ | المسار من GameObject الخاص بـ Animator إلى المستقبِل، ويبحث عنه السلوك بواسطة `Transform.Find`. |

يعرض Inspector حقل كائن بجانب المسار. وعند سحب الكائن المستقبِل إليه، يملأ CCK المسار النسبي تلقائيًا. ويظلّ المسار النسبي صالحًا بصرف النظر عن طريقة مشاركة المتحكّم بين الكائنات.

## المستقبِلات [#receivers]

المستقبِل هو أي مكوّن ينفّذ الواجهة `ABI.CCK.Components.IStateMachineCallbackReceiver`.

```csharp
public interface IStateMachineCallbackReceiver
{
    void OnStateMachineEnter(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
    void OnStateMachineExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex);
}
```

ينفّذ هذه الواجهة مكوّنان.

| المستقبِل | الأثر |
| --- | --- |
| [CVR Interactable](/cck/components/cvr-interactable) | ينفّذ المكوّن الإجراءات التي تستخدم المشغّل On State Machine Enter أو On State Machine Exit. ويرشّح State Tag في الإجراء الحالات وفق وسمها، وعند تركه فارغًا يستجيب لأي حالة. |
| [CVR Lua Client Behaviour](/cck/components/cvr-lua-client-behaviour) | يستدعي المكوّن دالة الحدث `OnStateMachineEnter(animator, stateInfo, layerIndex)` أو `OnStateMachineExit(...)` في النص البرمجي. ترد التفاصيل في [أحداث Lua](/lua/api/events). |

يستخدم المرسِل أول مكوّن مستقبِل يجده على الكائن الهدف.

## دخول الحالة والخروج منها [#enter-and-exit]

يبحث المرسِل عن المستقبِل مرة واحدة عند أول دخول إلى الحالة أو خروج منها. وإذا لم يجد حينها في `receiverPath` مكوّنًا ينفّذ الواجهة، فلن يرسل أي استدعاء لذلك المكوّن Animator ولن يعيد البحث. لذا يلزم وجود المستقبِل قبل أول تشغيل للحالة، ويجوز أن يكون غير نشط. وبعد العثور عليه يستدعي المرسِل `OnStateMachineEnter` عند كل دخول و`OnStateMachineExit` عند كل خروج على المستقبِل نفسه.

## قواعد المزامنة [#sync-rules]

يمرّر المرسِل الاستدعاءات على كل عميل على حدة، ولا يرسل شيئًا عبر الشبكة بنفسه. ويعتمد التمرير على نوع Animator، وفق [سلوكيات الحالات](/cck/state-behaviours/)، وعلى خيار Local Only.

| Animator | Local Only مفعّل (افتراضيًا) | Local Only معطّل |
| --- | --- | --- |
| Animator الرئيسي للأفاتار المحلي | يمرّر | يمرّر |
| Animator الرئيسي لأفاتار لاعب آخر | يتجاوز | يمرّر |
| Animator لعنصر قابل للاستدعاء على عميل من استدعاه | يمرّر | يمرّر |
| Animator لعنصر قابل للاستدعاء على عملاء الآخرين | يتجاوز | يمرّر |
| مكوّنات Animator في العالم والمكوّنات الفرعية في الأفاتارات | يمرّر | يمرّر |

يتولّى المستقبِل مزامنة أي أثر يُفترض أن يصل إلى اللاعبين الآخرين. وتعمل إجراءات CVR Interactable في العناصر القابلة للاستدعاء محليًا دائمًا، لذا يُضبط أثر العنصر عبر قيمة متزامنة إذا كان مطلوبًا أن يراه الجميع. أمّا الكائنات التفاعلية في العوالم، فيمكنها استخدام أنواع التنفيذ عبر الشبكة الواردة في صفحة CVR Interactable.

## الأفاتارات والعناصر القابلة للاستدعاء والعوالم [#avatars-props-and-worlds]

| المحتوى | الدعم |
| --- | --- |
| الأفاتارات | يعمل باستخدام نص Lua مستقبِلًا. لا يُسمح بـ CVR Interactable على الأفاتارات وتزيله اللعبة منها. |
| العناصر القابلة للاستدعاء | يعمل مع كلا المستقبِلَين. وتُنفّذ إجراءات CVR Interactable محليًا. |
| العوالم | يعمل مع كلا المستقبِلَين. ولا يؤثّر Local Only في مكوّنات Animator في العالم. |
