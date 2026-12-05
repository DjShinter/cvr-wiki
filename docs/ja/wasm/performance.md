---
title: パフォーマンス
description: "VM の境界をまたぐ呼び出しを減らし、読み取った値をキャッシュし、フレームごとのメモリ割り当てを避けて、CVR の WASM スクリプトを高速に保つ方法を説明します。"
tags: [wasm, performance]
sourceHash: "bca39a300405"
---

CVR の WASM スクリプトが遅くなる主な原因は、ゲストとホストの境界をまたぐ処理です。Unity や CVR を呼び出すたびに、バインディング層でマーシャリングが発生します。これに比べると、ゲスト内の計算（`Mathf`、`Vector3`、ゲスト内のコレクションに対する LINQ）は軽量です。取得した値はキャッシュし、まとめて処理できる API があればそれを使い、毎フレーム実行するコードではメモリ割り当てを避けてください。

## ゲストとホスト間の呼び出しコスト

スクリプトから Unity や CVR の API を呼び出すと、おおむね次のように処理されます。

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

ゲストとホストを往復するたびにこの処理が発生し、かかった時間はすべて VM に割り当てられた計算時間から差し引かれます。上限は、プロップとアバターでは 1 回あたり 50 ms、毎秒 50 ms、ワールドでは 1 回あたり 200 ms、毎秒 200 ms です。補充よりも速く計算時間を消費するとバケットが空になり、1 回の呼び出しに使える時間は下限の 2 ms または 10 ms になります。詳しくは[制限](limits.md#compute-budget)を参照してください。

## 取得した値をキャッシュする

ホスト側のプロパティを使うたびに読み取ると、そのたびにホストとの往復が発生します。一度だけ読み取ってローカル変数に保存し、使い回してください。

### 改善前

```csharp
void Update()
{
    // Four host calls for what is the same transform.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 改善後

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 1 host call to resolve Camera.current
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 1 batched write (see below)
}
```

値が有効な間は、できるだけ長くキャッシュを使ってください。

| タイミング | キャッシュするもの |
|-------|---------------|
| Start で 1 回 | スクリプトが所有するコンポーネントの参照（`Rigidbody`、`Animator`、`TextMeshProUGUI`）、自分のルートの `transform`、初期位置です。 |
| イベントごとに 1 回 | そのイベントハンドラー内だけで使う参照です。たとえば、コライダーの `gameObject` やプレイヤーのアバターハンドルです。 |
| Update では検索しない | `GameObject.Find` などの検索を毎フレーム行わず、取得した参照を使い回してください。 |

## まとめて処理できる API を使う

データを一度に渡せば、値を 1 つずつ渡すために何度もホストを呼び出すより処理が軽くなります。

| 個別に処理する方法 | まとめて処理する方法 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `Material.SetFloat`、`SetColor`、`SetVector` を繰り返し呼び出す | `MaterialPropertyBlock` に値をまとめ、`Renderer.SetPropertyBlock` で一度に適用します。 |
| 大きな配列を要素ごとに読み書きする | `ReadBlock` または `WriteBlock` を、`Span<T>` を渡して 1 回だけ呼び出します。 |
| `a.position.x`、`a.position.y`、`a.position.z` | `a.position` を一度だけ読み取り、ローカル変数の `Vector3` に保存します。 |

プロパティを 1 つずつ使う前に、まとめて処理できる API がないか [API リファレンス](/wasm/api/)で確認してください。

## 計算はゲスト内で行う

数値計算、文字列操作、並べ替え、解析、ゲスト内のコレクションに対する LINQ など、C# だけで完結する処理は、ホストを一度も呼び出さずに WASM モジュール内で実行されます。処理速度は AOT コンパイル済みの .NET と同程度です。必要な値を一度だけ読み取り、ゲスト内で処理し、結果をまとめて書き戻してください。

```csharp
// Fast: one host read, one host write per frame.
Vector3 p = transform.localPosition;            // host read
Vector3 p2 = new Vector3(                       // guest math, no host call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // host write
```

各成分を取得するたびにホストを呼び出す次の例と比べてください。

```csharp
// Slow: three host reads and three host writes via separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 毎フレームのメモリ割り当てに注意する

`new T[]`、`string` の文字列補間、LINQ の `.ToArray()` は、実行のたびにメモリを割り当てます。ガベージコレクターはゲストの唯一のスレッド上で動きます。回収に時間がかかると、呼び出しがエポックの期限に達することがあります。

### `Update` と `FixedUpdate` で避けるメモリ割り当て

| コード | コスト |
|------|------|
| `$"{a} / {b}"` | 文字列補間でメモリを割り当てます。HUD の更新は約 10 Hz に抑えてください（[04：レースシステム](examples/04-racing-system.md)を参照）。 |
| `list.ToArray()`／`list.ToList()` | メモリを割り当てます。 |
| 参照型の `new` | メモリを割り当てます。値型の構造体を優先してください。 |
| ローカル変数をキャプチャするクロージャ（`() => localVar`） | クロージャのインスタンスを生成します。 |

毎フレーム使う作業領域は最初に一度だけ確保し、バッファーをビヘイビアーに保持してください。

```csharp
[WasmSerialized] private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 使うイベントだけを受け取る

ビルド時のスキャンでイベントメソッドの名前を検出し、見つかったメソッドごとにフラグのビットを立てます。ホストはビットが立っているイベントを VM に配信します。トリガーと無関係なビヘイビアーに `OnPlayerTriggerEnter(Player)` を定義していると、自分のコンテンツのルート以下で、プレイヤーがいずれかのトリガーに入るたびに配信コストがかかります。空のメソッドや使わなくなったメソッドも配信の対象になるので、不要なものは削除してください。

## 値を読み取るフェーズを選ぶ

| フェーズ | 用途 |
|-------|---------|
| `PostLateUpdate` | Avatar IK と Network IK の適用後に、プレイヤーの最終ポーズを取得します。この取得処理を `Update` や `LateUpdate` で行わないでください。 |
| `FixedUpdate` | 物理演算に合わせた処理に使います。CVR では `Time.fixedDeltaTime` がディスプレイのリフレッシュレート（30 Hz～144 Hz）に応じて変わるので、50 Hz を前提にしないでください。 |
| `Update` | 表示の更新、入力処理、物理演算に依存しない処理に使います。 |

たとえば、20 個の単純なビヘイビアーが 60 Hz で `Update` を実行し、それぞれでホストを 2 回呼ぶなら、毎秒 2400 回のホスト呼び出しになり、十分に処理できます。200 個のビヘイビアーが `Update` ごとにホストを 20 回呼ぶと、毎秒 240 000 回になり、計測で差が出ます。

## プロファイリング

ゲスト側にはまだプロファイラーがないため、別の方法で処理時間を測ります。処理の前後で `Time.realtimeSinceStartup` を読み取ると、読み取りごとにホスト呼び出しが 1 回発生しますが、計測対象に比べればそのコストはごくわずかです。`System.Diagnostics.Stopwatch` もゲスト内で使えます。WASI の時計（`clock_time_get`、定義元は `WasmStubs`）を読むため、1 回の呼び出しの中で経過時間を測れます。ログ出力もホスト呼び出しなので、計測中は `Debug.Log` を控えめにしてください。

## 実例：公式のパターン

次は CVR チームが案内している例です。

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

値を個別に読み書きするとホスト呼び出しが 6 回以上になります。この例では 4 回に減り、処理の流れも読みやすくなります。

## 関連ページ

[制限](limits.md)では計算時間の割り当てと上限に達する条件を、[ランタイムのライフサイクル](runtime-lifecycle.md)ではイベントが配信されるタイミングを説明しています。フェーズ後イベントと実行順序は[イベント](events.md)を参照してください。
