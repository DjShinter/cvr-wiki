---
title: 制限
description: CVR の WASM スクリプトに割り当てられる計算時間、メモリ、ストレージ、帯域幅と、値の範囲が制限される Unity の呼び出し、無効な WASM 機能を説明します。
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

スクリプトを呼び出すたびに、VM ごとの計算時間バケットからミリ秒単位で実行時間が割り当てられます。ワールドでは容量 10 秒のバケットから 1 回につき 10～200 ms、プロップとアバターでは容量 0.5 秒のバケットから 2～50 ms が割り当てられます。割り当てを超えた呼び出しではトラップが発生します。さらに、ガードクラスが一部の Unity の呼び出しを制限します。ファイルストレージの既定の容量上限はワールドごとに 4 MB、ネットワーク通信の上限は VM ごとに 8 KB/s です。

## 計算時間の上限

実装は `WasmScripting.WasmVM`（`StartEpochTimer`、`StopEpochTimer`）にあります。CCK 側のクラスでは、以下の名前のローカル変数を使っています。

各 `WasmVM` は、ミリ秒単位の計算時間バケットを持ちます。呼び出し前に、前回の呼び出しからの実経過時間に応じて、容量いっぱいまで計算時間が補充されます。その時点の残量を下限と上限の範囲に収めた値が、その呼び出しに割り当てられます。呼び出しから戻ると、実際にかかった時間がバケットから差し引かれます。

| 設定 | ワールドの VM | プロップまたはアバターの VM |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 毎秒 200 ms | 毎秒 50 ms |
| `minEpochTime`（1 回あたりの下限） | 10 ms | 2 ms |
| `maxEpochTime`（1 回あたりの上限） | 200 ms | 50 ms |

実時間 1 秒あたりに使える計算時間は、平均でワールドスクリプトが 200 ms（20％）、プロップやアバターのスクリプトが 50 ms（5％）です。このペースを超えて時間を使うと、バケットが空になり、以降の呼び出しには下限の時間しか割り当てられません。最初のフレームが終われば、1 回の割り当てが上限を超えることはなく、バケットが空でも下限を下回りません。

最初のフレームだけは例外です。最初の `PostFixedUpdate` の配信が完了するまでは、バケットの残量すべてが割り当てられ、呼び出しごとの上下限は適用されません。新しい VM はバケットが満杯の状態で始まるため、初期化（`scripting_initialize`、`scripting_create_instance`、`scripting_deserialize_instance`）と最初のフレームのイベントには、ワールドで最大 10 秒、プロップやアバターで最大 0.5 秒を使えます。計測するのはゲストに入ってから戻るまでの実経過時間なので、ホストバインディング内で費やした時間も割り当てから消費されます。

時間制限を適用するのは、`WasmEpochTimer` スレッドです。`WasmManager` 内のこのスレッドは、割り当て時間が経過すると `Engine.IncrementEpoch()` を呼び出します。ストアの期限は 1 エポックなので、ゲストは次のエポックチェックでトラップを起こします。

### トラップが起きたときの動作

動作はトラップが起きたタイミングによって変わります。初期化中（`CreateInstance` または `DeserializeInstance`）に発生した場合、VM は `TrapException` を捕捉し、ログに記録して `IsCrashed = true` に設定します。クラッシュ状態になった VM には、それ以降イベントが届きません。

イベント配信中（`Update`、物理イベント、ゲームイベント、スクリプトイベント）に発生したトラップは、現行のゲームビルドの `WasmVM` では捕捉されません。例外は Unity のログに記録され、VM はその後もイベントを受け取ります。毎フレーム時間を超過するスクリプトでは、毎フレームトラップが発生します。

VM を意図的に停止するには、`WasmUtils.CrashVM()`（`WasmUtils_fn_CrashVM_1`）でクラッシュ状態にします。

### FixedUpdate の頻度はクライアントごとに異なる

CVR の `Time.fixedDeltaTime` はユーザーのディスプレイのリフレッシュレートに従うため、クライアントによって異なります。Unity の既定値の `0.02` を前提にせず、`Time.fixedDeltaTime` を読み取ってください。

## WASM の機能フラグ

以下は `WasmManager.Awake()` で設定されます。

| 機能 | 設定 |
| --- | --- |
| エポックによる中断 | 有効 |
| 参照型 | 有効 |
| 複数戻り値 | 有効 |
| バルクメモリ | 有効 |
| デバッグ情報 | 有効 |
| SIMD | 有効 |
| WASM の例外 | 有効（`WithWasmExceptions(true)` を `CVR.Wasmtime` の構成で指定） |
| スレッド | 無効 |

## メモリ

メモリ上限やストアのリミッターは設定されていないため、Wasmtime の既定値が適用されます。`memory.grow` でメモリを増やし続けた場合、上限は Wasmtime 自体とホストプロセスの制約で決まります。

## ガード

生成されたバインディングを通じて呼び出される Unity メンバーの一部は、`WasmScripting` 名前空間にあるガードクラスを経由します（CCK にも同じクラスが含まれます）。制限に違反すると `InvalidOperationException` がスローされ、スクリプトには通常の例外として届きます。

| ガード | 適用する制限 |
| --- | --- |
| `WasmTextureGuards` | テクスチャの各軸は最大 16384 で、テクスチャまたはレンダーテクスチャ 1 枚あたり最大 1 GiB です。未初期化のテクスチャの作成（`createUninitialized: true`）は拒否されます。`RenderTexture.GetTemporary` の戻り値は追跡され、ワールドのアンロード時に解放されます。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` が受け付けるのは、`Shader.PropertyToID` で取得した、名前が `_CCK`、`_AudioTexture`、`_Udon` のいずれかで始まるプロパティの ID だけです。書き込んだグローバル値はワールドのアンロード時にリセットされます。 |
| `WasmGlobalStateGuards` | `Physics.gravity` と `Physics2D.gravity` の大きさは最大 1000 です。影の距離は 0～10000、カスケードの分割位置は 0～1 に収められます。値は有限である必要があります。スクリプトが作成した NavMesh のデータ、リンク、エージェント設定は追跡されます。 |
| `WasmEngineGuards` | `Light.cullingMask` では、レイヤー 13～15（マスク `57344`）が常にクリアされます。`AudioClip.Create` ではチャンネル数は 1～8、サンプルレートは 1000～192000 Hz で、サンプル数とチャンネル数の積は最大 48,000,000 です。`AddComponent<AudioSource>` は出力をワールドの SFX ミキサーグループに送ります。`Destroy` はコンテンツの後片付け用リストからオブジェクトを外します。 |
| `WasmInputGate` | `Input.GetKey`、`GetAxis`、`GetMouseButton` などは、`WasmInputGate.BlockInput` が設定されている間、既定値を返します。 |

ワールドをアンロードすると、`WorldManager` が `WasmGlobalStateGuards.RestoreAll()` を呼び出します。`Time.timeScale` は 1、重力は `(0, -9.81, 0)` にリセットされ、2D のレイヤー衝突マスクと影の設定が復元されます。スクリプトが作成した NavMesh のデータ、リンク、エージェント設定も削除されます。

ガードを経由するメンバーの大半はワールド専用です。対象は[アーキテクチャ](architecture.md#what-only-the-world-linker-has)を参照してください。

## ファイルストレージ

API 全体は[ファイルストレージ](file-storage.md)を参照してください。制限は次のとおりです。

| 制限 | 値 |
| --- | --- |
| 既定の容量上限 | ワールドごとに `4194304` バイト（4 MB、`WorldPermissions.FileStorageStorageLimit`）です。ユーザーはワールド権限のページで容量上限を変更できます。 |
| 権限 | ワールド権限 `FileStorageApiAllowed` が必要です。API はワールド用リンカーにだけ存在します。現行のゲームビルドで新規作成するには `FileStorageReadRawFiles` も必要です。 |
| ファイル名とファイル数 | `MaxFileNameCharacterLimit` は 100 文字、`MaxFileLimit` は 1000 ファイルです（`FileStorageManager`）。長さを確認する前に、`Path.GetInvalidFileNameChars()` が返す文字が除かれます。 |

## ネットワーク通信

以下は `WasmNetworkManager` の定数です。キューやバッチ処理での使われ方は、[ネットワーク通信](networking.md)を参照してください。

| 定数 | 値 | 意味 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM ごとに持続できる送信速度です。送信済みバイト数のカウンターは毎秒この値だけ減ります。 |
| `MaxBytesSendSpike` | 32768 | バッチを送るとカウンターがこの値を超える間は、送信が保留されます。 |
| `MaxBytesQueued` | 262144 | VM ごとのキューがこの値を超える場合、追加しようとしたメッセージは破棄されます。 |
| `MaxBatchBytes` | 8128 | バッチの最大サイズです。メッセージ 1 件が 15 バイトのヘッダー込みで収まる必要があるため、ペイロードが 8113 バイトを超えると破棄されます。 |

## 起動時のコスト

そのマシンで CCK が初めてビルドするときは、.NET SDK、WASI SDK、CCK の WASM モジュールを CVR のビルドツール用フォルダーにダウンロードします。次回以降のビルドではそれらを再利用します。クライアント側も同様で、初回の読み込み時にモジュールをコンパイルし、シリアライズしたコピーをキャッシュに書き込みます。次回以降はそのコピーをデシリアライズするため、読み込みが大幅に速くなります。

## 避けるべき処理

| 避ける処理 | 理由と対処法 |
| --- | --- |
| 1 回のイベント内で長いループを実行する | プロップとアバターでは 1 回の呼び出しが最大 50 ms に制限され、バケットが空だと 2 ms しか割り当てられません。 |
| 毎フレーム大きな配列を確保する | ゲストメモリは拡張されると縮みません。 |
| ビヘイビアーごとに毎フレーム多数のホスト呼び出しを行う | 呼び出しのたびにホストに処理が移ります。値をキャッシュし、処理をまとめてください。 |
| 毎フレームすべてのプレイヤーをポーリングする | `OnPlayerJoined` と `OnPlayerLeft` から自分でプレイヤー一覧を管理してください。 |

## 実装の参照先

| 型 | 内容 |
| --- | --- |
| `WasmVM` | 計算時間バケットとトラップの処理。 |
| `WasmManager` | 機能フラグとエポックタイマースレッド。 |
| `WasmTextureGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmEngineGuards`、`WasmScripting.WasmInputGate` | ガード。 |
| `WasmNetworkManager` | ネットワーク通信の定数。 |
| `FileStorageManager` | ファイル数とファイル名の制限。 |

## 関連ページ

[アーキテクチャ](architecture.md)ではタイマーとリンカーの構成を、[ランタイムのライフサイクル](runtime-lifecycle.md)ではバケットの計算時間を使う呼び出しを説明しています。割り当て時間に処理を収める方法は、[パフォーマンス](performance.md)を参照してください。
