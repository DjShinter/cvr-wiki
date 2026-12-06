---
title: クイックスタート
description: 'CVR の WASM スクリプトを作成し、ビルドして「Hello, world!」をログに出力するまでの入門手順です。'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

CVR の WASM スクリプトを一から作成し、「Hello, world!」がログに出るところまで確認します。CCK Wasm パッケージをインストールし、コンテンツのルートに `CCKWasmProjectDescriptor` を追加してから、ログを出力する `WasmBehaviour` を実装し、コンテンツをビルドしてアップロードします。Unity でスクリプトを書いた経験があれば、5 分足らずで完了します。

## 前提条件 [#what-you-need]

CVR CCK に対応するバージョンの Unity を用意し、プロジェクトに `CVR.CCK.Wasm` パッケージをインポートします。初回ビルド時は、ビルドパイプラインが .NET 10 プレビュー SDK、WASI SDK 25、CCK の WASM モジュール 0.0.86 をローカルアプリケーションデータフォルダー内の `ChilloutVR/CVRBuildTools/` にダウンロードするため、インターネット接続が必要です。

## 提供状況 [#status]

ゲーム内での WASM スクリプトの実行には、安定版に追従する public-scripting ブランチと public-nightly ブランチがすでに対応しています。ただし、ビルドに必要な WASM 対応 CCK は招待制のクローズドテスト段階にあります。将来的には、CVR の Lua スクリプティングをこの仕組みに置き換える計画です。

## 手順 1：スクリプトの作成 [#step-1-create-the-script]

Unity で `Assets > Create > CVR Wasm Behavior (C#)` を選択し、ファイル名を `HelloWorld.cs` にします。作成したファイルには、次のテンプレートが入っています。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

テンプレートのうち、WASM スクリプトの定義に関わるのは次の 3 か所です。

| 記述 | 役割 |
| --- | --- |
| `using WasmScripting;` | `WasmBehaviour` やシリアライズ用の属性がある名前空間を読み込みます。 |
| `: WasmBehaviour` | WASM スクリプトはすべてこのクラスを継承します。`MonoBehaviour` の直接継承は使いません。 |
| `partial` | 必須です。ビルド時に、シリアライズ用のジェネレーターが同じクラスの残りの定義を生成します。 |

## 手順 2：ログ出力の追加 [#step-2-say-hello]

次のように、`Start()` にログ出力の呼び出しを追加します。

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

`Debug.Log(string)` は CVR のログ機能にバインドされており、渡した文字列は Play Mode では Unity の Console に、ゲーム内では CVR のログに出力されます。

## 手順 3：GameObject へのスクリプトの追加 [#step-3-attach-to-a-gameobject]

1. `GameObject > 3D Object > Cube` を選択し、シーンに立方体を追加します。
2. 追加した立方体を選択します。
3. Inspector の Add Component をクリックし、`HelloWorld` を検索して追加します。

## 手順 4：ディスクリプターの追加 [#step-4-wire-a-content-descriptor]

アバター、プロップ、ワールドのいずれでも、ルートの GameObject には `CCKWasmProjectDescriptor` が必要です。最初のテストにはプロップかワールドを使います。現行クライアントでは、アバタースクリプトからアクセスチェックを伴う機能を呼び出すと必ず例外が発生し、Unity の API 呼び出しのほとんどがこれに該当するためです（[権限](permissions.md#layer-2-the-script-context)を参照）。`Debug.Log` にはアクセスチェックがないので、このサンプルはアバターでも動きますが、別の処理を試すとアクセスチェックで止まる可能性が高いです。

1. コンテンツのルートを選択します。
2. Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor を選択します。
3. すべての設定を既定値のままにします。ビルド時に、ビルドプロセッサーが `WasmBehaviour` コンポーネントを自動で検出します。

`HelloWorld` を追加した GameObject がコンテンツのルートの子になっていなければ、ルートの子に移します。

## 手順 5：CCK でのビルド [#step-5-build]

CCK の通常の手順でビルドします。プロップでは `CVRSpawnable` を選択して Upload をクリックし、アバターやワールドではそれぞれのアップロードボタンを使います。初回は Unity の Console に `Installing .NET SDK` と `Installing WASI SDK` の進行状況バーが表示され、セットアップが完了するまで数分かかります。このセットアップは初回だけで、ビルド環境はキャッシュされるため、以降は数秒でビルドが完了します。

ビルドしたモジュールは `Assets/WasmModule.wasm` に出力され、そのファイルを参照する `WasmVMAnchor` がコンテンツのルートに追加されます。

## 手順 6：ログの確認 [#step-6-see-the-log]

ビルドしたコンテンツがあるインスタンスに参加すると、CVR が WASM モジュールを読み込んで `Start` イベントを配信します。クライアントのログに次の行が出力されることを確認します。Play Mode で試した場合は、Unity の Console に出力されます。

```text
Hello, world!
```

## 関連ページ [#what-to-read-next]

[WASM スクリプトの作成](authoring.md)では、作成からビルドまでの一連の手順に加え、シリアライズに使う属性とディスクリプターのフィールドを解説しています。`Update` や `OnPlayerJoined`、トリガーなど、ほかに処理できるイベントは[イベント](events.md)にまとまっています。一部の呼び出しで例外が発生する理由や、サンドボックスの制約に合わせたコードの組み立て方は[権限](permissions.md)で確認できます。

[サンプル](/wasm/examples/)では、段階を追って一通りの機能を備えたレースシステムを作ります。スクリプトが大きくなっても処理を軽く保つ方法は、[パフォーマンス](performance.md)で確認できます。

## トラブルシューティング [#if-something-went-wrong]

[トラブルシューティング](troubleshooting.md)では、初回ビルド中にダウンロードが止まる、インポートしたはずの型で `error CS0103` が出る、`WasmAccessDeniedException` が発生する、コンパイルは通るのに実行時に何も起きずエラーも出ない、といった導入時によくある問題を扱います。
