---
title: نقل مقتطفات UdonSharp إلى CVR WASM
description: "ستة أمثلة قصيرة بلغة UdonSharp من توثيق VRChat ونسخها المنقولة إلى CVR WASM، من تدوير مكعّب إلى التواصل بين مكوّنات التشغيل."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cafdcfa439c0"
---

تجمع الصفحة ستة مقتطفات من UdonSharp يتعرّف إليها منشئو المحتوى عادةً في بداية تعلّم برمجة عوالم VRChat، ويقابل كلًّا منها مثال منقول إلى CVR WASM مع بيان التغييرات.

## 1. تدوير مكعّب [#1-spinning-cube]

يدور المكعّب حول المحور Y بسرعة 90 درجة في الثانية. وهذا أبسط الأمثلة من حيث النقل، إذ يكفي تغيير الصنف الأساسي. في UdonSharp تبدو الشيفرة الأصلية كما يلي.

```csharp
using UnityEngine;
using UdonSharp;

public class RotatingCubeBehaviour : UdonSharpBehaviour
{
    private void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

وفي CVR WASM تصبح كما يلي.

```csharp
using UnityEngine;
using WasmScripting;

public partial class SpinningCube : WasmBehaviour
{
    void Update()
    {
        transform.Rotate(Vector3.up, 90f * Time.deltaTime);
    }
}
```

يُستبدل `UdonSharpBehaviour` بالصنف `WasmBehaviour`، ويلزم تعريف الصنف باستخدام `partial` لأن CCK يولّد الجزء الآخر من الصنف أثناء البناء.

الشيفرة المصدرية في [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. إعدادات اللاعب [#2-player-settings]

أصبح نقل هذا المثال ممكنًا بتغييرات طفيفة. تضبط النصوص البرمجية لعوالم VRChat حركة اللاعب باستدعاء `SetJumpImpulse` و`SetWalkSpeed` و`SetRunSpeed` و`SetGravityStrength` على `VRCPlayerApi`. ويتيح CVR الوصول إلى وحدة التحكّم في شخصية اللاعب المحلي عبر `LocalPlayer.CharacterController`، التي توفّر `SetJumpImpulse` و`SetMaxWalkSpeed` و`SetOverrideGravity` من دون دالة مستقلة لضبط سرعة الركض. وتعيد النسخة المنقولة ضبط وحدة التحكّم في `OnDestroy`. هذه استدعاءات UdonSharp للمقارنة.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

أقرب شيفرة مكافئة لها في CVR WASM هي الآتية.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode: 0 Auto, 1 Disabled, 2 Instantly, 3 Custom.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

تتلقّى `SetOverrideGravity` وضع المحاذاة في وسيط من نوع `int`، حيث يقابل `0` وضع Auto و`1` وضع Disabled و`2` وضع Instantly و`3` وضع Custom. ويحدّد الوسيط الأخير سرعة المحاذاة في وضع Custom. تعمل إعدادات اللاعب هذه في النصوص البرمجية للعوالم والعناصر القابلة للاستدعاء، ويُستدعى `LocalPlayer.CharacterController.Reset()` بعد انتهاء اللعب لاستعادة حركة اللاعب المعتادة.

الشيفرة المصدرية في [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. التفاعل [#3-interact]

يؤدّي النقر على كائن GameObject إلى تعطيله. في UdonSharp تكون الشيفرة كما يلي.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

وفي CVR WASM تكون كما يلي.

```csharp
public partial class ClickMe : WasmBehaviour
{
    [ExternallyVisible]
    public void OnInteracted()
    {
        gameObject.SetActive(false);
    }
}
```

لا يتيح CVR إعادة تعريف `Interact()`، لذا يُضاف مكوّن `CVRInteractable` من CCK إلى الكائن ويُضبط إجراء `OnInteractDown` بعملية `MethodCall` بحيث يستهدف حدث UnityEvent الخاص بالعملية الدالة `OnInteracted`. ويلزم التصريح عن الدالة باستخدام `public` ووسمها بالسمة `[ExternallyVisible]`. توضح صفحة [إعادة توصيل أحداث Unity](../../unity-events-rewiring.md) كيفية استدعاء الدوال من الأحداث المضبوطة في لوحة Inspector.

الشيفرة المصدرية في [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. نقل اللاعب آنيًا [#4-teleport-player]

تنقل النقرة اللاعب المحلي آنيًا إلى الموضع والاتجاه اللذين يحدّدهما مكوّن Transform. في UdonSharp تكون الشيفرة كما يلي.

```csharp
public override void Interact()
{
    Networking.LocalPlayer.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        VRC_SceneDescriptor.SpawnOrientation.Default,
        false);
}
```

وفي CVR WASM تكون كما يلي.

```csharp
[ExternallyVisible]
public void OnInteracted()
{
    if (targetPosition == null) return;
    LocalPlayer.CharacterController.TeleportTo(
        targetPosition.position,
        targetPosition.rotation,
        interpolate: false,
        updateGround: true,
        preserveVelocity: false);
}
```

يقابل الاستدعاء `Networking.LocalPlayer.TeleportTo(...)` الاستدعاء `LocalPlayer.CharacterController.TeleportTo(...)`. لا يتضمّن استدعاء CVR وسيطًا لاتجاه الظهور، بل يتيح تحديد ما إذا كانت الحركة تُنفّذ بانتقال سلس وما إذا كان اللاعب يُعاد إلى مستوى الأرض ويحتفظ بسرعته الحالية. ويُربط الاستدعاء بمكوّن `CVRInteractable` كما في مثال التفاعل.

الشيفرة المصدرية في [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. جلب قائمة اللاعبين [#5-get-players]

يسرد المثال جميع اللاعبين في الجلسة. في UdonSharp تكون الشيفرة كما يلي.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

وفي CVR WASM تكون كما يلي.

```csharp
Player[] players = Player.GetAllPlayers();
if (players == null) return;
for (int i = 0; i < players.Length; i++)
{
    Player p = players[i];
    if (p == null) continue;
    Debug.Log(p.GetUsername());
}
```

الفروق بين الطريقتين موضّحة في الجدول.

| UdonSharp | CVR WASM |
| --- | --- |
| يخصّص المستدعي مصفوفة بحجم يكفي للحدّ الأقصى | تُعيد `Player.GetAllPlayers()` مصفوفة `Player[]` جديدة بحجم يطابق عدد اللاعبين |
| الخاصية `.displayName` | الدالة `.GetUsername()` |
| يتخطّى المستدعي القيم الفارغة بنفسه | لا توجد خانات فارغة، لكن التحقّق الاحترازي منها قليل التكلفة |

لجلب جميع اللاعبين باستثناء اللاعب المحلي تُستخدم `Player.GetRemotePlayers()`.

الشيفرة المصدرية في [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. التواصل بين مكوّنات التشغيل [#6-cross-behaviour-communication]

يعرض مثال Udon أربع طرق للتواصل، وهي قراءة حقل في مكوّن تشغيل آخر، واستدعاء إحدى دواله، والبثّ للجميع، والإرسال إلى المالك (وفي CVR يؤدّي هذا الدور لاعب يختاره النص البرمجي ليكون صاحب سلطة التحكّم). تكفي شيفرة C# العادية في WASM للطريقتين الأوليين، بينما تتطلّب الأخريان استدعاءات صريحة عبر الشبكة.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (وصول مباشر إلى الحقل، إذ يعمل المكوّنان في وحدة WASM نفسها) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` مع بايت للوسم |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

تضمّ النسخة المنقولة مكوّنَي التشغيل (`CommsExample` و`AnotherExample`) في ملف واحد. يشترك كلّ منهما في `Networking.OnReceiveMessage` لتحديد الدالة المطلوبة بحسب الوسم الوارد في أول بايت. تبثّ `CommsExample.DoStuff()` رسالة `MSG_NETWORK_EVENT_STUFF`، وعند استلامها تغيّر `NetworkEventStuff()` قيمة `other.publicBoolean` وتستدعي `other.RunMethod()` وترسل `MSG_DO_OWNER_STUFF` إلى صاحب سلطة التحكّم. لا يعيّن CVR مالكًا لكل كائن، كما أن `Networking.GetInstanceOwner()` لا تُعيد لاعبًا فعليًا في نسخة اللعبة الحالية. لذا تختار `GetAuthority()` اللاعب ذا أصغر معرّف شبكة من `Player.GetAllPlayers()`، فيكون الاختيار واحدًا على كل عميل (تشرح صفحة [الاتصال عبر الشبكة](/wasm/networking#authority-patterns) هذه الطريقة).

تحتاج هذه الطريقة بالضرورة إلى شيفرة أطول من نسخة Udon. فالاستبطان غير متاح في الوحدة افتراضيًا، لذا تربط شيفرة معالجة الرسائل بايت الوسم بالدالة المقابلة له بدل البحث عن الدوال بأسمائها. تُنشأ الرسائل باستخدام `BufferWriter` وتُقرأ باستخدام `BufferReader`.

الشيفرة المصدرية في [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).

## اختبار المقتطفات [#testing-the-snippets]

جميع المقتطفات نصوص برمجية للعوالم. لاختبار أحدها يوضع على كائن GameObject في عالم تجريبي، ويُربط مكوّن `CVR Interactable` أو الحقول المطلوبة حسب المثال، ثم يُستخدم Build & Test في أداة البناء في CCK. يظهر أثر مقتطفات تدوير المكعّب وإعدادات اللاعب والتفاعل والنقل الآني مباشرة، بينما يكتب مقتطف جلب اللاعبين في سجل اللعبة (انظر [سجلات اللعبة](/logs/)). لا يظهر أثر الاتصال عبر الشبكة في مثال التواصل بين مكوّنات التشغيل إلا بوجود عميل ثانٍ في الجلسة نفسها، لذا يلزم رفع العالم لهذا الاختبار.
