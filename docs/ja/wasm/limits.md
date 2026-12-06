---
title: 制限
description: CVR の WASM スクリプトが使える計算時間、メモリ、ストレージ、帯域幅と、ガードで制限される Unity API の呼び出し、無効になっている WASM 機能を説明します。
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "f2b068243c8b"
---

スクリプトを呼び出すと、VM ごとの計算時間バケットからミリ秒単位で実行時間が割り当てられ、その時間を超えるとトラップが発生します。1 回あたりの割り当ては、容量 10 秒のバケットを使うワールドでは 10～200 ms、容量 0.5 秒のバケットを使うプロップとアバターでは 2～50 ms です。影響の大きい一部の Unity API の呼び出しにはガードクラスによる制限もあり、ファイルストレージの既定の容量上限はワールドあたり 4 MB、ネットワーク通信の上限は VM あたり 8 KB/s です。

## 計算時間の上限 [#compute-budget]

計算時間の割り当ては `WasmScripting.WasmVM`（`StartEpochTimer`、`StopEpochTimer`）に実装されており、CCK 側の同クラスでは下の表に示す名前のローカル変数を使います。

各 `WasmVM` は計算時間バケットの残量をミリ秒単位で管理します。呼び出しの直前に、前回の呼び出しからの実経過時間に応じて、バケットの容量を上限に残量を補充します。呼び出しに割り当てる時間は補充後の残量が基準で、残量が下限より少なければ下限の時間を、上限より多ければ上限の時間を割り当てます。呼び出しから戻ると、実行にかかった時間をバケットの残量から差し引きます。

| 設定 | ワールドの VM | プロップまたはアバターの VM |
| --- | --- | --- |
| `maxBucketCapacity` | 10000 ms | 500 ms |
| `bucketFillRate` | 毎秒 200 ms | 毎秒 50 ms |
| `minEpochTime`（1 回あたりの下限） | 10 ms | 2 ms |
| `maxEpochTime`（1 回あたりの上限） | 200 ms | 50 ms |

この補充速度で継続して使える計算時間は、実経過時間 1 秒あたり、ワールドスクリプトで平均 200 ms（20％）、プロップやアバターのスクリプトで平均 50 ms（5％）です。補充より速いペースで計算時間を使うと、やがてバケットが空になり、以降の呼び出しには下限の時間しか割り当てられません。最初のフレームが終わると、1 回の呼び出しに割り当てられる時間は常に上限以下で、バケットが空のときも下限は確保されます。

最初のフレームは例外で、初回の `PostFixedUpdate` の配信が完了するまでは、呼び出しごとの上下限を適用せず、バケットの残量をすべて割り当てます。新しい VM はバケットが満杯の状態から始まるため、セットアップ（`scripting_initialize`、`scripting_create_instance`、`scripting_deserialize_instance`）と最初のフレームのイベントには、ワールドで最大 10 秒、プロップやアバターで最大 0.5 秒を使えます。ゲストの処理に入ってから戻るまでの実経過時間を測るため、ホストバインディング内の処理時間も、消費した計算時間に含まれます。

時間制限は `WasmEpochTimer` スレッドが適用します。`WasmManager` 内で動くこのスレッドが、割り当て時間の経過を待って `Engine.IncrementEpoch()` を呼び出します。ストアの期限は 1 エポックなので、次にゲストがエポックを確認した時点でトラップが発生します。

### トラップ発生時の動作 [#what-a-trap-does]

トラップの扱いは、処理のどの段階で発生したかによって異なります。セットアップ中（`CreateInstance` または `DeserializeInstance`）であれば、VM は `TrapException` を捕捉してログに記録し、`IsCrashed = true` に設定します。クラッシュ状態になった VM には、以降のイベントが配信されません。

現行のゲームビルドでは、イベント配信中（`Update`、物理イベント、ゲームイベント、スクリプトイベント）にトラップが発生しても、`WasmVM` は捕捉しません。例外は Unity のログに記録されますが、VM には引き続きイベントが配信されるため、毎フレーム割り当て時間を超えるスクリプトでは、トラップも毎フレーム発生します。

VM を意図的に停止する場合は、`WasmUtils.CrashVM()`（`WasmUtils_fn_CrashVM_1`）を呼び出して、VM をクラッシュ状態にします。

### クライアントごとの FixedUpdate の頻度 [#variable-fixedupdate-rate]

CVR では、`Time.fixedDeltaTime` がユーザーのディスプレイのリフレッシュレートに応じて決まるため、値はクライアントごとに異なります。処理間隔が必要な場合は、Unity の既定値である `0.02` を前提にせず、`Time.fixedDeltaTime` から実際の値を読み取ります。

## WASM の機能フラグ [#wasm-feature-flags]

`WasmManager.Awake()` では、各 WASM 機能の有効・無効を次のように設定します。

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

## メモリ [#memory]

メモリ上限もストアのリミッターも設定していないため、Wasmtime の既定値が適用されます。`memory.grow` が繰り返されてメモリ使用量が増え続けるとき、その拡張を制限するのは Wasmtime 自体の上限とホストプロセスの制約だけです。

## ガード [#guards]

生成されたバインディングでは、一部の Unity メンバーの呼び出しが `WasmScripting` 名前空間のガードクラスを経由します（CCK にも同じクラスが含まれます）。ガードの制限に違反すると、スクリプトは `InvalidOperationException` を通常の例外として受け取ります。

| ガード | 適用する制限 |
| --- | --- |
| `WasmTextureGuards` | テクスチャの各軸は最大 16384 で、テクスチャまたはレンダーテクスチャ 1 枚あたり最大 1 GiB です。未初期化のテクスチャの作成（`createUninitialized: true`）は拒否されます。`RenderTexture.GetTemporary` の戻り値は追跡され、ワールドのアンロード時に解放されます。 |
| `WasmShaderGuards` | `Shader.SetGlobal*` が受け付けるのは、`Shader.PropertyToID` で取得した、名前が `_CCK`、`_AudioTexture`、`_Udon` のいずれかで始まるプロパティの ID だけです。書き込んだグローバル値はワールドのアンロード時にリセットされます。 |
| `WasmGlobalStateGuards` | `Physics.gravity` と `Physics2D.gravity` の大きさは最大 1000 です。影の距離は 0～10000、カスケードの分割位置は 0～1 に収められます。値は有限である必要があります。スクリプトが作成した NavMesh のデータ、リンク、エージェント設定は追跡されます。 |
| `WasmEngineGuards` | `Light.cullingMask` では、レイヤー 13～15（マスク `57344`）が常にクリアされます。`AudioClip.Create` ではチャンネル数は 1～8、サンプルレートは 1000～192000 Hz で、サンプル数とチャンネル数の積は最大 48,000,000 です。`AddComponent<AudioSource>` は出力をワールドの SFX ミキサーグループに送ります。`Destroy` はコンテンツの後片付け用リストからオブジェクトを外します。 |
| `WasmInputGate` | `Input.GetKey`、`GetAxis`、`GetMouseButton` などは、`WasmInputGate.BlockInput` が設定されている間、既定値を返します。 |

ワールドのアンロード時に `WorldManager` が `WasmGlobalStateGuards.RestoreAll()` を呼び出し、`Time.timeScale` を 1、重力を `(0, -9.81, 0)` に戻すとともに、2D のレイヤー衝突マスクと影の設定を復元します。スクリプトが作成した NavMesh のデータ、リンク、エージェント設定も、このときに削除されます。

ガードを経由するメンバーの大半はワールド専用で、対象のメンバーは[アーキテクチャ](architecture.md#what-only-the-world-linker-has)の一覧で確認できます。

## ファイルストレージ [#file-storage]

API 全体は[ファイルストレージ](file-storage.md)で説明しています。ここでは、適用される制限を示します。

| 制限 | 値 |
| --- | --- |
| 既定の容量上限 | ワールドごとに `4194304` バイト（4 MB、`WorldPermissions.FileStorageStorageLimit`）です。ユーザーはワールド権限のページで容量上限を変更できます。 |
| 権限 | ワールド権限 `FileStorageApiAllowed` が必要です。API はワールド用リンカーにだけ存在します。現行のゲームビルドで新規作成するには `FileStorageReadRawFiles` も必要です。 |
| ファイル名とファイル数 | `MaxFileNameCharacterLimit` は 100 文字、`MaxFileLimit` は 1000 ファイルです（`FileStorageManager`）。長さを確認する前に、`Path.GetInvalidFileNameChars()` が返す文字が除かれます。 |

## ネットワーク通信 [#networking]

次の表は `WasmNetworkManager` が定義する定数です。キューやバッチ処理でこれらの定数をどう使うかは、[ネットワーク通信](networking.md)で説明しています。

| 定数 | 値 | 意味 |
| --- | --- | --- |
| `MaxBytesPerSecond` | 8192 | VM ごとに持続できる送信速度です。送信済みバイト数のカウンターは毎秒この値だけ減ります。 |
| `MaxBytesSendSpike` | 32768 | バッチを送るとカウンターがこの値を超える間は、送信が保留されます。 |
| `MaxBytesQueued` | 262144 | VM ごとのキューがこの値を超える場合、追加しようとしたメッセージは破棄されます。 |
| `MaxBatchBytes` | 8128 | バッチの最大サイズです。メッセージ 1 件が 15 バイトのヘッダー込みで収まる必要があるため、ペイロードが 8113 バイトを超えると破棄されます。 |

## 初回ビルドと初回読み込みのコスト [#startup-cost]

そのマシンで初めて CCK のビルドを実行すると、CCK は .NET SDK、WASI SDK、CCK の WASM モジュールを CVR のビルドツール用フォルダーにダウンロードし、以降のビルドで再利用します。クライアントも初回の読み込み時にモジュールをコンパイルし、シリアライズしたコピーをキャッシュに保存します。次回以降はキャッシュのコピーをデシリアライズするだけで済むため、読み込みが大幅に速くなります。

## 避けるべき処理 [#things-to-avoid]

| 避ける処理 | 理由と対処法 |
| --- | --- |
| 1 回のイベント内で長いループを実行する | プロップとアバターでは 1 回の呼び出しが最大 50 ms に制限され、バケットが空だと 2 ms しか割り当てられません。 |
| 毎フレーム大きな配列を確保する | ゲストメモリは拡張されると縮みません。 |
| ビヘイビアーごとに毎フレーム多数のホスト呼び出しを行う | 呼び出しのたびにホストに処理が移ります。値をキャッシュし、処理をまとめてください。 |
| 毎フレームすべてのプレイヤーをポーリングする | `OnPlayerJoined` と `OnPlayerLeft` から自分でプレイヤー一覧を管理してください。 |

## 実装の参照先 [#source]

| 型 | 内容 |
| --- | --- |
| `WasmVM` | 計算時間バケットとトラップの処理。 |
| `WasmManager` | 機能フラグとエポックタイマースレッド。 |
| `WasmTextureGuards`、`WasmScripting.WasmShaderGuards`、`WasmScripting.WasmGlobalStateGuards`、`WasmScripting.WasmEngineGuards`、`WasmScripting.WasmInputGate` | ガード。 |
| `WasmNetworkManager` | ネットワーク通信の定数。 |
| `FileStorageManager` | ファイル数とファイル名の制限。 |

## 関連ページ [#related]

[アーキテクチャ](architecture.md)ではタイマーとリンカーがどこにあるかを、[ランタイムのライフサイクル](runtime-lifecycle.md)ではどの呼び出しがバケットの計算時間を使うかを確認できます。割り当て時間内に処理を収める方法は、[パフォーマンス](performance.md)で説明しています。
