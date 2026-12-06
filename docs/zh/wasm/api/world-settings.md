---
title: 世界设置
description: "世界脚本可通过 CVR.WorldSettings 控制本地玩家能否看到道具和远端玩家。"
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "afa8fe9db9c4"
---

例如在脚本控制的演出期间，世界脚本可通过 `CVR.WorldSettings` 向本地玩家隐藏道具或其他玩家。`SetPropVisibility(bool)` 和 `SetPlayerVisibility(bool)` 都会影响本地玩家能看到什么、能做什么，但只有世界脚本能实际使用这两个方法。在道具和 avatar 脚本中，对应导入项会解析为空存根，调用后无效果。

## 接口定义 [#shape]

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

存根里还列有 `SetPropUsability`、`SetPenVisibility` 和 `SetPenUsability`，但三者都已注释掉，也没有对应的宿主绑定，因此无法调用。

## 宿主绑定 [#host-bindings]

| 导入项（`CVR` 模块） | 所有者 | 作用域 | 游戏内调用 |
| --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | Any | Any | `SpawnableManager.SetSpawnableVisibility(visible)` |
| `WorldSettings_fn_SetPlayerVisibility_1` | Any | Any | `CVRPlayerManager.Instance.SetRemotePlayerVisibility(visible)` |

`BindingManager.BindWorld` 会注册 `WorldSettingsBindings`，而 `BindProp` 不会，因此这两个方法仅对世界脚本有效。相关说明见 [API 参考](index.md#world-linker-versus-prop-linker)。

## 道具可见性 [#prop-visibility]

```csharp
WorldSettings.SetPropVisibility(false);   // hide props, block spawning
WorldSettings.SetPropVisibility(true);    // restore
```

存根文档说明，关闭道具可见性后，本地玩家既无法生成道具，也看不到其他玩家生成的道具。已生成的道具会停用，但仍保持加载状态，新的下载和实例化则会暂停。

设置只在本地客户端生效，但世界脚本会在每个客户端上运行。如果脚本无条件调用这个方法，实例中的每位玩家都会在各自的客户端上应用该设置。

## 玩家可见性 [#player-visibility]

```csharp
WorldSettings.SetPlayerVisibility(false); // hide remote players and their voice
```

存根文档说明，关闭玩家可见性后，本地玩家将看不到其他玩家，也无法通过语音交流，但其他玩家仍能看到本地玩家，道具和画笔也不受影响。

## 状态记录与恢复 [#notes]

这两项设置都没有读取方法，也不会触发变更事件，因此需要用脚本自己的字段记录设定值。

卸载世界时，`WorldLoader` 会把两项设置都恢复为可见，确保设置不会延续到下一个世界。在当前世界中，设置会一直保留到再次修改为止，因此演出结束时应将可见性设回 `true`。

## 来源 [#source]

| 类型 | 用途 |
| --- | --- |
| `CVR.WorldSettings` | C# API 定义，包括已注释掉的方法。 |
| `WasmScripting.WorldSettingsBindings` | CCK 端的宿主绑定。 |
| `WorldSettingsBindings` | 游戏端的宿主绑定。 |

## 相关页面 [#related]

另见 [CVR 宿主函数](cvr-bindings.md)与[权限](../permissions.md)。
