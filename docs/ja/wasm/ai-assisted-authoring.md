---
title: "AI を使ったスクリプトの作成"
description: "Claude、Gemini、ChatGPT、またはローカルの Ollama モデルで、コンパイルできて実際に動く CVR の WASM スクリプトを作成するためのガイドです。サンドボックスの制約、貼り付け用のシステムプロンプト、出力の確認項目を紹介します。"
tags: [wasm, ai, authoring]
sourceHash: "f7555d36c612"
---

AI アシスタントに CVR の WASM スクリプトを書かせるには、作業を始める前にサンドボックスで何が許可されているかを伝えてください。以下のシステムプロンプトと CVR 固有 API の一覧を渡し、出力をページ後半のチェックリストで確認します。生成されたスクリプトが動かない原因の多くは、`[ExternallyVisible]` の付け忘れ、VRChat の書き方の流用、プロップやアバターからのワールド専用 API の呼び出しです。

CVR の WASM スクリプトは C# で書き、NativeAOT で `.wasm` モジュールにコンパイルします。このモジュールは CVR クライアント内の [Wasmtime](https://wasmtime.dev) で動きます。公開されているホスト側 API の範囲は狭く、明確に定義されています。AI アシスタントは .NET の基本クラスライブラリがすべて使えると想定しがちです。その結果、通常の C# プロジェクトではコンパイルできても、CCK のビルド時にバリデーターで弾かれたり、実行時にエラーも出さずに何もしなかったりするコードを生成します。

## Markdown 版のページを AI に渡す

Web ページの取得ツールは、表示用のページを要約してコードブロックを省くことがよくあります。AI には Markdown 版を指定してください。各ページの URL の末尾に `.md` を付けます（例は https://cvr.wiki/wasm/api/cvr-input.md です）。セクション全体を渡すには https://cvr.wiki/wasm/llms-full.txt と https://cvr.wiki/wasm/api/llms-full.txt を、ページ索引を渡すには https://cvr.wiki/llms.txt を使ってください。プロップ用スクリプトなら、[プロップのスクリプティングガイド](prop-scripting.md)（https://cvr.wiki/wasm/prop-scripting.md）で必要な情報を手短に伝えられます。Physics、Camera、Input、CVR の各 API をメンバー単位で利用できるかどうかと、実際に動くレイキャストの書き方を確認できます。

## コードを書く前に AI に伝える制約

次の内容をシステムプロンプトに貼り付けてください。Claude ではプロジェクトの指示、Gemini では Gem のコンテキスト、ChatGPT ではカスタム指示、Ollama では Modelfile の `SYSTEM` に設定します。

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

## 現行版の CVR 固有バインディング一覧

> この一覧は CCK 4.0.3-Preview.2-WASM（WASM モジュール 0.0.86）時点のものです。CCK が更新されるたびに確認してください。Unity 側の一覧は[バインディング一覧](/wasm/api/bindings-surface/)にあり、ワールド専用の型も確認できます。

API の大部分は Unity のものです。Camera、Mesh、Animator、NavMeshAgent、RectTransform、AudioSource、Material、Texture2D などは Unity のドキュメントどおりに動作します。ただし、ワールド専用のメンバーはプロップやアバターでは何もしません。以下のクラスは CVR が追加したもので、Unity のドキュメントには載っていません。それ以外の API については、AI に Unity のドキュメントを参照させてください。

各表では、どのメンバーがあるか、どの引数を取り、何を返すかを確認できます。詳しい使い方は API ごとのページにあるので、複雑なコードを書かせる前に該当するページを AI に渡してください。

### `WasmScripting` 名前空間の基底クラスとランタイム機能

`WasmBehaviour` は、スクリプトが継承する基底クラスです。

| メンバー | シグネチャ | 補足 |
|---|---|---|
| `[ExternallyVisible]`（メソッドに付ける属性） | なし | Unity の永続イベントや `TriggerScriptEvent` の呼び出し先となる公開メソッドに必要です。この属性がないと、呼び出しても何も起きません。 |
| `[WasmSerialized]`（フィールドに付ける属性） | なし | 保存と読み込みをまたいでフィールドの値を保持します。コールバック間の実行時の状態を保持するためのものではありません。 |

`Networking` は、同じコンテンツを実行するクライアント間でメッセージをやり取りするための仕組みです。ワールド、プロップ、アバターで利用できます。どの呼び出しにもアクセスチェックがないため、アバタースクリプトでも動作します。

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

`BufferWriter`（`IDisposable` を実装するクラス）と `BufferReader`（`ref struct`）は、メッセージをバイト列に詰めたり、バイト列から読み出したりするために使います。詳しくは [BufferReader と BufferWriter](/wasm/api/buffer-reader-writer/) を参照してください。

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

`FileStorage` はワールド専用の API です。キーと値を対応付けるストレージに近い使い方ができ、利用には `WorldPermissions.FileStorageApiAllowed` が必要です。ファイルは、ローカルのアプリケーションデータフォルダー内にある `ChilloutVR/WorldData/<worldId>/LocalStorage/` に置かれます。現在のゲームビルドでは、ファイルの作成にも `FileStorageReadRawFiles` が必要です。存在しないファイル名で `ReadFile` を呼ぶと例外が発生し、オフセットに 0 より大きい値を指定して `WriteFile` を呼ぶと、ファイルの末尾に追記されます。詳しくは[ファイルストレージ](/wasm/file-storage/)を参照してください。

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

`WorldPermissions` は、実行時にユーザーに権限を求めるために使います。

| メンバー | シグネチャ |
|---|---|
| `CurrentPermissions` | 静的な `WorldPermissions`（現在許可されている権限） |
| `Request` | `static (WorldPermissions permissions) → void`（セッションごとに 1 回） |
| フィールドは `AccessUserIdentity` `bool`、`FileStorageApiAllowed` `bool`、`FileStorageReadRawFiles` `bool`、`FileStorageStorageLimit` `long`（既定値は 4 MB）、`HttpApiAllowed` `bool`、`HttpAllowedDomains` `string[]` |

`WasmUtils` を使うと、スクリプトがどのコンテキストで動いているかを確認できます。各コンテキストの意味は `/wasm/permissions/` を参照してください。

| メンバー | シグネチャ |
|---|---|
| `GetObjectContext` | `() → CVRScriptObjectContext`（World、Prop、Avatar のいずれか。`CVR_SCRIPTING_CONTEXT_*` の定義によってビルド時に決まり、ホストの呼び出しはありません。） |
| `GetScopeContext` | `(UnityEngine.Object unityObject) → CVRScriptScopeContext`（Self、ExternalContent、GameInternal、None のいずれか） |
| `GetOwnerContext` | `() → CVRScriptOwnerContext`（ワールドでは `Any`、プロップではスポーンしたプレイヤー側で `Self`、それ以外では `Other`。現在のゲームビルドではアバターは `None`。） |

### `CVR` 名前空間のゲーム側 API

静的クラスの `LocalPlayer` は、このクライアントを実行しているプレイヤーを表します。ワールドとプロップで利用できます。アバターで動作するのは、アクセスチェックのない `PlayerObject`、`GetPlaySpaceScale`、`GetPlaySpaceOffset`、`CharacterController` のゲッターだけです。

| メンバー | シグネチャ |
|---|---|
| `PlayerObject` | `static Player` |
| `GetPlaySpaceScale` | `() → float` |
| `GetPlaySpaceOffset` | `() → Vector3` |
| `SetHeadHiddenCamera` | `(Camera camera, bool hideHead) → void`（カメラはスクリプト自身のコンテンツ内にある必要があります。） |
| `Respawn` | `() → void` |

静的クラスの `LocalPlayer.CharacterController` は、ローカルプレイヤーの移動と物理演算を扱います。約 140 のメンバーがあり、すべて [LocalPlayer.CharacterController](/wasm/api/character-controller/) に載っています。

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

`Player` は、リモートプレイヤーまたはローカルプレイヤーを指すハンドルです。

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

`Avatar`、`Prop`、`Portal` はユーザーコンテンツを指すハンドルです。メソッド名には `Get*()` の形式が使われています。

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

`AvatarPoint` は、プレイヤーの視点や音声の位置を表します。視点はアバターの頭のボーンの子なので、正面方向はカメラと完全には一致せず、頭のボーンに従います。照準の向きには `Camera.main` を使ってください。詳しくは [CVR のホスト関数の AvatarPoint の節](api/cvr-bindings.md#avatarpoint)を参照してください。

| メンバー | シグネチャ |
|---|---|
| `GetPointTransform` | `() → Transform` |
| `GetPointPosition` / `GetLocalPointPosition` / `GetRelativePointPosition` | `() → Vector3` |
| `GetPointRotation` / `GetLocalPointRotation` / `GetRelativePointRotation` | `() → Quaternion` |
| `GetPointForward` / `GetPointRight` / `GetPointUp` | `() → Vector3` |

`World` は現在のワールドを指すハンドルで、ワールド専用です。現在のゲームビルドではどのメンバーも `NotImplementedException` をスローするので、例外を捕捉するか、呼び出しを避けてください。

| メンバー | シグネチャ |
|---|---|
| `GetCurrentWorld` | `static () → World` |
| `Name` ／ `ContentId` | プロパティ `string` |

`WorldSettings` はワールド専用の静的クラスです。

| メンバー | シグネチャ |
|---|---|
| `SetPropVisibility` | `(bool visible) → void` |
| `SetPlayerVisibility` | `(bool visible) → void` |

静的クラスの `CVRInput` は、すべてのコンテンツ種別でプレイヤーの入力を扱います。`Set*` による入力の上書きがゲームに反映されるのは、ワールドの仮想マシン（VM）から `OnInputReady` 内で呼び出した場合だけです。詳しくは [CVRInput](/wasm/api/cvr-input/) を参照してください。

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

`CVRCamera`、`CVRPlayerCamera`、`CVRPortableCamera` は CCK のスタブとして残っていますが、この CCK とゲームビルドではどのメンバーもバインドされていないため、使わないでください。詳しくは [CVRCamera](/wasm/api/cvr-camera/) を参照してください。

### `WasmScripting.ProxyExtensions`

| メンバー | シグネチャ |
|---|---|
| `IsDestroyed`（`object` の拡張メソッド） | `() → bool`（`UnityEngine.Object` のプロキシが破棄済みのアセットを指している場合に true を返します。） |

CVR 固有の API は以上です。AI がほかの API を呼び出そうとしたら、標準の UnityEngine か、上で紹介した標準の `WasmScripting` にあるかを確認させてください。実在しない API は書かないように指示してください。

## AI に渡す参照先の URL

次のページを AI に渡しておくと、コードを書く際に必要な仕様を参照できます。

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

Web を参照できるツールを使っているなら、学習データだけに頼らず、これらの URL を取得するように指示してください。Claude では WebFetch、Gemini ではグラウンディング、ChatGPT ではブラウジングを使います。

## ツールごとの使い方

### Claude

制約はプロジェクトの指示に入れ、その中に「参照資料」の節を作って URL を追加してください。WebFetch を有効にし、API に関する質問に答える前にバインディングのページを読むように Claude に指示してください。

Claude は数段落にわたる XML ドキュメントコメントを付けがちです。「コメントは 1 行で、ドキュメンテーション文字列や `<summary>` ブロックは書かない」と伝えてください。`BufferWriter` と `BufferReader` のサンプルを一度渡せば、その後は同じ書き方をうまく使えます。

### Gemini

制約を入れた Gem は使えますが、Gemini は Claude よりも早く「`System.Net.Http` を使えばよい」といった提案に戻りがちです。数往復ごとに参照資料を確認させてください。公開ドキュメントの URL を使ったグラウンディングが安定しています。

Gemini は CVR の `Player` クラスと VRChat の `VRCPlayerApi` を混同し、メソッドを取り違えることがあります。早めに確認してください。

### ChatGPT (GPT-4o / o1 / o3 / 4.5)

制約をカスタム指示かプロジェクトに入れてください。推論モデル（o1、o3）はメッセージタグの表を考えるのが得意なので、コードを書く前に通信フォーマットを明示させてください。単一ファイルのスクリプトなら 4o で十分です。複数のビヘイビアーが関わる大きめのスクリプトでは、先に構成を考えさせるとうまく進みます。

### Ollama とローカルモデル

制約は Modelfile の `SYSTEM` に入れ、短くまとめてください。ローカルモデルは会話が長くなると早い段階で文脈を保持しきれなくなります。ごく単純なスクリプト以外では、約 80 億パラメーター未満のモデルは避けてください。

規模が大きい場合は、使う API の選定、実装、レビューを別々に進めてください。一度にすべてを任せるより、各工程を小さいコンテキストウィンドウに収められます。

## ユーザーメッセージ用のプロンプトテンプレート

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

実装前に使うバインディングを挙げさせ、確認が済むまで待つように指示すると、実在しない API の大半をその段階で見つけられます。

## AI アシスタントが陥りやすい落とし穴

エラーが出ない不具合で最も多いのは、Button の呼び出し先に `[ExternallyVisible]` が付いていないことです。コードは正しく見え、コンパイルもアップロードもできますが、クリックしても何も起きません。AI の出力で `Button.onClick` の呼び出し先をすべて探し、この属性が付いているか確認してください。

`UnityEngine.Input.GetKey(...)` はワールドスクリプトにだけバインドされています。プロップやアバターでは `CVR.CVRInput.GetButtonDown(CVRButton.X)` を使うか、`CVRInput.Movement` と `Look` の入力軸を読み取ってください。

`System.IO.File`、`StreamReader`、`Path.Combine` は使えません。データの永続化には `WasmScripting.FileStorage` を使います。AI が `FileStorage.WriteAllText` というヘルパーを出力することがありますが、実際にあるのは `WriteFile(name, Span<byte>)` と、`offset` を取るオーバーロードだけです。`HttpClient` と `UnityWebRequest` もバインダーに含まれていません。CVR ではワールド権限を取得すると HTTP を使えます。詳しくは `/wasm/world-permissions/` を参照してください。

ゲストはシングルスレッドなので、あちこちに `async Task` を書いても処理は速くなりません。`async/await` は使えますが、並列には実行されず、ワーカースレッドも使えません。実行時に `UnityEngine.Object.Find` や `GameObject.Find` を呼び出すことはできますが、検索が遅いため、Inspector で参照を設定しておいてください。

AI は VRChat の UdonSharp で使う `Networking.LocalPlayer.IsUserInVR()`、`[UdonSynced]`、`RequestSerialization()`、`SendCustomNetworkEvent` などを出力することがありますが、CVR の WASM ではどれも使えません。移植の際は [UdonSharp との対応表](/wasm/udonsharp-mapping/)を参照してください。VRChat のインタラクションイベント `override void Interact()` も WASM にはありません。`CVRInteractable` の UnityEvent を、`[ExternallyVisible]` を付けたメソッドに接続してください。

AI は `[WasmSerialized]` がメソッド呼び出し間の実行時の状態を保持すると考えることもあります。この属性が関わるのは保存と読み込みだけです。実行時の状態は通常のフィールドに保持してください。

## 公開前のチェックリスト

1. クラスが `public partial` で、`WasmScripting.WasmBehaviour` を継承していることを確認してください。
2. UnityEvent の永続リスナーが呼び出すメソッドはすべて `public` で、`[ExternallyVisible]` が付いていることを確認してください。Inspector で接続先に指定した名前は、スクリプトのメソッド名と完全に一致させてください。
3. `System.IO`、`System.Net`、`System.Reflection.Emit` のインポートがなく、`System.Threading.Tasks` を多用していないことを確認してください。
4. Unity と CVR の各 API 呼び出しに対応する項目が `/wasm/api/cvr-bindings/` または `/wasm/api/unity-surface/` にあることを確認してください。手早く確認するには、スクリプトとバインディングのページを AI に渡し、資料で裏付けられない呼び出しを指摘させてください。
5. ネットワーク通信には `BufferWriter` と `BufferReader` を使ってください。受信時には、`sender` が想定した送信元か確認してください。たとえば、ネットワーク ID が最小で権限を持つプレイヤー、プロップをスポーンしたプレイヤー、対象の ID などと照合します。
6. `[WasmSerialized]` は、保存と読み込みをまたいで保持する必要があるフィールドにだけ付けてください。カウンターや selected[] のような配列には付けません。
7. 秘密情報をコードに直接書いていないことを確認してください。脅威モデルは Lua と同じで、スクリプトの全バイトがすべてのクライアントに配布されます。

## AI が行き詰まったとき

各バインディングのページが参照している CCK のスタブ（たとえば `CVR.Player`）を AI に見せてください。そこに実際のメソッドシグネチャが記載されています。それでも解決しなければ、確認したいバインディングを 2 つか 3 つだけ使う小さなテストプログラムを作らせ、アップロードしてください。スクリプトが小さいほど、問題の切り分けが早く済みます。

イベントからメソッドが呼び出されない場合は、ビルドログの `[RewireUnityEvents]` の行を貼り付け、AI に読ませてください。ポインターを合わせると強調表示されるのに、押してもイベントが発火しないボタンは、たいていこのログに手がかりがあります。

コンパイルは通るのにゲーム内で意図どおりに動かない場合は、ゲームの `Player.log` を AI に渡してください。[コンパイルエラーとデバッグの「AI アシスタントを使う場合」の節](/wasm/errors-and-debugging/#for-ai-assistants)に、調査の手順、ログの保存先、探すべき行が載っています。

ひとつのツールで解決できないときは、別のツールでも試してください。Claude、Gemini、ChatGPT は見落としやすい箇所が異なるので、別のツールに見せると解決の糸口が見つかることがあります。

## 関連ページ

[クイックスタート](/wasm/quickstart/)ではスクリプトを手書きする手順を、[スクリプトの作成](/wasm/authoring/)では作成から実行までの流れを説明します。[UnityEvent の接続の書き換え](/wasm/unity-events-rewiring/)では `[ExternallyVisible]` の仕組みを、[権限](/wasm/permissions/)ではリンカーの違いとオーナーおよびスコープのチェックを説明します。[UdonSharp との対応表](/wasm/udonsharp-mapping/)は、VRChat から移行する人やその作業を手伝う AI に役立ちます。[サンプル](/wasm/examples/)には、AI に渡せる実装例が載っています。
