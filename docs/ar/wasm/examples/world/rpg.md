---
title: لعبة تقمّص أدوار (للاعب واحد)
description: لعبة تقمّص أدوار للاعب واحد داخل العالم، تتتبّع نقاط الصحة والخبرة والمستوى والذهب، وفيها منحنى للارتقاء في المستوى وحفظ للتقدّم باستخدام FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

يقدّم هذا المثال أساسًا بسيطًا لبناء لعبة تقمّص أدوار، بثلاثة أزرار («هجوم» و«علاج» و«راحة») وأربع خانات تعرض نقاط الصحة (HP) والمستوى ونقاط الخبرة (XP) والذهب. يرتقي اللاعب تلقائيًا في المستوى عندما تتجاوز نقاط خبرته العتبة المطلوبة، ويُحفظ تقدّمه باستخدام `FileStorage`. ولكل عالم مساحة تخزين خاصة به، لكن محتوى ملف الحفظ يخصّ العميل المحلي، فيحتفظ كل لاعب بملف حفظ مستقل. ويمكن البناء على الحالة التي يتتبّعها المثال لإضافة مواجهات مع الأعداء أو مخزون الأغراض أو المهام. ويعمل المثال داخل عالم، ويرجع ذلك أساسًا إلى اعتماده على `FileStorage`.

## إعداد المشهد [#scene-setup]

يضمّ مكوّن Canvas في العالم أربعة مكوّنات عرض نص من نوع TMP للإحصاءات (`hpLabel` و`levelLabel` و`xpLabel` و`goldLabel`)، إلى جانب `statusLabel` لبيان نتيجة الإجراء.

ترتبط أزرار اللعب الثلاثة («هجوم» و«علاج» و«راحة») بالدوال `OnAttackClicked` و`OnHealClicked` و`OnRestClicked` على الترتيب، ويرتبط زرّ «إعادة الضبط» بالدالة `OnResetClicked`. وتُعرَّف الدوال الأربع باستخدام `public` وتحمل كلّ منها السمة `[ExternallyVisible]`.

يُضاف مكوّن `RpgGame` إلى جذر العالم، وتُربط به جميع مكوّنات عرض النص، ويُضبط فيه الحقل `saveFileName` الذي يحمل القيمة الافتراضية `rpg-save.bin`.

## صيغة ملف الحفظ [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

يبلغ حجم ملف الحفظ 25 بايت. يكتب النص البرمجي البيانات باستخدام `BufferWriter`، ثم يمرّر `w.Span` إلى `FileStorage.WriteFile` ويقرأ البيانات عند التحميل باستخدام `new BufferReader(file.Bytes)`. وبذلك يكفي استدعاء واحد للمضيف عبر `FileStorage` عند كل عملية حفظ أو تحميل.

## منحنى الارتقاء في المستوى [#level-up-curve]

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

في كل ارتقاء، يزداد الحدّ الأقصى لنقاط صحة اللاعب بمقدار 10، فيستعيد صحته كاملة حتى الحدّ الجديد، وتزداد كلفة بلوغ المستوى التالي بمقدار 50 نقطة خبرة. ويمكن تعديل هذه القيم بما يلائم اللعبة. وإذا حصل اللاعب في استدعاء واحد على نقاط خبرة تكفي لتجاوز أكثر من عتبة، تضمن حلقة `while` تطبيق آثار كل مستوى يبلغه.

## نصائح وأخطاء شائعة [#tips-and-common-mistakes]

يحفظ المثال الحالة مع كل نقرة لأن تكلفة العملية ضئيلة (كتابة 25 بايت مرة واحدة لكل نقرة). والقاعدة العامة أن يقتصر الحفظ على التغيّرات المهمة في الحالة، وأن تجري القراءة والكتابة خارج `Update`، فالحفظ في كل إطار يتجاوز حصّة التخزين سريعًا من غير فائدة. ولا حاجة إلى استدعاء `FileStorage.GetTotalSize()` مع كل عملية حفظ لفحص الحصّة، إذ تفشل أي كتابة من شأنها تجاوزها، وتبلّغ كتلة `catch` عن فشل العملية.

تفحص الدالة `StorageReady()` إذنَي `FileStorageApiAllowed` و`FileStorageReadRawFiles`، وإذا غاب أيّ منهما، يُرسل طلب الأذونات لأن إنشاء ملف الحفظ في النسخة الحالية من اللعبة يتطلّب الإذنين معًا. وترد التفاصيل في صفحة [تخزين الملفات](../../file-storage.md#differences-in-the-current-game-build).

تبدأ اللعبة من جديد إذا كان ملف الحفظ تالفًا أو مفقودًا أو من إصدار مختلف، فيفقد المستخدم تقدّمه وتظلّ اللعبة قابلة للعب.

تُمثَّل الحالة بأنواع أولية، إذ يمكن حزم قيم `int` و`byte` في حيّز صغير باستخدام `BufferWriter`، ولا داعي إلى أصناف مخصّصة قابلة للتسلسل إلا إذا سهّلت إعداد اللعبة فعلًا. وتمثيل نقاط الصحة بعدد صحيح عوضًا عن `float` يتفادى أخطاء الدقّة ويوفّر بايتات. ويظلّ حجم ملف الحفظ محدودًا إذا اقتصر على لقطة من الحالة، في حين أن إلحاق كل إجراء بالملف مثلًا يجعله يكبر بلا حد. ويمكن الرجوع إلى الأحداث أو إلى سجلات منفصلة لمعرفة ما جرى. ولأن الوحدة تعطّل الاستبطان افتراضيًا، يُستخدم عادةً `BufferWriter` و`BufferReader`، ويتعذّر استخدام أدوات التسلسل التي تعتمد على الاستبطان، مثل `Newtonsoft.Json`.

يُذكر نطاق الأسماء كاملًا في استدعاء `UnityEngine.Random.Range(...)` لتوليد قيم عشوائية، إذ يتيح التوجيه `using System;` أيضًا استخدام النوع `System.Random`.

## أداة التحقّق [#validator]

للتحقّق من النص البرمجي، يُلصق محتوى `RpgGame.cs` في [أداة التحقّق](../../validator.mdx) ويُختار سياق **World**. فإذا كان السياق **Avatar** أو **Prop**، أشارت الأداة إلى أن `FileStorage` و`WorldPermissions` مخصّصان للعوالم وحدها.

## توسيع المثال [#extending-it]

| الإضافة | طريقة تنفيذها |
| --- | --- |
| مخزون الأغراض | استخدم مصفوفة `int[] itemIds` أو `byte[] itemCounts`. اكتب طولها ثم بايتات محتواها عند الحفظ بالتسلسل. |
| الأعداء | استخدم حلقة معالجة يديرها صاحب سلطة التحكّم على غرار `TurnBasedGame`، بحيث يتولّى العالم دور «المالك» ويتولّى منطق الشخصية غير اللاعبة دور «العدو». |
| المهام | استخدم مصفوفة `byte[] questFlags` وغيّر حالة بتات معيّنة عند التقاط غرض أو زيارة موقع. |
| اللعب الجماعي | يوضّح مثال [لعبة تقمّص أدوار عبر الشبكة](networked-rpg.md) كيف توسّع المثال ليلعب عدة لاعبين في عالم مشترك. |

## الشيفرة المصدرية الكاملة [#full-source]

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## صفحات ذات صلة [#related]

تشرح صفحة [تخزين الملفات](../../file-storage.md) الواجهة البرمجية للحفظ، وتبيّن صفحة [القراءة والكتابة باستخدام BufferReader وBufferWriter](../../api/buffer-reader-writer.md) كيفية حزم البيانات الثنائية. وفي مثال [لعبة التقدّم التلقائي](idle.md) آلية مشابهة للحفظ والتحميل تعتمد على الوقت.
