---
title: クイックスタート
description: 'ChilloutVR の WASM スクリプトを初めて作成し、ビルドして実行し、ゲームログに「Hello, world!」を出力します。'
tags: [wasm, quickstart, tutorial]
sourceHash: "b4f1d141b8e6"
---

空のスクリプトからゲームログへの出力までの手順です。`WasmBehaviour` を作成してワールド内のオブジェクトに追加し、Build & Test でビルドして、ログにメッセージが出ることを確認します。Unity でスクリプトを書いた経験があれば、初回のみ必要なツールのダウンロード時間を除いて数分で完了します。

## 必要な環境 [#what-you-need]

ChilloutVR のベータブランチ public-scripting が必要です（public-nightly でも動作します）。既定のブランチでは、ゲームが読み込むすべてのワールド、プロップ、アバターから WASM スクリプトを除去するため、スクリプトは実行されません。Windows または Linux で 2021.3.19f1 から 2022.3.61f1 までの Unity エディターを使い、ChilloutVR CCK とその WASM スクリプティング用パッケージを導入したプロジェクトを用意します。ビルドターゲットは Windows に設定します。対応範囲外のエディターでは、CCK が「Unity version '...' is not supported.」を表示して処理を拒否します。Linux では [Linux](/linux) の説明に従って Windows Build Support を追加します。WASM 対応 CCK はまだクローズドテスト段階にあり、リリースごとに API が変わることがあります。

初回のビルドではコンパイラーなどのツールをダウンロードするため、インターネット接続が必要で、数分かかります。以降のビルドは数秒で完了します。

## 手順 1：スクリプトの作成 [#step-1-create-the-script]

Project ウィンドウで Create > CVR Wasm Behavior (C#) を選択し、ファイル名を `HelloWorld` にします。ファイルを開き、`Start` にログ出力を追加します。

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    // Start is called before the first frame update
    void Start()
    {
        Debug.Log("[HelloWorld] Hello, world!");
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
```

テンプレートには重要な記述が 3 つあります。`using WasmScripting;` は `WasmBehaviour` と属性を使えるようにします。`: WasmBehaviour` は、スクリプトでは使用できない `MonoBehaviour` の代わりに指定します。`partial` は、ビルド時にクラスの残りの定義が生成されるため必須です。ログにはどのスクリプトが出力した行かが記録されないので、メッセージの先頭に `[HelloWorld]` を付けておくと探しやすくなります。

## 手順 2：コンテンツへの追加 [#step-2-put-it-in-your-content]

最初のテストにはワールドを使います。現行のゲームビルドでは Build & Test でプロップをスポーンできず（ChilloutVR に「Loading local test prop」と表示されるものの、何も現れません）、アバタースクリプトではほとんどの呼び出しで例外が発生します（[アバタースクリプト](permissions.md#avatar-scripts)を参照）。プロップスクリプトを試すには、プロップをアップロードしてスポーンします。

1. ワールドのシーン内にあるオブジェクトを選択します。空のオブジェクトでも構いません。
2. Inspector で Add Component を選択し、`HelloWorld` を検索して追加します。

ほかの設定は不要です。ビルド時に CCK がスクリプトを検出します。

## 手順 3：ビルドとテスト [#step-3-build-and-test]

1. CCK のコントロールパネルを開き、ワールドを選択します。
2. ビルドモードを Local Test に切り替え、Build & Test を押します。
3. 初回のビルドでは、進行状況バーに「Installing .NET SDK」「Installing WASI SDK」「Installing CCK Wasm Module」と表示されるので待ちます。その後「Compiling Wasm」の処理が行われ、ChilloutVR がテスト対象のコンテンツを読み込んだ状態で起動します。

ビルドに失敗した場合は、Unity の Console に赤字で原因が表示されます。読み方は [ビルド](build-pipeline.md#where-build-errors-appear) で確認できます。

## 手順 4：メッセージの確認 [#step-4-find-your-message]

インスタンスに参加する操作は不要です。ChilloutVR は現在のインスタンスから退出し、「Loading local test world」と表示して、プレイヤーが一人だけのローカルテスト用インスタンスにワールドを読み込みます。ワールドの読み込みが完了するとすぐに、スクリプトの `Start` が実行されます。ゲームログを開いて `[HelloWorld]` を検索します。

```text
[HelloWorld] Hello, world!
```

Windows では、ログファイル名は `Player.log` で、保存先は `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` です。Proton では、ゲームの Proton プレフィックス内の同じフォルダー `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` にあります。ゲーム内の Settings > Support > Open Logs Folder から開けます。ゲームは起動するたびに新しいログを作成するため、再起動前に確認します。ログの読み方については [コンパイルエラーとデバッグ](errors-and-debugging.md) に詳しい説明があります。

## 関連ページ [#what-to-read-next]

[WASM スクリプトの作成](authoring.md)では、スクリプトクラスの規則やスクリプト同士の連携方法を説明しています。[イベント](events.md)には `Update`、`OnPlayerJoined`、トリガーなど、処理できるイベントの一覧があり、[スクリプトからアクセスできるもの](permissions.md)では、一部の呼び出しで例外が発生する理由を説明しています。[スクリプトのライフサイクル](runtime-lifecycle.md)では、どの処理がいつ、どのクライアントで実行されるかを確認できます。

[サンプル](/wasm/examples/)では、ここから段階を追って一通りの機能を備えたレースシステムを作ります。[トラブルシューティング](troubleshooting.md)では、初回のビルドが止まったように見える、Unity ではコンパイルできる型がビルド時にはコンパイルできない、スクリプトのコンパイルは通るのに何も起きないといった、導入時によくある問題を扱います。
