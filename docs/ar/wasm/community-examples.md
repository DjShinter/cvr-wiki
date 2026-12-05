---
title: أمثلة من المجتمع
description: مشاريع WASM شاركها منشئو محتوى CVR، وما يوضّحه كل مشروع، والتعديلات اللازمة لبنائه باستخدام CCK الحالي.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

هذه مشاريع WASM شاركها منشئو المحتوى في مجتمع اختبار CVR. يوضّح كل مثال ما يمكنك تعلّمه من المشروع والاستدعاءات التي تحتاج إلى تحديث لاستخدامه مع إصدار CCK الحالي 4.0.3-Preview.2-WASM. تتعطّل معظم النصوص البرمجية القديمة في المواضع نفسها. أصبحت الأعضاء التي كانت تُستدعى كخصائص دوالًا (أصبحت `Player.Username` مثلًا `GetUsername()`)، وانقسم `BufferReaderWriter` إلى `BufferWriter` و`BufferReader`، وانتقل التحكّم في حركة اللاعب المحلي إلى `LocalPlayer.CharacterController`.

## تغييرات الواجهة البرمجية التي تحتاج إلى مراجعتها

| سابقًا | حاليًا |
| --- | --- |
| `player.Username`، `player.UserId` | `player.GetUsername()`، `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` أو `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`، `SetVelocity`، `SetImmobilized`، `SignalDiscontinuity` | الدوال نفسها على `LocalPlayer.CharacterController` (تأخذ `SetPosition` العلم `updateGround`) |

تظل `LocalPlayer.PlayerObject` و`GetPlaySpaceScale()` و`GetPlaySpaceOffset()` و`SetHeadHiddenCamera()` و`Respawn()` ضمن `LocalPlayer`.

## GB Emulator

| الحقل | القيمة |
| --- | --- |
| معرّف العالم | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| المصدر | https://github.com/NotAKidoS/chilloutvr-gameboy |
| مجلد ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| طريقة الاستخدام | ضع ملفات `.gb` في المجلد أعلاه. اضغط `Insert` داخل اللعبة للانتقال إلى ملف ROM التالي الذي اكتشفه المحاكي. |

هذا محاكي Game Boy كامل يعمل باستخدام برمجة النصوص بـ WASM. يتولّى محاكاة CPU والتصيير عبر PPU ويدعم وحدة تعيين الذاكرة MBC3 وتعيين أزرار يد التحكّم. يمكنك استخدامه لترى ما تستطيع بيئة التشغيل تنفيذه.

يعثر المحاكي على ملفات ROM عبر `FileStorage.GetFiles()` ويقرأ محتواها الخام. تقتصر هذه العملية على العوالم وتتطلّب إذن `FileStorageReadRawFiles`. يحاكي CPU في كل إطار داخل `Update` ضمن الميزانية التي يفرضها عدّاد الحِقب لكل استدعاء (50 مللي ثانية لآلات العوالم الافتراضية في بنية اللعبة الحالية)، ويرسم شاشة LCD في `Texture2D`.

يستخدم المحاكي `System.Diagnostics.Stopwatch` لقياس الزمن. تدرج أداة التحقق `System.Diagnostics` ضمن نطاقات الأسماء المحظورة بسبب `Process`. إذا كان استخدامك لهذا النطاق يقتصر على المؤقّت `Stopwatch`، يمكنك اعتبار التحذير إنذارًا كاذبًا.

راجع تغييرات الواجهة البرمجية الواردة أعلاه قبل البناء. يحتاج العالم إلى طلب إذنَي `FileStorageApiAllowed` و`FileStorageReadRawFiles` والحصول عليهما. بقي اسم المجلد `Assets/test_UdonProgramSources/` في المستودع من نسخة سابقة اقتُبست نصوصها البرمجية من تهيئة أقدم لـ Udon (VRChat).

## Optime GBA

المصدر هو https://github.com/Exterrata/CVROptimeGBA

هذه نسخة من محاكي Optime GBA مهيّأة للعمل في ChilloutVR. تتضمّن مجلد `Proxies/` الخاص بها، وفيه `WasmBehaviour` مكتوب يدويًا وسمة `ExternallyVisibleAttribute` وتعريفات وسيطة للأنواع (`Avatar` و`AvatarPoint` و`BufferReadWriter` و`FileStorage` و`LocalPlayer` و`Networking` و`Player` و`Prop` و`World`). كُتبت جميعها قبل أن يوفّر CCK تنفيذاته الصورية الخاصة.

يرسل `Proxies/WasmBehaviour.cs` المرفق الحدث `TriggerScriptEvent` باستخدام الاستبطان وقت التشغيل. لذلك يحتاج إلى `CCKWasmProjectDescriptor.enableReflection = true`، ما يزيد حجم ملف `.wasm` المصرّف كثيرًا.

إذا حدّثت المشروع ليستخدم CCK الحالي، فاحذف `Proxies/` ودع مولّد الشيفرة والتنفيذات الصورية في CCK يتوليان إرسال الأحداث. بذلك يصغر حجم الوحدة ويمكنك إبقاء الاستبطان معطّلًا. استبدل التعريف الوسيط `BufferReadWriter` بالنوعين `BufferWriter` و`BufferReader`، وانقل استدعاءات الخصائص في شيفرة المحاكي (مثل `player.Username`) إلى دوال `Get*()`.

هذه نسخة قديمة من المشروع. تحتاج إلى إجراء هذه التعديلات عليها حتى ينجح بناؤها باستخدام CCK الحالي.

## Example Gimmicks World

| الحقل | القيمة |
| --- | --- |
| معرّف العالم | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| حزمة المصدر | `WasmExamplesWorld.unitypackage` (تتطلّب ProBuilder وTextMeshPro وأحدث بنية من CCK تدعم WASM) |

يسجّل العالم أحداث `join` و`leave` و`respawn` للاعبين، ويضمّ محادثة نصية عبر الشبكة. وفيه أيضًا منطقة لإتلاف العناصر القابلة للاستدعاء ترفع العنصر وتديره وتقلّصه قبل استدعاء `Prop.Destroy()`، ونسخة من اللاعب تصيّر اللاعب المحلي كما لو كان أمام مرآة، وعالم مصغّر داخل العالم بكاميرا تعوّض اختلاف المقياس، وبعض الأمثلة البسيطة على التسجيل.

تحتاج أربعة من النصوص البرمجية السبعة في الحزمة إلى تعديلات صغيرة لتعمل مع CCK الحالي.

### النصوص البرمجية في الحزمة

| النص البرمجي | الحالة | ملاحظات |
| --- | --- | --- |
| `CameraDepthHelper.cs` | يعمل | مكوّن تشغيل فارغ يُستخدم كعلامة. |
| `NetworkManager.cs` | يحتاج إلى تعديل | غيّر `sender.Username` إلى `sender.GetUsername()`، فهي تعمل دون إذن. وحدها `GetUserId()` تحتاج إلى `AccessUserIdentity`. |
| `PlayerClone.cs` | يحتاج إلى تعديل | انتقلت `LocalPlayer.GetPosition()` و`GetRotation()` إلى `LocalPlayer.CharacterController`. وتبقى `GetPlaySpaceScale()` كما هي. |
| `PropDestroyer.cs` | يحتاج إلى تعديل | غيّر `prop.RootTransform` إلى `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | يعمل مع تحذير | يعالج `System.IO.Path.GetFileNameWithoutExtension(filePath)` سلسلة نصية فقط، لكن أداة التحقق تعدّ `System.IO.Path` محظورًا. يمكنك إزالة التحذير باستبدال الاستدعاء بدالة مساعدة بسيطة تستخدم `LastIndexOf`. |
| `SmallWorld.cs` | يعمل | يستخدم `GetPlaySpaceScale()` بالفعل. |
| `TextWall.cs` | يحتاج إلى تعديل | تظهر `player.Username` في أربعة مواضع (`AddGlobalUserText` و`AddPlayerJoinedMessage` و`AddPlayerLeftMessage` و`AddPlayerRespawnedMessage`). استبدلها بـ `player.GetUsername()` في المواضع كلها. |

### التعديلات اللازمة لاستخدام CCK الحالي

```csharp
// NetworkManager.cs
-  SimpleLogger.Info($"Received message from {sender.Username}: {message.Length} bytes");
+  SimpleLogger.Info($"Received message from {sender.GetUsername()}: {message.Length} bytes");
```

```csharp
// PropDestroyer.cs
-  Transform rootTransform = prop.RootTransform;
+  Transform rootTransform = prop.GetRootTransform();
```

```csharp
// TextWall.cs — apply to every Username reference
-  InternalAddMessage($"\n<color=#4ECDC4><b>{player.Username}</b></color> {text}");
+  InternalAddMessage($"\n<color=#4ECDC4><b>{player.GetUsername()}</b></color> {text}");
```

```csharp
// PlayerClone.cs
-  Vector3 position = LocalPlayer.GetPosition();
-  Quaternion rotation = LocalPlayer.GetRotation();
+  Vector3 position = LocalPlayer.CharacterController.GetPosition();
+  Quaternion rotation = LocalPlayer.CharacterController.GetRotation();
```

توضّح أسطر `PlayerClone.cs` كيفية إجراء الاستدعاء، وقد تختلف أسماء المتغيّرات في الحزمة. إذا كان النص البرمجي يوضّب أيضًا رسائل الشبكة باستخدام `BufferReaderWriter`، فطبّق التغييرات الخاصة بالمخازن في الجدول أعلى هذه الصفحة.

### المقارنة باستخدام أداة التحقق في البيئة المعزولة

إذا لصقت `TextWall.cs` قبل تعديله في [أداة التحقق من النصوص البرمجية](validator.mdx)، تظهر الرسالة `` `Player.Username` not found `` في 4 مواضع، وتقترح الأداة `GetUsername` بوصفه الاسم الأقرب. وتعرض أيضًا رسالة المعلومات `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. بعد التعديل، تظهر رسالة المعلومات الخاصة بالأحداث وحدها.

## قائمة سماح بسيطة

يمكنك استخدام هذا النمط البسيط لتقييد الوصول إلى GameObject أو استدعاء راجع بقائمة من معرّفات المستخدمين. يفيدك مثلًا في إتاحة تجهيزات المكافآت أو واجهات المشرفين أو لوحات تنقيح الأخطاء التي ينبغي أن يراها المطوّرون وحدهم.

### المقتطف البرمجي الأصلي (قديم)

يستخدم المقتطف كما نُشر الخاصية القديمة `Player.UserId`، ولذلك يفشل تصريفه باستخدام CCK الحالي.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

يمكنك الآن استخدام `GetUserId()`، ولا تزال الدالة تعتمد على إذن العالم `AccessUserIdentity`. في غياب هذا الإذن، تعيد اللعبة معرّف GUID مؤلّفًا بالكامل من أصفار (`00000000-0000-0000-0000-000000000000`) عوضًا عن المعرّف الفعلي، لذا يجب أن يطلب العالم الإذن أولًا.

### النسخة المصحّحة (CCK الحالي)

```csharp
using UnityEngine;
using WasmScripting;
using CVR;

public partial class Whitelist : WasmBehaviour
{
    [SerializeField] private string[] _whitelist;
    [SerializeField] private GameObject _rewardObject;

    public bool IsWhitelisted { get; private set; }

    private Player _localPlayer;
    private bool _permissionRequested;

    private void Start()
    {
        _localPlayer = LocalPlayer.PlayerObject;

        // GetUserId() requires AccessUserIdentity. Request it once, then re-check on change.
        if (!WorldPermissions.CurrentPermissions.AccessUserIdentity && !_permissionRequested)
        {
            WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
            _permissionRequested = true;
            return;
        }

        WhitelistCheck();
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) WhitelistCheck();
    }

    private void WhitelistCheck()
    {
        if (_localPlayer == null) { Debug.LogError("Whitelist: _localPlayer null"); return; }
        if (_whitelist == null || _whitelist.Length == 0) return;

        // Without AccessUserIdentity the game returns an all-zero GUID.
        string userId = _localPlayer.GetUserId();
        if (string.IsNullOrEmpty(userId) || userId == "00000000-0000-0000-0000-000000000000") return;

        foreach (string entry in _whitelist)
        {
            if (entry == userId)
            {
                IsWhitelisted = true;
                RewardPlayer();
                return;
            }
        }
        IsWhitelisted = false;
    }

    private void RewardPlayer()
    {
        if (_rewardObject != null) _rewardObject.SetActive(true);
    }
}
```

حلّت الدالة `GetUserId()` محل الخاصية `UserId`. يكفي استدعاء `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` مرة واحدة لطلب الإذن الذي يتيح لـ `GetUserId()` إرجاع المعرّف الفعلي عوضًا عن معرّف GUID المصفّر. تعيد `OnWorldPermissionsChanged()` إجراء التحقق بعد موافقة المستخدم في نافذة طلب الإذن. إذا رفض المستخدم الطلب، يتابع النص البرمجي عمله على أساس أن المستخدم خارج قائمة السماح دون تنبيه. ويخرج التحقق مبكرًا عند وجود قيمة معدومة أو فارغة أو معرّف مؤلّف بالكامل من أصفار، فلا تتراكم الرسائل في السجل.

### الاستخدام من نص برمجي آخر

```csharp
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;

    private void Start()
    {
        if (whitelist != null && whitelist.IsWhitelisted)
            ShowAdminUi();
    }
}
```

تحتفظ `Whitelist.IsWhitelisted` بنتيجة أول تحقق، حتى تتمكّن النصوص البرمجية الأخرى من قراءتها دون استدعاء دوال الربط في كل إطار.

## تذكير بالأذونات

نمط قائمة السماح هو الوحيد الذي يحتاج إلى إذن. يستدعي `NetworkManager` و`TextWall` في عالم Example Gimmicks World الدالة `GetUsername()` التي تعمل دون إذن. وتستخدم قائمة السماح `GetUserId()` التي تتطلّب `AccessUserIdentity`. وعند غيابه تحصل على معرّف GUID مصفّر، لذا يجب أن يطلب العالم ذلك العلم. تشرح صفحة [أذونات العالم](world-permissions.md) خطوات طلب الإذن والموافقة عليه.

## صفحات ذات صلة

الصق أيًا من النصوص البرمجية أعلاه في [أداة التحقق من النصوص البرمجية](validator.mdx) لترى الأخطاء التي تظهر عند استخدامها مع CCK الحالي. تشرح صفحة [اصطلاحات الواجهة البرمجية](api-conventions.md) سبب انتقال الخصائص إلى دوال `Get*()`، ويبيّن [سجل تغييرات CCK](changelog/index.md) متى انتقلت كل واجهة، وتشرح صفحة [الأحداث](events.md) أحداث اللاعبين والعناصر القابلة للاستدعاء والشبكة المستخدمة أعلاه.
