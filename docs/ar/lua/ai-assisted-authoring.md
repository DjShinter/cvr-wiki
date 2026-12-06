---
title: "كتابة نصوص Lua بمساعدة الذكاء الاصطناعي"
description: "تعليمات نظام ومراجع وقائمة تحقّق قبل النشر تساعد Claude أو Gemini أو ChatGPT أو النماذج المحلية على الالتزام بواجهة Lua المتاحة في ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

تكتب النماذج اللغوية شيفرة Lua القياسية ما لم تُحدَّد لها بيئة العمل، وقد تختلق واجهة لـ CVR إذا لم تعرف واجهته الفعلية، فتقترح استدعاءات مثل `io.open` أو `socket.http` أو `os.execute`. ولحصرها في الواجهة المتاحة، تُدرج القيود الواردة أدناه في تعليمات النظام، ويُزوَّد النموذج بالصفحات المرجعية، ثم يُراجَع كل استدعاء في [دليل الربط](/lua/api/bindings/) قبل النشر.

## تعليمات النظام [#system-prompt]

يُدرج النص أدناه في الموضع المخصّص لتعليمات النظام في الأداة المستخدمة، مثل تعليمات مشروع في Claude، أو إعداد Gem في Gemini، أو التعليمات المخصّصة في ChatGPT، أو سطر `SYSTEM` من ملف Modelfile في Ollama. وهذا القدر من السياق يكفي لتفادي معظم الوظائف التي قد يختلقها النموذج.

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

## المراجع المخصّصة للنموذج [#pages-to-give-the-model]

يمكن للنموذج جلب هذه الصفحات، أو يمكن لصق محتواها مباشرةً في المحادثة.

| الصفحة | المعلومات التي توفّرها للنموذج |
| --- | --- |
| `/lua/api/bindings/` وصفحات الوحدات المرتبطة بها | جميع الأنواع التي يمكن لنص Lua الوصول إليها، مرتّبة بحسب الوحدة التي يحمّلها `require()`. |
| `/lua/api/context-and-permissions/` | نموذج صلاحيات الوصول الذي يحتاج إليه النموذج كي يتفادى استدعاءات تطرح استثناءات وقت التشغيل. |
| `/lua/api/globals/` | قائمة بالأسماء العمومية التي تتيحها بيئة التشغيل فعليًا. |
| `/lua/api/events/` | أسماء دوال معالجة الأحداث والوسائط التي تتلقّاها. |
| `/lua/api/storage/` | آلية حفظ البيانات بين الجلسات، حتى لا يلجأ النموذج إلى `io.open`. |
| `/lua/security/` | مرجع يُستحسن لصقه في المحادثة إذا حاول النموذج «تشفير» كلمة مرور مكتوبة في الشيفرة. |
| `/lua/examples/` و`/lua/recipes/` | أمثلة مكتملة لأساليب يمكن تطبيقها في نصوص أخرى. |

إذا كانت الأداة تدعم تصفّح الويب، مثل Claude عند تفعيل جلب صفحات الويب، أو Gemini عند إسناد الإجابات إلى المراجع، أو ChatGPT عند تفعيل التصفّح، فيُطلب منها فتح هذه الروابط والاعتماد على محتواها عوضًا عن بيانات التدريب.

## إعداد التعليمات بحسب الأداة [#tool-notes]

| الأداة | ملاحظات |
| --- | --- |
| Claude | تُدرج القيود في تعليمات المشروع، ويُطلب من Claude فتح الروابط المرجعية قبل الكتابة وألّا يضيف تعليقًا إلا إذا كان سبب كتابة الشيفرة على ذلك النحو غير واضح. |
| Gemini | تُحفظ القيود في Gem، ويُعاد ذكرها إذا طالت المحادثة، لأن Gemini أسرع في العودة إلى Lua القياسية. |
| ChatGPT | تُدرج القيود في التعليمات المخصّصة أو في مشروع. وتؤدّي نماذج الاستدلال عملها جيدًا إذا طُلب منها أولًا تحديد الأنواع والأعضاء المربوطة التي ستستخدمها. |
| النماذج المحلية | تُكتب القيود في ملف Modelfile بعبارات موجزة ومباشرة. ولأن النماذج الصغيرة تميل إلى اختلاق واجهات برمجية، يفيد تقسيم الطلب إلى مرحلتين، التخطيط أولًا ثم الكتابة. |

## قالب الطلب [#request-template]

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

يساعد طلب قائمة الوحدات والأحداث أولًا، مع تعليق الكتابة إلى حين الموافقة عليها، على كشف معظم الواجهات التي يختلقها النموذج قبل إدراجها في الشيفرة.

## الأخطاء الشائعة [#common-mistakes]

| الخطأ | السلوك الفعلي وطريقة التعامل معه |
| --- | --- |
| `require("socket")`، `require("http")`، `require("CVR.Network")` | لا يمكن تحميل أيّ من هذه الوحدات، لأن بيئة Lua في اللعبة لا توفّر واجهة للاتصال عبر الشبكة. |
| `io.open`، `os.execute` | هاتان الدالتان غير متاحتين، ويُستخدم `Storage` لحفظ البيانات بين الجلسات، و`UnityEngine.Time` أو `os.time()` لقراءة الوقت. |
| `pcall` / `error` | لا تحمّل بيئة التشغيل مكتبة معالجة الأخطاء، لذا يُتحقّق من القيم قبل الاستدعاء، مثلًا باستخدام `IsValid`، بدلًا من محاولة التقاط الأخطاء بعد وقوعها. |
| `debug.*`، `load`، `loadstring` | لا تتيح بيئة التشغيل هذه الدوال. |
| أسماء عمومية مختلقة أو مكتوبة بأحرف صغيرة (`players`، `boundObjects`، `PublicBin`) | تسرد صفحة [الأسماء العمومية](/lua/api/globals/) الأسماء المعتمدة. |
| استخدام إجراءات تعاونية طويلة لضبط التوقيت | بما أن النص البرمجي يعمل استجابةً للأحداث، فإن المؤقّتات داخل `Update()` أنسب لضبط التوقيت. |
| تغيير سلوك الأنواع المربوطة وقت التشغيل | تمثّل Lua كائنات Unity وCVR المغلّفة بقيم userdata، ولذلك يفشل استدعاء `setmetatable` عليها. |

## قائمة التحقّق قبل النشر [#checklist-before-you-ship]

1. تحقّق من أن كل استدعاء لـ `require(...)` يحمّل إحدى الوحدات الثماني المتاحة.
2. طابِق كل استدعاء مع دليل الربط، ثم أرسل النص البرمجي إلى النموذج مجددًا مع صفحة الربط واطلب منه الإشارة إلى أي استدعاء لا يجد له مرجعًا.
3. احصر ما يُنفَّذ على المستوى الأعلى في التصريحات وتعريفات دوال الأحداث.
4. تأكّد من خلوّ الشيفرة من الأسرار المكتوبة فيها مباشرةً، وفق ما توضّحه صفحة [الأمان](/lua/security/).
5. اجعل تنفيذ الاستدعاءات المخصّصة للمالك مشروطًا بنتيجة `IsWornByMe` أو `IsSpawnedByMe`.
6. تأكّد من أن النص البرمجي يكتب إلى مفاتيح التخزين المقصودة وحدها، لأن اللعبة تحتفظ ببيانات المخزن الخاص بين الجلسات.

## معالجة تعثّر النموذج [#when-the-model-is-stuck]

يفيد تزويد النموذج باسم الصنف المغلّف، لأن الاسم الفعلي يحدّد المقصود بدقّة أكبر من وصف الصنف وحده. وتورد صفحات الربط أسماء هذه الأصناف، ومنها `_LUAINSTANCE_ScriptedCamera`.

يمكن أن يُطلب من النموذج، قبل كتابة النص البرمجي، توضيح كيفية التحقّق من عمله داخل اللعبة. وإذا ظلّ عالقًا، فقد يفيد الانتقال إلى نموذج آخر، إذ تختلف الجوانب التي يغفلها كل نموذج.

## مراجع ذات صلة [#see-also]

[البدء باستخدام Lua](/lua/getting-started/)، و[مرجع الواجهة البرمجية](/lua/api/)، و[السياق والأذونات](/lua/api/context-and-permissions/)، و[إرشادات الأمان](/lua/security/).
