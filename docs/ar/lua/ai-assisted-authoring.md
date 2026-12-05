---
title: "كتابة النصوص البرمجية بمساعدة الذكاء الاصطناعي"
description: "وجّه Claude أو Gemini أو ChatGPT أو النماذج المحلية إلى استخدام واجهة Lua الفعلية في ChilloutVR عبر تعليمات النظام وصفحات مرجعية وقائمة تحقق قبل النشر."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

تكتب النماذج اللغوية شيفرة Lua القياسية تلقائيًا. وعندما تجهل واجهة CVR البرمجية، تختلق واجهة من عندها وتلجأ إلى دوال مثل `io.open` أو `socket.http` أو `os.execute`. لتوجيه النموذج، الصق القيود أدناه في تعليمات النظام، وأحلْه إلى الصفحات المرجعية، وراجع كل استدعاء في [دليل الربط](/lua/api/bindings/) قبل النشر.

## تعليمات النظام

ضع النص أدناه في الموضع الذي تخصّصه أداتك لتعليمات النظام، سواء أكان ذلك في مشروع في Claude، أم في Gem في Gemini، أم في التعليمات المخصّصة في ChatGPT، أم في سطر `SYSTEM` من ملف Modelfile في Ollama. تكفي هذه التعليمات الموجزة لمنع النموذج من اختلاق معظم الوظائف غير المتاحة.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## الصفحات التي تعطيها للنموذج

اطلب من النموذج جلب هذه الصفحات، أو الصق محتواها في المحادثة بنفسك.

| الصفحة | ما يستفيده النموذج |
| --- | --- |
| `/lua/api/bindings/` وصفحات الوحدات المرتبطة بها | جميع الأنواع المتاحة من Lua، مرتبة حسب الوحدة التي تحمّلها عبر `require()`. |
| `/lua/api/context-and-permissions/` | نموذج صلاحيات الوصول. إذا أغفلته، فقد يكتب النموذج استدعاءات تؤدي إلى استثناءات وقت التشغيل. |
| `/lua/api/globals/` | الأسماء الفعلية للمتغيّرات العمومية. |
| `/lua/api/events/` | أسماء دوال الأحداث والوسائط التي تتلقّاها. |
| `/lua/api/storage/` | طريقة حفظ البيانات بين الجلسات، حتى لا يلجأ النموذج إلى `io.open`. |
| `/lua/security/` | الصقها إذا حاول النموذج «تشفير» كلمة مرور مكتوبة مباشرة في النص البرمجي. |
| `/lua/examples/` و`/lua/recipes/` | أمثلة تطبيقية يمكنك محاكاتها. |

إذا كانت أداتك تستطيع تصفّح الويب، كما في Claude عند تفعيل جلب صفحات الويب، أو Gemini عند ربط الإجابات بمصادر، أو ChatGPT عند تفعيل التصفّح، فاطلب منها فتح هذه الروابط حتى تعتمد على المرجع مباشرة.

## ملاحظات حسب الأداة

| الأداة | ملاحظات |
| --- | --- |
| Claude | ضع النص في تعليمات المشروع. اطلب من Claude فتح الروابط المرجعية قبل الكتابة، والاكتفاء بالتعليقات عندما لا يكون سبب كتابة الشيفرة واضحًا. |
| Gemini | ضع النص في Gem. يعود Gemini إلى استخدام Lua القياسية بسرعة أكبر، لذا ذكّره بالقيود عندما تطول المحادثة. |
| ChatGPT | استخدم التعليمات المخصّصة أو مشروعًا. تستفيد نماذج الاستدلال من أن تطلب منها أولًا ذكر عناصر الربط التي تنوي استخدامها. |
| النماذج المحلية | اكتب تعليمات موجزة ومباشرة في ملف Modelfile. تميل النماذج الصغيرة إلى اختلاق واجهات برمجية، لذا اطلب منها العمل على مرحلتين، التخطيط ثم الكتابة. |

## قالب الطلب

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

اطلب من النموذج ذكر الوحدات والأحداث التي سيستخدمها أولًا وانتظار موافقتك. هكذا تكتشف معظم الواجهات المختلقة قبل أن تدخل في الشيفرة.

## أخطاء شائعة

| الخطأ | السلوك الفعلي أو طريقة التعامل معه |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | يتعذّر تحميل هذه الوحدات كلها، إذ لا تتوفّر واجهة للشبكة من Lua. |
| `io.open`, `os.execute` | هاتان الدالتان غير متاحتين. استخدم `Storage` لحفظ البيانات، و`UnityEngine.Time` أو `os.time()` للحصول على الوقت. |
| `pcall` / `error` | مكتبة معالجة الأخطاء غير محمّلة. تحقّق من القيم قبل الاستدعاء، مثلًا باستخدام `IsValid`، لتفادي الخطأ. |
| `debug.*`, `load`, `loadstring` | هذه الدوال غير متاحة. |
| أسماء عمومية مكتوبة بأحرف صغيرة أو مختلقة (`players`، `boundObjects`، `PublicBin`) | تجد الأسماء الفعلية في [الأسماء العمومية](/lua/api/globals/). |
| استخدام إجراءات تعاونية طويلة لضبط التوقيت | يعمل النص البرمجي استجابةً للأحداث، لذا يُفضّل استخدام مؤقّتات في `Update()`. |
| تعديل الأنواع المربوطة مباشرةً وقت التشغيل | تتعامل Lua مع كائنات Unity وCVR المغلّفة على أنها من نوع userdata، لذا يفشل استدعاء `setmetatable` عليها. |

## قائمة تحقق قبل النشر

1. تحقّق من أن كل استدعاء لـ `require(...)` يحمّل إحدى الوحدات الثماني المتاحة.
2. تحقّق من أن كل دالة تستدعيها واردة في مرجع الربط. أرسل النص البرمجي إلى النموذج مرة أخرى مع صفحة الربط، واطلب منه الإشارة إلى أي استدعاء لا يجد له مرجعًا.
3. تأكّد من أن المستوى الأعلى يقتصر على التصريحات وتعريف دوال الأحداث.
4. تأكّد من خلوّ النص البرمجي من الأسرار المكتوبة مباشرة في الشيفرة. راجع [الأمان](/lua/security/).
5. استخدم `IsWornByMe` أو `IsSpawnedByMe` للتحقّق من صلاحية الاستدعاءات المخصّصة للمالك.
6. تأكّد من أن النص البرمجي لا يكتب إلا مفاتيح التخزين التي تقصدها، إذ تبقى بيانات المخزن الخاص محفوظة بين الجلسات.

## عندما يتعثّر النموذج

أعطِ النموذج اسم الصنف المغلّف. تذكر صفحات الربط أصنافًا مثل `_LUAINSTANCE_ScriptedCamera`، والاسم الفعلي أدقّ من وصف الصنف عند توجيه النموذج.

قبل أن يكتب النموذج النص البرمجي، اسأله كيف تتحقّق داخل اللعبة من أنه يعمل. إذا لم يفدك ذلك، جرّب نموذجًا آخر، فلكل نموذج جوانب مختلفة يغفل عنها.

## انظر أيضًا

[البدء](/lua/getting-started/) و[مرجع الواجهة البرمجية](/lua/api/) و[السياق والأذونات](/lua/api/context-and-permissions/) و[إرشادات الأمان](/lua/security/).
