---
title: 世界设置
description: "CVR.WorldSettings 允许世界脚本为本地玩家隐藏道具或其他玩家，适用于演出或安静的房间，并说明此时玩家看到的内容。"
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

世界脚本可通过 `CVR.WorldSettings` 为本地玩家隐藏道具或其他玩家，例如在影院、演出期间或必须独自解开的谜题中使用。两个方法都只改变当前客户端看到的内容，且仅在世界脚本中有效。

## 成员 [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

CCK 中的该类还包含 `SetPropUsability`、`SetPenVisibility` 和 `SetPenUsability`，但它们已被注释掉，脚本无法使用。

在道具或 avatar 脚本中，两个方法均能通过编译，但调用无效果。两者都没有读取方法或事件，因此需要用脚本自身的字段记录已设置的值。以当前值再次调用任一方法时，不会产生效果，也不会显示消息。

## 道具可见性 [#prop-visibility]

`SetPropVisibility(false)` 会在当前客户端产生四项变化。如果本地玩家已生成道具，这些道具会从所有客户端删除，HUD 会显示 "Your props were removed" 和 "This world hides props for you"。其他玩家的道具会被禁用，但仍保持加载状态，之后可以立即恢复显示。玩家无法生成道具，游戏会以 "This world hides props for you" 为由拒绝生成请求。此外，在道具隐藏期间，其他玩家新生成的道具要等到恢复显示后才会下载。

`SetPropVisibility(true)` 会重新启用道具，让等待下载的道具完成下载并显示。本地玩家已被删除的道具不会恢复，必须重新生成。

## 玩家可见性 [#player-visibility]

`SetPlayerVisibility(false)` 会在当前客户端隐藏所有其他玩家，包括关闭他们的 avatar 显示和语音，之后加入或更换 avatar 的玩家也会保持隐藏。HUD 会显示 "Player visibility changed by world!" 和 "Other players are now hidden for you"。`SetPlayerVisibility(true)` 会恢复其他玩家的可见性，并显示消息 "Other players are now visible for you"。

其他玩家仍能看到并听到本地玩家，因为这项设置只影响当前客户端。道具不受影响。

## 影响范围 [#who-it-affects]

世界脚本在每个客户端上运行，因此如果直接调用方法，实例中的所有玩家都会在各自的客户端上看不到道具或其他玩家。若只需影响某一位玩家，应在该玩家的客户端上判断调用条件，例如本地玩家进入触发器时。

将以下世界脚本挂到带触发器碰撞体的对象上，即可为进入区域的玩家隐藏其他玩家，并在该玩家离开时恢复显示：

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## 无脚本的设置方式 [#without-a-script]

世界的 `CVRWorld` 组件有两个功能相同的公开方法：`SetPlayerPropVisibility(bool)` 和 `SetPlayerRemotePlayerVisibility(bool)`。游戏允许世界内的 UnityEvent 调用这两个方法，因此按钮或可交互物体无需编写代码即可使用它们。

## 重置时机 [#when-it-resets]

玩家离开世界时，两项设置均会重置为可见，以免影响下一个世界。在当前世界中，设置会一直保持到下次修改，因此需要隐藏内容的场景结束后务必恢复可见性，并如上例所示在 `OnDisable` 中恢复。

## 测试 [#testing]

使用 Build & Test 运行世界时，本地测试实例中只有一位玩家，第二个客户端无法加入。上传世界，再用第二个客户端加入同一个实例。检查每次修改是否只显示一次 HUD 消息，第二个客户端生成的道具是否能隐藏并恢复，以及第一个客户端隐藏其他玩家时，第二个客户端能否继续看到第一个客户端的玩家。Unity 的 Play Mode 无法观察这些效果，因为这些道具、玩家和 HUD 只存在于游戏中。

## 相关页面 [#related]

ChilloutVR API 的其他接口见 [CVR API](cvr-bindings.md#worldsettings)，`OnPlayerTriggerEnter` 和 `OnPlayerTriggerExit` 见[事件](../events.md)。
