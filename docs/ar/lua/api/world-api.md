---
title: "WorldAPI"
description: "يتيح المتغيّر العمومي WorldAPI وكائن World قراءة معرّف العالم الحالي وطلب صورته."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

يشير `WorldAPI.CurrentWorld` إلى العالم الذي تجري فيه الجلسة الحالية، وتقتصر هذه الواجهة على قراءة معرّف ذلك العالم وطلب صورته.

## الخصائص على مستوى النوع [#static-properties]

| الاسم | الوصف |
| --- | --- |
| `CurrentWorld : World` | كائن [World](#world) الحالي. |

## World [#world]

### الخصائص [#properties]

| الخاصية | الوصف |
| --- | --- |
| `WorldID : string` | معرّف أصل العالم. |

### صورة العالم [#world-picture]

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة العالم. مرّر `true` لتلقّي `Texture` بدلًا من `Texture2D`. |
| `callback(texture, worldId)` | تتلقّى دالتك النسيج، أو `nil` عند فشل التنزيل، ومعرّف العالم. |

تُطلب صورة العالم بالطريقة المبيّنة في [مثال صورة الملف الشخصي للاعب وصورة الأفاتار](../examples/player-profile-picture).
