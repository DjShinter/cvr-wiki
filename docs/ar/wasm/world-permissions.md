---
title: أذونات العالم
description: الأذونات الإضافية التي يمكن لنص برمجي في عالم CVR طلبها من المستخدم، ومنها الوصول إلى هويته وتخزين الملفات وتحديد حصّة التخزين ونطاقات HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

تتوقّف بعض إمكانات النصوص البرمجية في العوالم على موافقة المستخدم. ويستدعي النص البرمجي `WorldPermissions.Request(...)` لطلب الوصول إلى معرّف المستخدم الفعلي، أو تخزين الملفات بحصّة محدّدة، أو قراءة الملفات الخام، أو السماح بقائمة من نطاقات HTTPS. يراجع المستخدم الطلب في صفحة الأذونات، وتحفظ اللعبة قراراته لكل عالم على حدة في الملف `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` ضمن مجلد بيانات التطبيقات المحلية. وتقتصر هذه الواجهة البرمجية على أداة ربط العوالم، لذا لا تتوفّر للعناصر القابلة للاستدعاء أو الأفاتارات.

## مجموعة الأذونات [#the-permission-set]

في البيئة الضيفة، يتيح `WasmScripting.WorldPermissions` للنص البرمجي التعامل مع مجموعة الأذونات التي يمثّلها النوع `WasmScripting.WorldPermissions`، فيما يمثّلها لدى المضيف النوع `WasmWorldPermissions`.

| الحقل | القيمة الافتراضية لدى الضيف | الأثر |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | من دون هذا الإذن، تعيد `Player.GetUserId()` قيمة `Guid.Empty` في صورة سلسلة نصية. لا تتطلّب `GetUsername()` هذا الإذن. |
| `FileStorageApiAllowed` | `false` | من دون هذا الإذن، يطرح كل استدعاء لـ `FileStorage` استثناءً. |
| `FileStorageReadRawFiles` | `false` | يسمح لعملية القراءة بالرجوع إلى الملفات العادية التي وضعها المستخدم في مجلد `LocalStorage` الخاص بالعالم. يلزم هذا الإذن أيضًا لإنشاء ملف جديد في بنية اللعبة الحالية. راجع [تخزين الملفات](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | حصّة التخزين بالبايت. |
| `HttpApiAllowed` | `false` | تُحفَظ القيمة وتُبثّ. لا تتضمّن هذه البنية أي ربط لـ HTTP لدى المضيف. |
| `HttpAllowedDomains` | لا شيء | يجب أن يبدأ كل إدخال بـ `https://`، وإلا طرح الطلب استثناءً بالرسالة "only https protocol is allowed in http api". |

تخصّ القيم الافتراضية في الجدول البيئة الضيفة. وعندما لا يجد المضيف ملف أذونات محفوظًا للعالم، يبدأ بمثيل جديد من `WasmWorldPermissions` تظلّ فيه جميع مؤشّرات الحالة معطّلة وحصّة التخزين 0 إلى أن يطبّق المستخدم الأذونات المطلوبة.

## مراحل طلب الأذونات [#request-flow]

1. عند تحميل عالم من إنشاء المستخدمين ووقوع الحدث `CVRGameEventSystem.World.OnWorldLoad`، يحمّل `WorldPermissionsManager` الأذونات من ملف `WasmPermissions.json` أو يبدأ بالمجموعة الافتراضية الفارغة. ثم يطلق الحدث `OnPermissionsChanged` ويعيد ضبط مؤشّر الحالة الذي يمنع عرض الطلب أكثر من مرة في الجلسة. وتتلقّى الحالة الحالية كل آلة افتراضية في العالم تعرّف `OnWorldPermissionsChanged`.
2. يطلب النص البرمجي الأذونات باستدعاء `WorldPermissions.Request(permissions)`، فينتقل الاستدعاء إلى دالة المضيف `WorldPermissions_fn_Request_1(structPtr)` في الوحدة `CVR`. وهذه الدالة مربوطة في أداة ربط العوالم وحدها، وهي تقرأ بنية `WorldPermissionsMarshalStruct` من ذاكرة الضيف وتحوّلها إلى تمثيلها لدى المضيف.
3. تفتح `RequestNewPermissions` صفحة الأذونات إذا اختلفت المجموعة المطلوبة عن المجموعة الحالية بحسب نتيجة المقارنة عبر `IsContentsSame`، بشرط ألّا تكون اللعبة قد عرضت طلبًا في الجلسة بعد. وبذلك يمكن للعالم أن يتسبّب في عرض طلب واحد على الأكثر في كل مرة يُحمّل فيها.
4. تعرض صفحة المراجعة `WasmPermissionsPage` خيارًا لتفعيل كل مؤشّر حالة أو تعطيله، ومنزلقًا لاختيار حصّة التخزين، والنطاقات المطلوبة في نص للقراءة فقط، وزرًا لفتح مجلد التخزين، وزر Apply.
5. عند الضغط على زر Apply، تكتب الدالة `AcceptPermissions` ملف `WasmPermissions.json`. وإذا كان العالم الذي حُفظت أذوناته هو العالم الحالي، تطلق الدالة الحدث `OnPermissionsChanged` وتستبدل مجموعة الأذونات في `CurrentPermissions`.
6. لبثّ التغيير، تستدعي الآلة الافتراضية الدالة المصدَّرة من البيئة الضيفة `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`، فتوزّع البيئة الضيفة الإشعار على كل مكوّن تشغيل يعرّف `OnWorldPermissionsChanged`. ويقتصر الاشتراك في هذا الإشعار على الآلات الافتراضية للعوالم.

## منزلق حصّة التخزين [#storage-slider]

يتيح منزلق حصّة التخزين في `WasmPermissionsPage` الاختيار من بين 46 قيمة محدّدة سلفًا، تبدأ من 1 KB وتصل إلى 16 GB (`17179869184` بايت).

## الملفات على القرص [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

يُستخدم معرّف العالم المنشور مكان `{worldId}`، وتفصّل صفحة [تخزين الملفات](file-storage.md) طريقة تنظيم الملفات على القرص.

## العلاقة بفحوص صلاحية الوصول [#relation-to-access-checks]

تُطبّق أذونات العالم إلى جانب القيود الناشئة عن الفصل بين أداتَي الربط وفحوص المالك والنطاق الموضّحة في صفحة [الأذونات والتحكّم في الوصول](permissions.md). ولأن أداة ربط العناصر القابلة للاستدعاء لا تتضمّن أيًّا من دوال `FileStorage`، فلا تتيح أذونات العالم تخزين الملفات لعنصر قابل للاستدعاء أو لأفاتار.

## قراءة الحالة الحالية [#reading-the-current-state]

تتيح واجهة البيئة الضيفة قراءة مجموعة الأذونات الحالية عبر `WorldPermissions.CurrentPermissions`. والطريقة المعتادة هي أن يطلب النص البرمجي الأذونات مرة واحدة ويعالج تغيّرها في `OnWorldPermissionsChanged`، الذي يُستدعى كذلك مرة عند التحميل لإتاحة الحالة المحفوظة.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## المصدر [#source]

| النوع | الدور |
|------|------|
| `WasmWorldPermissions` | مجموعة الأذونات لدى المضيف. |
| `WorldPermissionsManager` | تحميل الأذونات وحفظها وعرض طلب واحد على الأكثر في الجلسة. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | بنية تُنقل بين الضيف والمضيف وتتحقّق من البادئة `https://`. |
| `WasmPermissionsPage` | واجهة الأذونات والقيم التي يتيحها المنزلق. |
| `WasmScripting.WorldPermissions` | الواجهة البرمجية في البيئة الضيفة. |

## صفحات ذات صلة [#related]

تتناول صفحة [الأذونات والتحكّم في الوصول](permissions.md) فحوص صلاحية الوصول التي تُجرى في جميع الحالات، فيما تشرح صفحة [تخزين الملفات](file-storage.md) الواجهة البرمجية التي يتيحها منح هذه الأذونات. ويمكن استخدام [الاتصال عبر الشبكة](networking.md) داخل الجلسة من دون طلب أيٍّ من أذونات العالم.
