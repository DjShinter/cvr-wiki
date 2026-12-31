---
title: مرجع النقل من UdonSharp إلى CVR WASM
description: "مرجع لمنشئي محتوى VRChat يبيّن ما يقابل أصناف UdonSharp الأساسية وأحداثه وآليات الاتصال عبر الشبكة والملكية والإدخال في برمجة نصوص CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "14198d6f7af2"
---

تظل معظم الخبرة في UdonSharp مفيدة عند الانتقال من VRChat إلى ChilloutVR. يصرّف UdonSharp مجموعة محدودة من ميزات C# إلى الشيفرة الوسيطة لبيئة Udon في VRChat، بينما يصرّف CVR WASM لغة C# بميزاتها شبه الكاملة إلى WebAssembly، وتنفّذ اللعبة الشيفرة في بيئة معزولة مع حدّ زمني لكل استدعاء. وفي النظامين يُشتقّ صنف من صنف أساسي لمكوّن التشغيل، وتتوفر واجهة برمجية شبيهة بواجهة `Player`، وأحداث للاعبين والعناصر القابلة للاستدعاء والعوالم، وتبادل الرسائل عبر الشبكة.

يتركّز الاختلاف بين النظامين في جانبين. يزامن Udon الحقول تلقائيًا، بينما يتطلّب تبادل أيّ حالة مشتركة في WASM إرسال رسائل صريحة. ويدعم WASM الأنواع المعمّمة وLINQ والوراثة وtry/catch والتسلسل الثنائي، وهي ميزات لا يدعمها Udon. وتبيّن الجداول التالية ما يقابل كل وظيفة في النظام الآخر لتيسير نقل النصوص البرمجية جزءًا بعد آخر.

تستند المقارنة إلى UdonSharp (https://github.com/vrchat-community/UdonSharp )، وإلى الأصناف التي تُصرّف نصوص CVR بالاستناد إليها، وهي أصناف `CVR` و`WasmScripting` المرفقة بوحدة WASM في CCK.

## البنية العامة [#high-level-architecture]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| الصنف الأساسي | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (يجب تعريف الصنف على أنه `partial`) |
| بيئة التشغيل | آلة Udon الافتراضية (مخصّصة وتعتمد على المكدّس) | WebAssembly في بيئة معزولة مع حدّ زمني لكل استدعاء (راجع [الحدود](limits.md#compute-budget)) |
| ميزات اللغة | مجموعة فرعية من C# تفتقر إلى الأنواع المعمّمة والمفوّضين (في معظم الحالات) وLINQ وtry/catch | C# بميزاتها شبه الكاملة مع تصريف مسبق (الأنواع المعمّمة وLINQ وtry/catch والتنفيذ غير المتزامن على خيط واحد) |
| ناتج التصريف | تجميعة Udon مخزّنة في `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| عدد النصوص البرمجية لكل كائن | نص `UdonSharpBehaviour` واحد لكل مكوّن | وحدة نصوص برمجية واحدة لكل محتوى (عالم أو عنصر قابل للاستدعاء أو أفاتار)، تشترك فيها كل مكوّنات التشغيل بميزانية زمنية واحدة وقناة شبكة واحدة |
| الاستبطان | يُحاكى عبر تنفيذات صورية يولّدها المصرّف | معطّل افتراضيًا، ويمكن تفعيله بضبط `enableReflection` في `CCKWasmProjectDescriptor`، مما يزيد حجم الوحدة |
| خيوط التنفيذ | خيط تنفيذ واحد | خيط تنفيذ واحد، بلا خيوط لتنفيذ المهام في الخلفية |

تتناول صفحات [البنية](architecture.md) و[دورة حياة التشغيل](runtime-lifecycle.md) و[كتابة النصوص البرمجية](authoring.md) هذه الجوانب في CVR بمزيد من التفصيل.

## الصنف الأساسي في النظامين [#base-class-mapping]

```csharp
// UdonSharp (VRChat)
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;
using VRC.Udon;

public class Foo : UdonSharpBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

```csharp
// CVR WASM (equivalent shape)
using UnityEngine;
using WasmScripting;

public partial class Foo : WasmBehaviour
{
    public void Start() { }
    public void Update() { }
}
```

من التفاصيل التي يسهل إغفالها `partial`. وهي إلزامية في الأصناف المشتقّة من `WasmBehaviour`، لأن CCK يولّد الجزء المكمّل من الصنف الذي يستعيد قيم لوحة Inspector ويرسل الأحداث (راجع [كتابة النصوص البرمجية](authoring.md#create-a-behaviour)).

## المفاهيم [#concepts]

| المفهوم | UdonSharp | CVR WASM |
| --- | --- | --- |
| اللاعب المحلي | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| اللاعبون البعيدون | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| اسم العرض للاعب | `player.displayName` | `player.GetUsername()` |
| معرّف المستخدم الدائم | `player.userId` (مهمل في الواجهة العامة ولا يظل ثابتًا بين الجلسات) | `player.GetUserId()`، وتتطلّب إذن العالم `AccessUserIdentity` |
| معرّف الشبكة | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| الكائنات التي أُتلفت | `VRC.SDKBase.Utilities.IsValid(...)` | `obj == null` أو `obj.IsDestroyed()`. يمكن لنص العالم تغيير أي شيء في مشهد العالم الذي ينتمي إليه. |
| التحقّق من الملكية | `Networking.IsOwner(gameObject)` أو `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | لا توجد ملكية مستقلة لكل كائن GameObject. في العالم، يختار كل عميل بنفسه اللاعب صاحب أصغر معرّف شبكة ليتولّى سلطة التحكّم، فيتّفق العملاء جميعًا على اللاعب نفسه (راجع [أنماط تحديد سلطة التحكّم](networking.md#authority-patterns)). ولا تعيد `Networking.GetInstanceOwner()` لاعبًا فعليًا في نسخة اللعبة الحالية. في العنصر القابل للاستدعاء، يدلّ تحقّق الشرط `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` على أن اللاعب المحلي هو من استدعى العنصر |
| نقل الملكية | `Networking.SetOwner(player, gameObject)` | لا يوجد مقابل مدمج في الواجهة البرمجية. عند اعتماد أصغر معرّف شبكة، تنتقل سلطة التحكّم تلقائيًا في `OnPlayerLeft` حين يغادر صاحبها. |
| التسجيل في السجل | `Debug.Log(...)` | `Debug.Log(...)`، وتُكتب الرسائل في ملف اللعبة `Player.log` (راجع [أخطاء التصريف وتنقيح الأخطاء](errors-and-debugging.md#where-the-log-is)) |

ترد واجهة اللاعب كاملة في [قسم Player في واجهة CVR البرمجية](api/cvr-bindings.md#player)، وترد قواعد الملكية والنطاق في صفحة [الأذونات](permissions.md).

## الاستدعاءات الراجعة للأحداث [#event-callbacks]

| حدث UdonSharp | المقابل في CVR WASM | ملاحظات |
| --- | --- | --- |
| `Start`، `Update`، `LateUpdate`، `FixedUpdate` | الأسماء نفسها | يتيح WASM أيضًا `PostUpdate` و`PostLateUpdate` و`PostFixedUpdate` لتنفيذ الشيفرة بعد أنظمة Unity وCVR (راجع [ترتيب التنفيذ](events.md#execution-order)) |
| `OnEnable`، `OnDisable`، `OnDestroy` | الأسماء نفسها | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | نوع المعامل مختلف |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | يختلف الاسم بإضافة اللاحقة `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | يقبل الحدث في CVR وسيطًا واحدًا، فلا يحدّد أيّ مكوّن Collider دخله اللاعب. ولا يُطلَق حدث Unity ‏`OnTriggerEnter(Collider)` عند دخول مكوّنات Collider الخاصة باللاعبين. يلزم تخصيص كائن GameObject مستقل ونص برمجي مستقل لكل حيّز تشغيل (راجع [أحداث اللاعبين](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | الاسم نفسه | حدث فيزيائي من Unity يعمل بالطريقة نفسها |
| `OnCollisionEnter(Collision)` | الاسم نفسه | |
| `OnPickup`، `OnDrop` (VRCPickup) | لا مقابل مباشر | يُربط التفاعل في CVR عبر `CVRPointer` أو `CVRInteractable` واستدعاءات UnityEvent الدائمة |
| `OnPreSerialization`، `OnDeserialization` | لا مقابل | يزامن Udon تلقائيًا، بينما يعتمد CVR على إرسال الرسائل وتلقّيها صراحةً عبر `Networking.SendMessage` و`OnReceiveMessage` |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | يتوفر `OnInstanceOwnerChange(CVR.Player)`، لكن `Networking.GetInstanceOwner()` لا تعيد لاعبًا فعليًا في نسخة اللعبة الحالية، لذا يعتمد تحديد سلطة التحكّم على أصغر معرّف شبكة وتنتقل في `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | باستخدام `CVRInput`، تُقرأ نتيجة `CVRInput.GetButtonDown(CVRButton.Jump)` في `Update`، أو يُشترك في `OnInputReady` |
| `OnAvatarEyeHeightChanged` | لا مقابل مباشر | تُقرأ قيمة `LocalPlayer.PlayerObject.GetCurrentHeight()` ويحسب النص البرمجي الفرق |
| `OnStationEntered(VRCPlayerApi)` | لا مقابل مباشر | يعتمد CVR على مكوّنات الكراسي والمقاعد، ولا توجد واجهة محطّات مدمجة في اللعبة |
| `VRCPlayerApi.IsUserInVR()` | لا مقابل مباشر. يمكن الاستدلال من `LocalPlayer.GetPlaySpaceOffset()`، إذ تعيد اللعبة إزاحة صفرية دائمًا في وضع سطح المكتب، وتصبح الإزاحة غير صفرية بمجرد تحرّك لاعب الواقع الافتراضي داخل مساحة لعبه. وتظل الإزاحة صفرية أيضًا لدى لاعب واقع افتراضي يقف ساكنًا في مركز التتبّع تمامًا. |

تسرد صفحة [الأحداث](events.md) جميع أحداث CVR.

## الاتصال عبر الشبكة [#networking]

تظهر أبرز الفروق بين النظامين في طريقة الاتصال عبر الشبكة.

### مزامنة الحالة عبر الشبكة في Udon [#networked-state-udons-approach]

```csharp
// UdonSharp
using UdonSharp;
using UnityEngine;
using VRC.SDKBase;

[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced(UdonSyncMode.None)] public int count;

    public override void OnDeserialization() { UpdateUi(); }

    public void Increment()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

يتولّى Udon تحديد صيغة النقل وجدولة التسلسل ومزامنة الحالة لدى اللاعبين الذين ينضمّون متأخّرين. وفي CVR يلزم تنفيذ هذه المهام في النص البرمجي.

### مزامنة الحالة عبر الشبكة في CVR [#networked-state-cvrs-approach]

```csharp
// CVR WASM: explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    private int count;
    private const byte MSG_COUNT = 1;

    void Start()   { Networking.OnReceiveMessage += OnNet; }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void OnClicked()
    {
        if (!IsAuthority()) return;              // only the authority writes
        count++;
        Broadcast();
    }

    // The authority sends the count to newcomers, and the next one takes over
    // when it leaves (the leaving player can still be listed here).
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player)   { if (IsAuthority(player)) Broadcast(); }

    // GetInstanceOwner() returns no real player in the current game build,
    // so every client picks the player with the lowest network id.
    private static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
        {
            if (p == null || p == ignore) continue;
            if (best == null || p.GetNetworkId() < best.GetNetworkId()) best = p;
        }
        return best;
    }

    private static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore);
        Player me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }

    private void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_COUNT);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
    }

    private void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        r.Read(out byte tag);
        if (tag != MSG_COUNT) return;
        Player authority = GetAuthority();
        if (authority == null || sender != authority) return;
        r.Read(out count);
    }
}
```

يتطلّب هذا الأسلوب تصميم بروتوكول واختيار SendType والتحقّق من أن المرسِل هو صاحب سلطة التحكّم. ويعدّ فريق CVR ذلك ميزة، إذ يصبح استهلاك عرض النطاق قابلًا للتوقّع ولا يجري تبادل بيانات تلقائيًا في الخلفية، وإن زاد مقدار شيفرة الإعداد. يقدّم [مثال العدّاد المتزامن عبر الشبكة](examples/06-networked-counter.md) تطبيقًا كاملًا، وتشرح صفحة [BufferReader وBufferWriter](api/buffer-reader-writer.md) طريقة تجميع البيانات، وتبيّن صفحة [الاتصال عبر الشبكة](networking.md) ميزانيات الإرسال وقواعد إسقاط الرسائل.

### نموذج الملكية [#ownership-model]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| مستوى الملكية | لكل `GameObject` | لا توجد ملكية مدمجة. يختار النص البرمجي صاحب سلطة تحكّم واحدًا للجلسة بأكملها |
| تولّي الملكية | `Networking.SetOwner(player, gameObject)` | لا يمكن طلب الملكية. يتولّى سلطة التحكّم صاحب أصغر معرّف شبكة |
| التخلّي عن الملكية | تلقائي عند قطع الاتصال | تلقائي عند قطع الاتصال، ويتولّى اللاعب التالي في ترتيب معرّفات الشبكة تصاعديًا السلطة في `OnPlayerLeft` |
| الاستعلام | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | دالة مساعدة مخصّصة `GetAuthority()` / `IsAuthority()` تعتمد على `Player.GetAllPlayers()` |
| حدث نقل سلطة التحكّم | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`، مع تمرير اللاعب المغادر بوصفه اللاعب الذي يجب تجاهله |

لجلسة CVR مالك، لكن واجهة النصوص البرمجية لا تتيح الاستعلام عنه في نسخة اللعبة الحالية. فالدالة `Networking.GetInstanceOwner()` تنفيذ صوري لا يعيد لاعبًا فعليًا، ولا يُطلَق حدث `OnInstanceOwnerChange` إلا عند تغيّر المالك، لذلك لا يصلح أيّ منهما لتحديد صاحب سلطة التحكّم. وتشرح صفحة [أنماط تحديد سلطة التحكّم](networking.md#authority-patterns) الدالة المساعدة التي تحلّ محلّهما باختيار صاحب أصغر معرّف شبكة. ومعرّفات الشبكة متطابقة لدى جميع العملاء، لكن ترتيب اللاعبين في قائمة `Player.GetAllPlayers()` يختلف بينهم، لذا يجب ألّا تُسنَد الأدوار بحسب مواضع اللاعبين فيها.

في نصوص العناصر القابلة للاستدعاء، يدلّ تحقّق الشرط `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` على ملكية اللاعب المحلي للعنصر، أي أنه هو من استدعاه. أمّا نصوص الأفاتارات، فيكون سياق المالك فيها `None` في نسخة العميل الحالية (راجع [الأذونات](permissions.md)).

### الأحداث المخصّصة بين العملاء [#custom-events-across-clients]

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM: wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

لحصر الإرسال في صاحب سلطة التحكّم، يُحدّد اللاعب باستخدام الدالة المساعدة `GetAuthority()`، ثم تُمرّر المصفوفة `new short[] { owner.GetNetworkId() }` في الوسيط `playerIds`.

## الإدخال [#input]

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (يعمل في U# رغم قيود VRC) | تُقارَن نتيجة `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` بنتيجة `WasButtonDown` لاكتشاف الضغط (تُرجع `WasPressedThisFrame` القيمة المنطقية الدالّة على حدوث الضغط أيضًا عند إفلات الزر في وحدة CCK الحالية) |
| أحداث الإدخال في VRC (`OnInputJump`، `OnInputMoveHorizontal`، وغيرها) | تُقرأ `CVRInput.Movement` و`CVRInput.Look` و`CVRInput.InteractRight` وغيرها من داخل `Update` |
| ضبط المدخلات عبر `UdonInputEventArgs.floatValue` | تُكتب المدخلات باستخدام `CVRInput.SetMovement(...)`، ولا يسري التغيير إلا من نصوص العوالم |

تشرح صفحة [واجهة إدخال CVR](api/cvr-input.md) متى تُحدَّث قيم المدخلات وأيّ النصوص البرمجية يُسمح لها بالكتابة فيها.

## تخزين البيانات [#storage]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| ملف حفظ دائم للعالم | لا توجد آلية مدمجة، ويُستخدم URL أو VRCString عبر خدمات خارجية للالتفاف على ذلك | `WasmScripting.FileStorage` مخصّصة لنصوص العوالم، بعد موافقة اللاعب وضمن حصّة تخزين يختارها |
| حفظ البيانات لكل لاعب بين الجلسات | لا توجد آلية مدمجة | متاح ضمن آلية التخزين السابقة، إذ تُخزّن الملفات على حاسوب كل لاعب، فتكون بيانات الحفظ خاصة به بالفعل |
| الحالة خلال الجلسة | حقول `[UdonSynced]` | حقول عادية يحتفظ كل عميل بقيمها محليًا، مع استخدام `Networking.SendMessage` لمشاركتها |

تُعدّ إمكانية حفظ البيانات بين الجلسات في العالم نفسه من مزايا تخزين الملفات في CVR. وتشرح صفحة [تخزين الملفات](file-storage.md) هذه الآلية، ويعرض مثالَا [لعبة التقدّم التلقائي](examples/world/idle.md) و[لعبة تقمّص الأدوار](examples/world/rpg.md) طريقة استخدامها.

## طلبات HTTP والإدخال والإخراج الخارجي [#http--external-io]

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| طلبات الويب | `VRCImageDownloader` / `VRCStringDownloader`، بإمكانات محدودة ونطاقات مسموح بها | لا توجد واجهة HTTP برمجية للنصوص في نسخة اللعبة الحالية. ويتوفر إذنا العالم `HttpApiAllowed` و`HttpAllowedDomains`، لكن اللعبة تكتفي بحفظهما. راجع [أذونات العالم](world-permissions.md). |
| تحميل الأنسجة من عنوان URL | `VRCImageDownloader.DownloadImage` | غير ممكن حاليًا، لذا تُرفق الأنسجة مع العالم |
| مقابس الشبكة الخام | غير ممكنة | غير ممكنة |

## ميزات اللغة [#language-features]

| الميزة | UdonSharp | CVR WASM |
| --- | --- | --- |
| الأنواع المعمّمة (`List<T>`، `Dictionary<K,V>`) | دعم جزئي للأنواع المدمجة فقط، دون أنواع معمّمة مخصّصة | مدعومة بالكامل (عبر NativeAOT) |
| LINQ | غير مدعومة | مدعومة بالكامل |
| `try` / `catch` / `finally` | دعم محدود أو معطّل | مدعومة بالكامل. تُلتقط الاستثناءات باستخدام `Exception` ثم تُقرأ نتيجة `e.GetBaseException()`، لأن أخطاء اللعبة ونسخ تنقيح الأخطاء تغيّر نوع الاستثناء (راجع [الاستثناءات في النص البرمجي](errors-and-debugging.md#exceptions-in-your-script)) |
| `async` / `await` | غير مدعومتين | تُصرّف الشيفرة، لكن التنفيذ كله يجري على خيط واحد، فلا يتيح تنفيذ مهام بالتوازي |
| الأصناف المخصّصة (التي ليست مكوّنات تشغيل) | عبر `[System.Serializable]` وفق قواعد محدّدة | يُعرّف الصنف أو البنية باستخدام `[System.Serializable]` و`partial`، ويجب أن يكون كل حقل فيه قابلًا للتسلسل، وإلا يُتجاهل النوع بأكمله (راجع [التسلسل](serialization.md#your-own-classes-and-structs)). ينجح البناء أيضًا مع وضع `[WasmSerialized]` على الصنف، لكن Unity حينئذ لا يعرض الحقل ولا يحفظه. |
| الواجهات | غير مدعومة | مدعومة |
| الوراثة | الاشتقاق المباشر من `UdonSharpBehaviour` فقط (دون أنواع مجرّدة وسيطة) | سلسلة وراثة بأيّ طول، بما فيها الأصناف المجرّدة الوسيطة |
| `struct` | دعم جزئي | دعم كامل يشمل البنى المخصّصة للقراءة فقط وبنى السجلّات |
| المفوّضون / `Action` / `Func` | غير مدعومة | مدعومة |
| Unsafe والمؤشّرات | غير مدعومة | مسموح بها، وتشير المؤشّرات إلى مواقع في ذاكرة النص البرمجي نفسه |
| الاستبطان | يُحاكى من أجل `GetProgramVariable` و`SendCustomEvent` فقط | معطّل افتراضيًا، ويُفعّل بضبط `enableReflection` في `CCKWasmProjectDescriptor` |
| `Span<T>` / `ReadOnlySpan<T>` | غير مدعومين | مدعومان بالكامل، وتصل رسائل الشبكة ومحتويات الملفات على هيئة نطاقات بيانات |

عمومًا، إذا أعاق أحد قيود UdonSharp تنفيذ الشيفرة، فمن المرجّح أن تعمل صيغة C# العادية منها في WASM. وأما العكس فأقل شيوعًا.

## السمات [#attributes]

| سمة UdonSharp | المقابل في CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | لا مقابل، ويُستخدم إرسال الرسائل عبر الشبكة صراحةً |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | لا ينطبق |
| `[FieldChangeCallback("PropertyName")]` | يُنفّذ في النص البرمجي بتغليف الحقل في خاصية تتولّى دالة ضبطها تنفيذ الإجراءات المصاحبة لتغيير القيمة |
| `[RecursiveMethod]` | لا حاجة إليها، إذ يدعم WASM استدعاء الدالة نفسها بالطريقة المعتادة |
| `[SerializeField]` | تعمل كما في Unity، فيظهر الحقل الخاص في لوحة Inspector وتصل قيمته إلى النص البرمجي |
| `[HideInInspector]`، `[Header]`، `[Tooltip]`، `[Range]`، `[Space]` | مدعومة، لكنها تُزال من وحدة WASM ما لم يُضَف `UNITY_EDITOR_ATTRIBUTES` إلى رموز التصريف في المشروع. راجع [السمات المتاحة](api/available-attributes.md). |
| `[ExternallyVisible]` | إلزامية لكل دالة تستدعيها اللعبة بالاسم، سواء عبر مستمعي UnityEvent الدائمين (Button.onClick وغيره) أو إجراءات Method Call في `CVRInteractable`. توضع السمة على دالة عامة بلا وسائط أو بوسيط واحد من النوع `int` أو `float` أو `string` أو `bool` أو `Object`. في غيابها لا يحدث شيء عند الاستدعاء ولا يظهر خطأ. لا يمكن لأحداث الحركة استدعاء نص برمجي مباشرةً، إذ تزيل اللعبة جميع أحداث الحركة باستثناء قائمة قصيرة من الأحداث المدمجة. لذا يُسمّى الحدث `CustomTrigger` ويُضاف مكوّن `CVRInteractable` إلى الكائن الذي يحمل Animator، مع إجراء On Custom Trigger ينفّذ عملية Method Call. لا تحتاج أحداث دورة الحياة (`Start`، `Update`، وغيرها) وأحداث اللعبة (`OnPlayerJoined`، `OnPlayerLeft`، وغيرها) إلى هذه السمة، إذ تتعرّف إليها اللعبة بأسمائها. راجع [استدعاء النصوص البرمجية من أحداث Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## أنماط النقل الشائعة [#common-porting-patterns]

### عدّاد بالمزامنة اليدوية [#manual-sync-counter]

Udon:

```csharp
[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]
public class Counter : UdonSharpBehaviour
{
    [UdonSynced] public int count;
    public override void OnDeserialization() => display.text = $"{count}";
    public void Bump()
    {
        if (!Networking.IsOwner(gameObject))
            Networking.SetOwner(Networking.LocalPlayer, gameObject);
        count++;
        RequestSerialization();
    }
}
```

CVR (صاحب سلطة تحكّم واحد له أصغر معرّف شبكة):

```csharp
using System;
using CVR;
using TMPro;
using WasmScripting;

// World script. Any player can call Bump; the authority applies it and sends the count to everyone.
public partial class Counter : WasmBehaviour
{
    public TMP_Text display;
    private int count;
    private const byte MsgCount = 1, MsgBump = 2;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (IsAuthority()) { count++; Broadcast(); return; }
        Player authority = GetAuthority();
        if (authority == null) return;
        using var w = new BufferWriter(1);
        w.Write(MsgBump);
        Networking.SendMessage(w, new short[] { authority.GetNetworkId() }, SendType.Reliable);
    }

    // Catch newcomers up, and let the next authority resend when the current one leaves.
    public void OnPlayerJoined(Player player) { if (IsAuthority()) Broadcast(); }
    public void OnPlayerLeft(Player player) { if (IsAuthority(player)) Broadcast(); }

    void OnNet(Player sender, Span<byte> msg)
    {
        var r = new BufferReader(msg);
        if (r.Remaining < 1) return;
        r.Read(out byte tag);
        if (tag == MsgBump && r.Remaining == 0 && IsAuthority()) { count++; Broadcast(); }
        else if (tag == MsgCount && r.Remaining == 4 && sender == GetAuthority()) { r.Read(out count); Refresh(); }
    }

    void Broadcast()
    {
        using var w = new BufferWriter(8);
        w.Write(MsgCount);
        w.Write(count);
        Networking.SendMessage(w, null, SendType.Reliable);
        Refresh();
    }

    void Refresh() { if (display != null) display.text = $"{count}"; }

    // The lowest network id authority, as on the Networking page.
    static Player GetAuthority(Player ignore = null)
    {
        Player best = null;
        foreach (Player p in Player.GetAllPlayers())
            if (p != null && p != ignore && (best == null || p.GetNetworkId() < best.GetNetworkId())) best = p;
        return best;
    }

    static bool IsAuthority(Player ignore = null)
    {
        Player authority = GetAuthority(ignore), me = LocalPlayer.PlayerObject;
        return authority != null && me != null && authority == me;
    }
}
```

يشرح [مثال العدّاد المتزامن عبر الشبكة](examples/06-networked-counter.md) نمط تحديد سلطة التحكّم خطوة بخطوة.

### لوحة نتائج بقائمة اللاعبين [#player-list-scoreboard]

Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

تعمل `Player.GetAllPlayers()` في العوالم والعناصر القابلة للاستدعاء والأفاتارات. وإذا كان النص البرمجي يحتفظ بقائمة اللاعبين، فيُفضّل تحديثها عند حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft` بدلًا من الاستعلام المتكرّر عنها.

### المحطّة أو الكرسي [#station--chair]

يتضمّن Udon محطّات مدمجة (`VRCStation`)، ولا مقابل لها في CVR. وتُستخدم بدلًا منها مكوّنات الكراسي والمقاعد الخاصة باللعبة (مكوّن CCK ‏`CVRSeat`)، وتُربط بمكوّن `WasmBehaviour` عبر أحداث UnityEvent. يقتصر دور نص WASM على الاستماع إلى UnityEvent، أما عملية الجلوس نفسها فتديرها اللعبة.

## ميزات يصعب نقلها مباشرةً [#things-that-dont-port-cleanly]

| ميزة Udon | الوضع في CVR |
| --- | --- |
| تنعيم المزامنة في Udon | تجري `[UdonSynced(UdonSyncMode.Linear)]` و`Smooth` استيفاءً لقيم الفاصلة العائمة المتزامنة. ولا مقابل لهما في CVR، لذا يُنفّذ الاستيفاء في النص البرمجي بالاعتماد على التوقيت المحلي والحالة المستلَمة. |
| طبقة التفاعل في VRChat (`OnInteract`، `OnPickup`، `OnPickupUseDown`) | يستخدم CVR مكوّنَي CCK ‏`CVRPointer` و`CVRInteractable` المُرتبطين عبر استدعاءات UnityEvent الدائمة. |
| المحطّات | لا تتوفر مدمجة في CVR. تُستخدم مكوّنات المقاعد في CCK. |
| مفهوم التوافق مع Quest في VRChat | تُرفق نصوص WASM بنفس الصيغة على جميع المنصات، من دون نسخ مخصّصة لكل منصة. |
| التحميل من عناوين URL | لا توجد واجهة HTTP برمجية للنصوص في CVR بعد، ولا تتوفر إلا مؤشّرات الأذونات الخاصة بها في العالم. لذا يلزم إرفاق المحتوى مع العالم بدلًا من تنزيله حاليًا. |
| `OnPlayerHeldItemPickupDrop` | لا مقابل. |

## ميزات في CVR غير متوفرة في Udon [#things-cvr-has-that-udon-doesnt]

| الميزة | فائدتها |
| --- | --- |
| `FileStorage` | بيانات حفظ دائمة لكل عالم. |
| دعم واسع لميزات لغة C# | الأنواع المعمّمة وLINQ والتنفيذ غير المتزامن والدعم الكامل لـ try/catch. |
| أحداث في مراحل تنفيذ محدّدة | `PostUpdate` / `PostLateUpdate` / `PostFixedUpdate`، وتُنفّذ بعد جميع أنظمة Unity وCVR. |
| `BufferWriter` / `BufferReader` | تجميع بيانات رسائل الشبكة بصيغة ثنائية مقتضبة. |
| واجهة `WorldPermissions` البرمجية | إمكانات يوافق عليها اللاعب لكل عالم، وهي معرّفات المستخدمين الفعلية وتخزين الملفات وحصّته. |
| `CVRInput` مع صلاحية الكتابة (لنصوص العوالم فقط) | التحكّم برمجيًا في مدخلات اللاعب المحلي. |
| وحدة نصوص برمجية واحدة لكل محتوى (عوضًا عن وحدة لكل مكوّن) | تتبادل مكوّنات التشغيل في العالم الحالة مباشرةً، من دون برنامج مستقل لكل مكوّن. |
| تضمين قيم لوحة Inspector عند البناء | تصل قيم الحقول من لوحة Inspector إلى النص البرمجي من دون استبطان. |

## إمكانية إنشاء طبقة تحويل بين النظامين [#is-a-translation-layer-feasible]

لا يُعدّ التحويل الحرفي للشيفرة من UdonSharp إلى WASM عمليًا، نظرًا إلى اختلاف بيئتي التشغيل في جوانب أساسية. فملكية كل كائن GameObject على حدة في Udon لا مقابل مباشر لها في WASM، ويعتمد البديل المناسب على نموذج التحكم المطلوب، سواء أكان صاحب سلطة تحكّم واحدًا (له أصغر معرّف شبكة) أم اللاعب الذي استدعى العنصر أم تحكّمًا موزّعًا بين العملاء. ويتطلّب كل حقل `[UdonSynced]` قرارات تصميم لا تستطيع أداة التحويل استنتاجها (وتيرة البث، وإرسال فروق الحالة أو لقطات منها، والتعامل مع اللاعبين الذين ينضمّون متأخّرين). وبما أن Udon يعطّل الأنواع المعمّمة وLINQ وtry/catch، فلا تستخدمها نصوص Udon أصلًا، وقد تتعطّل الشيفرة عند نقلها في الاتجاه المعاكس.

يمكن نقل النصوص يدويًا بالاستعانة بهذا المرجع والأمثلة المرافقة. وتعرض [الأمثلة](/wasm/examples/) أنماطًا مألوفة لمن سبق له استخدام Udon (عدّاد نقرات، ولعبة بالأدوار، وحالة متزامنة عبر الشبكة، وتخزين الملفات)، وتكشف [أداة التحقّق من النصوص البرمجية](validator.mdx) أكثر الأخطاء شيوعًا عند النقل من UdonSharp، وهي الوصول إلى الخصائص (مثل `player.displayName` بدلًا من `player.GetUsername()`) واستدعاءات الملكية والأنواع غير المتاحة عبر الربط.

## صفحات ذات صلة [#related]

تشرح صفحة [البنية](architecture.md) تركيبة بيئة تشغيل WASM، وتبيّن صفحة [الأذونات](permissions.md) الاستدعاءات والكائنات المسموح بها في العوالم والعناصر القابلة للاستدعاء والأفاتارات. وتضمّ صفحة [الأحداث](events.md) جميع الأحداث وتواقيعها، وتتناول صفحة [الاتصال عبر الشبكة](networking.md) إرسال الرسائل وتلقّيها. وتضمّ صفحة [الأمثلة](/wasm/examples/) أنماطًا جاهزة للاختبار لتلبية احتياجات شائعة في اللعب، وتبيّن صفحة [واجهات غير متاحة](api/not-exposed.md) ما تحظره البيئة المعزولة في CVR.
