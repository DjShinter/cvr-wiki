---
title: "05: مفكّرة تستخدم تخزين الملفات"
description: مفكّرة للعوالم تحفظ النص على القرص باستخدام FileStorage، وتطلب أذونات العالم، وتتلقّى المدخلات عبر أحداث الواجهة.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

تحتفظ هذه المفكّرة بالنص على حاسوب اللاعب بين زياراته للعالم. يكتب اللاعب في حقل `TMP_InputField`، وتتيح أزرار Save وLoad وClear حفظ النص في ملف باستخدام `FileStorage` وقراءته مجددًا وحذفه. عند التحميل لأول مرة، يطلب النص البرمجي من اللاعب إذن تخزين الملفات بحصّة قدرها 64 كيلوبايت. وإذا رفض اللاعب الطلب، تظلّ المفكّرة عاملة وتعرض رسالة في سطر الحالة. لا يتوفّر تخزين الملفات إلا في العوالم.

## إعداد المشهد [#scene-setup]

1. أنشئ مكوّن `Canvas` بإحداثيات العالم.
2. أضف مكوّن `TMP_InputField` على كائن فرعي لإدخال النص. يمكن السماح بإدخال أكثر من سطر.
3. أضف مكوّن `TextMeshProUGUI` على كائن فرعي لعرض رسائل الحالة، ويمكن إضافة مكوّن ثانٍ لعرض نسخة من النص المحمّل.
4. أضف ثلاثة مكوّنات `Button` على كائنات فرعية باسم `SaveBtn` و`LoadBtn` و`ClearBtn`.
5. أنشئ GameObject يحمل مكوّن `Notepad`. اربط حقل `Input Field` بحقل الإدخال، و`Status Label` بمكوّن عرض الحالة، و`Display Label` بمكوّن عرض نسخة النص (أو اتركه فارغًا). القيمة الافتراضية لحقل `File Name` هي `notepad.txt`.
6. أضف مدخلًا إلى قائمة On Value Changed (String) في حقل الإدخال يستهدف `Notepad`، واختر `OnTextChanged` من قسم الدوال الديناميكية في أعلى القائمة كي يُمرَّر النص الحالي مع كل ضغطة مفتاح.
7. اختر في قائمة On Click () لكل زرّ الدالة المناسبة من `OnSaveClicked` و`OnLoadClicked` و`OnClearClicked`.

## الشيفرة [#code]

هذا النص البرمجي مخصّص للعوالم.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

يتوفّر النص البرمجي أيضًا للتنزيل من [/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs).

يتوفّر `TMP_InputField` للنصوص البرمجية بما في ذلك الخاصية `text` والدالة `SetTextWithoutNotify`. ويستخدم النص البرمجي `SetTextWithoutNotify` عند التحميل أو المسح كي لا يؤدّي تحديث الحقل إلى إطلاق حدث On Value Changed واستدعاء `OnTextChanged` مجددًا. وكأي عملية كتابة، لا ينجح ذلك إلا إذا كان حقل الإدخال جزءًا من العالم الذي ينتمي إليه النص البرمجي.

## ما يظهر للاعب [#what-the-player-sees]

يفتح استدعاء `WorldPermissions.Request(...)` في `Start` القائمة السريعة، ويعرض رسالة بعنوان "World Requesting Permissions" تسأل اللاعب إن كان يرغب في مراجعة الأذونات، مع زرّي Review وIgnore. يفتح زر Review صفحة Configure World Permissions وتكون خيارات الطلب مضبوطة مسبقًا، وهي File Storage وRead User Files ومنزلق لحدّ التخزين يعرض "File Storage Limit: 64 KB". يمكن للاعب تغيير أيّ منها ثم الضغط على Apply.

تعرض اللعبة الطلب مرة واحدة على الأكثر عند كل تحميل للعالم، وفقط إذا اختلفت الأذونات المطلوبة عمّا سبق للاعب حفظه لهذا العالم. تؤخذ جميع الحقول في الحسبان، بما فيها حدّ التخزين. فإذا حرّك اللاعب المنزلق إلى قيمة أخرى، يُعدّ الطلب التالي بعد إعادة الانضمام مختلفًا، وتظهر الرسالة مجددًا.

## تسلسل طلب الأذونات [#permission-flow]

1. عند تحميل العالم، تقرأ اللعبة الخيارات التي حفظها اللاعب لهذا العالم، وتُستدعى دالة `OnWorldPermissionsChanged` مع هذه الخيارات. تُحدَّد الدالة باسمها، لذا لا تحتاج إلى سمة. وفي الزيارة الأولى لا يكون أي إذن مفعّلًا بعد.
2. ترسل `Start` الطلب الذي يشمل `FileStorageReadRawFiles` لأن أول محاولة لحفظ ملف جديد تطرح استثناءً عند غياب هذا الإذن في النسخة الحالية من اللعبة (انظر [تخزين الملفات](../file-storage.md#differences-in-the-current-game-build)). وتعرض كتلة `try`/`catch` المحيطة بعملية الحفظ هذه الحالة في سطر الحالة.
3. عند ضغط اللاعب على Apply، تحفظ اللعبة خياراته وتُستدعى `OnWorldPermissionsChanged` مرة أخرى. يعيد النص البرمجي قراءة `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` ويحمّل الملاحظة.
4. في الزيارات اللاحقة، تصل الخيارات المحفوظة بالطريقة نفسها، فتُحمّل الملاحظة دون ظهور الطلب. ويقتصر دور `permissionsRequested` على منع النص البرمجي من تكرار الطلب في الجلسة نفسها.

يمكن للاعب فتح صفحة أذونات العالم مجددًا من قائمة اللعبة في وقت لاحق. وعند تطبيق أي تغيير، يتلقّى النص البرمجي حدث `OnWorldPermissionsChanged` من جديد. وترد تفاصيل الطلب في صفحة [أذونات العالم](../world-permissions.md).

## سلوك المفكّرة عند رفض الإذن [#when-permission-is-denied]

تطرح جميع استدعاءات `FileStorage` استثناءً عند تعطيل File Storage باستثناء `GetTotalCapacity()`. وتظهر الرسالة `File Storage API is currently not permitted.` يليها في السطر الثاني `You must request permissions from the user and the user must accept.` لهذا يتحقّق زرا Save وLoad أولًا من `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`، ويضع كل معالج استدعاءات الملفات ضمن كتلة `try`/`catch` (يعتمد Clear على معالجة الاستثناء وحدها). فإذا رفض اللاعب الإذن أو عطّله لاحقًا، تظلّ الواجهة عاملة وتعرض عمليات Save وLoad وClear سبب تعذّرها في سطر الحالة.

من الأخطاء الأخرى التي قد تظهر تجاوز حصّة التخزين (تطرح عملية الكتابة التي تتجاوز الحدّ الاستثناء `The directory size limit was reach...`)، وتجاوز الحدّ البالغ 1000 ملف، ومشكلات أسماء الملفات. تُحذف المحارف غير المسموح بها في أسماء الملفات، وتُختصر الأسماء إلى نحو 100 محرف، ويُرفض الاسم الذي ينتهي بالامتداد `.wasmdata`. في النسخة الحالية من اللعبة، تطرح `ReadFile` استثناءً إذا لم يكن الملف موجودًا، لذا يتحقّق النص البرمجي أولًا باستخدام `FileExists`.

## موقع حفظ الملاحظة [#where-the-note-is-saved]

تحتفظ اللعبة ببيانات كل عالم ضمن `%LOCALAPPDATA%\ChilloutVR\WorldData\` في مجلد يحمل معرّف العالم. تُحفظ الملفات التي يكتبها النص البرمجي مشفّرةً في مجلد `LocalStorage` التابع له، وتُحفظ خيارات أذونات اللاعب في ملف `WasmPermissions.json` بجانبه. يفتح زر Open Storage Folder في صفحة الأذونات مجلد `LocalStorage`.

يُعطي Build & Test العالم معرّفًا مستقلًا عن معرّف العالم المرفوع، لذا تكون لجلسة Build & Test مجلدها الخاص وملاحظتها المحفوظة وخياراتها الخاصة، ويظهر الطلب مجددًا في العالم المرفوع. تعرض صفحة الأذونات (التي تُفتح بالضغط على Review في الطلب) معرّف العالم تحت عنوانها، ويفتح زر Open Storage Folder فيها مجلد `LocalStorage` الخاص بذلك العالم.

للبدء من جديد أثناء الاختبار، يمكن حذف `WasmPermissions.json` لإظهار الطلب مجددًا، أو حذف المجلد بالكامل لإزالة الملاحظة المحفوظة أيضًا.

## أنواع المحتوى المدعومة [#where-it-works]

تختصّ `FileStorage` و`WorldPermissions` و`OnWorldPermissionsChanged` بالعوالم. في العناصر القابلة للاستدعاء، تُصرَّف الاستدعاءات لكنها تُنفَّذ بلا أثر، وتظلّ قيمة `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` هي `false`، لذا يستمرّ النص البرمجي في عرض رسالة "Waiting for storage permission..." طوال الجلسة. أمّا في الأفاتارات، فحتى الكتابة في مكوّن عرض الحالة تطرح استثناءً في النسخة الحالية من اللعبة، فلا يظهر شيء. تتلقّى نسخة الأفاتار المحلية لدى اللاعب الذي يستخدمه حدث العالم `OnWorldPermissionsChanged`، لكن استدعاءاتها عبر `FileStorage` تظلّ بلا أثر (انظر [أذونات العالم](../world-permissions.md#props-and-avatars)). تعمل معالجة النص و`Encoding.UTF8` في جميع أنواع المحتوى.

تخصّ `FileStorage` كل لاعب وكل عالم على حدة، فلكل لاعب ملف `notepad.txt` خاص به على حاسوبه، ولا يمكن لأي شخص آخر قراءته.

## اختبار المثال [#test-it]

1. استخدم Build & Test في أداة البناء ضمن CCK. يظهر طلب الأذونات عند تحميل العالم. اضغط على Review، وتحقّق من تفعيل File Storage وRead User Files، ثم اضغط على Apply. يعرض سطر الحالة "No saved note." (يضبط النص البرمجي الرسالة "Permission granted." أولًا، لكن عملية التحميل تستبدلها في الإطار نفسه).
2. اكتب نصًا واضغط على Save. يعرض سطر الحالة عدد البايتات المحفوظة.
3. أعد الانضمام إلى العالم واضغط على Load (أو انتظر قليلًا، فالنص البرمجي يحمّل الملاحظة عند بدء التشغيل). يظهر النص المحفوظ مجددًا.
4. احذف `WasmPermissions.json` بالطريقة الموضّحة أعلاه، وأعد الانضمام واضغط على Ignore هذه المرة. تعرض عمليات Save وLoad وClear الآن رسالة تفيد بغياب الإذن بدلًا من أن تفشل بصمت.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| ملاحظات متعدّدة | تُضاف دالة `public` تحمل السمة `[ExternallyVisible]` بالتوقيع `void SetFileName(string)`، وتُستدعى من مكوّن `TMP_Dropdown`. |
| الحفظ التلقائي | يُضبط مؤشّر للتعديلات غير المحفوظة في `OnTextChanged`، ويجري الحفظ من `Update` بعد مرور ثانية دون كتابة. |
| عرض حصّة التخزين | تُقرأ قيمتا `FileStorage.GetTotalSize()` و`FileStorage.GetTotalCapacity()` كل بضع ثوانٍ، وتُعرض رسالة مثل `"Used: 12.3 KB of 64.0 KB"`. |
| الصيغ الثنائية | تُجهَّز بيانات الحفظ باستخدام `WasmScripting.BufferWriter` ويُمرَّر `writer.Span` إلى `FileStorage.WriteFile`، ثم تُقرأ البيانات مجددًا باستخدام `new BufferReader(file.Bytes)`. يطبّق مثال [لعبة التقدّم التلقائي](world/idle.md) هذه الطريقة. |

ترد طريقة انتقال النص من حقل الإدخال إلى `OnTextChanged` في صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md).
