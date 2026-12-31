---
title: "تبديل ملحقات الأفاتار"
description: "طريقتان لتبديل ملحقات الأفاتار في نسخة اللعبة الحالية، بخيار تبديل في Advanced Settings دون نص برمجي، أو بعنصر قابل للاستدعاء والارتداء يتنقّل نصّه البرمجي بين الملحقات ويزامن الاختيار لدى المشاهدين الذين يشغّلونه."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

يعرض هذا المثال كيفية إظهار ملحقات الأفاتار وإخفائها، مثل القبّعات والنظّارات والذيل. ولا يستطيع نص برمجي على الأفاتار نفسه فعل ذلك في نسخة اللعبة الحالية، لذا تتناول الصفحة الطريقتين المتاحتين، وهما خيار تبديل في Advanced Settings للأفاتار دون أي شيفرة، وعنصر قابل للاستدعاء يُرتدى على الأفاتار ويتنقّل نصّه البرمجي بين الملحقات باستخدام زرّ الركض، ويزامن الاختيار لدى المشاهدين الذين يشغّلون نصّه.

## أسباب وضع النص البرمجي خارج الأفاتار [#why-the-script-is-not-on-the-avatar]

تحول ثلاثة قيود دون تبديل الملحقات عبر نص برمجي على الأفاتار في نسخة اللعبة الحالية، ويكفي كل قيد منها وحده لتعذّر التبديل.

أولًا، يفشل كل استدعاء يقرأ كائنًا من Unity أو يكتب إليه من نص الأفاتار، حتى في حالة كائناته الفرعية. وتطرح `GameObject.SetActive` و`Renderer.enabled` و`transform` جميعها استثناءً تبيّن رسالته السبب، مثل `requires Self scope, the target object is ExternalContent.` عند الكتابة أو `requires Any owner context, this script runs as None.` عند القراءة.

ثانيًا، تعيد `WasmUtils.GetOwnerContext()` القيمة `None` لدى كل عميل، فلا تميّز اللاعب الذي يستخدم الأفاتار عن المشاهدين. بينما يمكن التمييز بينهما بمقارنة `Avatar.GetCurrentAvatar().GetWearer()` مع `LocalPlayer.PlayerObject`.

ثالثًا، لا تصل الرسائل عبر الشبكة بين نسخة الأفاتار لدى اللاعب الذي يستخدمه ونسخه لدى الآخرين، في أيّ من الاتجاهين. ويمكن لنسختين على عميلَي مشاهدين التواصل، لكن اللاعب الذي يستخدم الأفاتار، وهو من يُفترض أن يحدّد الاختيار، لا يستطيع ذلك.

تسرد صفحة [أمثلة سياق الأفاتار](index.md#what-runs-on-an-avatar-today) الاستدعاءات التي ما زالت متاحة لنص الأفاتار.

## التبديل من Advanced Settings دون نص برمجي [#without-a-script-advanced-settings-toggle]

تكفي هذه الطريقة حين يقتصر المطلوب على إظهار الكائنات وإخفائها. وهي تدعم أي عدد من الملحقات ولا تتطلّب شيفرة وتعمل أيضًا في الفرع الافتراضي للعبة.

1. حدّد جذر الأفاتار وافتح مكوّن `CVR Avatar`.
2. وسّع Advanced Settings وأضف إدخالًا. اضبط نوعه على Toggle وسمِّه باسم مثل `Hat` واترك Default Value غير مفعّلة إذا كان المطلوب أن تبدأ القبّعة مخفية.
3. أضف القبّعة إلى GameObject Targets ضمن Autogeneration Options.
4. كرّر الإعداد لكل ملحق، ثم اضغط Create Controller ليكتب CCK طبقات وحدة التحكّم في الحركة ومعاملاتها.

يظهر خيار التبديل في اللعبة ضمن Advanced Settings للأفاتار في Quick Menu. وتزامن اللعبة المعامل، فيرى كل مشاهد الحالة نفسها، بمن فيهم اللاعبون الذين ينضمّون لاحقًا. ولإظهار ملحق واحد فقط في كل مرة، يمكن استخدام إدخال من نوع Dropdown يتضمّن خيارًا لكل ملحق.

## التبديل بنص برمجي على عنصر ملحق قابل للاستدعاء والارتداء [#with-a-script-a-wearable-accessory-prop]

يفيد النص البرمجي عند الحاجة إلى منطق إضافي كالتنقّل بين الملحقات بزرّ أو بمؤقّت أو الاستجابة للاعبين الآخرين. ويوفّر العنصر القابل للاستدعاء جميع الإمكانات التي يحتاجها ذلك المنطق. تعيد `WasmUtils.GetOwnerContext()` القيمة `Self` لدى عميل اللاعب الذي استدعى العنصر و`Other` لدى جميع الآخرين، وتعمل `SetActive` على الكائنات الفرعية للعنصر لدى كل عميل، وتتلقّى كل نسخة من العنصر المستدعى نفسه الرسائل التي ترسلها النسخ الأخرى.

لا يرى الاختيار إلا المشاهدون الذين يسمح مرشّح المحتوى Scripts لديهم بتشغيل نص العنصر. وفي الإعداد الافتراضي يقتصر ذلك على اللاعب الذي استدعى العنصر وأصدقائه. أما بقية المشاهدين فلا يحمّل عملاؤهم نسخة من النص البرمجي ويرون العنصر كما أُعدّ، وجميع ملحقاته غير مفعّلة. وإذا كان المطلوب إظهار الملحق للاعبين من خارج قائمة الأصدقاء أيضًا، فيمكن استخدام خيار التبديل في Advanced Settings الموضّح أعلاه.

### إعداد المشهد (العنصر القابل للاستدعاء) [#scene-setup-prop]

1. أنشئ GameObject فارغًا ليكون جذر العنصر وأضف إليه مكوّن `CVR Spawnable`.
2. ضع الملحقات تحته على هيئة كائنات فرعية واتركها غير مفعّلة. يتولّى النص البرمجي تفعيل الملحق المحدّد.
3. أضف `CVR Attachment` إلى الجذر. اضبط Attachment Type على Bone وBone Type على Head (أو العظمة المناسبة للملحقات)، واضبط Max Attachment Distance على قيمة صغيرة، كي لا يتثبّت العنصر إلا عند الإمساك به بالقرب من تلك العظمة.
4. أضف مكوّن Collider ومكوّن `CVR Pickup Object` إلى الجذر لإتاحة الإمساك بالعنصر.
5. أضف مكوّن `CVR Interactable` يتضمّن إجراءً للمشغّل `OnPickupDrop` تستدعي عمليته Method Call الدالة `CVRAttachment.Attach`، وإجراءً للمشغّل `OnPickupGrab` يستدعي الدالة `CVRAttachment.DeAttach`. تشرح صفحة [CVR Attachment](/cck/components/cvr-attachment) الحقول.
6. أضف مكوّن `AccessoryToggle` إلى الجذر واسحب الملحقات إلى `Accessories`. ويحدّد `Active Index` الملحق الظاهر عند الاستدعاء، وتُخفي القيمة `-1` جميع الملحقات.

بعد استدعاء العنصر، يمسك به اللاعب ويقرّبه من رأسه ثم يفلته. ومن تلك اللحظة يتبع العنصر الأفاتار لدى جميع العملاء.

### مقتطفات من الشيفرة [#code-highlights]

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

### رصد ضغطة الزرّ في النص البرمجي [#why-the-press-is-detected-by-hand]

تعيد `CVRInput.GetButtonDown` القيمة صواب طوال مدة الضغط على الزرّ، بينما تقتصر `Input.GetButtonDown` في Unity على الإطار الذي يبدأ فيه الضغط. وفي وحدة CCK الحالية، تعيد `CVRInput.WasPressedThisFrame` و`WasReleasedThisFrame` كلتاهما القيمة صواب عند كل تغيّر في حالة الزرّ، عند الضغط ومرة أخرى عند الإفلات، فتؤدّي ضغطة واحدة إلى التنقّل مرتين بين الملحقات. لذلك يحتفظ النص البرمجي بحالة الإطار السابق في `_wasDown` ولا يبدّل الملحق إلا في الإطار الذي يبدأ فيه الضغط. ويؤدّي التعبير `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` الوظيفة نفسها دون الحاجة إلى حقل. وترد مزيد من التفاصيل في [ملاحظات حول CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### قصر قراءة المدخلات على اللاعب الذي استدعى العنصر [#why-only-the-spawner-reads-input]

تحمل `CVRInput` دائمًا مدخلات اللاعب المحلي لدى العميل، فضغطة زرّ الركض لدى عميل المشاهد هي ضغطة المشاهد نفسه. وتنتهي `Update` مبكرًا ما لم يكن النص البرمجي يعمل على عميل اللاعب الذي استدعى العنصر، وبذلك ينفرد ذلك اللاعب بالتحكّم في الملحقات.

### التحقّق من المرسِل [#why-verify-the-sender]

يمكن لأي عميل إرسال `MSG_SET_INDEX`. لكن كل نسخة لا تقبل الرسالة إلا من اللاعب الذي تعيده `Prop.GetCurrentProp().GetSpawner()`، مما يمنع اللاعبين الآخرين من تغيير ملحقاته.

### طلب المشاهدين للحالة الحالية [#why-viewers-ask-for-the-state]

يحمّل المشاهد الذي ينضمّ لاحقًا العنصر بعد آخر بثّ، فيفوته التحديث. ولضمان وصول الحالة إليه عند جاهزيته، ترسل نسخته `MSG_REQUEST` إلى اللاعب الذي استدعى العنصر من `Start`، فيردّ ذلك اللاعب على المشاهد وحده. ولأن الطلب صادر من نسخة المشاهد نفسها، فلا يمكن أن يصل إلا بعد بدء تشغيل تلك النسخة وقدرتها على تلقّي الردّ.

## الاختبار [#test-it]

لا يستدعي Build & Test العناصر القابلة للاستدعاء في نسخة اللعبة الحالية (تعرض ChilloutVR رسالة "Loading local test prop" ولا يظهر شيء)، لذا يلزم رفع العنصر. ويكفي استدعاؤه وتثبيته لدى العميل المحلي للتأكد من أن زرّ الركض ينقّل الاختيار بين الملحقات. أما اختبار المزامنة فيتطلّب الانضمام إلى جلسة من عميل ثانٍ (لاعب آخر أو حساب ثانٍ) واستدعاء العنصر وتثبيته لدى العميل الأول. ولكي يعمل نص العنصر لدى العميل الثاني، يجب أن يكون لاعبه صديقًا للاعب الأول أو أن يضبط مرشّح Scripts للعناصر القابلة للاستدعاء على Show.

1. اضغط زرّ الركض لدى عميل اللاعب الذي استدعى العنصر. يتغيّر الملحق لدى العميلين.
2. اضغط زرّ الركض لدى العميل الثاني. لا يتغيّر شيء، لأن المدخلات المعتمدة هي مدخلات اللاعب الذي استدعى العنصر وحده.
3. اجعل العميل الثاني يغادر الجلسة وينضمّ مجددًا. تطلب نسخته الملحق الحالي وتُظهره.

إذا لم يحدث شيء، يمكن فتح سجلّ اللعبة (انظر [سجلّات اللعبة](/logs/)) والبحث عن استثناءات صادرة من النص البرمجي.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

تكفي قراءة سياق المالك مرة واحدة في `Start` وتقييد معالجة المدخلات وفقًا له. ويُفضّل الإرسال من نوع `Reliable` لأن فقدان تحديث يغيّر المظهر يسهل ملاحظته وإعادة إرساله قليلة الكلفة، مع التحقّق من المرسِل في كل رسالة `MSG_SET_INDEX` وحصر الفهرس ضمن النطاق قبل استخدامه. وتنقل السمة `[WasmSerialized]` على الحقل `activeIndex` اختيار الملحق الابتدائي من لوحة Inspector إلى اللعبة. وتحمل `Cycle` السمة `[ExternallyVisible]`، لذا يمكن استدعاؤها أيضًا من مكوّن `CVR Interactable` أو زرّ في واجهة العنصر، لكن لا يسري الاستدعاء إلا من اللاعب الذي استدعى العنصر.

يلزم إبقاء النص البرمجي خارج جذر الأفاتار في نسخة اللعبة الحالية، لأن `SetActive` تطرح استثناءً عليه ولا يتحقّق شرط المالك ولا تصل رسائل اللاعب الذي يستخدم الأفاتار إلى أيّ من الآخرين. ويفشل أيضًا تبديل حالة كائن خارج العنصر، لأن نص العنصر لا يستطيع تغيير إلا الكائنات الواقعة داخل العنصر الخاص به. ويُستحسن تقليل عمليات الإرسال (لا يرسل النص إلا من `Cycle` أو ردًا على طلب، ولا يرسل في كل `Update`) وتجنّب `Debug.Log` في الشيفرة التي تعمل في كل إطار.

## أداة التحقّق [#validator]

يمكن لصق النص البرمجي في [أداة التحقّق](../../validator.mdx) واختيار سياق Prop، إذ لا يتضمّن النص شيئًا يقتصر على العوالم. وعند الانتقال إلى سياق Avatar، تشير الأداة إلى أن `GameObject.SetActive` تطرح استثناءً، وهذا سبب وضع النص البرمجي على عنصر قابل للاستدعاء.

## توسيع المثال [#extending-it]

للأزياء ذات الأسماء المحدّدة، يمكن استبدال `int activeIndex` برقم زيّ يقابل مجموعة من الكائنات الفرعية. وللتبديل بإيماءة، يمكن قراءة `CVRInput.GripLeft` و`CVRInput.GripRight` واستدعاء `Cycle` عند تحقّق تركيبة محدّدة. ولتخصيص صوت لكل ملحق، يمكن تشغيل مكوّن فرعي من نوع `AudioSource` مرة واحدة في `Apply`.

## الشيفرة المصدرية الكاملة [#full-source]

النص البرمجي مخصّص لعنصر قابل للاستدعاء، ويمكن تنزيله أيضًا من [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs).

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

تسرد صفحة [أمثلة سياق الأفاتار](/wasm/examples/avatar/) الاستدعاءات المتاحة لنصوص الأفاتار حاليًا، ويشرح [دليل برمجة العناصر القابلة للاستدعاء](/wasm/prop-scripting/) المدخلات والملكية في العناصر. ويستخدم مثال [رمي النرد](/wasm/examples/prop/dice-roller/) آلية المزامنة نفسها عند الطلب. وترد قواعد قراءة المدخلات والكتابة إليها في [CVR Input](../../api/cvr-input.md)، ونموذج الوصول في [الأذونات](../../permissions.md).
