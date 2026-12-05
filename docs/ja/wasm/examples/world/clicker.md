---
title: クリッカーゲーム
description: カウントがしきい値に達するとシーン内のオブジェクトが解放される、ワールド向けの１人用クリッカーゲームです。
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

ボタンを押すとカウントが増え、設定したしきい値に達するたびに、対応する `GameObject`（台座、飾り、扉など）が表示されます。状態はすべてローカルで管理し、ネットワーク通信を使わないので、カウントはプレイヤーごとに独立しています。解放段階の一覧は Inspector で設定し、状態は `[WasmSerialized]` フィールドに保持します。HUD は状態が変わったときだけ更新します。

## シーンの設定

ワールド内に Canvas を作り、「Click」ボタン（`onClick` → `OnClicked`）と「Reset」ボタン（`onClick` → `OnResetClicked`）を置いてください。さらに、`countLabel` と `hintLabel` という名前の `TextMeshProUGUI` を１つずつ用意します。

ワールドのルートに `Clicker` コンポーネントを追加し、２つの TMP を対応するフィールドに割り当て、Inspector で `tiers[]` 配列を設定してください。各解放段階には、表示を切り替える `GameObject`、しきい値、プレイヤーに表示するラベルを設定します。各段階の GameObject は初期状態で非アクティブにしてください。カウントがそれぞれのしきい値に達すると、スクリプトが有効にします。

## コード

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

ソースファイルは `examples/world/Clicker.cs` です。

`Tier` は `GameObject` と `string` を持つ `[Serializable]` な構造体なので、CCK のソースジェネレーターがシリアライズ用のコードを生成します。このような入れ子の型には `partial` を付け、生成された定義と結合できるようにしてください。

## ヒントとよくあるミス

Inspector で設定した初期値を実行時に使えるよう、`count` には `[WasmSerialized]` を付けてください。解放段階の一覧は Inspector で設定してください。実行時のコードで組み立てると、ドラッグ＆ドロップで設定できるという一覧の利点がなくなります。

シーンを書き換えるのは解放段階が変わったときだけにしてください。クリックのたびに配列を走査しても、ゲスト側だけで済む軽い処理です。`SetActive` を呼ぶのは `newUnlocked` が `unlockedIndex` と異なるときだけなので、`SetActive(...)` の呼び出しはクリックごとではなく、解放段階が変わるたびに１回です。クリックのたびに `StringBuilder` を用意する必要もありません。イベントごとに１回の文字列補間なら、１秒間に数千回クリックされても処理できます。

進行状況を保存する場合は、クリックのたびに `count` を `FileStorage` に書き込まないでください。[放置ゲーム](idle.md) のように、リセット時、解放時、または短い無操作時間のあとに保存してください。マルチプレイヤーモードがないなら、カウントをネットワークで同期する必要もありません。クリッカーゲームでは通常、進行状況はプレイヤーごとに管理します。同期すると、誰が状態を更新できるかも管理する必要が出てきます。

## バリデーター

[バリデーター](../../validator.mdx) に `Clicker.cs` を貼り付け、**World** コンテキストを選択してください。ワールド専用の機能は使っていないので、プロップでも実行できます。

## 応用

時間経過でカウントを増やす自動クリックを加えると、[放置ゲーム](idle.md)につながります。アップグレードにコストを設ける場合は、解放時に `count` からコストを差し引き、リセット時に返してください。操作に音を付けるなら、子に `AudioSource` を追加し、`OnClicked` でオーディオクリップを再生してください（`AudioSource.Play()` はバインドされています）。

## ソースコード全文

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
