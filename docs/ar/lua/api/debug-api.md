---
title: "DebugAPI"
description: "الاسم العمومي DebugAPI وأداة RuntimeGizmos لرسم الخطوط والأسهم والأشكال وحدود مكوّنات Collider والمجسّمات الشبكية والنصوص عبر حدث OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

ترسم `DebugAPI.RuntimeGizmos` علامات مرئية لتنقيح الأخطاء، مثل الخطوط والكرات والنصوص داخل اللعبة أثناء تشغيلها. وتفيد في توضيح ما يفعله النص البرمجي، كمسار شعاع فحص الإصابة وحجم حيّز التشغيل والهدف الذي اختاره النص. ويقتصر استدعاء دوال الرسم على دالة `OnDrawRuntimeGizmos()`، ويتطلّب ظهور العلامات تفعيل العلامات المرئية التجريبية في اللعبة.

## شروط ظهور العلامات المرئية [#when-gizmos-are-drawn]

تُعرّف دالة عمومية باسم `OnDrawRuntimeGizmos()` في المستوى الأعلى من النص البرمجي. وما دام المكوّن مفعّلًا، تستدعي اللعبة الدالة كلما رسمت العلامات المرئية، وتسري عليها مهلة تنفيذ قدرها ثانية واحدة كسائر الأحداث. ولا ترسم اللعبة العلامات إلا لدى اللاعب الذي فعّل العلامات المرئية التجريبية في الإعدادات (معطّلة افتراضيًا) وأبقى فئة علامات Lua مفعّلة (مفعّلة افتراضيًا). ولا يراها بقية اللاعبين إطلاقًا، لذا ينبغي ألّا يعتمد سير اللعب على ظهورها.

يؤدّي استدعاء دالة رسم في أي موضع آخر، مثل `Update`، إلى الخطأ `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` ويتوقّف النص البرمجي.

## DebugAPI [#debugapi]

| الخاصية | الوصف |
| --- | --- |
| `RuntimeGizmos` | أداة رسم العلامات المرئية الموضّحة أدناه. |

## RuntimeGizmos [#runtimegizmos]

### الخصائص [#properties]

| الاسم | الوصف |
| --- | --- |
| `Color : Color` | اللون الافتراضي لاستدعاءات الرسم التي لا تحدّد لونًا. |
| `Opacity : float` | العتامة الافتراضية لاستدعاءات الرسم التي لا تحدّد عتامة. |

### الدوال [#methods]

لكل دالة أيضًا صيغتا تحميل زائد، تقبل إحداهما `Color` في آخر الاستدعاء، وتقبل الأخرى `Color` و`opacity` في آخره.

| الدالة | الوصف |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | خط. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | سهم من `from` إلى `to`. |
| `DrawSphere(Vector3 position, float radius)` | كرة. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | صندوق. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | أسطوانة. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | مخروط. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | مجسّم شبكي. |
| `DrawCollider(Collider collider)` | شكل مكوّن Collider واحد. |
| `DrawColliders(Collider[] colliders)` | أشكال عدّة مكوّنات Collider. |
| `DrawText(Vector3 position, string text, float size)` | تسمية نصية. |

## مثال [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
