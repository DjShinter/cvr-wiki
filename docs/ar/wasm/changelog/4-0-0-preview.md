---
title: البنى التجريبية للإصدار 4.0.0
description: بنى CCK التي تدعم WASM من 4.0.0 Preview.11.WASM.1 إلى Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

هذه البنى التجريبية التي خضعت لاختبار مغلق، من أول بنية تدعم WASM إلى آخر بنية تحمل اسم `Preview.27`. تجد أحدث البنى في أسفل الصفحة.

## 4.0.0-Preview.11.WASM.1

أول بنية تسلّمتها مجموعة الاختبار المغلق لـ WASM.

**إعلان المطوّر**

أُضيف المكوّن `CVRDataStore` لاستخدام مطوّري التعديلات فقط، من دون أي ربط. أُضيف `TimeSinceAFK` إلى `CVRParameterStream`، وأُضيف `DisplayGroupDetailPage` إلى `CVRInteractable`. أصبحت لوحة البناء تعرض معاينة بانورامية، وأُعيدت صياغة آلية الالتقاط للبوابات لتدعم الصور البانورامية الجديدة ذات العمق. تتخطّى عملية البناء فحص استهلاك VRAM في العوالم.

أُصلح التصحيح التلقائي لتعارض معرّفات الشبكة في `CVRInteractable`. أصبح الخادم يبيّن حالة كل ملف على حدة، وأُضيفت نقطة وصول للرفع تدعم تحديث المتغيّرات والرفع الجزئي. أُعيد تنظيم وضع الاختبار لتجري معالجة المحتوى قبل أحداث دورة الحياة. أُصلح أيضًا خطأ في موائم LTCGI مع أحدث إصدار من LTCGI.

**WASM**

أُصلح الاختبار في Play Mode. يمكنك الآن استدعاء دوال WASM من `CVRInteractable`. استدعِ `TriggerScriptEvent` على مكوّن `WasmBehaviour` ومرّر اسم الدالة. يجب أن تحمل الدالة السمة `[ExternallyVisible]`. تُنزّل وحدة WASM وتُفك تلقائيًا في `%APPDATA%` (وفي الإصدارات اللاحقة في `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`).

**[مؤكّد]** تأتي البنية مع Wasmtime 22.0.0 ‏(`Packages/Wasmtime.22.0.0/`) ومكتبات أصلية لمنصات Windows وLinux وmacOS-x64 وmacOS-arm64.

## 4.0.0-Preview.11-WASM.2

**إعلان المطوّر**

أُصلحت مشكلة كانت تمنع اختبار العوالم محليًا أو في Play Mode بسبب إلغاء تحميل المشاهد الأصلية. **WASM:** أُضيف عنصر قائمة من نوع `MenuItem` ينشئ `WasmBehaviour` من قالب أساسي.

## 4.0.0-Preview.11-WASM.3

**إعلان المطوّر**

**WASM:** حُدّثت الوحدة ليعمل استخدام Interactable.

## 4.0.0-Preview.11-WASM.4

الفرع WASM، معرّف البنية **20022802**.

**إعلان المطوّر**

أُجّل تشغيل `EnvConfig` لتفادي انهيار المحرّر عند تبديل منصة البناء المستهدفة أثناء بدء تشغيله. **WASM:** تتضمّن البنية إصلاحًا محتملًا لخلل تهيئة WASM عند بناء العوالم، سواء في الاختبار المحلي أو الرفع المعتاد.

**[مؤكّد]** عادت تهيئة `WasmScriptingBridge` للعمل. تعتمد عليها شيفرة الأحداث في البنى اللاحقة.

## 4.0.0-Preview.11-WASM.5

الفرع WASM، معرّف البنية **20023329**.

**إعلان المطوّر**

فُعّل الحدثان `OnBecameVisible` و`OnBecameInvisible`. أُضيفت الدالتان `LocalPlayer.GetPosition()` و`GetRotation()`.

## 4.0.0-Preview.11-WASM.6

**إعلان المطوّر**

أُصلح خلل كان يتلف بيانات خرائط الإضاءة في المشهد المستهدف عند بناء العوالم. **WASM:** أُضيف المكوّن الواصف للمشروع. قد تعمل هذه البنية على Linux، لكن ذلك لم يُختبر.

## 4.0.0-Preview.12-WASM.8

تخطّينا البنية 7 لأنها لم تُنشر علنًا بحسب الأرشيف.

**إعلان المطوّر**

**WASM:** أُصلح `CCKWasmProjectDescriptor`. أضفه إلى الكائن الجذري للمحتوى لتتمكن من تبديل وضع تنقيح الأخطاء، وفرض تضمين نصوص برمجية بعينها، وضبط رموز التصريف للمشروع، وتعيين مجلد مشروع خارجي. تتضمّن البنية إصلاحات إضافية لدعم Linux وخيارًا جديدًا باسم "Verbose Wasm Build".

## 4.0.0-Preview.12-WASM.9

**إعلان المطوّر**

**WASM:** أُعيد توليد ملفات الربط باستخدام النسخة المصحّحة من `WasmBinder`. حُدّث إصدار الوحدة.

## 4.0.0-Preview.12-WASM.10

الفرع NAK (مؤقت)، معرّف البنية **20249206**.

**إعلان المطوّر**

أُضيف `LocalPlayer.Get/SetVelocity` وخصائص `LocalPlayer.Get/Set` الخاصة بالموضع والدوران والسرعة.

أُصلح مولّد شيفرة الحفظ بالتسلسل. أصبحت مكوّنات `WasmBehaviour` المعرّفة داخل نطاقات أسماء تعمل، وأصبحت آلية الحفظ بالتسلسل تتعامل مع الخصائص التلقائية على مستوى المثيل. أُصلح أيضًا فشل بناء AssetBundle بسبب أنواع يتعذّر حفظها بالتسلسل في الصنف الظلّي المُولّد.

**[السياق]** نُشرت البنية مؤقتًا على فرع `NAK` بسبب خلل طرأ على إعدادات البناء في فرع WASM.

## 4.0.0-Preview.12-WASM.12

تخطّينا البنية 11.

**إعلان المطوّر**

أُضيف الحدثان `OnPortalCreated(Portal portal)` و`OnPortalDestroyed(Portal portal)`، وأُتيح ربط الأنواع `CustomRenderTexture` و`Texture2DArray` و`Texture3D`.

أُعيدت صياغة آلية تهيئة WasmBehaviour واستعادته من البيانات المحفوظة بالتسلسل واستدعاء دواله. **أصبحت هذه العمليات تعمل من دون استبطان** داخل الوحدة. إذا احتجت إلى الاستبطان، يمكنك تفعيل خيار `Enable Reflection` الجديد في المكوّن الواصف للمشروع.

## 4.0.0-Preview.12-WASM.13

الفرع WASM، معرّف البنية **20599241**.

**إعلان المطوّر**

أُصلح الحفظ بالتسلسل للنوعين `List<Object>` و`List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14

الفرع WASM، معرّف البنية **20599241** (أُعيد استخدامه).

**إعلان المطوّر**

**أُضيف نظام الأذونات.** توقّفت بعض الوظائف عمدًا، مثل `Instantiate` على العناصر القابلة للاستدعاء والشخصيات الافتراضية. حدث معظم الأعطال دون قصد لأن الأذونات الافتراضية لم تكن تلائم جميع عمليات الربط بعد.

أصبحت الاستثناءات الصادرة من عمليات الربط تُمرّر إلى البيئة الضيفة وتُطلَق فيها، فتظلّ الآلة الافتراضية قيد التشغيل. أُضيف الحفظ بالتسلسل للبنى بعد أن غاب عن التطبيق الأول. أُصلح أيضًا خلل في السمة `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15

**إعلان المطوّر**

أُصلح فشل الحفظ بالتسلسل للنوع `sbyte`. أصبحت البنية تستبعد افتراضيًا السمات المخصّصة لمحرّر Unity فقط (`ColorUsage` و`HideInInspector` و`Property` و`Space` و`Tooltip` و`Header`). يمكنك تضمينها في وحدة WASM باستخدام رمز التصريف `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16

الفرع WASM، معرّف البنية **20913710**.

**إعلان المطوّر**

أُضيف التعامل مع `WasmBehaviour` في `Instantiate` و`AddComponent` و`GetComponent`. أُصلحت مشكلة كانت تجعل `GetComponent` يعيد كائنًا من نوع فعلي يختلف عن نوع المكوّن الذي جلبه.

**أُضيفت واجهة `CVRInput` البرمجية.** أصبح لـ WASM وحدة إدخال خاصة به تتيح لنصوص العوالم ونصوص شخصيتك الافتراضية ضبط المدخلات. أُصلحت أيضًا مشكلة كانت تمنع `FileStorage` من إنشاء مجلدات العمل.

## 4.0.0-Preview.13-WASM.17

الفرع WASM، معرّف البنية **20940079**.

**إعلان المطوّر**

أُصلحت مشكلة كانت تمنع عمل مدخلات الواقع الافتراضي مع وحدة إدخال WASM. وأُصلح خلل كان يجعل `FileStorage` يعيد ملفًا بمؤشّر فارغ.

## 4.0.0-Preview.13-WASM.18

الفرع WASM، معرّف البنية **21097861**.

**إعلان المطوّر**

أُصلح ربط `GraphicsBuffer` اللازم لمظلّلات الحوسبة. أُضيف ربط `GeometryUtility` و`CVRCamera`. أُضيفت رموز التصريف لسياقات الشخصية الافتراضية والعنصر القابل للاستدعاء والعالم (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1

**إعلان المطوّر**

أُصلح تعارض تجميعة `Newtonsoft.Json` المرفقة مع CCK مع التجميعات الأخرى من `Newtonsoft.Json`.

## 4.0.0-Preview.16-WASM.18.1

**إعلان المطوّر**

أُصلح الرفع في إصدارات Unity 2022.

## 4.0.0-Preview.16-WASM.19

**إعلان المطوّر**

أُضيفت `Unity.Mathematics` إلى وحدة WASM. أُصلح خلل كانت تتعطّل بسببه الوحدة عند استخدام أنواع قابلة للحفظ بالتسلسل موزّعة على عدة تعريفات جزئية. أُصلحت أيضًا عدة مسارات في وقت التشغيل كانت تشترط تفعيل الاستبطان.

## 4.0.0-Preview.16-WASM.20

**إعلان المطوّر**

أُصلح خلل كان يمنع عمل مكوّنات التشغيل التي ترث من `WasmBehaviour` عبر صنف وسيط. وأصبح إصلاح العمل من دون استبطان يشمل `Object.Instantiate`.

## 4.0.0-Preview.16-WASM.20.1

**إعلان المطوّر**

أُصلح خلل كان يمنع عمل أحداث اللعبة.

## 4.0.0-Preview.16-WASM.20.2

**إعلان المطوّر**

أُصلح خلل كان يعطّل جميع أحداث `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21

**إعلان المطوّر**

أُعيدت صياغة آلية الحفظ بالتسلسل وأُضيف إطار اختبار لكشف أي أعطال تتسبب بها التغييرات اللاحقة. أُضيف الحفظ بالتسلسل لأحداث `UnityEvent` على مكوّنات `WasmBehaviour`. لا يمكنك استخدام هذه الأحداث **إلا داخل شيفرتك**. الغرض منها إعداد أصول Prefab يمكن لمن لا يستخدم WASM سحبها وإفلاتها وتوصيلها. أُصلحت دوال `GetComponent` التي لم يشملها إصلاح العمل من دون استبطان.

## 4.0.0-Preview.22-WASM.22

الفرع WASM، معرّف البنية **22346714**.

**إعلان المطوّر**

أُضيفت أحداث `ISerializableCallbackReceiver` ‏(OnBeforeSerialize / OnAfterDeserialize).

**أُضيفت واجهة `WorldPermissions` البرمجية.** استعلم عن الأذونات الحالية واطلب تغييرها مرة واحدة في كل جلسة. أُضيف حدث `OnWorldPermissionsChanged` إلى WasmBehaviour. **أصبح الوصول إلى `UserId` و`Username` يتطلّب إذن User Identity.** يخضع تخزين الملفات لأذونات File Storage وRead Raw Files وFile Storage Limit. انتقل مسار تخزين ملفات العالم إلى `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. أُضيفت واجهة World Permissions التي تجدها باختيار Permissions من قائمة World Details. يمكن للعوالم عرض طلب الأذونات مرة واحدة في كل جلسة عبر `WorldPermissions.RequestPermissions(...)`.

أصبح النظام يتعامل مع اللاعبين على الشبكة باستخدام معرّف عميل DarkRift بدلًا من قيمة تجزئة GUID للاعب. أُعيد بناء إدارة المراجع في نظام التحقّق من صلاحية الوصول في WASM. **انتقلت آلية تقييد تنفيذ الآلة الافتراضية من رصيد الوقود في Wasmtime إلى المقاطعة باستخدام عدّاد الحِقب** لتحسين الأداء. وأُعيد تنظيم الحفظ بالتسلسل لتبسيط تطبيقه والتخلّص من الثوابت الرقمية غير المسمّاة.

## 4.0.0-Preview.27-WASM.23

الفرع `feature_wasm`، معرّف البنية **22724834**.

**إعلان المطوّر**

أُتيحت للعوالم ثلاث دوال جديدة في واجهة **Prop**، وهي `SetCollisionExcludeLayers(LayerMask mask)` و`GetCollisionExcludeLayers()` و`ResetCollisionExcludeLayers()`. أُعدّت الدوال نفسها للشخصيات الافتراضية، لكن ربطها لم يكن يعمل بعد.

## 4.0.0-Preview.27-WASM.24

الفرع `feature_wasm`، معرّف البنية **22727107**.

**إعلان المطوّر**

أُضيفت **واجهة `WasmUtils` البرمجية**.

| التوقيع |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

يعرض سجل Unity اسم صنف الربط عند صدور استثناء من إحدى الدوال المربوطة، فلا تحتاج إلى إحاطة كل استدعاء من البيئة الضيفة بمعالجة try/catch.

## 4.0.0-Preview.27-WASM.25

الفرع `feature_wasm`، معرّف البنية **22791065**.

**إعلان المطوّر**

أُضيفت الدوال الآتية إلى **LocalPlayer** لاستخدامها في العوالم فقط.

| العضو | ملاحظات |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | تستدعي `Physics.IgnoreCollision` على جميع مكوّنات Collider الخاصة باللاعب. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | يُخفي نظام إخفاء الرأس رأس اللاعب المحلي عند إطلاق حدث `OnPreCull` على الكاميرا التي تمرّرها. |
| `Respawn()` | لا توجد ملاحظات. |

تضيف واجهة **WorldSettings** الجديدة، المخصّصة للعوالم فقط، الدالتين `SetPropVisibility(bool)` و`SetPlayerVisibility(bool)`. لهما أثر `CVRWorld.SetPlayerPropVisibility` و`SetPlayerRemotePlayerVisibility` نفسه على الترتيب. أُزيل التنفيذان الصوريان غير المستخدمين `CanUseFileStorage` و`RequestUseFileStorage` من `FileStorage`.

**[مؤكّد]** يخلو التعريف الوسيط الحالي لـ `FileStorage` في CCK من الدالتين المساعدتين `CanUseFileStorage` و`RequestUseFileStorage`. استدعِ `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` وتحقّق من `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` في `OnWorldPermissionsChanged` قبل استخدام تخزين الملفات.

## 4.0.0-Preview.27-WASM.26

الفرع `feature_wasm`، معرّف البنية **22792582**.

**إعلان المطوّر**

| الواجهة البرمجية | العضو | ملاحظات |
| --- | --- | --- |
| **LocalPlayer** (للعوالم فقط) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | أكثر كفاءة وأسهل توقّعًا من استدعاء `SetPosition` و`SetRotation` تباعًا. اضبط `updateGround = true` لإعادة حساب ارتباط اللاعب بالأرض أو المنصّة. |
| **LocalPlayer** (للعوالم فقط) | `SignalDiscontinuity()` | استدعِ هذه الدالة بعد نقل اللاعب. تتخطّى ديناميكيات الشخصية الافتراضية والاستيفاء لدى العملاء البعيدين الحركة بين الموضعين، فيظهر الانتقال لحظيًا لك وللآخرين. |
| **Networking** | `long GetServerStartTime()` | الطابع الزمني بنظام Unix لوقت بدء الخادم (مللي ثانية). |
| **Networking** | `long GetServerUptime()` | مدة تشغيل الخادم (مللي ثانية). |

## 4.0.0-Preview.27-WASM.27

الفرع `feature_wasm`، معرّف البنية **22810120**.

> *«تتضمّن هذه البنية عدة تغييرات تكسر التوافق مع الواجهات البرمجية الحالية. كما ذكرنا سابقًا، ما زلنا في أول مراحل التصميم والتطوير، لذا ستتكرّر هذه التغييرات كثيرًا. عندما تتغيّر الواجهات، ستحتاج غالبًا إلى تعديل شيفرتك وإعادة تصريفها.»*

**تغيير يكسر التوافق: أصبحت الخصائص دوالًا بصيغة `Get*()`.** ذكر الفريق أن الهدف هو إظهار تكلفة تهيئة البيانات لنقلها بين البيئات. تقتصر هذه القاعدة على الواجهات التي يقدّمها CVR، وتبقى واجهات UnityEngine والمكتبات على حالها. يناقش الفريق أيضًا إضافة اللاحقة `Api` إلى أسماء جميع واجهات CVR، مثل `PlayerApi` و`AvatarApi` و`PropApi` و`PortalApi` و`CloneApi`، لتفادي تعارض الأسماء مع `UnityEngine.Avatar` والمكوّن `CVRAvatar`.

**إعادة تنظيم Prop**

| السابق | الجديد |
| --- | --- |
| الخاصية `Spawner` | `GetSpawner()` |
| الخاصية `RootObject` | `GetRootObject()` |
| الخاصية `RootTransform` | `GetRootTransform()` |
| الخاصية `Name` | `GetName()` |
| الخاصية `ContentId` | `GetContentId()` |

**إعادة تنظيم Player**

| السابق | الجديد |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**إعادة تنظيم Avatar**

| السابق | الجديد |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

أُضيفت أيضًا إلى **Avatar** الدوال `SetCollisionExcludeLayers(LayerMask)` و`GetCollisionExcludeLayers()` و`ResetCollisionExcludeLayers()`.

أصبحت واجهة `CVR.Avatar` البرمجية وعمليات الربط الخاصة بها تعمل (مثلًا `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`). أُصلحت فحوص دورة الحياة التي تعطّلت بعد إعادة تنظيم المراجع في نظام التحقّق من صلاحية الوصول. **رُفع شرط إذن العالم User Identity عن `Username`.** يمكنك استدعاء `GetUsername()` دون إذن `AccessUserIdentity`، بينما لا تزال `GetUserId()` تتطلّبه. أُصلح أيضًا خلل كانت بسببه استثناءات ربط Avatar وProp وPlayer لا تُمرّر بين البيئات، وأصبح سجل أخطاء الربط يعرض اسم صنف الربط عند صدور استثناء منه.
