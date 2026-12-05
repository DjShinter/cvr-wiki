---
title: مقابلات UdonSharp في CVR WASM
description: "مرجع لمنشئي محتوى VRChat يوضّح ما يقابل الأصناف الأساسية والأحداث والاتصال عبر الشبكة والملكية والإدخال من UdonSharp في نصوص CVR WASM."
tags: [wasm, udonsharp, porting, mapping]
sourceHash: "73453739e0e9"
---

إذا كنت معتادًا على إنشاء المحتوى في VRChat، فستستفيد في CVR من معظم ما تعلّمته عن UdonSharp. يصرّف UdonSharp مجموعة محدودة من ميزات C# إلى شيفرة Udon الوسيطة في VRChat. أما نصوص CVR WASM فتستخدم مجموعة أوسع من ميزات C#، ويصرّفها NativeAOT إلى WebAssembly لتعمل في Wasmtime. في الحالتين تشتق صنفًا من صنف أساسي لمكوّن التشغيل، وتستخدم واجهة شبيهة بواجهة `Player` وأحداثًا للاعبين والعناصر القابلة للاستدعاء والعوالم، ويمكنك تبادل الرسائل عبر الشبكة.

يختلف النظامان في جانبين رئيسيين. يزامن Udon الحقول نيابةً عنك، بينما يتطلّب WASM رسائل صريحة لأي حالة مشتركة. ويدعم WASM الأنواع المعمّمة وLINQ والوراثة وtry/catch والحفظ الثنائي بالتسلسل، وهي ميزات لا يدعمها Udon. تبيّن الجداول أدناه ما يقابل كل ميزة حتى تتمكّن من نقل نصوصك البرمجية جزءًا بعد آخر.

تستند المقارنة إلى UdonSharp (https://github.com/vrchat-community/UdonSharp) وإلى أصناف التنفيذ الصوري في `CVR` و`WasmScripting` في جانب CVR، وهي أصناف تأتي في `Assembly-CSharp.dll` مع حزمة CCK Wasm.

## نظرة عامة على البنية

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| الصنف الأساسي | `UdonSharpBehaviour : MonoBehaviour` | `WasmBehaviour : MonoBehaviour` (يجب تعريف الصنف على أنه `partial`) |
| بيئة التشغيل | آلة Udon الافتراضية (مخصّصة وتعتمد على المكدّس) | Wasmtime 34 مع مقاطعة التنفيذ باستخدام عدّاد الحِقب |
| ميزات اللغة | مجموعة فرعية من C# بلا أنواع معمّمة، وبلا دعم للمفوّضين في معظم الحالات، وبلا LINQ أو try/catch | C# كاملة عبر NativeAOT (الأنواع المعمّمة وLINQ وtry/catch والتنفيذ غير المتزامن على خيط تنفيذ واحد) |
| ناتج التصريف | تجميعة Udon مخزّنة في `UdonSharpProgramAsset` (`.asset`) | `Assets/WasmModule.wasm` |
| عدد النصوص البرمجية لكل كائن | نص `UdonSharpBehaviour` واحد لكل مكوّن | آلة افتراضية واحدة لكل جذر محتوى (شخصية افتراضية أو عنصر قابل للاستدعاء أو عالم) تشترك فيها عدة مكوّنات تشغيل |
| الاستبطان | يُحاكى بتنفيذات صورية يولّدها المصرّف | معطّل افتراضيًا (`<IlcDisableReflection>true</IlcDisableReflection>`) ويمكن تفعيله لكل مشروع على حدة |
| خيوط التنفيذ | خيط تنفيذ واحد | خيط تنفيذ واحد (خيوط تنفيذ WASM معطّلة) |

لمزيد من التفاصيل عن جانب CVR، راجع [البنية](architecture.md) و[دورة حياة التشغيل](runtime-lifecycle.md) و[كتابة النصوص البرمجية](authoring.md).

## ما يقابل الصنف الأساسي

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

تذكّر كتابة `partial`. تحتاج إليها الأصناف المشتقة من `WasmBehaviour` لأن مولّد الشيفرة ينشئ تعريفًا جزئيًا مكمّلًا يتولّى الحفظ بالتسلسل (راجع [كتابة النصوص البرمجية](authoring.md#create-a-behaviour)).

## المفاهيم

| المفهوم | UdonSharp | CVR WASM |
| --- | --- | --- |
| اللاعب المحلي | `Networking.LocalPlayer` → `VRCPlayerApi` | `CVR.LocalPlayer.PlayerObject` → `CVR.Player` |
| اللاعبون البعيدون | `VRCPlayerApi.GetPlayers(array)` | `CVR.Player.GetAllPlayers()` / `GetRemotePlayers()` |
| اسم العرض للاعب | `player.displayName` | `player.GetUsername()` |
| معرّف المستخدم الدائم | `player.userId` (لم يعد موصىً به في الواجهة العامة ولا يظل ثابتًا بين الجلسات) | `player.GetUserId()`، ويتطلّب إذن العالم `AccessUserIdentity` |
| معرّف الشبكة | `player.playerId` (int) | `player.GetNetworkId()` (short) |
| العالم أو المشهد | `VRC.SDKBase.Utilities.IsValid(...)` | يقع المشهد دائمًا في نطاق "Self" من منظور نص العالم. تجد دوال قراءة خصائص العالم في `CVR.World` |
| هل أنت المالك؟ | `Networking.IsOwner(gameObject)` أو `Networking.GetOwner(gameObject) == Networking.LocalPlayer` | لا توجد ملكية على مستوى كل GameObject. في العالم، يختار كل عميل اللاعب صاحب أصغر معرّف شبكة ليتولّى سلطة التحكّم، فيصل الجميع إلى الاختيار نفسه (راجع [أنماط تحديد سلطة التحكّم](networking.md#authority-patterns)). لا تعيد `Networking.GetInstanceOwner()` لاعبًا فعليًا في بنية اللعبة الحالية. في العنصر القابل للاستدعاء، استخدم `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` للتحقّق من أن اللاعب هو من استدعى العنصر |
| نقل الملكية | `Networking.SetOwner(player, gameObject)` | لا توجد آلية مدمجة تقابلها. إذا اخترت صاحب أصغر معرّف شبكة ليتولّى سلطة التحكّم، تنتقل السلطة تلقائيًا في `OnPlayerLeft` عند مغادرته. |
| التسجيل في السجل | `Debug.Log(...)` | `Debug.Log(...)` (يربطها `WasmScripting.Bindings.Manual.DebugLinks` يدويًا) |

تجد واجهة اللاعب كاملة في [Player ضمن دوال مضيف CVR](api/cvr-bindings.md#player)، وقواعد الملكية والنطاق في [الأذونات](permissions.md).

## الاستدعاءات الراجعة للأحداث

| حدث UdonSharp | المقابل في CVR WASM | ملاحظات |
| --- | --- | --- |
| `Start`، `Update`، `LateUpdate`، `FixedUpdate` | الأسماء نفسها | يتيح WASM أيضًا `PostUpdate` و`PostLateUpdate` و`PostFixedUpdate` للتنفيذ بعد أنظمة Unity وCVR (راجع [ترتيب التنفيذ](events.md#execution-order)) |
| `OnEnable`، `OnDisable`، `OnDestroy` | الأسماء نفسها | |
| `OnPlayerJoined(VRCPlayerApi)` | `OnPlayerJoined(CVR.Player)` | نوع المعامل مختلف |
| `OnPlayerLeft(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | |
| `OnPlayerRespawn(VRCPlayerApi)` | `OnPlayerRespawned(CVR.Player)` | لاحظ اللاحقة `-ed` |
| `OnPlayerTriggerEnter(VRCPlayerApi)` | `OnPlayerTriggerEnter(CVR.Player)` | في CVR، تقبل الدالة وسيطًا واحدًا، فلا تخبرك بأيّ حيّز تشغيل أطلق الحدث. استخدم `OnTriggerEnter(Collider)` من Unity لتلقّي الحدث على الحيّز المعنيّ (راجع [أحداث اللاعبين](events.md#player-events)). |
| `OnTriggerEnter(Collider)` | الاسم نفسه | حدث فيزيائي من Unity يعمل بالطريقة نفسها |
| `OnCollisionEnter(Collision)` | الاسم نفسه | |
| `OnPickup`، `OnDrop` (VRCPickup) | لا مقابل مباشر | يربط CVR التفاعل عبر `CVRPointer` أو `CVRInteractable` واستدعاءات UnityEvent الدائمة |
| `OnPreSerialization`، `OnDeserialization` | لا مقابل | يزامن Udon تلقائيًا. في CVR، استخدم `Networking.SendMessage` و`OnReceiveMessage` لإرسال الرسائل وتلقّيها صراحةً |
| `OnOwnershipTransferred(VRCPlayerApi)` | `OnPlayerLeft(CVR.Player)` | تتوفّر `OnInstanceOwnerChange(CVR.Player)`، لكن `Networking.GetInstanceOwner()` لا تعيد لاعبًا فعليًا في بنية اللعبة الحالية. اختر صاحب أصغر معرّف شبكة ليتولّى سلطة التحكّم وانقلها عند مغادرته في `OnPlayerLeft` |
| `OnInputJump(bool, UdonInputEventArgs)` | مع `CVRInput`، اقرأ نتيجة `CVRInput.GetButtonDown(CVRButton.Jump)` في `Update`، أو اشترك في `OnInputReady` |
| `OnAvatarEyeHeightChanged` | لا مقابل مباشر | اقرأ نتيجة `LocalPlayer.PlayerObject.GetCurrentHeight()` واحسب الفرق بنفسك |
| `OnStationEntered(VRCPlayerApi)` | لا مقابل مباشر | يعتمد CVR على مكوّنات الكراسي والمقاعد، ولا يوفّر واجهة محطّات مدمجة |
| `VRCPlayerApi.IsUserInVR()` | لا ربط مباشر. يمكنك الاستدلال من `LocalPlayer.GetPlaySpaceOffset()`، لأن `PlayerSetup.GetPlayerPlaySpaceOffset` تعيد `Vector3.zero` عندما يكون `isUsingVr == false`. تكون الإزاحة إذًا صفرًا دائمًا في وضع سطح المكتب، وتصبح غير صفرية عندما يتحرّك مستخدم الواقع الافتراضي في مساحة لعبه. وقد تظل صفرًا أيضًا إذا كان مستخدم الواقع الافتراضي ساكنًا في مركز التتبّع تمامًا. |

تجد جميع أحداث CVR في [الأحداث](events.md).

## الاتصال عبر الشبكة

تظهر أكبر الفروق بين النظامين في طريقة الاتصال عبر الشبكة.

### الحالة المتزامنة عبر الشبكة في Udon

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

يتولّى Udon صيغة النقل وتوقيت الحفظ بالتسلسل ومزامنة اللاعبين الذين ينضمّون متأخرًا. في CVR تكتب هذا الجزء بنفسك.

### الحالة المتزامنة عبر الشبكة في CVR

```csharp
// CVR WASM — explicit messaging
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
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

أنت من يصمّم البروتوكول ويختار SendType ويتحقّق من أن المرسِل هو صاحب سلطة التحكّم. يرى فريق CVR أن هذه ميزة، إذ يمكنك توقّع استهلاك عرض النطاق ومعرفة متى يجري تبادل البيانات، لكنك ستكتب شيفرة إعداد أكثر. تجد نسخة كاملة في [مثال العدّاد المتزامن عبر الشبكة](examples/06-networked-counter.md)، وطريقة تجميع البيانات في [BufferReader وBufferWriter](api/buffer-reader-writer.md)، وميزانيات الإرسال وقواعد إسقاط الرسائل في [الاتصال عبر الشبكة](networking.md).

### نموذج الملكية

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| مستوى الملكية | لكل `GameObject` | لا توجد ملكية مدمجة. يختار نصك البرمجي لاعبًا واحدًا يتولّى سلطة التحكّم في الجلسة كلها |
| تولّي الملكية | `Networking.SetOwner(player, gameObject)` | لا يمكنك تولّيها بطلب صريح. يتولّى سلطة التحكّم اللاعب صاحب أصغر معرّف شبكة |
| التخلّي عن الملكية | يحدث تلقائيًا عند قطع الاتصال | يحدث تلقائيًا عند قطع الاتصال. يتولّى اللاعب صاحب أصغر معرّف شبكة بعده سلطة التحكّم في `OnPlayerLeft` |
| الاستعلام | `Networking.GetOwner(gameObject)` / `IsOwner(gameObject)` | دالتك المساعدة `GetAuthority()` أو `IsAuthority()` بالاعتماد على `Player.GetAllPlayers()` |
| حدث نقل سلطة التحكّم | `OnOwnershipTransferred(VRCPlayerApi newOwner)` | `OnPlayerLeft(Player player)`، مع تمرير اللاعب المغادر إلى الدالة المساعدة لتتجاهله |

لجلسة CVR مالك، لكن واجهة النصوص البرمجية في بنية اللعبة الحالية لا تستطيع قراءته. الدالة `Networking.GetInstanceOwner()` مجرّد عنصر نائب لا يعيد لاعبًا فعليًا، ولا يُطلق `OnInstanceOwnerChange` إلا عند تغيّر المالك. لذلك لا يمكنك الاعتماد على أيّ منهما لتحديد صاحب سلطة التحكّم. تشرح [أنماط تحديد سلطة التحكّم](networking.md#authority-patterns) الدالة المساعدة التي تختار صاحب أصغر معرّف شبكة. معرّفات الشبكة ثابتة بين العملاء، لكن ترتيب `Player.GetAllPlayers()` قد يختلف من عميل لآخر، فلا توزّع الأدوار بحسب مواضع اللاعبين في القائمة.

لمعرفة ما إذا كنت قد استدعيت عنصرًا قابلًا للاستدعاء، تحقّق من `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. أما نصوص الشخصيات الافتراضية، فسياق المالك فيها هو `None` في العميل الحالي (راجع [الأذونات](permissions.md)).

### الأحداث المخصّصة بين العملاء

```csharp
// UdonSharp
SendCustomNetworkEvent(NetworkEventTarget.All, "MyEvent");
SendCustomNetworkEvent(NetworkEventTarget.Owner, "MyOwnerOnlyEvent");
```

```csharp
// CVR WASM — wrap the event name yourself
using var w = new BufferWriter(32);
w.Write((byte)MSG_CUSTOM_EVENT);
w.Write("MyEvent");
Networking.SendMessage(w,
    playerIds: null,                                 // null = broadcast to all others
    sendType: SendType.Reliable);
```

لإرسال الحدث إلى صاحب سلطة التحكّم وحده، خذ اللاعب من دالتك المساعدة `GetAuthority()` ومرّر `new short[] { owner.GetNetworkId() }` في `playerIds`.

## الإدخال

| UdonSharp | CVR WASM |
| --- | --- |
| `Input.GetKey(KeyCode.Space)` (يعمل في U# مع أن VRC يقيّده) | `CVR.CVRInput.GetButtonDown(CVRButton.Jump)` / `.WasPressedThisFrame(...)` |
| أحداث الإدخال في VRC (`OnInputJump`، `OnInputMoveHorizontal`، وغيرها) | اقرأ `CVRInput.Movement` و`CVRInput.Look` و`CVRInput.InteractRight` وغيرها من داخل `Update` |
| ضبط المدخلات عبر `UdonInputEventArgs.floatValue` | اكتب المدخلات باستخدام `CVRInput.SetMovement(...)`. لا يسري التغيير إلا من نصوص العوالم |

تشرح [واجهة إدخال CVR](api/cvr-input.md) نموذج الذاكرة ذي التخزين المزدوج وأيّ النصوص يمكنها الكتابة.

## التخزين

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| ملف حفظ دائم للعالم | لا توجد آلية مدمجة. يمكن الالتفاف على ذلك باستخدام URL أو VRCString عبر خدمات خارجية | `WasmScripting.FileStorage` مخصّصة للعوالم فقط، ولكل عالم حصّة تخزين، وتُشفّر الملفات على القرص |
| حفظ البيانات لكل لاعب بين الجلسات | لا توجد آلية مدمجة | استخدم آلية تخزين العالم نفسها وافصل بيانات اللاعبين داخل ملف الحفظ باستخدام `Player.GetUserId()` |
| الحالة خلال الجلسة | حقول تحمل السمة `[UdonSynced]` | استخدم السمة `[WasmSerialized]` على الحقول الخاصة و`Networking.SendMessage` للمزامنة بين العملاء |

يسهّل تخزين الملفات في CVR حفظ البيانات بين الجلسات داخل العالم نفسه. راجع [تخزين الملفات](file-storage.md) ومثالَي [لعبة التقدّم التلقائي](examples/world/idle.md) و[لعبة تقمّص الأدوار](examples/world/rpg.md).

## HTTP والإدخال والإخراج الخارجي

| | UdonSharp | CVR WASM |
| --- | --- | --- |
| طلبات الويب | `VRCImageDownloader` / `VRCStringDownloader`، بإمكانات محدودة ونطاقات مسموح بها | لا توجد دالة مضيف لطلبات HTTP في هذه البنية. يُحفظ بالفعل إذنا العالم `HttpApiAllowed` و`HttpAllowedDomains`. راجع [أذونات العالم](world-permissions.md). |
| تحميل الأنسجة من عنوان URL | `VRCImageDownloader.DownloadImage` | لا يمكنك ذلك بعد. أرفق الأنسجة مع العالم |
| مقابس الشبكة الخام | غير ممكنة | غير ممكنة |

## ميزات اللغة

| الميزة | UdonSharp | CVR WASM |
| --- | --- | --- |
| الأنواع المعمّمة (`List<T>`، `Dictionary<K,V>`) | دعم جزئي للأنواع المدمجة فقط، دون أنواع معمّمة مخصّصة | مدعومة بالكامل عبر NativeAOT |
| LINQ | غير مدعومة | مدعومة بالكامل |
| `try` / `catch` / `finally` | دعم محدود أو معطّل | مدعومة بالكامل، وتعبر الاستثناءات حدود WASM عائدةً إلى المضيف |
| `async` / `await` | غير مدعومتين | مدعومتان على مستوى C# لكن على خيط تنفيذ واحد، وتُستأنف الدوال ضمن الاستدعاء نفسه |
| الأصناف المخصّصة التي ليست مكوّنات تشغيل | عبر `[System.Serializable]` وفق قواعد محدّدة | عبر إضافة `[WasmSerialized]` إلى الصنف. تُحفظ الحقول بالتسلسل وفق القواعد المعتادة |
| الواجهات | غير مدعومة | مدعومة |
| الوراثة | الاشتقاق المباشر من `UdonSharpBehaviour` فقط، من دون أنواع مجرّدة وسيطة | يمكنك استخدام سلسلة وراثة بأيّ طول، بما فيها الأصناف المجرّدة الوسيطة |
| `struct` | دعم جزئي | مدعومة بالكامل، بما في ذلك بنى القراءة فقط وبنى السجلّات |
| المفوّضون / `Action` / `Func` | غير مدعومة | مدعومة |
| Unsafe والمؤشّرات | غير مدعومة | غير مدعومة، إذ يحظرها WASM ولا يوفّر مؤشّرات خامًا |
| الاستبطان | يُحاكى من أجل `GetProgramVariable` و`SendCustomEvent` فقط | معطّل افتراضيًا (`IlcDisableReflection=true`) ويمكن تفعيله لكل مشروع على حدة |
| `Span<T>` / `ReadOnlySpan<T>` | غير مدعومين | مدعومان بالكامل ويُستخدمان في أنحاء البيئة المعزولة |

إذا توقّفت عند أحد قيود UdonSharp، فغالبًا ما تعمل شيفرة C# العادية المقابلة في WASM. ونادرًا ما يحدث العكس.

## السمات

| سمة UdonSharp | المقابل في CVR WASM |
| --- | --- |
| `[UdonSynced]` / `[UdonSynced(UdonSyncMode.Linear)]` / `[UdonSynced(UdonSyncMode.Smooth)]` | لا مقابل. أرسل رسائل المزامنة عبر الشبكة صراحةً |
| `[UdonBehaviourSyncMode(BehaviourSyncMode.Manual)]` | لا ينطبق |
| `[FieldChangeCallback("PropertyName")]` | اجعل الوصول إلى الحقل عبر خاصية تنفّذ دالة ضبطها الآثار الجانبية المطلوبة |
| `[RecursiveMethod]` | لا حاجة إليها لأن WASM يدعم الاستدعاء الذاتي المعتاد |
| `[SerializeField]` | تعمل كما تعمل في Unity |
| `[HideInInspector]`، `[Header]`، `[Tooltip]`، `[Range]`، `[Space]` | مدعومة، لكن تُزال من وحدة WASM ما لم تضف `UNITY_EDITOR_ATTRIBUTES` إلى رموز المعالج المسبق للمشروع. راجع [السمات المتاحة](api/available-attributes.md). |
| `[ExternallyVisible]` | مطلوبة لكل دالة يستدعيها المضيف باسمها، بما في ذلك المستمعون الدائمون في UnityEvent، مثل Button.onClick، واستدعاءات `CVRInteractable` وأحداث الحركة. إذا أغفلت السمة فلن يكون للاستدعاء أثر ولن تظهر رسالة خطأ. يعثر المضيف على أحداث دورة الحياة (`Start`، `Update`، وغيرها) وأحداث اللعبة (`OnPlayerJoined`، `OnPlayerLeft`، وغيرها) بمطابقة الأسماء في التعدادات، فلا تحتاج هذه الأحداث إلى السمة. راجع [إعادة توصيل أحداث Unity](unity-events-rewiring.md#externallyvisible-is-required). |

## أنماط شائعة عند النقل

### عدّاد بمزامنة يدوية

في Udon:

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

في CVR، يتولّى سلطة التحكّم لاعب واحد، هو صاحب أصغر معرّف شبكة:

```csharp
public partial class Counter : WasmBehaviour
{
    [WasmSerialized] private int count;
    public TMPro.TMP_Text display;
    private const byte MSG = 1;

    void Start() { Networking.OnReceiveMessage += OnNet; Refresh(); }
    void OnDestroy() { Networking.OnReceiveMessage -= OnNet; }

    [ExternallyVisible]
    public void Bump()
    {
        if (!IsAuthority()) return;   // lowest network id helper from the Networking page
        count++;
        Broadcast();
        Refresh();
    }

    void OnNet(Player sender, System.Span<byte> msg) { /* accept only from GetAuthority(), then apply */ }
    void Broadcast() { /* pack + Networking.SendMessage */ }
    void Refresh()   { display.text = $"{count}"; }
}
```

تجد نسخة CVR الكاملة في [مثال العدّاد المتزامن عبر الشبكة](examples/06-networked-counter.md) لتقارنها بنسخة Udon.

### لوحة نتائج تعرض قائمة اللاعبين

في Udon:

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[80];
int n = VRCPlayerApi.GetPlayers(players).Length;
for (int i = 0; i < n; i++) Debug.Log(players[i].displayName);
```

في CVR:

```csharp
Player[] players = Player.GetAllPlayers();
if (players != null)
    for (int i = 0; i < players.Length; i++)
        Debug.Log(players[i].GetUsername());
```

تعمل `Player.GetAllPlayers()` في العوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية. إذا احتفظت بالقائمة، فحدّثها عند حدثَي اللعبة `OnPlayerJoined` و`OnPlayerLeft` لتتجنّب الاستعلام عنها دوريًا.

### المحطّات والكراسي

يأتي Udon بمحطّات مدمجة (`VRCStation`). في CVR، استخدم مكوّنات الكراسي والمقاعد من CCK، مثل `CVRSeat`، واربطها بمكوّن `WasmBehaviour` عبر UnityEvents. يتولّى مكوّن المقعد عملية الجلوس، ويكتفي نص WASM بالاستماع إلى UnityEvent.

## ميزات تحتاج إلى تعديل عند النقل

| ميزة Udon | وضعها في CVR |
| --- | --- |
| تنعيم المزامنة في Udon | يحسب الخياران `[UdonSynced(UdonSyncMode.Linear)]` و`Smooth` القيم الوسيطة لأعداد الفاصلة العائمة المتزامنة. في CVR، عليك حساب القيم الوسيطة بنفسك استنادًا إلى التوقيت المحلي والحالة الواردة. |
| طبقة التفاعل في VRChat (`OnInteract`، `OnPickup`، `OnPickupUseDown`) | يستخدم CVR مكوّنَي `CVRPointer` و`CVRInteractable` من CCK مع استدعاءات UnityEvent الدائمة. |
| المحطّات | استخدم مكوّنات المقاعد من CCK، إذ لا توجد محطّات مدمجة في CVR. |
| التوافق مع Quest في VRChat | توزّع النصوص البرمجية في WASM بالشكل نفسه على كل المنصّات، دون نسخ مخصّصة لكل منصّة. |
| التحميل من عناوين URL | لا يوفّر CVR ربطًا لـ HTTP بعد، وإنما يعرّف أعلام أذونات العالم الخاصة به. أرفق المحتوى مع العالم حاليًا عوضًا عن تنزيله. |
| `OnPlayerHeldItemPickupDrop` | لا مقابل. |

## ميزات يوفّرها CVR دون Udon

| الميزة | ما تتيحه لك |
| --- | --- |
| `FileStorage` | حفظ بيانات كل عالم بين الجلسات. |
| دعم نطاق واسع من C# | الأنواع المعمّمة وLINQ وasync ودعم try/catch بالكامل. |
| أحداث أدقّ في ترتيب التنفيذ | `PostUpdate` و`PostLateUpdate` و`PostFixedUpdate`، وتعمل بعد جميع أنظمة Unity وCVR. |
| `BufferWriter` / `BufferReader` | ترميز بيانات رسائل الشبكة في صيغة ثنائية تشغل مساحة أقل. |
| واجهة `WorldPermissions` | إمكانات يمنحها المستخدم، مثل الوصول إلى الهوية وHTTP وحصّة التخزين. |
| `CVRInput` مع صلاحية الكتابة (لنصوص العوالم فقط) | التحكّم برمجيًا في مدخلات اللاعب المحلي. |
| آلة افتراضية واحدة لكل جذر محتوى | يتيح للعالم تشغيل مئات من مكوّنات التشغيل المنسّقة التي تتشارك الحالة من دون كلفة تخصيص آلة افتراضية لكل مكوّن. |
| حفظ بالتسلسل يعتمد على مولّد الشيفرة | تحكّم أدقّ من مزامنة Udon التي تعتمد على الاستبطان. |

## هل يمكن بناء طبقة تحويل؟

يصعب عمليًا تحويل شيفرة UdonSharp آليًا إلى WASM بسبب الفروق الأساسية بين بيئتَي التشغيل. لا يوجد في WASM مقابل مباشر لملكية كل GameObject في Udon. وتعتمد طريقة استبدالها على نموذج التحكّم المطلوب، سواء اخترت صاحب أصغر معرّف شبكة، أو اللاعب الذي استدعى العنصر، أو وزّعت التحكّم بين النظراء. يحتاج كل حقل يحمل `[UdonSynced]` إلى قرارات تصميم لا تستطيع أداة التحويل تخمينها، مثل وتيرة البث، وإرسال فرق في الحالة أو لقطة منها، والتعامل مع اللاعبين الذين ينضمّون متأخّرًا. ولأن Udon يعطّل الأنواع المعمّمة وLINQ وtry/catch، فلن تستخدم شيفرته هذه الميزات، وقد تتعطّل الشيفرة عند النقل في الاتجاه المعاكس.

يمكنك نقل النصوص البرمجية يدويًا بالاستعانة بهذه الصفحة والأمثلة. تعرض [الأمثلة](/wasm/examples/) أنماطًا مألوفة من Udon، مثل عدّاد النقر واللعب بالأدوار والحالة المتزامنة عبر الشبكة وتخزين الملفات. وتنبّهك [أداة التحقق من النصوص البرمجية](validator.mdx) إلى أخطاء النقل الشائعة من UdonSharp، مثل استخدام الخاصية `player.displayName` بدلًا من الدالة `player.GetUsername()`، واستدعاءات الملكية والأنواع غير المربوطة.

## صفحات ذات صلة

تشرح [البنية](architecture.md) كيف تتكوّن بيئة تشغيل WASM، وتغطّي [الأذونات](permissions.md) الفصل بين الروابط والتحقّق من المالك والنطاق. تجد في [الأحداث](events.md) قائمة الأحداث كاملة مع تواقيع دوالها، وفي [الاتصال عبر الشبكة](networking.md) طريقة إرسال الرسائل وتلقّيها. وتعرض [الأمثلة](/wasm/examples/) أنماطًا جاهزة للتجربة لاحتياجات اللعب الشائعة، بينما تسرد [الواجهات غير المتاحة](api/not-exposed.md) ما تحجبه البيئة المعزولة في CVR.
