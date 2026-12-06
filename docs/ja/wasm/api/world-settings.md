---
title: ワールド設定
description: "CVR.WorldSettings を使うと、ワールドスクリプトからローカルプレイヤーに対するプロップやリモートプレイヤーの表示を切り替えられます。"
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

`CVR.WorldSettings` を使うと、ワールドスクリプトによる演出中などに、プロップやリモートプレイヤーをローカルプレイヤーから見えないようにできます。利用できるメソッドは `SetPropVisibility(bool)` と `SetPlayerVisibility(bool)` の 2 つで、どちらもローカルプレイヤーに見えるものと、利用できる操作を切り替えます。バインディングが用意されているのはワールドスクリプトだけです。プロップやアバターのスクリプトではインポートがスタブに置き換わるため、呼び出しても何も起きません。

## API の定義 [#shape]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

スタブ内の `SetPropUsability`、`SetPenVisibility`、`SetPenUsability` は、いずれもコメントアウトされており、対応するホストバインディングもないため呼び出せません。

## ホストバインディング [#host-bindings]

| インポート（モジュール `CVR`） | オーナー | スコープ | ゲーム側の呼び出し |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` が登録する `WorldSettingsBindings` は `BindProp` では登録されないため、これらのメソッドはワールドスクリプトからのみ使えます。リンカーごとの違いは [API リファレンス](index.md#world-linker-versus-prop-linker)で確認できます。

## プロップの表示 [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

スタブの説明によると、非表示にしている間はローカルプレイヤーがプロップをスポーンできなくなり、ほかのプレイヤーがスポーンしたプロップも見えなくなります。スポーン済みのプロップはロードされたまま無効になり、プロップのダウンロードとインスタンス化も一時停止します。

設定が適用されるのは、メソッドを呼び出したクライアントです。ただし、ワールドスクリプトはすべてのクライアントで実行されるため、呼び出しを条件で絞らなければ、インスタンス内の全員に各自のクライアントで同じ設定が適用されます。

## プレイヤーの表示 [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

スタブの説明によると、この設定をオフにしている間、ローカルプレイヤーにはほかのプレイヤーが見えなくなり、ボイスチャットでのやり取りもできなくなります。ほかのプレイヤーからは引き続きローカルプレイヤーが見え、プロップやペンには影響しません。

## 設定値の管理と復元 [#notes]

どちらの設定にもゲッターや変更イベントが用意されていないため、設定した値はスクリプト内のフィールドに保持します。

ワールドのアンロード時には `WorldLoader` が両方の設定を表示に戻すため、変更は次のワールドに持ち越されません。同じワールド内では変更するまで設定が保持されるので、演出が終わった時点で表示設定を `true` に戻します。

## 実装の参照先 [#source]

| 型 | 役割 |
| --- | --- |
| `CVR.WorldSettings` | C# API とコメントアウトされたメソッドです。 |
| `WasmScripting.WorldSettingsBindings` | CCK 側のホストバインディングです。 |
| `WorldSettingsBindings` | ゲーム側のホストバインディングです。 |

## 関連ページ [#related]

ホスト側に公開される関数は [CVR のホスト関数](cvr-bindings.md)、アクセスの条件は[権限](../permissions.md)で確認できます。
