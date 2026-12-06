---
title: إعدادات العالم
description: "تتيح CVR.WorldSettings التحكم من نص برمجي في العالم بإظهار العناصر القابلة للاستدعاء واللاعبين الآخرين للمستخدم المحلي."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

يتيح الصنف `CVR.WorldSettings` لنص برمجي في العالم إخفاء العناصر القابلة للاستدعاء أو اللاعبين الآخرين عن المستخدم المحلي، مثلًا أثناء حدث يديره النص البرمجي. ويُنفَّذ ذلك بدالتين هما `SetPropVisibility(bool)` و`SetPlayerVisibility(bool)`، وتحدّد كلٌّ منهما ما يراه المستخدم المحلي وما يمكنه فعله. يقتصر ربط الدالتين على نصوص العوالم، وتحلّ تنفيذات صورية محلّ استيراداتهما في نصوص الأفاتارات والعناصر القابلة للاستدعاء، فلا يكون للاستدعاء فيها أي أثر.

## تعريف الصنف [#shape]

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

ترد الدوال `SetPropUsability` و`SetPenVisibility` و`SetPenUsability` في شيفرة التنفيذ الصوري على هيئة تعليقات، ولا يمكن استدعاؤها لأنها تفتقر إلى ربط بالمضيف.

## الربط بالمضيف [#host-bindings]

| الاستيراد (الوحدة `CVR`) | المالك | النطاق | الاستدعاء في اللعبة |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

يتولّى `BindingManager.BindWorld` تسجيل `WorldSettingsBindings`، ويغيب هذا التسجيل عن `BindProp`، ولذلك لا تعمل الدالتان إلا في نصوص العوالم. يبيّن [مرجع الواجهة البرمجية](index.md#world-linker-versus-prop-linker) الفرق بين أداتَي الربط.

## إظهار العناصر القابلة للاستدعاء [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

بحسب توثيق التنفيذ الصوري، يؤدّي إيقاف إظهار العناصر إلى منع المستخدم المحلي من استدعائها أو رؤية ما يستدعيه الآخرون منها. وتظلّ العناصر المستدعاة محمّلة وهي معطّلة، في حين يتوقّف تنزيل العناصر وإنشاء مثيلاتها مؤقتًا.

يسري الإعداد محليًا لدى كل عميل. ولأن نص العالم البرمجي يعمل لدى جميع العملاء، فإن استدعاء الدالة دون شرط يطبّق الإعداد على كلّ من في الجلسة، كلٌّ على جهازه.

## إظهار اللاعبين [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

بحسب توثيق التنفيذ الصوري، يؤدّي إيقاف إظهار اللاعبين إلى حجبهم عن المستخدم المحلي ومنعه من التواصل الصوتي. ويظلّ المستخدم المحلي ظاهرًا للآخرين، فيما تبقى العناصر القابلة للاستدعاء والأقلام على حالها.

## تتبّع الإعدادات ومدّة سريانها [#notes]

يحتفظ النص البرمجي بالقيم التي يضبطها في حقول يعرّفها، إذ لا يوفّر أيّ من الإعدادين دالة لقراءة القيمة أو حدثًا يُطلَق عند تغيّرها.

عند إلغاء تحميل العالم، يعيد `WorldLoader` تفعيل الإظهار في الإعدادين حتى لا ينتقل أثرهما إلى العالم التالي. وفي العالم نفسه تظلّ القيمة المحدّدة سارية إلى أن تتغيّر، لذا يُعاد ضبطها على `true` عند انتهاء الحدث الذي يديره النص البرمجي.

## المصدر [#source]

| النوع | دوره |
| --- | --- |
| `CVR.WorldSettings` | واجهة C# البرمجية والدوال المعطّلة بالتعليق. |
| `WasmScripting.WorldSettingsBindings` | الربط بالمضيف في CCK. |
| `WorldSettingsBindings` | الربط بالمضيف في اللعبة. |

## صفحات ذات صلة [#related]

ترد التفاصيل المتعلّقة بالربط والوصول في صفحتَي [دوال مضيف CVR](cvr-bindings.md) و[الأذونات](../permissions.md).
