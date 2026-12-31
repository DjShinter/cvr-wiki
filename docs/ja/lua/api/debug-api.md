---
title: "DebugAPI"
description: "グローバル名 DebugAPI と、OnDrawRuntimeGizmos イベントから線、矢印、図形、コライダー、メッシュ、テキストを描画する RuntimeGizmos のリファレンスです。"
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos` では、ゲームの実行中にデバッグ用の線や球、テキストなどを描画できます。レイキャストの方向、トリガーの大きさ、スクリプトが選んだ対象など、スクリプトの動作を目で確認するのに便利です。描画メソッドは `OnDrawRuntimeGizmos()` 関数内でのみ呼び出します。描画結果を表示するには、ゲームの実験的なギズモを有効にします。

## ギズモの描画条件 [#when-gizmos-are-drawn]

スクリプトのトップレベルにグローバル関数 `OnDrawRuntimeGizmos()` を定義します。コンポーネントが有効な間、ゲームはギズモを描画するたびにこの関数を呼び出します。ほかのイベントと同様、実行時間の上限は 1 秒です。ゲームがギズモを描画するのは、プレイヤーが設定で実験的なギズモを有効にし（既定ではオフ）、Lua ギズモのカテゴリを無効にしていない（既定ではオン）場合に限られます。ほかのプレイヤーには一切表示されないため、ゲームプレイに必要な処理にギズモを使わないようにします。

描画メソッドを別の場所（たとえば `Update` 内）で呼び出すと、`Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` というエラーが発生し、スクリプトが停止します。

## DebugAPI [#debugapi]

| プロパティ | 説明 |
| --- | --- |
| `RuntimeGizmos` | 以下で説明するギズモの描画機能。 |

## RuntimeGizmos [#runtimegizmos]

### プロパティ [#properties]

| 名前 | 説明 |
| --- | --- |
| `Color : Color` | 描画時に色を指定しなかった場合の既定の色。 |
| `Opacity : float` | 描画時に不透明度を指定しなかった場合の既定の不透明度。 |

### メソッド [#methods]

各メソッドには引数を追加するオーバーロードが 2 種類あります。末尾に `Color` を追加するものと、`Color` と `opacity` を追加するものです。

| メソッド | 説明 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 線を描画します。 |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | `from` から `to` へ向かう矢印を描画します。 |
| `DrawSphere(Vector3 position, float radius)` | 球を描画します。 |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 直方体を描画します。 |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 円柱を描画します。 |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 円すいを描画します。 |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | メッシュを描画します。 |
| `DrawCollider(Collider collider)` | 1 つのコライダーの形状を描画します。 |
| `DrawColliders(Collider[] colliders)` | 複数のコライダーの形状を描画します。 |
| `DrawText(Vector3 position, string text, float size)` | テキストラベルを描画します。 |

## 描画のサンプル [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
