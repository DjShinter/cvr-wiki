---
title: "Создание скриптов с помощью ИИ"
description: "Как с помощью Claude, Gemini, ChatGPT или локальной модели Ollama написать рабочий скрипт WASM для CVR. Правила песочницы, готовая системная инструкция и порядок проверки скрипта."
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

ИИ-помощники могут писать скрипты WASM для CVR, если заранее объяснить им, что разрешает песочница. Передайте помощнику системную инструкцию и перечень API CVR ниже, а результат сверьте со списком проверок в конце страницы. Чаще всего скрипт не работает, потому что помощник забыл `[ExternallyVisible]`, перенёс привычный приём из VRChat или использовал в предмете или аватаре вызов, доступный только в мире.

NativeAOT компилирует скрипт WASM для CVR из C# в модуль `.wasm`, который клиент CVR запускает в [Wasmtime](https://wasmtime.dev). Хост предоставляет небольшой, строго определённый набор API. ИИ-помощники часто рассчитывают на всю базовую библиотеку .NET и пишут код, который компилируется в обычном проекте C#. При сборке в CCK такой код может не пройти проверку валидатора, а в игре может ничего не делать без сообщения об ошибке.

## Передайте помощнику страницы в Markdown

Инструменты чтения веб-страниц часто возвращают краткое изложение и пропускают блоки кода. Давайте помощнику ссылки на копии в Markdown. Добавьте `.md` к адресу страницы (например, https://cvr.wiki/wasm/api/cvr-input.md) или передайте ссылки на целые разделы https://cvr.wiki/wasm/llms-full.txt и https://cvr.wiki/wasm/api/llms-full.txt и указатель страниц https://cvr.wiki/llms.txt. Для скрипта предмета достаточно начать с короткого [Руководства по скриптам для предметов](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md). В нём указано, какие члены Physics, Camera, Input и API CVR доступны, и приведён рабочий пример проверки попадания лучом.

## Что помощник должен знать до написания кода

Вставьте этот текст в системную инструкцию. В Claude это инструкции проекта, в Gemini контекст Gem, в ChatGPT Custom Instructions, а в Ollama директива `SYSTEM` в Modelfile.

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

## Привязки API CVR для текущей версии

> Перечень составлен для CCK 4.0.3-Preview.2-WASM (модуль WASM 0.0.86). Сверяйте его после выхода каждой новой версии CCK. Привязки Unity перечислены в [каталоге привязок](/wasm/api/bindings-surface/), где отмечены типы, доступные только в мирах.

Большая часть API взята из Unity. Camera, Mesh, Animator, NavMeshAgent, RectTransform, AudioSource, Material, Texture2D и остальные типы ведут себя так, как описано в документации Unity. При этом члены, доступные только в мирах, ничего не делают в предметах и аватарах. Ниже перечислены классы, которые добавлены в CVR и отсутствуют в документации Unity. По остальным типам помощник может обращаться к справочнику Unity.

В таблицах указано, какие члены есть у каждого типа, что они принимают и что возвращают. Для более сложных задач сначала дайте помощнику ссылки на страницы отдельных API с подробным описанием.

### Пространство имён `WasmScripting`, базовый класс скриптов и функции среды выполнения

Ваши скрипты наследуются от базового класса `WasmBehaviour`.

| Член типа | Сигнатура | Примечания |
|---|---|---|
| `[ExternallyVisible]` (атрибут метода) | нет | Нужен каждому открытому методу, назначенному постоянным обработчиком события Unity или вызываемому через `TriggerScriptEvent`. Без него вызов ничего не делает. |
| `[WasmSerialized]` (атрибут поля) | нет | Сохраняет значение поля, чтобы его можно было загрузить. Для состояния между вызовами обработчиков атрибут не нужен. |

`Networking` передаёт сообщения между клиентами, на которых работает один и тот же контент. API доступен в мирах, предметах и аватарах. Его вызовы не проверяют доступ, поэтому работают и в скриптах аватаров.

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

`BufferWriter` (класс, реализующий `IDisposable`) упаковывает байты сообщения, а `BufferReader` (`ref struct`) распаковывает их. Полный справочник приведён на странице [BufferReader и BufferWriter](/wasm/api/buffer-reader-writer/).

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

`FileStorage` доступен только в мирах с разрешением `WorldPermissions.FileStorageApiAllowed` и работает примерно как хранилище «ключ-значение». Файлы находятся в `ChilloutVR/WorldData/<worldId>/LocalStorage/` внутри локальной папки данных приложения. В текущей сборке игры для создания файла также требуется `FileStorageReadRawFiles`. Вызов `ReadFile` с именем несуществующего файла вызывает исключение, а `WriteFile` со смещением больше 0 дописывает данные в конец файла. Подробности приведены на странице [Файловое хранилище](/wasm/file-storage/).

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

`WorldPermissions` запрашивает у пользователя разрешения во время выполнения.

| Член типа | Сигнатура |
|---|---|
| `CurrentPermissions` | статическое свойство `WorldPermissions` (текущие выданные разрешения) |
| `Request` | `static (WorldPermissions permissions) → void` (один раз за сеанс) |
| Поля: `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` (по умолчанию 4 МБ) · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

Через `WasmUtils` скрипт узнаёт, в каком контексте он выполняется. Значения контекстов описаны на странице `/wasm/permissions/`.

| Член типа | Сигнатура |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext` (World / Prop / Avatar, задаётся при сборке символом `CVR_SCRIPTING_CONTEXT_*` без вызова хоста) |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext` (Self / ExternalContent / GameInternal / None) |
| `GetOwnerContext` | `() → CVRScriptOwnerContext` (в мирах `Any`, у игрока, разместившего предмет, `Self`, у остальных `Other`, в аватарах `None` в текущей сборке игры) |

### Пространство имён `CVR`, игровой API

Статический класс `LocalPlayer` представляет игрока, запустившего этот клиент. Он доступен в мирах и предметах. В аватарах работают только члены без проверки доступа, а именно `PlayerObject`, `GetPlaySpaceScale`, `GetPlaySpaceOffset` и методы чтения `CharacterController`.

| Член типа | Сигнатура |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void` (камера должна находиться внутри вашего контента) |
| `Respawn` | `() → void` |

Статический класс `LocalPlayer.CharacterController` управляет движением и физикой локального игрока. В нём около 140 членов, полный список есть на странице [LocalPlayer.CharacterController](/wasm/api/character-controller/).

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

`Player` представляет дескриптор удалённого или локального игрока.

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

`Avatar`, `Prop` и `Portal` представляют дескрипторы пользовательского контента. Для имён методов чтения используется шаблон `Get*()`.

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

`AvatarPoint` представляет точку обзора или точку голоса игрока. Точка обзора привязана к кости головы аватара и направлена вдоль неё, поэтому её направление может отличаться от направления камеры. Для прицеливания по перекрестию используйте `Camera.main`. Подробности приведены в разделе [AvatarPoint на странице «Функции хоста CVR»](api/cvr-bindings.md#avatarpoint).

| Член типа | Сигнатура |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` представляет дескриптор текущего мира и доступен только в скриптах миров. В текущей сборке игры обращение к любому его члену вызывает `NotImplementedException`. Перехватывайте это исключение или обходите API стороной.

| Член типа | Сигнатура |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | свойство `string` |

Статический класс `WorldSettings` доступен только в мирах.

| Член типа | Сигнатура |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

Статический класс `CVRInput` предоставляет ввод игрока для всех типов контента. Переопределения через `Set*` доходят до игры только из виртуальной машины мира внутри `OnInputReady`. См. [CVRInput](/wasm/api/cvr-input/).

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

`CVRCamera`, `CVRPlayerCamera` и `CVRPortableCamera` по-прежнему есть в CCK в виде заглушек. В этих версиях CCK и игры ни у одного из их членов нет привязки, поэтому не используйте их. Подробности приведены на странице [CVRCamera](/wasm/api/cvr-camera/).

### `WasmScripting.ProxyExtensions`

| Член типа | Сигнатура |
|---|---|
| `IsDestroyed` (метод расширения для `object`) | `() → bool` (возвращает true, если прокси `UnityEngine.Object` указывает на уничтоженный ресурс) |

На этом API CVR заканчивается. За его пределами помощник может использовать стандартный API UnityEngine и приведённый выше API `WasmScripting`. Если вызова нет и там, помощник не должен его выдумывать.

## Какие страницы передать помощнику

Эти страницы стоит добавить в контекст помощника.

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

Если ваш помощник может читать веб-страницы (Claude с WebFetch, Gemini с grounding или ChatGPT с поиском в интернете), попросите его открыть эти адреса и сверяться со справочником при ответе.

## Особенности разных помощников

### Claude

Блок с ограничениями удобно хранить в инструкциях проекта. В том же блоке добавьте адреса в раздел «Справочные материалы». Включите WebFetch и попросите Claude читать страницу привязок, прежде чем отвечать на вопросы об API.

Claude часто пишет комментарии XML на несколько абзацев. Попросите его ограничиться однострочными комментариями и обойтись без строк документации и блоков `<summary>`. Обычно одного примера с `BufferWriter` и `BufferReader` хватает, чтобы Claude дальше правильно с ними работал.

### Gemini

В Gemini можно поместить блок с ограничениями в Gem. Gemini быстрее Claude возвращается к идее использовать `System.Net.Http`, поэтому через каждые несколько сообщений снова просите его сверяться с документацией. Для этого можно использовать адрес общедоступного справочника.

Gemini иногда путает класс `Player` из CVR с `VRCPlayerApi` из VRChat и смешивает их методы. Лучше проверить это сразу.

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

Поместите блок с ограничениями в Custom Instructions или в Project. Модели с рассуждением (o1, o3) хорошо составляют таблицы тегов сообщений. Попросите их описать формат передачи данных до написания кода. Для скрипта в одном файле подойдёт 4o, а для сложной задачи с несколькими компонентами скриптов сначала составьте план.

### Ollama и локальные модели

Добавьте короткий блок с ограничениями в директиву `SYSTEM` файла Modelfile. Локальные модели быстрее теряют контекст. Если задача сложнее простого скрипта, выбирайте модели примерно от 8 млрд параметров.

Большую задачу разбейте на этапы. Сначала определите, какие привязки нужны, затем напишите код и проверьте его. Для каждого этапа потребуется меньше места в контексте, чем для всех трёх сразу.

## Шаблон запроса к помощнику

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

Попросите модель сначала перечислить нужные привязки и дождаться вашего подтверждения. Так вы заметите большинство выдуманных API ещё до написания кода.

## Частые ошибки ИИ-помощников

Чаще всего вызов молча пропадает, когда у метода, назначенного кнопке Button, нет `[ExternallyVisible]`. Код выглядит правильно, компилируется и загружается, но нажатия ничего не делают. Найдите в ответе помощника каждый метод, назначенный в `Button.onClick`, и проверьте наличие атрибута.

`UnityEngine.Input.GetKey(...)` привязан только для скриптов миров. В предметах и аватарах используйте `CVR.CVRInput.GetButtonDown(CVRButton.X)` или читайте оси `CVRInput.Movement` и `Look`.

`System.IO.File`, `StreamReader` и `Path.Combine` недоступны. Сохраняйте данные через `WasmScripting.FileStorage`. Некоторые помощники выдумывают метод `FileStorage.WriteAllText`, хотя есть только `WriteFile(name, Span<byte>)` и его перегрузка с параметром `offset`. Привязок для `HttpClient` и `UnityWebRequest` тоже нет. Доступ к HTTP в CVR требует разрешения мира, описанного на странице `/wasm/world-permissions/`.

Модуль работает в одном потоке, и повсеместное использование `async Task` этого не изменит. `async/await` работает, но не даёт параллельного выполнения, а фоновые потоки недоступны. У `UnityEngine.Object.Find` и `GameObject.Find` есть привязки для вызова во время выполнения, но поиск медленный. Лучше заранее назначить ссылки через Inspector.

Помощники, которые опираются на примеры UdonSharp для VRChat, подставляют `Networking.LocalPlayer.IsUserInVR()`, `[UdonSynced]`, `RequestSerialization()` и `SendCustomNetworkEvent`. В скриптах WASM для CVR они не работают. При переносе сверяйтесь с [таблицей соответствий UdonSharp](/wasm/udonsharp-mapping/). Обработчика взаимодействия VRChat `override void Interact()` здесь тоже нет. Настройте UnityEvent компонента `CVRInteractable` на вызов метода с атрибутом `[ExternallyVisible]`.

Помощники также предполагают, что `[WasmSerialized]` сохраняет состояние между вызовами методов. Этот атрибут нужен для сохранения и загрузки. Состояние во время выполнения держите в обычных полях.

## Что проверить перед публикацией

1. У класса есть модификаторы `public partial`, и он наследуется от `WasmScripting.WasmBehaviour`.
2. Каждый метод, назначенный постоянным обработчиком UnityEvent, объявлен как `public` и помечен `[ExternallyVisible]`. Имена методов в Inspector точно совпадают с именами в скрипте.
3. В скрипте нет импортов `System.IO`, `System.Net` и `System.Reflection.Emit`. Код не использует сложных схем на основе `System.Threading.Tasks`.
4. Для каждого вызова API Unity или CVR есть запись в `/wasm/api/cvr-bindings/` или `/wasm/api/unity-surface/`. Для быстрой проверки дайте помощнику скрипт и страницы привязок и попросите отметить все вызовы, которые он не найдёт в справочнике.
5. Сетевой код использует `BufferWriter` и `BufferReader`. При получении сообщения он сверяет `sender` с ожидаемым отправителем, например с игроком с наименьшим сетевым идентификатором, игроком, разместившим предмет, или выбранным идентификатором.
6. Атрибут `[WasmSerialized]` стоит только на полях, значения которых действительно должны пережить сохранение и загрузку. Счётчики и массивы selected[] оставьте без него.
7. В коде нет секретных данных. Модель угроз такая же, как у Lua. Каждый байт вашего скрипта передаётся всем клиентам.

## Что делать, если помощник застрял

Покажите помощнику заглушки CCK, указанные на страницах привязок, например `CVR.Player`. В них приведены реальные сигнатуры методов. Если этого мало, попросите написать короткий тест только с двумя или тремя привязками, которые вызывают сомнения, и загрузите его. Чем меньше скрипт, тем быстрее вы найдёте причину.

Если обработчик не вызывается, передайте помощнику строки из журнала сборки с меткой `[RewireUnityEvents]`. В них обычно видно, почему кнопка подсвечивается при наведении, но не срабатывает при нажатии.

Если скрипт компилируется, но в игре ведёт себя не так, как вы ожидали, передайте помощнику игровой журнал `Player.log`. В разделе [Для ИИ-помощников на странице об ошибках компиляции и отладке](/wasm/errors-and-debugging/#for-ai-assistants) описано, как найти журнал, какие строки искать и как разбирать ошибки.

Если помощник застрял, попробуйте другой. Claude, Gemini и ChatGPT ошибаются в разных местах, и другой помощник часто замечает то, что пропустил первый.

## См. также

В [Быстром старте](/wasm/quickstart/) показано, как написать скрипт вручную, а в разделе [Создание скриптов](/wasm/authoring/) описан весь процесс. На странице [Перенастройка событий Unity](/wasm/unity-events-rewiring/) объясняется, как работает `[ExternallyVisible]`, а на странице [Разрешения](/wasm/permissions/) описаны различия между компоновщиками и проверки владельца и области доступа. [Таблица соответствий UdonSharp](/wasm/udonsharp-mapping/) поможет вам и помощнику при переносе скриптов из VRChat. В разделе [Примеры](/wasm/examples/) есть рабочие скрипты, на которые помощник может опираться.
