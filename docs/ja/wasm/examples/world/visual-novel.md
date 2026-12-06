---
title: ビジュアルノベル／ストーリーボード
description: 会話文を 1 文字ずつ表示し、2 つの選択肢で物語を分岐させる仕組みを備えた、ワールド向けの簡易ビジュアルノベルエンジンです。
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "5f00569b5a63"
---

ワールド内のビジュアルノベルやストーリーボードに使える、分岐付きの会話エンジンです。物語は `DialogNode` 構造体の配列として Inspector で編集し、ノードごとに話者、会話文、既定の遷移先、2 つの選択肢の文言とそれぞれの遷移先インデックスを設定します。

会話文を 1 文字ずつ表示し終えると、現在のノードに選択肢が設定されている場合は 2 つの選択肢を並べたパネルが、設定されていない場合は先に進むボタンが表示されます。会話の処理は各クライアントのシーン内で完結し、ストレージやネットワーク通信は使いません。

## シーンの設定 [#scene-setup]

ワールド内の Canvas に、以下の要素を配置します。

| 要素 | 用途 |
| --- | --- |
| `speakerLabel`（TMP） | 話者を表示します。 |
| `textLabel`（TMP） | 会話文を１文字ずつ表示します。 |
| `continuePanel` | 先へ進む（`Advance`）ボタンです（`onClick` → `OnAdvanceClicked`）。 |
| `choicePanel` | `choiceALabel`、`choiceBLabel` のラベルが付いた２つのボタンです。それぞれ `OnChoiceAClicked`、`OnChoiceBClicked` に接続します。 |

ワールドのルートに `VisualNovel` コンポーネントを追加し、`nodes[]` に会話ノードを並べて物語を組み立てます。各ノードに `speaker` と `text` を入力したうえで、選択肢を出さずに進める場合は `nextDefault`、選択肢で分岐させる場合は `choiceA`、`choiceAGoto`、`choiceB`、`choiceBGoto` を設定します。

## ノードの構造 [#shape]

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

以下は、Unity の Inspector で設定する会話ノードの例です。

```text
[0] speaker: "Narrator"  text: "You stand at a crossroads."  nextDefault: 1
[1] speaker: "Guide"     text: "Which way?"
    choiceA: "Left path"  choiceAGoto: 2
    choiceB: "Right path" choiceBGoto: 5
[2] speaker: "Narrator"  text: "You head left."  nextDefault: 3
...
```

## コードの要点 [#code-highlights]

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

`OnAdvanceClicked` が呼ばれた時点で会話文の表示が途中なら残りの文字を一度に表示し、全文が表示されていれば `nextDefault` で指定したノードに進みます。`OnChoiceAClicked` と `OnChoiceBClicked` は、それぞれの選択肢に設定された遷移先インデックスのノードに進みます。ボタンから UnityEvent 経由で呼び出せるよう、3 つのメソッドはいずれも `public` にし、`[ExternallyVisible]` を付けています。

`DialogNode` には文字列のフィールドがあるため、CCK のソースジェネレーターがシリアライズ用のコードを生成します。そのコードを同じ型の定義に組み込めるように、`partial` で宣言します。

スクリプトの実装は `examples/world/VisualNovel.cs` で確認できます。

## 実装上の注意点 [#tips-and-common-mistakes]

会話データをすべて Inspector で 1 つの `DialogNode[]` にまとめておけば、実行時にデータを解析したり、ノードごとにファイルを読み込んだりする必要がありません。こうした静的なアセットでも、実行時に `FileStorage` から読み込む場合は、ユーザーの許可が必要になり、読み込みのたびにホスト呼び出しが発生します。

文字を表示するタイミングは `Time.time` をもとに決めます。`Update` で記録済みの開始時刻 `revealStartTime` からの経過時間を求めるだけなので、処理の負荷は小さく済みます。会話文を表示する用途では、セッション中にタイミングが多少ずれても支障はありません。`StartCoroutine` は公開 API に含まれていないため、ここでは Unity のコルーチンは使えません。会話文を 1 文字ずつ表示している間は、`Substring` が毎フレーム 1 回、文字列用のメモリを確保します。この頻度なら問題ありませんが、それ以上の文字列の確保は避けます。

`currentIndex` に `[WasmSerialized]` を付けておくと、テスト時に Inspector で開始ノードを指定できます。遷移先インデックスが無効だとエラーが出ないまま同じノードに留まるため、遷移する前に `nextDefault`、`choiceAGoto`、`choiceBGoto` が有効なインデックスかどうかを `nodes.Length` と照らし合わせて確認します。
80:
81:物語をユーザーごとに分岐させる場合、ユーザー名は変わることがあるため、`Player.GetUsername()` はユーザーの識別に使いません。セーブデータをユーザーごとに管理するには、`Player.GetUserId()`（`AccessUserIdentity` 権限が必要）でユーザーを識別するか、そのままユーザーごとに保存できる `FileStorage` を使います。

## バリデーター [#validator]

[バリデーター](../../validator.mdx) では、コンテキストに **World** を選び、`VisualNovel.cs` を貼り付けます。会話の処理は各クライアントで完結するため、このスクリプトではゲームイベントを定義していません。

## 拡張例 [#extending-it]

| 拡張 | 実装方法 |
| --- | --- |
| セリフごとの音声 | `AudioClip` フィールドを `DialogNode` に追加し、`ShowNode` で再生します。 |
| 立ち絵 | `Sprite` フィールドを追加し、立ち絵用の `UnityEngine.UI.Image` に表示するスプライトを差し替えます。 |
| 進行状況の保存 | [放置ゲーム](idle.md) の保存方法を組み合わせると、最後に表示したノードをセッションをまたいで覚えておけます。 |
| フラグによる分岐 | 状態を保持する `bool[] flags` を追加し、条件に応じて `goto` で遷移先を切り替える処理を `TakeChoice` に加えます。 |
| リッチテキスト | TMP では文中にタグを書けるので、ノードのテキストに `<color>` や `<b>` を入れて、単語ごとに見た目を変えられます。 |

## ソースコード全文 [#full-source]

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

## 関連ページ [#related]

進行状況の保存を追加する場合は [ファイルストレージ](../../file-storage.md) が参考になります。コルーチンの代わりに使えるイベントは [イベント](../../events.md) で確認できます。
