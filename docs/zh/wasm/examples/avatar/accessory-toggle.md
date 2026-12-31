---
title: "avatar 配饰切换"
description: "ChilloutVR 的 avatar 配饰切换方法：无需脚本的 Advanced Settings 开关，或带脚本且向观看者同步状态的可穿戴道具。"
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "5f06f12b4ab4"
---

此示例控制 avatar 上帽子、眼镜和尾巴等配饰的显隐。当前游戏版本中，直接放在 avatar 上的脚本无法实现此功能，因此本页介绍两种可行的做法：直接在 avatar 上配置 Advanced Settings 开关，无需编写代码；或佩戴一个带脚本的道具，通过冲刺键轮换配饰，并向允许该脚本运行的观看者同步状态。

## avatar 脚本的限制 [#why-the-script-is-not-on-the-avatar]

当前游戏版本存在三项限制，任何一项都会导致 avatar 脚本无法切换配饰。

首先，avatar 脚本中读写 Unity 对象的调用都会失败，即使目标是 avatar 自身的子对象。`GameObject.SetActive`、`Renderer.enabled` 和 `transform` 都会抛出异常，异常消息中会注明原因。例如，写入时可能出现 `requires Self scope, the target object is ExternalContent.`，而读取时可能出现 `requires Any owner context, this script runs as None.`。

其次，`WasmUtils.GetOwnerContext()` 在各客户端上均返回 `None`，无法区分佩戴者和观看者。比较 `Avatar.GetCurrentAvatar().GetWearer()` 与 `LocalPlayer.PlayerObject` 则可以区分两者。

最后，佩戴者客户端上的 avatar 副本与其他客户端上的副本之间，双向发送的消息均无法送达。两个观看者客户端上的副本之间可以通信，但本应负责决定配饰状态的佩戴者却无法参与。

当前 avatar 脚本仍可使用的调用见 [avatar 上下文示例](index.md#what-runs-on-an-avatar-today)。

## Advanced Settings 开关（无脚本） [#without-a-script-advanced-settings-toggle]

如果只需控制对象的显隐，采用此方式即可。配饰数量不限，无需编写代码，在游戏的默认分支上也能使用。

1. 选中 avatar 根对象，打开 `CVR Avatar` 组件。
2. 展开 Advanced Settings 并添加一个条目。将类型设为 Toggle，名称可设为 `Hat`，如果帽子初始应为隐藏状态，则保持 Default Value 关闭。
3. 在 Autogeneration Options 下，将帽子添加到 GameObject Targets。
4. 为每件配饰重复上述操作，然后点击 Create Controller，由 CCK 写入动画层和 Animator 参数。

进入游戏后，开关会出现在 Quick Menu 中该 avatar 的 Advanced Settings 内。游戏会同步参数，所以所有观看者看到的状态都一致，后加入的玩家也不例外。如果同一时间只应显示一件配饰，可改用 Dropdown 条目，为每件配饰添加一个选项。

## 可穿戴配饰道具（带脚本） [#with-a-script-a-wearable-accessory-prop]

需要实现按键轮换、定时切换或响应其他玩家等逻辑时，可改用道具脚本。道具支持 avatar 在此处缺少的全部功能。`WasmUtils.GetOwnerContext()` 在生成者客户端上返回 `Self`，在其他客户端上返回 `Other`。各客户端都可以对道具自身的子对象调用 `SetActive`，且同一个已生成道具的各个副本都能收到其他副本发来的消息。

只有 Scripts 内容过滤设置允许该道具脚本运行的观看者才能看到选中的配饰。采用默认设置时，只有生成者及其好友的客户端会运行脚本，其他玩家的客户端没有脚本副本，因此看到的是制作时的道具状态，所有配饰均未激活。如果需要让非好友玩家也能看到配饰，请采用上面的 Advanced Settings 开关。

### 场景设置（道具） [#scene-setup-prop]

1. 创建一个空 GameObject 作为道具根对象，添加 `CVR Spawnable` 组件。
2. 将配饰放在根对象下作为子对象，并保持未激活状态。脚本会激活当前选中的配饰。
3. 在根对象上添加 `CVR Attachment`。将 Attachment Type 设为 Bone，将 Bone Type 设为 Head（或配饰对应的骨骼），并将 Max Attachment Distance 设为较小的值，使道具仅在手持靠近该骨骼时才能附着。
4. 在根对象上添加碰撞体和 `CVR Pickup Object`，使道具可以被抓取。
5. 添加 `CVR Interactable`，为 `OnPickupDrop` 触发器添加一个操作，通过 Method Call 调用 `CVRAttachment.Attach`；再为 `OnPickupGrab` 添加一个操作，调用 `CVRAttachment.DeAttach`。字段说明见 [CVR Attachment](/cck/components/cvr-attachment)。
6. 在根对象上添加 `AccessoryToggle` 组件，将配饰拖入 `Accessories`。`Active Index` 指定生成时显示的配饰，设为 `-1` 时不显示任何配饰。

生成道具后，抓住道具，将其移到头部并松开。此后，各客户端上的道具都会跟随佩戴者的 avatar。

### 核心代码 [#code-highlights]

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

### 手动检测按下时机的原因 [#why-the-press-is-detected-by-hand]

只要按钮保持按下，`CVRInput.GetButtonDown` 就返回 true，而 Unity 的 `Input.GetButtonDown` 仅在按钮刚按下的那一帧返回 true。在当前 CCK 模块中，`CVRInput.WasPressedThisFrame` 和 `WasReleasedThisFrame` 都会在按钮状态变化时返回 true，按下和松开各触发一次，因此按一下按钮就会切换两次。脚本用 `_wasDown` 保存上一帧的状态，仅在按钮刚按下的那一帧执行操作；使用 `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` 也能达到同样效果，无需额外字段。详见 [CVR 输入的注意事项](/wasm/api/cvr-input/#caveats-in-module-0086)。

### 仅处理生成者输入的原因 [#why-only-the-spawner-reads-input]

`CVRInput` 始终记录当前客户端玩家的输入，因此观看者客户端检测到的冲刺操作来自观看者本人。如果脚本未在生成者客户端上运行，`Update` 就会提前返回，确保只有生成者能控制配饰。

### 校验发送者的原因 [#why-verify-the-sender]

任何客户端都可以发送 `MSG_SET_INDEX`。各道具副本只接受 `Prop.GetCurrentProp().GetSpawner()` 所返回的生成者发来的此类消息，以防其他玩家更改配饰。

### 观看者请求状态的原因 [#why-viewers-ask-for-the-state]

后加入的观看者在生成者上次广播之后才加载道具，因此会错过那次更新。无需估计观看者何时准备就绪，观看者客户端上的道具副本会在 `Start` 中向生成者发送 `MSG_REQUEST`，生成者只向发出请求的玩家回复。请求由观看者自己的道具副本发出，因此只有该副本已经运行且能够接收回复时，请求才可能送达。

## 测试 [#test-it]

在当前游戏版本中，Build & Test 无法生成道具（ChilloutVR 显示 "Loading local test prop" 后没有出现道具），因此需要上传道具。在本地客户端生成并佩戴道具，即可检查冲刺键是否能轮换配饰。测试同步时，用第二个客户端（另一位玩家或另一个账号）加入同一实例，在第一个客户端上生成并佩戴道具。第二位玩家必须是生成者的好友，或将道具的 Scripts 过滤设置设为 Show，其客户端才会运行道具脚本。

1. 在生成者客户端上按下冲刺键，两个客户端上显示的配饰都会切换。
2. 在第二个客户端上按下冲刺键，配饰不会变化，因为只有生成者的输入有效。
3. 让第二个客户端离开并重新加入实例。该客户端上的道具副本会请求当前配饰并显示它。

如果操作没有产生效果，打开游戏日志（见 [游戏日志](/logs/)），查找脚本抛出的异常。

## 使用技巧和常见错误 [#tips-and-common-mistakes]

在 `Start` 中读取一次所有者上下文，并据此决定是否处理输入。外观更新丢失时容易察觉，重发开销又很小，因此使用 `Reliable` 方式发送。每次收到 `MSG_SET_INDEX` 时都要校验发送者，并在使用索引前将其限制在有效范围内。`activeIndex` 上的 `[WasmSerialized]` 将 Inspector 中选定的初始配饰带入游戏。`Cycle` 带有 `[ExternallyVisible]` 特性，所以道具上的 `CVR Interactable` 或 UI 按钮也能调用它，但只有生成者发起的调用才会生效。

当前游戏版本中，不要将此脚本移到 avatar 根对象上，否则 `SetActive` 会抛出异常，所有者检查始终无法通过，佩戴者发出的消息也无法送达其他玩家。道具脚本只能修改自身道具内的对象，因此也无法切换道具之外的对象。尽量减少发送次数（脚本只在 `Cycle` 中和回复请求时发送消息，从不在每次 `Update` 中发送），并避免在逐帧运行的代码中使用 `Debug.Log`。

## 验证器 [#validator]

将脚本粘贴到 [验证器](../../validator.mdx)，选择 Prop 上下文。脚本没有使用仅限世界的接口。如果切换到 Avatar 上下文，验证器会指出 `GameObject.SetActive` 会抛出异常，这也正是脚本需要放在道具上的原因。

## 扩展用法 [#extending-it]

要支持带名称的套装，可将 `int activeIndex` 改为套装编号，使每个编号对应一组子对象。要通过手势切换，可读取 `CVRInput.GripLeft` 和 `CVRInput.GripRight`，检测到指定组合时调用 `Cycle`。要为每件配饰添加音效，可在 `Apply` 中通过子对象上的 `AudioSource` 单次播放音效。

## 完整源码 [#full-source]

此脚本用于道具，也可从 [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs) 下载。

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

## 相关文档 [#related]

当前 avatar 脚本可使用的调用见 [avatar 上下文示例](/wasm/examples/avatar/)，道具输入和所有权的说明见 [道具脚本指南](/wasm/prop-scripting/)。[掷骰子](/wasm/examples/prop/dice-roller/) 示例也采用主动请求的方式同步状态。输入读写规则见 [CVR 输入](../../api/cvr-input.md)，访问规则见 [权限与访问控制](../../permissions.md)。
