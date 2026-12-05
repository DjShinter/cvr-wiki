---
title: إعدادات العالم
description: "يتيح CVR.WorldSettings لنص العالم البرمجي إخفاء العناصر القابلة للاستدعاء أو اللاعبين البعيدين عن المستخدم المحلي."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

استخدم `CVR.WorldSettings` في نص العالم البرمجي لإخفاء العناصر القابلة للاستدعاء أو اللاعبين الآخرين عن المستخدم المحلي، مثلًا أثناء حدث يتحكّم فيه النص البرمجي. تعمل الدالتان `SetPropVisibility(bool)` و`SetPlayerVisibility(bool)` على تغيير ما يستطيع المستخدم المحلي رؤيته وفعله. الربط متاح لنصوص العوالم فقط، أما في نصوص العناصر القابلة للاستدعاء والشخصيات الافتراضية فتحلّ تنفيذات صورية فارغة محل الاستيرادات، فلا يكون لاستدعائها أثر.

## التعريف

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

يتضمّن التنفيذ الصوري أيضًا `SetPropUsability` و`SetPenVisibility` و`SetPenUsability` داخل تعليقات. لا يمكنك استدعاؤها لأنها غير مربوطة بالمضيف.

## الربط بالمضيف

| الاستيراد (الوحدة `CVR`) | المالك | النطاق | الاستدعاء في اللعبة |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

يسجّل `BindingManager.BindWorld` الربط `WorldSettingsBindings`، بينما لا يسجّله `BindProp`، لذلك يقتصر استخدام الدالتين على نصوص العوالم. راجع [مرجع واجهة البرمجة](index.md#world-linker-versus-prop-linker).

## إظهار العناصر القابلة للاستدعاء

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

وفق توثيق التنفيذ الصوري، لا يستطيع المستخدم المحلي استدعاء العناصر ما دامت مخفية، ولا يرى ما يستدعيه الآخرون منها. وتتعطّل العناصر المستدعاة مع بقائها محمّلة، ويتوقّف تنزيل العناصر وإنشاء مثيلاتها مؤقتًا.

يُطبّق هذا الإعداد محليًا في كل عميل. يعمل نص العالم على جميع العملاء، فإذا استدعيت الدالة دون شرط، طُبّق الإعداد على جميع من في الجلسة، كلٌّ على جهازه.

## إظهار اللاعبين

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

وفق توثيق التنفيذ الصوري، ما دام اللاعبون مخفيين، لا يراهم المستخدم المحلي ولا يستطيع التواصل صوتيًا. ويظلّ المستخدم المحلي مرئيًا للآخرين، ولا تتأثّر العناصر القابلة للاستدعاء أو الأقلام.

## ملاحظات

لا يوفّر أيّ من الإعدادين دالة قراءة أو حدثًا عند تغيّر القيمة. احتفظ بالقيم التي تضبطها في حقول من اختيارك.

يعيد `WorldLoader` ضبط الإعدادين على الإظهار عند إلغاء تحميل العالم، فلا ينتقل أثرهما إلى العالم التالي. وفي عالمك يظلّ الإعداد ساريًا إلى أن تغيّره، لذا أعد ضبطه على `true` عند انتهاء الحدث الذي يتحكّم فيه النص البرمجي.

## المصدر

| النوع | دوره |
| --- | --- |
| `CVR.WorldSettings` | واجهة C# البرمجية والدوال المعطّلة بالتعليق. |
| `WasmScripting.WorldSettingsBindings` | الربط بالمضيف في CCK. |
| `WorldSettingsBindings` | الربط بالمضيف في اللعبة. |

## صفحات ذات صلة

راجع [دوال مضيف CVR](cvr-bindings.md) و[الأذونات](../permissions.md).
