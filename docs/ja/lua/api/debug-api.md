---
title: "DebugAPI"
description: "グローバル名 DebugAPI と、OnDrawRuntimeGizmos イベントで線、矢印、図形、コライダー、メッシュ、テキストを描画する RuntimeGizmos のリファレンスです。"
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos` を使うと、ゲーム内に線や球、テキストなどを描画して、プレイ中にスクリプトの動作を目で確認できます。描画メソッドの呼び出しは `OnDrawRuntimeGizmos()` 関数内に限ります。ギズモを表示するには、ゲームの実験的な設定でギズモと Lua ギズモのカテゴリを両方有効にします。

## ギズモの登録と描画条件 [#when-gizmos-are-drawn]

スクリプトにグローバル関数 `OnDrawRuntimeGizmos()` が定義されていると、コンポーネントが有効な間は、実行時のギズモが登録されます。ゲームはギズモを描画するたびにこの関数を呼び出しますが、実際に描画するのは、プレイヤーが実験的なギズモと Lua ギズモのカテゴリを両方有効にしている場合に限られます。設定を無効にしているプレイヤーには表示されないため、ゲームプレイに必要な処理や表示をギズモに依存させないようにします。

描画メソッドを `OnDrawRuntimeGizmos()` の外で呼び出すと、エラーが発生します。

## DebugAPI [#debugapi]

| プロパティ | 説明 |
| --- | --- |
| `RuntimeGizmos` | 以下で説明するギズモの描画機能です。 |

## RuntimeGizmos [#runtimegizmos]

### プロパティ [#properties]

| 名前 | 説明 |
| --- | --- |
| `Color : Color` | 描画時に色を指定しなかった場合に使う色です。 |
| `Opacity : float` | 描画時に不透明度を指定しなかった場合に使う不透明度です。 |

### メソッド [#methods]

各メソッドには 2 つのオーバーロードがあり、引数の末尾に `Color` だけを指定するものと、`Color` と `opacity` の両方を指定するものがあります。

| メソッド | 説明 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 線を描画します。 |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | `from` から `to` へ向かう矢印を描画します。 |
| `DrawSphere(Vector3 position, float radius)` | 球を描画します。 |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 直方体を描画します。 |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 円柱を描画します。 |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 円すいを描画します。 |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | メッシュを描画します。 |
| `DrawCollider(Collider collider)` | コライダー 1 つの形状を描画します。 |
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
