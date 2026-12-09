---
title: "كتابة نصوص WASM بمساعدة الذكاء الاصطناعي"
description: "قواعد البيئة المعزولة وتعليمات نظام جاهزة للصق وقائمة تحقّق تساعد Claude وGemini وChatGPT ونماذج Ollama المحلية على إنتاج نصوص WASM تُصرَّف وتعمل في CVR."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

يمكن لمساعد الذكاء الاصطناعي كتابة نصوص WASM لـ CVR إذا تلقّى قبل البدء وصفًا لما تسمح به البيئة المعزولة. ويُزوَّد المساعد بتعليمات النظام أدناه ومرجع الواجهات الخاصة بـ CVR، ثم تُراجَع الشيفرة الناتجة وفق قائمة التحقّق قرب نهاية الصفحة. وترجع معظم الأعطال في هذه النصوص إلى إغفال `[ExternallyVisible]`، أو تطبيق أساليب متّبعة في VRChat، أو استخدام استدعاءات تقتصر على العوالم في نصوص العناصر القابلة للاستدعاء أو الأفاتارات.

يصرّف NativeAOT شيفرة C# لنصوص WASM في CVR إلى وحدة `.wasm` ينفّذها [Wasmtime](https://wasmtime.dev) داخل عميل CVR. والواجهات التي يتيحها المضيف محدودة ومعروفة، لكن مساعد الذكاء الاصطناعي قد يفترض أن مكتبة الأصناف الأساسية في .NET متاحة بكاملها، فينتج شيفرة تُصرَّف في مشروع C# عادي ثم ترفضها أداة التحقّق أثناء البناء باستخدام CCK، أو تُنفَّذ وقت التشغيل بلا أثر ظاهر أو رسالة خطأ.

## مراجع Markdown للمساعد [#give-the-assistant-the-raw-pages]

غالبًا ما تعيد أدوات جلب صفحات الويب ملخّصًا للصفحة كما تظهر في المتصفّح وتحذف منه كتل الشيفرة، لذا يُفضَّل تزويد المساعد بنسخ Markdown. ويمكن الحصول على نسخة أي صفحة بإضافة `.md` إلى عنوانها (مثل https://cvr.wiki/wasm/api/cvr-input.md)، أو الرجوع إلى https://cvr.wiki/wasm/llms-full.txt وhttps://cvr.wiki/wasm/api/llms-full.txt لأقسام كاملة، وإلى https://cvr.wiki/llms.txt لفهرس الصفحات. ولإعداد نص برمجي لعنصر قابل للاستدعاء، يقدّم [دليل برمجة العناصر القابلة للاستدعاء](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) أقصر مرجع يبيّن بدقّة ما هو متاح من أعضاء Physics وCamera وInput وواجهات CVR، ويورد طريقة مجرّبة لفحص الإصابة بشعاع.

## تعليمات النظام قبل كتابة الشيفرة [#what-the-ai-must-understand-before-it-writes-a-line]

يُلصق النص أدناه في موضع تعليمات النظام، أي في تعليمات المشروع في Claude، أو سياق Gem في Gemini، أو إعداد Custom Instructions في ChatGPT، أو سطر `SYSTEM` في ملف Modelfile في Ollama.

```text
You are helping write a CVR WASM script — a partial C# class that extends
WasmScripting.WasmBehaviour, compiled by NativeAOT to WebAssembly and run
inside Wasmtime under the ChilloutVR client. Constraints you MUST respect:

1. The class must be declared `public partial class X : WasmBehaviour`.
   The CCK build emits a companion partial; without `partial` the
   serialization plumbing won't compile.
2. Methods invoked from Unity persistent events (Button.onClick, Toggle.
   onValueChanged, CVRInteractable, animation events) MUST be public AND
   carry the [ExternallyVisible] attribute. Without it the call rewires
   to TriggerScriptEvent("X") at build time but the guest dispatcher has
   no entry for the name and the call silently no-ops.
3. Lifecycle methods (Start, Update, LateUpdate, FixedUpdate, OnEnable,
   OnDisable, OnDestroy, OnTrigger*, OnCollision*) and CVR game events
   (OnPlayerJoined, OnPlayerLeft, OnPlayerTriggerEnter, OnInstanceOwnerChange,
   OnInputReady, OnWorldPermissionsChanged, OnPropSpawned/Despawned,
   OnPortalCreated/Destroyed) are picked up by enum-name scan and do
   NOT need [ExternallyVisible].
4. Reflection is disabled by default. No System.Reflection.Emit. No
   dynamic. No `Activator.CreateInstance(typeof(...))` patterns.
5. Bound API surface (rough categories — verify each call against the
   docs):
   - WasmScripting.* (Networking, FileStorage, WorldPermissions,
     BufferWriter, BufferReader, WasmUtils)
   - CVR.* (LocalPlayer, LocalPlayer.CharacterController, Player, Avatar,
     Prop, AvatarPoint, Portal, World, WorldSettings, CVRInput)
   - UnityEngine subset (about 320 bound types across UnityEngine,
     UnityEngine.UI, TMPro, UnityEngine.AI, Unity.AI.Navigation,
     UnityEngine.Animations, UnityEngine.Rendering, UnityEngine.EventSystems,
     UnityEngine.Playables). No SceneManagement, no Audio mixer types.
6. Explicitly NOT exposed: System.IO, System.Net, System.Threading
   (Tasks ok in single-thread mode), System.Reflection.Emit, Application.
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
8. [WasmSerialized] persists private state across save/load — NOT runtime
   state between callbacks. Use plain fields for runtime state.
9. Worlds get the full API. Props and avatars link against a smaller
   surface: no Instantiate/AddComponent/constructors of Unity objects, no
   global RenderSettings/Shader globals/gravity/timeScale, no Input,
   Graphics or compute, no World/WorldSettings/WorldPermissions/FileStorage.
   Those calls compile but do nothing outside worlds (they return 0,
   false or a non-null object with handle 0); wrap them in
   #if CVR_SCRIPTING_CONTEXT_WORLD. new Material/Mesh/Texture2D/
   RenderTexture/GameObject are world-only; small value objects such as
   new MaterialPropertyBlock() or new Keyframe() work in props. Each
   binding also checks owner and scope: you may only modify objects
   inside your own content root. Avatars: the current game build gives
   avatar scripts no owner context, so every member with an access check
   throws there, including transform.position, SetActive and
   GetComponent. Only the CVR getters, Networking, WasmUtils and
   Debug.Log run in an avatar. Check each member's badge on its
   https://cvr.wiki/wasm/api/types/ page.
   Compute budget per call: worlds 10-200 ms, props and avatars 2-50 ms.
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

When you are unsure whether a binding exists or what its signature is, say
so and refuse to fabricate. Cite the docs page or the CCK stub path that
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

## الواجهات المربوطة الخاصة بـ CVR في هذه النسخة [#cvr-specific-binding-surface-snapshot]

> يستند هذا المرجع إلى CCK 4.0.3-Preview.2-WASM (وحدة WASM 0.0.86)، لذا ينبغي التحقّق منه عند صدور كل إصدار جديد من CCK. وتعرض صفحة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/) واجهات Unity، مع تمييز الأنواع التي تقتصر على العوالم.

تأتي معظم الواجهات المتاحة من Unity، وتعمل أنواع مثل Camera وMesh وAnimator وNavMeshAgent وRectTransform وAudioSource وMaterial وTexture2D وفق توثيق Unity، مع مراعاة أن الأعضاء المخصّصة للعوالم لا تُحدث أثرًا في العناصر القابلة للاستدعاء أو الأفاتارات. أمّا الأصناف الواردة أدناه فقد أضافتها لعبة CVR، ولذلك لا ترد في توثيق Unity، الذي يظلّ مرجع المساعد لسائر الواجهات.

تبيّن الجداول الأعضاء المتاحة والوسائط التي تقبلها والقيم التي تُرجعها. وقبل تكليف المساعد بكتابة نص برمجي معقّد، يُزوَّد بروابط الصفحات المخصّصة لكل واجهة، ففيها التفاصيل التي لا تتّسع لها الجداول.

### الصنف الأساسي لمكوّنات التشغيل وخدمات بيئة التشغيل في نطاق الأسماء `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

ترث أصناف النصوص البرمجية من الصنف الأساسي `WasmBehaviour`.

| العضو | التوقيع | ملاحظات |
|---|---|---|
| `[ExternallyVisible]` (سمة للدوال) | بلا توقيع | تلزم على كل دالة عامة يستهدفها استدعاء دائم من حدث Unity أو يستهدفها `TriggerScriptEvent`. وإذا غابت السمة، فلن يكون للاستدعاء أثر. |
| `[WasmSerialized]` (سمة للحقول) | بلا توقيع | تحتفظ بقيمة الحقل عند الحفظ كي تُستعاد عند التحميل، ولا تُستخدم لحالة وقت التشغيل بين الاستدعاءات الراجعة. |

تتولّى `Networking` نقل الرسائل بين العملاء الذين يشغّلون المحتوى نفسه، وهي متاحة في العوالم والعناصر القابلة للاستدعاء والأفاتارات. ولأن استدعاءاتها لا تخضع للتحقّق من صلاحية الوصول، فهي تعمل أيضًا في نصوص الأفاتارات.

| العضو | التوقيع |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (حدث يمكن إسناد مفوّض إليه) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (تنفيذ صوري لا يُرجع لاعبًا فعليًا في النسخة الحالية من اللعبة، لذا يُعتمد [أسلوب الاختيار بأدنى معرّف شبكة](/wasm/networking/#authority-patterns)) |
| `Ping` | خاصية من نوع `int` |
| `GetServerStartTime` | `() → long` (طابع زمني بتوقيت Unix، بالملّي ثانية) |
| `GetServerUptime` | `() → long` (المدّة بالملّي ثانية) |
| `SendType` | تعداد يضمّ `Unreliable` و`UnreliableSequenced` و`Reliable`، ويستخدم الخياران الأولان إرسالًا غير موثوق. |

يعبّئ `BufferWriter` (صنف يطبّق `IDisposable`) بيانات الرسائل في بايتات، ويستخرج `BufferReader` (بنية من نوع `ref struct`) البيانات منها. وترد طريقة استخدامهما كاملةً في مرجع [BufferReader وBufferWriter](/wasm/api/buffer-reader-writer/).

| العضو | التوقيع |
|---|---|
| مُنشئ `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`، `(T? value)`، `(ReadOnlySpan<T> value)`، `(T[] value)`، وكلّها تخضع للقيد `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`، `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| مُنشئ `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`، `(out T? value)`، `(out ReadOnlySpan<T> value)`، `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`، `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

تعمل واجهة `FileStorage` عمل مخزن مفاتيح وقيم تقريبًا، ويقتصر استخدامها على العوالم بإذن `WorldPermissions.FileStorageApiAllowed`. وتُحفَظ الملفات في `ChilloutVR/WorldData/<worldId>/LocalStorage/` داخل مجلد بيانات التطبيقات المحلية. وفي النسخة الحالية من اللعبة، يتطلّب إنشاء ملف إذن `FileStorageReadRawFiles` أيضًا، وتطرح `ReadFile` استثناءً إذا كان الاسم يشير إلى ملف غير موجود، بينما تُلحق `WriteFile` البيانات بنهاية الملف إذا كانت الإزاحة أكبر من صفر. وتبيّن صفحة [تخزين الملفات](/wasm/file-storage/) التفاصيل.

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

يطلب `WorldPermissions` من المستخدم منح الأذونات اللازمة للميزات وقت التشغيل.

| العضو | التوقيع |
|---|---|
| `CurrentPermissions` | `WorldPermissions` على مستوى النوع، ويمثّل الأذونات الممنوحة حاليًا |
| `Request` | `static (WorldPermissions permissions) → void`، مرة واحدة في الجلسة |
| الحقول `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (القيمة الافتراضية 4 ميغابايت) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

تتيح `WasmUtils` للنص البرمجي معرفة السياق الذي يعمل فيه، وتشرح صفحة `/wasm/permissions/` دلالة كل سياق.

| العضو | التوقيع |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World أو Prop أو Avatar، ويحدّده رمز التصريف `CVR_SCRIPTING_CONTEXT_*` عند البناء من دون استدعاء المضيف) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (في العوالم `Any`، وفي العناصر القابلة للاستدعاء `Self` لدى اللاعب الذي استدعى العنصر و`Other` لدى سائر العملاء، وفي الأفاتارات `None` في النسخة الحالية من اللعبة) |

### واجهات اللعبة في نطاق الأسماء `CVR` [#cvr-namespace-game-side-surface]

يمثّل `LocalPlayer` (على مستوى النوع) اللاعب الذي يشغّل العميل الحالي، ويتاح في العوالم والعناصر القابلة للاستدعاء. أمّا في الأفاتارات فلا تعمل إلا الأعضاء التي لا تخضع للتحقّق من صلاحية الوصول، وهي `PlayerObject` و`GetPlaySpaceScale` و`GetPlaySpaceOffset` ودوال القراءة في `CharacterController`.

| العضو | التوقيع |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (يجب أن تكون الكاميرا ضمن المحتوى الذي ينتمي إليه النص البرمجي) |
| `Respawn` | `() → void` |

يدير `LocalPlayer.CharacterController` (على مستوى النوع) حركة اللاعب المحلي والفيزياء المتعلّقة بها، ويضمّ نحو 140 عضوًا ترد جميعها في صفحة [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| العضو | التوقيع |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)`، إلى جانب صيغة تحميل زائد بلا وسيط للدوران |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | التوقيعات في الصفحة المرجعية |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| دوال قراءة إعدادات المشي والطيران والسباحة والقفز والجاذبية والأرض وضبطها | `GetMaxWalkSpeed()` و`SetJumpImpulse(float)` و`SetOverrideGravity(...)` وغيرها |

يشير المرجع `Player` إلى اللاعب المحلي أو إلى لاعب على عميل آخر.

| العضو | التوقيع |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (مشروطة بإذن `AccessUserIdentity`) |
| `GetUsername` | `() → string` (متاحة من دون التحقّق من صلاحية الوصول) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (تطرح كلّ منهما `NotImplementedException` في هذه النسخة من اللعبة) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

تمثّل الأنواع `Avatar` و`Prop` و`Portal` مراجع إلى محتوى المستخدم، وتتّبع أسماء دوال القراءة فيها نمط `Get*()`.

| العضو | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (على مستوى النوع) | `() → Avatar[]` | `() → Prop[]` | غير متاح |
| `GetCurrentAvatar` / `GetCurrentProp` (على مستوى النوع) | `() → Avatar` | `() → Prop` | غير متاح |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | الخاصية `Spawner → Player` |
| `GetName` / `GetContentId` | `() → string` لكلتا الدالتين | `() → string` لكلتا الدالتين | غير متاح |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | نفس التوقيعين | الخاصيتان `RootObject` و`RootTransform` |
| `GetPosition` / `SetPosition` | غير متاح | غير متاح | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | غير متاح | غير متاح | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | غير متاح | غير متاح | `() → bool` |
| `Destroy` | غير متاح | `() → void` | غير متاح |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | غير متاح |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | الدالتان متاحتان | الدالتان متاحتان | غير متاح |

يمثّل `AvatarPoint` نقطة رؤية اللاعب أو نقطة صدور صوته. وترتبط نقطة الرؤية بعظمة الرأس في الأفاتار بصفتها كائنًا فرعيًا لها، لذلك يتبع اتجاهها الأمامي اتجاه العظمة وقد لا يطابق اتجاه الكاميرا تمامًا. وللتصويب بحسب علامة التصويب، يُستخدم `Camera.main`. وترد التفاصيل في [قسم AvatarPoint من صفحة دوال مضيف CVR](api/cvr-bindings.md#avatarpoint).

| العضو | التوقيع |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

لا يتاح مرجع العالم الحالي `World` إلا في العوالم، ويطرح كل عضو فيه `NotImplementedException` في النسخة الحالية من اللعبة، لذا يلزم التقاط الاستثناء عند استدعاء أحد الأعضاء أو تجنّب الاستدعاء.

| العضو | التوقيع |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | كلتاهما خاصية من نوع `string` |

تقتصر `WorldSettings` على العوالم، وتتاح على مستوى النوع.

| العضو | التوقيع |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

تتيح `CVRInput` (على مستوى النوع) مدخلات اللاعب لجميع أنواع المحتوى، لكن اللعبة لا تطبّق القيم البديلة التي تضبطها دوال `Set*` إلا من الآلة الافتراضية للعالم أثناء معالجة `OnInputReady`. وترد التفاصيل في صفحة [CVRInput](/wasm/api/cvr-input/).

| العضو | التوقيع |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (والصيغتان `Last*` و`*Delta` لكلّ منها) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | التوقيع `(float) → void` لكل دالة |
| تعداد `CVRButton` (بتّات حالة من نوع `ulong`) | `Jump` و`Sprint` و`InteractRight` و`InteractLeft` و`GripRight` و`GripLeft` |

لا تزال الأصناف `CVRCamera` و`CVRPlayerCamera` و`CVRPortableCamera` موجودة في CCK بتعريفات صورية، لكن إصدار CCK ونسخة اللعبة الحاليين لا يربطان أيًّا من أعضائها، لذا يُتجنَّب استخدامها. وترد التفاصيل في صفحة [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| العضو | التوقيع |
|---|---|
| `IsDestroyed` (دالة امتداد على `object`) | `() → bool` (تُرجع قيمة صواب إذا أشار الكائن الوسيط لـ `UnityEngine.Object` إلى أصل أُتلف) |

يغطّي هذا المرجع جميع الواجهات الخاصة بـ CVR، فأيّ استدعاء آخر يقترحه المساعد إمّا أن يكون من واجهات UnityEngine القياسية أو من واجهات `WasmScripting` القياسية المذكورة أعلاه، وإمّا أن يكون مختلقًا، وفي هذه الحالة ينبغي للمساعد الامتناع عن كتابته.

## المراجع المخصّصة للمساعد [#urls-to-feed-the-ai-or-have-it-fetch]

يُستحسن تخصيص حيّز لهذه الصفحات في نافذة السياق لما توفّره من تفاصيل يحتاج إليها المساعد.

| الصفحة | المعلومات التي توفّرها للمساعد |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | جميع دوال المضيف في وحدة الاستيراد `CVR`، مرتّبة بحسب الفئة. |
| `/wasm/api/unity-surface/` | الأنواع والأعضاء المتاحة فعليًا من واجهة Unity، وتشمل نحو 280 ربطًا. |
| `/wasm/api/not-exposed/` | الواجهات التي تحجبها البيئة المعزولة، ما يغني عن تكرار أسئلة مثل «لماذا لا تعمل `File.WriteAllText`؟». |
| `/wasm/api/available-attributes/` | السمات المتاحة، ومنها `[WasmSerialized]` و`[ExternallyVisible]`. |
| `/wasm/events/` | الأسماء والتوقيعات الدقيقة لأحداث التعداد `ScriptEvent`. |
| `/wasm/permissions/` | تقسيم الربط بين أداتَي ربط العوالم والعناصر القابلة للاستدعاء، والتحقّق من المالك والنطاق. |
| `/wasm/world-permissions/` | الأذونات الخاصة بالعالم، ومنها `FileStorageApiAllowed` و`AccessUserIdentity`. |
| `/wasm/unity-events-rewiring/` | آلية عمل `[ExternallyVisible]` بالتفصيل وأثر غيابها. |
| `/wasm/serialization/` | آلية عمل `[WasmSerialized]` والفرق بين حالة وقت التشغيل والحالة التي تُحفَظ بين الجلسات. |
| `/wasm/networking/` | صيغ التحميل الزائد للدالة `Networking.SendMessage`، وطرق استخدام `BufferWriter` و`BufferReader`، وأنواع الإرسال. |
| `/wasm/api/buffer-reader-writer/` | الصيغة الدقيقة لتعبئة البيانات واستخراجها، إذ كثيرًا ما تختلق أدوات الذكاء الاصطناعي صيغ تحميل زائد. |
| `/wasm/errors-and-debugging/` | معرّفات جميع رسائل التشخيص التي تصدرها أداة التحقّق وطريقة معالجة كلّ منها، وكيفية قراءة سجل اللعبة عندما يُصرَّف النص البرمجي ويتعطّل عند تشغيله. |
| `/wasm/examples/` و`/wasm/examples/ports/` | أمثلة مكتملة لأساليب قابلة للتطبيق، منها نقل نصوص UdonSharp إلى WASM. |

عندما تدعم الأداة تصفّح الويب، كما في Claude عبر WebFetch أو Gemini عند إسناد الإجابات إلى المراجع أو ChatGPT عبر التصفّح، يُطلب منها جلب الصفحات من هذه العناوين مباشرةً عوضًا عن الاعتماد على بيانات التدريب.

## إعداد التعليمات بحسب الأداة [#tool-specific-notes]

### Claude [#claude]

يمكن وضع القيود في تعليمات المشروع وإدراج عناوين الصفحات في قسم «المراجع» ضمن التعليمات نفسها. وبعد تفعيل WebFetch، يُطلب من Claude قراءة صفحة الأنواع والأعضاء المربوطة قبل الإجابة عن أسئلة الواجهة البرمجية.

يميل Claude إلى كتابة تعليقات توثيق XML تمتدّ عدّة فقرات، لذا يُطلب منه الاقتصار على تعليقات من سطر واحد وتجنّب السلاسل النصية للتوثيق وكتل `<summary>`. ويكفي عرضه على مثال واحد يجمع بين `BufferWriter` و`BufferReader` ليحسن استخدامهما.

### Gemini [#gemini]

يمكن حفظ القيود في Gem، لكن Gemini أسرع من Claude في العودة إلى حلول من قبيل «سأستخدم `System.Net.Http`»، لذا يُعاد تذكيره كل بضع رسائل بإسناد إجاباته إلى المراجع. ويصلح عنوان التوثيق العام مرجعًا موثوقًا لهذا الغرض.

قد يخلط Gemini بين صنف `Player` في CVR والصنف `VRCPlayerApi` في VRChat، فينسب دوالّ أحدهما إلى الآخر. ويُستحسن كشف هذا الالتباس مبكرًا.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

تُدرج القيود في Custom Instructions أو في Project. وتجيد نماذج الاستدلال (o1 وo3) تخطيط جدول وسوم الرسائل، لذا يُطلب منها تحديد صيغة النقل قبل كتابة الشيفرة. ويناسب 4o النصوص البرمجية المكوّنة من ملف واحد، فيما تستفيد التصاميم الأطول التي تضمّ عدّة مكوّنات تشغيل من مرحلة تخطيط تسبق الكتابة.

### Ollama والنماذج المحلية [#ollama--local-models]

تُكتب القيود بإيجاز في سطر `SYSTEM` من ملف Modelfile، لأن النماذج المحلية تفقد تفاصيل السياق أسرع. وإذا تجاوز النص البرمجي أبسط الحالات، فيُستحسن تجنّب النماذج التي يقلّ عدد معاملاتها عن نحو 8 مليارات.

في الأعمال الأكبر، يُقسَّم العمل إلى ثلاث مراحل مستقلّة، تبدأ بتحديد الأنواع والأعضاء المطلوبة، ثم تأتي كتابة الشيفرة وتليها مراجعتها. وبهذا تحتاج كل مرحلة إلى نافذة سياق أصغر ممّا لو أُسنِدت المراحل الثلاث إلى النموذج دفعة واحدة.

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

يساعد طلب قائمة الأنواع والأعضاء المربوطة وانتظار الموافقة عليها قبل الكتابة على كشف معظم الواجهات المختلقة قبل أن تدخل في الشيفرة.

## الأخطاء الشائعة في مخرجات المساعد [#common-pitfalls-ai-assistants-fall-into]

أكثر الأعطال الصامتة شيوعًا غياب `[ExternallyVisible]` عن دالة يستهدفها مكوّن Button، إذ تبدو الشيفرة سليمة وتُصرَّف وتُرفَع، لكن النقر على الزر لا يُحدث أثرًا. ويُكشَف هذا الخطأ بمراجعة كل دالة يستهدفها `Button.onClick` في الشيفرة الناتجة للتأكّد من وجود السمة عليها.

لا يتاح استدعاء `UnityEngine.Input.GetKey(...)` إلا في نصوص العوالم. أمّا في العناصر القابلة للاستدعاء والأفاتارات فيُستخدم `CVR.CVRInput.GetButtonDown(CVRButton.X)`، أو تُقرأ قيم المحورين `CVRInput.Movement` و`Look`.

لا تتاح `System.IO.File` ولا `StreamReader` ولا `Path.Combine`، إذ يجري حفظ البيانات بين الجلسات عبر `WasmScripting.FileStorage`. وقد يختلق المساعد دالة باسم `FileStorage.WriteAllText`، بينما لا تتاح للكتابة إلا `WriteFile(name, Span<byte>)` وصيغة تحميل زائد تتلقّى الوسيط `offset`. ولا يشمل الربط `HttpClient` أو `UnityWebRequest`، إذ تتيح CVR طلبات HTTP بإذن خاص بالعالم، كما توضح صفحة `/wasm/world-permissions/`.

لا يفيد تعميم `async Task` على الشيفرة، لأن البيئة الضيفة تعمل بخيط تنفيذ واحد. وتعمل `async/await` من دون إتاحة تنفيذ متوازٍ، ولا تتوفّر خيوط عمل. ومع أن استدعاء `UnityEngine.Object.Find` و`GameObject.Find` متاح وقت التشغيل، فهاتان الدالتان بطيئتان ويُستحسن تجنّبهما، إذ يؤدّي إسناد المراجع في لوحة Inspector إلى أداء أفضل.

قد تقترح الأدوات المدرّبة على UdonSharp في VRChat استدعاءات وسمات مثل `Networking.LocalPlayer.IsUserInVR()` و`[UdonSynced]` و`RequestSerialization()` و`SendCustomNetworkEvent`، وهي غير متاحة هنا. وترد البدائل اللازمة لنقل النصوص البرمجية في [مقابلات UdonSharp](/wasm/udonsharp-mapping/). وينطبق القيد على حدث التفاعل `override void Interact()` في VRChat أيضًا، إذ لا مقابل مباشر له في WASM. وللتعامل مع التفاعل، يُربط `CVRInteractable` بالدالة عبر UnityEvent وتُضاف إليها السمة `[ExternallyVisible]`.

قد يتوقّع المساعد أيضًا أن تحفظ `[WasmSerialized]` حالة وقت التشغيل بين استدعاءات الدوال. وتقتصر وظيفة السمة على الحفظ والتحميل، فيما تُخزَّن حالة وقت التشغيل في حقول عادية.

## قائمة التحقّق قبل النشر [#verification-checklist-before-you-ship]

1. تحقّق من أن تعريف الصنف يحمل `public partial` وأن الصنف يرث من `WasmScripting.WasmBehaviour`.
2. تأكّد من أن كل دالة يستهدفها مستمع دائم لـ UnityEvent معلنة بصفتها `public` وتحمل السمة `[ExternallyVisible]`، وطابِق الأسماء المضبوطة في لوحة Inspector مع الأسماء الواردة في النص البرمجي حرفيًا.
3. تأكّد من خلوّ الشيفرة من استيراد `System.IO` أو `System.Net` أو `System.Reflection.Emit`، ومن أنماط الاستخدام المكثّف لـ `System.Threading.Tasks`.
4. طابِق كل استدعاء لواجهة Unity أو CVR مع مدخل في `/wasm/api/cvr-bindings/` أو `/wasm/api/unity-surface/`. ولإجراء مراجعة سريعة، زوّد المساعد بالنص البرمجي وصفحات المرجع في السياق نفسه، واطلب منه الإشارة إلى أيّ استدعاء لا يجد له مدخلًا.
5. تحقّق من أن شيفرة الاتصال عبر الشبكة تستخدم `BufferWriter` و`BufferReader`، وأنها تطابق `sender` مع المصدر المتوقّع عند الاستلام، سواء أكان صاحب سلطة التحكّم المحدَّد بأدنى معرّف شبكة، أم اللاعب الذي استدعى العنصر، أم معرّف الهدف، أم مصدرًا آخر.
6. اقتصر في استخدام `[WasmSerialized]` على الحقول التي يلزم الاحتفاظ بقيمها عند الحفظ والتحميل، واستبعد العدّادات ومصفوفات selected[].
7. تأكّد من خلوّ الشيفرة من الأسرار المكتوبة فيها مباشرةً، فنموذج التهديد هو نفسه في Lua، ويصل كل بايت من النص البرمجي إلى كل عميل.

## معالجة تعثّر المساعد [#what-to-do-when-the-ai-is-stuck]

يفيد تزويد المساعد بتعريفات CCK الصورية التي تشير إليها صفحات الربط، مثل `CVR.Player`، إذ ترد فيها التوقيعات الفعلية للدوال. وإذا لم يكفِ ذلك، يمكن طلب برنامج اختبار صغير لا يستخدم سوى العضوين أو الأعضاء الثلاثة محلّ الشكّ، ثم رفعه إلى اللعبة. وكلّما صغر النص البرمجي، أمكن تحديد المشكلة بسرعة أكبر.

عند حدوث مشكلة في توجيه الاستدعاءات، يمكن لصق أسطر `[RewireUnityEvents]` من سجل البناء ليطّلع عليها المساعد. فإذا تميّز الزر بصريًا عند مرور المؤشّر فوقه من دون أن يطلق الحدث عند النقر، فعادةً ما يظهر أثر المشكلة في تلك الأسطر.

إذا صُرِّف النص البرمجي لكن سلوكه داخل اللعبة جاء على غير المتوقّع، يُزوَّد المساعد بسجل اللعبة `Player.log`. ويشرح [قسم مساعدي الذكاء الاصطناعي في صفحة أخطاء التصريف وتنقيح الأخطاء](/wasm/errors-and-debugging/#for-ai-assistants) خطوات العمل ومكان السجل والأسطر التي ينبغي البحث عنها.

إذا استمرّ تعثّر الأداة، فقد تدفع مراجعة ثانية من أداة أخرى بالعمل إلى الأمام، إذ تختلف المسائل التي تغفل عنها Claude وGemini وChatGPT.

## مراجع ذات صلة [#see-also]

يشرح [دليل البدء السريع](/wasm/quickstart/) كتابة نص برمجي يدويًا، وتغطّي صفحة [كتابة النصوص البرمجية](/wasm/authoring/) دورة الحياة كاملةً. وتفصّل صفحة [إعادة توصيل أحداث Unity](/wasm/unity-events-rewiring/) آلية `[ExternallyVisible]`، فيما تشرح صفحة [الأذونات](/wasm/permissions/) تقسيم الربط بين أداتَي الربط وكيفية التحقّق من المالك والنطاق. وتخدم صفحة [مقابلات UdonSharp](/wasm/udonsharp-mapping/) المساعدين ومنشئي المحتوى المعتادين على VRChat، وتعرض صفحة [الأمثلة](/wasm/examples/) أساليب برمجية يمكن للمساعد التعلّم منها.
