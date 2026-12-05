---
title: クイックスタート
description: '最初の CVR WASM スクリプトを書いてビルドし、実行して「Hello, world!」をログに出力します。'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

この手順では、CVR の WASM スクリプトを一から作って動かします。CCK Wasm パッケージをインストールし、コンテンツのルートに `CCKWasmProjectDescriptor` を追加したら、「Hello, world!」をログに出力する `WasmBehaviour` を書いてビルドし、アップロードします。Unity でスクリプトを書いたことがあれば、5 分もかかりません。

## 必要なもの

CVR CCK に対応するバージョンの Unity を使い、プロジェクトに `CVR.CCK.Wasm` パッケージをインポートしてください。初回ビルドにはインターネット接続も必要です。ビルドパイプラインが .NET 10 プレビュー SDK、WASI SDK 25、CCK の WASM モジュール 0.0.86 を、ローカルアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` にダウンロードするためです。

## 提供状況

WASM スクリプトは、安定版リリースに追随する public-scripting ブランチと public-nightly ブランチのゲーム内ですでに動作します。ただし、ビルドに必要な WASM 対応 CCK は、現在も招待制のクローズドテスト中です。将来的には、この仕組みが CVR の Lua スクリプティングに代わる予定です。

## 手順 1：スクリプトを作成する

Unity で `Assets > Create > CVR Wasm Behavior (C#)` を選び、ファイル名を `HelloWorld.cs` にしてください。次のテンプレートが入ったファイルが作成されます。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

テンプレートでは、次の 3 か所を確認してください。

| 記述 | 役割 |
| --- | --- |
| `using WasmScripting;` | `WasmBehaviour` やシリアライズ用の属性がある名前空間を読み込みます。 |
| `: WasmBehaviour` | WASM スクリプトはすべてこのクラスを継承します。`MonoBehaviour` の直接継承は使いません。 |
| `partial` | 必須です。ビルド時に、シリアライズ用のジェネレーターが同じクラスの残りの定義を生成します。 |

## 手順 2：ログを出力する

`Start()` にログを出力する呼び出しを追加してください。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

`Debug.Log(string)` は CVR のログ機能にバインドされています。Play Mode では Unity の Console に、ゲーム内では CVR のログに文字列が出力されます。

## 手順 3：GameObject に追加する

1. `GameObject > 3D Object > Cube` を選び、シーンに立方体を置いてください。
2. 作成した立方体を選択してください。
3. Inspector で Add Component をクリックし、`HelloWorld` を検索して追加してください。

## 手順 4：コンテンツにディスクリプターを追加する

アバター、プロップ、ワールドのルートにある GameObject には、`CCKWasmProjectDescriptor` が必要です。最初のテストにはプロップかワールドを使ってください。現行クライアントのアバタースクリプトは、アクセスチェックのある呼び出しで必ず例外をスローします。Unity の呼び出しのほとんどがこれに該当します（[権限](permissions.md#layer-2-the-script-context)を参照）。`Debug.Log` にはアクセスチェックがないので、このサンプル自体はアバターでも動きますが、次に試す処理は動かない可能性があります。

1. コンテンツのルートを選択してください。
2. Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor を選択してください。
3. 設定はすべて既定値のままにしてください。ビルドプロセッサーが `WasmBehaviour` コンポーネントを自動で検出します。

`HelloWorld` を追加した GameObject がコンテンツのルートの子になっていなければ、子にしてください。

## 手順 5：ビルドする

通常の CCK の手順でビルドしてください。プロップの場合は `CVRSpawnable` を選んで Upload をクリックします。アバターとワールドの場合は、それぞれに対応するアップロードボタンを使ってください。初回ビルドでは Unity の Console に `Installing .NET SDK` と `Installing WASI SDK` の進行状況バーが表示され、セットアップに数分かかります。初回のセットアップ結果はキャッシュされるため、次回からは数秒でビルドが完了します。

ビルド結果は `Assets/WasmModule.wasm` に出力されます。コンテンツのルートには、そのファイルを参照する `WasmVMAnchor` が追加されます。

## 手順 6：ログを確認する

ビルドしたコンテンツがあるインスタンスに参加すると、CVR が WASM モジュールを読み込み、`Start` イベントを配信します。クライアントのログに次の行が表示されます。Play Mode で試した場合は、Unity の Console を確認してください。

```text
Hello, world!
```

## 次に読むページ

[WASM スクリプトの作成](authoring.md)では、一通りの作業手順とシリアライズ用の属性、ディスクリプターのフィールドを説明しています。[イベント](events.md)では、`Update` や `OnPlayerJoined`、トリガーなど、ほかに処理できるイベントを確認できます。[権限](permissions.md)では、一部の呼び出しが例外をスローする理由と、サンドボックスの制約に合わせたコードの書き方を説明しています。

[サンプル](/wasm/examples/)では、段階を追って一通りのレースシステムを作ります。スクリプトが大きくなっても処理を軽く保つには、[パフォーマンス](performance.md)を参照してください。

## うまくいかないときは

[トラブルシューティング](troubleshooting.md)では、初回ビルドのダウンロードが止まる、インポート済みに見える型で `error CS0103` が出る、`WasmAccessDeniedException` が発生する、コンパイルは通るのにエラーも出ず何も起きない、といった最初につまずきやすい問題を扱っています。
