---
title: "كتابة نصوص WASM بمساعدة الذكاء الاصطناعي"
description: "قواعد البيئة المعزولة وتعليمات نظام وقائمة تحقّق لتوجيه Claude أو Gemini أو ChatGPT أو نموذج محلي لكتابة نصوص WASM تُصرّف وتعمل في ChilloutVR."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

يمكن لمساعدي الذكاء الاصطناعي كتابة نصوص WASM لـ CVR، بشرط معرفة ما تسمح به البيئة المعزولة قبل البدء. يُزوَّد المساعد بتعليمات النظام أدناه وبالمرجع المختصر لواجهات CVR الخاصة، ثم تُراجع الشيفرة التي ينتجها وفق قائمة التحقّق قرب نهاية الصفحة. وتعود معظم أعطال النصوص التي تكتبها هذه الأدوات إلى أسباب متكرّرة، منها غياب `[ExternallyVisible]`، أو اتّباع أساليب مألوفة في VRChat، أو استخدام استدعاءات تقتصر على العوالم في نصوص العناصر القابلة للاستدعاء أو الأفاتارات.

تُكتب نصوص WASM في CVR بلغة C# وتُصرَّف مسبقًا إلى وحدة WebAssembly تشغّلها اللعبة في بيئة معزولة. وتقتصر الواجهة البرمجية المتاحة للنص على مجموعة صغيرة ومحدّدة من الأعضاء. لكن مساعدي الذكاء الاصطناعي يفترضون توفّر مكتبة .NET وواجهات Unity بكاملها، فيكتبون شيفرة تُصرَّف في مشروع C# عادي لكن يفشل بناؤها باستخدام CCK، أو لا تُحدث أثرًا وقت التشغيل من دون ظهور خطأ.

## مراجع Markdown للمساعد [#give-the-assistant-the-raw-pages]

غالبًا ما تعيد أدوات جلب صفحات الويب ملخّصًا لمحتوى الصفحة المعروضة وتحذف منه كتل الشيفرة. لذلك يُفضَّل إمداد المساعد بنسخ Markdown، وذلك بإضافة `.md` إلى عنوان أي صفحة (مثل https://cvr.wiki/wasm/api/cvr-input.md )، أو تزويده بالعنوانين https://cvr.wiki/wasm/llms-full.txt وhttps://cvr.wiki/wasm/api/llms-full.txt لأقسام كاملة، وبالعنوان https://cvr.wiki/llms.txt لفهرس الصفحات. ولبرمجة عنصر قابل للاستدعاء، يقدّم [دليل برمجة العناصر القابلة للاستدعاء](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) أقصر مرجع دقيق يبيّن الأعضاء المتاحة من Physics وCamera وInput وواجهات CVR، مع طريقة صالحة لفحص الإصابة بشعاع.

## تعليمات النظام قبل كتابة الشيفرة [#what-the-ai-must-understand-before-it-writes-a-line]

يُلصق النص التالي في موضع تعليمات النظام، سواء في تعليمات المشروع في Claude، أو سياق Gem في Gemini، أو إعداد Custom Instructions في ChatGPT، أو سطر `SYSTEM` في ملف Modelfile في Ollama.

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable Method Call actions) MUST be public,
   take no argument or one int/float/string/bool/Object, AND carry the
   [ExternallyVisible] attribute. Without it the call rewires to
   TriggerScriptEvent("X") at build time, but the script has no entry
   for the name and the call silently does nothing. Animation events
   cannot call a script: the game strips all but a few built-in ones.
   Name the event CustomTrigger and put a CVRInteractable on the
   Animator's object with an On Custom Trigger action doing a Method
   Call instead.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are found by their names and do NOT need
   [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (FileStorage, WorldPermissions, BufferWriter,
     BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player,
     Avatar, Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - Networking and SendType are in CVR in the game but in WasmScripting
     in the CCK copy Unity compiles against: always add both
     `using CVR;` and `using WasmScripting;` and never write either
     namespace out.
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
   StartCoroutine, Invoke, InvokeRepeating and the WaitFor* types are
   not in the build either; run timers from Update.
   UnityEngine.Input works only in world scripts; prefer CVRInput.
7. State sync between clients is byte-oriented via Networking.SendMessage
   + Networking.OnReceiveMessage. Pack with BufferWriter, unpack with
   BufferReader, and dispatch by a leading byte tag. There is NO automatic
   field sync. A single message must stay under 8113 bytes.
   Networking.GetInstanceOwner() is a placeholder in the current game
   build and returns no real player, so never use it (or
   OnInstanceOwnerChange) to pick an authority. Every client picks the
   player with the lowest GetNetworkId() from Player.GetAllPlayers()
   instead; ids match on every client but the list order does not, so
   never assign roles by list position. In a prop the spawner
   (WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self) is the
   authority.
8. Private fields set in the inspector need [SerializeField], as in
   Unity. [WasmSerialized] on a private field is not shown in the
   inspector; it only carries the value the field holds in the editor
   at build time. Neither attribute is a save system, and neither is
   needed for runtime state between callbacks; use plain fields for
   that, and FileStorage (worlds only) to keep data between visits.
9. Worlds get the full API. Props and avatars get a smaller set of
   calls: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object that is not real); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. AddComponent<T>() with one of your
   own WasmBehaviour classes throws in every content type in the current
   game build (it only works in the CCK's test mode in Unity), so put
   that script on its object in Unity, unticked, and set enabled = true
   instead. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. The game
   also checks what each call may touch: you may only modify objects
   inside your own world, prop or avatar. Avatars: the current game build
   gives avatar scripts no owner, so almost every Unity call throws
   there, including transform.position, SetActive and GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
   Catch Exception and read e.GetBaseException().Message. Never catch a
   specific type: Release builds turn every game error into
   WasmRemoteException, Debug builds wrap every exception,
   WasmRemoteException is missing from the CCK copy Unity compiles
   against, and catch (WasmAccessDeniedException) does not compile in
   the WASM build.
10. Authoritative documentation: https://cvr.wiki/wasm
    — fetch and read pages from there before answering API questions.
11. Most of the API is plain UnityEngine; defer to standard Unity
    documentation for those types (Camera, Mesh, NavMeshAgent, etc.).
    Only the CVR-specific surface listed in
    https://cvr.wiki/wasm/ai-assisted-authoring#cvr-specific-binding-surface-snapshot
    needs special treatment. Write the Unity 2022 member names the CCK
    module offers (Rigidbody.velocity, drag, angularDrag, PhysicMaterial,
    TMP_Text.enableWordWrapping); the game maps them to the Unity 6
    members. Unity 6 names such as linearVelocity, linearDamping or
    PhysicsMaterial do not compile.
12. Fetch pages as Markdown by adding .md to the address, for example
    https://cvr.wiki/wasm/prop-scripting.md. Rendered pages may come back
    summarized without code blocks.
13. Props: UnityEngine.Input is not bound (always 0/false) and OnMouse*
    events are never sent. Read clicks from CVRInput (InteractRight is the
    left mouse button or right trigger, GripRight the right mouse button or
    right grip). Aim with Camera.main, falling back to
    LocalPlayer.PlayerObject.GetViewPoint(). Gate input on
    WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self.
14. Unity compiles every script too, against the CCK's own copy of the
    API and without the WASM build's implicit usings, so write out
    `using System;`, `using System.Linq;` and the rest. CVR.CVRUtils
    (CrashVM) exists only in the WASM build; keep it inside
    #if CVR_SCRIPTING_ENVIRONMENT.
15. Testing: Unity's Play Mode treats every object as the script's own
    and every script as the owner, so access errors, avatar throws and
    the AddComponent failure never show there; test in the game. In the
    current game build Build & Test does not spawn props (the HUD shows
    "Loading local test prop" and nothing appears), so a prop must be
    uploaded and spawned. Build & Test content exists only on the user's
    own client and a test world runs offline, so networking and
    owner-only code need uploaded content and a second client.

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK type that
backs every API call you produce.

If you can reach cvr.wiki (the validate_script tool on the MCP server at
https://cvr.wiki/api/mcp, or POST https://cvr.wiki/api/validate), check the
script with target set to world, prop or avatar, fix every error and check
again. If you cannot reach it (many AI sandboxes block outside sites), do
not keep retrying: give the user the script and ask them to paste it into
https://cvr.wiki/wasm/validator and send you any errors it shows. Tell the
user which content types the script is meant to work in. When the user says it compiles but does
not work in game, ask for Player.log (or Player-prev.log if they restarted)
and follow https://cvr.wiki/wasm/errors-and-debugging.md to read it.
```

## مرجع مختصر للواجهات البرمجية الخاصة بـ CVR (لقطة مرجعية) [#cvr-specific-binding-surface-snapshot]

> تخصّ هذه اللقطة CCK 4.0.3-Preview.2-WASM (وحدة WASM بالإصدار 0.0.86)، لذا يلزم التحقّق منها بعد كل إصدار جديد من CCK. وتُسرد واجهة Unity في صفحة [الواجهات المتاحة](/wasm/api/bindings-surface/) مع تمييز الأنواع التي تقتصر على العوالم.

تنتمي معظم الواجهة البرمجية إلى Unity. وتعمل الأنواع Camera وMesh وAnimator وNavMeshAgent وRectTransform وAudioSource وMaterial وTexture2D وغيرها وفق ما يرد في توثيق Unity، باستثناء أن الأعضاء التي تقتصر على العوالم لا تُحدث أثرًا في العناصر القابلة للاستدعاء أو الأفاتارات. أضاف CVR الأصناف الواردة أدناه، ولذلك لا يرد ذكرها في توثيق Unity. وفيما عداها، يعتمد مساعد الذكاء الاصطناعي على توثيق Unity. يكفي كل جدول للتعرّف على العضو ووسائطه والقيمة التي يعيدها. وتشرح الصفحات المخصّصة لكل واجهة التفاصيل، لذا يُستحسن تزويد المساعد بروابطها قبل كتابة شيفرة معقّدة.

### نطاق الأسماء `WasmScripting`: صنف التشغيل الأساسي وخدمات بيئة التشغيل [#wasmscripting-namespace-base-behaviour-and-runtime-services]

ترث النصوص البرمجية من الصنف الأساسي `WasmBehaviour`.

| العضو | التوقيع | ملاحظات |
|---|---|---|
| `[ExternallyVisible]` (سمة للدوال) | لا يوجد | تلزم لكل دالة عامة يستهدفها حدث دائم من Unity أو يستهدفها `TriggerScriptEvent`. ولا يُحدث الاستدعاء أثرًا في غيابها. |
| `[WasmSerialized]` (سمة للحقول) | لا يوجد | تنقل قيمة الحقل الخاص من المحرّر إلى النسخة المبنية من دون إظهاره في لوحة Inspector. وتُستخدم `[SerializeField]` للحقول التي تُضبط فيها. ولا تُستخدم السمة لحفظ البيانات بين الجلسات أو لحفظ حالة وقت التشغيل. |

يُستخدم `BufferWriter` (صنف ينفّذ `IDisposable`) و`BufferReader` (بنية من نوع `ref struct`) لتعبئة بايتات الرسائل وفكّها. والمرجع الكامل هو صفحة [BufferReader وBufferWriter](/wasm/api/buffer-reader-writer/).

| العضو | التوقيع |
|---|---|
| مُنشئ `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`، `(T? value)`، `(ReadOnlySpan<T> value)`، `(T[] value)` بشرط `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`، `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| مُنشئ `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`، `(out T? value)`، `(out ReadOnlySpan<T> value)`، `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`، `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

تقتصر واجهة `FileStorage` على العوالم، وتعمل على نحو يشبه مخزن المفاتيح والقيم، وتخضع للإذن `WorldPermissions.FileStorageApiAllowed`. تُحفظ الملفات في `ChilloutVR/WorldData/<worldId>/LocalStorage/` ضمن مجلد بيانات التطبيقات المحلية. وفي نسخة اللعبة الحالية يتطلّب إنشاء ملف أيضًا الإذن `FileStorageReadRawFiles`، ويطرح `ReadFile` استثناءً عند تمرير اسم ملف غير موجود، ويُلحق `WriteFile` البيانات بنهاية الملف بأكمله عند تمرير إزاحة أكبر من 0. وتشرح صفحة [تخزين الملفات](/wasm/file-storage/) التفاصيل.

| العضو | التوقيع |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

تتيح `WorldPermissions` طلب أذونات من المستخدم وقت التشغيل.

| العضو | التوقيع |
|---|---|
| `CurrentPermissions` | static `WorldPermissions` (حالة الأذونات الممنوحة حاليًا) |
| `Request` | `static (WorldPermissions permissions) → void` (يظهر طلب الإذن مرّة واحدة على الأكثر عند كل تحميل للعالم، انظر [أذونات العالم](/wasm/world-permissions/)) |
| الحقول: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (القيمة الافتراضية 4 ميغابايت) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

تتيح `WasmUtils` للنص البرمجي معرفة السياق الذي يعمل فيه. وتشرح صفحة `/wasm/permissions/` معنى كل سياق. تصل الاستثناءات التي تطرحها اللعبة إلى نسخة Release بصيغة `WasmRemoteException`، وتصل إلى نسخة Debug داخل استثناء مغلّف، لذا يُلتقط `Exception` وتُقرأ نتيجة `GetBaseException()` (انظر [الاستثناءات في النص البرمجي](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| العضو | التوقيع |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar، تُحدّد القيمة عند البناء بتعريف `CVR_SCRIPTING_CONTEXT_*` من دون استدعاء اللعبة) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (في العوالم `Any`، وفي العناصر القابلة للاستدعاء `Self` لدى اللاعب الذي استدعى العنصر و`Other` لدى سائر اللاعبين، وفي الأفاتارات `None` في نسخة اللعبة الحالية) |

### نطاق الأسماء `CVR`: واجهة اللعبة البرمجية [#cvr-namespace-game-side-surface]

تتيح `Networking` تبادل الرسائل بين العملاء الذين يشغّلون المحتوى نفسه. وتوجد مع `SendType` في نطاق الأسماء `CVR` داخل اللعبة، لكن نسخة CCK التي يصرّف Unity الشيفرة بالاستناد إليها تضعهما في `WasmScripting`، لذا يلزم سطرا `using` معًا. تعمل الواجهة في العوالم والعناصر القابلة للاستدعاء والأفاتارات، بما فيها نصوص الأفاتار البرمجية، لكن نسخة الأفاتار لدى مرتديه لا تستطيع الوصول إلى نسخه الأخرى (انظر [الاتصال عبر الشبكة](/wasm/networking/#avatar-scripts)).

| العضو | التوقيع |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (حدث يقبل الإسناد) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (تنفيذ صوري في نسخة اللعبة الحالية لا يعيد لاعبًا فعليًا، لذا يُستخدم [أسلوب أدنى معرّف شبكة](/wasm/networking/#authority-patterns)) |
| `Ping` | خاصية من نوع `int` |
| `GetServerStartTime` | `() → long` (تعيد 0 في نسخة اللعبة الحالية) |
| `GetServerUptime` | `() → long` (وقت Unix الحالي بالميلي ثانية وفق ساعة اللاعب نفسه في نسخة اللعبة الحالية) |
| `SendType` | تعداد: `Unreliable`، `UnreliableSequenced`، `Reliable` (كلا الخيارين الأولين يرسل الرسائل من دون ضمان وصولها) |

يشير `LocalPlayer` (صنف ساكن) إلى اللاعب الذي يشغّل هذا العميل. ويتاح في العوالم والعناصر القابلة للاستدعاء. وفي الأفاتارات لا تعمل سوى الأعضاء الآتية: `PlayerObject` و`GetPlaySpaceScale` و`GetPlaySpaceOffset` ودوال القراءة في `CharacterController`.

| العضو | التوقيع |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (يجب أن تكون الكاميرا داخل المحتوى نفسه) |
| `Respawn` | `() → void` |

يتحكّم `LocalPlayer.CharacterController` (صنف ساكن) في حركة اللاعب المحلي وسلوكه الفيزيائي. وله نحو 140 عضوًا، ترد كلها في صفحة [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| العضو | التوقيع |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` وصيغة تحميل زائد من دون دوران |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | موضّحة في الصفحة |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| قراءة إعدادات المشي والطيران والسباحة والقفز والجاذبية والأرض وضبطها | `GetMaxWalkSpeed()`، `SetJumpImpulse(float)`، `SetOverrideGravity(...)`، ... |

يمثّل `Player` مرجعًا إلى لاعب بعيد أو إلى اللاعب المحلي.

| العضو | التوقيع |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (خاضعة للإذن `AccessUserIdentity`) |
| `GetUsername` | `() → string` (لا تتطلّب إذنًا) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (تطرحان استثناءً في هذه النسخة، لذا يُلتقط `Exception` عوضًا عن `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

تمثّل `Avatar` و`Prop` و`Portal` مراجع لمحتوى المستخدمين، وتتّبع أسماء دوالها نمط التسمية `Get*()`.

| العضو | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (على مستوى النوع) | `() → Avatar[]` | `() → Prop[]` | لا ينطبق |
| `GetCurrentAvatar` / `GetCurrentProp` (على مستوى النوع) | `() → Avatar` | `() → Prop` | لا ينطبق |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | خاصية `Spawner → Player` |
| `GetName` / `GetContentId` | كلاهما `() → string` | كلاهما `() → string` | لا ينطبق |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | كذلك | الخاصيتان `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | لا ينطبق | لا ينطبق | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | لا ينطبق | لا ينطبق | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | لا ينطبق | لا ينطبق | `() → bool` |
| `Destroy` | لا ينطبق | `() → void` | لا ينطبق |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | لا ينطبق |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | كلاهما | كلاهما | لا ينطبق |

يمثّل `AvatarPoint` موضع الرؤية أو الصوت لدى اللاعب. تقع نقطة الرؤية تحت عظمة رأس الأفاتار في التسلسل الهرمي، لذا يتبع اتجاهها الأمامي اتجاه عظمة الرأس ولا يطابق بالضرورة اتجاه الكاميرا. ولتحديد اتجاه التصويب وفق مؤشّر التصويب تُستخدم `Camera.main`. وترد التفاصيل في [قسم AvatarPoint من صفحة واجهات CVR البرمجية](api/cvr-bindings.md#avatarpoint).

| العضو | التوقيع |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

يوفّر `World` مرجعًا إلى العالم الحالي ويقتصر على العوالم. تطرح جميع أعضائه استثناءً في نصوص العوالم في نسخة اللعبة الحالية (يظهر `NotImplementedException` في السجل، لكن النص البرمجي يتلقّى `WasmRemoteException`، ويكون مغلّفًا في نسخة Debug). لذا يُلتقط `Exception` أو يُتجنّب استخدام هذه الواجهة.

| العضو | التوقيع |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | خاصية من نوع `string` |

الصنف `WorldSettings` ساكن ويقتصر على العوالم.

| العضو | التوقيع |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

يتيح `CVRInput` (صنف ساكن) قراءة مدخلات اللاعب في جميع أنواع المحتوى. ولا تصل تعديلات `Set*` إلى اللعبة إلا من نص عالم وداخل `OnInputReady`. انظر صفحة [CVRInput](/wasm/api/cvr-input/).

| العضو | التوقيع |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (وصيغ `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` لكل منها |
| تعداد `CVRButton` (مؤشّرات حالة، `ulong`) | `Jump`، `Sprint`، `InteractRight`، `InteractLeft`، `GripRight`، `GripLeft` |

لا توجد `CVRCamera` و`CVRPlayerCamera` و`CVRPortableCamera` إلا في نسخة CCK التي يصرّف Unity الشيفرة بالاستناد إليها. ولا تتضمّن الواجهة البرمجية المستخدمة لبناء النص هذه الأنواع، لذا يُصرَّف النص الذي يذكرها في Unity ثم يفشل بناؤه باستخدام CCK (بالخطأ `CS0246` أو `CS0103`، أو `CS0234` عند كتابته بصيغة `CVR.CVRCamera`). البديل هو `Camera.main` والكاميرات المضافة إلى المحتوى (انظر [كاميرات CVR](/wasm/api/cvr-camera/) لمزيد من التفاصيل). يتعمّد `CVRUtils.CrashVM()` إيقاف النصوص البرمجية للمحتوى، ولا يتوفّر إلا عند بناء WASM، لذا يلزم وضعه داخل شرط `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| العضو | التوقيع |
|---|---|
| `IsDestroyed` (دالة امتداد للنوع `object`) | `() → bool` (تعيد true عند إتلاف الكائن الذي يشير إليه المرجع، ويجري `obj == null` التحقّق نفسه) |

هذه هي الواجهة البرمجية الخاصة بـ CVR بكاملها. وأي عضو آخر يحاول المساعد استدعاءه ينتمي إمّا إلى الواجهة المعتادة لـ UnityEngine أو إلى `WasmScripting` المذكورة أعلاه، أو يكون من اختراع المساعد، وفي الحالة الأخيرة ينبغي أن يمتنع عن كتابة الاستدعاء.

## عناوين الصفحات المناسبة لسياق المساعد [#urls-to-feed-the-ai-or-have-it-fetch]

تقدّم الصفحات الآتية معلومات تستحق المساحة التي تشغلها في سياق المساعد.

| الصفحة | المعلومات التي تقدّمها للمساعد |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | جميع أعضاء واجهات CVR البرمجية مرتّبة حسب الفئة. |
| `/wasm/api/unity-surface/` | سلوك واجهة Unity البرمجية في النصوص، والكائنات التي يُسمح للنص بتعديلها، والأنواع والأعضاء التي تقتصر على العوالم، وحدود الأمان وأسماء Unity 2022 المستخدمة في الشيفرة. |
| `/wasm/api/types/` | صفحة لكل نوع تعرض جميع الأعضاء المتاحة ومواضع عملها، مثل `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | ما تمنعه البيئة المعزولة، لتفادي الأسئلة المتكرّرة من قبيل لماذا لا تعمل `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]` و`[ExternallyVisible]` وغيرها. |
| `/wasm/events/` | أسماء الأحداث وتوقيعاتها بدقّة. |
| `/wasm/permissions/` | الاستدعاءات والكائنات المسموح للعوالم والعناصر القابلة للاستدعاء والأفاتارات بالوصول إليها. |
| `/wasm/world-permissions/` | طلب الإذنين `AccessUserIdentity` و`FileStorageApiAllowed` من اللاعب، وطلب سعة التخزين والتعامل مع الموافقة الجزئية. |
| `/wasm/unity-events-rewiring/` | شرح كامل للسمة `[ExternallyVisible]` وما يحدث في غيابها. |
| `/wasm/serialization/` | كيفية عمل `[WasmSerialized]` والقيم التي تصل إلى النص البرمجي من لوحة Inspector. |
| `/wasm/networking/` | صيغ التحميل الزائد لـ `Networking.SendMessage` وأساليب استخدام `BufferWriter` و`BufferReader` وأنواع الإرسال. |
| `/wasm/api/buffer-reader-writer/` | الصياغة الدقيقة لتعبئة البيانات وفكّها (غالبًا ما تختلق أدوات الذكاء الاصطناعي صيغ تحميل زائد). |
| `/wasm/errors-and-debugging/` | كل معرّفات أداة التحقّق وطريقة معالجة كل منها، وكيفية قراءة سجل اللعبة حين يُصرَّف النص البرمجي لكن يفشل في العمل. |
| `/wasm/examples/` و`/wasm/examples/ports/` | أمثلة تطبيقية تتضمّن تحويل نصوص UdonSharp إلى WASM. |

عندما تدعم الأداة التصفّح (Claude عبر WebFetch أو Gemini عبر إسناد الإجابات إلى المراجع أو ChatGPT عبر التصفّح)، يُطلب منها جلب هذه العناوين بدل الاعتماد على بيانات التدريب.

## إعداد كل أداة وملاحظات استخدامها [#tool-specific-notes]

| الأداة | موضع تعليمات القيود | ما يستدعي الانتباه |
| --- | --- | --- |
| Claude | تعليمات المشروع، مع العناوين في قسم «المراجع» ضمن النص نفسه. يُفعّل WebFetch ويُطلب من Claude قراءة صفحة دليل الربط قبل الإجابة عن أسئلة الواجهة البرمجية. | يكتب تعليقات توثيق XML طويلة، لذا يُطلب منه الاكتفاء بتعليقات من سطر واحد دون كتل `<summary>`. ويجيد استخدام `BufferWriter` و`BufferReader` بعد الاطّلاع على مثال واحد يجمعهما. |
| Gemini | سياق Gem. ويمكن الاعتماد على إسناد الإجابات إلى عنوان التوثيق العام. | يعود سريعًا إلى اقتراحات مثل «سأستخدم `System.Net.Http`»، لذا يُعاد إسناد إجاباته إلى المراجع كل بضع رسائل. وقد يخلط بين `Player` في CVR و`VRCPlayerApi` في VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions أو Project. | تجيد نماذج الاستدلال تخطيط جدول وسوم الرسائل، لذا يُطلب منها تحديد صيغة النقل قبل كتابة الشيفرة. ويناسب 4o النصوص البرمجية المؤلّفة من ملف واحد، فيما تستفيد التصاميم الأكبر من مرحلة تخطيط مسبقة. |
| Ollama والنماذج المحلية | سطر `SYSTEM` في ملف Modelfile، بصياغة موجزة لأن النماذج المحلية تفقد تفاصيل السياق أسرع. | يُستحسن تجنّب النماذج التي يقل عدد معاملاتها عن نحو 8 مليارات إلا في أبسط النصوص، وتقسيم الأعمال الأكبر إلى مراحل (تحديد الواجهة البرمجية اللازمة، ثم الكتابة، ثم المراجعة) بحيث تتّسع نافذة سياق أصغر لكل مرحلة. |

## قالب رسالة المستخدم [#a-user-message-prompt-template]

```text
Goal: <one sentence>

Required behaviour:
- <bullet>

Constraints:
- WasmBehaviour, partial class.
- Methods called from UI buttons must carry [ExternallyVisible].
- All cross-client state via Networking.SendMessage with byte-tag protocol;
  validate sender on receive.
- No reflection, no IO, no Threading.

Output:
- The .cs file(s) ready to drop into Assets/.
- A short table of the message tags this script defines.

Before writing, list the bindings (which APIs from /wasm/api/*) and events
(from /wasm/events/) you'll use, and ask me to confirm.
```

يساعد طلب قائمة الأعضاء المربوطة وانتظار تأكيدها قبل كتابة الشيفرة على اكتشاف معظم الواجهات المختلقة.

## أخطاء مساعدي الذكاء الاصطناعي الشائعة [#common-pitfalls-ai-assistants-fall-into]

أكثر الأعطال الصامتة شيوعًا غياب `[ExternallyVisible]` عن الدالة التي يستهدفها مكوّن Button. تبدو الشيفرة سليمة وتُصرَّف وتُرفع، لكن النقر لا يُحدث أثرًا. ويمكن كشف الخطأ بالبحث في مخرجات المساعد عن كل دالة يستهدفها `Button.onClick` والتحقّق من وجود السمة عليها.

لا يتاح `UnityEngine.Input.GetKey(...)` إلا لنصوص العوالم. وفي العناصر القابلة للاستدعاء والأفاتارات يُستخدم `CVR.CVRInput.GetButtonDown(CVRButton.X)` أو تُقرأ قيم المحورين `CVRInput.Movement` و`Look`.

لا تتوفّر `System.IO.File` ولا `StreamReader` ولا `Path.Combine`، ويجري حفظ البيانات بين الجلسات عبر `WasmScripting.FileStorage` في نصوص العوالم فقط. تختلق بعض الأدوات دالة مساعدة باسم `FileStorage.WriteAllText`، لكن الكتابة لا تتاح إلا عبر `WriteFile(name, Span<byte>)` (وصيغة تحميل زائد تتلقّى `offset`). ولا يتوفّر `HttpClient` أو `UnityWebRequest` أيضًا. ولا تتيح نسخة اللعبة الحالية واجهة HTTP للنصوص البرمجية، إذ يقتصر عمل إذن HTTP للعالم على حفظ قيمته.

لا يفيد تعميم `async Task` على الشيفرة لأن النصوص البرمجية تعمل بخيط تنفيذ واحد. تعمل `async/await` من دون تنفيذ متوازٍ، ولا تتوفّر خيوط عمل. ويتاح استدعاء `GameObject.Find` و`Transform.Find` (في حين لا تتاح مجموعة دوال `FindObjectOfType`)، لكن البحث بطيء، وإسناد المراجع في لوحة Inspector أفضل أداءً.

تقترح أدوات الذكاء الاصطناعي المدرّبة على UdonSharp في VRChat استدعاءات وسمات مثل `Networking.LocalPlayer.IsUserInVR()` و`[UdonSynced]` و`RequestSerialization()` و`SendCustomNetworkEvent`، ولا يتاح أي منها هنا. وتوفّر صفحة [مقابلات UdonSharp](/wasm/udonsharp-mapping/) مرجعًا لتحويل الشيفرة. وينطبق ذلك أيضًا على `override void Interact()`، حدث التفاعل في VRChat الذي لا يوجد في WASM. وللتعامل مع التفاعل، يُربط مكوّن `CVRInteractable` بالدالة عبر UnityEvent مع إضافة `[ExternallyVisible]` إليها.

قد يفترض المساعد أيضًا أن `[WasmSerialized]` تحتفظ بحالة وقت التشغيل بين استدعاءات الدوال أو تحفظها بين الجلسات. وتقتصر وظيفتها على نقل قيمة الحقل الخاص من المحرّر إلى النسخة المبنية. وتُحفظ حالة وقت التشغيل في حقول عادية، وتُستخدم `FileStorage` للبيانات التي يلزم بقاؤها بعد مغادرة العالم.

## قائمة التحقّق قبل النشر [#verification-checklist-before-you-ship]

1. تحقّق من أن الصنف معلن بصيغة `public partial` ويرث من `WasmScripting.WasmBehaviour`.
2. تأكّد من أن كل دالة يستهدفها مستمع دائم لحدث UnityEvent معلنة بصفتها `public` وتحمل `[ExternallyVisible]`، وأن التوصيلات في لوحة Inspector تطابق أسماء الدوال في النص البرمجي حرفيًا.
3. تأكّد من خلوّ الشيفرة من استيراد `System.IO` أو `System.Net` أو `System.Reflection.Emit`، ومن أنماط الاستخدام المكثّف لـ `System.Threading.Tasks`.
4. طابِق كل استدعاء لواجهة Unity أو CVR مع عضو في صفحته ضمن `/wasm/api/types/` أو في `/wasm/api/cvr-bindings/`. ولإجراء مراجعة سريعة، زوّد المساعد بالنص البرمجي وهذه الصفحات في السياق نفسه، واطلب منه تحديد أي استدعاء لا يجد له مرجعًا.
5. تحقّق من أن شيفرة الاتصال عبر الشبكة تستخدم `BufferWriter` و`BufferReader`، وأنها تطابق عند الاستلام `sender` مع المصدر المتوقّع (سلطة التحكّم المحدّدة بأدنى معرّف شبكة، أو اللاعب الذي استدعى العنصر، أو معرّف الهدف، أو غيرها)، وتتحقّق من طول الرسالة قبل قراءتها.
6. تأكّد من أن الحقول الخاصة التي يضبط المستخدم قيمها في لوحة Inspector تحمل `[SerializeField]`، وأن السمة `[WasmSerialized]` غير موجودة على العدّادات أو مصفوفات selected[].
7. تأكّد من خلوّ الشيفرة من الأسرار المكتوبة فيها مباشرةً. فنموذج التهديد هو نفسه في Lua، إذ تُرسل جميع بايتات النص البرمجي إلى كل عميل.
8. تأكّد من عدم إضافة أي نص برمجي صنفًا مخصّصًا من أصناف `WasmBehaviour` باستخدام `AddComponent<T>()`، إذ يطرح الاستدعاء استثناءً في نسخة اللعبة الحالية. ضع النص البرمجي على كائنه في Unity وأزل علامة تفعيله إذا كان من المطلوب أن يبدأ معطّلًا، ثم فعّله من الشيفرة باستخدام `enabled = true`.
9. اختبر المحتوى داخل اللعبة بالإضافة إلى وضع Play Mode في Unity. اختبر العالم باستخدام Build & Test، واختبر العنصر القابل للاستدعاء برفعه واستدعائه (لا يستدعي Build & Test العناصر في نسخة اللعبة الحالية)، واختبر كل ما يتعلّق بالاتصال عبر الشبكة أو يقتصر على المالك باستخدام المحتوى المرفوع وعميل ثانٍ.

## معالجة تعثّر المساعد [#what-to-do-when-the-ai-is-stuck]

يمكن تزويد المساعد بصفحة واجهة CVR البرمجية للأنواع الخاصة بـ CVR (مثل `CVR.Player`) إذ تتضمّن التوقيعات الدقيقة، وبصفحة النوع الذي ينتمي إليه عضو Unity، إذ توضّح ما إذا كان العضو متاحًا وتتضمّن رابطًا إلى توثيق Unity. وإذا لم يكفِ ذلك، يمكن طلب برنامج اختبار صغير لا يستخدم سوى العضوين أو الأعضاء الثلاثة محلّ الشك ثم رفعه. وكلّما صغر النص البرمجي أمكن تحديد المشكلة بسرعة أكبر.

عند حدوث مشاكل في توجيه الاستدعاءات، يُزوَّد المساعد بأسطر `[RewireUnityEvents]` من سجل البناء لقراءتها. فإذا تغيّر مظهر زر عند مرور المؤشّر فوقه لكنه لم يطلق الحدث عند النقر، فعادةً ما تظهر المشكلة في تلك الأسطر.

عندما يُصرَّف النص البرمجي لكن سلوكه في اللعبة يخالف المتوقّع، يُزوَّد المساعد بسجل اللعبة `Player.log`. ويشرح [قسم مساعدي الذكاء الاصطناعي في صفحة أخطاء التصريف وتنقيح الأخطاء](/wasm/errors-and-debugging/#for-ai-assistants) خطوات العمل ومكان السجل والأسطر التي ينبغي البحث عنها.

إذا استمرّ تعثّر أداة، فقد يفيد استخدام أخرى. تختلف المسائل التي تغفل عنها Claude وGemini وChatGPT، وكثيرًا ما تساعد مراجعة مستقلّة من أداة ثانية على تجاوز المشكلة.

## مراجع ذات صلة [#see-also]

يشرح [دليل البدء السريع](/wasm/quickstart/) كتابة النص البرمجي يدويًا، وتغطّي صفحة [كتابة النصوص البرمجية](/wasm/authoring/) دورة حياته كاملةً. وتشرح صفحة [إعادة توصيل أحداث Unity](/wasm/unity-events-rewiring/) السمة `[ExternallyVisible]` بالتفصيل، فيما توضّح صفحة [الأذونات](/wasm/permissions/) الاستدعاءات والكائنات التي يمكن لكل نوع محتوى الوصول إليها. وتفيد صفحة [مقابلات UdonSharp](/wasm/udonsharp-mapping/) مساعدي الذكاء الاصطناعي ومنشئي المحتوى المعتادين على VRChat، وتعرض صفحة [الأمثلة](/wasm/examples/) أساليب برمجية يمكن للمساعد التعلّم منها.
