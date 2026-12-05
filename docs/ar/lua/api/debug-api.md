---
title: "DebugAPI"
description: "الاسم العمومي DebugAPI وأداة الرسم RuntimeGizmos لرسم الخطوط والأسهم والأشكال وحدود مكوّنات Collider والمجسّمات الشبكية والنصوص من الحدث OnDrawRuntimeGizmos."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

يرسم `DebugAPI.RuntimeGizmos` خطوطًا وكرات ونصوصًا في أثناء اللعب لتتمكّن من رؤية ما يفعله نصك البرمجي. استدعِ دوال الرسم داخل دالة `OnDrawRuntimeGizmos()` فقط، وفعّل العلامات المرئية التجريبية وفئة علامات Lua في إعدادات اللعبة لتراها.

## متى تظهر العلامات المرئية؟

إذا عرّفت دالة عمومية باسم `OnDrawRuntimeGizmos()` في نصك البرمجي، يسجّل المكوّن علامة مرئية في وقت التشغيل ما دام مفعّلًا. تستدعي اللعبة الدالة كلما رسمت العلامات، ولا ترسمها إلا إذا فعّل اللاعب العلامات المرئية التجريبية وفئة علامات Lua في إعداداته. أبقِ العلامات خارج أي جزء يعتمد عليه سير اللعب، فاللاعب الذي يترك هذه الإعدادات معطّلة لن يراها.

يؤدي استدعاء أي دالة رسم خارج `OnDrawRuntimeGizmos()` إلى خطأ.

## DebugAPI

| الخاصية | الوصف |
| --- | --- |
| `RuntimeGizmos` | أداة رسم العلامات المرئية الموضّحة أدناه. |

## RuntimeGizmos

### الخصائص

| الاسم | الوصف |
| --- | --- |
| `Color : Color` | اللون الافتراضي عند استدعاء دالة الرسم دون تحديد لون. |
| `Opacity : float` | العتامة الافتراضية عند استدعاء دالة الرسم دون تحديد العتامة. |

### الدوال

لكل دالة صيغتا تحميل زائد أيضًا. تضيف الأولى `Color` في آخر الاستدعاء، وتضيف الثانية `Color` و`opacity`.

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

## مثال

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
