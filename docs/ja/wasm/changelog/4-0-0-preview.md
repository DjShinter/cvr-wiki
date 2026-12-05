---
title: 4.0.0 プレビュービルド
description: 4.0.0 Preview.11.WASM.1 から Preview.27-WASM.27 までの WASM 対応 CCK ビルドです。
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

クローズドテスト向けのプレビュービルドです。最初の WASM ビルドから最後の `Preview.27` ビルドまでを、古い順に掲載しています。

## 4.0.0-Preview.11.WASM.1

WASM のクローズドテスト参加者に配布された最初のビルドです。

**開発者の投稿**

`CVRDataStore` コンポーネントが追加されました。バインド先はなく、MOD 制作者専用です。`CVRParameterStream` に `TimeSinceAFK`、`CVRInteractable` に `DisplayGroupDetailPage` が追加されました。ビルドパネルにパノラマのプレビューが追加され、奥行き付きの新しいポータル用パノラマに合わせて撮影処理が改修されました。ワールドでは VRAM 使用量の検証が省略されます。

`CVRInteractable` でネットワーク ID が重複したときの自動修正が直りました。アップロード処理も調整され、サーバーがファイルごとに状態を管理するようになりました。変数の更新と部分アップロードに対応する新しいアップロード用エンドポイントも追加されました。テストモードでは、ライフサイクルイベントより先にコンテンツを処理するようになりました。最新版の LTCGI でアダプターがエラーになる問題も修正されました。

**WASM**

Play Mode でテストできるようになりました。`CVRInteractable` から WASM のメソッドを呼び出せます。`WasmBehaviour` の `TriggerScriptEvent` にメソッド名を渡してください。呼び出すメソッドには `[ExternallyVisible]` が必要です。WASM モジュールは自動でダウンロードされ、`%APPDATA%`（後のバージョンでは `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`）に展開されます。

**［確認済み］** Wasmtime 22.0.0（`Packages/Wasmtime.22.0.0/`）が同梱されています。Windows、Linux、macOS-x64、macOS-arm64 用のネイティブライブラリが含まれます。

## 4.0.0-Preview.11-WASM.2

**開発者の投稿**

元のシーンがアンロードされるため、ワールドをローカルや Play Mode でテストできない問題が修正されました。**WASM** では、`MenuItem` から基本テンプレートを使って `WasmBehaviour` を作成できます。

## 4.0.0-Preview.11-WASM.3

**開発者の投稿**

**WASM** モジュールが更新され、Interactable から使えるようになりました。

## 4.0.0-Preview.11-WASM.4

ブランチは WASM、ビルド ID は **20022802** です。

**開発者の投稿**

エディターの起動中にビルドターゲットを切り替えるとクラッシュするのを防ぐため、`EnvConfig` の処理を遅らせました。**WASM** では、ワールドのビルドで WASM が正しく初期化されない問題に対処しました。対象はローカルテストと通常のアップロードで、修正の効果は未確認です。

**［確認済み］** `WasmScriptingBridge` が再び初期化されるようになりました。後のイベント処理のコードからも参照されています。

## 4.0.0-Preview.11-WASM.5

ブランチは WASM、ビルド ID は **20023329** です。

**開発者の投稿**

`OnBecameVisible` と `OnBecameInvisible` が呼び出されるようになりました。`LocalPlayer.GetPosition()` と `GetRotation()` が追加されました。

## 4.0.0-Preview.11-WASM.6

**開発者の投稿**

ワールドのビルドで対象シーンのライトマップデータが壊れる問題が修正されました。**WASM** では、プロジェクトディスクリプターのコンポーネントが追加されました。Linux でも動作する可能性がありますが、未検証です。

## 4.0.0-Preview.12-WASM.8

7 は欠番です。アーカイブによると一般公開されていません。

**開発者の投稿**

**WASM** では、`CCKWasmProjectDescriptor` が修正されました。コンテンツのルートに追加すると、デバッグの切り替え、スクリプトの強制追加、プロジェクトのプリプロセッサー定義、外部プロジェクトディレクトリの指定ができます。Linux 対応にも追加の修正が入りました。「Verbose Wasm Build」オプションが追加されました。

## 4.0.0-Preview.12-WASM.9

**開発者の投稿**

**WASM** では、修正済みの `WasmBinder` でリンク用コードが再生成されました。モジュールのバージョンも更新されました。

## 4.0.0-Preview.12-WASM.10

ブランチは一時的に NAK、ビルド ID は **20249206** です。

**開発者の投稿**

`LocalPlayer.Get/SetVelocity` と `LocalPlayer.Get/Set` プロパティ（位置、回転、速度）が追加されました。

シリアライザーのソースジェネレーターが修正されました。名前空間内の `WasmBehaviour` が動作するようになり、インスタンスの自動実装プロパティも正しく処理されます。生成されたシャドークラスに「unserializable types」が含まれるために AssetBundle のビルドが失敗する問題も修正されました。

**［背景］** WASM ブランチのビルド設定に不具合が発生したため、このビルドは一時的に `NAK` ブランチで配布されました。

## 4.0.0-Preview.12-WASM.12

11 は欠番です。

**開発者の投稿**

`OnPortalCreated(Portal portal)` と `OnPortalDestroyed(Portal portal)` のイベントが追加されました。`CustomRenderTexture`、`Texture2DArray`、`Texture3D` がバインドされました。

WasmBehaviour の初期化、デシリアライズ、メソッドの呼び出しが見直され、モジュール側で**リフレクションが不要になりました**。必要に応じて使えるよう、プロジェクトディスクリプターに `Enable Reflection` トグルが追加されました。

## 4.0.0-Preview.12-WASM.13

ブランチは WASM、ビルド ID は **20599241** です。

**開発者の投稿**

`List<Object>` と `List<WasmBehaviour>` のシリアライズが修正されました。

## 4.0.0-Preview.12-WASM.14

ブランチは WASM、ビルド ID は **20599241** です（前のビルドと同じ ID が再利用されました）。

**開発者の投稿**

**権限の仕組みが導入されました。** プロップやアバターでの `Instantiate` など、一部の既存の動作は意図的に無効になりました。ただし、動かなくなった箇所の多くは、既定の権限がまだすべてのバインディングに合っていなかったことによるものです。

バインディングが例外をスローしても VM は停止しなくなりました。例外はゲストに転送され、ゲスト側でスローされます。実装から漏れていた構造体のシリアライズが追加されました。`[SerializeField]` 属性が正しく機能しない問題も修正されました。

## 4.0.0-Preview.12-WASM.15

**開発者の投稿**

`sbyte` のシリアライズが失敗する問題が修正されました。Unity のエディター専用属性（`ColorUsage`、`HideInInspector`、`Property`、`Space`、`Tooltip`、`Header`）は、通常のビルドでは WASM モジュールに含まれなくなりました。含めるにはプリプロセッサー定義の `UNITY_EDITOR_ATTRIBUTES` を指定してください。

## 4.0.0-Preview.13-WASM.16

ブランチは WASM、ビルド ID は **20913710** です。

**開発者の投稿**

`Instantiate`、`AddComponent`、`GetComponent` で `WasmBehaviour` を扱えるようになりました。`GetComponent` が取得したコンポーネントと同じ実際の型のオブジェクトを返さない問題が修正されました。

**`CVRInput` API が追加されました。** WASM 専用の入力モジュールが用意され、ワールドと自分のアバターのスクリプトから入力を設定できます。`FileStorage` が作業用ディレクトリを作成しない問題も修正されました。

## 4.0.0-Preview.13-WASM.17

ブランチは WASM、ビルド ID は **20940079** です。

**開発者の投稿**

WASM の入力モジュールで VR の入力が機能しない問題が修正されました。`FileStorage` が null ポインターを持つファイルを返す問題も修正されました。

## 4.0.0-Preview.13-WASM.18

ブランチは WASM、ビルド ID は **21097861** です。

**開発者の投稿**

コンピュートシェーダーに必要な `GraphicsBuffer` のバインディングが修正されました。`GeometryUtility` と `CVRCamera` のバインディングが追加されました。アバター、プロップ、ワールドの各コンテキストで実行するためのプリプロセッサー定義（`CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}`）も追加されました。

## 4.0.0-Preview.13-WASM.18.1

**開発者の投稿**

CCK に同梱されている `Newtonsoft.Json` アセンブリが、ほかの `Newtonsoft.Json` アセンブリと競合する問題が修正されました。

## 4.0.0-Preview.16-WASM.18.1

**開発者の投稿**

Unity 2022 系でのアップロードが修正されました。

## 4.0.0-Preview.16-WASM.19

**開発者の投稿**

WASM モジュールに `Unity.Mathematics` が追加されました。シリアライズ可能な型の定義が複数の部分定義に分かれているとモジュールが動かなくなる問題が修正されました。実行時のいくつかの処理で「reflection must be enabled」と表示され、リフレクションが必須になる問題も修正されました。

## 4.0.0-Preview.16-WASM.20

**開発者の投稿**

`WasmBehaviour` を間接的に継承したビヘイビアーが動作しない問題が修正されました。`Object.Instantiate` にもリフレクションなしで動作するための修正が入りました。

## 4.0.0-Preview.16-WASM.20.1

**開発者の投稿**

ゲームイベントが動作しない問題が修正されました。

## 4.0.0-Preview.16-WASM.20.2

**開発者の投稿**

`WasmBehaviour` のイベントが一切動作しない問題が修正されました。

## 4.0.0-Preview.16-WASM.21

**開発者の投稿**

シリアライズが見直され、変更による不具合の再発を検出するテストの仕組みが導入されました。`WasmBehaviour` で `UnityEvent` をシリアライズできるようになりました。**自分のコード内でのみ**利用でき、WASM を書かない人でもドラッグ＆ドロップで設定できるプレハブを想定しています。`GetComponent` の各メソッドにもリフレクションなしで動作するための修正が入りました。

## 4.0.0-Preview.22-WASM.22

ブランチは WASM、ビルド ID は **22346714** です。

**開発者の投稿**

`ISerializableCallbackReceiver` のイベント（OnBeforeSerialize／OnAfterDeserialize）が追加されました。

**`WorldPermissions` API が追加されました。** 現在の権限を確認でき、変更はセッションごとに一度リクエストできます。WasmBehaviour のイベント `OnWorldPermissionsChanged` が追加されました。**`UserId` と `Username` には User Identity 権限が必要です。** ファイルストレージは File Storage、Read Raw Files、File Storage Limit の各権限で制御されます。ワールドのファイルストレージの保存先は `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage` に変わりました。World Details メニューの Permissions からワールドの権限を表示できるようになりました。ワールドはセッションごとに一度、`WorldPermissions.RequestPermissions(...)` で権限の確認ダイアログを表示できます。

ネットワーク上のプレイヤーは、プレイヤーの GUID のハッシュに代わり、DarkRift のクライアント ID で管理されるようになりました。WASM のアクセスマネージャーのハンドル管理が作り直されました。**VM の実行制限は Wasmtime の燃料方式からエポックによる割り込みに切り替わり**、パフォーマンスが向上しました。シリアライズの実装も整理され、マジックナンバーが取り除かれました。

## 4.0.0-Preview.27-WASM.23

ブランチは `feature_wasm`、ビルド ID は **22724834** です。

**開発者の投稿**

ワールドから使える **Prop** の API が3つ公開されました。`SetCollisionExcludeLayers(LayerMask mask)`、`GetCollisionExcludeLayers()`、`ResetCollisionExcludeLayers()` です。アバター向けにも実装されましたが、まだ正しくバインドされていませんでした。

## 4.0.0-Preview.27-WASM.24

ブランチは `feature_wasm`、ビルド ID は **22727107** です。

**開発者の投稿**

**`WasmUtils` API** が追加されました。

| シグネチャ |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

バインディングが例外をスローすると、Unity 側のログにバインディングクラスが出るようになりました。ゲスト側で呼び出しのたびに try/catch で囲む必要はありません。

## 4.0.0-Preview.27-WASM.25

ブランチは `feature_wasm`、ビルド ID は **22791065** です。

**開発者の投稿**

**LocalPlayer** に次のメンバーが追加されました（ワールド専用）。

| メンバー | 補足 |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | プレイヤーの全コライダーに対して `Physics.IgnoreCollision` を呼び出します。 |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | 渡したカメラの `OnPreCull` が発火すると、頭部の表示制御がローカルプレイヤーの頭を非表示にします。 |
| `Respawn()` | 補足なし |

ワールド専用の新しい **WorldSettings** API に `SetPropVisibility(bool)` と `SetPlayerVisibility(bool)` が追加されました。`CVRWorld.SetPlayerPropVisibility` と `SetPlayerRemotePlayerVisibility` とそれぞれ同じ効果です。`FileStorage` から未使用のスタブ `CanUseFileStorage` と `RequestUseFileStorage` が削除されました。

**［確認済み］** 現在の CCK の `FileStorage` シムには `CanUseFileStorage` と `RequestUseFileStorage` のヘルパーがありません。`WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` を呼び出し、`OnWorldPermissionsChanged` で `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` を確認してから利用してください。

## 4.0.0-Preview.27-WASM.26

ブランチは `feature_wasm`、ビルド ID は **22792582** です。

**開発者の投稿**

| API | メンバー | 補足 |
| --- | --- | --- |
| **LocalPlayer**（ワールド専用） | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | `SetPosition` と `SetRotation` を続けて呼ぶより効率がよく、結果も予測しやすくなります。接地状態と足場への追従を再計算するには `updateGround = true` を指定してください。 |
| **LocalPlayer**（ワールド専用） | `SignalDiscontinuity()` | プレイヤーを移動させたあとに呼び出してください。アバターの揺れものとリモートプレイヤーの補間が途中の移動を飛ばすので、本人にもほかのプレイヤーにも移動先へ瞬時に切り替わって見えます。 |
| **Networking** | `long GetServerStartTime()` | サーバーが起動した時刻を Unix タイムスタンプ（ミリ秒）で返します。 |
| **Networking** | `long GetServerUptime()` | サーバーの稼働時間（ミリ秒）を返します。 |

## 4.0.0-Preview.27-WASM.27

ブランチは `feature_wasm`、ビルド ID は **22810120** です。

> *「このビルドには既存 API の破壊的変更がいくつも含まれます。以前お伝えしたとおり、まだ設計と開発の初期段階なので、こうした変更は今後も頻繁に入ります。API が変わった場合は、たいていコードの手直しと再コンパイルが必要です。」*

**破壊的変更として、プロパティが `Get*()` メソッドに変わりました。** 開発チームによると、マーシャリングのコストが呼び出し側から分かるようにするためです。この規約は CVR が提供する API に限られ、UnityEngine やライブラリの API には適用されません。さらに、`UnityEngine.Avatar` や `CVRAvatar` コンポーネントとの名前の衝突を避けるため、すべての CVR API に接尾辞 `Api` を付ける案も検討されています（`PlayerApi`、`AvatarApi`、`PropApi`、`PortalApi`、`CloneApi` など）。

**Prop の変更**

| 変更前 | 変更後 |
| --- | --- |
| `Spawner` プロパティ | `GetSpawner()` |
| `RootObject` プロパティ | `GetRootObject()` |
| `RootTransform` プロパティ | `GetRootTransform()` |
| `Name` プロパティ | `GetName()` |
| `ContentId` プロパティ | `GetContentId()` |

**Player の変更**

| 変更前 | 変更後 |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar の変更**

| 変更前 | 変更後 |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** にも `SetCollisionExcludeLayers(LayerMask)`、`GetCollisionExcludeLayers()`、`ResetCollisionExcludeLayers()` が追加されました。

そのほか、`CVR.Avatar` API とそのバインディングが使えるようになりました（例は `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();` です）。アクセスマネージャーのハンドル管理を作り直してから有効期間のチェックが正しく機能していなかった問題が修正されました。**`Username` はワールド権限 User Identity の対象から外れました。** `GetUsername()` に `AccessUserIdentity` は不要になりましたが、`GetUserId()` には引き続き必要です。Avatar、Prop、Player のバインディングがホストとゲストの間で例外を受け渡す処理で包まれていなかった問題も修正されました。バインディングで例外が起きたときのエラーログには、バインディングクラスが表示されるようになりました。
