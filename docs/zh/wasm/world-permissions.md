---
title: 世界权限
description: 介绍 ChilloutVR 世界脚本可以向用户申请的额外权限，包括访问用户身份、使用文件存储、设置存储配额和访问指定的 HTTP 域名。
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

世界脚本的某些操作需要用户同意。脚本通过 `WorldPermissions.Request(...)` 申请读取真实用户 ID、使用文件存储及其配额、读取原始文件，或访问指定的 HTTPS 域名。用户在权限页面上审核这些请求。每个世界的授权设置分别保存在本地应用数据目录下的 `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`。此 API 只在世界链接器中提供，因此仅供世界脚本使用。

## 权限集合

模块侧使用 `WasmScripting.WorldPermissions`（`WasmScripting.WorldPermissions`），宿主侧使用 `WasmWorldPermissions`。

| 字段 | 模块侧默认值 | 作用 |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | 未授权时，`Player.GetUserId()` 返回字符串形式的 `Guid.Empty`。`GetUsername()` 始终可用。 |
| `FileStorageApiAllowed` | `false` | 未授权时，所有 `FileStorage` 调用都会抛出异常。 |
| `FileStorageReadRawFiles` | `false` | 允许读取操作在找不到键值文件时，改读用户放在该世界 `LocalStorage` 目录里的原始文件。当前游戏版本创建新文件也需要此权限，详见[文件存储](file-storage.md#differences-in-the-current-game-build)。 |
| `FileStorageStorageLimit` | `4194304`（4 MB） | 存储配额，以字节为单位。 |
| `HttpApiAllowed` | `false` | 当前游戏版本只保存和广播此设置，尚未提供 HTTP 宿主绑定。 |
| `HttpAllowedDomains` | 无 | 每项都必须以 `https://` 开头，否则请求会抛出异常，消息为「only https protocol is allowed in http api」。 |

宿主使用自己的初始值。世界没有已保存的权限文件时，宿主会新建一份 `WasmWorldPermissions`。在用户应用请求之前，其中的权限开关全部关闭，存储配额为 0。

## 请求流程

1. 加载世界。用户创建的世界触发 `CVRGameEventSystem.World.OnWorldLoad` 时，`WorldPermissionsManager` 会加载 `WasmPermissions.json`，没有文件则使用空的默认设置。随后触发 `OnPermissionsChanged`，并重置本次会话是否已提示的标记。定义了 `OnWorldPermissionsChanged` 的世界虚拟机会收到当前权限状态。
2. 发起请求。脚本调用 `WorldPermissions.Request(permissions)`，对应的宿主函数是 `WorldPermissions_fn_Request_1(structPtr)`，位于 `CVR` 模块中，只在世界链接器中绑定。该函数读取模块内存中的 `WorldPermissionsMarshalStruct` 并转换其内容。
3. 比较权限。`RequestNewPermissions` 仅在本次会话还未提示、且请求与当前权限设置不同（由 `IsContentsSame` 判断）时打开权限页面。因此，每次加载世界最多会弹出一次权限提示。
4. 审核请求。`WasmPermissionsPage` 为每项权限提供一个开关，还会显示存储配额滑动条、只读的请求域名列表、用于打开存储目录的按钮，以及 Apply 按钮。
5. 保存设置。点击 Apply 后，`AcceptPermissions` 写入 `WasmPermissions.json`。如果保存的是当前世界的设置，就会触发 `OnPermissionsChanged` 并替换 `CurrentPermissions`。
6. 广播变更。虚拟机调用模块导出项 `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`，模块再把事件分发给所有定义了 `OnWorldPermissionsChanged` 的脚本行为。只有世界虚拟机会订阅权限变更。

## 存储配额滑动条

`WasmPermissionsPage` 中的滑动条有 46 个固定档位，范围为 1 KB 至 16 GB（`17179869184` 字节）。

## 磁盘上的文件

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` 是世界发布后的 ID。存储目录的布局见[文件存储](file-storage.md)。

## 与访问检查的关系

世界权限是在[权限与访问控制](permissions.md)介绍的链接器划分、所有者检查和作用域检查之外增加的一层限制。道具和角色都使用道具链接器，其中没有任何 `FileStorage` 函数，因此只有世界能通过申请权限使用文件存储。

## 读取当前权限

模块可通过 `WorldPermissions.CurrentPermissions` 读取当前权限设置。通常只需申请一次权限，然后在 `OnWorldPermissionsChanged` 中处理结果。世界加载时也会触发一次此事件，让脚本读取已保存的权限设置。

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## 源码参考

| 类型 | 用途 |
|------|------|
| `WasmWorldPermissions` | 宿主侧的权限集合。 |
| `WorldPermissionsManager` | 加载、保存权限，并控制每次会话只提示一次。 |
| `WorldPermissionsBindings` | 提供 `WorldPermissions_fn_Request_1`。 |
| `WorldPermissionsMarshalStruct` | 在模块与宿主之间传递权限的结构体，负责检查 `https://`。 |
| `WasmPermissionsPage` | 提供权限界面和存储配额滑动条的档位。 |
| `WasmScripting.WorldPermissions` | 模块侧 API。 |

## 相关文档

[权限与访问控制](permissions.md)介绍始终适用的检查，[文件存储](file-storage.md)介绍获得这些权限后可以使用的 API。同一实例内的[网络通信](networking.md)无需申请世界权限。
