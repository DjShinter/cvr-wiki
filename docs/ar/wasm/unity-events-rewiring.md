---
title: استدعاء النصوص البرمجية من أحداث Unity
description: "استدعاء دالة نص WASM في ChilloutVR من Button أو Toggle أو Slider أو CVR Interactable أو أي UnityEvent آخر، وأنواع الوسائط المدعومة وتنقيح الأخطاء."
tags: [wasm, unity-events]
source: "WasmScripting.ExternallyVisibleAttribute (Assembly-CSharp.dll)"
sourceHash: "817bbde9f529"
---

يمكن في العالم أو العنصر القابل للاستدعاء ربط حدث أحد مكوّنات واجهة المستخدم، مثل `Button` أو `Toggle` أو `Slider` أو `Dropdown` أو حقل إدخال، أو حدث في مكوّن CVR Interactable أو أي مكوّن آخر يوفّر UnityEvent، بدالة من النص البرمجي عبر لوحة Inspector بالطريقة المعتادة لنصوص Unity. ويجب أن تكون الدالة `public` وأن تحمل السمة `[ExternallyVisible]` وألّا تقبل أيّ وسيط أو أن تقبل وسيطًا واحدًا من النوع `int` أو `float` أو `string` أو `bool` أو `UnityEngine.Object`. ولا يمكن لأحداث الحركة استدعاؤها مباشرةً (راجع [مصادر الاستدعاء](#where-the-call-can-come-from)).

## إعداد الربط [#setting-it-up]

1. اكتب دالة `public` بلا معاملات أو بمعامل واحد من نوع مدعوم، وأضف إليها السمة `[ExternallyVisible]`.
2. حدّد المكوّن الذي يحمل الحدث، مثل `Button`، واضغط على + أسفل الحدث (On Click).
3. اسحب كائن GameObject الذي يحمل النص البرمجي إلى حقل الكائن، ثم اختر النص البرمجي والدالة من قائمة الدوال. إذا كانت الدالة تقبل معاملًا، فاختر المدخل تحت Dynamic لتلقّي قيمة المكوّن (قيمة المنزلق أو حالة التبديل أو النص)، أو المدخل تحت Static لإدخال قيمة ثابتة.
4. ابنِ المحتوى. يعيد CCK توجيه كل استدعاء إلى النص البرمجي أثناء البناء، ويسجّل سطرًا يحمل `[RewireUnityEvents]` لكل استدعاء في نافذة Console في Unity.

```csharp
using UnityEngine;
using WasmScripting;

public partial class Panel : WasmBehaviour
{
    [ExternallyVisible] public void OnButtonClicked()               { Debug.Log("[Panel] clicked"); }
    [ExternallyVisible] public void OnToggled(bool on)              { Debug.Log("[Panel] toggle " + on); }
    [ExternallyVisible] public void OnSliderChanged(float value)    { Debug.Log("[Panel] slider " + value); }
    [ExternallyVisible] public void OnCountSet(int count)           { Debug.Log("[Panel] count " + count); }
    [ExternallyVisible] public void OnNameEntered(string text)      { Debug.Log("[Panel] name " + text); }
    [ExternallyVisible] public void OnObjectPicked(GameObject item) { Debug.Log("[Panel] picked " + item.name); }
}
```

## اشتراط السمة `[ExternallyVisible]` [#externallyvisible-is-required]

تستدعي اللعبة الدالة باسمها، ولا تتعرّف بهذه الطريقة إلا إلى الدوال التي تحمل السمة `[ExternallyVisible]`. ولا يظهر أيّ خطأ عند غيابها، إذ تعرض لوحة Inspector الدالة وينجح البناء، لكن لا يحدث شيء عند الاستدعاء في وقت التشغيل. وتعمل السمة أيضًا مع الدوال الخاصة، لكن قائمة الدوال في Unity لا تعرض إلا الدوال العامة، لذا يلزم تعريف الدالة على أنها `public`.

يلزم تخصيص اسم مستقل لكل دالة تُستدعى بهذه الطريقة. لا تتعرّف الوحدة إلا إلى دالة واحدة لكل اسم، وهي أول دالة معرّفة بهذا الاسم في الصنف. ونتيجة لذلك لا تُستدعى صيغ التحميل الزائد الأخرى إطلاقًا، وقد يؤدي ربط اسم له أكثر من صيغة بقيمة ديناميكية إلى فشل البناء.

لا تحتاج الدوال التي تستدعيها اللعبة تلقائيًا إلى السمة، مثل أحداث Unity واللعبة، ومنها `Update` و`OnPlayerJoined`، وكذلك الدوال المشتركة في `Networking.OnReceiveMessage` والاستدعاءات بين النصوص البرمجية الخاصة بالمحتوى.

## أنواع الوسائط [#argument-types]

| نوع المعامل | قيمة ثابتة من لوحة Inspector | قيمة ديناميكية من الحدث |
| --- | --- | --- |
| بلا معامل | نعم | لا ينطبق |
| `int` | نعم | نعم، مثل القيمة من `Dropdown.onValueChanged` |
| `float` | نعم | نعم، مثل القيمة من `Slider.onValueChanged` |
| `string` | نعم، باستثناء السلسلة النصية الفارغة | نعم، باستثناء السلسلة النصية الفارغة |
| `bool` | نعم | نعم، مثل القيمة من `Toggle.onValueChanged` |
| `UnityEngine.Object` أو أي صنف مشتقّ منه، مثل `GameObject` أو `Transform` أو `Material` | نعم، باستثناء None | نعم، باستثناء None |
| أيّ نوع آخر، مثل `Vector2` من `ScrollRect.onValueChanged` | لا يتيحه Unity | لا |

هناك ثلاث حالات يفشل فيها الاستدعاء وقت التشغيل، وتسجّل اللعبة خطأً في كل منها دون استدعاء الدالة. فإذا كانت السلسلة النصية فارغة، سواء أُدخلت كقيمة ثابتة أم أرسلها حقل إدخال بعد مسح محتواه، يُطرح استثناء `ArgumentNullException`. وإذا كان وسيط الكائن بقيمة None، يُطرح استثناء `NullReferenceException`. وتُسقط القيمة الديناميكية من نوع غير مدعوم أثناء البناء، فتحاول اللعبة استدعاء الدالة دون وسيطها ويفشل الاستدعاء باستثناء `IndexOutOfRangeException` قبل بدء تنفيذ الدالة. وفي مثل هذه الأحداث، يمكن استخدام دالة بلا معامل تقرأ القيمة من المكوّن مباشرةً.

إلى جانب استدعاء الدوال، يمكن لحدث UnityEvent تفعيل النص البرمجي وتعطيله عبر خانة الاختيار `enabled`. ويعطّل البناء استدعاءات الدوال الموروثة التي لا أثر لها داخل اللعبة، وهي `SendMessage` و`SendMessageUpwards` و`BroadcastMessage` و`CancelInvoke` و`StopCoroutine` و`StopAllCoroutines`.

## مصادر الاستدعاء [#where-the-call-can-come-from]

| المصدر | طريقة الربط |
| --- | --- |
| مكوّنات واجهة المستخدم (`Button`، `Toggle`، `Slider`، `Scrollbar`، `Dropdown`، وحقول الإدخال) في العوالم والعناصر القابلة للاستدعاء | يُستخدم حدث المكوّن في لوحة Inspector بالطريقة السابقة. ولا يمكن استخدامها في الأفاتارات، إذ تحذف اللعبة كل كائنات واجهة المستخدم الموجودة على الأفاتار عند تحميله. |
| CVR Interactable في العوالم والعناصر القابلة للاستدعاء | يُضاف إجراء بعملية Method Call وتُربط الدالة بحدثه. |
| أحداث الحركة في العوالم والعناصر القابلة للاستدعاء | لا يمكن استدعاء الدالة مباشرةً. عند تحميل المحتوى، تزيل اللعبة كل حدث حركة لا ترد دالته في قائمتها القصيرة لدوال مكوّنات CVR، فلا يصل إلى النص البرمجي أيّ حدث حركة يسمّي دالته. والطريقة الوحيدة هي استخدام المشغّل المخصّص في CVR Interactable، وذلك بتسمية دالة حدث الحركة `CustomTrigger` وإضافة مكوّن CVR Interactable إلى كائن GameObject نفسه الذي يحمل `Animator`، ثم إعداد إجراء On Custom Trigger بعملية Method Call تستدعي الدالة. |
| المكوّنات الأخرى في المحتوى | أيّ UnityEvent على مكوّن تحتفظ به اللعبة لنوع المحتوى المعنيّ. وتسرد صفحة [المكوّنات المسموح بها](/cck/allowed-components) المكوّنات التي تحتفظ بها اللعبة لكل نوع محتوى واستدعاءات الأحداث التي تُبقي عليها. |

## العميل الذي ينفّذ الدالة [#which-client-runs-the-method]

يُنفّذ حدث UnityEvent لدى العميل الذي أُطلق عنده، ولا تُرسل أيّ بيانات إلى العملاء الآخرين. فعند النقر على عنصر في واجهة المستخدم، تُنفّذ الدالة لدى اللاعب الذي نقر عليه وحده. وإذا كان المطلوب أن يرى الجميع النتيجة، فيلزم إرسال رسالة عبر الشبكة والاستجابة لها لدى كل عميل:

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// A Button calls Ring() only on the client of the player who clicked it.
// The message makes every client run the same reaction.
public partial class ClickBroadcaster : WasmBehaviour
{
    public AudioSource bell;

    void Start()  { Networking.OnReceiveMessage += OnMessage; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

    [ExternallyVisible]
    public void Ring()
    {
        BufferWriter writer = new BufferWriter();
        writer.Write((byte)1);
        Networking.SendMessage(writer, null, SendType.Reliable, loopback: true);
    }

    private void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length > 0 && message[0] == 1)
            bell.Play();
    }
}
```

يؤدّي `loopback: true` إلى تسليم الرسالة إلى النسخة المحلية لدى المرسِل أيضًا، فيسمع اللاعب الذي نقر على الزر صوت الجرس عبر مسار التنفيذ نفسه. وتشرح صفحة [الاتصال عبر الشبكة](networking.md) حدود حجم الرسائل ومعدل إرسالها.

وتتناول صفحة [حقول UnityEvent](serialization.md#unityevent-fields) الاتجاه المعاكس، أي تعريف حقل `UnityEvent` في النص البرمجي وإطلاق الحدث من الشيفرة. ولا يُنفّذ أيّ من مستمعيه في CCK الحالي.

## لماذا لا يحدث شيء عند الاستدعاء؟ [#when-the-call-does-nothing]

يمكن تشخيص المشكلة بالرجوع إلى نافذة Console في Unity بعد البناء وإلى سجل اللعبة بعد النقر. تسجّل عملية البناء سطرًا لكل استدعاء أُعيد توجيهه، مثل `[RewireUnityEvents] Panel.OnButtonClicked() -> TriggerScriptEvent` أو `[RewireUnityEvents] Panel.OnSliderChanged (event-defined, Float) -> setter+trigger`.

| العارض | السبب وطريقة الإصلاح |
| --- | --- |
| لا يوجد سطر `[RewireUnityEvents]` للاستدعاء | الحدث لا يستهدف نصًا برمجيًا ينتمي إلى هذا المحتوى، أو أن الهدف مفقود. يلزم التحقّق من حقل الكائن الخاص بالحدث. |
| يظهر السطر، لكن لا يظهر شيء في سجل اللعبة | الدالة تفتقر إلى السمة `[ExternallyVisible]` أو تغيّر اسمها بعد إعداد الربط (عندئذ يعرض Unity الهدف على أنه مفقود). يلزم إضافة السمة أو إعادة اختيار الدالة. |
| `-> no-op (disabled)` | يستدعي الحدث إحدى الدوال الموروثة المعطّلة، مثل `SendMessage`. |
| `(event-defined, fallback) -> TriggerScriptEvent` لدالة تقبل معاملًا | نوع قيمة الحدث غير مدعوم. يُتوقّع ظهور استثناء `IndexOutOfRangeException` في سجل اللعبة. |
| التحذير `Unhandled argument mode` | يستخدم الاستدعاء وضعًا للوسائط لا يعيد CCK توجيهه. يلزم إعادة الربط بنوع مدعوم. |
| `ArgumentNullException` أو `NullReferenceException` في سجل اللعبة | مُرّرت سلسلة نصية فارغة أو كائن بقيمة None. |
| `... threw ..., dispatching to the wasm module to handle.` | نُفّذت الدالة لكن رُفض استدعاء داخلها (راجع [نطاق وصول النص البرمجي](permissions.md)). |
| تعمل لدى اللاعب المحلي ولا يرى الآخرون أثرها | هذا هو السلوك المتوقّع لأحداث واجهة المستخدم. يلزم إرسال رسالة عبر الشبكة كما في المثال السابق. |

يمكن إضافة `Debug.Log` مع وسم في السطر الأول من الدالة، ليبيّن سجل اللعبة ما إذا كانت الدالة قد نُفّذت أصلًا.

## صفحات ذات صلة [#related]

تسرد صفحة [الأحداث](events.md) الأحداث التي تستدعيها اللعبة بالاسم، وتشرح صفحة [كتابة النصوص البرمجية](authoring.md) قواعد أصناف النصوص البرمجية، وتبيّن صفحة [أخطاء التصريف وتنقيح الأخطاء](errors-and-debugging.md) مكان سجل اللعبة.
