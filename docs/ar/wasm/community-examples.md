---
title: أمثلة من مجتمع ChilloutVR
description: مشاريع WASM شاركها منشئو المحتوى في CVR، مع شرح لما يوضّحه كل مشروع والتعديلات اللازمة لبنائه باستخدام CCK الحالي.
tags: [wasm, examples, community]
sourceHash: "f3eb3259a961"
---

تضمّ هذه الصفحة مشاريع WASM شاركها منشئو المحتوى في مجتمع اختبار CVR، وتبيّن ما يوضّحه كل مشروع والاستدعاءات التي يلزم تحديثها لتعمل مع نسخة CCK الحالية، 4.0.3-Preview.2-WASM. وتتعطّل معظم النصوص البرمجية القديمة عند المواضع نفسها، فالأعضاء التي كانت تُستخدم كخصائص أصبحت دوالًا، وأصبحت قراءة `Player.Username` مثلًا تتمّ باستدعاء `GetUsername()`، وانقسم `BufferReaderWriter` إلى `BufferWriter` و`BufferReader`، وانتقلت دوال التحكّم في حركة اللاعب المحلي إلى `LocalPlayer.CharacterController`.

## تغييرات الواجهة البرمجية المؤثّرة في الأمثلة [#api-moves-to-check]

| سابقًا | حاليًا |
| --- | --- |
| `player.Username`، `player.UserId` | `player.GetUsername()`، `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` أو `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`، `SetVelocity`، `SetImmobilized`، `SignalDiscontinuity` | الدوال نفسها على `LocalPlayer.CharacterController` (تأخذ `SetPosition` العلم `updateGround`) |

أما `LocalPlayer.PlayerObject` و`GetPlaySpaceScale()` و`GetPlaySpaceOffset()` و`SetHeadHiddenCamera()` و`Respawn()`، فما زالت متاحة ضمن `LocalPlayer`.

## GB Emulator [#gb-emulator]

| الحقل | القيمة |
| --- | --- |
| معرّف العالم | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| المصدر | https://github.com/NotAKidoS/chilloutvr-gameboy |
| مجلد ROM | `%LOCALAPPDATA%/ChilloutVR/LocalStorage/acebfff3-ec94-4d05-bdc0-cd3e72b6eee4/` |
| طريقة الاستخدام | ضع ملفات `.gb` في المجلد أعلاه. اضغط `Insert` داخل اللعبة للانتقال إلى ملف ROM التالي الذي اكتشفه المحاكي. |

يعمل محاكي Game Boy الكامل داخل بيئة تشغيل WASM، ويوضّح نطاق ما يمكن تنفيذه فيها. فهو يحاكي المعالج CPU، ويتولّى التصيير عبر وحدة PPU، ويدعم وحدة تعيين الذاكرة MBC3 وربط أزرار يد التحكّم.

يبحث المحاكي عن ملفات ROM باستدعاء `FileStorage.GetFiles()`، ثم يقرأ محتوياتها الخام. وتقتصر القراءة بهذه الطريقة على العوالم، وتتطلّب إذن `FileStorageReadRawFiles`. ويحاكي المعالج في كل إطار ضمن `Update`، ملتزمًا بميزانية الحوسبة التي يفرضها عدّاد الحِقب لكل استدعاء (50 مللي ثانية للآلات الافتراضية في العوالم في نسخة اللعبة الحالية)، ويرسم صورة شاشة LCD في `Texture2D`.

يقيس المحاكي الزمن باستخدام `System.Diagnostics.Stopwatch`. وتعدّ أداة التحقّق نطاق الأسماء `System.Diagnostics` محظورًا لاحتوائه على `Process`، لكن إذا اقتصر الاستخدام على قياس الزمن بالمؤقّت `Stopwatch`، فالتحذير إنذار كاذب.

قبل البناء، تُراجع الاستدعاءات في ضوء تغييرات الواجهة البرمجية الواردة أعلاه. ويجب أن يطلب العالم الإذنَين `FileStorageApiAllowed` و`FileStorageReadRawFiles` وأن يحصل عليهما. أما اسم المجلد `Assets/test_UdonProgramSources/` في المستودع، فيعود إلى نسخة سابقة نُقلت إلى Udon ‏(VRChat) واستُمدّت منها النصوص البرمجية الحالية.

## Optime GBA [#optime-gba]

المستودع الذي يضمّ شيفرة المشروع هو https://github.com/Exterrata/CVROptimeGBA

نُقل محاكي Optime GBA للعمل في ChilloutVR، وأُرفق به مجلد `Proxies/` الذي يضمّ تنفيذًا مكتوبًا يدويًا لـ `WasmBehaviour`، وسمة `ExternallyVisibleAttribute`، وتعريفات وسيطة للأنواع `Avatar` و`AvatarPoint` و`BufferReadWriter` و`FileStorage` و`LocalPlayer` و`Networking` و`Player` و`Prop` و`World`. وتعود هذه التعريفات جميعًا إلى ما قبل إتاحة التنفيذات الصورية في CCK.

يرسل الملف المرفق `Proxies/WasmBehaviour.cs` الحدث `TriggerScriptEvent` بالاستبطان وقت التشغيل، ما يستلزم ضبط `CCKWasmProjectDescriptor.enableReflection = true` ويزيد حجم ملف `.wasm` المصرَّف زيادةً كبيرة.

لنقل المشروع إلى CCK الحالي، يُحذف مجلد `Proxies/` ليتولّى مولّد الشيفرة والتنفيذات الصورية في CCK إرسال الأحداث. وبهذا تصغر الوحدة ويمكن إبقاء الاستبطان معطّلًا. ويُستبدل التعريف الوسيط `BufferReadWriter` بالنوعين `BufferWriter` و`BufferReader`، وتتحوّل الاستدعاءات التي تُجرى بصيغة الخصائص في شيفرة المحاكي، مثل `player.Username`، إلى استدعاءات لدوال `Get*()`.

هذه نسخة قديمة من المشروع، ويتوقّف نجاح بنائها باستخدام CCK الحالي على إعادة تنظيم الشيفرة وفق التغييرات المذكورة.

## Example Gimmicks World [#example-gimmicks-world]

| الحقل | القيمة |
| --- | --- |
| معرّف العالم | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| حزمة المصدر | `WasmExamplesWorld.unitypackage` (تتطلّب ProBuilder وTextMeshPro وأحدث بنية من CCK تدعم WASM) |

يسجّل العالم أحداث اللاعبين `join` و`leave` و`respawn`، ويتيح محادثة نصّية عبر الشبكة. ويضمّ أيضًا منطقة لإتلاف العناصر القابلة للاستدعاء، ترفع العنصر وتديره وتصغّره قبل استدعاء `Prop.Destroy()`، ونسخةً تحاكي انعكاس اللاعب المحلي في مرآة، وعالمًا مصغّرًا داخل العالم الرئيسي تضبط كاميرته العرض لتعويض فرق المقياس، فضلًا عن بضعة أمثلة بسيطة على كتابة السجلّات.

تتطلّب أربعة نصوص برمجية من أصل سبعة في الحزمة تعديلات طفيفة حتى تعمل مع CCK الحالي.

### النصوص البرمجية في الحزمة [#scripts-in-the-package]

| النص البرمجي | الحالة | ملاحظات |
| --- | --- | --- |
| `CameraDepthHelper.cs` | يعمل | مكوّن تشغيل فارغ يُستخدم كعلامة. |
| `NetworkManager.cs` | يحتاج إلى تعديل | غيّر `sender.Username` إلى `sender.GetUsername()`، فهي تعمل دون إذن. وحدها `GetUserId()` تحتاج إلى `AccessUserIdentity`. |
| `PlayerClone.cs` | يحتاج إلى تعديل | انتقلت `LocalPlayer.GetPosition()` و`GetRotation()` إلى `LocalPlayer.CharacterController`. وتبقى `GetPlaySpaceScale()` كما هي. |
| `PropDestroyer.cs` | يحتاج إلى تعديل | غيّر `prop.RootTransform` إلى `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | يعمل مع تحذير | يعالج `System.IO.Path.GetFileNameWithoutExtension(filePath)` سلسلة نصية فقط، لكن أداة التحقق تعدّ `System.IO.Path` محظورًا. يمكنك إزالة التحذير باستبدال الاستدعاء بدالة مساعدة بسيطة تستخدم `LastIndexOf`. |
| `SmallWorld.cs` | يعمل | يستخدم `GetPlaySpaceScale()` بالفعل. |
| `TextWall.cs` | يحتاج إلى تعديل | تظهر `player.Username` في أربعة مواضع (`AddGlobalUserText` و`AddPlayerJoinedMessage` و`AddPlayerLeftMessage` و`AddPlayerRespawnedMessage`). استبدلها بـ `player.GetUsername()` في المواضع كلها. |

### تعديلات التوافق مع CCK الحالي [#required-edits-for-current-cck]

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

تبيّن أسطر `PlayerClone.cs` صيغة الاستدعاء، وقد تختلف أسماء المتغيّرات في الحزمة. وإذا كان النص البرمجي يحزّم أيضًا رسائل الشبكة باستخدام `BufferReaderWriter`، فتسري عليه تعديلات مخازن البيانات المبيّنة في الجدول أعلى الصفحة.

### المقارنة بنتائج أداة التحقّق في البيئة المعزولة [#cross-reference-against-the-sandbox-validator]

عند لصق `TextWall.cs` بصيغته الأصلية في [أداة التحقّق من النصوص البرمجية](validator.mdx)، تظهر رسالة الخطأ `` `Player.Username` not found `` في أربعة مواضع، وتقترح الأداة `GetUsername` بوصفه أقرب اسم مطابق. وتظهر أيضًا الرسالة المعلوماتية `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`، وهي الرسالة الوحيدة التي تبقى بعد التعديل.

## قائمة سماح بسيطة [#simple-whitelist]

تتيح هذه الطريقة قصر الوصول إلى GameObject أو إلى استدعاء راجع على أصحاب معرّفات المستخدمين المدرجة في قائمة السماح. ومن استخداماتها إتاحة تجهيزات المكافآت أو واجهات المشرفين أو لوحات تنقيح الأخطاء المخصّصة للمطوّرين وحدهم.

### المقتطف الأصلي (لإصدار سابق) [#original-snippet-outdated]

يعتمد المقتطف بصيغته المنشورة على الخاصية القديمة `Player.UserId`، ولذلك يتعذّر تصريفه باستخدام CCK الحالي.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

حلّت الدالة `GetUserId()` محلّ الخاصية، ولا يزال استخدامها يتطلّب إذن العالم `AccessUserIdentity`. فإذا لم يُمنح العالم هذا الإذن، أعادت اللعبة معرّف GUID مكوّنًا كلّه من أصفار (`00000000-0000-0000-0000-000000000000`) بدلًا من المعرّف الفعلي، لذا يلزم أن يطلب العالم الإذن أولًا.

### المقتطف المصحّح (لإصدار CCK الحالي) [#fixed-version-current-cck]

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

حلّت الدالة `GetUserId()` محلّ الخاصية `UserId`، ويكفي طلب الإذن مرة واحدة باستدعاء `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` حتى تعيد `GetUserId()` المعرّف الفعلي عند منح الإذن، بدلًا من معرّف GUID المكوّن من أصفار. وتعيد `OnWorldPermissionsChanged()` التحقّق بعد موافقة المستخدم في نافذة طلب الإذن، أما إذا رفض الطلب، فيُعامل على أنه خارج قائمة السماح من دون تنبيه. وينتهي التحقّق مبكرًا إذا كانت القيمة معدومة أو فارغة أو كان المعرّف مكوّنًا كلّه من أصفار، تفاديًا لتكرار الرسائل في السجل.

### قراءة نتيجة التحقّق من نص برمجي آخر [#consuming-from-another-script]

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

تخزّن `Whitelist.IsWhitelisted` نتيجة التحقّق الأول لتتمكّن النصوص البرمجية الأخرى من قراءتها دون استدعاء دوال الربط في كل إطار.

## أذونات الوصول إلى هوية المستخدم [#permissions-reminder]

في ما يخصّ قراءة هوية المستخدم، لا يحتاج إلى إذن سوى مثال قائمة السماح. ففي عالم Example Gimmicks World، يستخدم `NetworkManager` و`TextWall` الدالة `GetUsername()` التي تعمل دون إذن. أما قائمة السماح فتستدعي `GetUserId()`، التي تتطلّب `AccessUserIdentity` وتعيد عند غيابه معرّف GUID مكوّنًا كلّه من أصفار، لذلك يجب أن يطلب العالم هذا الإذن. وتشرح صفحة [أذونات العالم](world-permissions.md) آلية طلبه والموافقة عليه.

## صفحات ذات صلة [#related]

تعرض [أداة التحقّق من النصوص البرمجية](validator.mdx)، عند لصق أيّ من النصوص أعلاه، الأخطاء التي تظهر عند استخدامه مع CCK الحالي. وتوضّح صفحة [اصطلاحات الواجهة البرمجية](api-conventions.md) سبب تحويل الخصائص إلى دوال `Get*()`، ويوثّق [سجل تغييرات CCK](changelog/index.md) توقيت انتقال كل واجهة، وتشرح صفحة [الأحداث](events.md) أحداث اللاعبين والعناصر القابلة للاستدعاء والشبكة المستخدمة في الأمثلة.
