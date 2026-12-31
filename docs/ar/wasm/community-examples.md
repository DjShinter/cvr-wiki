---
title: أمثلة من مجتمع ChilloutVR
description: مشاريع WASM شاركها منشئو المحتوى في CVR، مع شرح لما يوضّحه كل مشروع والتعديلات اللازمة لبنائه باستخدام CCK الحالي.
tags: [wasm, examples, community]
sourceHash: "452207720110"
---

تعرض هذه الصفحة مشاريع WASM التي شاركها منشئو المحتوى في مجتمع الاختبار الخاص بـ CVR، مع توضيح ما يعرضه كل مشروع والاستدعاءات التي تحتاج إلى تحديث لتتوافق مع الإصدار الحالي من CCK، وهو 4.0.3-Preview.2-WASM. وتتكرّر أسباب التعطّل في معظم النصوص البرمجية القديمة، فقد تحوّلت بعض الخصائص إلى دوال (أصبحت قراءة `Player.Username` تتمّ باستدعاء `GetUsername()`)، وانقسم `BufferReaderWriter` إلى `BufferWriter` و`BufferReader`، وانتقل التحكّم في حركة اللاعب المحلي إلى `LocalPlayer.CharacterController`.

## تغييرات الواجهة البرمجية التي تستلزم المراجعة [#api-moves-to-check]

| سابقًا | حاليًا |
| --- | --- |
| `player.Username`، `player.UserId` | `player.GetUsername()`، `player.GetUserId()` |
| `prop.RootTransform` | `prop.GetRootTransform()` |
| `new BufferReaderWriter(n)` + `Write` + `w.Buffer.Slice(0, w.Length)` | `using var w = new BufferWriter(n);` + `Write` + `Networking.SendMessage(w, ...)` أو `w.Span` |
| `new BufferReaderWriter(message)` + `Read` | `new BufferReader(message)` + `Read` |
| `LocalPlayer.GetPosition()` / `GetRotation()` | `LocalPlayer.CharacterController.GetPosition()` / `GetRotation()` |
| `LocalPlayer.SetPosition(p)`، `SetVelocity`، `SetImmobilized`، `SignalDiscontinuity` | الدوال نفسها ضمن `LocalPlayer.CharacterController` (تتلقّى `SetPosition` مؤشّر الحالة `updateGround`) |

وتظل `LocalPlayer.PlayerObject` و`GetPlaySpaceScale()` و`GetPlaySpaceOffset()` و`SetHeadHiddenCamera()` و`Respawn()` ضمن `LocalPlayer`.

## GB Emulator [#gb-emulator]

| الحقل | القيمة |
| --- | --- |
| معرّف العالم | `w+acebfff3-ec94-4d05-bdc0-cd3e72b6eee4` |
| المصدر | https://github.com/NotAKidoS/chilloutvr-gameboy |
| مجلد ROM | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` في نسخة اللعبة الحالية. يفتح زر Open Storage Folder في صفحة أذونات العالم هذا المجلد. |
| الاستخدام | تُوضَع ملفات `.gb` في المجلد المذكور أعلاه. ويتيح الضغط على `Insert` داخل اللعبة الانتقال إلى ملف ROM التالي الذي اكتشفه المحاكي. |

يعمل محاكي Game Boy متكامل داخل بيئة WASM، ويشمل محاكاة وحدة المعالجة المركزية CPU والتصيير عبر وحدة معالجة الرسوميات PPU ووحدة تعيين الذاكرة MBC3 وربط أزرار يد التحكّم. ويبيّن المشروع مدى قدرات بيئة التشغيل.

يستخدم المحاكي `FileStorage.GetFiles()` للعثور على ملفات ROM، ثم يقرأها باعتبارها ملفات اللاعب نفسه. وتقتصر هذه الإمكانية على العوالم، وتتطلّب إذن Read User Files ‏(`FileStorageReadRawFiles`). ويحاكي المعالج في كل إطار ضمن `Update` مع الالتزام بالمهلة الزمنية المخصّصة للعالم، وهي 200 مللي ثانية كحدّ أقصى لكل استدعاء ونحو 200 مللي ثانية في الثانية (انظر [الحدود](limits.md#compute-budget))، ويرسم صورة شاشة LCD في `Texture2D`.

لقياس الزمن، يستخدم المحاكي `System.Diagnostics.Stopwatch` الذي يمكن بناؤه وتشغيله ضمن النص البرمجي. لكن أداة التحقّق لا تزال تسجّل وجود `using System.Diagnostics;` بوصفه الخطأ `CVR0002`، فيفشل التحقّق. ويختفي الخطأ عند كتابة `System.Diagnostics.Stopwatch` باسمه الكامل وحذف عبارة `using`.

تُراجع استدعاءات المشروع وفق تغييرات الواجهة البرمجية المذكورة أعلاه قبل البناء. ويجب أن يطلب العالم الإذنَين `FileStorageApiAllowed` و`FileStorageReadRawFiles` ويحصل عليهما. ويعود اسم المجلد `Assets/test_UdonProgramSources/` في المستودع إلى نسخة سابقة من المحاكي نُقلت إلى Udon (VRChat) واقتُبست منها النصوص البرمجية الحالية.

## Optime GBA [#optime-gba]

المصدر: https://github.com/Exterrata/CVROptimeGBA

نسخة من محاكي Optime GBA نُقلت إلى ChilloutVR. ويحتوي المشروع على مجلده الخاص `Proxies/`، وفيه تنفيذ مكتوب يدويًا لـ `WasmBehaviour` والسمة `ExternallyVisibleAttribute` وتعريفات وسيطة للأنواع (`Avatar` و`AvatarPoint` و`BufferReadWriter` و`FileStorage` و`LocalPlayer` و`Networking` و`Player` و`Prop` و`World`). وقد كُتبت جميعها قبل توفير التنفيذات الصورية الخاصة بـ CCK.

يرسل الملف المرفق `Proxies/WasmBehaviour.cs` الحدث `TriggerScriptEvent` باستخدام الاستبطان وقت التشغيل، ولذلك يتطلّب ضبط `CCKWasmProjectDescriptor.enableReflection = true`، ما يزيد حجم ملف `.wasm` المصرَّف زيادة كبيرة.

عند تحديث المشروع ليتوافق مع CCK الحالي، يُحذف مجلد `Proxies/` ليتولّى مولّد الشيفرة والتنفيذات الصورية في CCK إرسال الأحداث، فيصغر حجم الوحدة ويمكن إبقاء الاستبطان معطّلًا. ويُستبدل التعريف الوسيط `BufferReadWriter` بالنوعين `BufferWriter` و`BufferReader`، وتُستبدل استدعاءات الخصائص في شيفرة المحاكي (مثل `player.Username`) بدوال `Get*()`.

يحتاج المشروع إلى إعادة تنظيم الشيفرة على هذا النحو قبل أن يصبح بالإمكان بناء هذه النسخة القديمة بنجاح باستخدام CCK الحالي.

## Example Gimmicks World [#example-gimmicks-world]

| الحقل | القيمة |
| --- | --- |
| معرّف العالم | `w+54dbf379-6456-4b8d-bfe4-a4c3a509a337` |
| حزمة المصدر | `WasmExamplesWorld.unitypackage` (تتطلّب ProBuilder وTextMeshPro وأحدث نسخة من CCK تدعم WASM) |

يسجّل العالم أحداث اللاعبين `join` و`leave` و`respawn`، ويوفّر محادثة نصّية عبر الشبكة. كما يضمّ منطقة ترفع العنصر القابل للاستدعاء وتديره وتصغّره قبل إتلافه باستدعاء `Prop.Destroy()`، ونسخةً من اللاعب المحلي تُعرض كما لو كانت انعكاسه في المرآة، وعالمًا مصغّرًا داخل العالم الأصلي تستخدم كاميرته تصحيحًا للمقياس، إلى جانب بضعة أمثلة بسيطة على تسجيل الرسائل.

تحتاج أربعة من النصوص البرمجية السبعة في الحزمة إلى تعديلات بسيطة للتوافق مع CCK الحالي.

### النصوص البرمجية في الحزمة [#scripts-in-the-package]

| النص البرمجي | الحالة | ملاحظات |
| --- | --- | --- |
| `CameraDepthHelper.cs` | يعمل | مكوّن سلوك فارغ يُستخدم للتمييز فقط، ولا يتأثّر بتغييرات الواجهة. |
| `NetworkManager.cs` | يحتاج إلى تعديل | تُستبدل `sender.Username` بـ `sender.GetUsername()` التي لا تتطلّب إذنًا. وحدها `GetUserId()` تتطلّب `AccessUserIdentity`. |
| `PlayerClone.cs` | يحتاج إلى تعديل | انتقلت `LocalPlayer.GetPosition()` و`GetRotation()` إلى `LocalPlayer.CharacterController`، ولم تتغيّر `GetPlaySpaceScale()`. |
| `PropDestroyer.cs` | يحتاج إلى تعديل | تُستبدل `prop.RootTransform` بـ `prop.GetRootTransform()`. |
| `SimpleLogger.cs` | يعمل في الغالب | تعالج `System.IO.Path.GetFileNameWithoutExtension(filePath)` السلسلة النصية وحدها، وينجح البناء، لكن أداة التحقّق تسجّل استخدام `System.IO.Path` بوصفه الخطأ `CVR0003`. ويختفي الخطأ عند استخدام دالة مساعدة بسيطة تعتمد على `LastIndexOf`. |
| `SmallWorld.cs` | يعمل | يستخدم `GetPlaySpaceScale()` بالفعل. |
| `TextWall.cs` | يحتاج إلى تعديل | تُستخدم `player.Username` في أربعة مواضع (`AddGlobalUserText` و`AddPlayerJoinedMessage` و`AddPlayerLeftMessage` و`AddPlayerRespawnedMessage`)، وتُستبدل في كل منها بـ `player.GetUsername()`. |

### التعديلات اللازمة للتوافق مع CCK الحالي [#required-edits-for-current-cck]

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

توضّح أسطر `PlayerClone.cs` صيغة الاستدعاء المطلوبة، وقد تختلف أسماء المتغيّرات في الحزمة. وإذا كان النص البرمجي يستخدم `BufferReaderWriter` أيضًا لحزم رسائل الشبكة، فيلزم تطبيق التغييرات الخاصة بمخازن البيانات في الجدول أعلى الصفحة.

### المطابقة مع نتائج أداة التحقّق في البيئة المعزولة [#cross-reference-against-the-sandbox-validator]

عند لصق `TextWall.cs` قبل تعديله في [أداة التحقّق من النصوص البرمجية](validator.mdx)، يفشل التصريف بالخطأ `CS1061` ('Player' does not contain a definition for 'Username') في كل موضع من المواضع الأربعة، وتظهر أيضًا الرسالة المعلوماتية `Game events detected: OnPlayerJoined, OnPlayerLeft, OnPlayerRespawned`. وبعد التعديل لا تظهر سوى الرسالة المعلوماتية الخاصة بالأحداث.

## قائمة سماح بسيطة [#simple-whitelist]

يتيح هذا النمط البرمجي حصر الوصول إلى GameObject أو إلى استدعاء راجع في أصحاب معرّفات المستخدمين الواردة في قائمة سماح. ومن تطبيقاته تجهيزات المكافآت وواجهات المشرفين المتراكبة ولوحات تنقيح الأخطاء المخصّصة للمطوّرين وحدهم.

### المقتطف الأصلي (قديم) [#original-snippet-outdated]

يستخدم المقتطف كما نُشر الخاصية القديمة `Player.UserId`، فلا يمكن تصريفه باستخدام CCK الحالي.

```csharp
if (whitelist == _localPlayer.UserId) { ... }
```

أصبحت الخاصية متاحة بصيغة الدالة `GetUserId()`، ولا تزال تتطلّب إذن العالم `AccessUserIdentity`. وفي غيابه تعيد اللعبة معرّف GUID مكوّنًا من أصفار فقط (`00000000-0000-0000-0000-000000000000`) بدلًا من المعرّف الحقيقي، ولذلك يجب أن يطلب العالم الإذن أولًا.

### النسخة المصحّحة (CCK الحالي) [#fixed-version-current-cck]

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
    private bool _checkNextFrame;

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
        // Right after the player presses Apply, GetUserId() still answers with the
        // previous choice, so run the check on the next frame.
        if (WorldPermissions.CurrentPermissions.AccessUserIdentity) _checkNextFrame = true;
    }

    private void Update()
    {
        if (!_checkNextFrame) return;
        _checkNextFrame = false;
        WhitelistCheck();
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

تحوّلت الخاصية `UserId` في المقتطف الأصلي إلى الدالة `GetUserId()`. ويتيح طلب الإذن مرة واحدة باستدعاء `WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true })` للدالة `GetUserId()` إعادة المعرّف الحقيقي بدلًا من معرّف GUID المكوّن بالكامل من أصفار، عند منح الإذن. وعندما يوافق اللاعب على الطلب، تجدول `OnWorldPermissionsChanged()` التحقّق للإطار التالي، لأن `GetUserId()` لا تزال تعيد نتيجة الاختيار السابق أثناء تنفيذ ذلك الحدث. وإذا رفض اللاعب الطلب، تنتهي العملية باعتباره غير مدرج في قائمة السماح دون تنبيه. وتنهي فحوص القيمة المعدومة والفارغة والمعرّف المكوّن من أصفار عملية التحقّق مبكرًا دون إغراق السجل بالرسائل.

### استخدام النتيجة من نص برمجي آخر [#consuming-from-another-script]

```csharp
using UnityEngine;
using WasmScripting;

// World script. Shows the admin UI once the Whitelist has confirmed the local player.
public partial class AdminPanel : WasmBehaviour
{
    public Whitelist whitelist;
    public GameObject adminUi;

    private bool _shown;

    private void Update()
    {
        // The answer can arrive well after Start (the player may still be looking at
        // the permission prompt), so keep checking the cached flag until it is true.
        if (_shown || whitelist == null || !whitelist.IsWhitelisted) return;
        _shown = true;
        if (adminUi != null) adminUi.SetActive(true);
    }
}
```

تحتفظ `Whitelist.IsWhitelisted` بنتيجة التحقّق لإعادة استخدامها، بحيث تظل تكلفة فحصها من النصوص البرمجية الأخرى منخفضة في كل إطار إلى حين ورود النتيجة.

## الأذونات المطلوبة [#permissions-reminder]

في شأن الوصول إلى هوية المستخدم، يحتاج نمط قائمة السماح وحده إلى إذن. ويستدعي النصّان `NetworkManager` و`TextWall` في عالم Example Gimmicks World الدالة `GetUsername()` التي تعمل دون إذن. أما قائمة السماح فتستخدم `GetUserId()` التي تتطلّب `AccessUserIdentity` وتعيد معرّف GUID مكوّنًا بالكامل من أصفار عند غياب الإذن، لذا يجب أن يطلب العالم هذا الإذن. وتصف صفحة [أذونات العالم](world-permissions.md) ما يراه اللاعب والموافقات الجزئية وطريقة اختبار نافذة طلب الإذن من جديد.

## صفحات ذات صلة [#related]

يمكن لصق أي من النصوص البرمجية أعلاه في [أداة التحقّق من النصوص البرمجية](validator.mdx) لمعرفة الأخطاء التي تظهر عند استخدام CCK الحالي. وتشرح صفحة [اصطلاحات الواجهة البرمجية](api-conventions.md) سبب تحويل الخصائص إلى دوال `Get*()`، ويبيّن [سجل تغييرات CCK](changelog/index.md) توقيت نقل كل واجهة، وتتناول صفحة [الأحداث](events.md) أحداث اللاعبين والعناصر القابلة للاستدعاء والشبكة المستخدمة هنا.
