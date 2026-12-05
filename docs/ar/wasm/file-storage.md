---
title: تخزين الملفات
description: كيف تحفظ النصوص البرمجية في عوالم CVR ملفات تبقى بين الجلسات، وكيف تُخزّن على القرص، وكيف تعمل حصّة التخزين التي يوافق عليها المستخدم، وأين يختلف سلوك البنية الحالية للعبة.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

تستطيع النصوص البرمجية في العوالم حفظ بيانات تبقى بين الجلسات. هذه الإمكانية غير متاحة للعناصر القابلة للاستدعاء أو الشخصيات الافتراضية. تُحفَظ الملفات في مجلد خاص بكل عالم، هو `ChilloutVR/WorldData/{worldId}/LocalStorage/` داخل مجلد بيانات التطبيقات المحلية. يُموَّه محتوى كل ملف بعملية XOR باستخدام مفتاح عشوائي من 128 بايت. تتعامل مع الملف باسمه، ويُحفَظ على القرص باسم مشتقّ من قيمة تجزئة، فيعمل التخزين عمليًا كمخزن مفاتيح وقيم. تحدّد أذونات العالم حصّة التخزين، وهي 4 MB ما لم تطلب المزيد.

## المتطلبات

استخدم نصًا برمجيًا لعالم. لا توجد دوال `FileStorage` إلا في رابط العوالم، لذلك يكون كل استدعاء لها في عنصر قابل للاستدعاء أو شخصية افتراضية تنفيذًا صوريًا فارغًا يعيد قيمة افتراضية.

يجب أيضًا أن يوافق المستخدم على إذن العالم `FileStorageApiAllowed`. حتى يوافق، يرمي كل استدعاء الاستثناء `WasmAccessDeniedException` بالرسالة "File Storage API is currently not permitted." (راجع [أذونات العالم](world-permissions.md)). يجب أن تتّسع حصّة `FileStorageStorageLimit` التي وافق عليها المستخدم لكل ما تكتبه.

في البنية الحالية للعبة، تحتاج أيضًا إلى `FileStorageReadRawFiles` لإنشاء ملف. عند غياب هذا الإذن، يعيد البحث عن اسم لا يقابله ملف بعد نتيجة فارغة، ويرمي أول استدعاء لـ `WriteFile` بهذا الاسم الاستثناء `ArgumentNullException`. راجع [الاختلافات في البنية الحالية للعبة](#differences-in-the-current-game-build) للتفاصيل.

## طلب الإذن

في التنفيذ الصوري الحالي ضمن CCK، يعمل `WasmScripting.FileStorage` كصنف مغلّف بسيط يمرّر كل استدعاء مباشرة إلى `FileStorageManager`. لا يتضمّن الدالتين المساعدتين `CanUseFileStorage` و`RequestUseFileStorage`، لذا استدعِ `WorldPermissions.Request` بنفسك. اطلب أيضًا إذن قراءة الملفات الخام حتى تتمكّن من إنشاء ملفات جديدة في البنية الحالية للعبة.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

ثم عالج الحدث `OnWorldPermissionsChanged` لتتابع من حيث توقّفت بعد موافقة المستخدم. قد يسمح المستخدم بالتخزين ويرفض قراءة الملفات الخام، لذا تحقّق من العلَمين.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## الواجهة البرمجية المتاحة

يعرّف `FileStorageBindings` (واسم نسخته في CCK هو `WasmScripting.FileStorageBindings`) إحدى عشرة دالة مضيف في وحدة الاستيراد `CVR`، ولا تُربط إلا في رابط العوالم. تتحقّق كل دالة من صلاحية الوصول باستخدام `(Any, Any, Any)` ثم تستدعي `FileStorageManager.CheckAPIAccess`.

| واجهة الضيف البرمجية (`WasmScripting.FileStorage`) | استيراد من المضيف | ملاحظات |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | يقرأ الملف كاملًا، ويخصّص المضيف مساحة للنتيجة في ذاكرة الضيف |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | يقرأ نطاقًا من الملف، ويعيد نتيجة فارغة إذا تجاوز النطاق نهايته |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | يستبدل الملف مع مراعاة حصّة التخزين |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | صُمّم للكتابة عند إزاحة محدّدة، لكنه يُلحق البيانات بنهاية الملف في البنية الحالية للعبة (انظر أدناه) |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | يغيّر الاسم داخل العالم نفسه، ويرمي `IOException` إذا كان الاسم الجديد مستخدمًا |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | يعيد جميع الأسماء |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | يعيد الحجم على القرص بالبايت، بما في ذلك الترويسة، في البنية الحالية للعبة |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | يعيد عدد البايتات التي يشغلها هذا العالم |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | يعيد حصّة التخزين الحالية |

تنتقل الأسماء بين الضيف والمضيف بترميز UTF-8 عبر `WasmBindingUtils.ReadString`.

## صيغة التخزين على القرص

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

يكتب `FileStorageManager` كل ملف بامتداد `.wasmdata` وفق الصيغة الآتية.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

تُكتب البيانات أولًا إلى `{hash}.part.wasmdata`. عند انتهاء الكتابة تحذف اللعبة الملف القديم `{hash}.wasmdata` وتنقل الملف المؤقّت إلى مكانه. يحدث ذلك حتى إذا رمت الكتابة استثناءً قبل اكتمالها، وقد يتبقّى ملف مبتور بعد فشل الكتابة.

يُحتسب `index.wasmdata` ضمن حصّة التخزين وحدّ 1000 ملف مثل أي ملف آخر بامتداد `.wasmdata`. في البنية الحالية للعبة، يفشل البحث في الفهرس دائمًا. فعندما يجد سجلًا مطابقًا، يتوقّف دون العثور على الملف، فتلجأ اللعبة إلى فحص المجلد. وعندما تعثر على الملف بهذا الفحص، تكتب في الفهرس سجلًا آخر بحجم (32 + طول الاسم) × 2 + 2 بايت عند الموضع الذي توقّفت عنده القراءة. إذا كان الفهرس صغيرًا، يكون الموضع عند نهاية الملف فيزداد حجمه. وإذا تجاوز حجم الفهرس حجم مخزن القراءة، أو توقّف البحث عند سجل مطابق قبل النهاية، فقد تُستبدل بايتات موجودة بالسجل الجديد. في الحالتين، لا يمكنك الاعتماد على الفهرس للعثور على ملفاتك، ويُحتسب كامل حجمه ضمن حصّة التخزين.

## الوصول إلى الملفات بأسمائها

مرّر أسماء منطقية مثل `"player_stats.bin"` أو `"session/last-run.json"`. يخضع الاسم للتجزئة، لذا لا تنشئ الشرطة المائلة فيه مجلدًا فرعيًا، ويكون اسم الملف على القرص دائمًا قيمة تجزئة واحدة. تعامل مع الأسماء على أنها ضمن نطاق أسماء واحد بلا تفرّعات، وإذا أردت تجميع الملفات فعبّر عن ذلك في الاسم نفسه.

## حصّة التخزين

القيمة الافتراضية عند تقديم الطلب هي 4 MB (`FileStorageStorageLimit = 4194304` في `WorldPermissions` وفي التنفيذ الصوري ضمن CCK). حدّ العالم الذي لم يُطبّق له أي طلب هو 0. يستطيع المستخدم تغييره عند ظهور طلب الإذن أول مرة أو لاحقًا من واجهة CVR، التي تعرض 46 درجة من 1 KB إلى 16 GB.

إذا رفعت الكتابة قيمة `sum(file sizes) + bufferSize` فوق `_maxSizeLimit`، ترمي استثناءً لأن `FileStorageManager.CheckCanWrite` يفحص محتويات المجلد ويرفض العملية. ويرمي إنشاء ملف جديد بامتداد `.wasmdata` استثناءً أيضًا إذا كان هناك 1000 ملف منه بالفعل (الحدّ `MaxFileLimit = 1000`). تعيد `GetTotalCapacity()` الحدّ الحالي، وتعيد `GetTotalSize()` الحجم المستخدم حاليًا بما فيه الترويسات والفهرس.

## الملفات الخام

يتيح علم آخر، هو `FileStorageReadRawFiles`، للعالم قراءة الملفات الخام التي وضعها المستخدم في المجلد، أي الملفات التي لم يكتبها هذا النص البرمجي، خارج حصّة التخزين. الغرض منه إتاحة حزم محتوى كبيرة للقراءة فقط يضعها المستخدم في المجلد عمدًا. وتظل عمليات الكتابة خاضعة لحصّة التخزين.

في البنية الحالية للعبة، تعرض `GetFiles` كل ملف في `LocalStorage/` لا ينتهي اسمه بـ `.wasmdata`، سواء مُنح الإذن أم لا. لكن قراءة أيّ من هذه الملفات باسمه تتطلّب الإذن. تُعامَل هذه الملفات على أنها `IsUserFile`، فلا تخضع لعملية XOR ولا تدخل ضمن حصّة التخزين. وإذا استدعيت `DeleteFile` أو `RenameFile` على أحدها، تحذف ملف المستخدم أو تنقله.

## الاختلافات في البنية الحالية للعبة

نسخة `FileStorageManager` في بنية اللعبة (فرع public-scripting، البنية 27001621) أقدم من النسخة في CCK 4.0.3-Preview.2-WASM. يشغّل وضع الاختبار في المحرّر نسخة CCK، لذلك قد ينجح الحفظ في Play Mode ويفشل في اللعبة. اكتب نصّك البرمجي وفق السلوك الموضّح في عمود اللعبة.

| الاستدعاء | البنية الحالية للعبة | CCK 4.0.3-Preview.2-WASM في المحرّر |
| --- | --- | --- |
| `WriteFile(name, bytes)` أو `RenameFile` باسم لا يقابله ملف | يرمي `ArgumentNullException` ما لم يُمنح إذن `FileStorageReadRawFiles` | ينشئ الملف |
| `WriteFile(name, bytes, offset)` باسم لا يقابله ملف | يرمي استثناءً سواء مُنح إذن قراءة الملفات الخام أم لا (`ArgumentNullException` أو `FileNotFoundException`) | ينشئ الملف |
| `ReadFile(name)` أو `GetFileSize(name)` لاسم لا يقابله ملف | يرمي استثناءً (`ArgumentNullException` دون إذن قراءة الملفات الخام، و`FileNotFoundException` عند منحه) | يعيد ملفًا فارغًا أو `0` |
| `DeleteFile(name)` لاسم لا يقابله ملف | يرمي `ArgumentNullException` ما لم يُمنح إذن قراءة الملفات الخام | لا يفعل شيئًا |
| `WriteFile(name, bytes, offset)` عندما تكون `offset` أكبر من 0 | يُبقي المحتوى القديم كاملًا ويُلحق به `bytes` مهما كانت الإزاحة | ينسخ أول `offset` بايت (ويملأ ما بعد نهاية الملف بأصفار)، ثم يكتب `bytes` ويُبقي ما تبقّى من المحتوى القديم |
| `ReadFile(name, offset, 0)` عندما تكون `offset` أكبر من 0 | يعيد ملفًا فارغًا | يقرأ من `offset` إلى نهاية الملف |
| `GetFileSize(name)` | الحجم على القرص، وفيه 129 بايت للترويسة بالإضافة إلى طول الاسم | طول البيانات وحدها |
| `GetFiles()` | يعرض أيضًا كل ملف لا ينتهي اسمه بـ `.wasmdata`، سواء مُنح إذن قراءة الملفات الخام أم لا | يعرض ملفات المستخدم عند منح إذن قراءتها فقط |
| `GetTotalSize()` قبل أن ينشئ أي استدعاء آخر مجلد `LocalStorage/` | يرمي `DirectoryNotFoundException` | يعيد `0` |
| `DeleteFile` أو `RenameFile` على ملف خام للمستخدم | يحذف الملف أو ينقله | يرمي `UnauthorizedAccessException` |
| قيمة سالبة لـ `offset` أو `length` | لا يتحقّق منها | يرمي `ArgumentOutOfRangeException` |
| أسماء تتضمّن محارف من خارج ASCII | تُحفَظ، لكن يتعذّر العثور عليها لاحقًا لأن الترويسة تخزّن عدد المحارف بينما يقارنه البحث بعدد بايتات UTF-8 | تعمل |
| `index.wasmdata` | لا يُستخدم للعثور على ملف، لكن الاستدعاءات التي تعثر على ملف موجود تكتب فيه، لذلك قد يكبر أو تُستبدل بعض سجلاته | لا يُستخدم |

إلى أن تعتمد إحدى بنى اللعبة الشيفرة الأحدث، اطلب `FileStorageReadRawFiles` مع `FileStorageApiAllowed`، واقتصر على محارف ASCII في أسماء الملفات. استدعِ `FileExists` قبل `ReadFile` أو `GetFileSize` أو `DeleteFile` (يكفي استدعاء `FileExists` مرة واحدة لإنشاء المجلد الذي تحتاج إليه `GetTotalSize`). تحقّق من العلَمين قبل إنشاء أي ملف، وأعد كتابة الملف كاملًا باستخدام `WriteFile(name, bytes)` بدلًا من تعديل جزء منه عند إزاحة محدّدة. لإلحاق بيانات، أنشئ الملف باستخدام `WriteFile(name, bytes)`، ثم استخدم `WriteFile(name, bytes, GetFileSize(name))` بعد أن يصبح موجودًا. يعمل ذلك في بنية اللعبة لأن أي إزاحة أكبر من 0 تُلحق البيانات بنهاية الملف.

## ذرّية الكتابة

تمرّ كتابة الملف كاملًا عبر ملف مؤقّت، لكن البنية الحالية للعبة تحذف الملف القديم قبل نقل الملف المؤقّت إلى مكانه، وتنقله حتى لو فشلت الكتابة. احتفظ بنسخة ثانية أو خصّص بايتًا في البيانات لتحديد إصدارها إذا كان فقدان ملف الحفظ سيسبّب لك مشكلة. الكتابة الجزئية ليست ذرّية أيضًا.

## الأمان

لا يوفّر التخزين حماية تشفيرية. إن عملية XOR بمفتاح مخزّن في موضع معلوم من الملف تموّه البيانات فحسب، ويمكن لأي شخص يستطيع الوصول إلى نظام الملفات قراءتها. استخدم التخزين لحفظ حالة عادية، وتجنّب وضع بيانات الاعتماد أو رموز الوصول أو أي أسرار أخرى فيه.

تتبع المحتويات مجلد `{worldId}`، لذلك يكون لكل عالم حصّة تخزين خاصة به ونطاق أسماء مستقلّ.

## التعامل مع البيانات الثنائية

الملفات كتل من البايتات بلا نوع محدّد، لذا اختر صيغة الحفظ بالتسلسل التي تناسبك.

| البيانات | الصيغة |
|------|--------|
| حالة صغيرة ومنظّمة | JSON (متاح عبر `System.Text.Json` في .NET). |
| بيانات ثنائية بتنسيق ثابت | `BinaryWriter` / `BinaryReader` أو `MemoryMarshal.AsBytes`. |
| مصفوفات من أنواع أولية | `MemoryMarshal.AsBytes` وحدها، لإعادة الاستخدام بسرعة. |

## المصدر

| النوع | دوره |
|------|------|
| `FileStorageManager` | صيغة XOR على القرص، وفرض حصّة التخزين، وحدّ 1000 ملف، وحدّ 100 محرف لاسم الملف. |
| `FileStorageBindings` | الربط بالمضيف (11 دالة). |
| `CVRFile` | الغلاف الذي يحمل القيمة المعادة إلى الضيف (`byte[] Bytes` و`int Length`). |
| `WasmScripting.FileStorage` | تعريف وسيط للضيف. |

## صفحات ذات صلة

تشرح صفحة [أذونات العالم](world-permissions.md) علم الإذن ومنزلق حصّة التخزين، وتوضّح صفحة [الأذونات](permissions.md) سبب غياب الواجهة البرمجية خارج العوالم. ويجمع [مثال المفكّرة التي تستخدم تخزين الملفات](examples/05-file-storage-notepad.md) هذه الخطوات في تطبيق واحد.
