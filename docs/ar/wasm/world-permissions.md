---
title: أذونات العالم
description: "طلب قدرات اختيارية لنص العالم من اللاعب (معرّفات المستخدمين الفعلية وتخزين الملفات وملفات اللاعب نفسه)، وما يراه وكيفية التعامل مع إجابته."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

يمكن لنص برمجي في عالم أن يطلب من اللاعب أذونات اختيارية للوصول إلى معرّفات المستخدمين الفعلية للاعبين، وتخزين الملفات بحصّة محدّدة، وقراءة الملفات التي وضعها اللاعب في مجلد تخزين العالم. يطلب النص الأذونات باستدعاء `WorldPermissions.Request`، ويحدّد اللاعب اختياراته في صفحة من القائمة السريعة، ثم يتلقّى النص الإجابة في `OnWorldPermissionsChanged`. يقتصر طلب الأذونات على نصوص العوالم البرمجية، وينبغي أن يظلّ العالم صالحًا للاستخدام عند رفض اللاعب الطلب.

## ما يتيحه كل إذن [#what-each-permission-unlocks]

الأذونات حقول في الصنف `WasmScripting.WorldPermissions`. والقيم الافتراضية هي القيم التي يحملها الكائن الناتج عن `new WorldPermissions()` قبل ضبط أي حقل.

| الحقل | النوع | القيمة الافتراضية | ما يتيحه | في غيابه |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | تعيد `Player.GetUserId()` معرّف المستخدم الفعلي لكل لاعب. | تعيد `GetUserId()` القيمة `00000000-0000-0000-0000-000000000000` لكل لاعب. وتعمل `GetUsername()` في الحالتين. |
| `FileStorageApiAllowed` | `bool` | `false` | الواجهة البرمجية [لتخزين الملفات](file-storage.md). | يطرح كل استدعاء لـ `FileStorage` استثناءً، باستثناء `GetTotalCapacity()`، وتبدأ رسالة الاستثناء بعبارة `File Storage API is currently not permitted.` |
| `FileStorageReadRawFiles` | `bool` | `false` | قراءة الملفات التي نسخها اللاعب إلى مجلد تخزين العالم. وفي النسخة الحالية من اللعبة، يتيح أيضًا للدالة `WriteFile` إنشاء ملف غير موجود بعد. | عند قراءة اسم لا يوجد ملف محفوظ به أو حذفه، يُطرح الاستثناء `ArgumentNullException`، وكذلك عند أول كتابة لملف جديد. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | حصّة التخزين بالبايت لكل ما يكتبه العالم. | حصّة العالم الذي لم يسبق للاعب الإجابة عن طلب أذوناته تساوي 0. |
| `HttpApiAllowed` | `bool` | `false` | لا يتيح شيئًا بعد. لا تتوفّر واجهة HTTP برمجية للنصوص في النسخة الحالية من اللعبة، وإنما يُحفظ الاختيار فقط. | |
| `HttpAllowedDomains` | `string[]` | `null` | لا يتيح شيئًا بعد. تظهر النطاقات للاعب وتُحفظ مع اختياره. يجب أن يبدأ كل إدخال بـ `https://`. | |

لا يقتصر اختيار إذن الوصول إلى معرّف المستخدم على نص العالم نفسه. تعيد `Player.GetUserId()` القيمة وفقًا لاختيار اللاعب في العالم الحالي، لذا يحصل نص برمجي في عنصر قابل للاستدعاء على العميل نفسه على المعرّفات الفعلية أيضًا متى منح اللاعب العالم هذا الإذن.

## طلب الأذونات [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

تُضبط حقول كائن من `WorldPermissions` وفق احتياجات العالم، ثم يُمرّر إلى `Request`. وتحتفظ الحقول التي لم تُضبط بقيمها الافتراضية، لذلك يشمل طلب تخزين الملفات طلب حصّة قدرها 4 MB أيضًا.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

تعود الدالة `Request` فورًا من دون إرجاع إجابة اللاعب. وتصل الإجابة لاحقًا في `OnWorldPermissionsChanged`، وقد لا تصل إطلاقًا إذا تجاهل اللاعب الطلب. تحدّد القواعد الآتية ما إذا كان الطلب سيظهر للاعب.

| القاعدة | أثرها على النص البرمجي |
| --- | --- |
| طلب واحد على الأكثر لكل تحميل للعالم | بمجرّد أن يفتح الطلب الأول نافذة طلب الأذونات، يُستنفد الحدّ المسموح به لهذا التحميل. وأي استدعاء لاحق لـ `Request` في الزيارة نفسها يمرّ بلا أثر، حتى إن اختلفت الأذونات المطلوبة. عند الانضمام إلى العالم مرة أخرى يبدأ تحميل جديد. |
| لا يظهر الطلب عند تطابق الاختيارات | إذا طابقت الأذونات المطلوبة اختيارات اللاعب المحفوظة لهذا العالم تمامًا (كل مؤشّرات الحالة وحصّة التخزين وقائمة النطاقات)، فلن تظهر نافذة الطلب. وأي اختلاف يؤدّي إلى ظهورها، حتى عند طلب أذونات أقل. |
| حفظ الاختيارات لكل عالم | تُحفظ الإجابة لهذا العالم وتُقرأ من جديد في كل زيارة لاحقة، حتى بعد إعادة تشغيل اللعبة. |
| الطلب من `Start` أو بعدها | لا تعيد اللعبة ضبط حدّ الطلب الواحد لكل تحميل ولا تقرأ الاختيارات المحفوظة إلا بعد اكتمال تحميل العالم. وقد تتجاهل طلبًا من `Awake` أو من استدعاء `OnWorldPermissionsChanged` الذي يتلقّاه العالم أثناء تحميله، إذا كان طلب قد ظهر في العالم السابق. |
| طلب حصّة متاحة في المنزلق | لا يتيح منزلق الطلب إلا قيمًا محدّدة، وتُحفظ إجابة اللاعب وفق أقرب قيمة إلى الحصّة المطلوبة. إذا لم تكن الحصّة إحدى القيم المتاحة، فلن يطابق الاختيار المحفوظ الطلب وسيظهر للاعب في كل زيارة. |
| يجب أن تبدأ النطاقات بـ `https://` | إذا كان أحد الإدخالات فارغًا أو استخدم مخطط عنوان آخر، تطرح `Request` استثناءً بالرسالة `only https protocol is allowed in http api` ولا يظهر شيء للاعب. وبما أن الطلب لم يظهر، يمكن تصحيح القائمة وإعادة الطلب في الزيارة نفسها. |

قيم حصّة التخزين المتاحة هي 1 و2 و3 و4 و6 و8 و12 و16 و24 و32 و48 و64 و96 و128 و192 و256 و384 و512 و768 KB، والأعداد نفسها بوحدة MB، ثم 1 و2 و3 و4 و6 و8 و12 و16 GB، حيث يساوي 1 KB مقدار 1024 بايت. ومن القيم المتاحة الحصّة الافتراضية 4 MB وكذلك `64 * 1024`.

تُحفظ الإجابة الجزئية كما هي، فإذا عطّل اللاعب أحد الأذونات، اختلف اختياره عن الطلب في الزيارة التالية وظهر له الطلب مجددًا، مرة واحدة في كل زيارة. وهذا هو السلوك المطلوب عادةً. أما إذا كان ظهور الطلب مرة واحدة فقط هو المطلوب، فيمكن تجاوز طلب الأذونات متى سبق للاعب أن أجاب عنه.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## ما يظهر للاعب [#what-the-player-sees]

عند طلب الأذونات تُفتح القائمة السريعة ويظهر مربع حوار بعنوان "World Requesting Permissions" يتضمّن النص "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?"، وفيه زران، Review وIgnore.

يغلق زر Ignore القائمة. لا يُحفظ شيء ولا يتلقّى النص البرمجي إشعارًا، لذا يُعامل غياب الإجابة على أنه رفض في الزيارة الحالية. يفتح زر Review صفحة "Configure World Permissions"، ويظهر معرّف العالم أسفل عنوانها مع شرح يفيد بأن خيارات التبديل مضبوطة مسبقًا وفق إعدادات العالم الموصى بها.

| عنصر التحكّم | وظيفته |
| --- | --- |
| User Identity | يضبط `AccessUserIdentity`. يشير التلميح إلى أن الإذن يشمل اسم المستخدم، مع أن الوصول المقيّد بالإذن يقتصر على معرّف المستخدم. |
| File Storage | يضبط `FileStorageApiAllowed`. |
| Read User Files | يضبط `FileStorageReadRawFiles`. يظهر معطّلًا ما دام File Storage غير مفعّل. |
| Open Storage Folder | يفتح مجلد `LocalStorage` الخاص بالعالم في مستكشف الملفات (في متصفّح ملفات Wine عند استخدام Proton). |
| File Storage Limit | منزلق للاختيار من قيم حصّة التخزين، ويعرض القيمة بنص مثل "4 MB". يظهر معطّلًا ما دام File Storage غير مفعّل. |
| HTTPS Requests | يضبط `HttpApiAllowed`، وتظهر أسفله قائمة النطاقات الواردة في الطلب. |
| Apply | يحفظ اختيارات الأذونات لهذا العالم ويرسلها إلى النص البرمجي. |

تبدأ جميع خيارات التبديل بالحالات المطلوبة، لكن يمكن للاعب تغيير أي منها وتحريك المنزلق لزيادة الحصّة أو خفضها قبل الضغط على Apply. وقد يمنح جميع الأذونات أو بعضها (مثل تخزين الملفات من دون Read User Files أو بحصّة أصغر من المطلوبة)، أو يرفضها كلها. ويجب أن يتعامل النص البرمجي مع كل حالة.

## وقت تلقّي النص البرمجي للإجابة [#when-your-script-learns-the-answer]

يمكن تعريف الحدث بإحدى الصيغتين في أي `WasmBehaviour` في العالم.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

يُستدعى الحدث مرة أثناء تحميل العالم مع اختيارات اللاعب المحفوظة له (كل الأذونات معطّلة والحصّة 0 إذا لم يسبق له الإجابة)، ثم يُستدعى في كل مرة يضغط فيها اللاعب على Apply لهذا العالم، سواء من نافذة الطلب أو من القائمة لاحقًا. يصل الحدث إلى كل مكوّن سلوك يعرّفه، بما فيها المكوّنات الموجودة على كائنات غير نشطة. تُحدَّث `WorldPermissions.CurrentPermissions` قبل تشغيل الحدث، ويحمل المعامل، عند استخدامه، الكائن نفسه. وحتى ورود الاستدعاء الأول، تحتفظ `CurrentPermissions` بالقيم الافتراضية للصنف الموضّحة في الجدول الأول.

تكون الاختيارات الجديدة سارية بالفعل على `FileStorage` داخل الحدث، لذا يمكن تحميل البيانات المحفوظة فيه مباشرةً. وتختلف `Player.GetUserId()` في هذا الجانب. إذا جاء الاستدعاء نتيجة ضغط اللاعب على Apply، فستظلّ `GetUserId()` تستجيب وفق الاختيار السابق إلى أن ينتهي الحدث. ويمكن قراءة معرّفات المستخدمين في الإطار التالي، مثلًا بضبط مؤشّر حالة يتعامل معه `Update`.

ينبغي التقاط الاستثناءات داخل هذا الحدث. تلتقط معظم الأحداث الاستثناءات التي لا يعالجها النص البرمجي وتسجّلها، أما هذا الحدث فيتوقّف استدعاؤه عند النص الذي طرح الاستثناء، ولا يصل إلى النصوص البرمجية التي لم يحن دورها بعد (مع أن `WorldPermissions.CurrentPermissions` تحمل الاختيارات الجديدة بالفعل). ويظهر في السجل `TrapException` من دون الاستثناء الأصلي أو رسالته. تستمرّ النصوص في العمل وتتلقّى الأحداث اللاحقة، لكن إذا حدث ذلك بعد ضغط اللاعب على Apply، فستظلّ `Player.GetUserId()` تستجيب وفق الاختيار السابق إلى أن يُحمّل العالم مجددًا.

## تعديل الإذن أو إلغاؤه لاحقًا [#changing-or-revoking-a-choice-later]

يمكن للاعب تغيير إجابته في أي وقت من صفحة تفاصيل العالم في القائمة الرئيسية بالضغط على Permissions. تُفتح الصفحة نفسها بالاختيارات المحفوظة، ويصبح زر Apply متاحًا عند تغيير أي اختيار. وإذا كان اللاعب في العالم المعني، يتلقّى النص البرمجي `OnWorldPermissionsChanged` فورًا.

يشمل ذلك إلغاء الأذونات. عند تعطيل File Storage، تعود استدعاءات `FileStorage` إلى طرح الاستثناءات من تلك اللحظة، لذا ينبغي إيقاف الحفظ داخل الحدث قبل أن تفشل عملية الحفظ التالية.

## العناصر القابلة للاستدعاء والأفاتارات [#props-and-avatars]

تتوفّر الواجهة البرمجية في العناصر القابلة للاستدعاء والأفاتارات، لكن لا يمكن الاستفادة منها لطلب الأذونات فيها. ينجح تصريف `Request` وتعود الدالة من دون عرض الطلب أو طرح استثناء. ولا يتلقّى العنصر القابل للاستدعاء الحدث `OnWorldPermissionsChanged` مطلقًا، لذا تحتفظ `CurrentPermissions` لديه بالقيم الافتراضية للصنف. وينطبق ذلك أيضًا على نسخ الأفاتار لدى اللاعبين الآخرين. أما على عميل اللاعب الذي يرتدي الأفاتار، فترسل النسخة الحالية من اللعبة حدث العالم `OnWorldPermissionsChanged` إلى الأفاتار، وتعكس `CurrentPermissions` فيه اختيارات العالم، لكن الأفاتار يظلّ عاجزًا عن طلب الأذونات أو استخدام `FileStorage`. وعند مشاركة الشيفرة بين أنواع المحتوى، يمكن إحاطة الجزء الخاص بالأذونات بتعليمة `#if CVR_SCRIPTING_CONTEXT_WORLD`.

## الاختبار [#testing]

تحفظ اللعبة الإجابة في ملف `WasmPermissions.json` داخل مجلد العالم، بجوار مجلد `LocalStorage` المستخدم لتخزين الملفات.

| النظام | المجلد |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Linux مع Proton | `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` داخل مكتبة Steam التي تضمّ اللعبة |

معرّف العالم هو المعرّف الظاهر أسفل عنوان صفحة الأذونات. ولا تستخدم جلسة Build & Test معرّف العالم المنشور، إذ يمنح CCK نسخة الاختبار معرّفًا خاصًا بها، لذا تحتفظ جلسات الاختبار باختياراتها وملفاتها الخاصة.

1. اختبر العالم باستخدام Build & Test، ثم أجب عن طلب الأذونات.
2. غادر العالم واحذف `WasmPermissions.json` (أو مجلد العالم بأكمله لمسح البيانات المحفوظة أيضًا)، ثم حمّل العالم مجددًا. يُقرأ الملف عند تحميل العالم، لذا فإن حذفه أثناء الوجود في العالم لا يغيّر شيئًا إلى حين التحميل التالي.
3. كرّر الاختبار مع كل إجابة: اضغط Apply بعد تفعيل جميع الأذونات، ثم مع تفعيل File Storage وتعطيل Read User Files، ثم مع تعطيل الجميع، ثم مع حصّة تخزين أقل من المطلوبة، وأخيرًا اختر Ignore.
4. غيّر الإجابة في عالم منشور من صفحة تفاصيله أثناء وجودك فيه، وتحقّق من استجابة النص البرمجي للتغيير.

يمكن تسجيل القيم التي يرسلها الحدث، مثل `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`، لأن اللعبة نفسها لا تدوّن شيئًا عن الطلب في السجل. وتوضّح صفحة [أخطاء المصرّف وتنقيح الأخطاء](errors-and-debugging.md#where-the-log-is) مكان العثور على السجل.

## مثال كامل [#complete-example]

يحفظ نص العالم البرمجي الآتي مستوى صوت الموسيقى بين الزيارات. ويظلّ يعمل عند غياب إذن التخزين، لكن مستوى الصوت يعود إلى قيمته الأولية في الزيارة التالية، ويظهر نص للاعب يوضّح السبب. وعند إتاحة التخزين من دون Read User Files، يمكن تحديث ملف محفوظ موجود مسبقًا، لكن لا يمكن إنشاء ملف جديد في النسخة الحالية من اللعبة، ويُظهر النص ذلك للاعب. ويحتفظ النص بالقيمة التي يختارها اللاعب قبل السماح بالتخزين ويحفظها فور إتاحته. وإذا فشلت الكتابة (بسبب حصّة صغيرة جدًا أو تعطيل التخزين قبل لحظات)، يُسجَّل الفشل ويظلّ المنزلق يعمل.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

يُربط حدث On Value Changed لمكوّن Slider في واجهة المستخدم بالدالة `SetVolume`، ويُعيّن مصدر الموسيقى وعنصر النص في لوحة Inspector. ثم تُجرى خطوات الاختبار السابقة. ينبغي أن يظلّ المنزلق يعمل مع كل إجابة، وألا يعود مستوى الصوت المحفوظ في الزيارة التالية إلا عند منح جميع الأذونات المطلوبة.

## صفحات ذات صلة [#related]

تشرح صفحة [تخزين الملفات](file-storage.md) الواجهة البرمجية التي تتيحها هذه الأذونات وحصّة التخزين والحالات الخاصة بالنسخة الحالية من اللعبة. وتتناول صفحة [الأذونات](permissions.md) الفحوص التي يخضع لها كل نص برمجي بغضّ النظر عما يسمح به اللاعب، فيما لا يتطلّب [الاتصال عبر الشبكة](networking.md) أي إذن.
