---
title: 点击游戏
description: 一个在世界中运行的单人点击游戏，计数达到指定阈值时会解锁场景中的对象。
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

点击按钮会增加计数，每当计数达到你设定的阈值，对应的 `GameObject` 就会显示出来，例如底座、装饰或门。状态全部保存在本地，不经过网络同步，所以每个玩家都有自己的计数。解锁档位在 Inspector 中配置，状态放在带 `[WasmSerialized]` 的字段中，HUD 只在状态变化时更新。

## 场景配置

在世界场景中创建一个 Canvas，添加「点击」按钮（将 `onClick` 接到 `OnClicked`）和「重置」按钮（将 `onClick` 接到 `OnResetClicked`），再添加两个 `TextMeshProUGUI`，分别命名为 `countLabel` 和 `hintLabel`。

把 `Clicker` 组件挂到世界根对象上，在 Inspector 中为两个 TMP 字段赋值，再填写 `tiers[]` 数组。每个档位都引用一个要切换激活状态的 `GameObject`，并设有解锁阈值和给玩家看的标签。先把各档位的 GameObject 设为未激活，计数达到相应阈值时，脚本就会激活它们。

## 代码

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

源文件是 `examples/world/Clicker.cs`。

`Tier` 是标注了 `[Serializable]` 的结构体，包含一个 `GameObject` 和一个 `string`，CCK 的源代码生成器会为它生成序列化代码。把这类嵌套类型声明为 `partial`，生成的代码才能成为同一类型的一部分。

## 实用技巧与常见错误

保留 `count` 上的 `[WasmSerialized]`，这样在 Inspector 中设置的初始值就能带入运行时。直接在 Inspector 里配置档位，拖放对象即可完成赋值，无需在运行时用代码创建这些条目。

只在档位变化时修改场景。每次点击时遍历档位数组的开销很小，这段代码完全在模块里运行。调用 `SetActive` 前会比较 `newUnlocked` 和 `unlockedIndex`，只有两者不同时才执行一轮 `SetActive(...)`。也无需每次点击都创建 `StringBuilder`。每个事件做一次字符串插值就够了，即使每秒点击数千次，开销也在预算内。

如果你要保存进度，可以参考[放置游戏](idle.md)，在重置、解锁或短暂无操作时把 `count` 写入 `FileStorage`，避免每次点击都写入。只有做多人模式时才需要考虑通过网络同步计数。点击游戏通常只记录个人进度，而网络同步还需要处理所有权。

## 验证器

将 `Clicker.cs` 粘贴到[验证器](../../validator.mdx)中，选择 **World** 上下文。脚本没有用到世界专用接口，所以也可以在道具中运行。

## 扩展玩法

如果你想让计数随时间自动增加，可以接着看[放置游戏](idle.md)。要给升级增加花费，可在解锁时从 `count` 中扣除相应数值，在重置时返还。要添加声音反馈，可以创建一个带 `AudioSource` 的子对象，在 `OnClicked` 中播放音频片段（`AudioSource.Play()` 已绑定）。

## 完整源码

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
