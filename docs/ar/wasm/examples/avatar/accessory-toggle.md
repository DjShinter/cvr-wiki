---
title: "تبديل ملحقات الأفاتار"
description: "طريقتان لتبديل ملحقات الأفاتار في نسخة اللعبة الحالية، إحداهما بخيار تبديل في Advanced Settings من دون شيفرة، والأخرى بعنصر قابل للاستدعاء والارتداء يتنقّل نصّه البرمجي بين الملحقات ويزامن الاختيار لدى جميع المشاهدين."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

يتعذّر إظهار الكائنات أو إخفاؤها من نص برمجي يعمل على الأفاتار نفسه في نسخة اللعبة الحالية، لذا يعرض هذا المثال طريقتين لتبديل الملحقات. في الطريقة الأولى، يغيّر خيار تبديل ضمن Advanced Settings في مكوّن `CVR Avatar` حالة الملحق، وتتولّى اللعبة مزامنتها. وفي الطريقة التي تعتمد على نص برمجي، توضع الملحقات في عنصر قابل للاستدعاء يُثبّت على الأفاتار، فيتنقّل بينها اللاعب الذي استدعى العنصر بزرّ الركض ويرسل اختياره عبر `Reliable`. وإذا تأخّر تحميل نسخة العنصر لدى أحد المشاهدين، تطلب نسخته الحالة الحالية من اللاعب الذي استدعى العنصر.

## أسباب وضع النص البرمجي خارج الأفاتار [#why-the-script-is-not-on-the-avatar]

في نسخة اللعبة الحالية، تحول ثلاثة قيود دون تبديل الملحقات من نص برمجي على الأفاتار، ويكفي كل قيد منها وحده لتعطيل التبديل.

أولًا، لا تعيّن اللعبة سياق مالك لجذر الأفاتار، ولذلك يطرح كل عضو يتحقّق من صلاحية الوصول الاستثناء `WasmAccessDeniedException`. ومن هذه الأعضاء `GameObject.SetActive` و`Renderer.enabled` و`transform`، فيتعذّر على النص البرمجي تعديل كائناته الفرعية.

ثانيًا، تعيد الدالة `WasmUtils.GetOwnerContext()` القيمة `None` لدى جميع العملاء، فلا تصلح للتمييز بين اللاعب الذي يستخدم الأفاتار وأحد المشاهدين. ويمكن التمييز بينهما بمقارنة `Avatar.GetCurrentAvatar().GetWearer()` مع `LocalPlayer.PlayerObject`، إذ لا يتحقّق أي من الاستدعاءين من صلاحية الوصول.

ثالثًا، لا تصل رسائل اللاعب الذي يستخدم الأفاتار إلى نسخه لدى الآخرين. تستمدّ كل آلة افتراضية معرّف الشبكة من اسم كائنها الجذري، ويقع الأفاتار لدى سائر العملاء تحت كائن لاعب يحمل معرّف المستخدم اسمًا له، بينما يقع لدى العميل المحلي تحت `_PLAYERLOCAL`. لذلك تحمل النسخة المحلية معرّفًا مختلفًا عن معرّف سائر النسخ، وتحمل دفعات الرسائل الصادرة منها المعرّف نفسه. إمّا أن يُسقط العملاء الآخرون تلك الدفعات، وإمّا أن تصل إلى النص البرمجي لأفاتار المستلِم نفسه إن وُجد. وتظلّ الرسائل ممكنة بين المشاهدين لأن نسخ الأفاتار لديهم تحمل معرّفًا مشتركًا.

ترد قائمة الاستدعاءات التي تعمل على الأفاتار في صفحة [أمثلة سياق الأفاتار](index.md#current-state-on-402-preview3-wasm44).

## التبديل من Advanced Settings من دون نص برمجي [#without-a-script-advanced-settings-toggle]

يكفي هذا الخيار لإظهار الملحقات وإخفائها، فهو يدعم أي عدد منها ولا يتطلّب شيفرة.

يبدأ الإعداد بتحديد جذر الأفاتار وفتح مكوّن `CVR Avatar`، ثم توسيع **Advanced Settings** وإضافة إدخال من نوع **Toggle** باسم مثل `Hat`. ولتبدأ القبّعة مخفية، تُترك **Default Value** غير مفعّلة. وفي **Autogeneration Options** تُضاف القبّعة إلى **GameObject Targets**، ويتكرّر الإعداد لكل ملحق. بعد ذلك، يؤدّي الضغط على **Create Controller** إلى توليد طبقات وحدة التحكّم في الحركة ومعاملاتها في CCK.

يظهر خيار التبديل في اللعبة ضمن Advanced Settings للأفاتار في Quick Menu، وتتولّى اللعبة مزامنة المعامل، فتظهر الحالة نفسها لدى جميع المشاهدين، بمن فيهم اللاعبون الذين ينضمّون لاحقًا. ولإظهار ملحق واحد في كل مرة، يمكن استخدام إدخال من نوع **Dropdown** يتضمّن خيارًا لكل ملحق.

## التبديل بنص برمجي على عنصر قابل للاستدعاء والارتداء [#with-a-script-a-wearable-accessory-prop]

يفيد النص البرمجي عند الحاجة إلى منطق يبدّل الملحقات بضغطة زر أو بمؤقّت أو استجابةً للاعبين الآخرين. ويتيح العنصر القابل للاستدعاء ما يحتاجه هذا المنطق، إذ يكون سياق المالك `Self` لدى عميل اللاعب الذي استدعى العنصر و`Other` لدى بقية العملاء، وتعمل `SetActive` على الكائنات الفرعية التابعة للعنصر لدى كل عميل، وتشترك نسخه جميعها في معرّف شبكة واحد.

### إعداد التسلسل الهرمي للعنصر في المشهد [#scene-setup-prop-hierarchy]

يُنشأ كائن جذري فارغ يحمل مكوّن `CVR Spawnable`، وتوضع تحته الملحقات، كالقبّعات والنظّارات والذيل، على هيئة كائنات فرعية. وتظلّ غير مفعّلة عند الرفع كي يتولّى النص البرمجي تفعيل الملحق الذي يشير إليه الفهرس الحالي. يُضاف مكوّن `CVR Attachment` إلى الجذر، ثم يُضبط **Attachment Type** على Bone و**Bone Type** على Head أو على العظمة التي تناسب الملحقات. ويلزم وجود مكوّنَي Collider و`CVR Pickup Object` لإتاحة الإمساك بالعنصر وإفلاته على تلك العظمة. وأخيرًا، يُضاف مكوّن `AccessoryToggle` إلى الجذر وتُملأ مصفوفة `accessories[]`.

بعد استدعاء العنصر، يثبّته اللاعب بالإمساك به عند العظمة، فيتبع الأفاتار من تلك اللحظة لدى جميع العملاء.

### مقتطف من شيفرة التبديل [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### تتبّع ضغطة الزرّ في النص البرمجي [#why-the-press-is-detected-by-hand]

في وحدة CCK الحالية، تعيد الدالتان `WasPressedThisFrame` و`WasReleasedThisFrame` القيمة «صواب» عند كل تغيّر في حالة الزرّ، سواء عند الضغط أو عند الإفلات، ولو اقتصر الكشف على هاتين الدالتين لأدّت ضغطة واحدة إلى الانتقال مرتين بين الملحقات. لهذا يحتفظ النص البرمجي بحالة الزرّ من الإطار السابق في `_wasDown`، ولا يبدّل الملحق إلا في الإطار الذي يبدأ فيه الضغط. وترد التفاصيل في [ملاحظات حول CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### قصر قراءة المدخلات على اللاعب الذي استدعى العنصر [#why-only-the-spawner-reads-input]

تخصّ قيم `CVRInput` في كل آلة افتراضية المستخدم المحلي لدى ذلك العميل، فضغطة زرّ الركض لدى عميل المشاهد هي ضغطة المشاهد نفسه. وتنتهي دالة `Update` فورًا ما لم يكن سياق المالك `Self`، وهو شرط لا يتحقّق إلا لدى عميل اللاعب الذي استدعى العنصر، وبذلك ينفرد ذلك اللاعب بالتحكّم في الملحقات.

### التحقّق من هوية المرسِل [#why-verify-the-sender]

يمكن لأي عميل إرسال `MSG_SET_INDEX`، لكن كل نسخة تقبل الرسالة فقط من اللاعب الذي تعيده `Prop.GetCurrentProp().GetSpawner()`، حتى لا يستطيع لاعب آخر تبديل الملحقات.

### طلب المشاهدين للحالة الحالية [#why-viewers-ask-for-the-state]

حين ينضمّ مشاهد لاحقًا، يحمّل العنصر بعد آخر بثّ فيفوته التحديث. لذلك ترسل نسخته طلب `MSG_REQUEST` من دالة `Start` إلى اللاعب الذي استدعى العنصر، فيردّ على ذلك المشاهد وحده، عوضًا عن تخمين موعد جاهزية العميل. وبما أن الطلب يصدر من الآلة الافتراضية لدى المشاهد نفسه، فلا يصل إلى اللاعب الذي استدعى العنصر إلا بعد أن تصبح تلك الآلة قادرة على تلقّي الردّ.

## إرشادات الاستخدام والأخطاء الشائعة [#tips-and-common-mistakes]

يكفي تحديد سياق المالك مرة واحدة في `Start`، ولا تُقرأ المدخلات إلا إذا تحقّق شرط سياق المالك. ويُستخدم `Reliable` للإرسال لأن فقدان تحديث يغيّر المظهر يسهل ملاحظته، وإعادة إرساله قليلة الكلفة. يلزم التحقّق من مرسِل كل رسالة `MSG_SET_INDEX` وحصر الفهرس ضمن النطاق قبل استخدامه. وتنقل السمة `[WasmSerialized]` على الحقل `activeIndex` اختيار الملحق الابتدائي من لوحة Inspector إلى وقت التشغيل. وتحمل الدالة `Cycle` السمة `[ExternallyVisible]`، مما يتيح استدعاءها من مكوّن `CVR Interactable` أو من زرّ في واجهة العنصر، لكن الاستدعاء لا يسري إلا إذا صدر من اللاعب الذي استدعى العنصر.

يبقى النص البرمجي على العنصر القابل للاستدعاء في نسخة اللعبة الحالية، إذ تطرح `SetActive` استثناءً عند تشغيله على جذر الأفاتار، ولا يتحقّق شرط المالك، وتُسقط رسائل اللاعب الذي يستخدم الأفاتار. ويحول التحقّق من النطاق أيضًا دون تبديل حالة كائن خارج العنصر. ولتقليل الرسائل، يقتصر الإرسال على `Cycle` والردود على الطلبات، فلا يجري في كل `Update`. ويُستبعد `Debug.Log` من مسارات الشيفرة كثيرة التنفيذ، لأن كل عملية تسجيل تستدعي المضيف.

## التحقّق من النص البرمجي [#validator]

للتحقّق من النص البرمجي، يُلصق في [أداة التحقّق](../../validator.mdx) ويُختار سياق **Prop**، إذ لا يستخدم النص شيئًا يقتصر على العوالم. وعند اختيار سياق **Avatar**، تُبيّن الأداة أن `GameObject.SetActive` يطرح استثناءً، وهو سبب وضع النص البرمجي على عنصر قابل للاستدعاء.

## توسيع المثال [#extending-it]

لإعداد أزياء تحمل أسماء، يمكن الاستعاضة عن `int activeIndex` برقم زيّ يرتبط بمجموعة من الكائنات الفرعية. وللتبديل بإيماءة، يمكن قراءة `CVRInput.GripLeft` و`CVRInput.GripRight` واستدعاء `Cycle` عند تحقّق التركيبة المحدّدة. ولإصدار صوت لكل ملحق، يمكن تشغيل مكوّن فرعي من نوع `AudioSource` مرة واحدة في `Apply`.

## الشيفرة المصدرية الكاملة [#full-source]

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## مراجع ذات صلة [#related]

تبيّن صفحة [أمثلة سياق الأفاتار](/wasm/examples/avatar/) الاستدعاءات المتاحة لنصوص الأفاتار في نسخة اللعبة الحالية، ويشرح [دليل برمجة العناصر القابلة للاستدعاء](/wasm/prop-scripting/) المدخلات والملكية في هذه العناصر. ويستخدم [مثال رمي النرد](/wasm/examples/prop/dice-roller/) آلية المزامنة نفسها عند الطلب. وترد قواعد قراءة المدخلات والكتابة إليها في [CVR Input](../../api/cvr-input.md)، ونموذج الوصول في [الأذونات](../../permissions.md).
