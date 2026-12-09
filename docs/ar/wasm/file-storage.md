---
title: تخزين الملفات
description: حفظ ملفات عوالم CVR بين الجلسات، وصيغة تخزينها على القرص، وحصّة التخزين التي يوافق عليها المستخدم، ومشكلات النسخة الحالية من اللعبة.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

حفظ البيانات بين الجلسات ميزة مخصّصة للنصوص البرمجية في العوالم، ولا تتوفّر للعناصر القابلة للاستدعاء أو الأفاتارات. تحفظ اللعبة ملفات كل عالم في `ChilloutVR/WorldData/{worldId}/LocalStorage/` ضمن مجلد بيانات التطبيقات المحلية، وتموّه محتوى كل ملف بعملية XOR باستخدام مفتاح عشوائي طوله 128 بايت. يشير النص البرمجي إلى الملف باسمه، وتستخدم اللعبة قيمة تجزئة الاسم لحفظه على القرص، فيعمل التخزين عمليًا كمخزن مفاتيح وقيم. وتحدّد أذونات العالم حصّة التخزين، وهي 4 MB ما لم يتضمّن طلب الإذن حصّة أكبر.

## المتطلبات [#prerequisites]

يقتصر استخدام هذه الواجهة على النصوص البرمجية في العوالم، إذ لا تتوفّر دوال `FileStorage` إلا في أداة ربط العوالم. وفي العناصر القابلة للاستدعاء والأفاتارات، لا تتوفّر سوى تنفيذات صورية تعيد قيمًا افتراضية دون إجراء أي عملية.

يتطلّب استخدام الواجهة أن يمنح المستخدم العالم إذن `FileStorageApiAllowed`. وإلى أن يمنحه، يطرح كل استدعاء الاستثناء `WasmAccessDeniedException` مصحوبًا بالرسالة "File Storage API is currently not permitted." وترد تفاصيل الإذن في صفحة [أذونات العالم](world-permissions.md). كذلك يجب أن تبقى جميع البيانات المكتوبة ضمن حصّة `FileStorageStorageLimit` التي وافق عليها المستخدم.

يتطلّب إنشاء ملف في النسخة الحالية من اللعبة إذن `FileStorageReadRawFiles` أيضًا، فمن دونه لا يعثر البحث باسم الملف الجديد على نتيجة، ويطرح أول استدعاء لدالة `WriteFile` بذلك الاسم الاستثناء `ArgumentNullException`. يوضّح قسم [الاختلافات في النسخة الحالية من اللعبة](#differences-in-the-current-game-build) تفاصيل هذا السلوك.

## طلب الإذن [#permission-request]

في التنفيذ الصوري الحالي في CCK، يمرّر الصنف المغلّف `WasmScripting.FileStorage` كل استدعاء مباشرةً إلى `FileStorageManager`. ولأن الصنف لا يوفّر الدالتين المساعدتين `CanUseFileStorage` و`RequestUseFileStorage`، يستدعي النص البرمجي `WorldPermissions.Request` مباشرةً، ويضمّن في الطلب إذن قراءة الملفات الخام ليتمكّن من إنشاء ملفات جديدة في النسخة الحالية من اللعبة.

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

يتابع النص البرمجي عمله بعد موافقة المستخدم بمعالجة الحدث `OnWorldPermissionsChanged`. وقد يمنح المستخدم إذن التخزين ويرفض قراءة الملفات الخام، لذا يتحقّق معالج الحدث من منح الإذنين.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## الواجهة البرمجية المتاحة [#api-surface]

يعرّف الصنف `FileStorageBindings`، واسمه في CCK هو `WasmScripting.FileStorageBindings`، إحدى عشرة دالة مضيف ضمن وحدة الاستيراد `CVR`، وتقتصر إتاحة هذه الدوال على أداة ربط العوالم. وتتحقّق كل دالة من صلاحية الوصول باستخدام `(Any, Any, Any)` ثم تستدعي `FileStorageManager.CheckAPIAccess`.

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

تعبر أسماء الملفات بين البيئة الضيفة والمضيف بترميز UTF-8، وتقرأها الدالة `WasmBindingUtils.ReadString`.

## صيغة التخزين على القرص [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

يستخدم `FileStorageManager` البنية الآتية عند كتابة كل ملف بامتداد `.wasmdata`.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

تكتب اللعبة البيانات أولًا في الملف المؤقّت `{hash}.part.wasmdata`، ثم تحذف الملف القديم `{hash}.wasmdata` وتنقل الملف المؤقّت إلى مكانه. وتستبدل الملف حتى إذا طرحت عملية الكتابة استثناءً قبل اكتمالها، لذا قد يخلّف فشل الكتابة ملفًا ناقصًا.

تحتسب اللعبة ملف الفهرس `index.wasmdata` ضمن حصّة التخزين والحدّ الأقصى البالغ 1000 ملف، شأنه شأن أي ملف آخر بامتداد `.wasmdata`. وفي النسخة الحالية من اللعبة، لا ينجح البحث في الفهرس أبدًا، فالعثور على سجلّ مطابق ينهي البحث من دون العثور على الملف نفسه، فتنتقل اللعبة إلى فحص المجلد. فإذا عثرت اللعبة على الملف أثناء الفحص، كتبت في الفهرس سجلًا آخر حجمه (32 + طول الاسم) × 2 + 2 بايت، بدءًا من الموضع الذي توقّفت عنده القراءة. يقع هذا الموضع عند نهاية الفهرس إذا كان الفهرس صغيرًا، فيزداد حجمه، لكن السجلّ الجديد قد يُكتب فوق بايتات موجودة إذا تجاوز حجم الفهرس سعة مخزن القراءة أو توقّف البحث عند سجلّ مطابق قبل النهاية. وسواء نما الفهرس أم استُبدلت أجزاء منه، يتعذّر الاعتماد عليه للعثور على الملفات، ويُحتسب حجمه كاملًا ضمن حصّة التخزين.

## الوصول إلى الملفات بأسمائها [#addressing]

يتعامل النص البرمجي مع الملفات بأسماء مثل `"player_stats.bin"` أو `"session/last-run.json"`، بينما يقابل كل اسم على القرص قيمة تجزئة واحدة. لذلك لا يؤدّي وجود شرطة مائلة في الاسم إلى إنشاء مجلد فرعي، وتندرج الملفات جميعها في نطاق أسماء واحد بلا تفرّعات، ويمكن التعبير عن أي تجميع للملفات في الأسماء نفسها.

## حصّة التخزين [#quota]

حصّة التخزين الافتراضية في الطلب هي 4 MB (`FileStorageStorageLimit = 4194304` في `WorldPermissions` وفي التنفيذ الصوري في CCK)، وتبقى حصّة العالم 0 ما لم يُطبّق طلب إذن لذلك العالم. ويمكن للمستخدم تعديلها عند ظهور طلب الإذن لأول مرة أو لاحقًا من واجهة CVR، التي تتيح 46 قيمة تتراوح بين 1 KB و16 GB.

إذا كانت الكتابة سترفع قيمة `sum(file sizes) + bufferSize` فوق `_maxSizeLimit`، فإن الدالة `FileStorageManager.CheckCanWrite` ترفض العملية بعد فحص محتويات المجلد، فيُطرح استثناء. ويُطرح استثناء أيضًا عند محاولة إنشاء ملف جديد بامتداد `.wasmdata` إذا كان المجلد يضمّ بالفعل 1000 ملف بهذا الامتداد (`MaxFileLimit = 1000`). وتعيد `GetTotalCapacity()` حصّة التخزين الحالية، بينما تعيد `GetTotalSize()` المساحة المستخدمة منها، بما فيها الترويسات والفهرس.

## الملفات الخام [#raw-files]

يتيح الإذن الإضافي `FileStorageReadRawFiles` للعالم قراءة الملفات الخام التي يضعها المستخدم في المجلد دون احتسابها ضمن الحصّة، وهي ملفات لم يكتبها النص البرمجي. وهذا الإذن مخصّص لحزم المحتوى الكبيرة التي يضعها المستخدم في المجلد عمدًا كي تُقرأ فقط، فيما تظلّ عمليات الكتابة خاضعة لحصّة التخزين.

في النسخة الحالية من اللعبة، تُدرج الدالة `GetFiles` جميع ملفات `LocalStorage/` التي لا تنتهي أسماؤها بالامتداد `.wasmdata` سواء مُنح الإذن أم لا، لكن قراءة أيّ منها باسمه تتطلّب الإذن. وتصنّف اللعبة هذه الملفات على أنها ملفات المستخدم وفق المؤشّر `IsUserFile`، فلا تطبّق عليها XOR ولا تحتسبها ضمن حصّة التخزين. وإذا استُدعيت `DeleteFile` أو `RenameFile` على أحدها، حذفت اللعبة ملف المستخدم أو نقلته.

## الاختلافات في النسخة الحالية من اللعبة [#differences-in-the-current-game-build]

لا تزال اللعبة على فرع public-scripting بتاريخ 2026-12-08 (معرّف النسخة 27217775، الإصدار المستقر 2026.4.0 الذي يدعم البرمجة النصية) تستخدم إصدارًا من `FileStorageManager` أقدم من الإصدار المضمّن في CCK 4.0.3-Preview.2-WASM. ولأن وضع الاختبار في المحرّر يشغّل إصدار CCK، فقد ينجح الحفظ في Play Mode ويفشل في اللعبة، لذا تُكتب النصوص البرمجية وفق السلوك الموضّح في عمود اللعبة.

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

إلى أن تتضمّن اللعبة الشيفرة الأحدث، يطلب النص البرمجي إذن `FileStorageReadRawFiles` مع `FileStorageApiAllowed`، ويقتصر في تسمية الملفات على محارف ASCII. ويسبق استدعاء `FileExists` أي استدعاء لدوال `ReadFile` أو `GetFileSize` أو `DeleteFile`، ويكفي استدعاء `FileExists` مرة واحدة لإنشاء المجلد الذي تحتاج إليه `GetTotalSize`. وقبل إنشاء أي ملف، يتحقّق النص من منح الإذنين. وعند تعديل ملف، يعيد النص كتابته كاملًا باستخدام `WriteFile(name, bytes)` عوضًا عن تعديل جزء منه عند إزاحة محدّدة. ولإلحاق البيانات، يُنشأ الملف أولًا باستخدام `WriteFile(name, bytes)`، ولا يُستدعى `WriteFile(name, bytes, GetFileSize(name))` إلا بعد وجوده، إذ تؤدّي أي إزاحة أكبر من 0 إلى إلحاق البيانات بنهاية الملف في النسخة الحالية من اللعبة.

## ذرّية الكتابة [#atomicity]

تستخدم اللعبة ملفًا مؤقّتًا عند كتابة الملف كاملًا، لكنها في النسخة الحالية تحذف الملف القديم قبل نقل المؤقّت إلى مكانه، وتنقله حتى إذا فشلت الكتابة. وإذا كان فقدان ملف الحفظ سيشكّل مشكلة، فيمكن الاحتفاظ بنسخة ثانية أو تخصيص بايت في البيانات لتحديد إصدارها. ولا تتمتّع الكتابة الجزئية بضمان الذرّية أيضًا.

## الأمان [#security]

يقتصر أثر عملية XOR على تمويه البيانات، إذ يبقى المفتاح في موضع معلوم من الملف، فيستطيع كل من لديه وصول إلى نظام الملفات قراءة البيانات. لذا لا يوفّر هذا التخزين حماية تشفيرية، ويُستخدم لحفظ الحالة العادية دون بيانات الاعتماد أو رموز الوصول أو أي أسرار أخرى.

ترتبط محتويات التخزين بمجلد `{worldId}`، وبذلك تكون لكل عالم حصّته الخاصة ونطاق أسماء مستقلّ.

## صيغ البيانات الثنائية [#working-with-binary-data]

تتألّف الملفات من بايتات بلا نوع محدّد، لذا يحدّد النص البرمجي صيغة تسلسل البيانات.

| البيانات | الصيغة |
|------|--------|
| حالة صغيرة ومنظّمة | JSON (متاح عبر `System.Text.Json` في .NET). |
| بيانات ثنائية بتنسيق ثابت | `BinaryWriter` / `BinaryReader` أو `MemoryMarshal.AsBytes`. |
| مصفوفات من أنواع أولية | `MemoryMarshal.AsBytes` وحدها، لإعادة الاستخدام بسرعة. |

## المصدر [#source]

| النوع | دوره |
|------|------|
| `FileStorageManager` | صيغة XOR على القرص، وفرض حصّة التخزين، وحدّ 1000 ملف، وحدّ 100 محرف لاسم الملف. |
| `FileStorageBindings` | الربط بالمضيف (11 دالة). |
| `CVRFile` | الغلاف الذي يحمل القيمة المعادة إلى الضيف (`byte[] Bytes` و`int Length`). |
| `WasmScripting.FileStorage` | تعريف وسيط للضيف. |

## صفحات ذات صلة [#related]

تشرح صفحة [أذونات العالم](world-permissions.md) مؤشّر الإذن ومنزلق ضبط حصّة التخزين، وتبيّن صفحة [الأذونات](permissions.md) سبب اقتصار الواجهة البرمجية على العوالم. ويجمع [مثال المفكّرة المزودة بتخزين الملفات](examples/05-file-storage-notepad.md) هذه الآليات في تطبيق واحد.
