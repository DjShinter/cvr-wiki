---
title: パフォーマンス
description: "ゲストとホストの間の呼び出しを減らし、取得した値をキャッシュして毎フレームのメモリ割り当てを避けることで、CVR の WASM スクリプトの負荷を抑えます。"
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

CVR の WASM スクリプトでは、Unity や CVR の API を呼び出すたびに、バインディング層で引数や戻り値をマーシャリングします。このため、ゲストとホストの間の往復が処理時間を押し上げる主な要因になります。それに比べると、`Mathf` や `Vector3` を使った計算や、ゲスト内のコレクションに対する LINQ の処理は軽量です。負荷を抑えるには、取得した値をキャッシュし、複数の値をまとめて扱える API があれば活用し、毎フレーム実行するコードではメモリ割り当てを避けます。

## ゲストとホスト間の呼び出しコスト [#the-interop-cost-model]

スクリプトから Unity や CVR の API を呼び出すと、引数をホストに渡して結果を受け取るまでに、おおむね次の処理を経ます。

```text
1. Guest C# calls a method on a shimmed type (e.g. Transform.position)
2. The shim marshals args into guest linear memory and invokes an imported host function
3. Host delegate runs, reads args from guest memory
4. Host calls WasmAccessManager.CheckAccess (owner and scope check)
5. Host calls the real UnityEngine/CVR method
6. Host writes result back into guest memory
7. Guest reads the result

   VM -> CVR Links -> Unity -> CVR Links -> VM
```

ゲストとホストの間を往復するたびにこの処理が発生し、その所要時間はすべて VM に割り当てられた計算時間から差し引かれます。プロップとアバターでは呼び出し 1 回につき 50 ms、1 秒あたり 50 ms が上限で、ワールドではそれぞれ 200 ms です。計算時間の補充が消費に追いつかない状態が続くと、計算時間バケットが空になり、1 回の呼び出しに使える時間は下限の 2 ms または 10 ms に制限されます。割り当ての詳細は[制限](limits.md#compute-budget)で確認できます。

## 取得した値のキャッシュ [#cache-what-you-fetched]

ホスト側のプロパティは読み取るたびにゲストとホストの間を往復するため、同じ値を複数箇所で使う場合は、一度読み取ってローカル変数に保持し、その値を再利用します。

### 個別のプロパティアクセス [#bad]

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 参照のキャッシュと一括書き込み [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

キャッシュは、取得した値や参照が有効な範囲で、できるだけ長く保持します。

| タイミング | キャッシュするもの |
|-------|---------------|
| Start で 1 回 | スクリプトが所有するコンポーネントの参照（`Rigidbody`、`Animator`、`TextMeshProUGUI`）、自分のルートの `transform`、初期位置です。 |
| イベントごとに 1 回 | そのイベントハンドラー内だけで使う参照です。たとえば、コライダーの `gameObject` やプレイヤーのアバターハンドルです。 |
| Update では検索しない | `GameObject.Find` などの検索を毎フレーム行わず、取得した参照を使い回してください。 |

## 一括処理に使える API [#use-batched-apis]

複数の値を一度の呼び出しで渡せば、値を一つずつ渡す場合に比べてホストとの往復が減り、処理の負荷を抑えられます。

| 個別に処理する方法 | まとめて処理する方法 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `Material.SetFloat`、`SetColor`、`SetVector` を繰り返し呼び出す | `MaterialPropertyBlock` に値をまとめ、`Renderer.SetPropertyBlock` で一度に適用します。 |
| 大きな配列を要素ごとに読み書きする | `ReadBlock` または `WriteBlock` を、`Span<T>` を渡して 1 回だけ呼び出します。 |
| `a.position.x`、`a.position.y`、`a.position.z` | `a.position` を一度だけ読み取り、ローカル変数の `Vector3` に保存します。 |

個々のプロパティにアクセスするコードを書く前に、同じ操作をまとめて行える API があるかどうかを [API リファレンス](/wasm/api/)で確認します。

## ゲスト内での計算 [#push-computation-into-the-guest]

数値計算、文字列の操作、並べ替え、データの解析、ゲスト内のコレクションに対する LINQ など、C# だけで完結する処理はホストを呼び出すことなく WASM モジュール内で実行でき、AOT コンパイルした .NET コードと同程度の速度で動作します。必要な値は最初に一度だけ読み取り、ゲスト内で処理を済ませてから、結果を一度に書き戻します。

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

次の例では成分ごとにプロパティを読み直すため、そのたびにホスト呼び出しが発生します。

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 毎フレームのメモリ割り当て [#watch-per-frame-allocations]

`new T[]` による配列の生成、補間による `string` の生成、LINQ の `.ToArray()` は、いずれも実行するたびにメモリを割り当てます。ゲスト側ではガベージコレクターもスクリプトと同じ 1 本のスレッドで動くため、大規模な回収が発生すると、その呼び出しがエポックの期限に達することがあります。

### `Update` と `FixedUpdate` で避けるメモリ割り当て [#allocation-offenders-to-avoid-in-update--fixedupdate]

| コード | コスト |
|------|------|
| `$"{a} / {b}"` | 文字列補間でメモリを割り当てます。HUD の更新は約 10 Hz に抑えてください（[04：レースシステム](examples/04-racing-system.md)を参照）。 |
| `list.ToArray()`／`list.ToList()` | メモリを割り当てます。 |
| 参照型の `new` | メモリを割り当てます。値型の構造体を優先してください。 |
| ローカル変数をキャプチャするクロージャ（`() => localVar`） | クロージャのインスタンスを生成します。 |

毎フレーム作業領域が必要な場合は、バッファーを一度だけ確保し、ビヘイビアーに保持して再利用します。

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## イベント購読の絞り込み [#dont-subscribe-what-you-dont-need]

ビルド時にイベントメソッドの名前を検出し、見つかった名前に対応するフラグのビットを立てます。ホストは、そのビットが立っているイベントを VM に配信します。たとえば、トリガーを扱わないビヘイビアーに `OnPlayerTriggerEnter(Player)` が残っていると、そのビヘイビアーが属するコンテンツのルート以下で、いずれかのプレイヤーがトリガーに入るたびに配信のコストがかかります。処理が空のメソッドも、使わなくなったメソッドも、定義が残っているだけで実行時に配信されるため、不要なものは削除します。

## 処理に応じたフェーズの選択 [#sample-at-the-right-phase]

| フェーズ | 用途 |
|-------|---------|
| `PostLateUpdate` | Avatar IK と Network IK の適用後に、プレイヤーの最終ポーズを取得します。この取得処理を `Update` や `LateUpdate` で行わないでください。 |
| `FixedUpdate` | 物理演算に合わせた処理に使います。CVR では `Time.fixedDeltaTime` がディスプレイのリフレッシュレート（30 Hz～144 Hz）に応じて変わるので、50 Hz を前提にしないでください。 |
| `Update` | 表示の更新、入力処理、物理演算に依存しない処理に使います。 |

単純なビヘイビアーが 20 個あり、それぞれが 60 Hz の `Update` でホストを 2 回呼び出す場合、合計は毎秒 2400 回で、この程度なら無理なく処理できます。同じ頻度でも、ビヘイビアーが 200 個あり、それぞれの `Update` で 20 回呼び出すと、毎秒 240 000 回に達し、計測結果にも影響が現れます。

## プロファイリング [#profiling]

ゲスト側にはまだプロファイラーがないため、時刻を読み取って所要時間を測ります。計測対象の処理の前後で `Time.realtimeSinceStartup` を読み取る方法では、読み取り 1 回につきホスト呼び出しが 1 回発生しますが、そのコストは計測対象の処理に比べればごくわずかです。ゲスト内では `System.Diagnostics.Stopwatch` も使えます。WASI の時計を読む仕組み（`clock_time_get`、定義元は `WasmStubs`）を使っており、1 回の呼び出し内で経過時間を測れます。ログを出力するときもホストを呼び出すため、計測中は `Debug.Log` の使用を控えます。

## CVR チームによる実装例 [#worked-example-official-pattern]

CVR チームの実装例では、カメラの Transform を一度だけ取得し、その位置と回転をまとめて書き込みます。

```csharp
private void OnWillRenderObject()
{
    // 1 host call to resolve once
    Transform camTransform = Camera.current.transform;

    // 2 host calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 1 host call to write both
    transform.SetPositionAndRotation(pos, rot);
}
```

値をその都度読み書きする実装ではホストを 6 回以上呼び出しますが、この例では 4 回で済み、処理の流れも追いやすくなります。

## 関連ページ [#related]

[制限](limits.md)では計算時間の上限とその上限に達する条件を説明しています。イベントが配信されるタイミングは[ランタイムのライフサイクル](runtime-lifecycle.md)、フェーズ後イベントと実行順序は[イベント](events.md)で確認できます。
