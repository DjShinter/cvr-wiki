---
title: 4.0.0 プレビュービルド
description: WASM を搭載した CCK 4.0.0 の Preview.11.WASM.1 から Preview.27-WASM.27 までの変更履歴です。
tags: [wasm, changelog, history]
sourceHash: "b4e4ff841386"
---

WASM のクローズドテストに配布されたプレビュービルドの変更履歴です。WASM が初めて配布されたビルドから最後の `Preview.27` ビルドまで、古い順に掲載しています。

## 4.0.0-Preview.11.WASM.1 [#400-preview11wasm1]

WASM のクローズドテストグループに初めて配布されたビルドです。

**開発者の投稿**

MOD 制作者向けに `CVRDataStore` コンポーネントが追加されましたが、バインド先はありません。`CVRParameterStream` には `TimeSinceAFK` が、`CVRInteractable` には `DisplayGroupDetailPage` が追加されました。ビルドパネルでパノラマをプレビューできるようになり、ポータルの撮影処理も、新しい奥行き付きパノラマに合わせて見直されました。ワールドでは VRAM 使用量の検証を省略します。

`CVRInteractable` でネットワーク ID が重複した場合の自動修正処理が修正されました。アップロード時は、サーバー側でファイルごとの状態を扱うようになり、変数の更新と部分アップロードに対応する新しいエンドポイントも追加されました。テストモードは、ライフサイクルイベントが発生する前にコンテンツを処理するように見直され、最新版の LTCGI でアダプターがエラーを起こす問題も修正されました。

**WASM**

Play Mode でテストできるよう修正されました。`CVRInteractable` から WASM のメソッドを呼ぶには、対象の `WasmBehaviour` の `TriggerScriptEvent` にメソッド名を渡します。呼び出し先のメソッドには `[ExternallyVisible]` が必要です。また、WASM モジュールは自動でダウンロードされ、`%APPDATA%` に展開されるようになりました（後のバージョンでは `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`）。

**［確認済み］** Wasmtime 22.0.0（`Packages/Wasmtime.22.0.0/`）が、Windows、Linux、macOS-x64、macOS-arm64 用のネイティブライブラリとともに同梱されています。

## 4.0.0-Preview.11-WASM.2 [#400-preview11-wasm2]

**開発者の投稿**

元のシーンがアンロードされるためにワールドをローカルでも Play Mode でもテストできなかった問題が修正されました。**WASM** では `MenuItem` が追加され、基本テンプレートから `WasmBehaviour` を作成できるようになりました。

## 4.0.0-Preview.11-WASM.3 [#400-preview11-wasm3]

**開発者の投稿**

**WASM** モジュールが更新され、Interactable 経由の呼び出しが動作するようになりました。

## 4.0.0-Preview.11-WASM.4 [#400-preview11-wasm4]

ブランチ WASM、ビルド ID **20022802**

**開発者の投稿**

Unity エディターの起動中にビルドターゲットを切り替えてもクラッシュしないよう、`EnvConfig` の処理を遅らせました。**WASM** では、ローカルテストや通常のアップロードで、ワールドのビルド時に WASM が正しく初期化されない問題に対処しました。この修正で解消したかは確認されていません。

**［確認済み］** `WasmScriptingBridge` の初期化が復旧しました。後のビルドのイベント処理でも、このブリッジを参照しています。

## 4.0.0-Preview.11-WASM.5 [#400-preview11-wasm5]

ブランチ WASM、ビルド ID **20023329**

**開発者の投稿**

`OnBecameVisible` と `OnBecameInvisible` がイベントに接続され、対応するタイミングで呼ばれるようになりました。また、`LocalPlayer.GetPosition()` と `GetRotation()` が追加されました。

## 4.0.0-Preview.11-WASM.6 [#400-preview11-wasm6]

**開発者の投稿**

ワールドをビルドした際に、対象シーンのライトマップのデータが破損する問題が修正されました。**WASM** ではプロジェクトディスクリプターのコンポーネントが追加され、Linux でも動作する可能性がありますが、Linux での動作は未検証です。

## 4.0.0-Preview.12-WASM.8 [#400-preview12-wasm8]

7 は、アーカイブ上では一般公開されていないため省略しています。

**開発者の投稿**

**WASM** では `CCKWasmProjectDescriptor` が修正されました。コンテンツのルートに追加すると、デバッグの有効・無効を切り替えたり、スクリプトを強制的にビルド対象に含めたりできます。プロジェクトのプリプロセッサー定義や、既定の代わりに使う外部プロジェクトのディレクトリも指定できます。Linux 対応にも追加の修正が入り、「Verbose Wasm Build」オプションが追加されました。

## 4.0.0-Preview.12-WASM.9 [#400-preview12-wasm9]

**開発者の投稿**

**WASM** では、修正した `WasmBinder` でリンク用コードを再生成し、モジュールのバージョンも更新しました。

## 4.0.0-Preview.12-WASM.10 [#400-preview12-wasm10]

ブランチ NAK（一時運用）、ビルド ID **20249206**

**開発者の投稿**

`LocalPlayer.Get/SetVelocity` に加え、位置・回転・速度の取得と設定に使う `LocalPlayer.Get/Set` プロパティが追加されました。

シリアライザーのソースジェネレーターが修正され、名前空間に属する `WasmBehaviour` と、インスタンスの自動実装プロパティを正しく処理するようになりました。生成されたシャドークラスに「シリアライズできない型」が含まれるために AssetBundle のビルドが失敗する問題も修正されました。

**［背景］** WASM ブランチのビルド設定に不具合が生じたため、このビルドの配布には一時的に `NAK` ブランチが使われました。

## 4.0.0-Preview.12-WASM.12 [#400-preview12-wasm12]

11 の項目は省略しています。

**開発者の投稿**

`OnPortalCreated(Portal portal)` と `OnPortalDestroyed(Portal portal)` のイベントに加え、`CustomRenderTexture`、`Texture2DArray`、`Texture3D` のバインディングが追加されました。

WasmBehaviour の初期化、デシリアライズ、メソッド呼び出しの処理が見直され、モジュール側で**リフレクションが不要になりました**。必要な場合は、プロジェクトディスクリプターに追加された `Enable Reflection` で有効にできます。

## 4.0.0-Preview.12-WASM.13 [#400-preview12-wasm13]

ブランチ WASM、ビルド ID **20599241**

**開発者の投稿**

`List<Object>` と `List<WasmBehaviour>` を正しくシリアライズできるようになりました。

## 4.0.0-Preview.12-WASM.14 [#400-preview12-wasm14]

ブランチ WASM、ビルド ID **20599241**（前のビルドと同じ ID を再利用）

**開発者の投稿**

**権限の仕組みが導入されました。** これに伴い、プロップやアバターでの `Instantiate` など、一部の既存の動作は意図的に無効になりました。一方、従来どおりに動かなくなった箇所の大半は想定外で、当時の既定の権限がすべてのバインディングに適したものではなかったためです。

バインディングがスローした例外はゲストに転送され、ゲスト側で改めてスローされるため、VM は停止しなくなりました。また、実装から漏れていた構造体のシリアライズが追加され、`[SerializeField]` 属性が正しく機能しない問題も修正されました。

## 4.0.0-Preview.12-WASM.15 [#400-preview12-wasm15]

**開発者の投稿**

`sbyte` をシリアライズできない問題が修正されました。Unity エディター専用の属性（`ColorUsage`、`HideInInspector`、`Property`、`Space`、`Tooltip`、`Header`）は、プリプロセッサー定義 `UNITY_EDITOR_ATTRIBUTES` を明示した場合に限り、ビルド後の WASM モジュールに含まれます。

## 4.0.0-Preview.13-WASM.16 [#400-preview13-wasm16]

ブランチ WASM、ビルド ID **20913710**

**開発者の投稿**

`Instantiate`、`AddComponent`、`GetComponent` で `WasmBehaviour` を扱えるようになり、`GetComponent` の戻り値の実際の型が、取得したコンポーネントの型と一致しない問題も修正されました。

**`CVRInput` API** が追加され、WASM 専用の入力モジュールを通じて、ワールドスクリプトとローカルプレイヤー自身のアバタースクリプトで入力を設定できるようになりました。`FileStorage` が作業用ディレクトリを作成しない問題も修正されました。

## 4.0.0-Preview.13-WASM.17 [#400-preview13-wasm17]

ブランチ WASM、ビルド ID **20940079**

**開発者の投稿**

WASM の入力モジュールでは、VR の入力が反映されるようになりました。また、`FileStorage` が null ポインターを持つファイルを返す問題も修正されました。

## 4.0.0-Preview.13-WASM.18 [#400-preview13-wasm18]

ブランチ WASM、ビルド ID **21097861**

**開発者の投稿**

コンピュートシェーダーに必要な `GraphicsBuffer` のバインディングが修正され、`GeometryUtility` と `CVRCamera` のバインディングが追加されました。アバター、プロップ、ワールドの各コンテキスト向けに、プリプロセッサー定義 `CVR_SCRIPTING_CONTEXT_{AVATAR,PROP,WORLD}` も追加されました。

## 4.0.0-Preview.13-WASM.18.1 [#400-preview13-wasm181]

**開発者の投稿**

CCK 同梱の `Newtonsoft.Json` アセンブリと、ほかの `Newtonsoft.Json` アセンブリとの競合が解消されました。

## 4.0.0-Preview.16-WASM.18.1 [#400-preview16-wasm181]

**開発者の投稿**

Unity 2022 系で正常にアップロードできるようになりました。

## 4.0.0-Preview.16-WASM.19 [#400-preview16-wasm19]

**開発者の投稿**

WASM モジュールに `Unity.Mathematics` が組み込まれました。また、シリアライズ可能な型が複数の部分定義に分かれているとモジュールが動作しなくなる問題と、一部の実行経路でリフレクションを有効にする必要があった問題が修正されました。

## 4.0.0-Preview.16-WASM.20 [#400-preview16-wasm20]

**開発者の投稿**

`WasmBehaviour` を間接的に継承するビヘイビアーも動作するようになりました。リフレクションを使わずに動作させるための修正は、未対応だった `Object.Instantiate` にも適用されました。

## 4.0.0-Preview.16-WASM.20.1 [#400-preview16-wasm201]

**開発者の投稿**

ゲームイベントが機能するように修正されました。

## 4.0.0-Preview.16-WASM.20.2 [#400-preview16-wasm202]

**開発者の投稿**

`WasmBehaviour` のイベントがどれも動作しなかった問題が解消されました。

## 4.0.0-Preview.16-WASM.21 [#400-preview16-wasm21]

**開発者の投稿**

シリアライズ処理が見直され、変更によって既存の動作が損なわれた場合に検出できるよう、テストの仕組みも整備されました。`WasmBehaviour` の `UnityEvent` をシリアライズできるようになりましたが、使えるのは**作成したコード内に限られます**。WASM を書かないクリエイターでも、ドラッグ＆ドロップでイベントを接続できるプレハブを想定した機能です。リフレクションなしで動作させるための修正は、未対応だった `GetComponent` のメソッドにも適用されました。

## 4.0.0-Preview.22-WASM.22 [#400-preview22-wasm22]

ブランチ WASM、ビルド ID **22346714**

**開発者の投稿**

`ISerializableCallbackReceiver` に、OnBeforeSerialize と OnAfterDeserialize のイベントが追加されました。

**`WorldPermissions` API** で現在の権限を照会できるようになり、セッションにつき 1 回、変更をリクエストできます。WasmBehaviour には、権限の変更を通知するイベント `OnWorldPermissionsChanged` が追加されました。**`UserId` と `Username` の取得には User Identity 権限が必要になりました。** ファイルストレージの利用は File Storage、Read Raw Files、File Storage Limit の各権限で制御され、ワールドのファイルストレージの保存先は `AppData\Local\ChilloutVR\WorldData\[guid]\LocalStorage` に移りました。World Details メニューで Permissions を選ぶとワールドの権限を表示でき、ワールドは `WorldPermissions.RequestPermissions(...)` を使ってセッションにつき 1 回、権限の確認ダイアログを表示できます。

ネットワーク上のプレイヤーの識別には、プレイヤーの GUID のハッシュに代わって DarkRift のクライアント ID を使うようになりました。WASM のアクセスマネージャーではハンドル管理が再実装され、**VM の実行制限が Wasmtime の燃料方式からエポックによる割り込みに切り替わった**ことで、実行時のパフォーマンスが向上しました。シリアライズ処理の見直しでは、実装を簡素化し、マジックナンバーを取り除きました。

## 4.0.0-Preview.27-WASM.23 [#400-preview27-wasm23]

ブランチ `feature_wasm`、ビルド ID **22724834**

**開発者の投稿**

**Prop** に、ワールドから利用できる 3 つの API（`SetCollisionExcludeLayers(LayerMask mask)`、`GetCollisionExcludeLayers()`、`ResetCollisionExcludeLayers()`）が公開されました。アバター向けにも実装されましたが、この時点ではまだ正しくバインドされていませんでした。

## 4.0.0-Preview.27-WASM.24 [#400-preview27-wasm24]

ブランチ `feature_wasm`、ビルド ID **22727107**

**開発者の投稿**

**`WasmUtils` API** に次のメソッドが追加されました。

| シグネチャ |
| --- |
| `CVRScriptObjectContext GetObjectContext()` |
| `CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` |
| `CVRScriptOwnerContext GetOwnerContext()` |

バインディング内で例外が発生すると、Unity 側のログにどのバインディングクラスで発生したかが記録されるため、ゲスト側で呼び出しを一つずつ try/catch で囲む必要がなくなりました。

## 4.0.0-Preview.27-WASM.25 [#400-preview27-wasm25]

ブランチ `feature_wasm`、ビルド ID **22791065**

**開発者の投稿**

ワールド専用のメンバーとして、**LocalPlayer** に次の API が追加されました。

| メンバー | 補足 |
| --- | --- |
| `IgnoreCollision(Collider collider, bool ignore)` | プレイヤーの全コライダーに対して `Physics.IgnoreCollision` を呼び出します。 |
| `SetHeadHiddenCamera(Camera camera, bool hideHead)` | 渡したカメラの `OnPreCull` が発火すると、頭部の表示制御がローカルプレイヤーの頭を非表示にします。 |
| `Respawn()` | 補足なし |

新設されたワールド専用の **WorldSettings** API では、`SetPropVisibility(bool)` と `SetPlayerVisibility(bool)` を利用できます。それぞれ `CVRWorld.SetPlayerPropVisibility` と `SetPlayerRemotePlayerVisibility` と同じ動作です。また、`FileStorage` からは使われていなかったスタブ `CanUseFileStorage` と `RequestUseFileStorage` が削除されました。

**［確認済み］** 現行 CCK の `FileStorage` シムに `CanUseFileStorage` と `RequestUseFileStorage` は含まれていません。ファイルストレージの利用にあたっては、`WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, ... })` を呼び出し、`OnWorldPermissionsChanged` で `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` が有効かを確認します。

## 4.0.0-Preview.27-WASM.26 [#400-preview27-wasm26]

ブランチ `feature_wasm`、ビルド ID **22792582**

**開発者の投稿**

| API | メンバー | 補足 |
| --- | --- | --- |
| **LocalPlayer**（ワールド専用） | `SetPositionAndRotation(Vector3 position, Quaternion rotation, bool updateGround = false)` | `SetPosition` と `SetRotation` を続けて呼ぶより効率がよく、結果も予測しやすくなります。接地状態と足場への追従を再計算するには `updateGround = true` を指定してください。 |
| **LocalPlayer**（ワールド専用） | `SignalDiscontinuity()` | プレイヤーを移動させたあとに呼び出してください。アバターの揺れものとリモートプレイヤーの補間が途中の移動を飛ばすので、本人にもほかのプレイヤーにも移動先へ瞬時に切り替わって見えます。 |
| **Networking** | `long GetServerStartTime()` | サーバーが起動した時刻を Unix タイムスタンプ（ミリ秒）で返します。 |
| **Networking** | `long GetServerUptime()` | サーバーの稼働時間（ミリ秒）を返します。 |

## 4.0.0-Preview.27-WASM.27 [#400-preview27-wasm27]

ブランチ `feature_wasm`、ビルド ID **22810120**

> *「このビルドには、既存の API との互換性を損なう変更が複数含まれます。以前お伝えしたとおり、まだ設計と開発の初期段階にあるため、今後もこうした変更は頻繁に入ります。API が変わった際は、通常、コードの修正と再コンパイルが必要です。」*

**破壊的変更により、プロパティは `Get*()` メソッドに変わりました。** 開発チームによると、呼び出しにマーシャリングのコストがかかることを明確にするための変更です。この規約は CVR が提供する API に限られ、UnityEngine やライブラリの API は対象外です。また、`UnityEngine.Avatar` や `CVRAvatar` コンポーネントとの名前の衝突を避けるため、すべての CVR API の名前に接尾辞 `Api` を付ける案も検討されています（`PlayerApi`、`AvatarApi`、`PropApi`、`PortalApi`、`CloneApi` など）。

**Prop の API 変更**

| 変更前 | 変更後 |
| --- | --- |
| `Spawner` プロパティ | `GetSpawner()` |
| `RootObject` プロパティ | `GetRootObject()` |
| `RootTransform` プロパティ | `GetRootTransform()` |
| `Name` プロパティ | `GetName()` |
| `ContentId` プロパティ | `GetContentId()` |

**Player の API 変更**

| 変更前 | 変更後 |
| --- | --- |
| `UserId` | `GetUserId()` |
| `Username` | `GetUsername()` |
| `NetworkId` | `GetNetworkId()` |
| `GameObject` | `GetGameObject()` |
| `VoicePoint` | `GetVoicePoint()` |
| `ViewPoint` | `GetViewPoint()` |

**Avatar の API 変更**

| 変更前 | 変更後 |
| --- | --- |
| `Wearer` | `GetWearer()` |
| `RootObject` | `GetRootObject()` |
| `RootTransform` | `GetRootTransform()` |
| `Name` | `GetName()` |
| `ContentId` | `GetContentId()` |

**Avatar** でも `SetCollisionExcludeLayers(LayerMask)`、`GetCollisionExcludeLayers()`、`ResetCollisionExcludeLayers()` を利用できるようになりました。

また、`CVR.Avatar` API とそのバインディングが接続され、たとえば `Avatar localAvatar = LocalPlayer.PlayerObject.GetWornAvatar();` のように呼び出せます。アクセスマネージャーのハンドル管理を見直してから、有効期間のチェックが正しく機能しなくなっていた問題も修正されました。**`Username` はワールド権限 User Identity の対象外になり**、`GetUsername()` には `AccessUserIdentity` が不要になりました。`GetUserId()` には引き続き必要です。Avatar、Prop、Player のバインディングにもホストとゲストの間で例外を受け渡す処理が適用され、バインディング内で例外が発生すると、該当するクラスがエラーログに記録されるようになりました。
