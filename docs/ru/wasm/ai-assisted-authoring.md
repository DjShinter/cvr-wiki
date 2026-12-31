---
title: "Создание скриптов с помощью ИИ"
description: "Рабочие скрипты WASM для ChilloutVR с помощью Claude, Gemini, ChatGPT или локальной модели: правила песочницы, системная инструкция и список проверок."
tags: [wasm, ai, authoring]
sourceHash: "9bedf9135059"
---

ИИ-помощники умеют писать скрипты WASM для CVR, если заранее объяснить им ограничения песочницы. Передайте помощнику системную инструкцию и приведённый ниже перечень API CVR, а затем проверьте полученный код по списку в конце страницы. Большинство неполадок в таких скриптах связано с отсутствием `[ExternallyVisible]`, привычными приёмами из VRChat или вызовом API миров из скриптов предметов и аватаров.

Скрипты WASM для CVR пишутся на C# и заранее компилируются в модуль WebAssembly, который игра запускает в песочнице. Скрипту доступен небольшой, строго определённый набор API. ИИ-помощники часто рассчитывают на полноценную библиотеку .NET и весь API Unity. Такой код может компилироваться в обычном проекте C#, но не проходить сборку в CCK или не работать в игре без каких-либо сообщений об ошибках.

## Документация в формате Markdown [#give-the-assistant-the-raw-pages]

Инструменты чтения веб-страниц часто возвращают краткое содержание отрисованной страницы без блоков кода. Передавайте помощнику ссылки на исходные тексты Markdown. Добавьте `.md` к адресу любой страницы (например, https://cvr.wiki/wasm/api/cvr-input.md). Полные тексты разделов доступны по адресам https://cvr.wiki/wasm/llms-full.txt и https://cvr.wiki/wasm/api/llms-full.txt, указатель страниц находится по адресу https://cvr.wiki/llms.txt. Для скрипта предмета достаточно руководства [«Скрипты для предметов»](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md), в котором указана доступность отдельных членов Physics, Camera, Input и API CVR и приведён рабочий пример проверки попадания лучом.

## Системная инструкция для написания кода [#what-the-ai-must-understand-before-it-writes-a-line]

Вставьте следующий текст в инструкции проекта Claude, в контекст Gem в Gemini, в Custom Instructions в ChatGPT или в директиву `SYSTEM` файла Modelfile в Ollama.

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

## Доступный API CVR (текущее состояние) [#cvr-specific-binding-surface-snapshot]

> Перечень составлен для CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86). Сверяйте его после каждого выпуска CCK. API Unity перечислен в [каталоге привязок](/wasm/api/bindings-surface/), где отмечены типы, доступные только в мирах.

Большая часть доступного API относится к Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D и остальные классы работают согласно документации Unity, однако члены, предназначенные только для миров, в предметах и аватарах не действуют. Ниже перечислены классы, добавленные CVR, поэтому в документации Unity их нет. При работе с остальным API помощнику следует ориентироваться на документацию Unity. В таблицах собраны основные сведения о наличии членов, их аргументах и возвращаемых значениях. Более подробное описание есть на справочных страницах каждого API. Передавайте помощнику ссылки на них перед написанием сложного кода.

### Пространство имён `WasmScripting`: базовый компонент и средства среды выполнения [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Все скрипты наследуются от базового класса `WasmBehaviour`.

| Член типа | Сигнатура | Примечания |
|---|---|---|
| `[ExternallyVisible]` (атрибут методов) | нет | Обязателен для любого публичного метода, вызываемого постоянным обработчиком события Unity или через `TriggerScriptEvent`. Без атрибута вызов не действует. |
| `[WasmSerialized]` (атрибут полей) | нет | Переносит в сборку значение закрытого поля из редактора, не показывая само поле в окне Inspector. Для полей, настраиваемых там, используйте `[SerializeField]`. Атрибут не предназначен для сохранений или состояния во время выполнения. |

Класс `BufferWriter` (`IDisposable`) и структура `BufferReader` (`ref struct`) упаковывают и распаковывают байты сообщений. Полное описание на странице [«BufferReader и BufferWriter»](/wasm/api/buffer-reader-writer/).

| Член типа | Сигнатура |
|---|---|
| Конструктор `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)` с ограничением `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Конструктор `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

API `FileStorage` напоминает хранилище пар «ключ-значение» и доступен только в мирах при наличии разрешения `WorldPermissions.FileStorageApiAllowed`. Файлы находятся в `ChilloutVR/WorldData/<worldId>/LocalStorage/` внутри локальной папки данных приложения. В текущей сборке игры для создания файла дополнительно требуется `FileStorageReadRawFiles`, вызов `ReadFile` с именем несуществующего файла вызывает исключение, а `WriteFile` при смещении больше нуля дописывает данные в конец файла. Подробнее на странице [«Файловое хранилище»](/wasm/file-storage/).

| Член типа | Сигнатура |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

Через `WorldPermissions` скрипт запрашивает разрешения у пользователя во время выполнения.

| Член типа | Сигнатура |
|---|---|
| `CurrentPermissions` | статический член `WorldPermissions` (текущие выданные разрешения) |
| `Request` | `static (WorldPermissions permissions) → void` (запрос показывается не чаще одного раза за загрузку мира, см. [«Разрешения мира»](/wasm/world-permissions/)) |
| Поля: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (по умолчанию 4 МБ) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

С помощью `WasmUtils` скрипт узнаёт свой контекст выполнения. Значение каждого контекста описано на странице `/wasm/permissions/`. В сборках Release исключения игры передаются скрипту как `WasmRemoteException`, а в сборках Debug они вложены в другие исключения. Перехватывайте `Exception` и обращайтесь к `GetBaseException()` (см. раздел [об исключениях в скрипте](/wasm/errors-and-debugging/#exceptions-in-your-script)).

| Член типа | Сигнатура |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, задаётся при сборке символом `CVR_SCRIPTING_CONTEXT_*` без обращения к игре) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (в мирах `Any`, в предметах `Self` у разместившего предмет игрока и `Other` у остальных, в аватарах `None` в текущей сборке игры) |

### Игровой API в пространстве имён `CVR` [#cvr-namespace-game-side-surface]

Через `Networking` клиенты с одним и тем же контентом обмениваются сообщениями. В игре этот тип и `SendType` находятся в пространстве имён `CVR`, а в версии API CCK для компиляции в Unity они находятся в `WasmScripting`, поэтому указывайте обе директивы `using`. Сетевой обмен работает в мирах, предметах и аватарах, в том числе в скриптах аватаров. Однако экземпляр аватара на клиенте игрока, использующего этот аватар, не может отправлять сообщения другим его экземплярам (см. [«Сетевой обмен»](/wasm/networking/#avatar-scripts)).

| Член типа | Сигнатура |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (событие с назначаемым обработчиком) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (заглушка в текущей сборке игры, не возвращает реального игрока. Используйте [схему с наименьшим сетевым идентификатором](/wasm/networking/#authority-patterns)) |
| `Ping` | свойство `int` |
| `GetServerStartTime` | `() → long` (возвращает 0 в текущей сборке игры) |
| `GetServerUptime` | `() → long` (в текущей сборке игры возвращает текущее время Unix в миллисекундах по часам самого игрока) |
| `SendType` | перечисление: `Unreliable`, `UnreliableSequenced`, `Reliable` (первые два используют ненадёжную доставку) |

Статический класс `LocalPlayer` представляет игрока, запустившего этот клиент. Класс доступен в мирах и предметах. В аватарах работают только следующие члены: `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` и методы чтения `CharacterController`.

| Член типа | Сигнатура |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (камера должна находиться в собственном контенте скрипта) |
| `Respawn` | `() → void` |

Статический класс `LocalPlayer.CharacterController` управляет движением локального игрока и его взаимодействием с физикой. У него около 140 членов, полный перечень приведён на странице [LocalPlayer.CharacterController](/wasm/api/character-controller/).

| Член типа | Сигнатура |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` и перегрузка без поворота |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | см. справочную страницу |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| Чтение и запись настроек ходьбы, полёта, плавания, прыжка, гравитации и опоры | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)` и другие |

Дескриптор `Player` указывает на локального или удалённого игрока.

| Член типа | Сигнатура |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (требуется разрешение `AccessUserIdentity`) |
| `GetUsername` | `() → string` (разрешение не требуется) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (вызывают исключение в этой сборке. Перехватывайте `Exception`, а не `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Типы `Avatar`, `Prop` и `Portal` представляют дескрипторы пользовательского контента. Имена их методов чтения имеют вид `Get*()`.

| Член типа | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (статические) | `() → Avatar[]` | `() → Prop[]` | нет |
| `GetCurrentAvatar` / `GetCurrentProp` (статические) | `() → Avatar` | `() → Prop` | нет |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | свойство `Spawner → Player` |
| `GetName` / `GetContentId` | оба `() → string` | оба `() → string` | нет |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | то же | свойства `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | нет | нет | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | нет | нет | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | нет | нет | `() → bool` |
| `Destroy` | нет | `() → void` | нет |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | нет |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | оба | оба | нет |

Тип `AvatarPoint` обозначает точку обзора или точку голоса игрока. Точка обзора привязана к кости головы аватара, поэтому её направление вперёд определяется поворотом кости и может отличаться от направления камеры. Для прицеливания по перекрестию используйте `Camera.main`. Подробнее в [разделе AvatarPoint справочника API CVR](api/cvr-bindings.md#avatarpoint).

| Член типа | Сигнатура |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Дескриптор `World` указывает на текущий мир и доступен только в мирах. В текущей сборке игры вызов любого его члена из скрипта мира вызывает исключение. В журнале указано `NotImplementedException`, но скрипт получает `WasmRemoteException`, которое в сборке Debug вложено в другое исключение. Перехватывайте `Exception` или обходите этот API.

| Член типа | Сигнатура |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | свойство `string` |

Статический класс `WorldSettings` доступен только в мирах.

| Член типа | Сигнатура |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Статический класс `CVRInput` позволяет считывать ввод игрока в любом типе контента. Переопределение ввода методами `Set*` действует только при вызове из скрипта мира внутри `OnInputReady`. Подробнее на странице [CVRInput](/wasm/api/cvr-input/).

| Член типа | Сигнатура |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (и варианты `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | по `(float) → void` |
| Перечисление `CVRButton` (флаги, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

Типы `CVRCamera`, `CVRPlayerCamera` и `CVRPortableCamera` есть только в версии API CCK, используемой при компиляции Unity. В API для сборки скрипта WASM этих типов нет, поэтому скрипт с ними компилируется в Unity, а затем выдаёт ошибку сборки CCK (`CS0246` или `CS0103`, либо `CS0234` при записи `CVR.CVRCamera`). Используйте `Camera.main` и собственные камеры (подробнее на странице [«Камеры CVR»](/wasm/api/cvr-camera/)). Метод `CVRUtils.CrashVM()` принудительно останавливает скрипты контента. Он доступен только при сборке WASM, поэтому помещайте его в блок `#if CVR_SCRIPTING_ENVIRONMENT`.

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Член типа | Сигнатура |
|---|---|
| `IsDestroyed` (метод расширения для `object`) | `() → bool` (возвращает true, если объект, на который указывает ссылка, уничтожен. Проверка `obj == null` даёт тот же результат) |

Это полный перечень API, специфичного для CVR. Остальные вызовы, предложенные ИИ, относятся либо к стандартному UnityEngine, либо к описанному выше `WasmScripting`, либо к вымышленному API. Помощник должен отказываться от написания кода с несуществующими вызовами.

## Справочные материалы для ИИ [#urls-to-feed-the-ai-or-have-it-fetch]

Следующие страницы стоит включить в контекст задачи.

| Страница | Что на ней найдёт помощник |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Все члены API CVR, сгруппированные по назначению. |
| `/wasm/api/unity-surface/` | Работа API Unity в скриптах: какие объекты можно изменять, типы и члены только для миров, ограничения безопасности и имена из Unity 2022, которые нужно использовать. |
| `/wasm/api/types/` | Отдельная страница для каждого типа со всеми доступными членами и условиями их применения, например `/wasm/api/types/unityengine/transform/`. |
| `/wasm/api/not-exposed/` | Запреты песочницы. Помогает сразу выяснить, почему, например, не работает `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` и другие атрибуты. |
| `/wasm/events/` | Точные имена и сигнатуры событий. |
| `/wasm/permissions/` | Допустимые вызовы и доступ к объектам в скриптах миров, предметов и аватаров. |
| `/wasm/world-permissions/` | Запрос у игрока разрешений `AccessUserIdentity`, `FileStorageApiAllowed` и квоты хранилища, обработка частичного согласия. |
| `/wasm/unity-events-rewiring/` | Подробное описание `[ExternallyVisible]` и последствий его отсутствия. |
| `/wasm/serialization/` | Работа `[WasmSerialized]` и перенос значений из окна Inspector в скрипт. |
| `/wasm/networking/` | Перегрузки `Networking.SendMessage`, приёмы работы с `BufferWriter` и `BufferReader`, типы отправки. |
| `/wasm/api/buffer-reader-writer/` | Точный синтаксис упаковки и распаковки данных (ИИ часто выдумывает перегрузки). |
| `/wasm/errors-and-debugging/` | Все идентификаторы ошибок валидатора со способами исправления и порядок чтения журнала игры при сбоях успешно собранного скрипта. |
| `/wasm/examples/` и `/wasm/examples/ports/` | Рабочие примеры, в том числе перенос скриптов с UdonSharp на WASM. |

Если помощник умеет читать веб-страницы (Claude через WebFetch, Gemini с опорой на результаты поиска или ChatGPT с поиском в интернете), поручите ему открыть эти адреса и пользоваться документацией вместо сведений из обучающих данных.

## Особенности отдельных помощников [#tool-specific-notes]

| Помощник | Куда поместить блок ограничений | На что обратить внимание |
| --- | --- | --- |
| Claude | Инструкции проекта с адресами в отдельном разделе «References» того же блока. Включите WebFetch и поручите читать страницу привязок перед ответом на вопросы об API. | Claude пишет длинные XML-комментарии документации. Попросите его ограничиться однострочными комментариями без блоков `<summary>`. После одного примера с `BufferWriter` и `BufferReader` он обычно хорошо справляется с этими операциями. |
| Gemini | Gem. Хорошо работает привязка ответов к общедоступной странице документации. | Gemini довольно быстро снова начинает предлагать `System.Net.Http`, поэтому через несколько сообщений поручайте ему ещё раз свериться с документацией. Он также путает `Player` из CVR с `VRCPlayerApi` из VRChat. |
| ChatGPT (GPT-4o, o1, o3, 4.5) | Custom Instructions или Project. | Модели с режимом рассуждения хорошо проектируют таблицу тегов сообщений. Запросите формат данных при передаче до написания кода. Для скриптов в одном файле подходит 4o, а крупные задачи лучше начинать с плана. |
| Ollama и локальные модели | Краткая инструкция в директиве `SYSTEM` файла Modelfile, поскольку локальные модели быстрее теряют контекст. | Для задач сложнее простейшего скрипта избегайте моделей с числом параметров менее примерно 8 млрд. Крупные задачи делите на этапы (выбор API, написание, проверка кода), каждый из которых помещается в небольшое окно контекста. |

## Шаблон пользовательского сообщения [#a-user-message-prompt-template]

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

Если попросить модель сначала перечислить привязки и дождаться подтверждения, большинство несуществующих API можно обнаружить ещё до написания кода.

## Типичные ошибки ИИ-помощников [#common-pitfalls-ai-assistants-fall-into]

Чаще всего причиной сбоя без сообщения об ошибке становится отсутствие `[ExternallyVisible]` у метода, назначенного кнопке Button. Код выглядит исправным, компилируется и загружается, но нажатия на кнопку ничего не делают. Найдите в полученном от ИИ коде все методы, на которые ссылается `Button.onClick`, и проверьте наличие атрибута у каждого.

Для `UnityEngine.Input.GetKey(...)` есть привязка только в скриптах миров. В предметах и аватарах используйте `CVR.CVRInput.GetButtonDown(CVRButton.X)` или считывайте значения осей `CVRInput.Movement` и `Look`.

API `System.IO.File`, `StreamReader` и `Path.Combine` недоступны. Для долговременного хранения данных предусмотрен `WasmScripting.FileStorage`, причём только в скриптах миров. Некоторые помощники выдумывают метод `FileStorage.WriteAllText`, хотя для записи есть лишь `WriteFile(name, Span<byte>)` и перегрузка с параметром `offset`. API `HttpClient` и `UnityWebRequest` тоже недоступны. В текущей сборке игры у скриптов нет HTTP API, разрешение мира на HTTP лишь сохраняется.

Повсеместное применение `async Task` не помогает, поскольку скрипты выполняются в одном потоке. Конструкция `async/await` работает, но не обеспечивает параллельного выполнения, а рабочие потоки недоступны. У методов `GameObject.Find` и `Transform.Find` есть привязки (у семейства `FindObjectOfType` их нет), однако поиск медленный. Лучше заранее назначить ссылки в окне Inspector.

ИИ, обученный на UdonSharp для VRChat, часто предлагает `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` и `SendCustomNetworkEvent`, которые здесь неприменимы. Для переноса кода служит [таблица соответствий UdonSharp и WASM](/wasm/udonsharp-mapping/). События взаимодействия VRChat `override void Interact()` в WASM тоже нет. Настройте `CVRInteractable` на вызов метода через UnityEvent с атрибутом `[ExternallyVisible]`.

Помощники также ошибочно полагают, что `[WasmSerialized]` сохраняет состояние между вызовами методов или посещениями мира. Этот атрибут лишь переносит в сборку значение закрытого поля из редактора. Состояние во время выполнения хранится в обычных полях, а для данных, которые должны сохраниться до следующего посещения, используется `FileStorage`.

## Проверка перед публикацией [#verification-checklist-before-you-ship]

1. Убедитесь, что класс объявлен как `public partial` и наследуется от `WasmScripting.WasmBehaviour`.
2. Проверьте, что каждый метод, на который ссылается постоянный обработчик UnityEvent, объявлен как `public` и имеет атрибут `[ExternallyVisible]`, а имена, назначенные в окне Inspector, в точности совпадают с именами в скрипте.
3. Убедитесь, что скрипт не импортирует `System.IO`, `System.Net` или `System.Reflection.Emit` и не использует сложные конструкции на основе `System.Threading.Tasks`.
4. Сверьте каждый вызов API Unity и CVR с соответствующим членом на странице в разделе `/wasm/api/types/` или на странице `/wasm/api/cvr-bindings/`. Для быстрой выборочной проверки передайте ИИ скрипт и эти страницы и попросите отметить вызовы, которых он не найдёт в справочнике.
5. Проверьте, что сетевой код использует `BufferWriter` и `BufferReader`, а при получении сообщения сверяет `sender` с ожидаемым источником (игрок с наименьшим сетевым идентификатором, управляющий общим состоянием, игрок, разместивший предмет, целевой идентификатор и т. п.) и проверяет длину сообщения перед чтением.
6. Проверьте наличие `[SerializeField]` у закрытых полей, значения которых задаются в окне Inspector, и отсутствие `[WasmSerialized]` у счётчиков и массивов selected[].
7. Убедитесь, что в коде нет жёстко заданных секретов. Модель угроз такая же, как у Lua: каждый байт скрипта передаётся всем клиентам.
8. Убедитесь, что ни один скрипт не добавляет собственный класс `WasmBehaviour` через `AddComponent<T>()`, поскольку в текущей сборке игры это вызывает исключение. Добавьте скрипт на нужный объект в Unity, снимите флажок компонента, если он должен быть изначально выключен, и включайте его из кода через `enabled = true`.
9. Проверьте работу в самой игре помимо режима Play Mode в Unity. Для мира используйте Build & Test, предмет загрузите и разместите в мире (в текущей сборке игры Build & Test не размещает предметы). Сетевой обмен и код, предназначенный только для владельца, проверяйте на загруженном контенте со вторым клиентом.

## Что делать, если ИИ не справляется? [#what-to-do-when-the-ai-is-stuck]

Покажите помощнику справочник API CVR с точными сигнатурами типов CVR (например, `CVR.Player`). Для члена Unity передайте страницу его типа, где указано наличие привязки и есть ссылка на документацию Unity. Если этого недостаточно, попросите написать минимальный проверочный скрипт с двумя или тремя привязками, которые вызывают сомнения, и загрузите его. Чем меньше скрипт, тем быстрее найдётся причина неполадки.

Если обработчик не вызывается, передайте ИИ строки с меткой `[RewireUnityEvents]` из журнала сборки. В них обычно видна причина, по которой кнопка подсвечивается при наведении, но на нажатие не реагирует.

Если скрипт компилируется, но в игре ведёт себя неправильно, передайте ИИ журнал игры `Player.log`. В разделе [для ИИ-помощников руководства по ошибкам компиляции и отладке](/wasm/errors-and-debugging/#for-ai-assistants) описано, как найти журнал, какие строки искать и в каком порядке проводить диагностику.

Если один помощник так и не нашёл решения, попробуйте другого. У Claude, Gemini и ChatGPT разные слабые места, и повторный разбор другим помощником часто помогает продолжить работу.

## См. также [#see-also]

В руководстве [«Быстрый старт»](/wasm/quickstart/) описано ручное написание скрипта, а на странице [«Создание скрипта WASM»](/wasm/authoring/) весь его жизненный цикл. На странице [«Перенастройка событий Unity»](/wasm/unity-events-rewiring/) подробно разобран `[ExternallyVisible]`, а на странице [«Разрешения и контроль доступа»](/wasm/permissions/) описаны допустимые вызовы и доступ к объектам для каждого типа контента. При переходе с VRChat и авторам, и ИИ пригодится [таблица соответствий UdonSharp и WASM](/wasm/udonsharp-mapping/). На странице [«Примеры»](/wasm/examples/) собраны рабочие приёмы, на которых может учиться помощник.
