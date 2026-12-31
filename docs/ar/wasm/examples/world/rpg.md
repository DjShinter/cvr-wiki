---
title: لعبة تقمّص أدوار (للاعب واحد)
description: لعبة تقمّص أدوار للاعب واحد في العالم، تشمل نقاط الصحة والخبرة والمستويات والذهب، ومنحنى الارتقاء في المستوى، والحفظ باستخدام FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

يقدّم هذا المثال أساسًا بسيطًا لبناء لعبة تقمّص أدوار. يضمّ ثلاثة أزرار للإجراءات (Attack وHeal وRest)، وأربعة نصوص لعرض الإحصاءات (HP وLevel وXP وGold)، ويرفع المستوى تلقائيًا عندما تتجاوز نقاط الخبرة العتبة المطلوبة، ويحفظ التقدّم باستخدام `FileStorage`. التخزين مخصّص لكل عالم على حدة، لكن محتويات الملفات تخصّ العميل المحلي، فلكل لاعب ملف حفظ خاص به. ويمكن إضافة مواجهات الأعداء ومخزون الأغراض والمهام إلى الحالة التي يتتبّعها المثال. يقتصر عمله على العوالم لحاجته إلى `FileStorage`، ولا أثر لاستدعاءات الحفظ في عنصر قابل للاستدعاء.

## إعداد المشهد [#scene-setup]

يُنشأ مكوّن Canvas في العالم مع أربعة مكوّنات عرض نص من نوع TMP (`hpLabel` و`levelLabel` و`xpLabel` و`goldLabel`)، ومكوّن `statusLabel` لعرض نتائج الإجراءات.

تُضاف ثلاثة أزرار للعب (Attack وHeal وRest)، وتُربط بالدوال `OnAttackClicked` و`OnHealClicked` و`OnRestClicked` على الترتيب، بالإضافة إلى زر Reset مرتبط بالدالة `OnResetClicked`. الدوال الأربع معرّفة بمحدّد الوصول `public` وتحمل السمة `[ExternallyVisible]`.

يُضاف مكوّن `RpgGame` إلى كائن GameObject في العالم، وتُسحب جميع مكوّنات عرض النص إلى حقولها، وتُضبط قيمة `Save File Name` (القيمة الافتراضية `rpg-save.bin`).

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

حجم ملف الحفظ 25 بايت. تُكتب البيانات باستخدام `BufferWriter` وتُمرّر بصيغة `w.Span` إلى `FileStorage.WriteFile`، ثم تُقرأ باستخدام `new BufferReader(file.Bytes)`، لذا تتطلّب كل عملية حفظ أو تحميل استدعاءً واحدًا لـ `FileStorage`.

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

يزيد كل ارتقاء في المستوى الحدّ الأقصى لنقاط الصحة بمقدار 10، ويعيد ملء رصيد الصحة، ويرفع عدد نقاط الخبرة اللازمة للمستوى التالي بمقدار 50. يمكن تعديل هذه الأرقام بما يناسب اللعبة. وتكمن أهمية حلقة `while` في تطبيق جميع المستويات المستحقّة إذا تجاوزت مكافأة كبيرة من نقاط الخبرة عدة عتبات في استدعاء واحد.

## إرشادات وأخطاء شائعة [#tips-and-common-mistakes]

تؤدّي كل ضغطة زر هنا إلى الحفظ لأن كلفته ضئيلة (25 بايت مرة واحدة لكل نقرة). عمومًا، يُجرى الحفظ عند حدوث تغييرات مهمّة في الحالة فقط، وتُتجنّب القراءة والكتابة في `Update`، لأن الحفظ في كل إطار يكتب إلى القرص في كل إطار، ما يستهلك من زمن الإطار والوقت المخصّص لتنفيذ النص البرمجي. لا تُحتسب ضمن حصّة التخزين إلا أحجام الملفات، لذا لا يؤدّي تكرار كتابة الملف الصغير نفسه إلى استنفادها. ولا داعي لاستدعاء `FileStorage.GetTotalSize()` عند كل حفظ لفحص الحصّة. تفشل أيّ كتابة تتجاوزها، وتبلّغ كتلة `catch` عن الفشل.

تتحقّق `StorageReady()` من إذنَي `FileStorageApiAllowed` و`FileStorageReadRawFiles`، ويُرسل الطلب عند غياب أيّ منهما، لأن إنشاء ملف الحفظ في النسخة الحالية من اللعبة يتطلّب كليهما (انظر [تخزين الملفات](../../file-storage.md#differences-in-the-current-game-build)).

تبدأ اللعبة بحالة جديدة إذا كان ملف الحفظ تالفًا أو مفقودًا أو من إصدار مختلف. يفقد المستخدم تقدّمه وتظلّ اللعبة قابلة للعب.

تُحفظ الحالة باستخدام أنواع أولية، إذ يشغل `int` و`byte` حيّزًا صغيرًا عند الحزم باستخدام `BufferWriter`. يُستغنى عن الأصناف المخصّصة القابلة للتسلسل ما لم تسهّل إعداد اللعبة فعلًا، وتُخزّن نقاط الصحة كعدد صحيح بدلًا من `float` لتجنّب أخطاء الدقّة وتوفير المساحة. يُحفظ الملف على هيئة لقطة من الحالة حتى لا يكبر بلا حدود (مثلما يحدث عند إلحاق كل إجراء به)، ويمكن استنتاج تسلسل الأحداث من الأحداث نفسها أو من سجلات منفصلة. يتعذّر استخدام أدوات التسلسل التي تعتمد على الاستبطان مثل `Newtonsoft.Json` ما لم يُفعّل خيار Enable Reflection في مكوّن `CCK Wasm Project Descriptor`، لذا يُستخدم عادةً `BufferWriter` و`BufferReader`.

عند توليد القيم العشوائية يُكتب نطاق الأسماء كاملًا في `UnityEngine.Random.Range(...)`، لأن توجيه `using System;` يتيح أيضًا النوع `System.Random`.

## اختبار المثال [#test-it]

1. استخدم Build & Test في أداة البناء في CCK، ووافق على طلب الأذونات مع تفعيل File Storage وRead User Files.
2. اضغط على Attack عدة مرات حتى ترتقي في المستوى، ثم اضغط على Heal وRest.
3. عد إلى العالم. ستُستعاد بيانات المستوى ونقاط الخبرة والذهب من ملف الحفظ.
4. اضغط على Reset للبدء من جديد. ولإظهار طلب الأذونات مجدّدًا، احذف ملف العالم `WasmPermissions.json` كما هو موضّح في [05: مفكّرة تستخدم تخزين الملفات](../05-file-storage-notepad.md#where-the-note-is-saved).

## أداة التحقّق [#validator]

يمكن فحص `RpgGame.cs` بلصق محتواه في [أداة التحقّق](../../validator.mdx) مع اختيار سياق **World**. وفي سياق **Avatar** أو **Prop** تشير الأداة إلى أن `FileStorage` و`WorldPermissions` مخصّصان للعوالم وحدها.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| مخزون الأغراض | مصفوفة `int[] itemIds` أو `byte[] itemCounts`. عند التسلسل يُكتب الطول ثم بايتات المحتوى. |
| الأعداء | حلقة معالجة يديرها صاحب سلطة التحكّم على غرار `TurnBasedGame`، بحيث يتولّى العالم دور المالك ويتولّى منطق الشخصية غير اللاعبة دور العدو. |
| المهام | مصفوفة `byte[] questFlags` تتغيّر فيها حالة بتات محدّدة عند التقاط غرض أو زيارة موقع. |
| اللعب الجماعي | يوضّح مثال [لعبة تقمّص أدوار عبر الشبكة](networked-rpg.md) كيفية توسيع اللعبة ليلعب عدة لاعبين في عالم مشترك. |

## الشيفرة المصدرية الكاملة [#full-source]

يتوفّر الملف أيضًا للتنزيل من [/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs).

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

تشرح صفحة [تخزين الملفات](../../file-storage.md) الواجهة البرمجية للحفظ، وتوضّح صفحة [القراءة والكتابة باستخدام BufferReader وBufferWriter](../../api/buffer-reader-writer.md) حزم البيانات الثنائية. ويستخدم مثال [لعبة التقدّم التلقائي](idle.md) آلية مشابهة للحفظ والتحميل تعتمد على الوقت.
