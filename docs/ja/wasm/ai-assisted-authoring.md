---
title: "AI を使った WASM スクリプトの作成"
description: "Claude、Gemini、ChatGPT、ローカルの Ollama モデルで、コンパイルが通り実際に動作する CVR の WASM スクリプトを作成するためのガイドです。サンドボックスの制約、貼り付けて使えるシステムプロンプト、生成コードの確認項目を紹介します。"
tags: [wasm, ai, authoring]
sourceHash: "db772a7784b9"
---

AI アシスタントに CVR の WASM スクリプトを書かせるには、まずサンドボックスで許可されている操作を伝える必要があります。以下のシステムプロンプトと CVR 固有の公開 API 一覧を渡し、生成されたコードをページ後半のチェックリストで確認します。主な不具合の原因は、`[ExternallyVisible]` の付け忘れ、VRChat 向けの書き方の流用、プロップやアバターからのワールド専用 API の呼び出しです。

CVR の WASM スクリプトは C# から WebAssembly モジュールに事前コンパイルされ、ゲーム内のサンドボックスで実行されます。スクリプトから利用できる API は明確に定められた少数のものに限られます。AI は .NET ライブラリや Unity の機能をすべて使えると想定しがちで、通常の C# プロジェクトではコンパイルできても CCK でビルドできないコードや、実行してもエラーが出ず何も起きないコードを生成します。

## AI に渡す Markdown 版の資料 [#give-the-assistant-the-raw-pages]

Web ページ取得ツールは、表示用のページを要約してコードブロックを省くことがよくあります。AI には Markdown 版を指定します。個別のページは URL の末尾に `.md` を追加すると取得できます（例 https://cvr.wiki/wasm/api/cvr-input.md）。セクション全体は https://cvr.wiki/wasm/llms-full.txt と https://cvr.wiki/wasm/api/llms-full.txt、ページの索引は https://cvr.wiki/llms.txt から取得できます。プロップ用のコードを書く場合は、[プロップのスクリプティングガイド](prop-scripting.md) (https://cvr.wiki/wasm/prop-scripting.md) に必要な情報が簡潔にまとまっています。Physics、Camera、Input、CVR の API の利用可否がメンバー単位で記載され、実際に動作するレイキャストの実装例もあります。

## 実装前に AI に伝える制約 [#what-the-ai-must-understand-before-it-writes-a-line]

以下の内容をシステムプロンプトに貼り付けます。Claude ではプロジェクトの指示、Gemini では Gem のコンテキスト、ChatGPT ではカスタム指示、Ollama では Modelfile の `SYSTEM` に設定します。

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

## CVR 固有の公開 API（特定バージョン時点） [#cvr-specific-binding-surface-snapshot]

> この一覧は CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）時点のものなので、CCK が更新されるたびに再確認します。Unity の API は[バインディング一覧](/wasm/api/bindings-surface/)にあり、ワールド専用の型も確認できます。

API の大半は Unity のものです。Camera、Mesh、Animator、NavMeshAgent、RectTransform、AudioSource、Material、Texture2D などは Unity のドキュメントどおりに動作します。ただし、ワールド専用のメンバーはプロップとアバターでは何も行いません。以下は CVR が独自に追加したクラスで、Unity のドキュメントには記載されていません。それ以外の API については、AI に Unity のドキュメントを参照させます。各表ではメンバーの有無、受け取る引数、戻り値を確認できます。複雑な処理を書かせる前には、各 API の詳細ページも AI に渡します。

### `WasmScripting` 名前空間の基底クラスとランタイム機能 [#wasmscripting-namespace-base-behaviour-and-runtime-services]

スクリプトは基底クラスの `WasmBehaviour` を継承します。

| メンバー | シグネチャ | 備考 |
|---|---|---|
| `[ExternallyVisible]`（メソッドに付ける属性） | なし | Unity の永続イベントや `TriggerScriptEvent` から呼び出す公開メソッドに必須です。付いていないと呼び出しても何も起きません。 |
| `[WasmSerialized]`（フィールドに付ける属性） | なし | 非公開フィールドを Inspector に表示せずに、エディターで保持していた値をビルドに含めます。Inspector で設定するフィールドには `[SerializeField]` を使います。データの永続化や実行時の状態保持に使う属性ではありません。 |

メッセージのバイト列への書き込みと読み出しには、`BufferWriter`（`IDisposable` を実装するクラス）と `BufferReader`（`ref struct`）を使います。詳しい API は [BufferReader と BufferWriter](/wasm/api/buffer-reader-writer/)で確認できます。

| メンバー | シグネチャ |
|---|---|
| `BufferWriter` コンストラクター | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`, `(T? value)`, `(ReadOnlySpan<T> value)`, `(T[] value)`（条件は `T : unmanaged`） |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`, `(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` コンストラクター | `(byte[] data)` / `(ReadOnlySpan<byte> data)` / `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`, `(out T? value)`, `(out ReadOnlySpan<T> value)`, `(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`, `(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` はキーバリューストアに近い仕組みのワールド専用 API です。利用には `WorldPermissions.FileStorageApiAllowed` の権限が必要です。ファイルはローカルのアプリケーションデータフォルダー内の `ChilloutVR/WorldData/<worldId>/LocalStorage/` に保存されます。現在のゲームビルドでファイルを作成するには `FileStorageReadRawFiles` も必要です。存在しないファイル名で `ReadFile` を呼ぶと例外が発生し、0 より大きいオフセットを指定して `WriteFile` を呼ぶとファイルの末尾に追記されます。詳細は[ファイルストレージ](/wasm/file-storage/)で確認できます。

| メンバー | シグネチャ |
|---|---|
| `ReadFile` | `(string fileName) → CVRFile` / `(string fileName, int offset, int length) → CVRFile` |
| `WriteFile` | `(string fileName, Span<byte> bytes) → void` / `(string fileName, Span<byte> bytes, int offset) → void` |
| `DeleteFile` | `(string fileName) → void` |
| `RenameFile` | `(string oldFileName, string newFileName) → void` |
| `FileExists` | `(string fileName) → bool` |
| `GetFiles` | `() → string[]` |
| `GetFileSize` | `(string fileName) → int` |
| `GetTotalSize` / `GetTotalCapacity` | `() → long` / `() → long` |

`WorldPermissions` を使うと、実行時にプレイヤーへ機能の利用許可を求められます。

| メンバー | シグネチャ |
|---|---|
| `CurrentPermissions` | 静的な `WorldPermissions`（現在許可されている権限） |
| `Request` | `static (WorldPermissions permissions) → void`（ワールドの読み込み 1 回につき、確認画面は最大 1 回表示されます。[ワールド権限](/wasm/world-permissions/)を参照） |
| フィールド `AccessUserIdentity` `bool` · `FileStorageApiAllowed` `bool` · `FileStorageReadRawFiles` `bool` · `FileStorageStorageLimit` `long` （既定値 4 MB） · `HttpApiAllowed` `bool` · `HttpAllowedDomains` `string[]` |

`WasmUtils` からスクリプトの実行コンテキストを取得できます。各コンテキストの意味は `/wasm/permissions/` で確認できます。ゲームで発生した例外は Release ビルドでは `WasmRemoteException`、Debug ビルドではラップされた例外としてスクリプトに届くため、`Exception` を捕捉して `GetBaseException()` を読み取ります（[スクリプト内の例外](/wasm/errors-and-debugging/#exceptions-in-your-script)）。

| メンバー | シグネチャ |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext`（World / Prop / Avatar。`CVR_SCRIPTING_CONTEXT_*` の定義でビルド時に決まり、ゲームへの呼び出しは発生しません） |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext`（Self / ExternalContent / None） |
| `GetOwnerContext` | `() → CVRScriptOwnerContext`（ワールドは `Any`、プロップはスポーンしたプレイヤーのクライアントで `Self`、それ以外では `Other`、アバターは現在のゲームビルドでは `None`） |

### `CVR` 名前空間のゲーム API [#cvr-namespace-game-side-surface]

`Networking` は同じコンテンツを実行するクライアント間のメッセージ通信を担います。ゲーム内ではこの型と `SendType` が `CVR` 名前空間にありますが、Unity がコンパイルに使う CCK の API では `WasmScripting` にあるため、両方の `using` を記述します。ワールド、プロップ、アバターのスクリプトで使えます。ただし、アバターを使用しているプレイヤーのクライアントから、他のクライアントにある同じアバターの複製にはメッセージが届きません（[ネットワーク通信](/wasm/networking/#avatar-scripts)）。

| メンバー | シグネチャ |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)`（代入可能なイベント） |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player`（現在のゲームビルドではプレースホルダーで、実際のプレイヤーを返しません。[ネットワーク ID が最小のプレイヤーを選ぶ方法](/wasm/networking/#authority-patterns)を使います） |
| `Ping` | プロパティ `int` |
| `GetServerStartTime` | `() → long`（現在のゲームビルドでは 0 を返します） |
| `GetServerUptime` | `() → long`（現在のゲームビルドではプレイヤー自身の端末の時計を基にした現在の Unix 時間をミリ秒単位で返します） |
| `SendType` | 列挙型の `Unreliable`、`UnreliableSequenced`、`Reliable`（最初の 2 つはどちらも信頼性なしの送信） |

静的クラスの `LocalPlayer` は、そのクライアントを操作しているプレイヤーを表します。ワールドとプロップで使えます。アバターで利用できるメンバーは `PlayerObject`、`GetPlaySpaceScale`、`GetPlaySpaceOffset`、`CharacterController` の取得用メンバーに限られます。

| メンバー | シグネチャ |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void`（カメラはスクリプトと同じコンテンツ内にある必要があります） |
| `Respawn` | `() → void` |

静的クラスの `LocalPlayer.CharacterController` は、ローカルプレイヤーの移動と物理演算を扱います。約 140 個のメンバーはすべて [LocalPlayer.CharacterController](/wasm/api/character-controller/) に掲載されています。

| メンバー | シグネチャ |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` と回転を指定しないオーバーロード |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` / `AddExplosionForce` / `LaunchCharacter` | 詳細ページ参照 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 歩行、飛行、遊泳、ジャンプ、重力、接地の設定の取得と変更 | `GetMaxWalkSpeed()`、`SetJumpImpulse(float)`、`SetOverrideGravity(...)` など |

`Player` はリモートプレイヤーまたはローカルプレイヤーを参照するハンドルです。

| メンバー | シグネチャ |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string`（`AccessUserIdentity` の権限が必要） |
| `GetUsername` | `() → string`（権限不要） |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` / `SetOriginRotation` | `(Vector3) → void` / `(Quaternion) → void`（このビルドでは例外が発生するため、`Exception` で捕捉します。例外型を `NotImplementedException` に限定してはいけません） |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

`Avatar`、`Prop`、`Portal` はユーザーのコンテンツを参照するハンドルです。メソッド名は `Get*()` の形式に従います。

| メンバー | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` / `GetAllProps`（静的） | `() → Avatar[]` | `() → Prop[]` | 該当なし |
| `GetCurrentAvatar` / `GetCurrentProp`（静的） | `() → Avatar` | `() → Prop` | 該当なし |
| `GetWearer` / `GetSpawner` | `() → Player` | `() → Player` | プロパティ `Spawner → Player` |
| `GetName` / `GetContentId` | どちらも `() → string` | どちらも `() → string` | 該当なし |
| `GetRootObject` / `GetRootTransform` | `() → GameObject` / `() → Transform` | 同左 | プロパティ `RootObject` / `RootTransform` |
| `GetPosition` / `SetPosition` | 該当なし | 該当なし | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | 該当なし | 該当なし | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | 該当なし | 該当なし | `() → bool` |
| `Destroy` | 該当なし | `() → void` | 該当なし |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | 該当なし |
| `GetCollisionExcludeLayers` / `ResetCollisionExcludeLayers` | 両方あり | 両方あり | 該当なし |

`AvatarPoint` はプレイヤーの視点や音声位置を表します。視点はアバターの頭のボーンの子にあたるため、前方の向きは頭のボーンに追従し、カメラの前方とは厳密には一致しません。クロスヘアの方向に照準を合わせるには `Camera.main` を使います。詳しくは [CVR API の AvatarPoint の項目](api/cvr-bindings.md#avatarpoint)を参照します。

| メンバー | シグネチャ |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` は現在のワールドを参照するワールド専用のハンドルです。現在のゲームビルドではワールドスクリプトから呼び出すと、すべてのメンバーで例外が発生します。ログには `NotImplementedException` と出ますが、スクリプトには `WasmRemoteException` が届き、Debug ビルドでは例外がラップされます。`Exception` を捕捉するか、呼び出しを避けます。

| メンバー | シグネチャ |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` / `ContentId` | プロパティ `string` |

`WorldSettings` はワールド専用の静的クラスです。

| メンバー | シグネチャ |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

静的クラスの `CVRInput` は、どのコンテンツ種別でもプレイヤーの入力を取得できます。`Set*` による上書きがゲームに反映されるのは、ワールドスクリプトから `OnInputReady` の処理中に呼び出した場合に限られます。詳細は [CVRInput](/wasm/api/cvr-input/) を参照します。

| メンバー | シグネチャ |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` / `InteractLeft` / `GripRight` / `GripLeft`（`Last*` / `*Delta` の派生メンバーを含む） | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` / `SetGripRight/Left` | それぞれ `(float) → void` |
| `CVRButton` 列挙型（フラグ、`ulong`） | `Jump`、`Sprint`、`InteractRight`、`InteractLeft`、`GripRight`、`GripLeft` |

`CVRCamera`、`CVRPlayerCamera`、`CVRPortableCamera` が存在するのは、Unity がコンパイル時に参照する CCK の API に限られます。WASM スクリプトのビルド用 API にはいずれも存在しないため、これらの型を記述すると Unity でのコンパイルは通っても CCK のビルドに失敗します（`CS0246`、`CS0103`、`CVR.CVRCamera` と記述した場合は `CS0234`）。`Camera.main` やコンテンツ内のカメラを使います（詳細は [CVR のカメラ](/wasm/api/cvr-camera/) を参照）。`CVRUtils.CrashVM()` はコンテンツのスクリプトを意図的に停止させます。WASM のビルド用 API にしかないため、`#if CVR_SCRIPTING_ENVIRONMENT` の内側に記述します。

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| メンバー | シグネチャ |
|---|---|
| `IsDestroyed`（`object` の拡張メソッド） | `() → bool`（参照先のオブジェクトが破棄されていれば true を返します。`obj == null` でも同じ判定ができます） |

CVR 固有の公開 API は以上です。AI がこの範囲以外の API を呼び出そうとした場合は、標準の UnityEngine または上記の標準の `WasmScripting` に存在することを確認させます。実在しない API の呼び出しは書かせないようにします。

## AI 向けの参照資料 [#urls-to-feed-the-ai-or-have-it-fetch]

AI のコンテキストには、実装に必要な情報がまとまった次のページを加えます。

| ページ | AI が参照できる内容 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | 全 CVR API メンバーのカテゴリ別一覧。 |
| `/wasm/api/unity-surface/` | スクリプトから変更できる Unity オブジェクトの範囲、ワールド専用の型とメンバー、安全上の制限、Unity 2022 のメンバー名。 |
| `/wasm/api/types/` | 型ごとにバインドされた全メンバーと利用できるコンテンツ種別。例は `/wasm/api/types/unityengine/transform/`。 |
| `/wasm/api/not-exposed/` | サンドボックスで禁止されている機能。`File.WriteAllText` が使えない理由などを何度も調べる手間を省けます。 |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`、`[ExternallyVisible]` などの属性。 |
| `/wasm/events/` | 正確なイベント名とシグネチャ。 |
| `/wasm/permissions/` | ワールド、プロップ、アバターごとに利用できる API と操作できるオブジェクトの範囲。 |
| `/wasm/world-permissions/` | プレイヤーに `AccessUserIdentity`、`FileStorageApiAllowed` や容量上限の許可を求める方法と、一部だけ許可された場合の処理。 |
| `/wasm/unity-events-rewiring/` | `[ExternallyVisible]` が関わる処理の流れと、属性を付けなかった場合の挙動。 |
| `/wasm/serialization/` | `[WasmSerialized]` の仕組みと、Inspector からスクリプトに渡る値。 |
| `/wasm/networking/` | `Networking.SendMessage` のオーバーロード、`BufferWriter` と `BufferReader` の実装例、送信方式。 |
| `/wasm/api/buffer-reader-writer/` | バイト列への書き込みと読み出しの正確な構文。AI は実在しないオーバーロードを生成しがちです。 |
| `/wasm/errors-and-debugging/` | バリデーターの全エラー ID と対処方法、コンパイルできても動かない場合のゲームログの読み方。 |
| `/wasm/examples/` と `/wasm/examples/ports/` | UdonSharp から WASM への移植を含む実装例。 |

Web を参照できるツール（Claude の WebFetch、Gemini のグラウンディング、ChatGPT のブラウジングなど）には、学習データに頼らず、これらの URL を取得するように指示します。

## ツール別の設定と使い方 [#tool-specific-notes]

| ツール | 制約の設定先 | 注意点 |
| --- | --- | --- |
| Claude | プロジェクトの指示に制約を貼り付け、同じ指示内の「参照資料」セクションに URL を追加します。WebFetch を有効にして、API の質問に答える前にバインディングのページを読ませます。 | 長い XML ドキュメントコメントを書きがちなので、`<summary>` ブロックを付けずコメントを 1 行にまとめるよう指示します。`BufferWriter` と `BufferReader` の実装例を一つ示すと、以降もその書き方をうまく使えます。 |
| Gemini | Gem に設定します。公開ドキュメントの URL を使ったグラウンディングは安定しています。 | 「`System.Net.Http` を使えばよい」といった提案に早い段階で戻るため、数往復ごとに再度グラウンディングを行います。CVR の `Player` と VRChat の `VRCPlayerApi` を混同することもあります。 |
| ChatGPT (GPT-4o, o1, o3, 4.5) | カスタム指示またはプロジェクトに設定します。 | 推論モデルはメッセージのタグの表を設計するのが得意なので、コードを書かせる前にバイト列の形式を提示させます。1 ファイルで完結するスクリプトなら 4o でも十分です。規模が大きい場合は、先に設計をまとめさせると進めやすくなります。 |
| Ollama とローカルモデル | ローカルモデルは早い段階でコンテキストを保持できなくなるため、Modelfile の `SYSTEM` に短くまとめて設定します。 | ごく単純なスクリプト以外では、パラメーター数が約 80 億未満のモデルを避けます。大規模な作業は API の選定、実装、レビューに分け、各工程が小さなコンテキストに収まるようにします。 |

## 実装依頼のプロンプトテンプレート [#a-user-message-prompt-template]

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

コードを書かせる前に利用予定のバインディングを列挙させ、こちらで確認してから実装するように指示すると、実在しない API の大半を事前に見つけられます。

## AI が生成するコードによくある問題 [#common-pitfalls-ai-assistants-fall-into]

エラーが出ず動作しないケースで最も多いのは、Button の呼び出し先に `[ExternallyVisible]` が付いていないことです。コードは一見正しく、コンパイルもアップロードもできますが、ボタンを押しても何も起きません。生成コード内で `Button.onClick` の呼び出し先をすべて探し、属性が付いているか確認します。

`UnityEngine.Input.GetKey(...)` がバインドされているのはワールドスクリプトだけです。プロップやアバターでは `CVR.CVRInput.GetButtonDown(CVRButton.X)` を使うか、`CVRInput.Movement` と `Look` の軸の値を読み取ります。

`System.IO.File`、`StreamReader`、`Path.Combine` は利用できません。データの永続化にはワールド専用の `WasmScripting.FileStorage` を使います。AI が `FileStorage.WriteAllText` という補助メソッドを生成することがありますが、書き込み用のメソッドは `WriteFile(name, Span<byte>)` と `offset` を指定するオーバーロードだけです。`HttpClient` と `UnityWebRequest` も使用できません。現在のゲームビルドにはスクリプト用の HTTP API がなく、HTTP のワールド権限は保存されるだけです。

スクリプトはシングルスレッドで動作するため、あちこちに `async Task` を記述しても効果はありません。`async/await` は使えますが処理を並列化できず、ワーカースレッドも利用できません。`GameObject.Find` と `Transform.Find` はバインドされています（`FindObjectOfType` 系のメソッドは利用できません）。ただし、検索には時間がかかるので、Inspector であらかじめ参照を設定しておくほうが効率的です。

VRChat の UdonSharp を学習した AI は `Networking.LocalPlayer.IsUserInVR()`、`[UdonSynced]`、`RequestSerialization()`、`SendCustomNetworkEvent` などを生成することがありますが、CVR の WASM ではどれも利用できません。移植するときは [UdonSharp と CVR WASM の対応表](/wasm/udonsharp-mapping/) を参照します。VRChat のインタラクションイベントである `override void Interact()` も WASM には存在しないため、`CVRInteractable` の UnityEvent から `[ExternallyVisible]` を付けたメソッドを呼び出すようにします。

AI は `[WasmSerialized]` を付ければメソッドの呼び出し間で実行時の状態を保持できたり、再訪時まで値を保存できたりすると考えがちです。この属性はエディターでの非公開フィールドの値をビルドに含めるだけです。実行時の状態は通常のフィールドに保持し、再訪時にも必要なデータは `FileStorage` で保存します。

## 公開前の確認項目 [#verification-checklist-before-you-ship]

1. クラスを `public partial` で宣言し、`WasmScripting.WasmBehaviour` を継承していることを確認します。
2. UnityEvent の永続リスナーの呼び出し先をすべて確認します。各メソッドが `public` で、`[ExternallyVisible]` が付き、Inspector の呼び出し先の名前がスクリプトと完全に一致している必要があります。
3. `System.IO`、`System.Net`、`System.Reflection.Emit` をインポートしておらず、`System.Threading.Tasks` に大きく依存する書き方もしていないことを確認します。
4. Unity と CVR の API 呼び出しをすべて `/wasm/api/types/` 内の該当する型のページか `/wasm/api/cvr-bindings/` のメンバーと照合します。手早く確認するには、スクリプトと参照ページを AI に渡し、根拠を見つけられない呼び出しを指摘させます。
5. ネットワーク通信で `BufferWriter` と `BufferReader` を使っていることを確認します。受信処理では読み出す前に、`sender` が想定する送信元（ネットワーク ID が最小で更新権限を持つプレイヤー、プロップをスポーンしたプレイヤー、対象の ID など）と一致するか、メッセージ長が正しいかを確認します。
6. Inspector で設定する非公開フィールドには `[SerializeField]` が付き、カウンターや selected[] 配列には `[WasmSerialized]` が付いていないことを確認します。
7. 秘密情報をコードに直接埋め込んでいないことを確認します。脅威モデルは Lua と同じで、スクリプトの内容はすべてのクライアントにそのまま配布されます。
8. 自作の `WasmBehaviour` を `AddComponent<T>()` で追加していないことを確認します。現在のゲームビルドではこの操作で例外が発生します。Unity であらかじめオブジェクトにスクリプトを追加し、初期状態で無効にする場合はチェックを外して、コードから `enabled = true` で有効にします。
9. Unity の Play Mode に加えてゲーム内でもテストします。ワールドは Build & Test で、プロップはアップロードしてスポーンさせて確認します（現在のゲームビルドでは Build & Test でプロップがスポーンしません）。ネットワーク通信やオーナー限定のコードは、アップロードしたコンテンツと 別のクライアントでテストします。

## AI だけで解決できない場合 [#what-to-do-when-the-ai-is-stuck]

CVR の型（たとえば `CVR.Player`）については正確なシグネチャが載っている CVR API のページを、Unity のメンバーについてはバインドの有無と Unity のドキュメントへのリンクがある型のページを AI に渡します。それでも解決しない場合は、確認したいバインディングを 2 つか 3 つだけ使う小さなテストプログラムを生成させ、アップロードします。スクリプトを小さくするほど原因を早く切り分けられます。

イベントからメソッドを呼び出せない場合は、ビルドログから `[RewireUnityEvents]` の行を抜き出して AI に渡します。ポインターを重ねると強調表示されるのに、押してもイベントが発火しないボタンについては、多くの場合このログから問題が分かります。

コンパイルできてもゲーム内で期待どおりに動かない場合は、ゲームの `Player.log` を AI に渡します。調査手順、ログの保存先、探すべき行は[コンパイルエラーとデバッグの AI アシスタント向けの節](/wasm/errors-and-debugging/#for-ai-assistants)で確認できます。

一つのツールで解決できない場合は、別のツールも試します。Claude、Gemini、ChatGPT にはそれぞれ見落としやすい点があり、別のツールに確認させると調査が進むことがあります。

## 関連ページ [#see-also]

[クイックスタート](/wasm/quickstart/)ではスクリプトを手書きする手順、[WASM スクリプトの作成](/wasm/authoring/)では作成から実行までの流れを説明します。[UnityEvent の参照先の付け替え](/wasm/unity-events-rewiring/)では `[ExternallyVisible]` が関わる処理の流れを、[権限とアクセス制御](/wasm/permissions/)ではコンテンツ種別ごとの API と操作対象の範囲を確認できます。VRChat からの移植には AI もクリエイターも [UdonSharp と CVR WASM の対応表](/wasm/udonsharp-mapping/) を参照できます。[サンプル](/wasm/examples/)には AI に渡して実装の参考にできるコードがあります。
