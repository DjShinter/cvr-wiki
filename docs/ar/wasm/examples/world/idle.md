---
title: لعبة التقدّم التلقائي
description: لعبة تقدّم تلقائي للعوالم تستمرّ فيها زيادة الموارد أثناء غياب اللاعب، وتحفظ حالتها باستخدام FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

تتراكم الموارد في هذه اللعبة بمقدار `perSecond` كل ثانية حتى في غياب اللاعب عن العالم. وعند عودته، يُحسب التقدّم أثناء الغياب بالاستناد إلى طابع زمني محفوظ بتوقيت Unix بالملّي ثانية. تُحزم الحالة في ملف حفظ ثنائي صغير باستخدام `BufferWriter` و`BufferReader`، وتُخزّن عبر `FileStorage`، لذا يحتاج النص البرمجي إلى إذن العالم `FileStorageApiAllowed` وإلى `FileStorageReadRawFiles` أيضًا في النسخة الحالية من اللعبة. يقتصر عمل المثال على العوالم، لأن `FileStorage` و`WorldPermissions` مخصّصان لها وحدها، ولا أثر لاستدعاءاتهما في عنصر قابل للاستدعاء.

## إعداد المشهد [#scene-setup]

1. أنشئ مكوّن Canvas بإحداثيات العالم، وأضف مكوّنَي عرض نص من نوع `TextMeshProUGUI`، أحدهما للموارد والآخر لرسائل الحالة.
2. أضف ثلاثة أزرار باسم Save وLoad وReset، واربط حدث On Click () لكل منها بالدالة المقابلة `OnSaveClicked` أو `OnLoadClicked` أو `OnResetClicked`.
3. أضف مكوّن `Idle` إلى كائن GameObject في العالم، واسحب مكوّنَي عرض النص إلى الحقلين `Resource Label` و`Status Label`، واضبط `Per Second` على المعدّل المطلوب، وأبقِ قيمة `Save File Name` ثابتة (القيمة الافتراضية `idle-save.bin`)، لأن تغييرها لاحقًا يبدأ ملف حفظ جديدًا.

## صيغة ملف الحفظ [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

حجم ملف الحفظ 17 بايت. يتولّى النص البرمجي حزم البيانات، فتقتصر عمليات الملف على استدعاء واحد لـ `FileStorage.WriteFile(saveFileName, w.Span)` عند الحفظ واستدعاء واحد لـ `FileStorage.ReadFile` عند التحميل.

## التقدّم أثناء الغياب [#offline-progress]

تقوم الفكرة على حفظ القيمتين `(resources, lastTickUnixMs)` معًا، بحيث يُسجّل وقت احتساب رصيد الموارد إلى جانب الرصيد نفسه. عند التحميل ينفّذ النص البرمجي الخطوات الآتية.

1. اقرأ القيمتين المحفوظتين `(resources, lastTickUnixMs)`.
2. احسب مدة الغياب بالثواني باستخدام `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. أضف الموارد المتراكمة باستخدام `resources += offlineSeconds * perSecond`.
4. اضبط وقت آخر تحديث باستخدام `lastTickUnixMs = now`.

بعد ذلك يكفي أن تعالج حلقة `Update` التقدّم أثناء وجود اللاعب في العالم، فتحتسب الموارد في الوقت الفعلي منذ آخر تحديث.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

تُستخدم `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` لقراءة ساعة النظام، فهي تعطي الوقت الفعلي بتوقيت UTC داخل النصوص البرمجية. لا تصلح `Time.time` لهذا الغرض، إذ تقيس الزمن منذ بدء اللعبة ولا تحتسب مدة غياب اللاعب.

يُجرى الحفظ عند أحداث محدّدة، مثل الضغط على زر أو شراء ترقية، ويُتجنّب إجراؤه في كل إطار. تعيد `FileStorage.WriteFile` كتابة الملف كاملًا، ويُحتسب حجمه ضمن حصّة التخزين. لا تتلقّى النصوص البرمجية حدث `OnApplicationQuit` أبدًا، لذا يُفضّل توفير زر للحفظ أو الحفظ تلقائيًا كل بضع دقائق.

يبدأ ملف الحفظ ببايت يحدّد إصدار صيغته، ما يتيح ترحيل الملفات القديمة تلقائيًا عند تغيير بنية البيانات ويحافظ عليها. يُستغنى عن JSON لأن أدوات التسلسل التي تعتمد على الاستبطان تتطلّب تفعيله عبر خيار Enable Reflection في مكوّن `CCK Wasm Project Descriptor`، ولأن معالجة كتلة بيانات ثنائية بحجم 17 بايت أقلّ كلفة بكثير من تحليل النص. تُخزّن الموارد في `double` أو نوع للأعداد الصحيحة، لأن `float` يفقد دقّته عندما تتجاوز القيمة نحو 16 مليونًا.

يسبق كلّ وصول إلى الملفات فحص باستخدام `StorageReady()`، التي تتحقّق من إذنَي `FileStorageApiAllowed` و`FileStorageReadRawFiles`، حتى تظلّ اللعبة قابلة للعب في عالم جديد أو عند رفض المستخدم للإذن. ويُراعى أيضًا احتمال غياب الملف، فاللاعب الجديد ليس لديه ملف حفظ. يُفحص وجود الملف باستخدام `FileExists` للبدء بحالة جديدة، لأن `ReadFile` في النسخة الحالية من اللعبة تطرح استثناءً عند غياب الملف ولا تعيد قيمة `CVRFile` فارغة. يُرسل طلب الأذونات عند غياب أيّ منهما، لأن إنشاء ملف الحفظ في النسخة الحالية يتطلّب كليهما (انظر [تخزين الملفات](../../file-storage.md#differences-in-the-current-game-build)).

## اختبار المثال [#test-it]

1. استخدم Build & Test في أداة البناء في CCK. وافق على طلب الأذونات مع تفعيل File Storage وRead User Files، وراقب زيادة رصيد الموارد.
2. اضغط على Save، وغادر العالم، وانتظر دقيقة ثم عد إليه. ستجد أن رصيد الموارد يشمل مدة الغياب.
3. اضغط على Reset لحذف ملف الحفظ. ولإظهار طلب الأذونات مجدّدًا، احذف ملف العالم `WasmPermissions.json` كما هو موضّح في [05: مفكّرة تستخدم تخزين الملفات](../05-file-storage-notepad.md#where-the-note-is-saved).

## أداة التحقّق [#validator]

يمكن فحص `Idle.cs` بلصق محتواه في [أداة التحقّق](../../validator.mdx) مع اختيار سياق **World**. وفي سياق **Avatar** أو **Prop** تشير الأداة إلى أن `FileStorage` و`WorldPermissions` مخصّصان للعوالم وحدها.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| أنواع متعددة من الموارد | يُحزم عدد الأنواع في بايت واحد، تليه أزواج `(tag, value)`، زوج لكل نوع. |
| زيادة الموارد بالنقر اليدوي | يمكن دمج المثال مع [لعبة النقر](clicker.md)، فتضيف `OnClicked` كمية من الموارد دفعة واحدة، وتواصل `Update` زيادتها تلقائيًا. |
| ترقيات تضاعف `perSecond` | تُخزّن مستويات الترقيات المشتراة في `int[]` ويُعاد حساب المعدّل عند التحميل. |
| لوحة ترتيب | تُبثّ قيمة `resources` من حين إلى آخر باستخدام `Networking.SendMessage`، ويُعرض إلى جانب كل إدخال اسم المرسِل الذي تعيده `GetUsername()`. |

## الشيفرة المصدرية الكاملة [#full-source]

يتوفّر الملف أيضًا للتنزيل من [/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs).

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## صفحات ذات صلة [#related]

تشرح صفحة [تخزين الملفات](../../file-storage.md) الواجهة البرمجية للحفظ، وتوضّح صفحة [أذونات العالم](../../world-permissions.md) آلية طلب الأذونات، وتشرح صفحة [القراءة والكتابة باستخدام BufferReader وBufferWriter](../../api/buffer-reader-writer.md) حزم البيانات الثنائية.
