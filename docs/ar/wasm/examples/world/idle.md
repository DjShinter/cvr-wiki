---
title: لعبة التقدّم التلقائي
description: لعبة للعوالم تستمر فيها زيادة الموارد أثناء غياب اللاعب، وتُحفظ حالتها عبر FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

تتراكم الموارد في هذه اللعبة بمعدل `perSecond` كل ثانية، حتى حين يغيب اللاعب عن العالم. عند عودته، يُحسب تقدّمه أثناء الغياب من طابع زمني محفوظ بتوقيت Unix بالمللي ثانية. تُحزم الحالة في ملف حفظ ثنائي صغير باستخدام `BufferWriter` و`BufferReader` وتُخزّن باستخدام `FileStorage`. لذلك يحتاج النص البرمجي إلى إذن العالم `FileStorageApiAllowed`، وإلى `FileStorageReadRawFiles` أيضًا في بنية اللعبة الحالية. لا يعمل هذا النص البرمجي إلا في عالم، إذ إن `FileStorage` و`WorldPermissions` متاحان للعوالم فقط.

## إعداد المشهد

تحتاج إلى Canvas للعالم فيه `resourceLabel` و`statusLabel`، وكلاهما من نوع TMP. أضف ثلاثة أزرار للحفظ والتحميل وإعادة الضبط، واربطها بالدوال `[ExternallyVisible]`، وهي `OnSaveClicked` و`OnLoadClicked` و`OnResetClicked` على الترتيب.

أضف مكوّن `Idle` على جذر العالم واربط حقلَي TMP. اضبط `perSecond` على المعدل الذي تريده، واضبط `saveFileName` على مسار ثابت (المسار الافتراضي هو `idle-save.bin`).

## صيغة الحفظ

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

يشغل كل ملف حفظ 17 بايت. تتم حزم البيانات داخل البيئة الضيفة، لذا يقتصر التعامل مع المضيف على استدعاء واحد لـ `FileStorage.WriteFile(saveFileName, w.Span)` عند الحفظ واستدعاء واحد لـ `FileStorage.ReadFile` عند التحميل.

## التقدّم أثناء الغياب

احفظ `(resources, lastTickUnixMs)` معًا حتى تعرف متى بلغت الموارد قيمتها المحفوظة. عند التحميل، ينفّذ النص البرمجي الخطوات التالية.

1. اقرأ القيم المحفوظة `(resources, lastTickUnixMs)`.
2. احسب `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. أضف الموارد المتراكمة باستخدام `resources += offlineSeconds * perSecond`.
4. اضبط `lastTickUnixMs = now`.

بعد ذلك، تعالج حلقة `Update` التقدّم أثناء وجود اللاعب في العالم فقط، فتحسب الموارد المتراكمة في الوقت الفعلي منذ آخر تحديث.

## نصائح وأخطاء شائعة

لقراءة الوقت الفعلي حسب ساعة النظام، استخدم `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`. تقرأ الوحدة الساعة عبر WASI، لذا يكون توقيت UTC صحيحًا داخل البيئة المعزولة. لا يصلح `Time.time` لهذا الغرض، فهو يُصفّر عند تحميل المشاهد ويتوقّف أثناء غياب اللاعب.

احفظ عند أحداث منفردة كالضغط على زر أو شراء ترقية أو الخروج. فالاستدعاء `FileStorage.WriteFile` يعيد كتابة الملف كاملًا لدى المضيف ويخضع لحصّة تخزين، فلا تستدعه في كل إطار.

ضع بايتًا للإصدار في بداية ملف الحفظ. يتيح لك هذا البايت ترحيل ملفات الحفظ القديمة من دون تدخل اللاعب عند تغيير بنية البيانات. تجنّب JSON، فأدوات الحفظ بالتسلسل المعتمدة على الاستبطان تحتاج إلى تفعيله، والوحدة تعطّله افتراضيًا. كما أن معالجة البيانات الثنائية بحجم 17 بايت أقل تكلفة بكثير من تحليل النص. احفظ الموارد في `double` أو في نوع للأعداد الصحيحة، لأن `float` يفقد دقته بعد نحو 16 مليونًا.

تحقّق من `StorageReady()` قبل كل عملية وصول إلى الملف. تفحص هذه الدالة الإذنين `FileStorageApiAllowed` و`FileStorageReadRawFiles`، لتظلّ اللعبة قابلة للعب في عالم جديد أو إذا رفض المستخدم الإذن. عالج حالة غياب الملف أيضًا. لا يملك اللاعب ملف حفظ عند اللعب أول مرة، فتحقّق باستخدام `FileExists` وابدأ بحالة جديدة. في بنية اللعبة الحالية، تطرح `ReadFile` استثناءً إن غاب الملف ولا ترجع `CVRFile` فارغًا. يُرسل طلب الإذن إذا غاب أيّ من العلمين، إذ لا يمكن إنشاء ملف الحفظ في بنية اللعبة الحالية من دونهما (راجع [تخزين الملفات](../../file-storage.md#differences-in-the-current-game-build)).

## أداة التحقّق

الصق `Idle.cs` في [أداة التحقّق](../../validator.mdx) واختر سياق **World**. إذا اخترت **Avatar** أو **Prop**، فستشير الأداة إلى أن `FileStorage` و`WorldPermissions` مخصّصان للعوالم فقط.

## توسيع المثال

| الإضافة | طريقة التنفيذ |
| --- | --- |
| أنواع متعددة من الموارد | ضع عدد الأنواع في بايت واحد، ثم أتبِعه بأزواج `(tag, value)`، زوج لكل نوع. |
| زيادة الموارد بالنقر اليدوي | ادمج المثال مع [لعبة النقر](clicker.md). تضيف `OnClicked` دفعة من الموارد في كل نقرة، وتواصل `Update` زيادتها تلقائيًا. |
| ترقيات تضاعف `perSecond` | خزّن مستويات الترقيات المشتراة في `int[]` وأعِد حساب المعدل عند التحميل. |
| لوحة الصدارة | ابثّ `resources` من حين لآخر باستخدام `Networking.SendMessage` واعرض إلى جانب كل إدخال اسم المرسِل الذي ترجعُه `GetUsername()`. |

## الشيفرة المصدرية الكاملة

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

## صفحات ذات صلة

تشرح صفحة [تخزين الملفات](../../file-storage.md) واجهة الحفظ، وتوضّح صفحة [أذونات العالم](../../world-permissions.md) خطوات طلب الإذن، وتشرح صفحة [القراءة والكتابة باستخدام BufferReader وBufferWriter](../../api/buffer-reader-writer.md) كيفية حزم البيانات الثنائية.
