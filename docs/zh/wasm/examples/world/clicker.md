---
title: 点击游戏
description: 适用于世界的单人点击游戏。玩家点击按钮累积计数，达到设定的阈值即可解锁场景对象。
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

玩家每点击一次按钮，计数就会增加，达到预设阈值时便会显示对应的 `GameObject`，例如底座、装饰物或门。游戏状态只在本地维护，无需网络通信，因此每名玩家的计数都独立累积。解锁档位在 Inspector 中配置，游戏状态保存在带 `[WasmSerialized]` 特性的字段中，HUD 则只在状态变化时更新。

## 场景配置 [#scene-setup]

在世界场景中创建 Canvas，添加「点击」和「重置」两个按钮，将前者的 `onClick` 绑定到 `OnClicked`，后者的 `onClick` 绑定到 `OnResetClicked`。再添加两个 `TextMeshProUGUI`，分别命名为 `countLabel` 和 `hintLabel`。

将 `Clicker` 组件添加到世界根对象，在 Inspector 中绑定两个 TMP 文本组件并填写 `tiers[]` 数组。每个档位都要指定一个用于切换激活状态的 `GameObject`、解锁阈值和显示给玩家的标签。将各档位对应的对象预先设为未激活状态，脚本会在计数达到相应阈值时将其激活。

## 核心代码 [#code]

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

示例代码取自 `examples/world/Clicker.cs`。

`Tier` 是带有 `[Serializable]` 特性的结构体，其中包含一个 `GameObject` 和一个 `string`，由 CCK 的源代码生成器为其生成序列化代码。此类嵌套类型须声明为 `partial`，生成的代码才能与原有定义合并。

## 实现要点与常见错误 [#tips-and-common-mistakes]

为 `count` 保留 `[WasmSerialized]` 特性，使运行时能采用 Inspector 中配置的初始值。档位表的用途就是在 Inspector 中拖放对象来配置档位，无需在运行时用代码创建各条目。

场景只需在档位切换时更新。每次点击后遍历档位数组的代码都在模块内运行，开销很小，而 `SetActive` 只在 `newUnlocked` 与 `unlockedIndex` 不同时调用，因此每次档位切换只会执行一轮 `SetActive(...)`，不必在每次点击时都更新对象。每次点击也无需新建 `StringBuilder`，每个事件做一次字符串插值即可，即使每秒点击数千次，开销也在预算内。

如需持久化保存进度，可参考[放置游戏](idle.md)，只在重置、解锁或短暂空闲后将 `count` 写入 `FileStorage`，无需每次点击都写。点击游戏通常只记录个人进度，因此应仅在多人模式下同步计数，网络同步还会带来所有权处理问题。

## 脚本验证 [#validator]

将 `Clicker.cs` 粘贴到[脚本验证器](../../validator.mdx)中，并选择 **World** 上下文。脚本未调用仅限世界的接口，因此也能在道具中运行。

## 玩法扩展 [#extending-it]

加入随时间自动增加计数的功能，就可在此基础上做成[放置游戏](idle.md)。如果升级需要消耗计数，可以在解锁时从 `count` 中扣除费用，并在重置时返还。要添加音效反馈，可创建带 `AudioSource` 的子对象，再在 `OnClicked` 中播放音频片段（`AudioSource.Play()` 已提供绑定）。

## 完整源码 [#full-source]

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
