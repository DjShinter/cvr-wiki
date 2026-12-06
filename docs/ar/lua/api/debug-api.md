---
title: "DebugAPI"
description: "الاسم العمومي DebugAPI وأداة RuntimeGizmos لرسم الخطوط والأسهم والأشكال وحدود التصادم التي تحدّدها مكوّنات Collider، والمجسّمات الشبكية والنصوص، عبر حدث OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

ترسم أداة `DebugAPI.RuntimeGizmos` علامات مرئية داخل اللعبة، مثل الخطوط والكرات والنصوص، لتوضيح ما يفعله النص البرمجي أثناء تشغيله. يقتصر استدعاء دوال الرسم على دالة `OnDrawRuntimeGizmos()`، ويتطلّب ظهور العلامات تفعيل العلامات المرئية التجريبية وفئة علامات Lua في إعدادات اللعبة.

## شروط ظهور العلامات المرئية [#when-gizmos-are-drawn]

إذا تضمّن النص البرمجي دالة عمومية باسم `OnDrawRuntimeGizmos()`، يسجّل المكوّن علامة مرئية في وقت التشغيل ما دام مفعّلًا، وتستدعي اللعبة الدالة كلما رسمت العلامات. ولأن اللعبة لا ترسمها إلا لدى من فعّل العلامات المرئية التجريبية وفئة علامات Lua في إعداداته، ينبغي ألّا يعتمد سير اللعب على ظهورها.

يؤدّي أي استدعاء لدوال الرسم خارج `OnDrawRuntimeGizmos()` إلى خطأ.

## DebugAPI [#debugapi]

| الخاصية | الوصف |
| --- | --- |
| `RuntimeGizmos` | أداة رسم العلامات المرئية، وترد خصائصها ودوالها في القسم التالي. |

## RuntimeGizmos [#runtimegizmos]

### الخصائص [#properties]

| الاسم | الوصف |
| --- | --- |
| `Color : Color` | اللون الافتراضي الذي تستخدمه دالة الرسم إذا لم يُحدّد لون في الاستدعاء. |
| `Opacity : float` | العتامة الافتراضية التي تستخدمها دالة الرسم إذا لم تُحدّد عتامة في الاستدعاء. |

### الدوال [#methods]

لكل دالة صيغتا تحميل زائد تقبلان وسائط إضافية في آخر الاستدعاء، إحداهما تقبل `Color` وحده والأخرى تقبل `Color` و`opacity`.

| الدالة | الوصف |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | يرسم خطًا. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | يرسم سهمًا من `from` إلى `to`. |
| `DrawSphere(Vector3 position, float radius)` | يرسم كرة. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | يرسم صندوقًا. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | يرسم أسطوانة. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | يرسم مخروطًا. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | يرسم مجسّمًا شبكيًا. |
| `DrawCollider(Collider collider)` | يرسم شكل مكوّن Collider واحد. |
| `DrawColliders(Collider[] colliders)` | يرسم أشكال عدّة مكوّنات Collider. |
| `DrawText(Vector3 position, string text, float size)` | يرسم تسمية نصية. |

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
