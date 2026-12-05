---
title: لعبة تقمّص أدوار (للاعب واحد)
description: لعبة تقمّص أدوار فردية للعوالم، فيها نقاط صحة وخبرة ومستويات وذهب، ومنحنى للارتقاء في المستوى وحفظ باستخدام FileStorage.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

ابدأ بهذا المثال إذا أردت بناء لعبة تقمّص أدوار. ستجد فيه ثلاثة أزرار للإجراءات («هجوم» و«علاج» و«راحة»)، وأربع خانات لعرض الإحصاءات (نقاط الصحة (HP) والمستوى ونقاط الخبرة (XP) والذهب). يرتقي اللاعب تلقائيًا عند بلوغ عتبة نقاط الخبرة، وتُحفظ بياناته باستخدام `FileStorage`. التخزين مخصّص لكل عالم على حدة، ومحتوى الملف خاص بالعميل المحلي، لذا يحتفظ كل لاعب بملف حفظه. يمكنك البناء على الحالة التي يتتبّعها المثال لإضافة مواجهات مع الأعداء أو مخزون الأغراض أو المهام. شغّل المثال في عالم، فهو يعتمد على `FileStorage`.

## إعداد المشهد

أنشئ Canvas في العالم وأضف إليه أربعة مكوّنات من نوع TMP لعرض الإحصاءات (`hpLabel` و`levelLabel` و`xpLabel` و`goldLabel`)، وأضف `statusLabel` لعرض نتيجة الإجراء.

أضف ثلاثة أزرار للعب («هجوم» و«علاج» و«راحة») واربطها بالدوال `OnAttackClicked` و`OnHealClicked` و`OnRestClicked` بالترتيب. أضف زرّ «إعادة الضبط» واربطه بالدالة `OnResetClicked`. الدوال الأربع جميعها `public` وتحمل السمة `[ExternallyVisible]`.

ضع مكوّن `RpgGame` على جذر العالم، واربط جميع حقول عرض النص، واضبط `saveFileName` (القيمة الافتراضية `rpg-save.bin`).

## صيغة ملف الحفظ

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

حجم ملف الحفظ 25 بايت. تُكتب البيانات باستخدام `BufferWriter`، وتُمرّر بصيغة `w.Span` إلى `FileStorage.WriteFile`، ثم تُقرأ عند التحميل باستخدام `new BufferReader(file.Bytes)`. بذلك تتطلّب كل عملية حفظ أو تحميل استدعاءً واحدًا للمضيف عبر `FileStorage`.

## منحنى الارتقاء في المستوى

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

تزيد كل ترقية إلى مستوى جديد الحدّ الأقصى لنقاط الصحة بمقدار +10، وتعيد نقاط الصحة إلى حدّها الأقصى، وترفع كلفة بلوغ المستوى التالي بمقدار 50 نقطة خبرة. عدّل الأرقام بما يناسب لعبتك. تضمن حلقة `while` تطبيق أثر كل مستوى إذا منحت اللاعب في استدعاء واحد نقاط خبرة تكفي لاجتياز عدة عتبات.

## نصائح وأخطاء شائعة

يؤدي كل ضغط على زر في هذا المثال إلى الحفظ لأن التكلفة ضئيلة (25 بايت مرةً واحدة لكل نقرة). في العادة يكفي أن تحفظ عند تغيّر الحالة تغيّرًا مهمًا. تجنّب القراءة أو الكتابة في `Update`، فالحفظ في كل إطار يستنفد حصّة التخزين بسرعة دون فائدة. وتجنّب استدعاء `FileStorage.GetTotalSize()` عند كل حفظ للتحقّق من الحصّة. ستفشل أي كتابة تتجاوز الحصّة، وستبلّغك كتلة `catch` بذلك.

تتحقّق `StorageReady()` من إذنَي `FileStorageApiAllowed` و`FileStorageReadRawFiles`، ويُرسل طلب الأذونات إذا غاب أيّ منهما. تتطلّب بنية اللعبة الحالية الإذنين لإنشاء ملف الحفظ (راجع [تخزين الملفات](../../file-storage.md#differences-in-the-current-game-build)).

ابدأ من جديد إذا كان ملف الحفظ تالفًا أو مفقودًا أو من إصدار مختلف. يفقد المستخدم تقدّمه، لكنّه يستطيع مواصلة اللعب.

خزّن الحالة في أنواع أولية. تُحزم قيم `int` و`byte` بكثافة باستخدام `BufferWriter`، لذا تجنّب الأصناف المخصّصة القابلة للحفظ بالتسلسل إلا إذا سهّلت عليك إعداد اللعبة. خزّن نقاط الصحة في عدد صحيح بدلًا من `float` لتفادي أخطاء الدقّة وتقليل عدد البايتات. احفظ لقطة من الحالة حتى يظلّ حجم الملف محدودًا، فتسجيل كل إجراء فيه مثلًا يجعله ينمو بلا حد. وإذا احتجت إلى معرفة ما حدث سابقًا، فاستخرجه من الأحداث أو من سجلات منفصلة. تعطّل الوحدة الاستبطان افتراضيًا، لذا استخدم `BufferWriter` و`BufferReader` عوضًا عن أدوات الحفظ بالتسلسل التي تعتمد عليه، مثل `Newtonsoft.Json`.

للحصول على قيم عشوائية، اكتب نطاق الأسماء كاملًا في `UnityEngine.Random.Range(...)`، لأن `using System;` يتيح أيضًا `System.Random`.

## أداة التحقّق

الصق `RpgGame.cs` في [أداة التحقّق](../../validator.mdx) واختر سياق **World**. إذا اخترت **Avatar** أو **Prop**، فستشير الأداة إلى أن `FileStorage` و`WorldPermissions` مخصّصان للعوالم فقط.

## توسيع المثال

| الإضافة | طريقة تنفيذها |
| --- | --- |
| مخزون الأغراض | استخدم مصفوفة `int[] itemIds` أو `byte[] itemCounts`. اكتب طولها ثم بايتات محتواها عند الحفظ بالتسلسل. |
| الأعداء | استخدم حلقة معالجة يديرها صاحب سلطة التحكّم على غرار `TurnBasedGame`، بحيث يتولّى العالم دور «المالك» ويتولّى منطق الشخصية غير اللاعبة دور «العدو». |
| المهام | استخدم مصفوفة `byte[] questFlags` وغيّر حالة بتات معيّنة عند التقاط غرض أو زيارة موقع. |
| اللعب الجماعي | يوضّح مثال [لعبة تقمّص أدوار عبر الشبكة](networked-rpg.md) كيف توسّع المثال ليلعب عدة لاعبين في عالم مشترك. |

## الشيفرة المصدرية الكاملة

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

## صفحات ذات صلة

توثّق صفحة [تخزين الملفات](../../file-storage.md) واجهة الحفظ، وتشرح صفحة [القراءة والكتابة باستخدام BufferReader وBufferWriter](../../api/buffer-reader-writer.md) حزم البيانات الثنائية. ويستخدم مثال [لعبة التقدّم التلقائي](idle.md) طريقة مشابهة للحفظ والتحميل تعتمد على الوقت.
