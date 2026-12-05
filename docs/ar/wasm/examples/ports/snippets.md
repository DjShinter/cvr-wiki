---
title: نقل مقتطفات UdonSharp إلى CVR WASM
description: "ستة أمثلة قصيرة من توثيق UdonSharp في VRChat مع نسخها المنقولة إلى CVR WASM، من تدوير مكعّب إلى التواصل بين مكوّنات التشغيل."
tags: [wasm, ports, udonsharp, quickref]
source: docs/examples/ports/Snippets
sourceHash: "cc8a3dd4f421"
---

هذه ستة مقتطفات برمجية من UdonSharp تصادفها عادةً عند تعلّم برمجة نصوص العوالم في VRChat. تجد بجانب كل مقتطف نسخته المنقولة إلى CVR WASM مع شرح ما تغيّر.

## 1. مكعّب دوّار

يدور المكعّب حول المحور Y بسرعة 90°/s. هذا أبسط مثال في المجموعة، إذ يكفي تغيير الصنف الأساسي. إليك الشيفرة الأصلية في UdonSharp.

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

هذه صيغتها في CVR WASM.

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

استبدل `UdonSharpBehaviour` بـ `WasmBehaviour` وصرّح عن الصنف باستخدام `partial`، لأن صنف الربط يولّد الجزء الآخر منه.

ملف المصدر هو [`examples/ports/Snippets/SpinningCube.cs`](/assets/examples/ports/Snippets/SpinningCube.cs).

## 2. إعدادات اللاعب

يمكنك الآن نقل هذا المثال بتعديلات قليلة. تضبط النصوص البرمجية للعوالم في VRChat خصائص الحركة باستخدام `SetJumpImpulse` و`SetWalkSpeed` و`SetRunSpeed` و`SetGravityStrength` على `VRCPlayerApi`. يتيح CVR وحدة التحكّم في الشخصية المحلية عبر `LocalPlayer.CharacterController`، وفيها `SetJumpImpulse` و`SetMaxWalkSpeed` و`SetOverrideGravity`. لا توجد فيها دالة مستقلة لضبط سرعة الركض. تعيد النسخة المنقولة أيضًا ضبط وحدة التحكّم في `OnDestroy`. إليك استدعاءات UdonSharp للمقارنة.

```csharp
playerApi.SetJumpImpulse(jumpImpulse);
playerApi.SetWalkSpeed(walkSpeed);
playerApi.SetRunSpeed(runSpeed);
playerApi.SetGravityStrength(gravityStrengh);
```

هذا أقرب مكافئ لها في CVR WASM.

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

تأخذ `SetOverrideGravity` وضع المحاذاة من نوع `int`. قيم `GravitySystem.PlayerAlignmentMode` في اللعبة هي `Auto` (0) و`Disabled` (1) و`Instantly` (2) و`Custom` (3).

ملف المصدر هو [`examples/ports/Snippets/PlayerSettings.cs`](/assets/examples/ports/Snippets/PlayerSettings.cs).

## 3. التفاعل

عند النقر على GameObject، يُعطّل الكائن. إليك طريقة ذلك في UdonSharp.

```csharp
public override void Interact()
{
    gameObject.SetActive(false);
}
```

هذه صيغتها في CVR WASM.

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

لا يتيح CVR إعادة تعريف `Interact()`. أضف إلى الكائن مكوّن `CVRInteractable` من CCK مع إجراء `OnInteractDown` وعملية `MethodCall`، واضبط UnityEvent للعملية ليستدعي `OnInteracted`. يجب التصريح عن الدالة باستخدام `public` و`[ExternallyVisible]`. تشرح صفحة [إعادة توصيل أحداث Unity](../../unity-events-rewiring.md) كيف تصل الاستدعاءات الدائمة إلى بيئة WASM الضيفة.

ملف المصدر هو [`examples/ports/Snippets/ClickMe.cs`](/assets/examples/ports/Snippets/ClickMe.cs).

## 4. نقل اللاعب آنيًا

تنقل النقرة اللاعب المحلي آنيًا إلى موضع يحدّده مكوّن Transform. إليك طريقة ذلك في UdonSharp.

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

هذه صيغتها في CVR WASM.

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

استبدل `Networking.LocalPlayer.TeleportTo(...)` بـ `LocalPlayer.CharacterController.TeleportTo(...)`. لا يأخذ CVR وسيطًا يحدّد اتجاه اللاعب عند الظهور. يمكنك تحديد ما إذا كان الانتقال سلسًا، وما إذا كان اللاعب سيعود إلى ملازمة الأرض ويحتفظ بسرعته الحالية. اربط الاستدعاء عبر `CVRInteractable` كما في مثال التفاعل.

ملف المصدر هو [`examples/ports/Snippets/TeleportPlayer.cs`](/assets/examples/ports/Snippets/TeleportPlayer.cs).

## 5. جلب قائمة اللاعبين

يُدرج هذا المثال كل اللاعبين في الجلسة. إليك طريقة ذلك في UdonSharp.

```csharp
VRCPlayerApi[] players = new VRCPlayerApi[20];
VRCPlayerApi.GetPlayers(players);
foreach (VRCPlayerApi player in players) {
    if (player == null) continue;
    Debug.Log(player.displayName);
}
```

هذه صيغتها في CVR WASM.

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

تختلف الطريقتان كما يلي.

| UdonSharp | CVR WASM |
| --- | --- |
| يخصّص المستدعي مصفوفة بحجم الحدّ الأقصى | ترجع `Player.GetAllPlayers()` مصفوفة `Player[]` جديدة بحجم يطابق عدد اللاعبين |
| الخاصية `.displayName` | الدالة `.GetUsername()` |
| يتخطّى المستدعي القيم الفارغة بنفسه | لا توجد خانات فارغة، ويمكنك التحقّق منها بتكلفة بسيطة |

استخدم `Player.GetRemotePlayers()` إذا أردت جميع اللاعبين سواك.

ملف المصدر هو [`examples/ports/Snippets/GetPlayersExample.cs`](/assets/examples/ports/Snippets/GetPlayersExample.cs).

## 6. التواصل بين مكوّنات التشغيل

يعرض مثال Udon أربع طرق للتواصل. يمكنك قراءة حقل في مكوّن تشغيل آخر أو استدعاء دالة فيه، أو البثّ للجميع، أو توجيه رسالة إلى المالك (وهو في CVR لاعب يسند إليه نصّك البرمجي سلطة التحكّم). في WASM يمكنك تنفيذ الطريقتين الأوليين مباشرةً بشيفرة C#، وتحتاج الطريقتان الأخريان إلى استدعاءات صريحة عبر الشبكة.

| Udon | CVR WASM |
| --- | --- |
| `other.GetProgramVariable("publicBoolean")` / `.SetProgramVariable(...)` | `other.publicBoolean` (وصول مباشر إلى الحقل، فمكوّنا التشغيل في وحدة WASM نفسها) |
| `SendCustomEvent("RunMethod")` / `other.SendCustomEvent(...)` | `RunMethod()` / `other.RunMethod()` |
| `SendCustomNetworkEvent(NetworkEventTarget.All, "X")` | `Networking.SendMessage(..., playerIds: null, SendType.Reliable, loopback: true)` مع بايت للوسم |
| `SendCustomNetworkEvent(NetworkEventTarget.Owner, "X")` | `Networking.SendMessage(..., new short[] { owner.GetNetworkId() }, SendType.Reliable)` |

تضع النسخة المنقولة مكوّني التشغيل (`CommsExample` و`AnotherExample`) في ملف واحد. يشترك كل منهما في `Networking.OnReceiveMessage` ويوجّه الرسالة حسب الوسم في البايت الأول. تبثّ `CommsExample.DoStuff()` رسالة `MSG_NETWORK_EVENT_STUFF`. عند استلامها، تغيّر `NetworkEventStuff()` قيمة `other.publicBoolean` وتستدعي `other.RunMethod()` وترسل `MSG_DO_OWNER_STUFF` إلى صاحب سلطة التحكّم. لا يعيّن CVR مالكًا لكل كائن، ولا ترجع `Networking.GetInstanceOwner()` لاعبًا فعليًا في بنية اللعبة الحالية. لذا تختار `GetAuthority()` اللاعب صاحب أصغر معرّف شبكة من `Player.GetAllPlayers()`، فيصل كل عميل إلى اللاعب نفسه (تشرح صفحة [الشبكات](/wasm/networking#authority-patterns) هذه الآلية).

تحتاج هذه الصيغة إلى شيفرة أكثر من نسخة Udon. فالاستبطان معطّل في الوحدة افتراضيًا، ولهذا عليك ربط بايت الوسم بالدالة في شيفرتك عند توجيه الرسالة بدل البحث عن الدالة باسمها. جهّز الرسائل باستخدام `BufferWriter` واقرأها باستخدام `BufferReader`.

ملف المصدر هو [`examples/ports/Snippets/CommsExample.cs`](/assets/examples/ports/Snippets/CommsExample.cs).
