---
title: 点击游戏
description: 适用于世界的单人点击游戏，计数达到设定阈值时解锁场景对象。
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

这是适用于世界的单人点击游戏。每次按下按钮都会增加计数，计数达到设定的阈值时，相应的 `GameObject` 就会显示出来，例如底座、装饰物或门。所有状态都保存在本地，无需网络通信，因此每名玩家都有独立的计数。在 Inspector 中配置档位表，脚本将状态保存在字段中，HUD 仅在状态变化时更新。脚本没有使用仅限世界的接口，因此也可在道具中运行。

## 场景配置 [#scene-setup]

1. 创建世界空间的 Canvas，添加 Click（点击）和 Reset（重置）两个按钮，以及用于显示计数和提示的两个 `TextMeshProUGUI` 标签。
2. 在世界中的一个游戏对象上添加 `Clicker` 组件，并将两个标签分别拖入 `Count Label` 和 `Hint Label`。
3. 将 Click 按钮的 On Click () 绑定到 `OnClicked`，将 Reset 按钮的同一事件绑定到 `OnResetClicked`。
4. 填写 `Tiers` 数组。每个档位都包含解锁阈值 `Threshold`、需要显示的游戏对象 `Unlock` 和提示文案 `Label`。
5. 将各档位对应的游戏对象设为未激活状态。计数达到相应阈值时，脚本会激活这些对象。

## 代码 [#code]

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

也可下载 [/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs)。

`Tier` 是带有 `[Serializable]` 特性的结构体。CCK 会生成保存该结构体的 Inspector 值所需的代码，因此这类嵌套类型必须像脚本行为本身一样声明为 `partial`。缺少 `partial` 时，脚本仍能编译，但不会为结构体生成保存代码。一旦 `Tiers` 中有条目，CCK 构建时就会在保存 Inspector 值的过程中抛出 `InvalidCastException` 并中止构建。

## 实现要点与常见错误 [#tips-and-common-mistakes]

每次加载时，`count` 的初始值均为 `0`。如需在 Inspector 中设定初始计数，将其声明为 `[SerializeField] private int count;`，因为 Unity 不会显示带 `[WasmSerialized]` 的私有字段。在 Inspector 中配置档位，无需在运行时通过代码创建，档位表的用途就是通过拖放对象完成配置。

只在档位变化时更新场景。每次点击后遍历档位数组的开销很小，而 `SetActive` 仅在 `newUnlocked` 与 `unlockedIndex` 不同时执行，因此每次档位切换才会执行一轮 `SetActive(...)`，无需每次点击都更新。每次点击也无需使用 `StringBuilder`，每个事件做一次字符串插值即可，即使每秒点击数千次也在开销预算内。

如需持久化保存进度，参照[放置游戏](idle.md)，在重置、解锁或短暂空闲后将 `count` 写入 `FileStorage`，无需每次点击都写入。除非有多人模式，否则无需通过网络同步计数。点击游戏通常记录个人进度，网络同步还会带来所有权处理问题。

## 测试方法 [#test-it]

在 CCK 构建工具中使用 Build & Test。点击至计数超过第一个阈值，确认第一个档位的对象出现，同时提示内容切换至下一档。按下 Reset 按钮，所有对象应重新隐藏。由于没有保存进度，每次加载时计数都会从零开始。

## 脚本验证 [#validator]

将 `Clicker.cs` 粘贴到[脚本验证器](../../validator.mdx)，并选择 **World** 上下文。脚本没有使用仅限世界的接口，因此也能在道具中运行。

## 玩法扩展 [#extending-it]

添加随时间自动增加计数的功能，即可进一步实现[放置游戏](idle.md)。如果升级需要消耗计数，可在解锁升级时从 `count` 中扣除费用，在重置时返还。如需音效反馈，添加带有 `AudioSource` 的子对象，并在 `OnClicked` 中播放音频片段（`AudioSource.Play()` 已提供绑定）。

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
