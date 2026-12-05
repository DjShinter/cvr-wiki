---
title: ワールド設定
description: "CVR.WorldSettings を使うと、ワールドスクリプトからローカルユーザーに対してプロップやリモートプレイヤーを非表示にできます。"
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

`CVR.WorldSettings` を使うと、ワールドスクリプトからローカルユーザーに対してプロップやほかのプレイヤーを非表示にできます。スクリプトで演出を行うときなどに使えます。利用できるメソッドは `SetPropVisibility(bool)` と `SetPlayerVisibility(bool)` の 2 つで、どちらもローカルユーザーから見えるものと、行える操作が変わります。ワールドスクリプトにのみバインドされており、プロップやアバターではインポートがスタブに置き換わるため、呼び出しても何も起きません。

## API の定義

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

スタブには `SetPropUsability`、`SetPenVisibility`、`SetPenUsability` もありますが、いずれもコメントアウトされていてホストバインディングがないため、呼び出せません。

## ホストバインディング

| インポート（モジュール `CVR`） | オーナー | スコープ | ゲーム側の呼び出し |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` は `WorldSettingsBindings` を登録しますが、`BindProp` は登録しません。そのため、この機能を使えるのはワールドスクリプトだけです。[API リファレンス](index.md#world-linker-versus-prop-linker)を参照してください。

## プロップの表示

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

スタブの説明によると、プロップを非表示にしている間、ローカルユーザーはプロップをスポーンできず、ほかのユーザーがスポーンしたプロップも表示されません。スポーン済みのプロップは無効になりますが、ロードされたままです。プロップのダウンロードとインスタンス化も一時停止します。

設定はクライアントごとに適用されます。ワールドスクリプトはすべてのクライアントで実行されるため、条件を付けずに呼び出すと、インスタンス内の全員にそれぞれのクライアント上で適用されます。

## プレイヤーの表示

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

スタブの説明によると、プレイヤーを非表示にしている間、ローカルユーザーにはほかのユーザーが見えず、ボイスチャットも使えません。ほかのユーザーからは引き続きローカルユーザーが見えます。プロップやペンには影響しません。

## 注意点

どちらの設定にもゲッターや変更イベントがないため、設定した値はスクリプトのフィールドで管理してください。

ワールドがアンロードされると、`WorldLoader` が両方の設定を表示状態に戻すため、次のワールドには引き継がれません。同じワールドにいる間は設定を変えるまでそのままなので、演出が終わったら表示を `true` に戻してください。

## 参照元

| 型 | 役割 |
| --- | --- |
| `CVR.WorldSettings` | C# API とコメントアウトされたメソッドです。 |
| `WasmScripting.WorldSettingsBindings` | CCK 側のホストバインディングです。 |
| `WorldSettingsBindings` | ゲーム側のホストバインディングです。 |

## 関連ページ

[CVR のホスト関数](cvr-bindings.md)と[権限](../permissions.md)も参照してください。
