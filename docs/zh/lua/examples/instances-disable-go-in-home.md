---
title: "主世界实例中的 GameObject 禁用示例"
description: "通过 InstancesAPI.IsHomeInstance 和 Bound Object，在本地玩家处于离线主世界实例时隐藏内容中的 GameObject。"
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

此脚本在本地玩家处于离线主世界实例时隐藏一个 GameObject，例如在主世界中没有必要显示的「访问我的世界」告示牌。示例展示了如何通过 Bound Object 访问另一个对象、检查绑定是否成功，并通过 `InstancesAPI` 读取实例状态。

该脚本适用于 avatar、道具和世界，只要需要隐藏的对象也位于同一内容中即可，因为 `SetActive` 仅对脚本所在内容中的对象有效。

## 设置 [#setup]

1. 在内容中的任意 GameObject 上添加 `CVR Lua ClientBehaviour`。
2. 在 Bound Objects 下点击 Add Bound Object，将名称设为 `TargetGameObject`，再将待隐藏的对象拖入值字段。
3. 创建包含下方代码的 CVR Lua Script，并将其拖入 Script Asset。

## 代码 [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## 工作原理 [#how-it-works]

当绑定条目为空或指向内容之外的对象时，`BoundObjects.TargetGameObject` 为 `nil`。因此脚本会先检查绑定并在失败时输出消息。省略此检查，调用 `SetActive` 时若目标为 `nil` 会报错并停止脚本。

`InstancesAPI.IsHomeInstance` 仅在离线主世界实例中为 `true`，即游戏无需连接服务器即可加载的主世界副本。例如，当 Home Instance Privacy（Settings，General）设为 Offline，或游戏无法为玩家创建在线实例时，就会加载此副本。采用其他隐私设置时，启动游戏或返回主世界会创建主世界的在线实例，此值与其他实例中一样为 `false`。脚本在 `Start` 中只读取一次该值，因此结果反映的是内容加载时所在的实例。

变更只在运行脚本的客户端上生效。在世界中，每位玩家都会运行脚本并检查自身的主世界状态。如果 avatar 或道具启用了仅限所有者运行开关，只有所有者的客户端会运行脚本，因此对象也只在所有者的画面中隐藏。

## 测试 [#test-it]

将包含目标对象的世界设为主世界，或将 avatar 或道具带入主世界，再将 Home Instance Privacy 设为 Offline 并返回主世界。对象会被隐藏，Lua 控制台会显示含有 "Disabling" 的消息。在任何在线实例中（包括采用其他隐私设置返回主世界时创建的实例），对象仍然可见，控制台则显示另一条消息。如果显示 "Target GameObject not bound"，检查 Bound Objects 条目及脚本日志以查明原因。
