---
title: نقل مقتطفات UdonSharp إلى CVR WASM
description: "ستة مقتطفات برمجية قصيرة من توثيق UdonSharp في VRChat، مع نسخها في CVR WASM، بدءًا بتدوير مكعّب ووصولًا إلى التواصل بين مكوّنات التشغيل."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

تعرض هذه الصفحة ستة مقتطفات قصيرة من UdonSharp يكثر استخدامها عند تعلّم برمجة العوالم في VRChat، وتورد إلى جانب كلّ مقتطف نسخته المنقولة إلى CVR WASM مع شرح ما تغيّر فيه.

## 1. تدوير مكعّب [#1-spinning-cube]

يدور المكعّب حول المحور Y بسرعة 90 درجة في الثانية، وهو أبسط أمثلة المجموعة من حيث النقل، إذ يكفي تغيير الصنف الأساسي. هذه هي الشيفرة الأصلية في UdonSharp.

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

وفي CVR WASM، تأخذ الشيفرة الصيغة الآتية.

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

يُستبدل `UdonSharpBehaviour` بالصنف `WasmBehaviour`، ويجب التصريح عن الصنف باستخدام `partial` حتى ينضمّ إليه الجزء الآخر الذي يولّده صنف الربط.

يتوفّر المثال في ملف [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. إعدادات اللاعب [#2-player-settings]

لا يتطلّب نقل هذا المثال الآن سوى تعديلات قليلة. ففي VRChat، تضبط النصوص البرمجية للعوالم خصائص حركة اللاعب بدوال `SetJumpImpulse` و`SetWalkSpeed` و`SetRunSpeed` و`SetGravityStrength` في `VRCPlayerApi`. وفي CVR، تتيح `LocalPlayer.CharacterController` الوصول إلى وحدة التحكّم في شخصية اللاعب المحلي، وفيها دوال `SetJumpImpulse` و`SetMaxWalkSpeed` و`SetOverrideGravity`، من دون دالة مستقلة لضبط سرعة الركض. وتعيد النسخة المنقولة ضبط وحدة التحكّم في `OnDestroy`. تبيّن الشيفرة الآتية استدعاءات UdonSharp للمقارنة.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

أقرب صيغة مكافئة في CVR WASM هي الآتية.

```csharp
void Start()
{
    LocalPlayer.CharacterController.SetJumpImpulse(jumpImpulse);
    LocalPlayer.CharacterController.SetMaxWalkSpeed(walkSpeed);

    // alignmentMode 0 = Auto, matching the game's PlayerAlignmentMode.
    LocalPlayer.CharacterController.SetOverrideGravity(Vector3.down * 9.81f * gravityStrength, 0, 0f);

    if (immobilize) LocalPlayer.CharacterController.SetImmobilized(true);
}
```

تتلقّى `SetOverrideGravity` وضع المحاذاة في وسيط من نوع `int`، وفق قيم `GravitySystem.PlayerAlignmentMode` في اللعبة، وهي `Auto` (0) و`Disabled` (1) و`Instantly` (2) و`Custom` (3).

يتوفّر المثال في ملف [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. التفاعل [#3-interact]

يؤدي النقر على GameObject إلى تعطيله، كما في الشيفرة الآتية في UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

وفي CVR WASM، يُنفَّذ التفاعل بالصيغة الآتية.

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

لا يتيح CVR إعادة تعريف `Interact()`، لذا يلزم إضافة مكوّن `CVRInteractable` من CCK إلى الكائن، ثم ضبط إجراء `OnInteractDown` وعملية `MethodCall` بحيث يستدعي حدث UnityEvent الخاص بالعملية دالة `OnInteracted`. ولكي يستهدفها الحدث في هذا السياق، يجب التصريح عنها باستخدام `public` ووسمها بالسمة `[ExternallyVisible]`. وتوضّح صفحة [إعادة توصيل أحداث Unity](../../unity-events-rewiring.md) كيف تصل الاستدعاءات الدائمة إلى بيئة WASM الضيفة.

يتوفّر المثال في ملف [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. نقل اللاعب آنيًا [#4-teleport-player]

تنقل النقرة اللاعب المحلي آنيًا إلى الموضع والاتجاه اللذين يحدّدهما مكوّن Transform. وهذه طريقة التنفيذ في UdonSharp.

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

وفي CVR WASM، يُنفَّذ النقل بالصيغة الآتية.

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

يقابل `Networking.LocalPlayer.TeleportTo(...)` الاستدعاء `LocalPlayer.CharacterController.TeleportTo(...)`. وفي CVR، تتعلّق خيارات النقل بتنعيم الانتقال وإعادة وضع اللاعب على الأرض والاحتفاظ بسرعته الحالية، ولا يتيح الاستدعاء وسيطًا لاتجاه الظهور. ويُربط بمكوّن `CVRInteractable` بالطريقة نفسها المتّبعة في مثال التفاعل.

يتوفّر المثال في ملف [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. جلب قائمة اللاعبين [#5-get-players]

يسرد المثال جميع اللاعبين في الجلسة، كما في الشيفرة الآتية في UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

وفي CVR WASM، يُجلب اللاعبون بالصيغة الآتية.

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

يوضّح الجدول الفروق عند جلب القائمة وقراءة عناصرها.

| UdonSharp | CVR WASM |
| --- | --- |
| يخصّص المستدعي مصفوفة بحجم الحدّ الأقصى | ترجع `Player.GetAllPlayers()` مصفوفة `Player[]` جديدة بحجم يطابق عدد اللاعبين |
| الخاصية `.displayName` | الدالة `.GetUsername()` |
| يتخطّى المستدعي القيم الفارغة بنفسه | لا توجد خانات فارغة، ويمكنك التحقّق منها بتكلفة بسيطة |

تُستخدم `Player.GetRemotePlayers()` لجلب جميع اللاعبين في الجلسة باستثناء اللاعب المحلي.

يتوفّر المثال في ملف [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. التواصل بين مكوّنات التشغيل [#6-cross-behaviour-communication]

يوضّح مثال Udon أربع طرق للتواصل، هي قراءة حقل في مكوّن تشغيل آخر واستدعاء دالة فيه وبثّ رسالة للجميع وإرسال رسالة إلى المالك. ويؤدّي دور المالك في CVR لاعب يختاره النص البرمجي ليكون صاحب سلطة التحكّم. تكفي شيفرة C# العادية لتنفيذ الطريقتين الأوليين في WASM، بينما تظلّ الطريقتان الأخريان بحاجة إلى استدعاءات صريحة عبر الشبكة.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (وصول مباشر إلى الحقل، فمكوّنا التشغيل في وحدة WASM نفسها) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` مع بايت للوسم |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

تجمع النسخة المنقولة مكوّنَي التشغيل `CommsExample` و`AnotherExample` في ملف واحد، ويشترك كلّ منهما في `Networking.OnReceiveMessage` ليوجّه كل رسالة بحسب الوسم في بايتها الأول. تبثّ `CommsExample.DoStuff()` رسالة `MSG_NETWORK_EVENT_STUFF`، وعند تلقّيها تغيّر `NetworkEventStuff()` قيمة `other.publicBoolean` وتستدعي `other.RunMethod()` وترسل `MSG_DO_OWNER_STUFF` إلى صاحب سلطة التحكّم. ولأن CVR لا يعيّن مالكًا لكل كائن، ولأن `Networking.GetInstanceOwner()` لا تُعيد لاعبًا فعليًا في النسخة الحالية من اللعبة، تختار `GetAuthority()` من `Player.GetAllPlayers()` اللاعب صاحب أصغر معرّف شبكة، فيقع الاختيار على اللاعب نفسه لدى كل عميل. تشرح صفحة [الاتصال عبر الشبكة](/wasm/networking#authority-patterns) طريقة اختيار صاحب سلطة التحكّم.

تحتاج النسخة المنقولة إلى شيفرة أكثر من نسخة Udon، فالاستبطان معطّل افتراضيًا في الوحدة، ولذلك يلزم أن تربط الشيفرة التي توجّه الرسائل الواردة كلّ قيمة لبايت الوسم بالدالة المقابلة لها، من دون البحث عن الدوال بأسمائها. تُهيَّأ الرسائل باستخدام `BufferWriter` وتُقرأ باستخدام `BufferReader`.

يتوفّر المثال في ملف [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
