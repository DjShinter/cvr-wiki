---
title: クリッカーゲーム
description: ボタンを押してカウントを増やし、しきい値に達するたびにシーン内のオブジェクトを解放する、ワールド向けの 1 人用クリッカーゲームです。
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

ボタンを押してカウントを増やすと、設定したしきい値に達するたびに、台座や飾り、扉など、対応する `GameObject` が表示されます。ネットワーク通信は使わず、状態をすべてローカルで管理するため、各プレイヤーは個別にカウントを進めます。解放段階の一覧は Inspector で設定し、進行中の状態は `[WasmSerialized]` フィールドに保持します。HUD を更新するのは、状態が変わったときだけです。

## シーンの設定 [#scene-setup]

ワールド内に Canvas を作成し、Click ボタン（`onClick` → `OnClicked`）と Reset ボタン（`onClick` → `OnResetClicked`）を配置します。同じ Canvas に、`countLabel` と `hintLabel` の 2 つの `TextMeshProUGUI` も用意します。

ワールドのルートに `Clicker` コンポーネントを追加し、2 つの TMP を対応するフィールドに割り当てます。Inspector の `tiers[]` 配列では、解放段階ごとに、表示を切り替える `GameObject` としきい値、プレイヤーに表示するラベルを指定します。各段階のゲームオブジェクトは初期状態では非アクティブにしておきます。カウントがしきい値に達すると、スクリプトが対応するオブジェクトをアクティブにします。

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

このコードはソースファイル `examples/world/Clicker.cs` の抜粋です。

`Tier` は `GameObject` と `string` のフィールドを持ち、`[Serializable]` を付けた構造体なので、CCK のソースジェネレーターがシリアライズ用のコードを生成します。このような入れ子の型は `partial` で宣言し、生成された定義と結合できるようにします。

## 実装の要点と注意点 [#tips-and-common-mistakes]

Inspector で設定した初期値を実行時に引き継げるよう、`count` には `[WasmSerialized]` を付けます。解放段階の一覧を設ける利点は、Inspector でドラッグ＆ドロップして設定できることです。一覧を実行時にコードで組み立てると、この利点が失われます。

クリックでシーンを更新するのは、解放段階が変わったときだけです。解放段階の配列はクリックのたびに走査してもゲスト側で済む軽い処理です。`SetActive` を実行する条件は `newUnlocked` と `unlockedIndex` が異なることなので、`SetActive(...)` によるシーンの更新は段階が変わるたびに 1 回にまとめられます。クリックのたびに `StringBuilder` を用意する必要もありません。イベントごとに 1 回の文字列補間で十分で、毎秒数千回のクリックにも対応できます。

進行状況を保存する場合、`count` を `FileStorage` に書き込むのは、[放置ゲーム](idle.md)と同様に、リセット時、解放時、またはタイマーで短い無操作時間を検出したときに限ります。クリッカーゲームの進行状況は通常、プレイヤーごとに管理するため、カウントのネットワーク同期はマルチプレイヤーモードがある場合に限ります。同期を導入すると、誰に更新権限を持たせるかも管理する必要があります。

## バリデーターでの検証 [#validator]

[バリデーター](../../validator.mdx)に `Clicker.cs` を貼り付け、コンテキストに **World** を選択します。ワールド専用の機能を使っていないため、このスクリプトはプロップでも実行できます。

## 拡張例 [#extending-it]

時間とともにカウントが増える自動クリックを加えると、[放置ゲーム](idle.md)に発展させられます。アップグレードにコストを設ける場合は、解放時に `count` から差し引き、リセット時に差し引いた分を戻します。クリックに音を付ける場合は、子オブジェクトに `AudioSource` を追加し、`OnClicked` でオーディオクリップを再生します。`AudioSource.Play()` にはバインディングがあります。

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
