---
title: クリッカーゲーム
description: カウントがしきい値に達するとシーン内のオブジェクトが解放される、ワールド向けの 1 人用クリッカーゲームです。
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

ワールド向けの 1 人用クリッカーゲームです。ボタンを押すたびにカウントが増え、設定したしきい値に達すると、台座や装飾、扉など、対応する `GameObject` が表示されます。ネットワーク通信を使わずにすべての状態をローカルで管理するため、カウントはプレイヤーごとに独立しています。解放段階の一覧は Inspector で設定し、スクリプトの状態をフィールドに保持します。HUD は状態が変化したときだけ更新します。ワールド専用の機能を使っていないため、プロップでも動作します。

## シーンの設定 [#scene-setup]

1. ワールド空間に Canvas を作成し、Click と Reset の 2 つのボタンと、カウントとヒントを表示する `TextMeshProUGUI` を 2 つ用意します。
2. ワールド内のゲームオブジェクトに `Clicker` コンポーネントを追加し、2 つのラベルを `Count Label` と `Hint Label` にドラッグします。
3. Click ボタンの On Click () に `OnClicked`、Reset ボタンのイベントに `OnResetClicked` を設定します。
4. `Tiers` の配列を設定します。解放段階ごとに `Threshold`（しきい値）、表示するゲームオブジェクトの `Unlock`、ヒントの文言となる `Label` を指定します。
5. 各段階で解放するゲームオブジェクトを非アクティブにします。カウントがしきい値に達するとスクリプトが対応するオブジェクトをアクティブにします。

## コード [#code]

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

[/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs) からもダウンロードできます。

`Tier` は `[Serializable]` の付いた構造体で、Inspector で設定した値を保存するコードが CCK によって生成されます。このような入れ子の型もビヘイビアーと同様に `partial` を付けて宣言します。`partial` がなくてもスクリプトはコンパイルできますが、構造体用の保存処理が生成されないため、`Tiers` に要素を 1 つでも設定すると、CCK のビルド時に Inspector の値を保存する段階で `InvalidCastException` が発生してビルドが止まります。

## 実装の要点と注意点 [#tips-and-common-mistakes]

`count` は読み込みのたびに `0` から始まります。Unity は `[WasmSerialized]` を付けた非公開フィールドを表示しないため、Inspector で初期カウントを指定したい場合は `[SerializeField] private int count;` と宣言します。解放段階の一覧を用意する利点はドラッグ＆ドロップで設定できることなので、実行時にコードで組み立てず、Inspector で設定します。

シーンを更新するのは解放段階が変わったときだけです。クリックのたびに配列を走査しても負荷は小さく、`SetActive` の呼び出しは `newUnlocked` と `unlockedIndex` が異なる場合だけなので、毎クリックではなく解放段階の遷移ごとに 1 回の `SetActive(...)` で済みます。クリックのたびに `StringBuilder` を用意する必要もありません。イベントごとに 1 回の文字列補間で十分で、毎秒数千回のクリックにも対応できます。

進行状況を保存する場合、クリックごとに `count` を `FileStorage` に書き込むのは避けます。[放置ゲーム](idle.md)と同様に、リセット時、解放時、または短い無操作時間をタイマーで検出したときに保存します。マルチプレイヤーモードがなければ、カウントをネットワーク同期する必要はありません。クリッカーゲームは通常プレイヤーごとに進行するもので、ネットワーク同期を取り入れると更新権限の問題も生じます。

## 動作確認 [#test-it]

CCK のビルダーで Build & Test を実行します。最初のしきい値を超えるまでクリックし、最初の解放段階のオブジェクトが表示され、ヒントが次の解放段階に切り替わることを確認します。Reset を押すとすべて再び非表示になります。保存処理がないため、読み込むたびにカウントはゼロから始まります。

## バリデーターでの検証 [#validator]

[バリデーター](../../validator.mdx)に `Clicker.cs` を貼り付け、コンテキストに **World** を選択します。ワールド専用の機能を使っていないので、プロップでも実行できます。

## 拡張例 [#extending-it]

時間経過でカウントを加算する自動クリックは、[放置ゲーム](idle.md)への発展につながります。アップグレードにコストを設ける場合は、アップグレードが解放されたときに `count` からコストを差し引き、リセット時にその分を戻します。操作に音を付ける場合は、子オブジェクトに `AudioSource` を追加し、`OnClicked` でクリップを再生します（`AudioSource.Play()` を利用できます）。

## ソースコード全文 [#full-source]

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
