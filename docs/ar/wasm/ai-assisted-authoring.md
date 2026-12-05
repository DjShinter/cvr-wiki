---
title: "كتابة النصوص البرمجية بمساعدة الذكاء الاصطناعي"
description: "كيف تستعين بـ Claude أو Gemini أو ChatGPT أو نموذج Ollama محلي لكتابة نصوص WASM تُصرّف وتعمل في CVR، مع قواعد البيئة المعزولة وتعليمات نظام جاهزة للصق وقائمة للتحقق من النتيجة."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

يمكن لمساعد الذكاء الاصطناعي كتابة نصوص WASM لـ CVR إذا وضّحت له ما تسمح به البيئة المعزولة قبل أن يبدأ. أعطه تعليمات النظام أدناه وقائمة الواجهات الخاصة بـ CVR، ثم راجع ما يكتبه وفق قائمة التحقق قرب نهاية الصفحة. ترجع معظم مشكلات هذه النصوص إلى أسباب متكرّرة، منها إغفال `[ExternallyVisible]`، أو استخدام أساليب مألوفة من VRChat، أو استدعاء واجهات مخصّصة للعوالم داخل عنصر قابل للاستدعاء أو شخصية افتراضية.

يصرّف NativeAOT شيفرة C# الخاصة بنصوص WASM في CVR إلى وحدة `.wasm` تعمل داخل [Wasmtime](https://wasmtime.dev) في عميل CVR. الواجهات التي يتيحها المضيف محدودة ومعروفة. وقد يفترض مساعد الذكاء الاصطناعي أن مكتبة .NET الأساسية (BCL) متاحة بكاملها، فيكتب شيفرة تُصرّف في مشروع C# عادي لكن ترفضها أداة التحقق عند البناء في CCK، أو لا تنفّذ شيئًا وقت التشغيل من دون إظهار خطأ.

## أعطِ المساعد الصفحات بصيغتها الأصلية

غالبًا ما تجلب أدوات الويب ملخّصًا للصفحة المعروضة وتحذف كتل الشيفرة، لذا وجّه المساعد إلى نسخ Markdown. أضف `.md` إلى عنوان أي صفحة (مثل https://cvr.wiki/wasm/api/cvr-input.md)، أو أعطه https://cvr.wiki/wasm/llms-full.txt وhttps://cvr.wiki/wasm/api/llms-full.txt لقراءة الأقسام كاملة، وhttps://cvr.wiki/llms.txt لفهرس الصفحات. إذا كنت تكتب نصًا لعنصر قابل للاستدعاء، فإن [دليل برمجة العناصر القابلة للاستدعاء](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) هو أقصر مرجع يغطّي ما تحتاج إليه. يبيّن توفّر كل عضو في Physics وCamera وInput وواجهات CVR، ويقدّم مثالًا يعمل لفحص الإصابة بشعاع.

## ما ينبغي أن يعرفه المساعد قبل أن يكتب الشيفرة

الصق النص التالي في تعليمات النظام. استخدم تعليمات المشروع في Claude أو سياق Gem في Gemini أو Custom Instructions في ChatGPT أو `SYSTEM` في ملف Modelfile الخاص بـ Ollama.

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
    needs special treatment.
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

## الواجهات المربوطة الخاصة بـ CVR (لقطة مرجعية)

> تخصّ هذه اللقطة CCK 4.0.3-Preview.2-WASM (وحدة WASM 0.0.86)، فراجعها عند صدور كل إصدار جديد من CCK. تجد واجهات Unity في صفحة [الأنواع والأعضاء المربوطة](/wasm/api/bindings-surface/)، التي تبيّن أيضًا الأنواع المخصّصة للعوالم.

معظم الواجهات المتاحة من Unity. تعمل Camera وMesh وAnimator وNavMeshAgent وRectTransform وAudioSource وMaterial وTexture2D وغيرها كما يصفها توثيق Unity، مع مراعاة أن الأعضاء المخصّصة للعوالم لا تنفّذ شيئًا في العناصر القابلة للاستدعاء والشخصيات الافتراضية. الأصناف أدناه من إضافات CVR، لذلك لا تجدها في توثيق Unity. وجّه المساعد إلى توثيق Unity لبقية الواجهات.

يبيّن كل جدول الأعضاء المتاحة وما تستقبله وما تعيده. ولكل واجهة صفحة تشرحها بالتفصيل، فأعطِ المساعد روابطها قبل أن تطلب منه كتابة نص معقّد.

### نطاق الأسماء `WasmScripting` ومكوّن التشغيل الأساسي وخدمات بيئة التشغيل

`WasmBehaviour` هو الصنف الأساسي الذي ترث منه نصوصك البرمجية.

| العضو | التوقيع | ملاحظات |
|---|---|---|
| `[ExternallyVisible]` (سمة للدوال) | لا يوجد | مطلوبة لكل دالة عامة تستهدفها أحداث Unity الدائمة أو `TriggerScriptEvent`. في غيابها، لا ينفّذ الاستدعاء شيئًا. |
| `[WasmSerialized]` (سمة للحقول) | لا يوجد | تحفظ قيمة الحقل لاستعادتها عند التحميل. استخدم الحقول العادية لحالة وقت التشغيل بين الاستدعاءات الراجعة. |

تنقل `Networking` الرسائل بين العملاء الذين يشغّلون المحتوى نفسه. تتوفّر في العوالم والعناصر القابلة للاستدعاء والشخصيات الافتراضية. وبما أن استدعاءاتها لا تتحقّق من صلاحية الوصول، فهي تعمل أيضًا في النصوص البرمجية للشخصيات الافتراضية.

| العضو | التوقيع |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (حدث يقبل الإسناد) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (تنفيذ صوري في بنية اللعبة الحالية لا يعيد لاعبًا فعليًا. استخدم [اختيار صاحب أدنى معرّف شبكة](/wasm/networking/#authority-patterns)) |
| `Ping` | خاصية من نوع `int` |
| `GetServerStartTime` | `() → long` (بالمللي ثانية وفق توقيت Unix) |
| `GetServerUptime` | `() → long` (بالمللي ثانية) |
| `SendType` | تعداد بقيم `Unreliable` و`UnreliableSequenced` و`Reliable` (يستخدم الخياران الأولان إرسالًا غير موثوق) |

يعبّئ `BufferWriter` (صنف يطبّق `IDisposable`) بايتات الرسائل ويفكّ `BufferReader` (بنية من نوع `ref struct`) تعبئتها. راجع [BufferReader وBufferWriter](/wasm/api/buffer-reader-writer/) للمرجع الكامل.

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

تقتصر واجهة `FileStorage` على العوالم، وتعمل مثل مخزن مفاتيح وقيم تقريبًا، وتخضع لإذن `WorldPermissions.FileStorageApiAllowed`. تجد الملفات في `ChilloutVR/WorldData/<worldId>/LocalStorage/` داخل مجلد بيانات التطبيقات المحلية. في بنية اللعبة الحالية، يتطلّب إنشاء ملف إذن `FileStorageReadRawFiles` أيضًا، وتطرح `ReadFile` استثناءً إذا مرّرت إليها اسم ملف غير موجود، وتكتب `WriteFile` في نهاية الملف كاملًا إذا تجاوزت الإزاحة 0. راجع [تخزين الملفات](/wasm/file-storage/) للتفاصيل.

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

تطلب `WorldPermissions` من المستخدم منح الأذونات وقت التشغيل.

| العضو | التوقيع |
|---|---|
| `CurrentPermissions` | `WorldPermissions` على مستوى النوع (الأذونات الممنوحة حاليًا) |
| `Request` | `static (WorldPermissions permissions) → void` (مرة واحدة في كل جلسة) |
| الحقول: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (القيمة الافتراضية 4 MB) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

تعرّف `WasmUtils` النص البرمجي بالسياق الذي يعمل فيه. تجد شرح كل سياق في `/wasm/permissions/`.

| العضو | التوقيع |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar، يحدّده تعريف `CVR_SCRIPTING_CONTEXT_*` وقت البناء من دون استدعاء المضيف) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (في العوالم `Any`، وفي العناصر القابلة للاستدعاء `Self` لدى اللاعب الذي استدعى العنصر و`Other` لدى غيره، وفي الشخصيات الافتراضية `None` في بنية اللعبة الحالية) |

### نطاق الأسماء `CVR` والواجهات التي تتيحها اللعبة

يمثّل `LocalPlayer` (على مستوى النوع) اللاعب الذي يشغّل هذا العميل. يتوفّر في العوالم والعناصر القابلة للاستدعاء. وفي الشخصيات الافتراضية، لا تعمل إلا الأعضاء التي لا تتحقّق من صلاحية الوصول، وهي `PlayerObject` و`GetPlaySpaceScale` و`GetPlaySpaceOffset` ودوال القراءة في `CharacterController`.

| العضو | التوقيع |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (يجب أن تكون الكاميرا داخل محتواك) |
| `Respawn` | `() → void` |

يتولّى `LocalPlayer.CharacterController` (على مستوى النوع) حركة اللاعب المحلي وفيزياءها. يضم نحو 140 عضوًا تجدها كلها في [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| العضو | التوقيع |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` وصيغة تحميل زائد بلا دوران |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | راجع الصفحة |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| قراءة إعدادات المشي والطيران والسباحة والقفز والجاذبية والأرض وضبطها | `GetMaxWalkSpeed()`، `SetJumpImpulse(float)`، `SetOverrideGravity(...)`، وغيرها |

`Player` مرجع إلى لاعب بعيد أو إلى اللاعب المحلي.

| العضو | التوقيع |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (يتطلّب `AccessUserIdentity`) |
| `GetUsername` | `() → string` (لا يتطلّب إذنًا) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (تطرح كلتاهما `NotImplementedException` في هذه البنية) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

الأنواع `Avatar` و`Prop` و`Portal` مراجع إلى محتوى المستخدم، وتتبع أسماء دوالها صيغة `Get*()`.

| العضو | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (على مستوى النوع) | `() → Avatar[]` | `() → Prop[]` | غير متاح |
| `GetCurrentAvatar` / `GetCurrentProp` (على مستوى النوع) | `() → Avatar` | `() → Prop` | غير متاح |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | الخاصية `Spawner → Player` |
| `GetName` / `GetContentId` | كلتاهما `() → string` | كلتاهما `() → string` | غير متاح |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | التوقيع نفسه | الخاصيتان `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | غير متاح | غير متاح | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | غير متاح | غير متاح | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | غير متاح | غير متاح | `() → bool` |
| `Destroy` | غير متاح | `() → void` | غير متاح |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | غير متاح |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | كلتاهما | كلتاهما | غير متاح |

يشير `AvatarPoint` إلى نقطة رؤية اللاعب أو نقطة صدور صوته. تتبع نقطة الرؤية عظم رأس الشخصية الافتراضية، لذا يحاذي اتجاهها الأمامي اتجاه العظم وقد يختلف عن اتجاه الكاميرا. استخدم `Camera.main` للتصويب وفق علامة التصويب. راجع [قسم AvatarPoint في دوال مضيف CVR](api/cvr-bindings.md#avatarpoint) للتفاصيل.

| العضو | التوقيع |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` مرجع إلى العالم الحالي، ولا يتوفّر إلا في العوالم. يطرح كل عضو فيه `NotImplementedException` في بنية اللعبة الحالية. التقط الاستثناء إذا استدعيت أحد أعضائه، أو تجنّب الاستدعاء.

| العضو | التوقيع |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | خاصية من نوع `string` |

تعمل `WorldSettings` على مستوى النوع، وتقتصر على العوالم.

| العضو | التوقيع |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

توفّر `CVRInput` (على مستوى النوع) مدخلات اللاعب لكل أنواع المحتوى. لا تصل تغييرات `Set*` إلى اللعبة إلا إذا استدعيتها من آلة العالم الافتراضية داخل `OnInputReady`. راجع [CVRInput](/wasm/api/cvr-input/).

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
| تعداد `CVRButton` (أعلام، `ulong`) | `Jump`، `Sprint`، `InteractRight`، `InteractLeft`، `GripRight`، `GripLeft` |

ما زالت `CVRCamera` و`CVRPlayerCamera` و`CVRPortableCamera` موجودة في CCK كأصناف ذات تنفيذ صوري، لكن لا يربط CCK ولا بنية اللعبة الحالية أيًا من أعضائها. تجنّب استخدامها (راجع [CVRCamera](/wasm/api/cvr-camera/) للتفاصيل).

### `WasmScripting.ProxyExtensions`

| العضو | التوقيع |
|---|---|
| `IsDestroyed` (دالة امتداد لـ `object`) | `() → bool` (تعيد true عندما يشير كائن وسيط لـ `UnityEngine.Object` إلى أصل أُتلف) |

هذه جميع الواجهات الخاصة بـ CVR. إذا اقترح المساعد استدعاءً غير مدرج هنا، فتحقّق من وجوده ضمن واجهات UnityEngine أو `WasmScripting` القياسية المذكورة أعلاه، واطلب منه الامتناع عن استخدام واجهات يختلقها.

## عناوين الصفحات التي تعطيها للمساعد أو تطلب منه جلبها

تستحق الصفحات التالية تخصيص جزء من نافذة السياق لها.

| الصفحة | ما تقدّمه للمساعد |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | كل دوال المضيف في وحدة الاستيراد `CVR`، مرتّبة حسب الفئة. |
| `/wasm/api/unity-surface/` | الجزء المتاح فعليًا من واجهة Unity، ويضم نحو 280 ربطًا. |
| `/wasm/api/not-exposed/` | ما تحجبه البيئة المعزولة. تجنّبك الصفحة تكرار أسئلة مثل «لماذا لا تعمل `File.WriteAllText`؟». |
| `/wasm/api/available-attributes/` | سمات مثل `[WasmSerialized]` و`[ExternallyVisible]`. |
| `/wasm/events/` | أسماء الأحداث وتوقيعاتها الدقيقة من التعداد `ScriptEvent`. |
| `/wasm/permissions/` | الفرق بين رابط العوالم ورابط العناصر القابلة للاستدعاء، وفحوص المالك والنطاق. |
| `/wasm/world-permissions/` | أذونات مثل `FileStorageApiAllowed` و`AccessUserIdentity`. |
| `/wasm/unity-events-rewiring/` | شرح كامل لـ `[ExternallyVisible]` وما يحدث عند غيابها. |
| `/wasm/serialization/` | كيف تعمل `[WasmSerialized]`، وكيف تميّز حالة وقت التشغيل من الحالة التي تُحفظ. |
| `/wasm/networking/` | صيغ التحميل الزائد لـ `Networking.SendMessage`، وأمثلة استخدام `BufferWriter` و`BufferReader`، وأنواع الإرسال. |
| `/wasm/api/buffer-reader-writer/` | صيغة تعبئة البيانات وفكّها بدقّة، إذ كثيرًا ما تختلق أدوات الذكاء الاصطناعي صيغ تحميل زائد. |
| `/wasm/errors-and-debugging/` | كل معرّفات أداة التحقق وكيفية معالجة أخطائها، وطريقة قراءة سجل اللعبة عندما يُصرّف النص البرمجي ويخفق في العمل. |
| `/wasm/examples/` و`/wasm/examples/ports/` | أمثلة تطبيقية، منها تحويل نصوص UdonSharp إلى WASM. |

إذا كانت أداتك تستطيع تصفّح الويب (Claude عبر WebFetch أو Gemini عبر الاستناد إلى مصادر الويب أو ChatGPT عبر التصفّح)، فاطلب منها جلب هذه العناوين مباشرةً عوض الاعتماد على بيانات التدريب.

## ملاحظات حسب الأداة

### Claude

ضع القيود في تعليمات المشروع، وأضف العناوين في قسم «المراجع» ضمن التعليمات نفسها. فعّل WebFetch واطلب من Claude قراءة صفحة الواجهات المربوطة قبل الإجابة عن أسئلة واجهة البرمجة.

يميل Claude إلى إضافة تعليقات توثيق XML تمتد عدة فقرات. اطلب منه أن يكتفي بتعليق من سطر واحد، ويتجنّب السلاسل النصية للتوثيق وكتل `<summary>`. يكفي عادةً أن يرى مثالًا واحدًا على `BufferWriter` و`BufferReader` ليستخدمهما جيدًا.

### Gemini

يمكنك وضع القيود في Gem. يميل Gemini إلى العودة إلى حلول من قبيل «سأستخدم `System.Net.Http`» أسرع من Claude، فذكّره بالمراجع كل بضع رسائل. أعطه عنوان التوثيق العام ليستند إليه.

يخلط Gemini أحيانًا بين صنف `Player` في CVR و`VRCPlayerApi` في VRChat ويخلط بين دوالهما. راجع هذا مبكرًا.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

ضع القيود في Custom Instructions أو في Project. تجيد نماذج الاستدلال (o1 وo3) تخطيط جدول وسوم الرسائل، فاطلب منها وصف صيغة البيانات المرسلة قبل كتابة الشيفرة. يناسب 4o النصوص البرمجية التي تتألف من ملف واحد. إذا كان التصميم أطول ويضم عدة مكوّنات تشغيل، ابدأ بالتخطيط قبل كتابة الشيفرة.

### Ollama والنماذج المحلية

ضع القيود في `SYSTEM` داخل Modelfile وأوجزها، فالنماذج المحلية تفقد تفاصيل السياق أسرع. إذا تجاوز النص البرمجي أبسط الحالات، فتجنّب النماذج التي يقلّ حجمها عن نحو 8B من المعاملات.

قسّم العمل الأكبر إلى مراحل. حدّد واجهات البرمجة أولًا، ثم اكتب الشيفرة، ثم راجعها. تحتاج كل مرحلة إلى نافذة سياق أصغر من النافذة اللازمة لتنفيذ المراحل الثلاث دفعة واحدة.

## قالب لرسالة المستخدم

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

اطلب من النموذج سرد الواجهات المربوطة وانتظار تأكيدك قبل كتابة الشيفرة. بهذه الخطوة تكتشف معظم الاستدعاءات المختلقة مسبقًا.

## أخطاء شائعة لدى مساعدي الذكاء الاصطناعي

أشيع عطل صامت هو غياب `[ExternallyVisible]` عن دالة يستهدفها Button. تبدو الشيفرة سليمة وتُصرّف وتُرفع، ثم تضغط الزر فلا يحدث شيء. ابحث في الشيفرة التي كتبها المساعد عن كل دالة يستهدفها `Button.onClick`، وتأكّد من وجود السمة عليها.

تقتصر `UnityEngine.Input.GetKey(...)` على النصوص البرمجية للعوالم. في العناصر القابلة للاستدعاء والشخصيات الافتراضية، استخدم `CVR.CVRInput.GetButtonDown(CVRButton.X)` أو اقرأ محوري `CVRInput.Movement` و`Look`.

لا تتوفّر `System.IO.File` ولا `StreamReader` ولا `Path.Combine`. استخدم `WasmScripting.FileStorage` لحفظ البيانات بين الجلسات. تختلق بعض الأدوات دالة مساعدة باسم `FileStorage.WriteAllText`، بينما المتاح هو `WriteFile(name, Span<byte>)` وصيغة تحميل زائد بمعامل `offset`. كذلك لا يشمل الربط `HttpClient` أو `UnityWebRequest`. يتيح CVR استخدام HTTP بإذن خاص بالعالم، كما توضّح صفحة `/wasm/world-permissions/`.

تعمل البيئة الضيفة بخيط تنفيذ واحد، لذا لن يفيدك استخدام `async Task` في كل مكان. يمكنك استخدام `async/await`، لكنه لا يتيح التنفيذ المتوازي، ولا تتوفّر خيوط عمل. يمكنك أيضًا استدعاء `UnityEngine.Object.Find` و`GameObject.Find` وقت التشغيل، لكنهما بطيئتان. أسند المراجع في Inspector لتحصل على أداء أفضل.

قد تقترح الأدوات المدرّبة على UdonSharp الخاص بـ VRChat استدعاءات وسمات مثل `Networking.LocalPlayer.IsUserInVR()` و`[UdonSynced]` و`RequestSerialization()` و`SendCustomNetworkEvent`، وكلها غير متاحة هنا. راجع [مقابلات UdonSharp](/wasm/udonsharp-mapping/) عند تحويل النصوص البرمجية. وينطبق الأمر كذلك على حدث التفاعل `override void Interact()` الذي يخصّ VRChat. في WASM، وصّل `CVRInteractable` بالدالة عبر UnityEvent وأضف إليها `[ExternallyVisible]`.

قد يفترض المساعد أيضًا أن `[WasmSerialized]` تحفظ حالة وقت التشغيل بين استدعاءات الدوال. هذه السمة للحفظ والتحميل فقط. ضع حالة وقت التشغيل في الحقول العادية.

## قائمة التحقق قبل النشر

1. تأكّد من أن تعريف الصنف يتضمّن `public partial` وأنه يرث من `WasmScripting.WasmBehaviour`.
2. تأكّد من أن كل دالة يستهدفها مستمع دائم لـ UnityEvent معرّفة بـ `public` وتحمل `[ExternallyVisible]`، وأن التوصيلات في Inspector تطابق الأسماء في النص البرمجي تمامًا.
3. تحقّق من خلو الشيفرة من استيراد `System.IO` أو `System.Net` أو `System.Reflection.Emit`، ومن أنماط الاستخدام المعقّدة لـ `System.Threading.Tasks`.
4. تحقّق من أن لكل استدعاء لواجهة Unity أو CVR مدخلًا مطابقًا في `/wasm/api/cvr-bindings/` أو `/wasm/api/unity-surface/`. للمراجعة السريعة، أعطِ المساعد النص البرمجي وصفحات الواجهات المربوطة، واطلب منه تحديد أي استدعاء لا يجد له مرجعًا.
5. تحقّق من أن شيفرة الشبكة تستخدم `BufferWriter` و`BufferReader` وتقارن `sender` بالمصدر المتوقّع عند الاستلام، كصاحب أدنى معرّف شبكة إذا كانت له سلطة التحكّم، أو اللاعب الذي استدعى العنصر، أو معرّف الهدف.
6. احصر `[WasmSerialized]` في الحقول التي تحتاج فعلًا إلى الاحتفاظ بقيمها بعد الحفظ وإعادة التحميل، واستبعد العدّادات ومصفوفات selected[].
7. تحقّق من خلو الشيفرة من أي أسرار مكتوبة فيها مباشرةً. نموذج التهديد هو نفسه في Lua، إذ يصل كل بايت من النص البرمجي إلى كل عميل.

## ماذا تفعل إذا تعثّر المساعد

أرِ المساعد أصناف التنفيذ الصوري في CCK التي تشير إليها صفحات الربط (مثل `CVR.Player`)، ففيها التوقيعات الفعلية للدوال. إذا ظلّت المشكلة، اطلب منه كتابة برنامج اختبار صغير يستخدم واجهتين أو ثلاثًا من الواجهات التي تشكّ فيها، ثم ارفع البرنامج. كلما صغر النص البرمجي، سهل تحديد سبب المشكلة.

إذا تعثّر تنفيذ الاستدعاءات، الصق سطور `[RewireUnityEvents]` من سجل البناء ليقرأها المساعد. إذا أضاء الزر عند تمرير المؤشّر فوقه وظلّ بلا استجابة عند الضغط، فغالبًا ما تجد أثر المشكلة في تلك السطور.

إذا صُرّف النص البرمجي لكن سلوكه داخل اللعبة خالف ما تتوقّعه، فأعطِ المساعد سجل اللعبة `Player.log`. يشرح [قسم مساعدي الذكاء الاصطناعي في صفحة أخطاء التصريف وتنقيح الأخطاء](/wasm/errors-and-debugging/#for-ai-assistants) الخطوات ومكان السجل والسطور التي ينبغي البحث عنها.

إذا تعثّرت أداة، جرّب أخرى. تختلف مواطن الضعف بين Claude وGemini وChatGPT، وقد تكشف مراجعة ثانية ما فات الأداة الأولى.

## راجع أيضًا

يشرح [دليل البدء السريع](/wasm/quickstart/) كتابة نص برمجي يدويًا، وتشرح صفحة [كتابة النصوص البرمجية](/wasm/authoring/) دورة العمل كاملة. وتفصّل صفحة [إعادة توصيل أحداث Unity](/wasm/unity-events-rewiring/) عمل `[ExternallyVisible]`، وتبيّن صفحة [الأذونات](/wasm/permissions/) الفرق بين الرابطين وكيفية التحقق من المالك والنطاق. وتفيد صفحة [مقابلات UdonSharp](/wasm/udonsharp-mapping/) الأدوات ومنشئي المحتوى المعتادين على VRChat، وفي صفحة [الأمثلة](/wasm/examples/) أنماط برمجية يمكن للمساعد التعلّم منها.
