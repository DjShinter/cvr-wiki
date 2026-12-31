---
title: パフォーマンス
description: "ChilloutVR WASM の高速化を解説します。ゲームへの呼び出しコスト、キャッシュ、バッチ処理、毎フレームのメモリ割り当ての回避、計測方法。"
tags: [wasm, performance]
sourceHash: "adf1ab8b0383"
---

スクリプト内で完結する通常の C# の処理は高速です。時間がかかるのは、スクリプトから Unity や CVR の機能を呼び出すたびに発生する処理です。そのため、取得した値をキャッシュし、一度に多くの処理を行えるメソッドを使い、毎フレームのメモリ割り当てを避けることが重要です。いずれの処理時間も、[制限](limits.md#compute-budget)で説明する計算時間の上限に含まれます。

## ゲームへの呼び出しコスト [#what-a-call-into-the-game-costs]

スクリプトは独立したサンドボックス内で動作します。Unity や CVR のメンバーにアクセスするたびに、`transform.position` のようなプロパティの読み取りも含め、サンドボックスの外に処理が渡ります。引数がコピーされ、ゲームが対象オブジェクトへのアクセス権限を確認したうえで実際の Unity の処理を実行し、結果をスクリプトにコピーします。`Vector3`、`Quaternion`、`Mathf` による演算や、文字列、コレクション、スクリプト内のデータに対する LINQ の処理はスクリプト内で完結するため、このやり取りは発生しません。

プロップやアバターのスクリプトには 1 回の呼び出しにつき最大 50 ms、1 秒あたり約 50 ms が割り当てられます。ワールドではそれぞれ 200 ms と約 200 ms です。補充速度を超えて時間を消費すると割り当て時間が底をつき、補充されるまでは 1 回の呼び出しが 2 ms（ワールドでは 10 ms）に制限されます。

## 取得した値のキャッシュ [#cache-what-you-fetched]

ゲームのプロパティを使うたびに読み取ると、その都度やり取りが発生します。一度読み取った値をローカル変数に保存して再利用します。

### 悪い例 [#bad]

```csharp
void Update()
{
    // Four calls just to find the same camera transform twice.
    target.position = Camera.current.transform.position;
    target.rotation = Camera.current.transform.rotation;
}
```

### 良い例 [#good]

```csharp
void Update()
{
    Transform cam = Camera.current.transform;        // 2 calls: Camera.current and its transform
    target.SetPositionAndRotation(cam.position, cam.rotation);  // 2 reads and 1 write
}
```

値が有効な範囲に応じて、できるだけ長くキャッシュします。

| 範囲 | キャッシュするもの |
|-------|---------------|
| `Start` で 1 回 | スクリプトが使うコンポーネント（`Rigidbody`、`Animator`、`TextMeshProUGUI`）、スクリプトが付いているオブジェクトの `transform`、変化しない値。 |
| イベントごとに 1 回 | コライダーの `gameObject` やプレイヤーのアバターなど、そのイベントハンドラーで複数回使うもの。 |
| 毎フレームの検索を避ける | `GameObject.Find` や `GetComponent` による検索は一度だけ行い、結果を保持します。 |

キャッシュした Unity オブジェクトは、参照を保持している間に破棄されることがあります。使用前に `== null`（または `IsDestroyed()`）で確認します。また、プレイヤーがデスクトップと VR を切り替えたときの `Camera.main` など、変化し得る参照は取得し直します。

## 一括処理に使える API [#use-calls-that-do-more-at-once]

必要なデータをまとめて渡す方が、何度も個別に呼び出すより低コストです。

| 個別の処理 | 一括処理 |
| --- | --- |
| `transform.position = p; transform.rotation = r;` | `transform.SetPositionAndRotation(p, r);` |
| `a.position.x`、`a.position.y`、`a.position.z` | `a.position` を一度読み取り、ローカル変数の `Vector3` に保存します。 |
| ループ内で `mesh.vertices[i]` を変更（`mesh.vertices` を読み取るたびに配列全体がコピーされます） | スクリプト内に `Vector3[]` または `List<Vector3>` を保持し、その要素を変更してから `mesh.SetVertices(...)` に一度だけ渡します。 |
| 多数のレンダラーに対する `renderer.material.SetFloat(...)`（`.material` にアクセスするたびにマテリアルが複製されます） | `MaterialPropertyBlock` を保持し、値を設定して `renderer.SetPropertyBlock(block)` で適用します。 |

## スクリプト内での処理 [#push-the-work-into-your-script]

演算、文字列処理、ソート、解析、スクリプト内のコレクションに対する LINQ は、すべてスクリプト内で完結します。必要な値を一度読み取って処理し、結果を一度だけ書き戻します。

```csharp
// Fast: one read and one write per frame.
Vector3 p = transform.localPosition;            // call into the game
Vector3 p2 = new Vector3(                       // plain C#, no call
    p.x + Mathf.Sin(Time.time) * 0.1f,
    p.y,
    p.z);
transform.localPosition = p2;                    // call into the game
```

これを、成分ごとにゲームから値を取得する次の例と比べます。

```csharp
// Slow: three reads and one write through separate property accesses.
transform.localPosition = new Vector3(
    transform.localPosition.x + Mathf.Sin(Time.time) * 0.1f,
    transform.localPosition.y,
    transform.localPosition.z);
```

## 毎フレームのメモリ割り当ての抑制 [#keep-allocations-out-of-per-frame-code]

`new T[]`、文字列の連結や補間、LINQ の `.ToArray()` はいずれもメモリを割り当てます。ガベージコレクターはスクリプト内の同じ単一スレッドで動くため、大規模なガベージコレクションが発生すると呼び出し時間の上限を超えることがあります。スクリプトが一度確保したメモリは、コンテンツが読み込まれている間は返却されません。

| `Update` や `FixedUpdate` 内のコード | コスト |
|------|------|
| `$"{a} / {b}"` | 文字列を割り当てます。テキストの更新は毎フレームではなく、1 秒に数回に抑えます（[04：周回レースシステム](examples/04-racing-system.md)を参照）。 |
| `list.ToArray()`、`list.ToList()` | 新しいコレクションを割り当てます。 |
| クラスの `new` | メモリを割り当てます。短時間しか使わない値には構造体を優先します。 |
| ローカル変数をキャプチャするラムダ式（`() => localVar`） | 毎回クロージャを割り当てます。 |

毎フレーム使う作業領域は、一度バッファーを割り当ててビヘイビアーに保持します。実行時の状態なので `[WasmSerialized]` は不要です。

```csharp
private readonly Vector3[] buffer = new Vector3[128];

void Update()
{
    int n = ReadIntoBuffer(buffer);
    ProcessBuffer(buffer, n);
}
```

## 毎フレーム実行される処理 [#what-runs-every-frame-anyway]

コンテンツ内に有効なビヘイビアーが 1 つでもある間、ゲームは毎フレーム `Update`、`PostUpdate`、`LateUpdate`、`PostLateUpdate` を呼び出し、物理ステップごとに `FixedUpdate` と `PostFixedUpdate` を呼び出します。各呼び出しでは、該当するメソッドを定義しているかどうかにかかわらず、コンテンツ内のすべての有効なビヘイビアーが処理の対象になります。1 つあたりのコストは小さくても、数百個になると積み重なります。処理する必要のないビヘイビアーやそのオブジェクトを無効にし、毎フレームの処理を少数のビヘイビアーにまとめます。

ほかのイベントは、対応するメソッドを定義したビヘイビアーだけに配信されます。衝突やトリガーのイベント（Stay 系は接触中の物理ステップごと）、オブジェクトを描画するカメラごとの `OnWillRenderObject` と `OnRenderObject`、プレイヤーやプロップのイベントが該当します。空の `OnTriggerStay` や `OnCollisionStay` を残しておくと、物理ステップごとに呼ばれるため、使わないイベントメソッドは削除します。

## 処理に応じたフェーズの選択 [#sample-at-the-right-phase]

| フェーズ | 用途 |
|-------|---------|
| `PostLateUpdate` | アバター IK とネットワーク IK の処理後にプレイヤーの最終的な姿勢を取得します。`Update` と `LateUpdate` ではこれらの処理前の姿勢を取得します。 |
| `FixedUpdate` | 物理演算に関する処理。物理演算の頻度はプレイヤーごとのリフレッシュレートに従うため（毎秒 30～144 ステップ）、50 Hz を前提にせず `Time.fixedDeltaTime` を使います。 |
| `Update` | 表示、入力、そのほか物理演算以外の処理。 |

規模の目安として、単純な `Update` を持つビヘイビアーが 20 個あり、それぞれ 60 Hz でゲームへの呼び出しを 2 回行う場合、毎秒 2400 回の呼び出しになります。この程度なら十分に処理できます。一方、200 個の `Update` ビヘイビアーがそれぞれ 20 回呼び出す場合、毎秒 240 000 回となり、計測できるほどの負荷が生じます。

## 処理時間の計測 [#measuring]

スクリプト専用のプロファイラーはないため、タイマーで処理時間を計測します。処理の前後で `Time.realtimeSinceStartup` を読み取ると、それぞれゲームへの呼び出しが 1 回発生しますが、計測対象の処理に比べればわずかなコストです。`System.Diagnostics.Stopwatch` もスクリプト内で使え、Unity への呼び出しは発生しません。計測中は `Debug.Log` を控えます。ログ 1 行ごとにも呼び出しが発生し、ゲームが `Player.log` に書き込む必要があるためです。

計測は `CCKWasmProjectDescriptor` の Enable Debugging をオフにして、Build & Test でゲーム内から行います。Unity の CCK テストモードでは常に Debug モジュールがビルドされ、Enable Debugging をオンにした場合も同様です。Debug モジュールは最適化されておらず、エラー報告のために各文の前後で追加の処理を行うので、アップロードするものより低速です。

## 実装例 [#worked-example]

CVR チームによる実装ガイドには、次の例があります。

```csharp
private void OnWillRenderObject()
{
    // 2 calls to find the camera's transform, once
    Transform camTransform = Camera.current.transform;

    // 2 calls to read
    Vector3 pos = camTransform.position;
    Quaternion rot = camTransform.rotation;

    // 2 calls: this object's transform and one write for both values
    transform.SetPositionAndRotation(pos, rot);
}
```

この例での呼び出しは 6 回です。`transform.position = Camera.current.transform.position;` に続けて `rotation` も同じ方法で代入すると 10 回になるため、呼び出し回数が減り、処理も読みやすくなります。

## 関連ページ [#related]

[制限](limits.md)では計算時間の上限と超過時の動作、[ランタイムのライフサイクル](runtime-lifecycle.md)では各イベントの実行時期、[イベント](events.md)では各フェーズの後に実行されるイベントと実行順を確認できます。
