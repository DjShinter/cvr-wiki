---
title: تخزين الملفات
description: "حفظ بيانات نصوص عوالم ChilloutVR بين الزيارات: واجهة تخزين الملفات وحصّة التخزين وما يحدث عند امتلائها وقواعد أسماء الملفات وموقع ملفات الاختبار."
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "3670f716b4bc"
---

تتيح واجهة `FileStorage` للنص البرمجي في العالم حفظ ملفات على حاسوب اللاعب وقراءتها مجددًا عند زيارته في وقت لاحق، لحفظ تقدّم اللعب أو الإعدادات أو أعلى النتائج. تقتصر هذه الميزة على النصوص البرمجية للعوالم، وتتطلّب موافقة اللاعب والتقيّد بحصّة التخزين التي اختارها. تبقى الملفات على جهاز كل لاعب، فلكل لاعب نسخته الخاصة ولا تُشارك الملفات أو تُزامن. ويمكن إرسال البيانات اللازمة للاعبين الآخرين عبر [الاتصال بالشبكة](networking.md).

## متطلبات الاستخدام [#before-you-can-use-it]

يجب أن يكون النص البرمجي تابعًا لعالم. في العناصر القابلة للاستدعاء والأفاتارات، تُصرّف جميع استدعاءات `FileStorage` ولكنها تمرّ بلا أثر. تعيد `FileExists` القيمة `false`، وتعيد `ReadFile` ملفًا فارغًا، وتعيد `GetFiles` مصفوفة فارغة، وتعيد استدعاءات الحجم القيمة 0، وتُهمل عمليات الكتابة، وكل ذلك دون طرح استثناء.

يجب أيضًا أن يكون اللاعب قد سمح بتخزين الملفات. وحتى يمنح الإذن، يطرح كل استدعاء باستثناء `GetTotalCapacity()` استثناءً برسالة تبدأ بالنص `File Storage API is currently not permitted.` يُطلب الإذن عبر `WorldPermissions.Request` ويبدأ استخدام التخزين عندما يفيد الحدث `OnWorldPermissionsChanged` بمنح إذن `FileStorageApiAllowed`، وتشرح صفحة [أذونات العالم](world-permissions.md) نافذة طلب الإذن والموافقة الجزئية وطريقة الاختبار.

في النسخة الحالية من اللعبة، يلزم طلب إذن `FileStorageReadRawFiles` أيضًا. فمن دونه يتعذّر إنشاء ملف جديد، ويطرح أول استدعاء لدالة `WriteFile` باسم جديد الاستثناء `ArgumentNullException`. وتكفي الموافقة على `FileStorageApiAllowed` لقراءة الملفات الموجودة والكتابة فوقها. ترد التفاصيل في قسم [الاختلافات في النسخة الحالية من اللعبة](#differences-in-the-current-game-build).

## الواجهة البرمجية [#api]

جميع الأعضاء متاحة على مستوى النوع `WasmScripting.FileStorage`. أسماء الملفات سلاسل نصية ومحتوياتها بايتات، ويحدّد النص البرمجي صيغة البيانات.

| العضو | وظيفته في النسخة الحالية من اللعبة |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | يقرأ الملف كاملًا. يطرح استثناءً إذا لم يوجد ملف بهذا الاسم، لذا يلزم استدعاء `FileExists` أولًا. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | يقرأ `length` بايت بدءًا من `offset`. يعيد ملفًا فارغًا إذا تجاوز النطاق نهاية الملف، وكذلك إذا كانت `length` تساوي 0 وكانت `offset` أكبر من 0. |
| `void WriteFile(string fileName, Span<byte> bytes)` | يستبدل محتوى الملف بـ `bytes`، أو ينشئه. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | مخصّص للكتابة عند إزاحة معيّنة. إذا كانت `offset` تساوي 0، يكتب فوق بداية الملف ويُبقي بقية محتواه. وإذا كانت `offset` أكبر من 0، يُلحق `bytes` بنهاية الملف. يطرح استثناءً إذا لم يوجد ملف بهذا الاسم بعد. |
| `void DeleteFile(string fileName)` | مخصّص لحذف الملف. إذا كان الملف محفوظًا بواسطة النص البرمجي، تطرح النسخة الحالية من اللعبة الاستثناء `IOException` ("The process cannot access the file ... because it is being used by another process"، لأن اللعبة لا تزال تحتفظ بالملف مفتوحًا بعد البحث عنه بالاسم) ويبقى الملف. وعند منح إذن Read User Files، تحذف الدالة الملف الذي وضعه اللاعب في المجلد. |
| `void RenameFile(string oldFileName, string newFileName)` | لا أثر له إذا لم يوجد ملف بالاسم القديم. يطرح الاستثناء `IOException` بالرسالة "Target file already exists." إذا كان الاسم الجديد مستخدمًا. وفي حالة الملفات المحفوظة، يكتب نسخة بالاسم الجديد (وهذا يتطلّب إذن Read User Files في هذه النسخة)، ثم يطرح الاستثناء `IOException` أثناء حذف الملف القديم، فيبقى الملفان. |
| `bool FileExists(string fileName)` | يعيد `false` بدلًا من طرح استثناء عند عدم وجود ملف بالاسم، لذا يُستدعى قبل `ReadFile` أو `GetFileSize` أو `DeleteFile`. أمّا الأسماء التي ترفضها [قواعد أسماء الملفات](#file-names) (التي تنتهي بـ `.wasmdata` أو لا يبقى منها شيء بعد إزالة المحارف)، فلا تزال تسبّب طرح استثناء. |
| `string[] GetFiles()` | أسماء جميع الملفات المحفوظة، بالإضافة إلى كل ملف وضعه اللاعب في المجلد. |
| `int GetFileSize(string fileName)` | حجم الملف على القرص، أي حجم البيانات وترويسة من 129 بايت والاسم. |
| `long GetTotalSize()` | عدد البايتات التي يشغلها العالم وفق طريقة احتساب الحصّة نفسها. يطرح الاستثناء `DirectoryNotFoundException` حتى ينشئ استدعاء آخر مجلد العالم، ويكفي أي استدعاء لدالة `FileExists` لإنشائه. |
| `long GetTotalCapacity()` | حصّة التخزين بالبايت. يعمل دون الإذن ويعيد 0 إذا لم يسبق للاعب الإجابة عن طلب الإذن لهذا العالم. |

للنوع `CVRFile` عضوان هما `Bytes` و`int Length`. في اللعبة، يمثّل `Bytes` نطاقًا من نوع `Span<byte>` يشير إلى ذاكرة تابعة لكائن `CVRFile` وتُحرّر عند جمع ذلك الكائن بواسطة جامع البيانات المهملة، لذا يلزم نسخ البيانات عبر `file.Bytes.ToArray()` عند الحاجة إليها بعد القراءة الفورية. وتعرّف نسخة CCK التي يصرّف Unity النصوص البرمجية وفقها العضو `Bytes` بالنوع `byte[]`، لذا تتيح إضافة `using System.Linq;` تصريف السطر السابق في الحالتين.

أنواع الاستثناءات المذكورة في هذه الصفحة هي التي تظهر في سجل اللعبة. يلتقطها النص البرمجي بالنوع `Exception`، وتعيد `e.GetBaseException().Message` رسالة اللعبة (تشرح صفحة [أخطاء المصرّف وتنقيح الأخطاء](errors-and-debugging.md#exceptions-in-your-script) السبب)، لذا تُحاط شيفرة التخزين بـ `try`/`catch`.

## حصّة التخزين [#the-quota]

تحدّد الحصّة قيمة `FileStorageStorageLimit` التي حفظها اللاعب للعالم، وهي القيمة التي اختارها على شريط التمرير في نافذة الطلب، وتبلغ 4 MB إذا أبقى على القيمة الافتراضية للطلب، وتساوي 0 إذا لم يُجب قط. تعيد `GetTotalCapacity()` الحصّة وتعيد `GetTotalSize()` المقدار المستخدم منها.

يُحتسب كل ملف محفوظ بحجمه على القرص، أي حجم البيانات زائد 129 بايت وطول الاسم. ويحتوي المجلد أيضًا على ملف `index.wasmdata`، تكتب فيه اللعبة تلقائيًا كلما عثر استدعاء على ملف موجود. لا تستخدمه اللعبة للعثور على الملفات، لكنه يُحتسب ضمن الحصّة أيضًا. ولا تُحتسب الملفات التي وضعها اللاعب بنفسه في المجلد.

| الحدّ | ما يحدث |
| --- | --- |
| حصّة التخزين | إذا كانت الكتابة ستؤدّي إلى تجاوز الحصّة، يُطرح استثناء قبل كتابة أي شيء، ويبقى الملف القديم كما كان. تظهر الرسالة "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more". عند الكتابة فوق ملف، يُحتسب الفرق في الحجم فقط. ويشمل التحقّق البايتات المكتوبة دون ترويسة الملف الجديد، لذا قد يتجاوز حجم المجلد الحصّة بمقدار حجم ترويسة. |
| 1000 ملف | إذا كان المجلد يحتوي بالفعل على 1000 ملف محفوظ، تطرح محاولة إنشاء ملف جديد استثناءً بالرسالة "The max file limit was reached. Creating more files are not allowed. Delete other files to create more". ويُحتسب ملف فهرس اللعبة ضمن الألف ملف. لا تستطيع `DeleteFile` حذف ملف محفوظ في النسخة الحالية من اللعبة، لذا يُفضّل إعادة استخدام الأسماء القائمة. |
| تخفيض الحصّة | إذا خفّض اللاعب الحصّة إلى أقلّ من المساحة المستخدمة بالفعل، تبقى الملفات ويمكن قراءتها، لكن الكتابة لا تنجح إلا إذا كان المجموع بعدها ضمن الحصّة. وفي النسخة الحالية من اللعبة لا تستطيع `DeleteFile` حذف ملف محفوظ، لذا لا يمكن للنص البرمجي خفض المساحة المستخدمة إلا بالكتابة فوق ملف ببيانات أصغر، ويجب أن تكفي تلك الكتابة وحدها للعودة إلى حدود الحصّة (إذ يُحتسب الفرق في الحجم فقط). |

لزيادة المساحة المتاحة، يمكن طلب الإذن مجددًا بقيمة أكبر لـ `FileStorageStorageLimit` (إحدى القيم المتاحة في شريط التمرير)، أو إرشاد اللاعب إلى صفحة Permissions الخاصة بالعالم في القائمة الرئيسية، حيث يمكنه زيادتها بنفسه.

## أسماء الملفات [#file-names]

يشير النص البرمجي إلى الملفات بأسمائها، وتحوّل اللعبة كل اسم إلى ملف على القرص يحمل اسم قيمة تجزئته. لذلك تكون مساحة التخزين مجموعة واحدة من الأسماء دون مجلدات فرعية، ويمكن التعبير عن تجميع الملفات في الاسم نفسه، مثل `slot1-progress.bin`.

| القاعدة | الأثر |
| --- | --- |
| تُزال المحارف التي لا يسمح بها Windows في أسماء الملفات (`\ / : * ? " < > \|` ومحارف التحكّم)، وتُحذف المسافات في بداية الاسم ونهايته | يشير الاسمان `saves/slot1.bin` و`savesslot1.bin` إلى الملف نفسه. وإذا لم يبق شيء من الاسم، يُطرح الاستثناء `ArgumentException` بالرسالة "Given file name is not valid". |
| تُرفض الأسماء التي تنتهي بـ `.wasmdata` | تطرح الاستثناء `UnauthorizedAccessException` بالرسالة "Accessing raw contents of internal files is not allowed." |
| الاقتصار على محارف ASCII | يُحفظ الاسم الذي يحتوي على محارف أخرى، لكن يتعذّر العثور عليه مجددًا في النسخة الحالية من اللعبة. تعيد `FileExists` القيمة `false`، ويظلّ الملف محسوبًا ضمن الحصّة، وتعيد `GetFiles` اسمًا مشوّهًا له. |
| اقتصار الأسماء على 100 محرف أو أقلّ | تُقتطع الأسماء الأطول إلى 101 محرف، وبمجرد وجود ملف اسمه مكوّن من 101 محرف، تطرح `GetFiles` استثناءً. |
| الأسماء حسّاسة لحالة الأحرف | `Save.bin` و`save.bin` ملفان مختلفان. |

## قراءة ملفات اللاعب الخاصة [#reading-the-players-own-files]

عند منح إذن `FileStorageReadRawFiles` (Read User Files في نافذة الطلب)، تعثر `ReadFile` أيضًا على الملفات التي نسخها اللاعب إلى مجلد `LocalStorage` الخاص بالعالم باستخدام أسماء تلك الملفات، وتعيدها كما هي على القرص. ولا تُحتسب ضمن الحصّة. وبهذه الطريقة يمكن للعالم تحميل محتوى يوفّره اللاعب، مثل ملفات ROM الخاصة بمحاكٍ. وللملف المحفوظ الأولوية إذا طابق اسمه اسم ملف اللاعب.

تُدرج `GetFiles` ملفات اللاعب سواء سمح بقراءة ملفاته أم لا، إذ لا يلزم إذن Read User Files إلا لقراءتها. وتفيد نافذة طلب الإذن بأن العوالم لا تستطيع تعديل هذه الملفات، لكن في النسخة الحالية من اللعبة، تحذف `DeleteFile` ملف اللاعب إذا استُدعيت باسمه مع منح إذن Read User Files، لذا ينبغي ترك تلك الملفات كما هي. تحفظ `RenameFile` نسخة من ملف اللاعب بالاسم الجديد ثم تطرح استثناءً وتترك ملف اللاعب في مكانه. وينشئ استدعاء `WriteFile` بالاسم نفسه ملفًا محفوظًا يحجب ملف اللاعب من ذلك الحين.

## الاختلافات في النسخة الحالية من اللعبة [#differences-in-the-current-game-build]

شيفرة التخزين في نسخة اللعبة 27823568 على فرع public-scripting أقدم من النسخة المضمّنة في CCK 4.0.3-Preview.2-WASM، ويشغّل وضع الاختبار في محرّر Unity نسخة CCK. وقد ينجح النص البرمجي في الحفظ داخل المحرّر ثم يفشل في اللعبة، لذا تُكتب النصوص وفق السلوك الموضّح في عمود اللعبة.

| الاستدعاء | النسخة الحالية من اللعبة | CCK 4.0.3-Preview.2-WASM في المحرّر |
| --- | --- | --- |
| `WriteFile(name, bytes)` أو `RenameFile` باسم لا يقابله ملف | يطرح الاستثناء `ArgumentNullException` ما لم يُمنح إذن `FileStorageReadRawFiles` | ينشئ الملف |
| `WriteFile(name, bytes, offset)` باسم لا يقابله ملف | يطرح استثناءً سواء مُنح إذن قراءة الملفات الخام أم لا (`ArgumentNullException` أو `FileNotFoundException`) | ينشئ الملف |
| `ReadFile(name)` أو `GetFileSize(name)` باسم لا يقابله ملف | يطرح استثناءً (`ArgumentNullException` دون إذن قراءة الملفات الخام، و`FileNotFoundException` عند منحه) | يعيد ملفًا فارغًا أو `0` |
| `DeleteFile(name)` باسم لا يقابله ملف | يطرح الاستثناء `ArgumentNullException` ما لم يُمنح إذن قراءة الملفات الخام | لا أثر له |
| `DeleteFile` على ملف محفوظ | يطرح الاستثناء `IOException` ويبقى الملف | يحذفه |
| `RenameFile` على ملف محفوظ | يكتب الملف بالاسم الجديد، ثم يطرح الاستثناء `IOException` ويبقى الملفان | يغيّر اسمه |
| `WriteFile(name, bytes, offset)` عندما تكون `offset` أكبر من 0 | يُبقي المحتوى القديم كاملًا ويُلحق به `bytes` مهما كانت الإزاحة | ينسخ أول `offset` بايت (ويملأ ما بعد نهاية الملف بأصفار)، ثم يكتب `bytes` ويُبقي بقية المحتوى القديم |
| `ReadFile(name, offset, 0)` عندما تكون `offset` أكبر من 0 | يعيد ملفًا فارغًا | يقرأ من `offset` إلى نهاية الملف |
| `GetFileSize(name)` | الحجم على القرص، بما فيه ترويسة من 129 بايت وطول الاسم | طول البيانات وحدها |
| `GetFiles()` | يدرج أيضًا كل ملف وضعه اللاعب في المجلد، سواء مُنح إذن قراءة الملفات الخام أم لا | يدرج ملفات اللاعب فقط عند منح إذن قراءة الملفات الخام |
| `GetTotalSize()` قبل أن ينشئ أي استدعاء آخر المجلد | يطرح الاستثناء `DirectoryNotFoundException` | يعيد `0` |
| `DeleteFile` على ملف للاعب | يحذفه | يطرح الاستثناء `UnauthorizedAccessException` |
| `RenameFile` على ملف للاعب | يحفظ نسخة بالاسم الجديد، ثم يطرح الاستثناء `IOException` ويبقى ملف اللاعب | يطرح الاستثناء `UnauthorizedAccessException` |
| قيمة سالبة لـ `offset` أو `length` | لا يجري التحقّق منها | يطرح الاستثناء `ArgumentOutOfRangeException` |
| أسماء تحتوي على محارف من خارج ASCII | تُحفظ لكن يتعذّر العثور عليها مجددًا | تعمل |
| `index.wasmdata` | لا يُستخدم للعثور على الملفات، لكن الاستدعاءات التي تعثر على ملف موجود تكتب فيه، ويُحتسب ضمن الحصّة | لا يُستخدم |

إلى أن تتضمّن اللعبة الشيفرة الأحدث، يُطلب إذن `FileStorageReadRawFiles` مع `FileStorageApiAllowed`، وتُستخدم أسماء ملفات قصيرة من محارف ASCII فقط، ويُستدعى `FileExists` قبل `ReadFile` أو `GetFileSize` أو `DeleteFile` (ويكفي استدعاء واحد لدالة `FileExists` أيضًا لإنشاء المجلد الذي تحتاج إليه `GetTotalSize`). وقبل إنشاء ملف، يجري التحقّق من مؤشّرَي الحالة. وتُعاد كتابة الملف كاملًا عبر `WriteFile(name, bytes)` بدلًا من تعديل جزء منه عند إزاحة معيّنة. ولإلحاق البيانات، يُنشأ الملف باستخدام `WriteFile(name, bytes)` ثم يُستخدم `WriteFile(name, bytes, GetFileSize(name))` بعد وجوده فقط، إذ تؤدّي كل إزاحة أكبر من 0 إلى إلحاق البيانات بنهاية الملف في نسخة اللعبة الحالية.

## الحفظ الآمن [#saving-safely]

عند كتابة ملف كامل، تُكتب البيانات في ملف مؤقّت يحلّ محلّ الملف القديم. وفي النسخة الحالية من اللعبة، يُحذف الملف القديم أولًا ويُستبدل حتى إذا فشلت الكتابة قبل اكتمالها (عند امتلاء القرص مثلًا)، ولذلك قد تخلّف الكتابة الفاشلة ملفًا ناقصًا. أمّا فشل التحقّق من الحصّة فلا يؤثر على الملفات، إذ يُطرح الاستثناء قبل المساس بأي شيء. وإذا كان فقدان بيانات الحفظ سيشكّل مشكلة، يمكن الاحتفاظ بنسختين والكتابة فيهما بالتناوب كما في المثال أدناه، وإدراج رقم إصدار في البيانات للتعرّف على الملفات التالفة أو القديمة.

تموّه اللعبة كل ملف بمفتاح عشوائي محفوظ في الملف نفسه. وتصف نافذة طلب الإذن ذلك بالتشفير، لكنه لا يتجاوز إخفاء البيانات عند إلقاء نظرة عابرة عليها، إذ يمكن لأي لاعب قراءة ملفات حفظه أو تعديلها. لذا ينبغي تجنّب تخزين الأسرار والتحقّق من كل قيمة تُحمّل، إذ يمكن للاعب تغييرها.

## مثال [#example]

يحتفظ هذا النص البرمجي للعالم بخانتَي حفظ، ويكتب فيهما بالتناوب ويحمّل أحدث نسخة يمكن قراءتها دون مشكلات. ويمكن استدعاء `Save` من زر أو من شيفرة أخرى بعد حدوث تغيير.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

توفّر [BufferWriter وBufferReader](api/buffer-reader-writer.md) طريقة مناسبة لحزم البيانات في بايتات كما في هذا المثال. ويحفظ مثال [مفكّرة تخزين الملفات](examples/05-file-storage-notepad.md) نصوصًا، وتتضمّن صفحة [أذونات العالم](world-permissions.md#complete-example) مثالًا لحفظ الإعدادات يظلّ يعمل عندما يرفض اللاعب إذن التخزين.

## موقع الملفات [#where-the-files-are]

لكل عالم مجلد خاص به، ولذلك تكون لكل عالم حصّته وأسماء ملفاته المستقلّة.

| النظام | المجلد |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Linux مع Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` داخل مكتبة Steam التي تضمّ اللعبة |

يفتح زر Open Storage Folder في صفحة أذونات العالم هذا المجلد. تحمل الملفات المحفوظة أسماء بصيغة `<hash>.wasmdata`، فلا يمكن تمييزها بأسمائها، بينما يحتفظ الملف الذي يضعه اللاعب في المجلد باسمه الأصلي. وتستخدم جلسة Build & Test معرّف عالم مستقلًا عن معرّف العالم المنشور. وللبدء ببيانات خالية أثناء الاختبار، يكفي مغادرة العالم وحذف مجلد `LocalStorage` ثم تحميل العالم مجددًا. ويمكن أيضًا حذف ملف `WasmPermissions.json` المجاور للمجلد لتظهر نافذة طلب الإذن من جديد.

## صفحات ذات صلة [#related]

تشرح صفحة [أذونات العالم](world-permissions.md) طلب إذن التخزين وحصّته، وتجمع صفحة [الحدود](limits.md) كل الحدود في موضع واحد، وتبيّن صفحة [الأذونات](permissions.md) ما يمكن للنص البرمجي الوصول إليه خارج التخزين.
