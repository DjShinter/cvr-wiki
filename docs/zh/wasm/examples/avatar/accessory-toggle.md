---
title: "avatar 配饰切换"
description: "在当前游戏版本中，可通过 Advanced Settings 开关切换 avatar 配饰，无需编写脚本，也可用带脚本的可穿戴道具轮换配饰并向所有观看者同步状态。"
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

当前游戏版本中的 avatar 脚本无法控制对象的显隐，本示例演示两种可行的配饰切换方式。不写脚本时，可在 `CVR Avatar` 组件的 Advanced Settings 中添加开关，由游戏同步配饰状态。需要用脚本时，则将配饰放在可附着到 avatar 的道具上，让生成者按冲刺键轮换配饰，并通过 `Reliable` 消息同步选中的配饰。道具副本加载较晚的观看者会向生成者请求当前状态。

## avatar 脚本的限制 [#why-the-script-is-not-on-the-avatar]

当前游戏版本有三项限制，每一项都足以使 avatar 脚本无法切换配饰。

首先，avatar 根对象没有所有者上下文，凡是执行访问检查的成员都会抛出 `WasmAccessDeniedException`。由于 `GameObject.SetActive`、`Renderer.enabled` 和 `transform` 都会执行这项检查，脚本连 avatar 自身的子对象也无法更改。

其次，`WasmUtils.GetOwnerContext()` 在各客户端都返回 `None`，无法据此区分佩戴者和观看者。要识别佩戴者，可以比较 `Avatar.GetCurrentAvatar().GetWearer()` 和 `LocalPlayer.PlayerObject` 的返回值，这两项调用都不执行访问检查。

最后，佩戴者发出的消息无法送达该 avatar 的其他副本。每个虚拟机都根据其根对象的名称取得网络 ID，而同一 avatar 所在的玩家对象在各端有不同的名称：其他客户端使用佩戴者的用户 ID，佩戴者客户端则使用 `_PLAYERLOCAL`。因此，佩戴者客户端上的 avatar 副本与观看者的副本使用不同的网络 ID。其他客户端收到带有该 ID 的消息批次时，会将其丢弃，或在接收方自己的 avatar 也有脚本时将消息交给该脚本。观看者的副本使用同一个网络 ID，因此仍可相互通信。

目前可在 avatar 脚本中使用的调用见 [avatar 上下文示例](index.md#current-state-on-402-preview3-wasm44)。

## Advanced Settings 开关（无脚本） [#without-a-script-advanced-settings-toggle]

如果只需控制配饰的显隐，配置开关即可。这种方式不限配饰数量，也无需编写代码。

选中 avatar 根对象并打开 `CVR Avatar` 组件，展开 **Advanced Settings** 后添加一个条目。将类型设为 **Toggle**，名称可设为 `Hat`。如果帽子默认应隐藏，保持 **Default Value** 关闭。在 **Autogeneration Options** 下将帽子添加到 **GameObject Targets**。逐件配置配饰后，点击 **Create Controller**，由 CCK 写入动画层及 Animator 参数。

进入游戏后，可在 Quick Menu 中打开 avatar 的 Advanced Settings 查看开关。游戏会同步参数，所以所有观看者看到的配饰状态都一致，后来加入的玩家也能看到相同的状态。如果同一时间只应显示一件配饰，可改用 **Dropdown** 条目，为每件配饰配置一个选项。

## 可穿戴配饰道具（带脚本） [#with-a-script-a-wearable-accessory-prop]

按键轮换、定时切换或响应其他玩家等逻辑可由道具脚本实现。道具在生成者的客户端上获得 `Self` 所有者上下文，在其他客户端上则获得 `Other`。道具的所有副本都使用同一个网络 ID，而且在任一客户端上，都可以对道具自身的子对象调用 `SetActive`。

### 场景设置（道具层级） [#scene-setup-prop-hierarchy]

创建一个空的根对象，添加 `CVR Spawnable` 组件，并将帽子、眼镜、尾巴等配饰设为根对象的子对象。上传时让所有配饰保持未激活，运行时由脚本激活当前索引对应的配饰。在根对象上添加 `CVR Attachment`，将 **Attachment Type** 设为 Bone，再将 **Bone Type** 设为 Head 或配饰应附着的骨骼。为根对象添加碰撞体和 `CVR Pickup Object`，以便抓取道具并将其放到目标骨骼上。最后，在根对象上添加 `AccessoryToggle` 组件并填写 `accessories[]`。

生成道具后，抓住道具并将其保持在目标骨骼处，直至附着完成。此后，各客户端上的道具都会跟随所附着的 avatar。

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

### 按键检测 [#why-the-press-is-detected-by-hand]

在当前 CCK 模块中，无论是按下还是松开按钮，`WasPressedThisFrame` 和 `WasReleasedThisFrame` 都会返回 true，因此按一下再松开就会切换两次。脚本将上一帧的按键状态保存在 `_wasDown` 中，据此只在按钮刚按下的那一帧切换配饰。详见 [CVR 输入的注意事项](/wasm/api/cvr-input/#caveats-in-module-0086)。

### 生成者的输入处理 [#why-only-the-spawner-reads-input]

各虚拟机中的 `CVRInput` 都反映所在客户端的本地输入，因此观看者客户端读到的冲刺操作来自观看者本人。`Update` 只有在所有者上下文为 `Self` 时才会继续执行，而这个条件只在生成者的客户端成立，因此只有生成者能通过输入切换配饰。

### 消息发送者校验 [#why-verify-the-sender]

任何客户端都可以发送 `MSG_SET_INDEX`，因此各道具副本只接受 `Prop.GetCurrentProp().GetSpawner()` 所返回的生成者发来的此类消息，以免其他玩家更改配饰。

### 观看者的状态请求 [#why-viewers-ask-for-the-state]

后来加入的观看者如果在生成者上次广播之后才加载道具，就会错过那条更新。观看者的道具副本会在 `Start` 中向生成者发送 `MSG_REQUEST`，生成者只向发出请求的玩家回复。请求由观看者自己的虚拟机发出，因此生成者收到请求时，该虚拟机已能接收回复。

## 使用技巧和常见错误 [#tips-and-common-mistakes]

在 `Start` 中读取一次所有者上下文，并据此决定是否处理输入。外观更新丢失时容易察觉，而重发开销很小，因此使用 `Reliable` 发送。收到 `MSG_SET_INDEX` 时，每次都要校验发送者，并在使用前将索引限制在有效范围内。借助 `activeIndex` 上的 `[WasmSerialized]`，运行时会采用在 Inspector 中选定的初始配饰。`Cycle` 标记了 `[ExternallyVisible]`，因此道具上的 `CVR Interactable` 或 UI 按钮也能调用它，但只有生成者发起的调用才会生效。

当前游戏版本中，应将脚本保留在道具上。移到 avatar 根对象后，`SetActive` 会抛出异常，所有者检查始终无法通过，佩戴者发出的消息也会被丢弃。道具之外的对象也通不过作用域检查，因此无法通过脚本切换其显隐。为控制发送频率，脚本只在 `Cycle` 中或回复请求时发送消息，避免在 `Update` 中逐帧发送。高频执行的代码也应避免调用 `Debug.Log`，因为每写一条日志都要调用宿主。

## 验证器 [#validator]

将脚本粘贴到 [验证器](../../validator.mdx)，并选择 **Prop** 上下文。脚本未使用仅限世界的接口。如果切换到 **Avatar** 上下文，验证器会标出 `GameObject.SetActive` 会抛出异常，这正是脚本需要放在道具上的原因。

## 扩展用法 [#extending-it]

要支持命名套装，可将 `int activeIndex` 改为套装编号，每个编号对应一组子对象。要通过手势切换，可读取 `CVRInput.GripLeft` 和 `CVRInput.GripRight`，检测到指定组合时调用 `Cycle`。要为每件配饰添加切换音效，可在 `Apply` 中通过子对象上的 `AudioSource` 单次播放音效。

## 完整源码 [#full-source]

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

当前可用的 avatar 脚本调用见 [avatar 上下文示例](/wasm/examples/avatar/)，道具的输入与所有权机制见 [道具脚本指南](/wasm/prop-scripting/)。[掷骰子](/wasm/examples/prop/dice-roller/) 同样通过主动请求来同步状态。输入读写规则见 [CVR 输入](../../api/cvr-input.md)，访问控制规则见 [权限与访问控制](../../permissions.md)。
