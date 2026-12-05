---
title: "角色：切换配饰"
description: "介绍当前游戏版本中切换角色配饰的两种方法。可以用 Advanced Settings 开关，无需脚本，也可以用带脚本的可穿戴道具轮换配饰，并让所有观看者看到相同的状态。"
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

当前游戏版本中，挂在角色上的脚本无法控制对象的显隐。这个示例演示两种可行的做法。你可以在 `CVR Avatar` 组件的 Advanced Settings 里加一个开关，由游戏同步配饰状态。需要用脚本时，把配饰放进一个能附着到角色上的道具。生成者按冲刺键轮换配饰，选中的配饰通过 `Reliable` 消息同步。谁的道具副本加载得晚，谁就主动向生成者请求当前状态。

## 为什么脚本不挂在角色上

当前游戏版本有三项限制，任何一项都会让角色脚本无法切换配饰。

第一，角色根对象没有所有者上下文，所以每个执行访问检查的成员都会抛出 `WasmAccessDeniedException`。`GameObject.SetActive`、`Renderer.enabled` 和 `transform` 都会检查访问权限，脚本因此无法更改角色自己的子对象。

第二，`WasmUtils.GetOwnerContext()` 在所有客户端上都返回 `None`，无法用来区分佩戴者和观看者。你可以比较 `Avatar.GetCurrentAvatar().GetWearer()` 和 `LocalPlayer.PlayerObject`，因为这两个调用都不执行访问检查。

第三，佩戴者发出的消息到不了角色的其他副本。每个虚拟机根据根对象的名称取得网络 ID。在其他客户端上，你的角色挂在以你的用户 ID 命名的玩家对象下，而在你自己的客户端上，它挂在 `_PLAYERLOCAL` 下。因此，你的副本与其他人的副本拥有不同的网络 ID。佩戴者发出的消息批次带着这个 ID，其他客户端会将其丢弃，也可能把它交给接收者自己角色上的脚本（如果有的话）。观看者的副本共用一个 ID，彼此仍能收发消息。

[角色上下文示例](index.md#current-state-on-402-preview3-wasm44) 列出了角色脚本目前能执行的调用。

## 无脚本方案：Advanced Settings 开关

如果你只需要显示或隐藏配饰，用开关就够了。这种做法适用于任意数量的配饰，无需写代码。

选中角色根对象，打开 `CVR Avatar` 组件。展开 **Advanced Settings** 并添加一个条目，将类型设为 **Toggle**，再给它起个名字，例如 `Hat`。如果帽子应当默认隐藏，就让 **Default Value** 保持关闭。在 **Autogeneration Options** 下，把帽子加到 **GameObject Targets**。为每件配饰重复配置，然后点击 **Create Controller**，让 CCK 写入 Animator 的层和参数。

进入游戏后，你可以在 Quick Menu 的角色 Advanced Settings 中找到这个开关。游戏会同步参数，因此所有玩家看到的状态都一样，后来加入的人也一样。如果每次只应显示一件配饰，可以改用 **Dropdown** 条目，每件配饰对应一个选项。

## 脚本方案：可穿戴配饰道具

当你需要按键轮换、定时切换或响应其他玩家时，可以用脚本。道具在生成者的客户端上取得 `Self` 所有者上下文，在其他客户端上取得 `Other`。所有客户端都能对道具自己的子对象调用 `SetActive`，而且各客户端上的道具副本共用同一个网络 ID。

### 场景设置（道具层级）

创建一个空的根对象，添加 `CVR Spawnable` 组件，把帽子、眼镜、尾巴等配饰放在根对象下作为子对象。上传时，让它们都保持未激活，脚本会按当前索引激活对应的配饰。给根对象加上 `CVR Attachment`，把 **Attachment Type** 设为 Bone，**Bone Type** 设为 Head（或配饰应附着的骨骼）。再给它加上碰撞体和 `CVR Pickup Object`，这样你就能抓住道具并放到该骨骼上。最后把 `AccessoryToggle` 组件加到根对象，并填好 `accessories[]`。

生成道具后，抓住它并移到目标骨骼处，直到道具附着上去。之后它会在所有客户端上跟随你的角色。

### 核心代码

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### 为什么要自行检测按下动作

在当前的 CCK 模块中，只要按钮状态发生变化，`WasPressedThisFrame` 和 `WasReleasedThisFrame` 就都会返回 true。按下时触发一次，松开时又触发一次，所以轻按一下就会切换两次。脚本把上一帧的状态存在 `_wasDown` 中，只在按钮刚按下的那一帧切换。详见 [CVR 输入的注意事项](/wasm/api/cvr-input/#caveats-in-module-0086)。

### 为什么只有生成者读取输入

每个虚拟机里的 `CVRInput` 都对应当前客户端上用户的输入。观看者客户端收到的冲刺按键来自观看者本人。`Update` 会在所有者上下文不是 `Self` 时提前返回，因此只有生成道具的你能用输入控制配饰。

### 为什么要校验发送者

任何客户端都可以发送 `MSG_SET_INDEX`。每个副本只接收来自 `Prop.GetCurrentProp().GetSpawner()` 的这类消息，避免其他玩家更改你的配饰。

### 为什么观看者要主动请求状态

后来加入的观看者在你上次广播之后才加载道具，因此收不到那条消息。他们的副本会从 `Start` 向生成者发送 `MSG_REQUEST`，生成者只回复发出请求的玩家。观看者自己的虚拟机能发出请求时，也已经可以接收回复。

## 使用技巧和常见错误

在 `Start` 里读取一次所有者上下文，并用它决定是否处理输入。外观更新丢失后很容易被看出来，重发的开销也很小，所以用 `Reliable` 发送。每次收到 `MSG_SET_INDEX` 都要校验发送者，并在使用索引前将它限制在有效范围内。给 `activeIndex` 加上 `[WasmSerialized]`，就能把你在 Inspector 中选定的初始配饰带入运行时。`Cycle` 标记了 `[ExternallyVisible]`，所以道具上的 `CVR Interactable` 或 UI 按钮也可以调用它，只有生成者发起的调用会生效。

当前游戏版本中，不要把这个脚本移到角色根对象上。这样做会导致 `SetActive` 抛出异常，所有者检查始终无法通过，佩戴者发出的消息也会被丢弃。切换道具外的对象同样会失败，因为这些对象通不过作用域检查。尽量少发消息。脚本只在 `Cycle` 中以及回复请求时发送消息，避免在每次 `Update` 都发。也要避免在高频执行的代码里调用 `Debug.Log`，因为每写一条日志都会调用宿主。

## 验证器

把脚本粘贴到 [验证器](../../validator.mdx)，选择 **Prop** 上下文。脚本没有用到世界专用接口。切换到 **Avatar** 上下文后，验证器会指出 `GameObject.SetActive` 会抛出异常，这也是脚本要挂在道具上的原因。

## 扩展用法

如果要支持有名称的套装，可以让套装编号对应一组子对象，用它替换 `int activeIndex`。如果要用手势切换，可以读取 `CVRInput.GripLeft` 和 `CVRInput.GripRight`，在检测到选定的组合时调用 `Cycle`。如果每件配饰都要有切换音效，可以在 `Apply` 里用子对象上的 `AudioSource` 播放一次音效。

## 完整源码

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## 相关文档

[角色上下文示例](/wasm/examples/avatar/) 列出了当前角色脚本可以执行的调用，[道具脚本指南](/wasm/prop-scripting/) 介绍了道具的输入和所有权。[掷骰子](/wasm/examples/prop/dice-roller/) 采用了同样的请求式同步。输入的读写规则见 [CVR 输入](../../api/cvr-input.md)，访问规则见 [权限](../../permissions.md)。
