---
title: "كتابة نصوص Lua بمساعدة الذكاء الاصطناعي"
description: "تعليمات نظام وصفحات لتزويد النموذج بها وقائمة تحقّق قبل النشر لضمان التزام Claude أو Gemini أو ChatGPT أو النماذج المحلية بواجهة Lua الفعلية في ChilloutVR."
tags: [lua, ai, workflow]
sourceHash: "daa3eaee8c67"
---

تميل النماذج اللغوية إلى كتابة شيفرة Lua القياسية، وعندما تجهل الواجهة البرمجية في CVR، تختلق لها واجهة وتلجأ إلى دوال مثل `io.open` أو `socket.http` أو `os.execute`. ولضمان التزامها بالواجهة المتاحة، تفيد ثلاث ممارسات، وهي إدراج القيود الواردة أدناه في تعليمات النظام، وإحالة النموذج إلى الصفحات المرجعية، ومطابقة كل استدعاء مع [دليل الربط](/lua/api/bindings/) قبل النشر.

## تعليمات النظام [#system-prompt]

يُدرج النص التالي في الموضع الذي تخصّصه الأداة لتعليمات النظام، سواء في مشروع Claude أو Gem في Gemini أو التعليمات المخصّصة في ChatGPT أو سطر `SYSTEM` في ملف Modelfile في Ollama. وهو قدر موجز من السياق يكفي لتجنّب اختلاق معظم الوظائف.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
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
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## المراجع المخصّصة للنموذج [#pages-to-give-the-model]

يمكن تكليف النموذج بجلب الصفحات التالية أو لصق محتواها في المحادثة مباشرة.

| الصفحة | المعلومات التي توفّرها للنموذج |
| --- | --- |
| `/lua/api/bindings/` وصفحات الوحدات المرتبطة بها | جميع الأنواع التي يمكن الوصول إليها من Lua، مرتّبة بحسب وحدة `require()`، مع الأعضاء الشائعة لكل نوع. |
| `/lua/api/context-and-permissions/` | ما يُسمح للنص البرمجي بتغييره ومن ينفّذه. في غياب هذه المعلومات، يكتب النموذج استدعاءات تفشل وقت التشغيل وتوقف النص البرمجي. |
| `/lua/api/globals/` | الأسماء العمومية المتاحة فعليًا. |
| `/lua/api/events/` | أسماء دوال الأحداث والوسائط التي تتلقّاها. |
| `/lua/api/storage/` | كيفية حفظ البيانات بين الجلسات كي لا يلجأ النموذج إلى `io.open`. |
| `/lua/security/` | يفيد لصق محتوى هذه الصفحة إذا حاول النموذج «تشفير» كلمة مرور مكتوبة مباشرةً في الشيفرة. |
| `/lua/examples/` و`/lua/recipes/` | أساليب موضّحة بأمثلة عملية. |

إذا كانت الأداة تتيح تصفّح الويب، مثل Claude عند إتاحة جلب صفحات الويب، أو Gemini عند إسناد إجاباته إلى المراجع، أو ChatGPT عند تفعيل التصفّح، فيُطلب منها فتح تلك الروابط دون الاكتفاء بما تعلّمته أثناء التدريب.

## إعداد التعليمات بحسب الأداة [#tool-notes]

| الأداة | ملاحظات |
| --- | --- |
| Claude | يُدرج النص في تعليمات المشروع، ويُطلب من النموذج فتح الروابط المرجعية قبل الكتابة والامتناع عن إضافة التعليقات إلا عندما يكون سبب كتابة الشيفرة بهذه الطريقة غير واضح. |
| Gemini | يُستخدم Gem لحفظ التعليمات. ويميل Gemini إلى العودة إلى Lua القياسية بسرعة أكبر، لذا يُستحسن تكرار القيود في المحادثات الطويلة. |
| ChatGPT | تُحفظ التعليمات ضمن التعليمات المخصّصة أو في مشروع. وتؤدّي نماذج الاستدلال عملها جيدًا عندما يُطلب منها أولًا سرد الأنواع والأعضاء المربوطة التي تنوي استخدامها. |
| النماذج المحلية | تُكتب القيود بعبارات قصيرة ومباشرة في ملف Modelfile. تميل النماذج الصغيرة إلى اختلاق واجهات برمجية، لذا يفيد تقسيم الطلب إلى مرحلتين، التخطيط ثم الكتابة. |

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

يساعد تكليف النموذج بسرد الوحدات والأحداث التي سيستخدمها أولًا وانتظار الموافقة عليها في اكتشاف معظم الواجهات البرمجية المختلقة قبل إدراجها في الشيفرة.

## الأخطاء الشائعة [#common-mistakes]

| الخطأ | السلوك الفعلي وطريقة التعامل معه |
| --- | --- |
| `require("socket")`، `require("http")`، `require("CVR.Network")` | لا تُحمّل أي من هذه الوحدات لأن Lua في اللعبة لا تتيح الاتصال عبر الشبكة. |
| `io.open`، `os.execute` | غير متاحتين. يُستخدم `Storage` لحفظ البيانات بين الجلسات، و`UnityEngine.Time` أو `os.time()` لقراءة الوقت. |
| `pcall` / `xpcall` | غير متاحتين. تتوفّر `error` و`assert` لكن لا يمكن التقاط الأخطاء الناتجة عنهما، ولذلك تؤدّيان إلى توقف النص البرمجي. يُستعاض عن ذلك بفحص القيم قبل الاستدعاء، مثلًا باستخدام `IsValid`. |
| `debug.*`، `load`، `loadstring` | غير متاحة. |
| أسماء عمومية مكتوبة بأحرف صغيرة أو مختلقة (`players`، `boundObjects`، `PublicBin`) | تسرد صفحة [الأسماء العمومية](/lua/api/globals/) الأسماء الفعلية. |
| استخدام حلقات طويلة أو إجراءات تعاونية لضبط التوقيت | الحدّ الزمني لكل استدعاء لدالة حدث هو ثانية واحدة، ويؤدّي تجاوزه إلى إيقاف النص البرمجي. يمكن حساب الوقت في `Update()` باستخدام `UnityEngine.Time.deltaTime`. |
| تغيير سلوك كائنات Unity أو اللعبة وقت التشغيل | تُمثّل هذه الكائنات بقيم userdata، ولا تعمل `setmetatable` إلا على الجداول. |

## قائمة التحقّق قبل النشر [#checklist-before-you-ship]

1. تحقّق من أن كل استدعاء لـ `require(...)` يخصّ إحدى الوحدات الثماني القابلة للتحميل.
2. تأكّد من ورود جميع الأنواع التي يستخدمها النص البرمجي في صفحات الربط، وجرّب داخل اللعبة كل عضو لا تعثر عليه فيها. فالصفحات تسرد الأعضاء الشائعة دون جميع الأعضاء، واستخدام عضو غير موجود يسبّب خطأ يظهر في وحدة تحكّم Lua.
3. احصر التنفيذ على المستوى الأعلى من الملف في التصريحات ودوال الأحداث، وتأكّد من تعريف كل دالة حدث فيه بوصفها دالة عمومية.
4. تأكّد من خلوّ الشيفرة من الأسرار المكتوبة مباشرةً فيها (انظر [الأمان](/lua/security/)).
5. اشترط لتنفيذ الاستدعاءات المخصّصة للمالك تحقّق `IsWornByMe` أو `IsSpawnedByMe`.
6. تأكّد من أن النص البرمجي يكتب إلى مفاتيح التخزين المقصودة وحدها، فبيانات المخزن الخاص تبقى محفوظة بين الجلسات.

## معالجة تعثّر النموذج [#when-the-model-is-stuck]

يفيد تزويد النموذج بالأسماء الدقيقة للأنواع والأعضاء من صفحات الربط، مثل `UnityEngine.Camera` مع `fieldOfView` أو `Player.TeleportPlayerTo` مع قائمة وسائطها. فالاسم الفعلي يحدّد المقصود للنموذج بدقّة أكبر من الوصف.

وقبل أن يكتب النموذج النص البرمجي، يمكن سؤاله عن كيفية التحقّق من عمله داخل اللعبة. وإذا لم يُجدِ ذلك أيضًا، قد يفيد استخدام نموذج آخر، إذ تختلف الجوانب التي تغفلها النماذج.

## مراجع ذات صلة [#see-also]

[البدء باستخدام Lua](/lua/getting-started/)، و[مرجع الواجهة البرمجية](/lua/api/)، و[السياق والأذونات](/lua/api/context-and-permissions/)، و[إرشادات الأمان](/lua/security/).
