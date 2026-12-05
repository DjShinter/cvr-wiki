---
title: 世界设置
description: "世界脚本可以用 CVR.WorldSettings 对本地玩家隐藏道具或远端玩家。"
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

世界脚本可以用 `CVR.WorldSettings` 对本地玩家隐藏道具或其他玩家，例如在播放一段脚本演出时。可用的方法有两个，`SetPropVisibility(bool)` 和 `SetPlayerVisibility(bool)`。两者都会改变本地玩家能看到的内容和可执行的操作。这两个方法只为世界脚本绑定。在道具或角色脚本中，相应的导入项由空存根补齐，调用不会产生效果。

## 接口定义

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visible);
        public static void SetPlayerVisibility(bool visible);
    }
}
```

存根中还有 `SetPropUsability`、`SetPenVisibility` 和 `SetPenUsability`，但这些方法已被注释掉，也没有宿主绑定，因此你无法调用它们。

## 宿主绑定

| 导入项（`CVR` 模块） | 所有者 | 作用域 | 游戏内调用 |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

只有 `BindingManager.BindWorld` 会注册 `WorldSettingsBindings`，`BindProp` 不会注册，因此只有世界脚本可以使用这两个方法。参阅 [API 参考](index.md#world-linker-versus-prop-linker)。

## 道具可见性

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

按存根中的说明，关闭道具可见性后，本地玩家无法生成道具，也看不到其他玩家生成的道具。已生成的道具会被停用，但仍保持加载状态。道具的下载和实例化也会暂停。

这项设置只对当前客户端生效。世界脚本会在每个客户端上运行，因此如果你不加条件地调用这个方法，实例里的所有玩家都会在各自的客户端上应用这项设置。

## 玩家可见性

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

按存根中的说明，关闭玩家可见性后，本地玩家看不到其他玩家，也无法进行语音交流。其他玩家仍然能看到本地玩家，道具和画笔也不受影响。

## 注意事项

两项设置都没有读取方法或变更事件，因此请用你自己的字段记录设过的值。

世界卸载时，`WorldLoader` 会将两项设置恢复为可见，因此设置不会带到下一个世界。在你的世界内，设置会一直保持到你主动修改。脚本演出结束后，记得把可见性设回 `true`。

## 来源

| 类型 | 用途 |
| --- | --- |
| `CVR.WorldSettings` | C# API，包含已被注释掉的方法。 |
| `WasmScripting.WorldSettingsBindings` | CCK 中的宿主绑定。 |
| `WorldSettingsBindings` | 游戏中的宿主绑定。 |

## 相关页面

参阅 [CVR 宿主函数](cvr-bindings.md)和[权限](../permissions.md)。
