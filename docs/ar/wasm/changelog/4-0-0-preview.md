---
title: النسخ التجريبية من الإصدار 4.0.0
description: نسخ CCK التجريبية الداعمة لـ WASM، من 4.0.0 Preview.11.WASM.1 إلى Preview.27-WASM.27.
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

يوثّق هذا السجلّ النسخ التجريبية التي خضعت للاختبار المغلق، منذ أول نسخة تضمّ WASM حتى آخر نسخة من سلسلة `Preview.27`، وترد أحدث النسخ في أسفل الصفحة.

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

هذه أول نسخة أُتيحت لمجموعة الاختبار المغلق لـ WASM.

**إعلان المطوّر**

أُضيف مكوّن `CVRDataStore` لمطوّري التعديلات وحدهم، من دون ربطه بأي وظيفة. وشملت الإضافات `TimeSinceAFK` في `CVRParameterStream` و`DisplayGroupDetailPage` في `CVRInteractable`. وصارت لوحة البناء تعرض معاينة بانورامية، وأُعيد تصميم آلية الالتقاط للبوابات بما يلائم صورها البانورامية الجديدة التي تتضمّن بيانات العمق. أما التحقّق من استهلاك ذاكرة الفيديو (VRAM)، فتتخطّاه عملية البناء في العوالم.

أُصلحت آلية التصحيح التلقائي لتعارض معرّفات الشبكة في `CVRInteractable`، وعُدّل إجراء الرفع فأصبح الخادم يبيّن حالة كل ملف على حدة، وأُضيفت نقطة وصول جديدة للرفع تدعم تحديث المتغيّرات والرفع الجزئي. وجرت إعادة تنظيم وضع الاختبار بحيث يُعالَج المحتوى قبل أحداث دورة الحياة، كما أُصلح خلل في موائم LTCGI ظهر مع أحدث إصدار منه.

**تغييرات WASM**

أُصلح الاختبار في Play Mode، وأصبح في وسع `CVRInteractable` استدعاء دوال WASM. ويجري الاستدعاء عبر `TriggerScriptEvent` على مكوّن `WasmBehaviour` وتمرير اسم الدالة، بشرط أن تحمل الدالة السمة `[ExternallyVisible]`. وصارت عملية تنزيل وحدة WASM وفكّها تتمّ تلقائيًا في `%APPDATA%`، وتغيّر المجلد في الإصدارات اللاحقة إلى `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`.

**[مؤكّد]** تضمّ النسخة Wasmtime 22.0.0 ‏(`Packages/Wasmtime.22.0.0/`)، مع مكتبات أصلية لمنصات Windows وLinux وmacOS-x64 وmacOS-arm64.

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**إعلان المطوّر**

كان إلغاء تحميل المشاهد الأصلية يمنع اختبار العوالم محليًا أو في Play Mode، وقد أُصلح هذا الخلل. وفي WASM، أُضيف عنصر قائمة من نوع `MenuItem` لإنشاء مكوّن `WasmBehaviour` انطلاقًا من قالب أساسي.

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**إعلان المطوّر**

أتاح تحديث وحدة WASM استخدام Interactable على النحو المقصود.

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

الفرع WASM، ومعرّف النسخة **20022802**.

**إعلان المطوّر**

تأجّل تشغيل `EnvConfig` تفاديًا لانهيار المحرّر إذا تبدّلت منصة البناء المستهدفة أثناء بدء تشغيله. وفي WASM، تضمّنت النسخة إصلاحًا قد يعالج خلل تهيئة WASM عند بناء العوالم، سواءً للاختبار المحلي أم للرفع المعتاد.

**[مؤكّد]** عادت تهيئة `WasmScriptingBridge` إلى العمل، وتشير إليها شيفرة الأحداث في النسخ اللاحقة.

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

الفرع WASM، ومعرّف النسخة **20023329**.

**إعلان المطوّر**

وُصّل الحدثان `OnBecameVisible` و`OnBecameInvisible`، وأُضيفت الدالتان `LocalPlayer.GetPosition()` و`GetRotation()`.

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**إعلان المطوّر**

أُصلح خلل كان يؤدّي إلى تلف بيانات خرائط الإضاءة في المشهد المستهدف عند بناء العوالم. وفي WASM، أُضيف المكوّن الواصف للمشروع، وقد تعمل النسخة على Linux، لكن ذلك لم يُختبر.

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

يتجاوز هذا السجلّ النسخة 7، إذ يفيد الأرشيف بأنها لم تُنشر علنًا.

**إعلان المطوّر**

في WASM، أُصلح مكوّن `CCKWasmProjectDescriptor`، وتتيح إضافته إلى الكائن الجذري للمحتوى تبديل وضع تنقيح الأخطاء، وفرض تضمين نصوص برمجية محدّدة، وتعيين رموز التصريف للمشروع، وتحديد مجلد مشروع خارجي. وشملت النسخة إصلاحات أخرى لدعم Linux، إلى جانب خيار جديد باسم «Verbose Wasm Build».

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**إعلان المطوّر**

في WASM، أُعيد توليد ملفات الربط بعد إصلاح `WasmBinder`، وحُدّث إصدار الوحدة.

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

الفرع NAK (مؤقت)، ومعرّف النسخة **20249206**.

**إعلان المطوّر**

شملت الإضافات `LocalPlayer.Get/SetVelocity` وخصائص `LocalPlayer.Get/Set` للموضع والدوران والسرعة.

بعد إصلاح مولّد شيفرة التسلسل، أصبح يدعم مكوّنات `WasmBehaviour` المعرّفة ضمن نطاقات أسماء، وأصبح بإمكان آلية التسلسل التعامل مع الخصائص التلقائية للمثيلات. وأُصلح أيضًا خلل في بناء AssetBundle كان سببه وجود أنواع يتعذّر تسلسلها في الصنف الظلّي المُولَّد.

**[السياق]** نُشرت هذه النسخة مؤقتًا على فرع `NAK` بعد أن طرأ خلل على إعدادات البناء في فرع WASM.

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

لا يتضمّن هذا السجلّ النسخة 11.

**إعلان المطوّر**

أُضيف الحدثان `OnPortalCreated(Portal portal)` و`OnPortalDestroyed(Portal portal)`، ورُبطت الأنواع `CustomRenderTexture` و`Texture2DArray` و`Texture3D`.

تغيّرت آلية تهيئة مكوّنات WasmBehaviour واستعادتها من البيانات المتسلسلة واستدعاء دوالها، **فلم تعد الوحدة تحتاج إلى الاستبطان لتنفيذ هذه العمليات**. وعند الحاجة إليه، يمكن تفعيل خيار `Enable Reflection` الجديد في المكوّن الواصف للمشروع.

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

الفرع WASM، ومعرّف النسخة **20599241**.

**إعلان المطوّر**

صُحّح تسلسل القوائم من النوعين `List<Object>` و`List<WasmBehaviour>`.

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

الفرع WASM، ومعرّف النسخة **20599241** (أُعيد استخدامه).

**إعلان المطوّر**

**إضافة نظام الأذونات.** أدّت القيود الجديدة عمدًا إلى تعطيل بعض الوظائف القائمة، ومنها `Instantiate` في العناصر القابلة للاستدعاء والأفاتارات. أما معظم حالات التعطّل فكانت غير مقصودة، إذ لم تكن الأذونات الافتراضية ملائمة لجميع الدوال المربوطة بعد.

صارت الاستثناءات التي تطرحها الدوال المربوطة تُمرَّر إلى البيئة الضيفة وتُطرح فيها، فتظلّ الآلة الافتراضية قيد التشغيل. وأُضيف دعم تسلسل البنى، الذي سقط سهوًا من التطبيق الأول، وأُصلح خلل في عمل السمة `[SerializeField]`.

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**إعلان المطوّر**

أُصلح خلل كان يمنع تسلسل القيم من النوع `sbyte`. أما السمات المخصّصة لمحرّر Unity، وهي `ColorUsage` و`HideInInspector` و`Property` و`Space` و`Tooltip` و`Header`، فصار تضمينها في وحدة WASM المبنية مشروطًا بتعريف رمز التصريف `UNITY_EDITOR_ATTRIBUTES`.

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

الفرع WASM، ومعرّف النسخة **20913710**.

**إعلان المطوّر**

أصبح دعم `WasmBehaviour` يشمل الدوال `Instantiate` و`AddComponent` و`GetComponent`. وأُصلحت الدالة `GetComponent` بحيث تعيد كائنًا يطابق نوعه الفعلي نوع المكوّن الذي عثرت عليه.

**إضافة واجهة `CVRInput` البرمجية.** بات لـ WASM وحدة إدخال خاصة به، تتيح للنصوص البرمجية في العوالم وفي الأفاتار المحلي ضبط المدخلات. وأُصلح خلل كان يمنع `FileStorage` من إنشاء مجلدات العمل.

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

الفرع WASM، ومعرّف النسخة **20940079**.

**إعلان المطوّر**

صُحّح التعامل مع مدخلات الواقع الافتراضي في وحدة إدخال WASM، وأُصلح خلل كان يجعل `FileStorage` يعيد ملفًا بمؤشّر فارغ.

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

الفرع WASM، ومعرّف النسخة **21097861**.

**إعلان المطوّر**

صُحّح ربط `GraphicsBuffer`، الذي تحتاج إليه مظلّلات الحوسبة، وأُضيف ربط `GeometryUtility` و`CVRCamera`، إلى جانب رموز التصريف لسياقات تشغيل الأفاتار والعنصر القابل للاستدعاء والعالم (`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`).

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**إعلان المطوّر**

أُزيل التعارض بين تجميعة `Newtonsoft.Json` المرفقة مع CCK وتجميعات `Newtonsoft.Json` الأخرى.

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**إعلان المطوّر**

عولج خلل في رفع المحتوى عند استخدام أحد إصدارات Unity 2022.

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**إعلان المطوّر**

أُضيفت تجميعة `Unity.Mathematics` إلى وحدة WASM، وأُصلح خلل كان يعطّل الوحدة إذا عرّفت الشيفرة نوعًا قابلًا للتسلسل في أكثر من تعريف جزئي. وزال أيضًا اشتراط تفعيل الاستبطان في عدّة مسارات للتنفيذ وقت التشغيل.

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**إعلان المطوّر**

أصبحت مكوّنات التشغيل تعمل إذا ورثت من `WasmBehaviour` عبر صنف وسيط، وشمل إصلاح العمل من دون استبطان الدالة `Object.Instantiate` أيضًا.

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**إعلان المطوّر**

عولج الخلل الذي كان يمنع عمل أحداث اللعبة.

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**إعلان المطوّر**

أُصلح الخلل الذي عطّل جميع أحداث `WasmBehaviour`.

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**إعلان المطوّر**

أُعيد تصميم آلية التسلسل، ووُضع إطار للاختبارات يكشف الأعطال التي قد تُحدثها التغييرات اللاحقة. وأصبح تسلسل أحداث `UnityEvent` ممكنًا على مكوّنات `WasmBehaviour`، على أن يقتصر استخدامها **على الشيفرة التي يكتبها منشئ المحتوى نفسه**. والغرض منها إعداد أصول من نوع Prefab يمكن لمن لا يستخدم WASM إضافتها بالسحب والإفلات وتوصيل أحداثها. كما شمل إصلاح العمل من دون استبطان دوال `GetComponent` التي لم تستفد منه من قبل.

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

الفرع WASM، ومعرّف النسخة **22346714**.

**إعلان المطوّر**

أُضيف حدثا `ISerializableCallbackReceiver`، وهما OnBeforeSerialize وOnAfterDeserialize.

**إضافة واجهة `WorldPermissions` البرمجية.** تتيح الواجهة الاستعلام عن الأذونات الحالية وطلب تعديلها مرة واحدة في كل جلسة، وأُضيف إلى WasmBehaviour الحدث `OnWorldPermissionsChanged`. **أصبح إذن User Identity شرطًا للوصول إلى `UserId` و`Username`.** ويخضع تخزين الملفات لأذونات File Storage وRead Raw Files وFile Storage Limit، كما انتقل مسار تخزين ملفات العالم إلى `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage`. وأُضيفت واجهة World Permissions، التي تُفتح باختيار Permissions من قائمة World Details. ويمكن للعوالم إظهار طلب الأذونات مرة واحدة في كل جلسة عبر `WorldPermissions.RequestPermissions(...)`.

أصبح النظام يميّز اللاعبين على الشبكة بمعرّف عميل DarkRift عوضًا عن قيمة تجزئة GUID الخاص باللاعب، وأُعيد بناء آلية إدارة المراجع في نظام التحقّق من صلاحية الوصول في WASM. **وتحسّن أداء تقييد تنفيذ الآلة الافتراضية بالانتقال من رصيد الوقود في Wasmtime إلى المقاطعة باستخدام عدّاد الحِقب.** وأُعيد تنظيم التسلسل لتبسيط تنفيذه والاستغناء عن الثوابت الرقمية غير المسمّاة.

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

الفرع `feature_wasm`، ومعرّف النسخة **22724834**.

**إعلان المطوّر**

أصبح بإمكان العوالم استخدام ثلاث دوال جديدة من واجهة **Prop**، هي `SetCollisionExcludeLayers(LayerMask mask)` و`GetCollisionExcludeLayers()` و`ResetCollisionExcludeLayers()`. وجُهّزت الدوال نفسها للأفاتارات، لكنّ ربطها لم يكن يعمل كما ينبغي بعد.

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

الفرع `feature_wasm`، ومعرّف النسخة **22727107**.

**إعلان المطوّر**

**واجهة `WasmUtils` البرمجية الجديدة.**

| التوقيع |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

حين تطرح إحدى الدوال المربوطة استثناءً، يسجّل Unity اسم صنف الربط، فتنتفي الحاجة إلى إحاطة كل استدعاء من البيئة الضيفة بمعالجة try/catch.

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

الفرع `feature_wasm`، ومعرّف النسخة **22791065**.

**إعلان المطوّر**

تضمّ واجهة **LocalPlayer** الدوال الآتية، ويقتصر استخدامها على العوالم.

| العضو | ملاحظات |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | تستدعي `Physics.IgnoreCollision` على جميع مكوّنات Collider الخاصة باللاعب. |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | يُخفي نظام إخفاء الرأس رأس اللاعب المحلي عند إطلاق حدث `OnPreCull` على الكاميرا التي تمرّرها. |
| `Respawn()` | لا توجد ملاحظات. |

أضافت واجهة **WorldSettings** الجديدة، المخصّصة للعوالم فقط، الدالتين `SetPropVisibility(bool)` و`SetPlayerVisibility(bool)`، وتؤدّيان وظيفة `CVRWorld.SetPlayerPropVisibility` و`SetPlayerRemotePlayerVisibility` على الترتيب. وأُزيل التنفيذان الصوريان غير المستخدمين `CanUseFileStorage` و`RequestUseFileStorage` من `FileStorage`.

**[مؤكّد]** يخلو التعريف الوسيط الحالي لـ `FileStorage` في CCK من الدالتين المساعدتين `CanUseFileStorage` و`RequestUseFileStorage`. ولطلب إذن تخزين الملفات، يُستدعى `WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })`، ويتوقّف استخدام التخزين على قيمة `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` التي تُفحَص في `OnWorldPermissionsChanged`.

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

الفرع `feature_wasm`، ومعرّف النسخة **22792582**.

**إعلان المطوّر**

| الواجهة البرمجية | العضو | ملاحظات |
| --- | --- | --- |
| **LocalPlayer** (للعوالم فقط) | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | أكثر كفاءة وأسهل توقّعًا من استدعاء `SetPosition` و`SetRotation` تباعًا. اضبط `updateGround = true` لإعادة حساب ارتباط اللاعب بالأرض أو المنصّة. |
| **LocalPlayer** (للعوالم فقط) | `SignalDiscontinuity()` | استدعِ هذه الدالة بعد نقل اللاعب. تتخطّى ديناميكيات الشخصية الافتراضية والاستيفاء لدى العملاء البعيدين الحركة بين الموضعين، فيظهر الانتقال لحظيًا لك وللآخرين. |
| **Networking** | `long GetServerStartTime()` | الطابع الزمني بنظام Unix لوقت بدء الخادم (مللي ثانية). |
| **Networking** | `long GetServerUptime()` | مدة تشغيل الخادم (مللي ثانية). |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

الفرع `feature_wasm`، ومعرّف النسخة **22810120**.

> *«تتضمّن هذه النسخة تغييرات عديدة تكسر التوافق مع الواجهات البرمجية الحالية. وكما ذكرنا من قبل، ما زلنا في المراحل الأولى من التصميم والتطوير، لذا ستتكرّر تغييرات من هذا النوع، وسيستلزم تغيّر الواجهات عادةً إجراء تعديلات على الشيفرة وإعادة تصريفها.»*

**استبدال الخصائص بدوالّ من صيغة `Get*()` يكسر التوافق.** أوضح الفريق أن الغرض من ذلك هو إظهار تكلفة تهيئة البيانات لنقلها بين البيئات، وأن هذه القاعدة تقتصر على واجهات CVR البرمجية، من دون أن تشمل واجهات UnityEngine أو المكتبات. ويناقش الفريق تغييرًا آخر يتمثّل في إضافة اللاحقة `Api` إلى أسماء جميع واجهات CVR، مثل `PlayerApi` و`AvatarApi` و`PropApi` و`PortalApi` و`CloneApi`، لتفادي تعارض الأسماء مع `UnityEngine.Avatar` ومكوّن `CVRAvatar`.

**التغييرات في واجهة Prop**

| السابق | الجديد |
| --- | --- |
| الخاصية `Spawner` | `GetSpawner()` |
| الخاصية `RootObject` | `GetRootObject()` |
| الخاصية `RootTransform` | `GetRootTransform()` |
| الخاصية `Name` | `GetName()` |
| الخاصية `ContentId` | `GetContentId()` |

**التغييرات في واجهة Player**

| السابق | الجديد |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**التغييرات في واجهة Avatar**

| السابق | الجديد |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

شملت الإضافات إلى **Avatar** أيضًا الدوال `SetCollisionExcludeLayers(LayerMask)` و`GetCollisionExcludeLayers()` و`ResetCollisionExcludeLayers()`.

أصبحت واجهة `CVR.Avatar` البرمجية والربط الخاص بها يعملان، كما في `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();`. وأُصلحت فحوص دورة الحياة التي تعطّلت بعد إعادة تنظيم إدارة المراجع في نظام التحقّق من صلاحية الوصول. **ولم يعد الوصول إلى `Username` مشروطًا بإذن العالم User Identity.** يمكن الآن استدعاء `GetUsername()` من دون إذن `AccessUserIdentity`، فيما لا تزال `GetUserId()` تتطلّبه. كذلك أُصلحت آلية تمرير الاستثناءات بين البيئات لربط Avatar وProp وPlayer، وعُدّل تسجيل أخطاء الربط ليبيّن اسم صنف الربط عند طرح استثناء منه.
