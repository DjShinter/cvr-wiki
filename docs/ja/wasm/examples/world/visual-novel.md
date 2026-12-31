---
title: ビジュアルノベル／ストーリーボード
description: 会話文を 1 文字ずつ表示し、2 つの選択肢で物語を分岐させるワールド向けの小規模なビジュアルノベルエンジンです。
tags: [wasm, examples, world, game, visual-novel]
source: docs/examples/world/VisualNovel.cs
sourceHash: "31eecae3d807"
---

ワールド内でビジュアルノベルやストーリーボードを作るときに使える、分岐付きの会話エンジンです。物語は `DialogNode` 構造体の配列として Inspector で編集します。ノードごとに話者、会話文、既定の遷移先、2 つの選択肢の文言と遷移先インデックスを設定します。スクリプトは会話文を 1 文字ずつ表示し、現在のノードに選択肢があるかどうかに応じて、先に進むボタンまたは 2 つの選択肢を並べたパネルを表示します。ストレージやネットワーク通信を使わず、各クライアントのシーン内で処理が完結するため、プレイヤーはそれぞれのペースで物語を読み進められます。ワールド向けのサンプルですが、ワールド専用の API は使っていないため、プロップでも動作します。

## シーンの設定 [#scene-setup]

ワールド内の Canvas に次の要素を配置します。

| 要素 | 用途 |
| --- | --- |
| `speakerLabel`（TMP） | 話者を表示します。 |
| `textLabel`（TMP） | 会話文を少しずつ表示します。 |
| `continuePanel` | 先に進むための `Advance` ボタンです（`onClick` → `OnAdvanceClicked`）。 |
| `choicePanel` | ラベルに `choiceALabel`、`choiceBLabel` を使う 2 つのボタンです。それぞれ `OnChoiceAClicked` と `OnChoiceBClicked` に接続します。 |

各ボタンの On Click () にイベントの呼び出し先を設定します。ワールド内のゲームオブジェクト に `VisualNovel` コンポーネントを追加し、ラベルとパネルをドラッグして割り当て、`Nodes` 配列で物語を組み立てます。各要素に `speaker` と `text` を設定し、一本道で進める場合は `nextDefault`、選択肢で分岐させる場合は `choiceA`、`choiceAGoto`、`choiceB`、`choiceBGoto` を設定します。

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

Unity の Inspector で設定する会話ノードの例です。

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

`OnAdvanceClicked` は、会話文の表示が途中なら全文を一度に表示し、表示が完了していれば `nextDefault` のノードに進みます。`OnChoiceAClicked` と `OnChoiceBClicked` は、それぞれ設定された遷移先インデックスのノードに移ります。ボタンから UnityEvent 経由で呼び出されるため、3 つのメソッドはいずれも `public` で、`[ExternallyVisible]` が付いています。

CCK は `DialogNode` の Inspector の設定値を保存するコードを生成するため、コンポーネント本体と同様に `partial` で宣言します。`partial` がなくてもスクリプトはコンパイルできますが、この構造体の保存用コードが生成されません。`Nodes` に要素を 1 つでも追加すると、Inspector の設定値を保存する際に `InvalidCastException` が発生し、CCK のビルドが止まります。

[/assets/examples/world/VisualNovel.cs](/assets/examples/world/VisualNovel.cs) からもダウンロードできます。

## 実装上の注意点 [#tips-and-common-mistakes]

会話データはすべて Inspector で 1 つの `DialogNode[]` にまとめます。実行時の解析やノードごとのファイル読み込みが不要になります。静的なアセットにすぎない会話データでも、実行時に `FileStorage` から読み込む場合は、プレイヤーの許可とノードごとのファイル読み込みが必要になります。

文字の表示は `Update` で `Time.time` と記録済みの `revealStartTime` の差を使って進めます。この計算は負荷が小さく、セッション中にタイミングが多少ずれても会話文の表示速度には支障がありません。スクリプトから `StartCoroutine` を呼び出すことはできないため、ここでは Unity のコルーチンは使えません。文字を少しずつ表示している間は、`Substring` が毎フレーム 1 回メモリを割り当てます。この程度なら問題ありませんが、これ以上の文字列用のメモリ割り当ては避けます。

テスト時に Inspector で開始ノードを指定するには、`currentIndex` に `[SerializeField]` を付けて宣言します。このサンプルでは `[WasmSerialized]` が付いており、Unity の Inspector には表示されないため、物語は常にノード 0 から始まります。無効なインデックスでは何も起きず、エラーも表示されないので、遷移する前に `nextDefault`、`choiceAGoto`、`choiceBGoto` が `nodes.Length` の範囲内にあるか確認します。

ユーザーごとに物語を分岐させる場合、`Player.GetUsername()` は変わり得る識別情報なので使いません。ユーザーごとのセーブには `Player.GetUserId()`（`AccessUserIdentity` 権限が必要）を使うか、もともとユーザー単位で保存される `FileStorage` を使います。

## 動作確認 [#test-it]

CCK のビルダーで Build & Test を実行します。最初のノードの会話文が 1 文字ずつ表示されます。先に進むボタンを 1 回押すと全文が表示され、もう 1 回押すと次のノードに進みます。選択肢のあるノードでは 2 つのボタンが表示され、それぞれの遷移先に進めます。ボタンを押しても何も起きない場合は、遷移先インデックスが配列の範囲内にあるか確認します。

## バリデーター [#validator]

`VisualNovel.cs` を [バリデーター](../../validator.mdx) に貼り付け、コンテキストに **World** を選びます。会話の処理は各クライアントで完結するため、このスクリプトにはゲームイベントの定義がありません。

## 拡張例 [#extending-it]

| 拡張 | 実装方法 |
| --- | --- |
| セリフごとの音声 | `DialogNode` に `AudioClip` フィールドを追加し、`ShowNode` で再生します。 |
| 立ち絵 | `Sprite` フィールドを追加し、立ち絵専用の `UnityEngine.UI.Image` に表示する画像を切り替えます。 |
| 進行状況の保存 | [放置ゲーム](idle.md) の保存方式を組み合わせると、最後に表示したノードをセッションをまたいで記憶できます。 |
| フラグによる分岐 | 状態を保持する `bool[] flags` を追加し、条件に応じて遷移先を選ぶ `goto` の処理を `TakeChoice` に加えます。 |
| リッチテキスト | TMP は文中のタグに対応しているので、ノードの会話文に `<color>` や `<b>` を埋め込んで、単語ごとに装飾できます。 |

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
