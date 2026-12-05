---
title: "الشخصية الافتراضية: تبديل الملحقات"
description: "طريقتان لتبديل ملحقات الشخصية الافتراضية في بنية اللعبة الحالية. استخدم خيار تبديل في Advanced Settings دون نص برمجي، أو استخدم عنصرًا قابلًا للاستدعاء والارتداء يتنقّل بين الملحقات ويزامن الاختيار لدى جميع المشاهدين."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

في بنية اللعبة الحالية، لا يستطيع نص برمجي على الشخصية الافتراضية نفسها إظهار أي شيء أو إخفاءه. يوضّح هذا المثال طريقتين لتبديل الملحقات. دون شيفرة، يبدّل خيار في Advanced Settings على مكوّن `CVR Avatar` حالة الملحق وتزامنها اللعبة. وإذا استخدمت نصًا برمجيًا، فضع الملحقات في عنصر قابل للاستدعاء تثبّته على شخصيتك الافتراضية. يتنقّل اللاعب الذي استدعى العنصر بين الملحقات بزرّ الركض، ويُرسَل اختياره عبر `Reliable`. وإذا حُمّلت نسخة أحد المشاهدين لاحقًا، طلبت الحالة الحالية من اللاعب الذي استدعى العنصر.

## سبب وضع النص البرمجي خارج الشخصية الافتراضية

هناك ثلاثة أسباب تمنع نصًا برمجيًا على الشخصية الافتراضية من تبديل الملحقات في بنية اللعبة الحالية، ويكفي أيّ منها وحده.

أولًا، لا يحصل جذر الشخصية الافتراضية على سياق مالك، فيطرح كل عضو يتحقّق من صلاحية الوصول الاستثناء `WasmAccessDeniedException`. ويشمل هذا التحقّق `GameObject.SetActive` و`Renderer.enabled` و`transform`، فلا يستطيع النص البرمجي تغيير الكائنات الفرعية التابعة له.

ثانيًا، تعيد `WasmUtils.GetOwnerContext()` القيمة `None` لدى كل عميل، فلا يمكنك استخدامها للتمييز بين اللاعب الذي يرتدي الشخصية والمشاهد. يمكنك التمييز بينهما بمقارنة `Avatar.GetCurrentAvatar().GetWearer()` مع `LocalPlayer.PlayerObject`، إذ لا يتحقّق أيّ من الاستدعاءين من صلاحية الوصول.

ثالثًا، لا تصل رسائل اللاعب الذي يرتدي الشخصية إلى نسخها الأخرى. تحصل كل آلة افتراضية على معرّف شبكة مشتقّ من اسم كائنها الجذري. على جميع العملاء الآخرين، تتبع شخصيتك الافتراضية كائن لاعب يحمل اسمًا مطابقًا لمعرّف المستخدم الخاص بك. أمّا لدى عميلك، فتتبع `_PLAYERLOCAL`، لذا يختلف معرّف نسختك عن معرّف بقية النسخ. تحمل دفعات الرسائل التي ترسلها هذا المعرّف، فيسقطها كل عميل آخر، أو تصل إلى النص البرمجي الخاص بشخصية المستلِم نفسه إن وُجد. ويمكن للمشاهدين تبادل الرسائل لأن نسخهم تشترك في المعرّف نفسه.

تسرد صفحة [أمثلة سياق الشخصية الافتراضية](index.md#current-state-on-402-preview3-wasm44) جميع الاستدعاءات التي تعمل على الشخصية الافتراضية.

## خيار تبديل في Advanced Settings دون نص برمجي

استخدم هذه الطريقة إذا أردت إظهار الملحقات وإخفاءها فحسب. تعمل مع أي عدد من الملحقات ولا تتطلّب شيفرة.

حدّد جذر الشخصية الافتراضية وافتح مكوّن `CVR Avatar`. وسّع **Advanced Settings** وأضف إدخالًا من نوع **Toggle**، وسمّه مثلًا `Hat`، واترك **Default Value** غير مفعّل إذا أردت أن تبدأ القبّعة مخفية. تحت **Autogeneration Options**، أضف القبّعة إلى **GameObject Targets**. كرّر ذلك لكل ملحق، ثم اضغط **Create Controller** كي يكتب CCK طبقات Animator ومعاملاته.

يظهر خيار التبديل في اللعبة ضمن Advanced Settings للشخصية الافتراضية في Quick Menu. تزامن اللعبة المعامل، فيرى جميع المشاهدين الحالة نفسها، بمن فيهم اللاعبون الذين ينضمّون لاحقًا. إذا أردت إظهار ملحق واحد فقط في كل مرة، فاستخدم إدخالًا من نوع **Dropdown** فيه خيار لكل ملحق.

## عنصر قابل للارتداء يحمل الملحقات ويعمل بنص برمجي

استخدم نصًا برمجيًا إذا أردت التنقّل بين الملحقات بزرّ أو مؤقّت، أو تبديلها استجابةً للاعبين الآخرين. يدعم العنصر القابل للاستدعاء ما تحتاج إليه هنا. فسياق المالك هو `Self` لدى عميل اللاعب الذي استدعى العنصر و`Other` لدى بقية العملاء، وتعمل `SetActive` على الكائنات الفرعية للعنصر لدى كل عميل، وتشترك نسخ العنصر في معرّف شبكة واحد.

### إعداد المشهد (التسلسل الهرمي للعنصر القابل للاستدعاء)

أنشئ كائنًا جذريًا فارغًا بمكوّن `CVR Spawnable`، وضع الملحقات تحته ككائنات فرعية، مثل القبّعات والنظّارات والذيل. اتركها غير مفعّلة عند الرفع، فالنص البرمجي يفعّل الملحق المحدّد بالفهرس الحالي. أضف `CVR Attachment` إلى الجذر، واضبط **Attachment Type** على Bone و**Bone Type** على Head أو العظم الذي يناسب الملحقات. أضف Collider ومكوّن `CVR Pickup Object` كي تتمكّن من إمساك العنصر وإفلاته على ذلك العظم. ثم أضف مكوّن `AccessoryToggle` إلى الجذر واملأ `accessories[]`.

بعد استدعاء العنصر، أمسكه وثبّته عند العظم. سيتبع شخصيتك الافتراضية بعد ذلك لدى جميع العملاء.

### الأجزاء الأساسية من الشيفرة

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

### سبب تتبّع ضغط الزرّ داخل النص البرمجي

في وحدة CCK الحالية، تعيد كلّ من `WasPressedThisFrame` و`WasReleasedThisFrame` القيمة true كلّما تغيّرت حالة الزرّ، مرّة عند الضغط ومرّة عند الإفلات. لذا تؤدّي ضغطة واحدة إلى تبديل الملحق مرّتين. يحتفظ النص البرمجي بحالة الإطار السابق في `_wasDown`، ولا يبدّل الملحق إلا في الإطار الذي يبدأ فيه الضغط. تجد التفاصيل في [ملاحظات حول CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086).

### سبب قصر قراءة المدخلات على اللاعب الذي استدعى العنصر

يحتوي `CVRInput` في كل آلة افتراضية على مدخلات مستخدم العميل نفسه. لذا فإنّ ضغطة زرّ الركض على عميل المشاهد تأتي من المشاهد. تنتهي `Update` فورًا ما لم يكن سياق المالك `Self`، ولا يتحقّق هذا الشرط إلا لدى عميل اللاعب الذي استدعى العنصر، فتظلّ الملحقات تحت سيطرتك وحدك.

### سبب التحقّق من المرسِل

يمكن لأي عميل إرسال `MSG_SET_INDEX`. ولا تقبل أي نسخة هذه الرسالة إلا من اللاعب الذي تعيده `Prop.GetCurrentProp().GetSpawner()`، فلا يستطيع اللاعبون الآخرون تغيير ملحقاتك.

### سبب طلب المشاهدين للحالة

إذا انضمّ مشاهد لاحقًا، فسيحمّل العنصر بعد آخر بثّ أرسلته ويفوته التحديث. ترسل نسخته `MSG_REQUEST` من `Start` إلى اللاعب الذي استدعى العنصر، فيردّ على ذلك المشاهد وحده. وبما أنّ الطلب يصدر من الآلة الافتراضية للمشاهد نفسه، فلن يصل إلا بعد أن تصبح آلتُه قادرة على تلقّي الردّ.

## نصائح وأخطاء شائعة

اقرأ سياق المالك مرّة واحدة في `Start`، واشترط تحقّقه قبل قراءة المدخلات. أرسل باستخدام `Reliable` لأنّ فقدان تحديث مرئي يسهل ملاحظته وتكلفة إعادة إرساله قليلة. تحقّق من مرسِل كل رسالة `MSG_SET_INDEX` وقيّد الفهرس ضمن النطاق قبل استخدامه. تحفظ سمة `[WasmSerialized]` على `activeIndex` اختيارك للملحق الابتدائي في Inspector حتى وقت التشغيل. تحمل `Cycle` سمة `[ExternallyVisible]`، لذا تستطيع استدعاءها من `CVR Interactable` أو زرّ في واجهة العنصر، ولا يسري الاستدعاء إلا من اللاعب الذي استدعى العنصر.

أبقِ هذا النص البرمجي على العنصر القابل للاستدعاء في بنية اللعبة الحالية. فعلى جذر الشخصية الافتراضية، تطرح `SetActive` استثناءً، ولا يتحقّق شرط المالك، وتضيع رسائل اللاعب الذي يرتدي الشخصية. ويفشل أيضًا تبديل حالة الكائنات خارج العنصر بسبب التحقّق من النطاق. قلّل عدد الرسائل. يرسل هذا النص البرمجي من `Cycle` أو ردًا على طلب فقط، دون إرسال في كل `Update`. وأبعد `Debug.Log` عن مسارات الشيفرة التي تُنفّذ بكثرة، فكل تسجيل يستدعي المضيف.

## أداة التحقق

ألصق النص البرمجي في [أداة التحقق](../../validator.mdx) واختر سياق **Prop**، فكلّ ما يستخدمه متاح خارج سياق العالم. إذا اخترت سياق **Avatar**، أشارت الأداة إلى أنّ `GameObject.SetActive` تطرح استثناءً. لهذا يوضع النص البرمجي على عنصر قابل للاستدعاء.

## توسيع المثال

لإعداد أزياء لها أسماء، استبدل `int activeIndex` برقم زيّ يقابله مجموعة من الكائنات الفرعية. وللتبديل بإيماءة، اقرأ `CVRInput.GripLeft` و`CVRInput.GripRight` واستدعِ `Cycle` عند تحقّق التوليفة التي تختارها. وإذا أردت صوتًا لكل ملحق، فشغّل المكوّن الفرعي `AudioSource` مرّة واحدة في `Apply`.

## الشيفرة المصدرية كاملة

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

## ذو صلة

تسرد [أمثلة سياق الشخصية الافتراضية](/wasm/examples/avatar/) الاستدعاءات التي تدعمها نصوص الشخصيات الافتراضية في البنية الحالية. ويشرح [دليل برمجة العناصر القابلة للاستدعاء](/wasm/prop-scripting/) المدخلات والملكية في هذه العناصر. ويستخدم [مثال رمي النرد](/wasm/examples/prop/dice-roller/) المزامنة نفسها عند الطلب. راجع [CVR Input](../../api/cvr-input.md) لقواعد قراءة المدخلات وكتابتها، و[الأذونات](../../permissions.md) لنموذج الوصول.
