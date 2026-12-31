---
title: 制限
description: "WASM の計算時間、メモリ、ストレージ、帯域幅の上限と超過時の動作、値が制限される Unity 呼び出しや拒否される呼び出しを解説します。"
tags: [wasm, limits]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "10ec856e43ee"
---

すべてのスクリプトには、呼び出しごとの計算時間の割り当て、影響の大きい Unity API に対するガード、ワールドごとのストレージ容量上限、コンテンツごとの通信上限があります。ここでは、それぞれの制限値と、上限を超えた場合の動作、制限内に収める方法を説明します。

## 計算時間の上限 [#compute-budget]

読み込まれたコンテンツのコピー（ワールド、スポーンされた各プロップ、各アバター）ごとに、すべてのビヘイビアーが計算時間の割り当てを共有します。`Update`、物理演算のコールバック、プレイヤーのイベント、メッセージの受信など、スクリプトの呼び出しはすべてこの割り当てを消費します。計測するのは、スクリプトのコードに入ってから戻るまでの実経過時間で、スクリプトから呼び出した Unity や CVR の処理にかかる時間も含まれます。

| 設定 | ワールド | プロップまたはアバター |
| --- | --- | --- |
| 計算時間の最大残量 | 10000 ms | 500 ms |
| 補充速度 | 毎秒 200 ms | 毎秒 50 ms |
| 1 回の呼び出しに割り当てる時間の下限 | 10 ms | 2 ms |
| 1 回の呼び出しに割り当てる時間の上限 | 200 ms | 50 ms |

呼び出しの直前に、前回の呼び出しからの経過時間に応じて、上限まで計算時間の残量を補充します。呼び出しには残量に応じた時間が割り当てられますが、表に示す 1 回あたりの下限と上限の範囲に収まります。処理が終わると、使った時間が残量から差し引かれます。継続して使える計算時間は、実経過時間 1 秒あたりワールドで約 200 ms（20％）、プロップやアバターで約 50 ms（5％）です。それ以上のペースで時間を使うと残量がなくなり、以降の呼び出しには下限の時間しか割り当てられません。

最初のフレームは例外です。コンテンツの最初の物理演算フレームが実行されるまでは、1 回あたりの上限なしに残量をすべて使えます。そのため、ビヘイビアーの作成、フィールド値の復元、最初の一連のイベントには、ワールドで最大 10 秒、プロップやアバターで最大 0.5 秒を使えます。

### 割り当て時間を超えた場合の動作 [#what-a-call-that-runs-over-does]

ゲームは呼び出しを途中で停止し、ログに `TrapException` が出ます。その後の動作は、どの段階で時間を超えたかによって異なります。

| 発生時期 | 動作 |
| --- | --- |
| ビヘイビアーの作成中、または保存されていたフィールド値の復元中 | ログに `WasmVM threw a trap exception:` と原因が表示されます。コンテンツのスクリプトはクラッシュした状態になり、そのコンテンツのすべてのビヘイビアーにイベントが届かなくなります。 |
| それ以降のイベント中 | ログに `TrapException` が出ます。ゲームは引き続きコンテンツを呼び出しますが、コードの途中で停止したモジュールは復旧しません。そのコンテンツへの以降の呼び出しはすべて即座に別の `TrapException` で失敗し、コンテンツを読み込み直すまでスクリプトは動作しません。中断された呼び出しが更新していたものは処理途中の状態で残ります。 |

スクリプト内で捕捉されなかった例外の場合は、ゲームがイベントの終了時に捕捉してログに記録し、処理を続けます（[コンパイルエラーとデバッグ](errors-and-debugging.md#exceptions-in-your-script)を参照）。コンテンツのスクリプトを意図的に停止する場合は、`CVRUtils.CrashVM()` を呼び出します。このメソッドは `CVR` 名前空間にあります。ログに `Purposely crashing the WasmVM.` と表示され、そのコンテンツのどのビヘイビアーにもイベントが届かなくなります。`CVRUtils` は WASM ビルドにのみ存在し、Unity がスクリプトのコンパイルに使う CCK 版の API には含まれません。呼び出しは `#if CVR_SCRIPTING_ENVIRONMENT` で囲みます。

```csharp
using CVR;
using WasmScripting;

public partial class CrashOnPurpose : WasmBehaviour
{
    [ExternallyVisible]
    public void StopScripts()
    {
#if CVR_SCRIPTING_ENVIRONMENT
        CVRUtils.CrashVM(); // exists only in the WASM build, not in the CCK copy Unity compiles
#endif
    }
}
```

### 物理演算の実行頻度 [#physics-rate]

`FixedUpdate` は Unity の通常の頻度である毎秒 50 回では動作しません。ゲームは VR ではヘッドセットのリフレッシュレート、デスクトップではフレームレートの上限（上限がない場合は 144）に応じて、毎秒 30～144 回の範囲で `Time.fixedDeltaTime` を設定し、フレームの処理に時間がかかると段階的に頻度を下げます。頻度はプレイヤーごとに異なり、ゲームの実行中にも変わるので、固定値を前提にせず `Time.fixedDeltaTime` から読み取ります。

## スレッドとメモリ [#threads-and-memory]

スクリプトはシングルスレッドで動作します。ワーカースレッドはなく、`async` のコードも同じスレッドで処理を続けるため、`await` を使っても並列に処理できません。

ゲーム独自のスクリプト用メモリ上限はありません。スクリプトが確保したメモリは、ガベージコレクターがスクリプト内で解放したあとも、コンテンツが読み込まれている間はゲームに返されません。一度大きな配列を確保すると、その分のメモリをセッション中使い続けます。

## ガード [#guards]

ゲームやほかのコンテンツに悪影響を与えかねない一部の Unity API では、ゲームが引数を検査します。呼び出しが拒否された場合は、表のメッセージを伴う例外がスクリプト内で発生します（ログ上の例外名は `InvalidOperationException` です。捕捉方法は[スクリプト内の例外](errors-and-debugging.md#exceptions-in-your-script)を参照）。値が範囲内に収められる場合は、エラーが出ずに値が変更されます。これらの呼び出しの大半はワールド専用です。

| 呼び出し | 制限 | 拒否された場合のメッセージ |
| --- | --- | --- |
| テクスチャとレンダーテクスチャの作成 | 1 辺あたり最大 16384 ピクセル、1 枚あたり最大 1 GiB | `Texture dimensions are out of range: ...`、`Texture size is too large to be constructed at runtime: ...` または `RenderTexture size is too large: ...` |
| `createUninitialized: true` を指定したテクスチャの作成 | 拒否 | `Uninitialized texture creation is not allowed (uninitialized GPU memory may hold stale data).` |
| `Shader.SetGlobal*` | `Shader.PropertyToID` が `_CCK`、`_AudioTexture`、`_Udon` のいずれかで始まる名前に対して返した ID のみ | `Global shader properties must use an id returned by Shader.PropertyToID for a name starting with _CCK/_AudioTexture/_Udon.` |
| `Physics.gravity` または `Physics2D.gravity` の設定 | 大きさは最大 1000 で、有限であること | `Physics.gravity magnitude is capped at 1000.`（または `Physics2D`） |
| `QualitySettings.shadowDistance`、`shadowCascade2Split`、`shadowCascade4Split`、NavMesh のエリアコスト、`NavMesh.avoidancePredictionTime` | 有限の値であること。影の距離は 0～10000、分割位置は 0～1、予測時間は 0～60 の範囲に収められます。 | `<setting> must be a finite number.` |
| `Physics2D.SetLayerCollisionMask`、`NavMesh.SetAreaCost` | レイヤーまたはエリアのインデックスは 0～31 | `Layer index must be 0..31.` または `Area index must be 0..31.` |
| `NavMesh.RemoveSettings` | そのワールドのスクリプトが作成したエージェント設定のみ | `Only agent settings created by this world's scripts can be removed.` |
| `Light.cullingMask` | レイヤー 13～15 は常にマスクから除外されます。 | なし（値が変更されます） |
| `AudioClip.Create` | 1～8 チャンネル、1000～192000 Hz、1 サンプル以上、サンプル数とチャンネル数の積は最大 48,000,000 | `AudioClip.Create: invalid length/channels/frequency.` または `AudioClip.Create: clip is too large to be created at runtime.` |

スクリプトが `AddComponent` で追加した Audio Source の音声はゲームのワールド効果音用ミキサーに送られます。`AudioSource.PlayClipAtPoint` の音声は、ワールドスクリプトから呼び出した場合はワールドの音声、それ以外の場合はプロップの音声として扱われます。

ワールドのアンロード時に、ゲームはワールドスクリプトがグローバルに変更した設定を元に戻します。`Time.timeScale` は 1、重力は `(0, -9.81, 0)`、2D のレイヤー衝突マスクと影の設定は既定値に戻ります。スクリプトが設定したグローバルシェーダープロパティはリセットされ、保持していた一時レンダーテクスチャは解放され、作成した NavMesh のデータ、リンク、エージェント設定は削除されます。

## ファイルストレージ [#file-storage]

API 全体は[ファイルストレージ](file-storage.md)で説明しています。

| 制限 | 値 |
| --- | --- |
| 容量上限 | プレイヤーが権限のページで選んだ容量です。要求時の既定値を承認した場合は 4 MB、まだ回答していない場合は 0 です。保存するファイルごとに、データのサイズに 129 バイトとファイル名の分を加えて計上します。上限を超える書き込みは例外が発生し、何も書き込まれません。 |
| ファイル数 | ワールドごとに 1000 ファイル。ゲーム自体のインデックスファイルも含みます。 |
| ファイル名 | 最大 100 文字。ASCII 文字のみで、Windows がファイル名に許可しない文字は使えません。 |
| 利用できる場所 | プレイヤーが File Storage を許可した場合のワールドスクリプトのみ。現在のゲームビルドでファイルを新規作成するには Read User Files も必要です。 |

## ネットワーク通信 [#networking]

キューやバッチ処理でこれらの制限値がどのように使われるかは、[ネットワーク通信](networking.md)で説明しています。読み込まれたコンテンツのコピーごとに通信上限が適用されます。

| 制限 | 値 | 上限を超えた場合 |
| --- | --- | --- |
| メッセージのサイズ | ペイロード 8113 バイト | `SendMessage` の呼び出し時にエラーなしで破棄されます。 |
| 継続送信速度 | 毎秒 8 KB | メッセージはキューで待機します。 |
| バースト上限 | 32 KB | 送信可能な容量が回復するまでメッセージは待機します。 |
| キュー | 256 KB | 新しいメッセージはエラーなしで破棄されます。 |

## 初回ビルドと初回読み込みのコスト [#startup-cost]

そのマシンで初めて CCK のビルドを実行すると、.NET SDK、WASI SDK、CCK の WASM モジュールが CVR のビルドツール用フォルダーにダウンロードされ、以降のビルドで再利用されます。ゲームでも同様に、コンテンツの初回読み込み時にモジュールをコンパイルして結果をキャッシュし、次回からはキャッシュを使うため大幅に速くなります。

## 制限内に収める方法 [#staying-inside-the-limits]

| 避ける処理 | 理由と対処法 |
| --- | --- |
| 1 回のイベント内で長いループを実行する | プロップやアバターでは 1 回の呼び出しは最大 50 ms で、残量がなくなると 2 ms しか割り当てられません。処理を複数のフレームに分けます。 |
| 毎フレーム大きな配列を確保する | メモリ使用量が増え、ゲームに返されません。一度確保した配列を再利用します。 |
| ビヘイビアーごとに毎フレーム多数の Unity API や CVR API を呼び出す | 呼び出しのたびにゲーム側へ処理が移ります。値をキャッシュし、処理をまとめます（[パフォーマンス](performance.md)を参照）。 |
| 毎フレームすべてのプレイヤーをポーリングする | `OnPlayerJoined` と `OnPlayerLeft` を使ってプレイヤーの一覧を管理します。 |
| 毎フレーム状態を送信する | 状態が変化したときに送信し、頻繁に送るメッセージは小さくします。 |

## 関連ページ [#related]

[パフォーマンス](performance.md)では計算時間の上限内に処理を収める方法、[ランタイムのライフサイクル](runtime-lifecycle.md)では計算時間を消費する呼び出しの一覧、[コンパイルエラーとデバッグ](errors-and-debugging.md)では制限に達した際に出るログを確認できます。
