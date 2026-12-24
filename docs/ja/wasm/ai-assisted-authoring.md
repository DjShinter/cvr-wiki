---
title: "AI を使った WASM スクリプトの作成"
description: "Claude、Gemini、ChatGPT、ローカルの Ollama モデルで、コンパイルが通り実際に動作する CVR の WASM スクリプトを作成するためのガイドです。サンドボックスの制約、貼り付けて使えるシステムプロンプト、生成したコードの確認項目をまとめています。"
tags: [wasm, ai, authoring]
sourceHash: "74bbd85c48e0"
---

AI アシスタントで CVR の WASM スクリプトを作成するには、コードを書かせる前に、サンドボックスで何が許可されているかを伝える必要があります。このページのシステムプロンプトと CVR 固有の API 一覧を渡し、生成されたコードを後半のチェックリストに沿って確認します。よくある不具合の原因は、`[ExternallyVisible]` の付け忘れ、VRChat 向けの書き方の流用、プロップやアバターのスクリプトからワールド専用 API を呼び出すことです。

CVR の WASM スクリプトは C# で記述し、NativeAOT で `.wasm` モジュールにコンパイルすると、CVR クライアント内の [Wasmtime](https://wasmtime.dev) で動作します。ホストが公開する API は明確に定められた狭い範囲に限られますが、AI アシスタントは .NET の基本クラスライブラリをすべて使えると想定しがちです。そのため、通常の C# プロジェクトではコンパイルが通っても、CCK のビルド時にバリデーターのチェックに通らなかったり、実行してもエラーが出ず何も起きなかったりするコードが生成されます。

## AI に渡す Markdown 版の資料 [#give-the-assistant-the-raw-pages]

Web ページの取得ツールは表示用のページを要約し、コードブロックを省くことが多いため、AI には Markdown 版を指定します。個別ページの URL の末尾に `.md` を付けると、たとえば https://cvr.wiki/wasm/api/cvr-input.md のように Markdown 版を指定できます。セクションをまとめて渡す場合は https://cvr.wiki/wasm/llms-full.txt と https://cvr.wiki/wasm/api/llms-full.txt を、ページの索引には https://cvr.wiki/llms.txt を使います。プロップのスクリプトに必要な情報を最も手短に伝えられるのは、[プロップのスクリプティングガイド](prop-scripting.md)（https://cvr.wiki/wasm/prop-scripting.md）です。Physics、Camera、Input、CVR の API をメンバーごとに利用できるかどうかと、実際に動作するレイキャストの書き方がまとまっています。

## 実装前に指定する制約 [#what-the-ai-must-understand-before-it-writes-a-line]

次の内容をシステムプロンプトとして、Claude ではプロジェクトの指示に、Gemini では Gem のコンテキストに、ChatGPT ではカスタム指示に、Ollama では Modelfile の `SYSTEM` に貼り付けます。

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

## 現行 CCK の CVR 固有バインディング [#cvr-specific-binding-surface-snapshot]

> 以下は CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）時点の内容です。CCK の新しいバージョンが出るたびに内容を確認します。Unity 側の API は[バインディング一覧](/wasm/api/bindings-surface/)にまとまっており、ワールド専用の型にはその旨が示されています。

公開 API の大半は Unity の API です。Camera、Mesh、Animator、NavMeshAgent、RectTransform、AudioSource、Material、Texture2D などは Unity のドキュメントどおりに動きますが、ワールド専用のメンバーをプロップやアバターから呼び出しても何も起きません。下に挙げるクラスは CVR が追加したもので、Unity のドキュメントには掲載されていません。それ以外の API については、AI に Unity のドキュメントを参照させます。

各表には、メンバーの有無と、引数や戻り値を把握するための情報を載せています。使い方の詳細は API ごとのページにあるため、複雑なコードを生成する前に、該当するページを AI に渡します。

### `WasmScripting` 名前空間の基底クラスとランタイム機能 [#wasmscripting-namespace-base-behaviour-and-runtime-services]

WASM スクリプトのクラスは、基底クラスの `WasmBehaviour` を継承します。

| メンバー | シグネチャ | 補足 |
|---|---|---|
| `[ExternallyVisible]`（メソッドに付ける属性） | なし | Unity の永続イベントや `TriggerScriptEvent` の呼び出し先となる公開メソッドに必要です。この属性がないと、呼び出しても何も起きません。 |
| `[WasmSerialized]`（フィールドに付ける属性） | なし | 保存と読み込みをまたいでフィールドの値を保持します。コールバック間の実行時の状態を保持するためのものではありません。 |

`Networking` は、同じコンテンツを実行しているクライアント同士でメッセージをやり取りする仕組みです。ワールド、プロップ、アバターで利用でき、どの呼び出しにもアクセスチェックがかからないため、アバターのスクリプトでも動作します。

| メンバー | シグネチャ |
|---|---|
| `OnReceiveMessage` | `delegate void(Player sender, Span<byte> message)`（代入可能なイベント） |
| `SendMessage` | `(BufferWriter writer, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `SendMessage` | `(Span<byte> message, short[] playerIds = null, SendType sendType = Unreliable, bool loopback = false) → void` |
| `WillMessageBeDropped` | `(int messageSize) → bool` |
| `NetworkCloggedPercentage` | `() → float` |
| `GetInstanceOwner` | `() → Player`（現在のゲームビルドではプレースホルダーで、実在するプレイヤーを返しません。[ネットワーク ID が最小のプレイヤーを選ぶ方法](/wasm/networking/#authority-patterns)を使ってください。） |
| `Ping` | プロパティ `int` |
| `GetServerStartTime` | `() → long`（Unix 時刻、ミリ秒） |
| `GetServerUptime` | `() → long`（ミリ秒） |
| `SendType` | 列挙型の値は `Unreliable`、`UnreliableSequenced`、`Reliable`（最初の 2 つはいずれも信頼性なしの送信） |

メッセージをバイト列に書き込むには `BufferWriter`（`IDisposable` を実装するクラス）、バイト列から読み出すには `BufferReader`（`ref struct`）を使います。詳しい使い方は [BufferReader と BufferWriter](/wasm/api/buffer-reader-writer/)で確認できます。

| メンバー | シグネチャ |
|---|---|
| `BufferWriter` のコンストラクター | `(int initialSize = 64)` |
| `BufferWriter.Write<T>` | `(T value)`、`(T? value)`、`(ReadOnlySpan<T> value)`、`(T[] value)`（制約は `T : unmanaged`） |
| `BufferWriter.Write` | `(string value, Encoding encoding = null)`、`(string[] value, Encoding encoding = null)` |
| `BufferWriter.WriteRaw` / `Advance` | `(ReadOnlySpan<byte>)` / `(int byteCount)` |
| `BufferWriter.Buffer` / `Span` / `Length` / `Position` | `byte[]` / `Span<byte>` / `int` / `int` |
| `BufferReader` のコンストラクター | `(byte[] data)` ／ `(ReadOnlySpan<byte> data)` ／ `(ReadOnlyMemory<byte> data)` |
| `BufferReader.Read<T>` | `(out T value)`、`(out T? value)`、`(out ReadOnlySpan<T> value)`、`(out T[] value)` |
| `BufferReader.Read` | `(out string value, Encoding encoding = null)`、`(out string[] value, Encoding encoding = null)` |
| `BufferReader.Length` / `Position` / `Remaining` / `EndOfMessage` | `int` / `int` / `int` / `bool` |

`FileStorage` は、キーに対応する値を保存するストレージと同じように使えるワールド専用 API で、利用には `WorldPermissions.FileStorageApiAllowed` が必要です。ファイルの保存先は、ローカルのアプリケーションデータフォルダーにある `ChilloutVR/WorldData/<worldId>/LocalStorage/` です。現在のゲームビルドでは、ファイルを作成する場合にも `FileStorageReadRawFiles` が必要です。また、存在しないファイル名を `ReadFile` に渡すと例外が発生し、`WriteFile` に 0 より大きいオフセットを指定すると、既存ファイルの末尾に追記されます。これらの挙動の詳細は[ファイルストレージ](/wasm/file-storage/)で確認できます。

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

実行時にユーザーへ権限の付与を求めるには `WorldPermissions` を使います。

| メンバー | シグネチャ |
|---|---|
| `CurrentPermissions` | 静的な `WorldPermissions`（現在許可されている権限） |
| `Request` | `static (WorldPermissions permissions) → void`（セッションごとに 1 回） |
| フィールドは `AccessUserIdentity` `bool`、`FileStorageApiAllowed` `bool`、`FileStorageReadRawFiles` `bool`、`FileStorageStorageLimit` `long`（既定値は 4 MB）、`HttpApiAllowed` `bool`、`HttpAllowedDomains` `string[]` |

スクリプトは `WasmUtils` で、どのコンテキストで実行されているかを取得できます。それぞれのコンテキストが何を表すかは `/wasm/permissions/` で確認できます。

| メンバー | シグネチャ |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext`（World、Prop、Avatar のいずれか。`CVR_SCRIPTING_CONTEXT_*` の定義によってビルド時に決まり、ホストの呼び出しはありません。） |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext`（Self、ExternalContent、GameInternal、None のいずれか） |
| `GetOwnerContext` | `() → CVRScriptOwnerContext`（ワールドでは `Any`、プロップではスポーンしたプレイヤー側で `Self`、それ以外では `Other`。現在のゲームビルドではアバターは `None`。） |

### `CVR` 名前空間のゲーム側 API [#cvr-namespace-game-side-surface]

`LocalPlayer` は、スクリプトを実行しているクライアントのプレイヤーを表す静的クラスで、ワールドとプロップで使えます。アバターで使えるのは、アクセスチェックがない `PlayerObject`、`GetPlaySpaceScale`、`GetPlaySpaceOffset` と、`CharacterController` のゲッターに限られます。

| メンバー | シグネチャ |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void`（カメラはスクリプト自身のコンテンツ内にある必要があります。） |
| `Respawn` | `() → void` |

ローカルプレイヤーの移動と物理演算は、静的クラスの `LocalPlayer.CharacterController` が扱います。約 140 個のメンバーは、[LocalPlayer.CharacterController](/wasm/api/character-controller/)で確認できます。

| メンバー | シグネチャ |
|---|---|
| `GetPosition` / `SetPosition` | `() → Vector3` / `(Vector3 position, bool updateGround) → void` |
| `GetRotation` / `SetRotation` | `() → Quaternion` / `(Quaternion) → void` |
| `SetPositionAndRotation` | `(Vector3 position, Quaternion rotation, bool updateGround) → void` |
| `TeleportTo` | `(Vector3 position, Quaternion rotation, bool interpolate, bool updateGround, bool preserveVelocity)` と、回転を指定しないオーバーロード |
| `GetVelocity` / `SetVelocity` | `() → Vector3` / `(Vector3) → void` |
| `AddForce` ／ `AddExplosionForce` ／ `LaunchCharacter` | 個別ページを参照 |
| `OffsetBy` / `MoveTo` | `(Vector3) → void` |
| `SetImmobilized` | `(bool) → void` |
| `IgnoreCollision` | `(Collider collider, bool ignore) → void` |
| `SignalDiscontinuity` / `Reset` | `() → void` |
| 歩行、飛行、遊泳、ジャンプ、重力、接地に関する設定の取得と変更 | `GetMaxWalkSpeed()`、`SetJumpImpulse(float)`、`SetOverrideGravity(...)` など |

ローカルプレイヤーとリモートプレイヤーは、どちらも `Player` ハンドルで参照します。

| メンバー | シグネチャ |
|---|---|
| `GetAllPlayers` / `GetRemotePlayers` | `static () → Player[]` |
| `GetUserId` | `() → string`（`AccessUserIdentity` の権限が必要） |
| `GetUsername` | `() → string`（権限は不要） |
| `GetNetworkId` | `() → short` |
| `GetGameObject` | `() → GameObject` |
| `GetViewPoint` / `GetVoicePoint` | `() → AvatarPoint` |
| `GetInitialHeight` / `GetCurrentHeight` | `() → float` |
| `GetGravity` | `() → Vector3` |
| `SetOriginPosition` ／ `SetOriginRotation` | `(Vector3) → void` ／ `(Quaternion) → void`（このビルドでは `NotImplementedException` をスローします。） |
| `GetWornAvatar` | `() → Avatar` |
| `GetSpawnedProps` | `() → Prop[]` |

ユーザーのコンテンツへのハンドルには `Avatar`、`Prop`、`Portal` があり、メソッド名は `Get*()` の形式に従います。

| メンバー | Avatar | Prop | Portal |
|---|---|---|---|
| `GetAllAvatars` ／ `GetAllProps`（静的） | `() → Avatar[]` | `() → Prop[]` | 該当なし |
| `GetCurrentAvatar` ／ `GetCurrentProp`（静的） | `() → Avatar` | `() → Prop` | 該当なし |
| `GetWearer` ／ `GetSpawner` | `() → Player` | `() → Player` | プロパティ `Spawner → Player` |
| `GetName` ／ `GetContentId` | どちらも `() → string` | どちらも `() → string` | 該当なし |
| `GetRootObject` ／ `GetRootTransform` | `() → GameObject` ／ `() → Transform` | Avatar と同じ | プロパティ `RootObject` ／ `RootTransform` |
| `GetPosition` / `SetPosition` | 該当なし | 該当なし | `() → Vector3` / `(Vector3) → void` |
| `GetRotation` / `SetRotation` | 該当なし | 該当なし | `() → Quaternion` / `(Quaternion) → void` |
| `IsAnchored` | 該当なし | 該当なし | `() → bool` |
| `Destroy` | 該当なし | `() → void` | 該当なし |
| `SetCollisionExcludeLayers` | `(LayerMask) → void` | `(LayerMask) → void` | 該当なし |
| `GetCollisionExcludeLayers` ／ `ResetCollisionExcludeLayers` | 両方あり | 両方あり | 該当なし |

`AvatarPoint` は、プレイヤーの視点または音声の位置を表します。視点はアバターの頭部ボーンの子にあたるため、視点の前方は頭部ボーンの向きに従い、カメラの向きとは厳密には一致しません。クロスヘアで照準を合わせる場合は `Camera.main` を使います。位置や向きの取得方法は、[CVR のホスト関数にある AvatarPoint の項目](api/cvr-bindings.md#avatarpoint)で確認できます。

| メンバー | シグネチャ |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

現在のワールドを参照する `World` ハンドルは、ワールドでのみ使えます。ただし、現在のゲームビルドではどのメンバーも `NotImplementedException` をスローするため、呼び出す場合はその例外を捕捉します。例外を処理しない場合は、呼び出しを避けます。

| メンバー | シグネチャ |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` ／ `ContentId` | プロパティ `string` |

静的クラスの `WorldSettings` を利用できるのは、ワールドに限られます。

| メンバー | シグネチャ |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

プレイヤーの入力を扱う `CVRInput` は静的クラスで、コンテンツ種別を問わず使えます。ただし、`Set*` で上書きした入力がゲームに反映されるのは、ワールドの仮想マシン（VM）で `OnInputReady` の処理中に呼び出した場合に限られます。入力を読み取ったり上書きしたりする方法は [CVRInput](/wasm/api/cvr-input/)で確認できます。

| メンバー | シグネチャ |
|---|---|
| `GetButtonDown` / `WasButtonDown` / `WasPressedThisFrame` / `WasReleasedThisFrame` | `(CVRButton) → bool` |
| `Movement` / `LastMovement` / `MovementDelta` | `static Vector3` |
| `Look` / `LastLook` / `LookDelta` | `static Vector2` |
| `InteractRight` ／ `InteractLeft` ／ `GripRight` ／ `GripLeft`（`Last*` ／ `*Delta` の派生メンバーも同様） | `static float` |
| `SetButton` | `(CVRButton, bool state) → void` |
| `SetAllButtons` | `(CVRButton buttons) → void` |
| `SetMovement` / `SetLook` | `(Vector3) → void` / `(Vector2) → void` |
| `SetInteractRight/Left` ／ `SetGripRight/Left` | それぞれ `(float) → void` |
| `CVRButton` 列挙型（フラグ、`ulong`） | `Jump`、`Sprint`、`InteractRight`、`InteractLeft`、`GripRight`、`GripLeft` |

`CVRCamera`、`CVRPlayerCamera`、`CVRPortableCamera` のスタブは CCK に残っています。ただし、この CCK とゲームビルドではメンバーが一つもバインドされていないため、スクリプトでは使用を避けます。バインディングの状況は [CVRCamera](/wasm/api/cvr-camera/)で確認できます。

### `WasmScripting.ProxyExtensions` [#wasmscriptingproxyextensions]

| メンバー | シグネチャ |
|---|---|
| `IsDestroyed`（`object` の拡張メソッド） | `() → bool`（`UnityEngine.Object` のプロキシが破棄済みのアセットを指している場合に true を返します。） |

CVR 固有の API はここまでに挙げたものがすべてです。この範囲にない API を AI が使おうとした場合は、標準の UnityEngine か、上で紹介した標準の `WasmScripting` にあるかを確認させ、実在しなければ呼び出しを書かないように指示します。

## AI 向けの参照資料 [#urls-to-feed-the-ai-or-have-it-fetch]

実装に必要な仕様を AI が参照できるよう、コンテキストには次のページを優先して加えます。

| ページ | 参照できる内容 |
|------|----------------------|
| `/wasm/api/cvr-bindings/` | `CVR` インポートモジュールの全ホスト関数をカテゴリ別に確認できます。 |
| `/wasm/api/unity-surface/` | Unity API のうち、実際に公開されている約 280 件のバインディングを確認できます。 |
| `/wasm/api/not-exposed/` | サンドボックスで許可されていない機能が分かります。`File.WriteAllText` が動かない理由などを何度も調べ直さずに済みます。 |
| `/wasm/api/available-attributes/` | `[WasmSerialized]`、`[ExternallyVisible]` などの属性です。 |
| `/wasm/events/` | `ScriptEvent` 列挙型に対応する正確なイベント名とシグネチャです。 |
| `/wasm/permissions/` | リンカーの違いと、オーナーおよびスコープのチェックを説明します。 |
| `/wasm/world-permissions/` | `FileStorageApiAllowed`、`AccessUserIdentity` などの権限です。 |
| `/wasm/unity-events-rewiring/` | `[ExternallyVisible]` の仕組みと、付けなかった場合の挙動を説明します。 |
| `/wasm/serialization/` | `[WasmSerialized]` の動作と、実行時の状態と永続化される状態の違いを説明します。 |
| `/wasm/networking/` | `Networking.SendMessage` のオーバーロード、`BufferWriter` と `BufferReader` の使い方、送信方式を確認できます。 |
| `/wasm/api/buffer-reader-writer/` | バイト列への詰め方と読み出し方を正確に確認できます。AI が実在しないオーバーロードを出力しやすい箇所です。 |
| `/wasm/errors-and-debugging/` | バリデーターの全エラー ID と修正方法、コンパイルできてもスクリプトが動かないときのゲームログの読み方を説明します。 |
| `/wasm/examples/` と `/wasm/examples/ports/` | UdonSharp から WASM への移植を含む、実際に使える実装例です。 |

Claude の WebFetch、Gemini のグラウンディング、ChatGPT のブラウジングなど、ツールで Web を参照できる場合は、学習データだけに頼らず、これらの URL から内容を取得するように指示します。

## ツール別の設定と使い方 [#tool-specific-notes]

### Claude [#claude]

プロジェクトの指示に制約をまとめ、その中に「参照資料」のセクションを設けて URL を追加します。WebFetch を有効にしたうえで、API に関する質問にはバインディングのページを読んでから回答するよう指示します。

Claude は数段落にわたる XML ドキュメントコメントを追加する傾向があるため、「コメントは 1 行に収め、ドキュメンテーション文字列や `<summary>` ブロックは書かない」と指定します。`BufferWriter` と `BufferReader` は、使い方の例を一つ示せば、その書き方を以降のコードにも適用できます。

### Gemini [#gemini]

Gem に制約を設定する方法は有効ですが、Gemini は Claude よりも早い段階で「`System.Net.Http` を使えばよい」といった提案に戻りがちです。数往復ごとにグラウンディングを行い、資料を参照させます。このときは、公開ドキュメントの URL を指定すると安定します。

CVR の `Player` クラスと VRChat の `VRCPlayerApi` を混同し、メソッドを取り違えることもあるため、使おうとしているメソッドが CVR 側のクラスにあるかを早めに確認します。

### ChatGPT (GPT-4o / o1 / o3 / 4.5) [#chatgpt-gpt-4o--o1--o3--45]

制約はカスタム指示かプロジェクトに設定します。推論モデルの o1 と o3 はメッセージタグの表を設計するのが得意なので、実装に入る前に、通信に使うバイト列の形式を明示させます。1 ファイルで完結するスクリプトなら 4o で十分ですが、複数のビヘイビアーが関わる規模なら、先に全体の構成を考えさせるほうが進めやすくなります。

### Ollama とローカルモデル [#ollama--local-models]

ローカルモデルは会話が続くと早い段階で文脈を保持しきれなくなるため、Modelfile の `SYSTEM` に設定する制約は短くまとめます。ごく単純なスクリプトを除き、モデルを選ぶ際は、パラメーター数が約 80 億を下回るものを避けます。

規模の大きい作業は、使う API の選定、実装、レビューの順に分けて進めます。工程を分けると、一度にすべてを依頼する場合よりも、小さいコンテキストウィンドウで各工程を進められます。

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

使用予定のバインディングを実装前に挙げさせ、確認を終えてからコードを書くように指示すると、実在しない API の大半を着手前に見つけられます。

## 生成コードによくある問題 [#common-pitfalls-ai-assistants-fall-into]

エラーが出ない不具合の中で最も多いのは、Button の呼び出し先に `[ExternallyVisible]` が付いていないケースです。コードは一見正しく、コンパイルもアップロードも通りますが、ボタンを押しても何も起きません。生成されたコードから `Button.onClick` の呼び出し先をすべて探し、どのメソッドにも属性が付いていることを確認します。

`UnityEngine.Input.GetKey(...)` がバインドされているのはワールドのスクリプトだけです。プロップとアバターでは、`CVR.CVRInput.GetButtonDown(CVRButton.X)` でボタンの入力を取得するか、`CVRInput.Movement` と `Look` で入力軸の値を読み取ります。

`System.IO.File`、`StreamReader`、`Path.Combine` は利用できないため、データの永続化には `WasmScripting.FileStorage` を使います。AI が `FileStorage.WriteAllText` というヘルパーを生成することがありますが、ファイルへの書き込みに使えるのは `WriteFile(name, Span<byte>)` と、`offset` を受け取るオーバーロードだけです。`HttpClient` と `UnityWebRequest` もバインダーに含まれておらず、CVR で HTTP を使うにはワールド権限が必要です。必要な権限の詳細は `/wasm/world-permissions/` で確認できます。

ゲストはシングルスレッドで動作するため、各所で `async Task` を使っても処理は並列になりません。`async/await` 自体は使えますが、ワーカースレッドは利用できません。実行時に `UnityEngine.Object.Find` や `GameObject.Find` を呼び出すことはできますが、検索に時間がかかるため、参照はあらかじめ Inspector で設定しておくほうが効率的です。

VRChat の UdonSharp を学習した AI は、`Networking.LocalPlayer.IsUserInVR()`、`[UdonSynced]`、`RequestSerialization()`、`SendCustomNetworkEvent` などを生成することがありますが、いずれも CVR の WASM では利用できません。移植時に利用できる機能は [UdonSharp と CVR WASM の対応表](/wasm/udonsharp-mapping/)で確認できます。VRChat のインタラクションイベント `override void Interact()` も WASM にはないため、`CVRInteractable` の UnityEvent から、`[ExternallyVisible]` を付けたメソッドを呼び出すように設定します。

AI は、メソッドの呼び出しをまたいで実行時の状態を保持するために `[WasmSerialized]` を付けることがあります。この属性が関わるのは保存と読み込みだけなので、実行時の状態は通常のフィールドで保持します。

## 公開前の確認項目 [#verification-checklist-before-you-ship]

1. `public partial` でクラスを宣言し、`WasmScripting.WasmBehaviour` を継承していることを確認します。
2. UnityEvent の永続リスナーが呼び出すメソッドをすべて確認します。各メソッドが `public` で、`[ExternallyVisible]` が付き、Inspector で指定した呼び出し先の名前がコード上のメソッド名と完全に一致している必要があります。
3. `System.IO`、`System.Net`、`System.Reflection.Emit` をインポートしていないことと、`System.Threading.Tasks` に大きく依存した書き方をしていないことを確認します。
4. Unity と CVR の API 呼び出しを一つずつ `/wasm/api/cvr-bindings/` または `/wasm/api/unity-surface/` の項目と照合します。手早く確認するには、コードとバインディングの資料をまとめて AI に渡し、対応する記載が見つからない呼び出しを指摘させます。
5. ネットワーク通信では `BufferWriter` と `BufferReader` を使用し、受信時に `sender` が想定した送信元と一致するかを確認します。照合先には、ネットワーク ID が最小で更新権限を持つプレイヤー、プロップをスポーンしたプレイヤー、対象の ID などを使います。
6. `[WasmSerialized]` は、保存後に読み込み直しても値を保持する必要があるフィールドに限って付けます。カウンターや selected[] のような配列は対象から外します。
7. 秘密情報をコードに直接埋め込んでいないことを確認します。脅威モデルは Lua と同じで、スクリプトの内容は一切省略されず、すべてのクライアントに配布されます。

## 生成時と実行時の問題の切り分け [#what-to-do-when-the-ai-is-stuck]

実際のメソッドシグネチャは CCK のスタブにあるため、各バインディングのページが参照しているスタブ（たとえば `CVR.Player`）を AI に渡します。それでも解決しない場合は、確認したいバインディングを 2 つか 3 つだけ使うテストプログラムを生成させ、そのプログラムをアップロードします。スクリプトを小さくするほど、原因を早く切り分けられます。

イベントからメソッドを呼び出せない場合は、ビルドログから `[RewireUnityEvents]` の行を抜き出し、AI に読み込ませます。ポインターを重ねると強調表示されるのに、押してもイベントが発火しないボタンについては、多くの場合、このログに記録が残ります。

コンパイルが通ってもゲーム内で期待どおりに動かない場合は、ゲームの `Player.log` を AI に渡します。調査の進め方やログの保存先、探すべき行は、[コンパイルエラーとデバッグの「AI アシスタント向け」の節](/wasm/errors-and-debugging/#for-ai-assistants)で確認できます。

一つのツールで解決できない場合は、別のツールでも調べます。Claude、Gemini、ChatGPT では見落としやすい点が異なるため、別のツールに同じ内容を渡すと、手がかりが見つかることがあります。

## 関連ページ [#see-also]

スクリプトを手書きする手順は[クイックスタート](/wasm/quickstart/)にあり、作成から実行までの一連の流れは [WASM スクリプトの作成](/wasm/authoring/)で確認できます。[UnityEvent の参照先の付け替え](/wasm/unity-events-rewiring/)では `[ExternallyVisible]` が呼び出しに関わる仕組みを説明し、[権限とアクセス制御](/wasm/permissions/)ではワールド用とプロップ用のリンカーの違い、オーナーとスコープのチェックを扱います。VRChat から移植する際は、クリエイターも AI も [UdonSharp と CVR WASM の対応表](/wasm/udonsharp-mapping/)を参照できます。[サンプル](/wasm/examples/)には、AI に渡して実装の参考にできるコードを掲載しています。
