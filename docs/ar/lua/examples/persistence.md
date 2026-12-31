---
title: "حفظ البيانات بين الجلسات"
description: "حفظ الإعدادات وتقدّم اللاعب باستخدام المتغيّر العمومي Storage، مع استخدام أرقام الإصدارات لاكتشاف ملفات الحفظ القديمة."
tags: [lua, example, persistence]
sourceHash: "d7ad74bd9d82"
---

يوضّح هذا المثال طريقة الحفظ والتحميل في نص برمجي لعالم يضمّ لعبة تقمّص أدوار افتراضية. تُحفظ الإعدادات في `Storage.Public` وبيانات تقدّم اللاعب في `Storage.Private`، ويحتوي كل مخزن على رقم إصدار يتيح للنص البرمجي تمييز ملفات الحفظ القديمة. لا يشمل المثال شيفرة لعبة تقمّص الأدوار نفسها، وترد تفاصيل جميع أعضاء `Storage` في [مرجع واجهة التخزين](../api/storage).

تُحفظ البيانات على حاسوب كل لاعب على حدة، وتُخصّص لكل لاعب ولكل عالم، لذا يملك كل لاعب ملف حفظ خاصًا به ويمكنه حذفه أو تعديله.

## الإعداد [#setup]

يُضاف مكوّن `CVR Lua ClientBehaviour` إلى أي كائن GameObject في العالم، ثم يُنشأ أصل CVR Lua Script بالشيفرة التالية ويُسحب إلى حقل Script Asset. لا يتطلّب النص البرمجي أي كائنات في Bound Objects.

## الحفظ والتحميل [#saving-and-loading]

```lua
-- A world script. Persistence also works on avatars and props, but only the
-- owner (wearer or spawner) can write, and avatar and prop bins are limited to 100 KiB.

-- Player data, keyed by user ID.
PLAYERS = {}

-- Version numbers for our save layout, so old saves can be detected and upgraded.
LATEST_PUBLIC_VERSION = 5
LATEST_PRIVATE_VERSION = 13

-- Settings with defaults.
DIFFICULTY = 2
KRAMPUS_ENABLED = false

local function SaveGame()
    local private = Storage.Private
    private.SetNumber("version", LATEST_PRIVATE_VERSION)
    -- Functions, coroutines and userdata inside the table are silently dropped.
    private.SetTable("players", PLAYERS)
    -- No Save() call: the game writes the file by itself.
end

function Start()
    print("HYPOTHETICAL-RPG V1.0")

    print("[Public Storage]")
    print("Path..........: " .. Storage.Public.Path)
    print("Bytes Allowed.: " .. tostring(Storage.Public.SizeAllowed))
    print("Bytes In Use..: " .. tostring(Storage.Public.CurrentSize))
    print("[Private Storage]")
    print("Path..........: " .. Storage.Private.Path)
    print("Bytes Allowed.: " .. tostring(Storage.Private.SizeAllowed))
    print("Bytes In Use..: " .. tostring(Storage.Private.CurrentSize))

    -- Public settings. If no file exists yet the bin is simply empty,
    -- so a missing "version" key means a new save.
    local public = Storage.Public
    local publicVersion = public.GetNumber("version")
    if publicVersion == nil then
        public.SetNumber("version", LATEST_PUBLIC_VERSION)
        public.SetBoolean("krampus_enabled", KRAMPUS_ENABLED)
        public.SetNumber("difficulty", DIFFICULTY)
    elseif publicVersion < LATEST_PUBLIC_VERSION then
        -- Reset or upgrade older layouts here.
        print("ERROR: Public data is out of date! FIXME!")
    end

    DIFFICULTY = public.GetNumber("difficulty")
    KRAMPUS_ENABLED = public.GetBoolean("krampus_enabled")

    -- Private game state: stats, progress, inventory.
    local private = Storage.Private
    local privateVersion = private.GetNumber("version")
    if privateVersion == nil then
        local me = PlayerAPI.LocalPlayer
        PLAYERS[me.UserID] = {
            level = 0,
            hp = 0,
            mana = 0,
            inventory = { "sword", "rat flail" },
            gold = 10,
        }
        SaveGame()
    elseif privateVersion < LATEST_PRIVATE_VERSION then
        -- Upgrade older saves here.
        print("ERROR: Private data is out of date! FIXME!")
    end

    PLAYERS = private.GetTable("players") or {}
end
```

## آلية العمل [#how-it-works]

لا يستدعي النص البرمجي دالة للحفظ، إذ لا توجد دالة من هذا القبيل. تُعدّل دوال `Set*` محتوى المخزن في الذاكرة، وتكتب اللعبة المخازن التي تغيّرت على القرص مرة كل 30 ثانية على الأكثر وعند إلغاء تحميل العالم. تخزّن دالة `SetTable` نسخة من `PLAYERS`، لذا يلزم استدعاء `SaveGame()` مجددًا بعد تعديل الجدول.

يدلّ غياب المفتاح `version` على عدم وجود ملف حفظ بعد، إذ يكون المخزن فارغًا ما دام لا يوجد ملف له. وعند تغيير بنية البيانات المخزّنة، يلزم رفع قيمة `LATEST_PRIVATE_VERSION` وإضافة خطوة لترقية ملفات الحفظ القديمة لتجنّب قراءتها وفق البنية الجديدة.

تستبعد دالة `SetTable` القيم التي يتعذّر عليها تخزينها، مثل الدوال وقيم userdata. لذا ينبغي أن يقتصر محتوى `PLAYERS` على الأعداد والسلاسل النصية والقيم المنطقية والجداول.

## الاختبار [#test-it]

عند الانضمام إلى العالم، تعرض وحدة تحكّم النصوص البرمجية بلغة Lua في القائمة الرئيسية مسار كل مخزن وحجمه. تُنشأ بيانات الحفظ في الزيارة الأولى، وتكتبها اللعبة على القرص عند مغادرة العالم. وعند العودة إليه، يجد النص البرمجي رقم الإصدار ويحمّل `PLAYERS` بدلًا من إنشائه من جديد. تظهر الإعدادات بنص عادي عند فتح ملف `public.json` في المسار المطبوع، ويمكن حذف مجلد العالم من ذلك المسار أثناء إغلاق اللعبة لاختبار الزيارة الأولى مجددًا.

## قراءة المخزن العام لأصل آخر [#reading-another-assets-public-bin]

يمكن أيضًا قراءة المخزن العام لمحتوى آخر، وتقتصر صلاحية الوصول إليه على القراءة. ترد التفاصيل في قسم [المخزن العام للقراءة فقط](../api/storage#read-only-public-bin).

```lua
CVR = require("CVR")

NUMBER_FIELD = "num"
ASSET_TYPE = CVR.CVRContentType.Spawnable
ASSET_GUID = "f566d0c9-155a-4280-9eb6-7792f66b5597"

function Start()
    local publicBin = Storage.GetPublicStorage(ASSET_TYPE, ASSET_GUID)
    -- Checks if that content has a bin file and it contains data
    if not publicBin.HasData then
        print("Failed to find a public bin for the asset ", ASSET_TYPE, " and guid ", ASSET_GUID)
        return
    end
    if not publicBin.HasValue(NUMBER_FIELD) then
        print("The public bin has no value for the key: ", NUMBER_FIELD, " on asset ", ASSET_TYPE, " and guid ", ASSET_GUID)
    else
        local value = publicBin.GetNumber(NUMBER_FIELD)
        print("Current Number: ", value)
    end
end
```
