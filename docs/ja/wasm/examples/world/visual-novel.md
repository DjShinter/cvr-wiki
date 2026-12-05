---
title: ビジュアルノベル／ストーリーボード
description: 会話を１文字ずつ表示し、２つの選択肢で話を分岐させる、ワールド向けの小さなビジュアルノベルエンジンです。
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

ワールド内でビジュアルノベルやストーリーボードを作るときに使える、小さな会話エンジンです。物語は Inspector で編集する `DialogNode` 構造体の配列で組み立てます。各ノードには話者、会話文、通常の遷移先ノード、２つの選択肢の文言とそれぞれの遷移先インデックスを設定できます。スクリプトは会話文を１文字ずつ表示し終えると、現在のノードに選択肢がある場合は２択パネルを、なければ先に進むボタンを表示します。処理はすべてシーン内でローカルに完結し、ストレージやネットワーク通信は使いません。

## シーンの設定

ワールド内に Canvas を作成し、次の要素を用意してください。

| 要素 | 用途 |
| --- | --- |
| `speakerLabel`（TMP） | 話者を表示します。 |
| `textLabel`（TMP） | 会話文を１文字ずつ表示します。 |
| `continuePanel` | 先へ進む（`Advance`）ボタンです（`onClick` → `OnAdvanceClicked`）。 |
| `choicePanel` | `choiceALabel`、`choiceBLabel` のラベルが付いた２つのボタンです。それぞれ `OnChoiceAClicked`、`OnChoiceBClicked` に接続します。 |

ワールドのルートに `VisualNovel` コンポーネントを追加し、`nodes[]` 配列に物語を組み立ててください。各エントリーの `speaker` と `text` を入力し、一本道で進む場合は `nextDefault`、分岐させる場合は `choiceA`、`choiceAGoto`、`choiceB`、`choiceBGoto` を設定します。

## ノードの構造

```csharp
[Serializable]
public partial struct DialogNode
{
    public string speaker;
    public string text;
    public int    nextDefault;
    public string choiceA;
    public int    choiceAGoto;
    public string choiceB;
    public int    choiceBGoto;
}
```

Unity の Inspector には、次のようにノードを入力します。

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## コードの要点

```csharp
void Update()
{
    if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
    string full = nodes[currentIndex].text ?? "";
    float t = Time.time - revealStartTime;
    int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
    textLabel.text = full.Substring(0, chars);
    if (chars >= full.Length) EndReveal();
}
```

`OnAdvanceClicked` は、文字を表示している途中なら残りを一度に表示し、全文が表示済みなら `nextDefault` に進みます。`OnChoiceAClicked` と `OnChoiceBClicked` は、それぞれ指定されたインデックスのノードに移動します。ボタンから UnityEvent 経由で呼び出すため、３つとも `public` で、`[ExternallyVisible]` が付いています。

`DialogNode` は文字列を保持するため、CCK のソースジェネレーターがシリアライズ用のコードを生成します。生成されたコードを組み込めるよう、`partial` として宣言してください。

ソースコードは `examples/world/VisualNovel.cs` です。

## ヒントとよくあるミス

会話はすべて、Inspector で１つの `DialogNode[]` にまとめて設定してください。こうすれば、実行時に会話データを解析したり、ノードごとにファイルを読み込んだりせずに済みます。静的なアセットを実行時に `FileStorage` から読み込むと、ユーザーの許可が必要になり、読み込みごとにホスト呼び出しが発生します。

文字を表示するタイミングには `Time.time` を使います。`Update` で、記録済みの `revealStartTime` からの経過時間を求めます。処理は軽く、セッション中に多少ずれても会話の表示速度には問題ありません。`StartCoroutine` はバインドされていないので、ここでは Unity のコルーチンを使えません。文字を表示している間は、`Substring` が毎フレーム１回、文字列を確保します。この程度なら問題ありませんが、追加の文字列の確保は避けてください。

`currentIndex` に `[WasmSerialized]` を付けると、テスト時に Inspector で開始ノードを指定できます。無効なインデックスを指定するとエラーが出ずに何も起きないので、移動前に `nextDefault`、`choiceAGoto`、`choiceBGoto` が `nodes.Length` の範囲内か確認してください。

ユーザーごとに話を分岐させる場合、ユーザー名は変わるので `Player.GetUsername()` を識別に使わないでください。セーブデータをユーザーごとに管理するには `Player.GetUserId()`（`AccessUserIdentity` 権限が必要）を使うか、そのままユーザーごとに保存できる `FileStorage` を使ってください。

## バリデーター

[バリデーター](../../validator.mdx) に `VisualNovel.cs` を貼り付け、**World** コンテキストを選択してください。会話の処理はローカルで完結するので、このスクリプトはゲームイベントを定義しません。

## 応用

| 拡張 | 実装方法 |
| --- | --- |
| セリフごとの音声 | `AudioClip` フィールドを `DialogNode` に追加し、`ShowNode` で再生します。 |
| 立ち絵 | `Sprite` フィールドを追加し、立ち絵用の `UnityEngine.UI.Image` に表示するスプライトを差し替えます。 |
| 進行状況の保存 | [放置ゲーム](idle.md) の保存方法を組み合わせると、最後に表示したノードをセッションをまたいで覚えておけます。 |
| フラグによる分岐 | 状態を保持する `bool[] flags` を追加し、条件に応じて `goto` で遷移先を切り替える処理を `TakeChoice` に加えます。 |
| リッチテキスト | TMP では文中にタグを書けるので、ノードのテキストに `<color>` や `<b>` を入れて、単語ごとに見た目を変えられます。 |

## ソースコード全文

```csharp
using System;
using UnityEngine;
using TMPro;
using WasmScripting;

public partial class VisualNovel : WasmBehaviour
{
    [Serializable]
    public partial struct DialogNode
    {
        public string speaker;
        public string text;
        public int    nextDefault;
        public string choiceA;
        public int    choiceAGoto;
        public string choiceB;
        public int    choiceBGoto;
    }

    public DialogNode[] nodes;
    public TextMeshProUGUI speakerLabel;
    public TextMeshProUGUI textLabel;
    public TextMeshProUGUI choiceALabel;
    public TextMeshProUGUI choiceBLabel;
    public GameObject choicePanel;
    public GameObject continuePanel;

    public float charsPerSecond = 40f;

    [WasmSerialized] private int currentIndex;
    [WasmSerialized] private float revealStartTime;
    [WasmSerialized] private bool revealed;

    void Start()
    {
        if (nodes == null || nodes.Length == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, nodes.Length - 1);
        ShowNode(currentIndex);
    }

    void Update()
    {
        if (revealed || nodes == null || nodes.Length == 0 || textLabel == null) return;
        string full = nodes[currentIndex].text ?? "";
        float t = Time.time - revealStartTime;
        int chars = Mathf.Clamp(Mathf.FloorToInt(t * charsPerSecond), 0, full.Length);
        textLabel.text = full.Substring(0, chars);
        if (chars >= full.Length) EndReveal();
    }

    [ExternallyVisible]
    public void OnAdvanceClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        if (!revealed)
        {
            if (textLabel != null) textLabel.text = nodes[currentIndex].text;
            EndReveal();
            return;
        }
        int next = nodes[currentIndex].nextDefault;
        if (next < 0 || next >= nodes.Length) return;
        ShowNode(next);
    }

    [ExternallyVisible]
    public void OnChoiceAClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceAGoto);
    }

    [ExternallyVisible]
    public void OnChoiceBClicked()
    {
        if (nodes == null || nodes.Length == 0) return;
        TakeChoice(nodes[currentIndex].choiceBGoto);
    }

    private void TakeChoice(int goTo)
    {
        if (nodes == null || goTo < 0 || goTo >= nodes.Length) return;
        ShowNode(goTo);
    }

    private void ShowNode(int idx)
    {
        currentIndex = idx;
        revealed = false;
        revealStartTime = Time.time;

        DialogNode n = nodes[idx];
        if (speakerLabel != null) speakerLabel.text = n.speaker ?? "";
        if (textLabel != null) textLabel.text = "";

        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(false);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);

        if (choiceALabel != null) choiceALabel.text = n.choiceA ?? "";
        if (choiceBLabel != null) choiceBLabel.text = n.choiceB ?? "";
    }

    private void EndReveal()
    {
        revealed = true;
        DialogNode n = nodes[currentIndex];
        bool hasChoices = !string.IsNullOrEmpty(n.choiceA) || !string.IsNullOrEmpty(n.choiceB);
        if (choicePanel != null) choicePanel.SetActive(hasChoices);
        if (continuePanel != null) continuePanel.SetActive(!hasChoices);
    }
}
```

## 関連ページ

進行状況を保存する場合は [ファイルストレージ](../../file-storage.md) を参照してください。コルーチンの代わりに使えるイベントは [イベント](../../events.md) に載っています。
