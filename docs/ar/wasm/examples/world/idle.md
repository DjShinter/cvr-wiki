---
title: لعبة التقدّم التلقائي
description: لعبة تقدّم تلقائي للعوالم تستمرّ فيها زيادة الموارد أثناء غياب اللاعب، وتحفظ حالتها باستخدام FileStorage.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

تتراكم الموارد في هذه اللعبة بمعدّل `perSecond` في الثانية حتى أثناء غياب اللاعب عن العالم. وعند عودته، يُحسب تقدّمه خلال الغياب من طابع زمني محفوظ بتوقيت Unix بالملّي ثانية. ويستخدم النص البرمجي `BufferWriter` و`BufferReader` لحزم الحالة في صيغة ثنائية واستعادتها، ويخزّنها في ملف حفظ صغير عبر `FileStorage`، ولذلك يحتاج إلى إذن العالم `FileStorageApiAllowed` وإلى `FileStorageReadRawFiles` أيضًا في النسخة الحالية من اللعبة. ويقتصر تشغيل النص البرمجي على العوالم، لأن ربط `FileStorage` و`WorldPermissions` متاح فيها وحدها.

## إعداد المشهد [#scene-setup]

يضمّ مكوّن Canvas داخل العالم مكوّنَي عرض النص `resourceLabel` و`statusLabel`، وكلاهما من نوع TMP، إلى جانب ثلاثة أزرار للحفظ والتحميل وإعادة الضبط. وترتبط الأزرار، بالترتيب، بالدوال الموسومة بالسمة `[ExternallyVisible]`، وهي `OnSaveClicked` و`OnLoadClicked` و`OnResetClicked`.

يوضع مكوّن `Idle` على جذر العالم، ويُربط حقلا TMP بمكوّنَي عرض النص. ويُضبط `perSecond` على المعدّل المطلوب لتراكم الموارد، ويُحدَّد مسار ثابت في `saveFileName`، وقيمته الافتراضية `idle-save.bin`.

## صيغة ملف الحفظ [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

حجم كلّ ملف حفظ 17 بايت. ويجري تجميع البيانات الثنائية بالكامل داخل البيئة الضيفة، فيقتصر التعامل مع المضيف على استدعاء واحد لـ `FileStorage.WriteFile(saveFileName, w.Span)` عند الحفظ وآخر لـ `FileStorage.ReadFile` عند التحميل.

## التقدّم أثناء الغياب [#offline-progress]

تُحفَظ القيمتان `(resources, lastTickUnixMs)` معًا لتسجيل رصيد الموارد ووقت تسجيله، فيمكن عند التحميل حساب الموارد المتراكمة منذ ذلك الوقت. وينفّذ النص البرمجي الخطوات الآتية.

1. اقرأ القيمتين المحفوظتين `(resources, lastTickUnixMs)`.
2. احسب مدة الغياب بالثواني باستخدام `offlineSeconds = (now - lastTickUnixMs) / 1000`.
3. أضف إلى الرصيد الموارد التي تراكمت أثناء الغياب باستخدام `resources += offlineSeconds * perSecond`.
4. سجّل الوقت الحالي بوصفه وقت آخر تحديث باستخدام `lastTickUnixMs = now`.

بعد احتساب فترة الغياب، تتولّى حلقة `Update` حساب ما يتراكم من موارد في الوقت الفعلي منذ آخر تحديث، ويقتصر عملها على فترة وجود اللاعب في العالم.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

تُستخدَم `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()` لقراءة الزمن الفعلي حسب ساعة النظام. وتقرأ الوحدة الساعة عبر WASI، فيكون توقيت UTC صحيحًا داخل البيئة المعزولة. أمّا `Time.time` فلا يصلح لهذا الغرض، إذ يُصفَّر عند تحميل المشهد ويتوقّف أثناء غياب اللاعب.

يقتصر الحفظ على أحداث منفردة كالضغط على زر أو شراء ترقية أو الخروج، لأن `FileStorage.WriteFile` استدعاءٌ للمضيف يعيد كتابة الملف كاملًا ويخضع لحصّة تخزين، فلا يُستدعى في كل إطار.

يبدأ ملف الحفظ ببايت واحد يحدّد إصدار صيغته، وبفضله يمكن ترحيل الملفات القديمة تلقائيًا عند تغيير بنية البيانات من دون فقدانها. ويُتجنَّب JSON لأن أدوات التسلسل التي تعتمد على الاستبطان تحتاج إلى تفعيله، بينما يكون معطّلًا افتراضيًا في الوحدة، ولأن معالجة كتلة بيانات ثنائية بحجم 17 بايت أقلّ كلفة بكثير من تحليل النص. ويُخزَّن رصيد الموارد في `double` أو في نوع للأعداد الصحيحة، إذ يفقد `float` دقّته عندما تتجاوز القيمة نحو 16 مليونًا.

يسبق كلّ عملية وصول إلى الملف فحصٌ باستخدام `StorageReady()` للتحقّق من الإذنين `FileStorageApiAllowed` و`FileStorageReadRawFiles`، فتظلّ اللعبة قابلة للعب في عالم جديد أو إذا رفض المستخدم منح الإذن. ويُفحص وجود ملف الحفظ أيضًا عبر `FileExists`، ليبدأ من يلعب للمرّة الأولى بحالة جديدة. ففي النسخة الحالية من اللعبة، تطرح `ReadFile` استثناءً عند غياب الملف، ومن ثم لا تعود بقيمة `CVRFile` فارغة. ويُرسَل طلب الإذن إذا غاب أيّ من الإذنين، لأن إنشاء ملف الحفظ في النسخة الحالية يتطلّب كليهما (ترد التفاصيل في [تخزين الملفات](../../file-storage.md#differences-in-the-current-game-build)).

## أداة التحقّق [#validator]

يُفحَص `Idle.cs` بلصقه في [أداة التحقّق](../../validator.mdx) وتحديد سياق **World**. أمّا في سياق **Avatar** أو **Prop**، فتشير الأداة إلى أن `FileStorage` و`WorldPermissions` يقتصران على العوالم.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| أنواع متعددة من الموارد | ضع عدد الأنواع في بايت واحد، ثم أتبِعه بأزواج `(tag, value)`، زوج لكل نوع. |
| زيادة الموارد بالنقر اليدوي | ادمج المثال مع [لعبة النقر](clicker.md). تضيف `OnClicked` دفعة من الموارد في كل نقرة، وتواصل `Update` زيادتها تلقائيًا. |
| ترقيات تضاعف `perSecond` | خزّن مستويات الترقيات المشتراة في `int[]` وأعِد حساب المعدل عند التحميل. |
| لوحة الصدارة | ابثّ `resources` من حين لآخر باستخدام `Networking.SendMessage` واعرض إلى جانب كل إدخال اسم المرسِل الذي ترجعُه `GetUsername()`. |

## الشيفرة المصدرية الكاملة [#full-source]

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

تشرح صفحة [تخزين الملفات](../../file-storage.md) الواجهة البرمجية للحفظ، وتبيّن صفحة [أذونات العالم](../../world-permissions.md) كيف يُطلَب الإذن من المستخدم. وتوضّح صفحة [القراءة والكتابة باستخدام BufferReader وBufferWriter](../../api/buffer-reader-writer.md) كيفية تجميع البيانات الثنائية.
