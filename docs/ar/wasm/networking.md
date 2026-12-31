---
title: الاتصال عبر الشبكة
description: "إرسال رسائل بايتات بين نسخ نص WASM في ChilloutVR لدى العملاء الآخرين: التسليم الموثوق وغير الموثوق، والحدود وسلطة التحكّم واللاعبون المنضمّون متأخّرًا."
tags: [wasm, networking]
source: "WasmScripting.WasmNetworkManager (Assembly-CSharp.dll)"
sourceHash: "253f04f45663"
---

يشغّل عميل كل لاعب في الجلسة نسخته الخاصة من النص البرمجي، ولا تنتقل التغييرات التي يجريها النص إلى الآخرين تلقائيًا. ترسل `Networking.SendMessage` البايتات من النسخة المحلية إلى النص البرمجي نفسه لدى عملاء اللاعبين الآخرين، ويتلقّى النص المحلي ما ترسله النسخ الأخرى عبر `Networking.OnReceiveMessage`. ويحدّد منشئ المحتوى البيانات التي تُرسل واللاعب المسؤول عن كل جزء من الحالة وكيفية إيصال الحالة الراهنة إلى من ينضمّ لاحقًا. ويعمل الاتصال بالطريقة نفسها في العوالم والعناصر القابلة للاستدعاء والأفاتارات، دون الحاجة إلى إذن، مع حالة خاصة بالأفاتارات موضّحة في قسم [النصوص البرمجية للأفاتارات](#avatar-scripts).

## الواجهة البرمجية [#the-api]

في اللعبة، تُعرّف الأعضاء الساكنة في `CVR.Networking`، ويقع `SendType` أيضًا في نطاق الأسماء `CVR`. أما نسخة الواجهة البرمجية ضمن CCK التي يستخدمها Unity لتصريف النصوص فتعرّف كليهما في `WasmScripting`. لذلك يبدأ النص البرمجي الذي يستخدم الشبكة بـ `using CVR;` و`using WasmScripting;`، وتُستخدم الأسماء دون ذكر نطاق الأسماء الكامل لأي منهما.

```csharp
public delegate void OnReceiveMessageEvent(Player sender, Span<byte> message);
public static OnReceiveMessageEvent OnReceiveMessage;

public static void SendMessage(BufferWriter writer, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);
public static void SendMessage(Span<byte> message, short[] playerIds = null,
    SendType sendType = SendType.Unreliable, bool loopback = false);

public static bool WillMessageBeDropped(int messageSize);
public static float NetworkCloggedPercentage();
public static int Ping { get; }
public static long GetServerStartTime();
public static long GetServerUptime();
public static Player GetInstanceOwner();

public enum SendType { Unreliable, UnreliableSequenced, Reliable }
```

| العضو | وظيفته |
| --- | --- |
| `SendMessage` | تضع البايتات في طابور الإرسال إلى النسخ الأخرى. وترسل الصيغة التي تتلقّى `BufferWriter` البيانات المكتوبة فيه حتى تلك اللحظة. لا تعيد الدالة قيمة ولا تطرح استثناءً عند إسقاط الرسالة. |
| `OnReceiveMessage` | يُستدعى مرة واحدة لكل رسالة تصل، مع تمرير اللاعب الذي أرسلها. |
| `WillMessageBeDropped(size)` | تعيد `true` إذا تجاوز حجم الرسالة البالغ `size` بايت الحدّ المسموح أو إذا كانت إضافتها ستتجاوز سعة الطابور حاليًا. |
| `NetworkCloggedPercentage()` | نسبة الرصيد المستهلك من حدّ الإرسال اللحظي، من 0 إلى 1. |
| `Ping` | زمن الاستجابة من العميل إلى خادم اللعبة بالملّي ثانية. |
| `GetServerStartTime()` | تعيد 0 في نسخة اللعبة الحالية. |
| `GetServerUptime()` | تعيد وقت Unix الحالي بالملّي ثانية من ساعة كل لاعب في نسخة اللعبة الحالية، لذا لا تصلح مرجعًا زمنيًا مشتركًا. |
| `GetInstanceOwner()` | تنفيذ صوري في نسخة اللعبة الحالية يعيد كائنًا لا يمثّل لاعبًا فعليًا. انظر [أنماط إسناد سلطة التحكّم](#authority-patterns). |

تُحزم حمولات البيانات وتُفكّ باستخدام [BufferWriter وBufferReader](api/buffer-reader-writer.md). تمثّل `BufferWriter.Position` عدد البايتات المكتوبة، بينما تمثّل `Length` حجم المخزن نفسه، وهو عادةً أكبر من حجم البيانات المكتوبة، لذا يُقاس حجم الرسالة باستخدام `Position`.

## الإرسال والاستقبال [#sending-and-receiving]

يُسجّل معالج الحدث في `Start` ويُلغى تسجيله في `OnDestroy`، وتبدأ كل رسالة ببايت وسم يبيّن للمستلِم نوع البيانات التي تليه:

```csharp
const byte MsgScore = 1;

void Start()  { Networking.OnReceiveMessage += OnMessage; }
void OnDestroy() { Networking.OnReceiveMessage -= OnMessage; }

void SendScore(int score)
{
    using var w = new BufferWriter(8);
    w.Write(MsgScore);
    w.Write(score);
    Networking.SendMessage(w, null, SendType.Reliable);
}

void OnMessage(Player sender, Span<byte> message)
{
    var r = new BufferReader(message);
    if (r.Remaining < 5) return;
    r.Read(out byte tag);
    if (tag != MsgScore) return;
    r.Read(out int score);
    Debug.Log("[Score] " + sender.GetUsername() + " sent " + score);
}
```

يوفّر `OnReceiveMessage` قناة واحدة للمحتوى كلّه. يتلقّى كل مكوّن تشغيل في العالم اشترك في الحدث جميع الرسائل الواردة إلى العالم، وهذا سبب آخر لاستخدام بايت الوسم. ولكل عنصر قابل للاستدعاء أو أفاتار قناته الخاصة المستقلّة عن قناة العالم.

لا يكون نطاق البيانات `message` صالحًا إلا أثناء تنفيذ معالج الحدث، إذ تُحرّر الذاكرة عند عودة المعالج. لذا تُقرأ البيانات المطلوبة فورًا أو تُحفظ نسخة منها باستخدام `message.ToArray()`. وإذا طرح معالج الحدث استثناءً، تلتقطه اللعبة وتسجّله وتتجاوز بقية معالجات الرسالة. وتُسقط اللعبة الرسائل الواردة من لاعبين لم يتعرّف عليهم العميل المستلِم بعد، قبل وصولها إلى النص البرمجي.

## مستلِمو الرسائل [#who-receives-a-message]

تصل الرسالة إلى المحتوى نفسه لدى العملاء الآخرين في الجلسة، أي إلى النص البرمجي للعالم في حالة العالم، وإلى نسخ العنصر المستدعى نفسه في حالة العنصر القابل للاستدعاء. وإذا استُدعي العنصر نفسه مرتين، كان لكل منهما مثيل مستقلّ لا يتلقّى رسائل الآخر.

| `playerIds` | المستلِمون |
| --- | --- |
| `null` أو مصفوفة خالية | جميع اللاعبين الآخرين في الجلسة ممن حمّل عملاؤهم المحتوى ويشغّلون نصه البرمجي. |
| معرّفات الشبكة من `Player.GetNetworkId()` | اللاعبون المحدّدون فقط. يُحذف أولًا معرّف اللاعب المحلي ومعرّفات اللاعبين غير الموجودين في الجلسة، وإذا لم يبق أي معرّف تُسقط الرسالة. وإذا زاد عدد المعرّفات على 28، تُرسل الرسالة في عدة نسخ وتُحتسب كل نسخة ضمن الميزانية. |

إذا أزال مرشّح المحتوى Scripts لدى أحد العملاء النص البرمجي للأفاتار أو العنصر القابل للاستدعاء، فلن تكون هناك نسخة من النص تُسلَّم إليها الرسائل، وبالتالي لن يتلقّى شيئًا (انظر [العملاء الذين ينفّذون الشيفرة](runtime-lifecycle.md#who-runs-your-code)). لذا يُستحسن تصميم العنصر أو الأفاتار بحيث يحافظ على مظهره ويعمل بصورة مقبولة دون نصه البرمجي.

لا تتلقّى النسخة المحلية الرسالة إلا عند تمرير `loopback: true`. وعندئذ يُستدعى معالج الحدث المحلي فورًا أثناء تنفيذ `SendMessage`، ويكون `LocalPlayer.PlayerObject` هو المرسِل، حتى إذا أُسقطت الرسالة بالنسبة إلى بقية اللاعبين.

## التسليم الموثوق وغير الموثوق [#reliable-or-unreliable]

| `SendType` | طريقة التسليم في نسخة اللعبة الحالية |
| --- | --- |
| `Reliable` | التسليم الموثوق في اللعبة. يلائم الأحداث وبيانات الحالة التي يجب أن تصل، مثل الضغط على زر، ونتيجة جولة، والحالة الراهنة للاعب المنضم حديثًا. |
| `Unreliable` | تسليم غير موثوق، فقد تضيع الرسالة. يلائم التحديثات المتكرّرة التي يحلّ فيها كل تحديث جديد محلّ السابق، مثل إرسال الموضع عدة مرات في الثانية. |
| `UnreliableSequenced` | يُرسل بالطريقة نفسها تمامًا مثل `Unreliable`، ولا تضمن اللعبة ترتيب الرسائل. |

إذا كان ترتيب البيانات غير الموثوقة مهمًا، يُضاف عدّاد إلى كل رسالة وتُتجاهل الرسائل الأقدم من آخر بيانات مستلَمة.

## حدود حجم الإرسال ومعدله [#size-and-rate-limits]

تخصّ الميزانية كل نسخة محمّلة من المحتوى على حدة، إذ لكل عالم وكل عنصر مستدعى وكل أفاتار ميزانيته الخاصة.

| الحدّ | القيمة | نتيجة تجاوزه |
| --- | --- | --- |
| حجم الرسالة | 8113 بايت من حمولة البيانات | تُسقط الرسالة عند استدعاء `SendMessage` دون طرح استثناء أو كتابة رسالة في السجل. |
| معدل الإرسال المستمر | 8 KB في الثانية | تنتظر الرسائل في الطابور حتى يتاح إرسالها مجددًا. |
| حدّ الإرسال اللحظي | 32 KB | يتوقّف الإرسال مؤقّتًا حتى يتجدّد الرصيد. |
| الطابور | 256 KB | تُسقط الرسائل الجديدة دون تنبيه عند استدعاء `SendMessage`. |

تحتفظ الرسائل المنتظرة بترتيبها، لذا فإن تراكم التحديثات المتكرّرة يؤخّر أيضًا إرسال حدث موثوق وُضع في الطابور بعدها. تتيح `WillMessageBeDropped(size)` التحقّق مسبقًا من الحدّين في الصفين الأول والأخير. أما حدّ الإرسال اللحظي فيُراقب باستخدام `NetworkCloggedPercentage()`، ويُستغنى عن التحديثات غير الضرورية ما دامت قيمتها مرتفعة. ويُفرغ الطابور أيضًا عند انقطاع الاتصال وعند إلغاء تحميل المحتوى.

يُستحسن إبقاء الرسائل المتكرّرة صغيرة واستخدام التسليم غير الموثوق لها، وإرسال الحالة عند تغيّرها عوضًا عن إرسالها في كل إطار، وتقسيم أي حمولة تتجاوز نحو 8 KB إلى أجزاء مرقّمة يعيد المستلِم تجميعها.

## تجميع الرسائل وإرسال الدفعات [#batching-and-flushing]

تضع `SendMessage` الرسالة في الطابور فقط. وترسل اللعبة ما في الطابور مرة واحدة في كل دورة تحديث للشبكة (40 مرة في الثانية ما لم تعمل الجلسة بمعدل آخر)، فتجمع الرسائل المتتالية ذات طريقة التسليم والمستلِمين أنفسهم في دفعات يصل حجمها إلى نحو 8 KB. وتضيف كل رسالة 4 بايت، وكل دفعة 11 بايت، من البيانات الإضافية التي تُحتسب ضمن الميزانية.

تُوجّه كل دفعة إلى المحتوى نفسه لدى العملاء الآخرين، وتُحدّد نسخته بمطابقة اسم الكائن الجذري للمحتوى. وللعوالم والعناصر القابلة للاستدعاء الكائن الجذري نفسه لدى جميع العملاء، فتتمكّن نسخها من التواصل.

### النصوص البرمجية للأفاتارات [#avatar-scripts]

يتعذّر على نسخ الأفاتار التواصل فيما بينها بهذه الطريقة في نسخة اللعبة الحالية. يقع الأفاتار تحت كائن اللاعب الذي يرتديه في التسلسل الهرمي. ويسمّي العملاء الآخرون هذا الكائن بمعرّف المستخدم الذي يرتدي الأفاتار، بينما يسمّيه عميل ذلك المستخدم `_PLAYERLOCAL`، فيختلف عنوان نسخته عن عناوين جميع النسخ الأخرى. ولا تصل الرسائل التي يرسلها أفاتار اللاعب من عميله إلى النسخ الأخرى، كما لا تصل إليه الرسائل الموجّهة إلى نسخته. أما نسختا الأفاتار لدى عميلَي لاعبين يشاهدانه فتشتركان في العنوان ويمكنهما تبادل الرسائل.

يعطي كل عميل كائن اللاعب المحلي الاسم نفسه، لذا تصل الرسائل التي ترسلها نسخة الأفاتار لدى من يرتديه إلى مكان آخر. فعند كل عميل آخر، تصل الرسالة إلى الأفاتار الذي يرتديه اللاعب المحلي لديه، إذا كان ذلك الأفاتار يشغّل نصوصًا برمجية، حتى لو كان أفاتارًا مختلفًا. ولهذا قد يتلقّى نص أفاتار يشترك في `OnReceiveMessage` رسائل من أفاتارات لاعبين آخرين. يُستحسن أن تبدأ كل رسالة بوسم خاص بذلك الأفاتار وحده، وأن يجري النص البرمجي التحقّق من طول الرسالة ويتجاهل أي رسالة لا يتعرّف عليها. وإذا احتاج منطق الأفاتار إلى اتصال عبر الشبكة، يمكن وضعه في عنصر قابل للاستدعاء يستدعيه الأفاتار، كما في مثال [تبديل الملحق](/wasm/examples/avatar/accessory-toggle/).

## أنماط إسناد سلطة التحكّم [#authority-patterns]

تسهل إدارة الحالة المشتركة عندما يتولّى لاعب واحد سلطة التحكّم فيها وكتابتها، ويكتفي جميع الآخرين بقراءتها. وقد يبدو مالك الجلسة الخيار الطبيعي لهذا الدور في العالم، لكن `Networking.GetInstanceOwner()` تعيد كائنًا لا يمثّل لاعبًا فعليًا في نسخة اللعبة الحالية، فلا يتحقّق الشرط `GetInstanceOwner() == LocalPlayer.PlayerObject` لدى أي عميل. ولا يفيد `OnInstanceOwnerChange` في هذه الحالة أيضًا، إذ لا ينطلق إلا عند تغيّر المالك، ولا توجد آلية تُبلغ النص البرمجي بمن يملك الجلسة قبل ذلك.

يمكن لكل عميل اختيار صاحب سلطة التحكّم نفسه بصورة مستقلّة. تسرد `Player.GetAllPlayers()` جميع اللاعبين لدى العملاء الآخرين بالإضافة إلى اللاعب المحلي، ويسند الخادم معرّفات الشبكة، لذا تكون قيمها متطابقة لدى جميع العملاء. وعند اختيار اللاعب صاحب أصغر معرّف شبكة، تتّفق جميع النسخ دون تبادل أي رسالة:

```csharp
static Player GetAuthority(Player ignore = null)
{
    Player best = null;
    foreach (Player p in Player.GetAllPlayers())
    {
        if (p == null || p == ignore) continue;
        if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
    }
    return best;
}

static bool IsAuthority(Player ignore = null)
{
    Player authority = GetAuthority(ignore);
    Player me = LocalPlayer.PlayerObject;
    return authority != null && me != null && authority == me;
}

public void OnPlayerJoined(Player player) { if (IsAuthority()) SendState(new short[] { player.GetNetworkId() }); }
public void OnPlayerLeft(Player player) { if (IsAuthority(player)) SendState(null); }
```

تُشترط نتيجة إيجابية من `IsAuthority()` للسماح بكل عملية كتابة، ويُشترط عند الاستقبال تحقّق `sender == GetAuthority()` لقبول الحالة. وعند معالجة `OnPlayerLeft` قد يظل اللاعب المغادر في القائمة، لذا يُمرّر بالوسيط `ignore`. وإذا كان صاحب سلطة التحكّم، يجتاز اللاعب صاحب أصغر معرّف بعده التحقّق فورًا ويرسل الحالة الموجودة لديه، فتظلّ الحالة متطابقة لدى الجميع. ويختلف ترتيب نتائج `GetAllPlayers()` بين العملاء، لذا يعتمد توزيع الأدوار مثل الفرق أو أدوار اللعب على فرز معرّفات الشبكة أو مقارنتها، دون الاعتماد على موضع اللاعب في القائمة.

| المحتوى | اللاعب الذي يتولّى سلطة التحكّم | طريقة التحقّق |
| --- | --- | --- |
| العالم | اللاعب صاحب أصغر معرّف شبكة | الدوال المساعدة أعلاه. |
| عنصر قابل للاستدعاء | اللاعب الذي استدعى العنصر | الشرط `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` لدى عميل اللاعب الذي استدعى العنصر، وعند الاستقبال تُقارَن قيمة `sender` بنتيجة `Prop.GetCurrentProp().GetSpawner()`. |
| الأفاتار | اللاعب الذي يرتديه، مع مراعاة حالة الأفاتارات الموضّحة أعلاه | تعيد `WasmUtils.GetOwnerContext()` القيمة `None` للأفاتارات في نسخة اللعبة الحالية، لذا تُقارَن نتيجة `Avatar.GetCurrentAvatar().GetWearer()` بقيمة `LocalPlayer.PlayerObject`. |

ويلائم بعض أنواع الحالة نمطان آخران. عندما يكتب كل لاعب بياناته الخاصة فقط (مثل نقاطه أو مقعده)، فلا حاجة إلى صاحب سلطة تحكّم. يرسل كل لاعب قيمته الخاصة، ولا يقبل المستلِمون بيانات أي لاعب إلا منه شخصيًا. وعندما يرسل اللاعبون إجراءات منفصلة (مثل إضافة نقطة)، تُرسل تلك الإجراءات بتسليم موثوق إلى صاحب سلطة التحكّم، فيطبّقها بحسب ترتيب وصولها ويرسل النتيجة إلى الآخرين. ويطبّق المثال في نهاية الصفحة هذا النمط.

## اللاعبون المنضمّون لاحقًا [#late-joiners]

لا تُعاد الرسائل السابقة. فلا يتلقّى العميل الذي ينضمّ إلى الجلسة، أو نسخة العنصر التي تُحمّل لاحقًا، إلا الرسائل المرسلة بعد التحميل. وتُسقط الرسائل التي تصل إلى عميل قبل أن يحمّل المحتوى المقصود. لذا يلزم أن يرسل أحد اللاعبين الحالة الراهنة عند ظهور لاعب جديد.

في العالم، يتولّى صاحب سلطة التحكّم ذلك في `OnPlayerJoined`، الذي يعمل لدى جميع العملاء الموجودين في الجلسة عند انضمام لاعب، كما توضّح الدالة المساعدة أعلاه. أما نسخة العنصر لدى عميل اللاعب الجديد فغالبًا ما تُحمّل بعد انضمامه بقليل، أي بعد فوات فرصة استقبال الحالة في تلك اللحظة. لذا يمكن للنسخة التي تُحمّل لاحقًا طلب الحالة بإرسال طلب من `Start` إلى اللاعب الذي استدعى العنصر، ليردّ بدوره على المرسِل. ويطبّق مثال العنصر أدناه هذه الطريقة.

## التحقّق من الرسائل الواردة [#checking-what-you-receive]

يمكن لأي لاعب في الجلسة حمّل عميله المحتوى أن يرسل إليه أي بيانات من البايتات، لذا تُعامل كل رسالة على أنها مدخلات تستلزم التحقّق.

| ما يجب التحقّق منه | السبب |
| --- | --- |
| المرسِل | لا تُقبل الحالة المشتركة إلا من صاحب سلطة التحكّم أو اللاعب الذي استدعى العنصر، ولا تُقبل بيانات لاعب بعينه إلا من ذلك اللاعب. |
| الطول والوسم | تطرح `BufferReader` استثناء `IndexOutOfRangeException` ("Cannot read 4 byte(s) at position 1; only 0 byte(s) remain.") عندما تكون الرسالة أقصر من المتوقع. لذا يُفحص `Remaining` قبل القراءة، أو توضع عمليات القراءة داخل `try` و`catch (Exception)`. |
| كل قيمة | تُقيّد الأعداد ضمن النطاق المستخدم وتُرفض الفهارس التي تقع خارج حدود المصفوفات. ولا تُخصّص مصفوفات أو سلاسل نصية اعتمادًا على عدد وارد في الرسالة دون وضع حدّ أقصى له. |
| الإجراءات المسموح للرسالة بتنفيذها | يجب ألا تمنح الرسالة مرسِلها أي شيء لا يحق له الحصول عليه. |

## الاختبار [#testing]

يعمل العالم الذي يُشغَّل باستخدام Build & Test دون اتصال بالشبكة. تقطع اللعبة اتصال العميل قبل تحميل العالم وتضعه في جلسة اختبار محلية (تظهر في تفاصيل الجلسة العبارة "You are currently in a local test instance.")، فلا يستطيع أحد آخر الانضمام إليها، ولا تغادر الرسائل المرسلة العميل. لذا يُختبر الاتصال عبر الشبكة في العالم المرفوع.

يتطلّب الاختبار عميلين في الجلسة نفسها، يستخدم الثاني حسابًا آخر. وتُسجّل كل عملية إرسال واستقبال مع معرّف شبكة المرسِل (`sender.GetNetworkId()`)، ثم تُختبر الحالات التي قد تعطّل النصوص البرمجية التي تستخدم الشبكة، ومنها انضمام لاعب بعد تغيّر الحالة، ومغادرة صاحب سلطة التحكّم، واستدعاء عنصر قبل وصول العميل الثاني، والتحقّق في نصوص الأفاتارات البرمجية مما إذا كانت نسخة الأفاتار لدى من يرتديه تشارك في الاتصال أصلًا.

## أمثلة [#examples]

يحتفظ النص البرمجي التالي للعالم برصيد نقاط مشترك. ويمكن لأي لاعب الضغط على الزر، ويتولّى صاحب سلطة التحكّم تطبيق التغيير وإرسال رصيد النقاط الجديد إلى الجميع، وإيصال الحالة الراهنة إلى المنضمّين حديثًا، ونقل سلطة التحكّم عند مغادرته.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// World script. One authority (the player with the lowest network ID) owns the score.
// Anyone can ask it to add a point; it applies the change and sends the new score to everyone.
public partial class SharedScore : WasmBehaviour
{
    const byte MsgScore = 1;      // authority -> everyone: the current score
    const byte MsgAddPoint = 2;   // anyone -> authority: please add a point

    int score;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a button.
    [ExternallyVisible]
    public void AddPoint()
    {
        if (IsAuthority())
        {
            score++;
            SendScore(null);
            return;
        }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgAddPoint);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // The authority catches newcomers up. In OnPlayerLeft the leaving player can
    // still be listed, so ignore them: if they were the authority, the next one
    // takes over and sends what it has.
    public void OnPlayerJoined(Player player)
    {
        if (IsAuthority()) SendScore(new short[] { player.GetNetworkId() });
    }

    public void OnPlayerLeft(Player player)
    {
        if (IsAuthority(player)) SendScore(null);
    }

    void SendScore(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgScore);
        w.Write(score);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        switch (tag)
        {
            case MsgScore:
                // Only the authority may set the score, and the message must be complete.
                if (sender != GetAuthority() || r.Remaining != 4) return;
                r.Read(out int value);
                if (value >= 0) score = value;
                break;
            case MsgAddPoint:
                if (!IsAuthority() || r.Remaining != 0) return;
                score++;
                SendScore(null);
                break;
        }
    }

    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

يتيح النص البرمجي التالي للعنصر القابل للاستدعاء للاعب الذي استدعاه التبديل بين الكائنات الفرعية. ولا تغيّر الحالة إلا النسخة لدى ذلك اللاعب، وتطلب النسخة التي تُحمّل لاحقًا الحالة منه.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

// Prop script. The spawner decides which variant (a child object) is shown. A copy
// that loads late asks the spawner, because nothing sent before it loaded is replayed.
public partial class PropVariant : WasmBehaviour
{
    const byte MsgState = 1;    // spawner -> others: the variant index
    const byte MsgRequest = 2;  // late copy -> spawner: please send the state

    public GameObject[] variants; // children of this prop

    int index;
    bool isSpawner;

    void Start()
    {
        isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += OnMessage;
        Apply();
        if (!isSpawner) AskSpawner();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= OnMessage;
    }

    // Wired to a CVRInteractable on the prop. Only the spawner's click changes it.
    [ExternallyVisible]
    public void NextVariant()
    {
        if (!isSpawner || variants == null || variants.Length == 0) return;
        index = (index + 1) % variants.Length;
        Apply();
        SendState(null);
    }

    void AskSpawner()
    {
        Player spawner = Prop.GetCurrentProp().GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgRequest);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    void SendState(short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MsgState);
        w.Write(index);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    void OnMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);
        if (tag == MsgRequest && isSpawner && sender != null)
        {
            SendState(new short[] { sender.GetNetworkId() });
        }
        else if (tag == MsgState && !isSpawner && r.Remaining == 4)
        {
            Player spawner = Prop.GetCurrentProp().GetSpawner();
            if (spawner == null || sender != spawner) return;
            r.Read(out int value);
            if (variants != null && value >= 0 && value < variants.Length)
            {
                index = value;
                Apply();
            }
        }
    }

    void Apply()
    {
        if (variants == null) return;
        for (int i = 0; i < variants.Length; i++)
            if (variants[i] != null) variants[i].SetActive(i == index);
    }
}
```

تستخدم أمثلة [عدّاد عبر الشبكة](examples/06-networked-counter.md) و[لعبة بالأدوار](examples/world/turn-based.md) و[لعبة تقمّص أدوار عبر الشبكة](examples/world/networked-rpg.md) و[رمي النرد](examples/prop/dice-roller.md) الأنماط نفسها في نصوص برمجية أكبر.

## صفحات ذات صلة [#related]

تشرح صفحة [BufferWriter وBufferReader](api/buffer-reader-writer.md) حزم البيانات، وتسرد صفحة [الأحداث](events.md) الحدثين `OnPlayerJoined` و`OnPlayerLeft`، وتشرح صفحة [برمجة العناصر القابلة للاستدعاء](prop-scripting.md) دور اللاعب الذي استدعى العنصر وسائر نسخه، وتجمع صفحة [الحدود](limits.md) جميع الميزانيات في مكان واحد.
