---
title: "05: مفكّرة تستخدم تخزين الملفات"
description: "مفكّرة في العالم تحفظ النص على القرص باستخدام FileStorage، وتطلب أذونات العالم، وتتلقّى المدخلات عبر أحداث الواجهة."
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

تعمل هذه المفكّرة في العوالم فقط، وتحفظ النص على القرص بين الجلسات. يمرّر `TMP_InputField` النص من `onValueChanged(string)` إلى `OnTextChanged(string)` عبر إعادة توصيل الاستدعاءات الدائمة. تتولّى أزرار الحفظ والتحميل والمسح حفظ النص في ملف عبر `FileStorage`، وتحميله إلى حقل الإدخال، ومسحه. عند أول تشغيل، يطلب النص البرمجي الإذن `FileStorageApiAllowed` بحصّة تخزين قدرها 64 كيلوبايت. وإذا رفض المستخدم، تستمرّ المفكّرة في العمل وتعرض رسالة في سطر الحالة.

## إعداد المشهد (سياق العالم)

1. أنشئ `Canvas` بإحداثيات العالم.
2. أضف `TMP_InputField` فرعيًا لإدخال النص. يمكنك السماح بإدخال عدّة أسطر.
3. أضف `TextMeshProUGUI` فرعيًا لعرض النص المُحمّل. يمكنك تجاوز هذه الخطوة.
4. أضف `TextMeshProUGUI` فرعيًا لرسائل الحالة.
5. أضف ثلاثة أزرار فرعية من نوع `Button` بأسماء `SaveBtn` و`LoadBtn` و`ClearBtn`.
6. أنشئ كائن GameObject يحمل النص البرمجي `Notepad`. اربط `Input Field` بالمكوّن `TMP_InputField`، و`Display Label` بمكوّن TMP الذي يعرض النص (أو اتركه فارغًا)، و`Status Label` بمكوّن TMP الذي يعرض الحالة. القيمة الافتراضية للحقل `File Name` هي `"notepad.txt"`.
7. لإعداد ربط `TMP_InputField`، أضف في قائمة `On Value Changed (String)` استدعاءً يستهدف `Notepad`، واختر الإدخال الديناميكي `OnTextChanged` لتمرير النص الحالي عند كل ضغطة مفتاح.
8. اربط الأزرار بحيث يستدعي كل `Button.OnClick ()` الدالة المناسبة من `OnSaveClicked` و`OnLoadClicked` و`OnClearClicked`.
9. ضع مكوّن `CCKWasmProjectDescriptor` على جذر العالم.

## الشيفرة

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

الملف المصدري هو `examples/05_Notepad.cs`.

يتوفّر `TMP_InputField` ضمن واجهات TMPro المربوطة، بما فيه `text` و`SetTextWithoutNotify`. يستخدم النص البرمجي `SetTextWithoutNotify` عند التحميل أو المسح حتى لا تؤدّي الكتابة في الحقل إلى إطلاق `onValueChanged` واستدعاء `OnTextChanged` من جديد. وفي الحالتين، تتطلّب الكتابة أن يكون حقل الإدخال داخل محتواك (النطاق `Self`).

## تسلسل طلب الأذونات

1. عند أول تشغيل، تستدعي `Start` الدالة `WorldPermissions.Request(...)`. تُفتح صفحة الأذونات، فيمكن للمستخدم الموافقة أو تعديل حصّة التخزين أو الرفض. يشمل الطلب الإذن `FileStorageReadRawFiles` لأن أول عملية حفظ لملف جديد ترمي استثناءً بدونه في البنية الحالية للعبة (انظر [تخزين الملفات](../file-storage.md#differences-in-the-current-game-build)). وتعرض كتلة `try`/`catch` المحيطة بعملية الحفظ هذه الحالة في سطر الحالة.
2. يطلق المضيف حدث اللعبة `OnWorldPermissionsChanged`. تُكتشف الدالة باسمها، لذا لا تحتاج إلى سمة. يعيد النص البرمجي قراءة `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` ويحدّث سطر الحالة.
3. في الجلسات اللاحقة، تُحمّل الأذونات المحفوظة من `WasmPermissions.json` قبل تشغيل النص البرمجي، فتكون قيمة `FileStorageApiAllowed` صحيحة بالفعل. يقتصر دور `permissionsRequested` على منع ظهور الطلب مرة ثانية في الجلسة نفسها.

يمكن للمستخدم تغيير الأذونات من واجهة CVR في أي وقت، وعندئذ يتلقّى النص البرمجي `OnWorldPermissionsChanged` مرة أخرى. توضّح صفحة [أذونات العالم](../world-permissions.md) ما يراه المستخدم عند ظهور الطلب.

## تخطيط الملفات على القرص

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

يبدأ كل ملف بيانات بـ `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`، ثم يأتي المحتوى المشفّر بعملية XOR. تُكتب البيانات أولًا إلى ملف بامتداد `.part.wasmdata` يحلّ محلّ الملف القديم بعد اكتمال الكتابة. تجد تفاصيل الواجهة البرمجية وصيغة التخزين في صفحة [تخزين الملفات](../file-storage.md).

## نموذج الأذونات

يقتصر ربط `FileStorage.*` و`WorldPermissions.Request` و`WorldSettings.*` على رابط العوالم. في وحدة لعنصر قابل للاستدعاء أو لشخصية افتراضية، يملأ المضيف هذه الاستيرادات بتنفيذات صورية فارغة، فتُرجع الاستدعاءات القيم الافتراضية دون أثر آخر. وفي العالم، يتحقّق كل استدعاء عبر `FileStorage` أيضًا من الإذن `FileStorageApiAllowed` وحصّة التخزين. وتُنفّذ معالجة النصوص و`Encoding.UTF8.GetBytes` و`GetString` بشيفرة C# في البيئة الضيفة دون استخدام الربط.

## عند رفض الإذن

يعيد كل معالج التحقّق من `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` قبل استخدام واجهة الملفات، ويضع الاستدعاء داخل `try`/`catch`. إذا رفض المستخدم الإذن أو ألغاه لاحقًا، تستمرّ الواجهة في العمل وتبيّن عمليات الحفظ والتحميل والمسح سبب تعذّرها في سطر الحالة.

## توسيع المثال

| الإضافة | طريقة التنفيذ |
| --- | --- |
| ملاحظات متعدّدة | أضف دالة `public` تحمل السمة `[ExternallyVisible]` بتوقيع `void SetFileName(string)`، واستدعها من `TMP_Dropdown`. |
| الحفظ التلقائي | اضبط علمًا يدلّ على وجود تعديلات غير محفوظة في `OnTextChanged`، واحفظ من `Update` بعد مرور ثانية دون كتابة. |
| عرض حصّة التخزين | اقرأ `FileStorage.GetTotalSize()` و`FileStorage.GetTotalCapacity()` كل بضع ثوانٍ، واعرض رسالة مثل `"Used: 12.3 KB of 64.0 KB"`. |
| الصيغ الثنائية | جهّز بيانات الحفظ باستخدام `WasmScripting.BufferWriter` ومرّر `writer.Span` إلى `FileStorage.WriteFile`. ثم اقرأ البيانات مجددًا باستخدام `new BufferReader(file.Bytes)`. يطبّق مثال [لعبة الخمول](world/idle.md) هذه الطريقة. |

لمعرفة كيف تصل السلسلة النصية من حقل الإدخال إلى `OnTextChanged`، راجع [إعادة توصيل أحداث Unity](../unity-events-rewiring.md).
