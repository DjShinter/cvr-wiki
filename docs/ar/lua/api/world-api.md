---
title: "WorldAPI"
description: "المتغيّر العمومي WorldAPI وكائن World للوصول إلى معرّف العالم الحالي وصورته."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

يمثّل `WorldAPI.CurrentWorld` العالم الذي توجد فيه. تتيح لك هذه الواجهة قراءة معرّف العالم وطلب صورته فقط.

## خصائص على مستوى النوع

| الاسم | الوصف |
| --- | --- |
| `CurrentWorld : World` | كائن [World](#world) الحالي. |

## World

### الخصائص

| الخاصية | الوصف |
| --- | --- |
| `WorldID : string` | معرّف أصل العالم. |

### صورة العالم

| الدالة | الوصف |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | تطلب صورة العالم. مرّر `true` لتلقّي `Texture` بدلًا من `Texture2D`. |
| `callback(texture, worldId)` | تتلقّى دالتك النسيج، أو `nil` عند فشل التنزيل، ومعرّف العالم. |

تتبع العملية الخطوات الواردة في [مثال الملف الشخصي للاعب وصورة شخصيته الافتراضية](../examples/player-profile-picture).
