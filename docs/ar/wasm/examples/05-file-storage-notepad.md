---
title: "05: مفكّرة تستخدم تخزين الملفات"
description: "مفكّرة للعوالم تحفظ النص على القرص باستخدام FileStorage، وتطلب أذونات العالم، وتتلقّى النص عبر أحداث الواجهة."
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

تختصّ هذه المفكّرة بالعوالم، وتحفظ النص على القرص بين الجلسات. وبإعادة توصيل الاستدعاء الدائم لمكوّن `TMP_InputField`، يمرّ النص من الحدث `onValueChanged(string)` إلى الدالة `OnTextChanged(string)`. وتتيح أزرار الحفظ والتحميل والمسح تخزين النص في ملف عبر `FileStorage`، وتحميله من الملف إلى حقل الإدخال، ومسحه. عند التشغيل لأول مرة، يطلب النص البرمجي الإذن `FileStorageApiAllowed` بحصّة تخزين قدرها 64 كيلوبايت. وإذا رفض المستخدم الطلب، تظلّ المفكّرة عاملة وتعرض رسالة في سطر الحالة.

## إعداد المشهد (سياق العالم) [#scene-setup-world-context]

1. أنشئ مكوّن `Canvas` يُصيَّر بإحداثيات العالم.
2. أضف مكوّن `TMP_InputField` على كائن فرعي لإدخال النص، مع إمكانية السماح بإدخال أكثر من سطر.
3. أضف مكوّن `TextMeshProUGUI` على كائن فرعي لعرض نسخة من النص المحمّل. هذه الخطوة اختيارية.
4. أضف مكوّن `TextMeshProUGUI` على كائن فرعي لعرض رسائل الحالة.
5. أضف ثلاثة أزرار فرعية من نوع `Button` وسمّها `SaveBtn` و`LoadBtn` و`ClearBtn`.
6. أنشئ GameObject يحمل النص البرمجي `Notepad`. اربط حقل `Input Field` بمكوّن `TMP_InputField`، وحقل `Display Label` بمكوّن TMP المخصّص لعرض النص المحمّل أو اتركه فارغًا، وحقل `Status Label` بمكوّن TMP المخصّص لرسائل الحالة. القيمة الافتراضية لحقل `File Name` هي `"notepad.txt"`.
7. اربط مكوّن `TMP_InputField` بالنص البرمجي بإضافة استدعاء يستهدف `Notepad` إلى قائمة `On Value Changed (String)`، واختر المدخل الديناميكي `OnTextChanged` كي يُمرَّر النص الحالي مع كل ضغطة مفتاح.
8. اربط الأزرار بالحفظ والتحميل والمسح عبر `Button.OnClick ()`، بحيث تستدعي الأزرار، على الترتيب، الدوال `OnSaveClicked` و`OnLoadClicked` و`OnClearClicked`.
9. أضف مكوّن `CCKWasmProjectDescriptor` إلى جذر العالم.

## الشيفرة [#code]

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

ترد الشيفرة في الملف المصدري `examples/05_Notepad.cs`.

تتضمّن واجهات TMPro المربوطة النوع `TMP_InputField`، بما في ذلك الخاصية `text` والدالة `SetTextWithoutNotify`. ويستخدم النص البرمجي `SetTextWithoutNotify` عند التحميل أو المسح كي لا يؤدّي تحديث الحقل إلى إطلاق الحدث `onValueChanged` واستدعاء `OnTextChanged` مرة أخرى. وفي الحالتين، يلزم أن يكون حقل الإدخال داخل المحتوى الذي ينتمي إليه النص البرمجي (النطاق `Self`).

## تسلسل طلب الأذونات [#permission-flow]

1. عند التشغيل لأول مرة، تستدعي الدالة `Start` الدالة `WorldPermissions.Request(...)`، فتُفتح صفحة الأذونات ويستطيع المستخدم الموافقة أو تعديل حصّة التخزين أو الرفض. ويشمل الطلب الإذن `FileStorageReadRawFiles` لأن أول محاولة لحفظ ملف جديد تطرح استثناءً في النسخة الحالية من اللعبة عند غياب هذا الإذن، كما توضّح صفحة [تخزين الملفات](../file-storage.md#differences-in-the-current-game-build). وتعالج كتلة `try`/`catch` المحيطة بعملية الحفظ هذه الحالة بعرض رسالة في سطر الحالة.
2. يُطلق المضيف حدث اللعبة `OnWorldPermissionsChanged`، ويكفي اسم الدالة لاكتشافها من دون سمة. عندئذ يعيد النص البرمجي قراءة `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` ويحدّث سطر الحالة.
3. تُحمّل الأذونات المحفوظة من `WasmPermissions.json` قبل بدء النص البرمجي في الجلسات اللاحقة، فيكون الإذن `FileStorageApiAllowed` مفعّلًا بالفعل. أمّا `permissionsRequested` فيمنع تكرار عرض الطلب في الجلسة نفسها فحسب.

يمكن للمستخدم تعديل الأذونات من واجهة CVR في أي وقت، وعند تغييرها يتلقّى النص البرمجي الحدث `OnWorldPermissionsChanged` من جديد. وتوضّح صفحة [أذونات العالم](../world-permissions.md) ما يظهر للمستخدم عند طلب الإذن.

## بنية الملفات على القرص [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

يبدأ كلّ ملف بيانات بترويسة على الصيغة `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`، يليها المحتوى المشفّر بعملية XOR. وتُكتب البيانات أولًا في ملف بامتداد `.part.wasmdata`، ثم يحلّ هذا الملف محلّ الملف القديم بعد اكتمال الكتابة. وترد تفاصيل الواجهة البرمجية وصيغة الملف في صفحة [تخزين الملفات](../file-storage.md).

## نموذج الأذونات [#permission-model]

تقتصر إتاحة `FileStorage.*` و`WorldPermissions.Request` و`WorldSettings.*` على أداة ربط العوالم. وفي وحدة لعنصر قابل للاستدعاء أو لأفاتار، يوفّر المضيف تنفيذات صورية فارغة لهذه الاستيرادات، فتُعيد الاستدعاءات القيم الافتراضية من دون تنفيذ أي إجراء. أمّا في العوالم، فيتحقّق كل استدعاء عبر `FileStorage` أيضًا من الإذن `FileStorageApiAllowed` وحصّة التخزين. وتجري معالجة النص، بما فيها استخدام `Encoding.UTF8.GetBytes` و`GetString`، بشيفرة C# في البيئة الضيفة من دون ربط.

## سلوك المفكّرة عند رفض الإذن [#when-permission-is-denied]

قبل استخدام واجهة الملفات، يعيد كل معالج التحقّق من `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`، ويجري الاستدعاء داخل كتلة `try`/`catch`. وعند رفض الإذن أو إلغائه لاحقًا، تظلّ الواجهة عاملة، وتعرض عمليات الحفظ والتحميل والمسح سبب تعذّرها في سطر الحالة.

## توسيع المثال [#extending-it]

| الإضافة | طريقة التنفيذ |
| --- | --- |
| ملاحظات متعدّدة | أضف دالة `public` تحمل السمة `[ExternallyVisible]` بتوقيع `void SetFileName(string)`، واستدعها من `TMP_Dropdown`. |
| الحفظ التلقائي | اضبط علمًا يدلّ على وجود تعديلات غير محفوظة في `OnTextChanged`، واحفظ من `Update` بعد مرور ثانية دون كتابة. |
| عرض حصّة التخزين | اقرأ `FileStorage.GetTotalSize()` و`FileStorage.GetTotalCapacity()` كل بضع ثوانٍ، واعرض رسالة مثل `"Used: 12.3 KB of 64.0 KB"`. |
| الصيغ الثنائية | جهّز بيانات الحفظ باستخدام `WasmScripting.BufferWriter` ومرّر `writer.Span` إلى `FileStorage.WriteFile`. ثم اقرأ البيانات مجددًا باستخدام `new BufferReader(file.Bytes)`. يطبّق مثال [لعبة الخمول](world/idle.md) هذه الطريقة. |

توضّح صفحة [إعادة توصيل أحداث Unity](../unity-events-rewiring.md) كيف تصل السلسلة النصية من حقل الإدخال إلى الدالة `OnTextChanged`.
