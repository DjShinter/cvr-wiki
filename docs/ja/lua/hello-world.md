---
title: "Lua で Hello World"
description: "ChilloutVR のプロップから「Hello, world!」と出力する Lua スクリプトを書きながら、基本用語を学びます。"
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

最初に、スポーン時に「Hello, world!」と出力するキューブを作ります。キューブに `CVRLuaClientBehaviour` を追加し、`Start()` で `print("Hello, world!")` を呼び出す CVR Lua Script を割り当てて、プロップとしてアップロードします。手順の中で、必要な Lua の用語も説明します。

## コンポーネント

`CVRLuaClientBehaviour` は、スクリプトを保持して実行するコンポーネントです。

1. Unity Editor で *GameObject* > *3D Object* > *Cube* を選択し、キューブを作成してください。
2. キューブを選択してください。
3. Inspector の下部にある *Add Component* を押し、`cvrlua` で検索して *CVR Lua Client Behaviour* を選択してください。

## スクリプト

1. `Lua/Hello World` など、スクリプトを置くフォルダーを作成してください。必須ではありませんが、ファイルを整理しやすくなります。
2. フォルダーを右クリックし、*Create* > *CVR Lua Script* を選択してください。
3. ファイル名を `helloworld.lua` にし、コンポーネントのスクリプト欄に割り当ててください。
4. VSCode でプロジェクトフォルダー（`Assets` の親フォルダー）を開き、`helloworld.lua` を開いてください。VSCode の設定が済んでいなければ、[Lua のセットアップ](/lua/getting-started/)を参照してください。

## テンプレートの内容

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

テンプレートには、すでに Lua の*関数*と*コメント*が書かれています。

*関数*はキーワード `function` と関数名で始まります。名前には空白を使えず、先頭を数字にすることもできません。名前に続く括弧の中に 0 個以上の*引数*を書き、そのあとに実行する*文*を並べ、最後を `end` で閉じます。引数には*数値*、*文字列*（テキスト）、*テーブル*（リストやキーと値の組み合わせ）など、さまざまな型の値を渡せます。関数から値を*返す*こともできます。

ハイフン 2 つ（`--`）で*コメント*が始まります。インタープリターはコメントを無視するため、コードを読む人に向けた説明を書くのに使います。

Unity の `MonoBehaviour` と同じように、Lua の Behaviour は、CVR がアバター、プロップ、ワールド内のオブジェクトをインスタンス化したときに動き始め、そのオブジェクトが破棄されるまで存在します。CVR はスクリプトの開始時に `Start()` を一度呼び出し、コンポーネントが有効な間は毎フレーム `Update()` を呼び出します。CVR が呼び出せる関数は、[イベント](/lua/api/events/)を参照してください。

## メッセージを出力する

`Start()` の中で `print` を呼び出してください。

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print` は組み込み関数です。CVR では、メッセージをゲームログとゲーム内のスクリプトコンソールに出力します。

引数が文字列リテラル 1 個だけなら、Lua では括弧を省略できます。`print "Hello, world!"` と書いても同じ動作になります。このように簡単に書ける構文を*糖衣構文*と呼びます。

引数とパラメーターの対応は、渡す*順番*で決まります。最初に渡した値が 1 番目のパラメーターに、次の値が 2 番目のパラメーターに入ります。

## アップロードする

キューブに `CVRSpawnable` を追加し、プロップとしてアップロードしてください。ゲーム内でスポーンすると、ゲームログとスクリプトコンソールに「Hello, world!」と表示されます。
