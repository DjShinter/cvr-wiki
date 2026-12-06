---
title: "最初の Lua スクリプト（Hello World）"
description: "ChilloutVR のプロップから「Hello, world!」を出力するスクリプトを作りながら、Lua の基本用語を確認します。"
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

最初のサンプルでは、スポーンすると「Hello, world!」と出力するキューブを作ります。キューブに `CVRLuaClientBehaviour` を追加し、`Start()` の中で `print("Hello, world!")` を呼び出す新しい CVR Lua Script を割り当てたら、キューブをプロップとしてアップロードします。Lua の基本用語も、作成手順に沿って説明します。

## コンポーネントの追加 [#the-component]

`CVRLuaClientBehaviour` は、割り当てられたスクリプトを実行するコンポーネントです。

1. Unity エディターで *GameObject* > *3D Object* > *Cube* を選択して、キューブを作成します。
2. 作成したキューブを選択します。
3. Inspector の下部にある *Add Component* をクリックし、`cvrlua` で検索して *CVR Lua Client Behaviour* を選択します。

## スクリプトの作成と割り当て [#the-script]

1. スクリプトの整理用に、必要に応じて `Lua/Hello World` などのフォルダーを作成します。
2. スクリプトの保存先となるフォルダーを右クリックし、*Create* > *CVR Lua Script* を選択します。
3. 作成したファイルに `helloworld.lua` と名前を付け、コンポーネントのスクリプトを指定する欄に割り当てます。
4. VSCode でプロジェクトフォルダー（`Assets` の親フォルダー）を開き、その中の `helloworld.lua` を開きます。VSCode の設定が済んでいない場合は、[Lua の初期設定](/lua/getting-started/)の手順で設定できます。

## テンプレートの内容 [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

このテンプレートには、Lua の関数とコメントがあらかじめ含まれています。

*関数*はキーワード `function` に続けて名前を書きます。名前に空白は使えず、数字から始めることもできません。名前の後の括弧には 0 個以上の*引数*を指定し、その後に実行する*文*を並べて、最後を `end` で閉じます。引数には*数値*、*文字列*（テキスト）、*テーブル*（リストやキーと値の組み合わせを表す構造）など、さまざまな型の値を渡せるほか、関数から値を*返す*こともできます。

ハイフンを 2 つ続けて書くと（`--`）、そこから*コメント*になります。インタープリターはコメントを実行時に読み飛ばすので、コードを読む人に向けた説明に使います。

Unity の `MonoBehaviour` と同様に、Lua スクリプトを実行するコンポーネントも、CVR がアバター、プロップ、ワールド内のオブジェクトをインスタンス化したときに動き始め、そのオブジェクトが破棄されるまで存続します。CVR はスクリプトの開始時に `Start()` を一度だけ呼び出し、その後はコンポーネントが有効な間、毎フレーム `Update()` を呼び出します。CVR が呼び出せる関数は、[イベント](/lua/api/events/)にまとめています。

## メッセージの出力 [#print-the-message]

`Start()` の中に `print` の呼び出しを追加します。

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Lua の組み込み関数である `print` は、CVR ではゲームログとゲーム内のスクリプトコンソールにメッセージを出力します。

Lua では、引数が文字列リテラル 1 つだけの場合に括弧を省略できるため、`print "Hello, world!"` と書いても同じ呼び出しになります。このように、同じ処理を簡潔に書ける構文を*糖衣構文*と呼びます。

どのパラメーターにどの値が入るかは、引数を渡す*順番*で決まります。最初の値は 1 番目のパラメーターに、次の値は 2 番目に入り、それ以降も同じように対応します。

## プロップのアップロード [#upload]

キューブに `CVRSpawnable` を追加して、プロップとしてアップロードします。ゲーム内でプロップをスポーンすると、ゲームログとスクリプトコンソールに「Hello, world!」と表示されます。
