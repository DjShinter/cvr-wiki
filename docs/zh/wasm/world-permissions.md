---
title: 世界权限
description: ChilloutVR 世界脚本可向用户申请的额外权限，包括读取用户身份信息、使用文件存储及其配额，以及访问指定的 HTTP 域名。
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

世界脚本的某些操作须经用户授权才能执行。脚本可通过 `WorldPermissions.Request(...)` 申请获取真实的用户 ID、使用文件存储并指定配额、读取原始文件，或访问指定的 HTTPS 域名，用户则在权限页面上审核请求。授权决定按世界分别保存，文件位于本地应用数据目录下的 `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`。该 API 只在世界链接器中提供，因此道具脚本和 avatar 脚本均无法使用。

## 权限集合 [#the-permission-set]

在模块中申请或读取世界权限时，使用的是 `WasmScripting.WorldPermissions` API。模块侧的权限集合也采用 `WasmScripting.WorldPermissions` 类型，宿主侧则采用 `WasmWorldPermissions`。

| 字段 | 模块侧默认值 | 作用 |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | 未授权时，`Player.GetUserId()` 返回字符串形式的 `Guid.Empty`。调用 `GetUsername()` 无需此权限。 |
| `FileStorageApiAllowed` | `false` | 未授权时，调用任何 `FileStorage` 方法都会抛出异常。 |
| `FileStorageReadRawFiles` | `false` | 有此权限时，如果找不到要读取的键值文件，就可以改读用户放在该世界 `LocalStorage` 目录中的原始文件。当前游戏版本在新建文件时也需要此权限，详见[文件存储](file-storage.md#differences-in-the-current-game-build)。 |
| `FileStorageStorageLimit` | `4194304`（4 MB） | 文件存储配额，以字节为单位。 |
| `HttpApiAllowed` | `false` | 宿主会保存并广播此设置，当前游戏版本尚未提供 HTTP 宿主绑定。 |
| `HttpAllowedDomains` | 无 | 列表中的每一项都必须以 `https://` 开头，否则权限请求会抛出异常，消息为「only https protocol is allowed in http api」。 |

上表列出的是模块侧默认值。若世界尚无已保存的权限文件，宿主会新建一份 `WasmWorldPermissions`，各项开关均为关闭状态，存储配额为 0，直到用户应用权限请求。

## 权限请求流程 [#request-flow]

1. 加载权限。用户创建的世界触发 `CVRGameEventSystem.World.OnWorldLoad` 时，`WorldPermissionsManager` 会读取 `WasmPermissions.json`，没有文件时则采用空白的默认权限设置。加载完成后触发 `OnPermissionsChanged`，并重置用于记录本次会话是否已提示的标记。定义了 `OnWorldPermissionsChanged` 的世界虚拟机会收到当前权限状态。
2. 发起请求。脚本调用 `WorldPermissions.Request(permissions)`，交由 `WorldPermissions_fn_Request_1(structPtr)` 处理。这个宿主函数位于 `CVR` 模块中，仅在世界链接器中绑定，负责从模块内存读取 `WorldPermissionsMarshalStruct` 并转换其中的权限设置。
3. 比较权限。`RequestNewPermissions` 只有在本次会话尚未显示过权限提示，且请求与当前权限集合不同（由 `IsContentsSame` 判断）时才会打开权限页面，因此每次加载世界最多提示一次。
4. 审核请求。`WasmPermissionsPage` 为每个权限标志提供开关，同时显示存储配额滑动条和只读的请求域名列表。页面还提供打开存储目录的按钮和 Apply 按钮。
5. 保存设置。点击 Apply 后，`AcceptPermissions` 会写入 `WasmPermissions.json`。若保存的权限属于当前世界，还会触发 `OnPermissionsChanged` 并更新 `CurrentPermissions`。
6. 广播变更。虚拟机调用模块导出项 `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`，模块再将事件分发给所有定义了 `OnWorldPermissionsChanged` 的脚本行为。只有世界虚拟机会订阅这一通知。

## 存储配额滑动条 [#storage-slider]

`WasmPermissionsPage` 的滑动条只能选取 46 个预设档位，最低为 1 KB，最高为 16 GB（`17179869184` 字节）。

## 本地文件布局 [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` 对应已发布世界的 ID，存储目录的具体布局见[文件存储](file-storage.md)。

## 世界权限与访问检查 [#relation-to-access-checks]

[权限与访问控制](permissions.md)介绍的链接器划分、所有者检查和作用域检查仍然适用，世界权限是在此基础上增加的一层限制。道具链接器未提供任何 `FileStorage` 函数，因此世界权限无法为道具或 avatar 开放文件存储。

## 当前权限的读取 [#reading-the-current-state]

模块侧 API 通过 `WorldPermissions.CurrentPermissions` 提供当前权限集合。通常只需发起一次请求，再通过 `OnWorldPermissionsChanged` 处理权限状态。加载世界时也会触发一次该事件，供脚本处理已保存的权限设置。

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

## 源码参考 [#source]

| 类型 | 用途 |
|------|------|
| `WasmWorldPermissions` | 表示宿主侧的权限集合。 |
| `WorldPermissionsManager` | 负责加载和保存权限，并将权限提示限制为每次会话最多一次。 |
| `WorldPermissionsBindings` | 为 `WorldPermissions_fn_Request_1` 提供绑定。 |
| `WorldPermissionsMarshalStruct` | 用于在模块与宿主之间传递权限的结构体，也负责检查域名是否以 `https://` 开头。 |
| `WasmPermissionsPage` | 提供权限界面，并定义存储配额滑动条的档位。 |
| `WasmScripting.WorldPermissions` | 提供模块侧的世界权限 API。 |

## 相关文档 [#related]

需要了解始终适用的检查规则，可查阅[权限与访问控制](permissions.md)。取得授权后可调用的 API 见[文件存储](file-storage.md)。同一实例内的[网络通信](networking.md)无需申请世界权限。
