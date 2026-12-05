---
title: أذونات العالم
description: الإمكانات الإضافية التي يمكن لنص برمجي في عالم CVR طلبها من المستخدم، ومنها الوصول إلى هويته، وتخزين الملفات، وتحديد حصّة التخزين ونطاقات HTTP.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

لا يستطيع النص البرمجي في العالم استخدام بعض الإمكانات إلا بعد موافقة المستخدم. استخدم `WorldPermissions.Request(...)` لطلب معرّف المستخدم الفعلي، أو تخزين الملفات وحصّته، أو قراءة الملفات الخام، أو قائمة نطاقات HTTPS. يراجع المستخدم الطلب في صفحة الأذونات. تُحفَظ قراراته لكل عالم في `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` داخل مجلد بيانات التطبيقات المحلية. لا تتوفّر هذه الواجهة البرمجية إلا في رابط العوالم، لذلك لا يمكنك استخدامها في العناصر القابلة للاستدعاء أو الشخصيات الافتراضية.

## مجموعة الأذونات

تمثّل `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`) مجموعة الأذونات في البيئة الضيفة، وتمثّلها `WasmWorldPermissions` لدى المضيف.

| الحقل | القيمة الافتراضية لدى الضيف | الأثر |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | من دون هذا الإذن، تعيد `Player.GetUserId()` قيمة `Guid.Empty` في صورة سلسلة نصية. لا تتطلّب `GetUsername()` هذا الإذن. |
| `FileStorageApiAllowed` | `false` | من دون هذا الإذن، يطرح كل استدعاء لـ `FileStorage` استثناءً. |
| `FileStorageReadRawFiles` | `false` | يسمح لعملية القراءة بالرجوع إلى الملفات العادية التي وضعها المستخدم في مجلد `LocalStorage` الخاص بالعالم. يلزم هذا الإذن أيضًا لإنشاء ملف جديد في بنية اللعبة الحالية. راجع [تخزين الملفات](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | حصّة التخزين بالبايت. |
| `HttpApiAllowed` | `false` | تُحفَظ القيمة وتُبثّ. لا تتضمّن هذه البنية أي ربط لـ HTTP لدى المضيف. |
| `HttpAllowedDomains` | لا شيء | يجب أن يبدأ كل إدخال بـ `https://`، وإلا طرح الطلب استثناءً بالرسالة "only https protocol is allowed in http api". |

إذا لم يكن للعالم ملف أذونات محفوظ، يبدأ المضيف بمثيل جديد من `WasmWorldPermissions` تكون فيه كل الأعلام معطّلة وحصّة التخزين 0 حتى يوافق المستخدم على طلب. أمّا القيم الواردة في الجدول فهي القيم الافتراضية في البيئة الضيفة.

## مراحل طلب الأذونات

1. عند تحميل عالم من إنشاء المستخدمين وإطلاق `CVRGameEventSystem.World.OnWorldLoad`، يقرأ `WorldPermissionsManager` ملف `WasmPermissions.json` أو يستخدم مجموعة الأذونات الافتراضية الفارغة. ثم يطلق `OnPermissionsChanged` ويعيد ضبط العلم الذي يمنع تكرار الطلب في الجلسة. تتلقّى الحالة الحالية كل آلة افتراضية في العالم تعرّف `OnWorldPermissionsChanged`.
2. لطلب الأذونات، يستدعي النص البرمجي `WorldPermissions.Request(permissions)`. يقابلها لدى المضيف `WorldPermissions_fn_Request_1(structPtr)` في الوحدة `CVR`، وهي دالة مربوطة في رابط العوالم فقط. تقرأ الدالة بنية `WorldPermissionsMarshalStruct` من ذاكرة الضيف وتحوّلها.
3. عند المقارنة، لا تفتح `RequestNewPermissions` صفحة الأذونات إلا إذا اختلفت الأذونات المطلوبة عن المجموعة الحالية وفق `IsContentsSame`، ولم يُعرَض طلب في هذه الجلسة بعد. لذلك لا يمكن للعالم عرض أكثر من طلب واحد في كل مرة يُحمّل فيها.
4. عند المراجعة، تعرض `WasmPermissionsPage` خيار تبديل لكل علم، ومنزلقًا لحصّة التخزين، والنطاقات المطلوبة في نص للقراءة فقط، وزرًا لفتح مجلد التخزين، وزر Apply.
5. عند الضغط على Apply، تكتب `AcceptPermissions` ملف `WasmPermissions.json`. وإذا كان الملف يخصّ العالم الحالي، تطلق `OnPermissionsChanged` وتستبدل `CurrentPermissions`.
6. عند البثّ، تستدعي الآلة الافتراضية دالة التصدير `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` في البيئة الضيفة، التي تمرّر الإشعار بدورها إلى كل مكوّن تشغيل يعرّف `OnWorldPermissionsChanged`. لا تشترك في الإشعار إلا الآلات الافتراضية للعوالم.

## منزلق حصّة التخزين

يتيح المنزلق في `WasmPermissionsPage` الاختيار من 46 قيمة محدّدة مسبقًا تتراوح من 1 KB إلى 16 GB (`17179869184` بايت).

## الملفات على القرص

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

يشير `{worldId}` إلى معرّف العالم المنشور. تشرح صفحة [تخزين الملفات](file-storage.md) تنظيم الملفات في مجلد التخزين.

## العلاقة بفحوص صلاحية الوصول

تُطبّق أذونات العالم فوق الفصل بين الرابطين وفحوص المالك والنطاق الموضّحة في صفحة [الأذونات والتحكّم في الوصول](permissions.md). ولا يمكنك منح عنصر قابل للاستدعاء أو شخصية افتراضية إذن تخزين الملفات، لأن رابط العناصر القابلة للاستدعاء يخلو من دوال `FileStorage`.

## قراءة الحالة الحالية

تستطيع قراءة مجموعة الأذونات الحالية في البيئة الضيفة عبر `WorldPermissions.CurrentPermissions`. عادةً ما تطلب الأذونات مرة واحدة وتتعامل مع تغيّرها في `OnWorldPermissionsChanged`، التي تُستدعى أيضًا مرة عند التحميل بالحالة المحفوظة.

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

## المصدر

| النوع | الدور |
|------|------|
| `WasmWorldPermissions` | مجموعة الأذونات لدى المضيف. |
| `WorldPermissionsManager` | تحميل الأذونات وحفظها وعرض طلب واحد على الأكثر في الجلسة. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | بنية تُنقل بين الضيف والمضيف وتتحقّق من البادئة `https://`. |
| `WasmPermissionsPage` | واجهة الأذونات والقيم التي يتيحها المنزلق. |
| `WasmScripting.WorldPermissions` | الواجهة البرمجية في البيئة الضيفة. |

## صفحات ذات صلة

تشرح صفحة [الأذونات والتحكّم في الوصول](permissions.md) الفحوص التي تُطبّق دائمًا، وتشرح صفحة [تخزين الملفات](file-storage.md) الواجهة البرمجية التي تتيحها هذه الأذونات. لا يتطلّب [الاتصال عبر الشبكة](networking.md) داخل الجلسة أي إذن من أذونات العالم.
