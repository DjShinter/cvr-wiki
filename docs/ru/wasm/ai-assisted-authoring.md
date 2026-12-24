---
title: "Создание скриптов с помощью ИИ"
description: "Как с помощью Claude, Gemini, ChatGPT или локальной модели в Ollama подготовить скрипт WASM, который собирается и работает в CVR. Правила песочницы, готовая системная инструкция и список проверок."
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

Чтобы ИИ-помощник мог написать рабочий скрипт WASM для CVR, ему нужно заранее сообщить, что разрешено в песочнице. Передайте помощнику системную инструкцию и перечень привязок к API CVR из этого руководства, а готовый скрипт проверьте по списку в конце страницы. Чаще всего сбой связан с отсутствием `[ExternallyVisible]`, использованием приёмов из VRChat или попыткой вызвать в скрипте предмета либо аватара API, доступный только в мирах.

NativeAOT компилирует скрипт на C# в модуль `.wasm`, который клиент CVR запускает в [Wasmtime](https://wasmtime.dev). Хост предоставляет небольшой, строго определённый набор API, однако ИИ-помощники часто рассчитывают на всю базовую библиотеку .NET. В результате код, который компилируется в обычном проекте C#, может не пройти проверку валидатора при сборке в CCK или ничего не сделать в игре, не сообщив об ошибке.

## Документация в формате Markdown [#give-the-assistant-the-raw-pages]

Инструменты чтения веб-страниц часто возвращают краткое изложение без блоков кода, поэтому передавайте помощнику ссылки на версии в Markdown. Чтобы получить такую ссылку, добавьте `.md` к адресу страницы (например, https://cvr.wiki/wasm/api/cvr-input.md). Полные тексты разделов доступны по адресам https://cvr.wiki/wasm/llms-full.txt и https://cvr.wiki/wasm/api/llms-full.txt, а указатель страниц находится по адресу https://cvr.wiki/llms.txt. Если нужен скрипт для предмета, передайте помощнику руководство [«Скрипты для предметов»](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). Это самый краткий источник с нужными сведениями о доступности отдельных членов Physics, Camera, Input и API CVR и с рабочим примером проверки попадания лучом.

## Системная инструкция перед написанием кода [#what-the-ai-must-understand-before-it-writes-a-line]

Вставьте приведённый ниже текст в инструкции проекта Claude, в контекст Gem в Gemini, в раздел Custom Instructions в ChatGPT или в директиву `SYSTEM` файла Modelfile в Ollama. Помощник будет использовать этот текст как системную инструкцию.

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

## Привязки API CVR в текущей версии CCK [#cvr-specific-binding-surface-snapshot]

> Перечень относится к CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86), поэтому сверяйте его после каждого обновления CCK. API Unity описан в [каталоге привязок](/wasm/api/bindings-surface/), где отдельно отмечены типы, доступные только в мирах.

Большую часть API предоставляет Unity. Типы Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D и другие работают так, как описано в документации Unity, за исключением вызовов, которые действуют только в мирах и ничего не делают в предметах и аватарах. Ниже приведены классы, которые добавляет CVR и которых поэтому нет в справочнике Unity. По всем остальным типам помощнику следует сверяться с этим справочником.

По таблицам можно проверить, есть ли у типа нужный член, какие аргументы он принимает и что возвращает. Если задача сложная, перед написанием кода передайте помощнику ссылки на справочные страницы, где нужные вызовы описаны подробнее.

### Базовый класс и службы среды выполнения в пространстве имён `WasmScripting` [#wasmscripting-namespace-base-behaviour-and-runtime-services]

Классы скриптов наследуются от `WasmBehaviour`.

| Член типа | Сигнатура | Примечания |
|---|---|---|
| `[ExternallyVisible]` (атрибут метода) | нет | Нужен каждому открытому методу, назначенному постоянным обработчиком события Unity или вызываемому через `TriggerScriptEvent`. Без него вызов ничего не делает. |
| `[WasmSerialized]` (атрибут поля) | нет | Сохраняет значение поля, чтобы его можно было загрузить. Для состояния между вызовами обработчиков атрибут не нужен. |

Через `Networking` клиенты, на которых запущен один и тот же контент, обмениваются сообщениями. Этот API доступен в мирах, предметах и аватарах, причём в скриптах аватаров работают все его вызовы, поскольку они обходятся без проверки доступа.

| Член типа | Сигнатура |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)` (событие, которому можно назначить обработчик) |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player` (в текущей сборке игры это заглушка, которая не возвращает реального игрока. Используйте [выбор игрока с наименьшим сетевым идентификатором](/wasm/networking/#authority-patterns)) |
| `Ping` | свойство `int` |
| `GetServerStartTime` | `() → long` (мс с начала эпохи Unix) |
| `GetServerUptime` | `() → long` (мс) |
| `SendType` | перечисление `Unreliable`, `UnreliableSequenced`, `Reliable` (первые два варианта отправляются без гарантии доставки) |

Чтобы упаковать данные сообщения в байты, используется класс `BufferWriter`, реализующий `IDisposable`, а для распаковки служит `BufferReader` (`ref struct`). Полное описание обоих типов приведено на странице [«BufferReader и BufferWriter»](/wasm/api/buffer-reader-writer/).

| Член типа | Сигнатура |
|---|---|
| Конструктор `BufferWriter` | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`, где `T : unmanaged` |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| Конструктор `BufferReader` | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

API `FileStorage` устроен по принципу хранилища «ключ-значение» и доступен только в мирах, если выдано разрешение `WorldPermissions.FileStorageApiAllowed`. Игра хранит файлы в `ChilloutVR/WorldData/<worldId>/LocalStorage/` внутри локальной папки данных приложения. В текущей сборке для создания файла дополнительно требуется `FileStorageReadRawFiles`, при чтении несуществующего файла через `ReadFile` возникает исключение, а `WriteFile` при смещении больше нуля дописывает данные в конец файла. Эти особенности описаны на странице [«Файловое хранилище»](/wasm/file-storage/).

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

Через `WorldPermissions` скрипт может запросить у пользователя разрешения во время выполнения.

| Член типа | Сигнатура |
|---|---|
| `CurrentPermissions` | статическое свойство `WorldPermissions` (текущие выданные разрешения) |
| `Request` | `static (WorldPermissions permissions) → void` (один раз за сеанс) |
| Поля: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (по умолчанию 4 МБ) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

С помощью `WasmUtils` скрипт определяет свой контекст выполнения. Значение каждого контекста поясняется на странице `/wasm/permissions/`.

| Член типа | Сигнатура |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, задаётся при сборке символом `CVR_SCRIPTING_CONTEXT_*` без вызова хоста) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (в мирах `Any`, у игрока, разместившего предмет, `Self`, у остальных `Other`, в аватарах `None` в текущей сборке игры) |

### Игровой API в пространстве имён `CVR` [#cvr-namespace-game-side-surface]

Через статический класс `LocalPlayer` скрипты миров и предметов получают доступ к игроку, запустившему этот клиент. В скриптах аватаров работают только `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` и методы чтения `CharacterController`, поскольку в них нет проверки доступа.

| Член типа | Сигнатура |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (камера должна находиться внутри вашего контента) |
| `Respawn` | `() → void` |

За перемещение локального игрока и его взаимодействие с физикой отвечает статический класс `LocalPlayer.CharacterController`. У класса около 140 членов, и все они перечислены в [справочнике по LocalPlayer.CharacterController](/wasm/api/character-controller/).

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
| Чтение и запись настроек ходьбы, полёта, плавания, прыжка, гравитации и опорной поверхности | `GetMaxWalkSpeed()`, `SetJumpImpulse(float)`, `SetOverrideGravity(...)` и другие |

Дескриптор `Player` может указывать как на локального, так и на удалённого игрока.

| Член типа | Сигнатура |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string` (требует разрешения `AccessUserIdentity`) |
| `GetUsername` | `() → string` (без отдельного разрешения) |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void` (в этой сборке вызывают исключение `NotImplementedException`) |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

Дескрипторы `Avatar`, `Prop` и `Portal` дают доступ к пользовательскому контенту, а их методы чтения именуются по шаблону `Get*()`.

| Член типа | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps` (статические методы) | `() → Avatar[]` | `() → Prop[]` | нет |
| `GetCurrentAvatar` / `GetCurrentProp` (статические методы) | `() → Avatar` | `() → Prop` | нет |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | свойство `Spawner → Player` |
| `GetName` / `GetContentId` | оба `() → string` | оба `() → string` | нет |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | то же | свойства `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | нет | нет | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | нет | нет | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | нет | нет | `() → bool` |
| `Destroy` | нет | `() → void` | нет |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | нет |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | оба | оба | нет |

`AvatarPoint` обозначает точку обзора или точку голоса игрока. Точка обзора в иерархии подчинена кости головы аватара и поворачивается вместе с ней, поэтому её направление может расходиться с направлением камеры. Для наведения по экранному прицелу используйте `Camera.main`. Подробнее об этом в разделе [«AvatarPoint» справочника по функциям хоста CVR](api/cvr-bindings.md#avatarpoint).

| Член типа | Сигнатура |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

Дескриптор `World` указывает на текущий мир и доступен только в скриптах миров. В текущей сборке игры обращение к любому его члену вызывает исключение `NotImplementedException`, поэтому либо перехватывайте его, либо воздержитесь от вызовов этого API.

| Член типа | Сигнатура |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | свойство `string` |

Доступ к статическому классу `WorldSettings` есть только у скриптов миров.

| Член типа | Сигнатура |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Статический класс `CVRInput` позволяет считывать ввод игрока из скриптов любого типа контента. Игра применяет переопределения ввода через методы `Set*`, только если они вызваны в виртуальной машине мира при обработке `OnInputReady`. Условия вызова описаны на странице [«CVRInput»](/wasm/api/cvr-input/).

| Член типа | Сигнатура |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft` (и варианты `Last*` / `*Delta`) | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | `(float) → void` у всех |
| Перечисление `CVRButton` (флаги, `ulong`) | `Jump`, `Sprint`, `InteractRight`, `InteractLeft`, `GripRight`, `GripLeft` |

В CCK по-прежнему есть заглушки `CVRCamera`, `CVRPlayerCamera` и `CVRPortableCamera`, однако в указанных версиях CCK и игры привязок к их членам нет. Поэтому не используйте эти классы в скриптах. Подробнее об ограничении на странице [«CVRCamera»](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| Член типа | Сигнатура |
|---|---|
| `IsDestroyed` (метод расширения для `object`) | `() → bool` (возвращает true, если прокси `UnityEngine.Object` указывает на уничтоженный ресурс) |

Здесь перечислены все привязки, специфичные для CVR. Остальные вызовы в коде помощника должны относиться к стандартному API UnityEngine или к описанному выше API `WasmScripting`. Любой вызов за пределами этих API будет вымышленным, и помощник должен отказаться от его использования.

## Справочные материалы для помощника [#urls-to-feed-the-ai-or-have-it-fetch]

Сведения на этих страницах стоит включить в контекст задачи.

| Страница | Что на ней найдёт помощник |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | Все функции хоста модуля импорта `CVR`, сгруппированные по назначению. |
| `/wasm/api/unity-surface/` | Доступная часть API Unity, около 280 привязок. |
| `/wasm/api/not-exposed/` | Ограничения песочницы. Помогает сразу понять, почему, например, не работает `File.WriteAllText`. |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`, `[ExternallyVisible]` и другие атрибуты. |
| `/wasm/events/` | Точные имена и сигнатуры событий из перечисления `ScriptEvent`. |
| `/wasm/permissions/` | Различия между компоновщиками и проверки владельца и области доступа. |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`, `AccessUserIdentity` и другие разрешения. |
| `/wasm/unity-events-rewiring/` | Как работает `[ExternallyVisible]` и что происходит без него. |
| `/wasm/serialization/` | Как работает `[WasmSerialized]`, какие данные сохраняются и какие нужны только во время выполнения. |
| `/wasm/networking/` | Перегрузки `Networking.SendMessage`, примеры работы с `BufferWriter` и `BufferReader`, типы отправки. |
| `/wasm/api/buffer-reader-writer/` | Точный синтаксис упаковки и распаковки данных. Помощники часто выдумывают перегрузки. |
| `/wasm/errors-and-debugging/` | Все идентификаторы ошибок валидатора и способы их исправить. Здесь же описано, как читать журнал игры, когда скрипт компилируется, но не работает. |
| `/wasm/examples/` и `/wasm/examples/ports/` | Рабочие примеры, в том числе перенос скриптов с UdonSharp на WASM. |

Если помощник умеет читать веб-страницы (Claude через WebFetch, Gemini с опорой на результаты поиска или ChatGPT с поиском в интернете), попросите его открыть эти страницы и отвечать по документации, не полагаясь на обучающие данные.

## Настройка отдельных помощников [#tool-specific-notes]

### Claude [#claude]

Поместите блок с ограничениями в инструкции проекта и добавьте в него раздел «Справочные материалы» с нужными адресами. Включите WebFetch и укажите, что перед ответом на вопросы об API Claude должен прочитать страницу с привязками.

Claude склонен добавлять XML-комментарии на несколько абзацев, поэтому попросите его писать только однострочные комментарии, без строк документации и блоков `<summary>`. Обычно достаточно показать один пример с `BufferWriter` и `BufferReader`, чтобы в дальнейшем Claude правильно упаковывал и распаковывал сообщения.

### Gemini [#gemini]

Блок с ограничениями можно сохранить в настройках Gem. Gemini раньше Claude начинает снова предлагать `System.Net.Http`, поэтому через каждые несколько сообщений просите его заново свериться с документацией. Для такой сверки подходит адрес общедоступного справочника.

Gemini иногда смешивает методы класса `Player` из CVR с методами `VRCPlayerApi` из VRChat, поэтому проверяйте такие вызовы с самого начала.

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

Добавьте блок с ограничениями в Custom Instructions или в инструкции проекта. Модели o1 и o3 с режимом рассуждения хорошо справляются с планированием таблицы тегов сообщений, поэтому попросите их описать формат данных при передаче до написания кода. Для скрипта в одном файле подходит 4o, а при разработке нескольких компонентов WASM лучше сначала попросить модель составить план.

### Ollama и локальные модели [#ollama--local-models]

Поместите блок с ограничениями в директиву `SYSTEM` файла Modelfile и формулируйте его кратко, поскольку локальные модели быстрее теряют контекст. Для задач сложнее простого скрипта выбирайте модели примерно от 8 млрд параметров.

Если задача крупная, поручайте модели по одному этапу за раз. Сначала определите, какие привязки понадобятся, затем переходите к написанию кода и его проверке. Для каждого этапа по отдельности достаточно меньшего окна контекста, чем для всех трёх сразу.

## Шаблон сообщения для отдельной задачи [#a-user-message-prompt-template]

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

Если модель сначала перечислит нужные привязки и дождётся подтверждения, большинство вымышленных вызовов API можно будет выявить ещё до написания кода.

## Типичные ошибки ИИ-помощников [#common-pitfalls-ai-assistants-fall-into]

Самый частый сбой без сообщения об ошибке связан с отсутствием `[ExternallyVisible]` у метода, назначенного кнопке Button. При этом код выглядит исправным, компилируется и загружается, но кнопка не реагирует на нажатие. Найдите в коде помощника все методы, на которые ссылается `Button.onClick`, и проверьте наличие атрибута у каждого из них.

У `UnityEngine.Input.GetKey(...)` есть привязка только для скриптов миров. В скриптах предметов и аватаров используйте `CVR.CVRInput.GetButtonDown(CVRButton.X)` или считывайте значения осей `CVRInput.Movement` и `Look`.

Поскольку `System.IO.File`, `StreamReader` и `Path.Combine` недоступны, сохраняйте данные через `WasmScripting.FileStorage`. Некоторые помощники предлагают несуществующий метод `FileStorage.WriteAllText`, хотя для записи предусмотрены только `WriteFile(name, Span<byte>)` и перегрузка с параметром `offset`. У `HttpClient` и `UnityWebRequest` тоже нет привязок, а для работы с HTTP в CVR нужно разрешение мира, описанное на странице `/wasm/world-permissions/`.

Модуль выполняется в одном потоке, сколько бы методов ни использовали `async Task`. Конструкция `async/await` поддерживается, однако задачи не выполняются параллельно, поскольку рабочие потоки недоступны. Методы `UnityEngine.Object.Find` и `GameObject.Find` можно вызывать во время выполнения, но такой поиск медленный, поэтому ссылки лучше заранее назначить в Inspector.

Помощники, обученные на примерах UdonSharp для VRChat, нередко предлагают `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` и `SendCustomNetworkEvent`, хотя в скриптах WASM для CVR эти средства недоступны. При переносе скриптов сверяйтесь с [таблицей соответствий между UdonSharp и WASM](/wasm/udonsharp-mapping/). Поскольку обработчика взаимодействия VRChat `override void Interact()` в WASM тоже нет, настройте событие UnityEvent компонента `CVRInteractable` так, чтобы оно вызывало метод с атрибутом `[ExternallyVisible]`.

Помощники также ошибочно используют `[WasmSerialized]` для хранения состояния между вызовами методов. Атрибут относится только к сохранению и загрузке, поэтому состояние, которое нужно лишь во время выполнения, храните в обычных полях.

## Проверка перед публикацией [#verification-checklist-before-you-ship]

1. Убедитесь, что класс объявлен с модификаторами `public partial` и наследуется от `WasmScripting.WasmBehaviour`.
2. Проверьте, что каждый метод, на который ссылается постоянный обработчик UnityEvent, объявлен как `public` и помечен `[ExternallyVisible]`, а его имя в Inspector в точности совпадает с именем в скрипте.
3. Убедитесь, что скрипт не импортирует `System.IO`, `System.Net` или `System.Reflection.Emit` и не использует сложные схемы на основе `System.Threading.Tasks`.
4. Сверьте каждый вызов API Unity или CVR с записью в `/wasm/api/cvr-bindings/` или `/wasm/api/unity-surface/`. Для быстрой выборочной проверки передайте помощнику скрипт вместе со страницами привязок и попросите отметить все вызовы, которые он не может найти в справочнике.
5. Проверьте, что сетевой код использует `BufferWriter` и `BufferReader`, а при получении сообщения сверяет `sender` с ожидаемым источником. В зависимости от задачи им может быть игрок с наименьшим сетевым идентификатором, который управляет общим состоянием, игрок, разместивший предмет, или игрок с заданным идентификатором.
6. Оставьте `[WasmSerialized]` только на полях, значения которых действительно нужно восстановить после сохранения и загрузки. Счётчикам и массивам selected[] этот атрибут не нужен.
7. Проверьте, что в коде нет жёстко заданных секретов. Модель угроз здесь такая же, как в Lua, поскольку каждый байт скрипта передаётся всем клиентам.

## Что делать, если помощник не может решить задачу? [#what-to-do-when-the-ai-is-stuck]

Покажите помощнику указанные на страницах привязок заглушки CCK, например `CVR.Player`, поскольку в них приведены точные сигнатуры методов. Если этого недостаточно, попросите помощника написать минимальный проверочный скрипт с двумя или тремя привязками, в которых есть сомнения, и загрузите его. Чем меньше скрипт, тем быстрее удастся найти причину сбоя.

Если обработчик не вызывается, скопируйте для помощника строки с меткой `[RewireUnityEvents]` из журнала сборки. В этом журнале обычно можно найти причину, по которой кнопка подсвечивается при наведении, но не реагирует на нажатие.

Если скрипт компилируется, но в игре работает не так, как задумано, передайте помощнику журнал игры `Player.log`. В разделе [«Для ИИ-помощников» руководства по отладке](/wasm/errors-and-debugging/#for-ai-assistants) описан порядок диагностики, в том числе поиск журнала и нужных строк в нём.

Если один помощник по-прежнему не справляется, попробуйте другой. У Claude, Gemini и ChatGPT разные слабые места, поэтому при повторном разборе другой помощник часто замечает то, что упустил первый.

## См. также [#see-also]

В руководстве [«Быстрый старт»](/wasm/quickstart/) показано, как написать скрипт вручную, а на странице [«Создание скрипта WASM»](/wasm/authoring/) описан его жизненный цикл целиком. Страница [«Перенастройка событий Unity»](/wasm/unity-events-rewiring/) подробно объясняет работу `[ExternallyVisible]`, а [«Разрешения и контроль доступа»](/wasm/permissions/) знакомит с различиями между компоновщиками и проверками владельца и области доступа. При переносе скриптов из VRChat и автору, и помощнику пригодится [таблица соответствий UdonSharp и CVR WASM](/wasm/udonsharp-mapping/), а [рабочие примеры](/wasm/examples/) помогут помощнику подобрать подходящие приёмы.
