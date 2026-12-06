---
title: 월드 권한
description: CVR 월드 스크립트가 사용자에게 요청할 수 있는 추가 권한으로, 사용자 ID 접근, 파일 저장소와 할당량, HTTP 도메인 등을 다룹니다.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

월드 스크립트의 일부 기능은 사용자가 권한을 승인한 뒤에만 동작합니다. 스크립트에서 `WorldPermissions.Request(...)`를 호출해 실제 사용자 ID에 대한 접근, 파일 저장소와 할당량, 원시 파일 읽기 또는 HTTPS 도메인 목록을 요청하면, 사용자가 권한 페이지에서 요청 내용을 검토합니다. 사용자가 결정한 권한 설정은 로컬 애플리케이션 데이터 폴더 아래 `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`에 월드별로 저장됩니다. 이 API는 월드 링커에만 바인딩되므로 프롭이나 아바타에서는 사용할 수 없습니다.

## 권한 세트 [#the-permission-set]

게스트 측 권한 세트의 타입은 `WasmScripting.WorldPermissions`입니다. 아래 표에서는 `WasmScripting.WorldPermissions`의 필드와 기본값을 확인할 수 있습니다. 호스트에서는 권한 세트를 `WasmWorldPermissions`로 표현합니다.

| 필드 | 게스트 기본값 | 동작 |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | 이 권한이 없으면 `Player.GetUserId()`는 `Guid.Empty`를 문자열로 반환하며, `GetUsername()`에는 이 권한이 필요하지 않습니다. |
| `FileStorageApiAllowed` | `false` | 이 권한 없이 `FileStorage`의 어느 함수를 호출해도 예외가 발생합니다. |
| `FileStorageReadRawFiles` | `false` | 저장소 데이터에서 읽을 파일을 찾지 못하면 사용자가 월드의 `LocalStorage` 폴더에 넣은 일반 파일까지 읽을 수 있게 합니다. 현재 게임 빌드에서는 새 파일을 만들 때도 이 권한이 필요하며, 자세한 동작은 [파일 저장소](file-storage.md#differences-in-the-current-game-build)에서 확인할 수 있습니다. |
| `FileStorageStorageLimit` | `4194304` (4 MB) | 저장소 할당량을 바이트 단위로 지정합니다. |
| `HttpApiAllowed` | `false` | 플래그 값은 저장되며 브로드캐스트에도 포함됩니다. 현재 빌드에는 HTTP 호스트 바인딩이 없습니다. |
| `HttpAllowedDomains` | 없음 | 모든 항목이 `https://`로 시작해야 하며, 하나라도 이 조건을 충족하지 않으면 요청할 때 "only https protocol is allowed in http api" 예외가 발생합니다. |

위 표는 게스트의 기본값입니다. 월드에 저장된 권한 파일이 없으면 호스트는 새 `WasmWorldPermissions`를 사용하므로, 사용자가 요청을 적용하기 전까지 모든 플래그가 꺼져 있고 저장소 할당량은 0입니다.

## 권한 요청 처리 순서 [#request-flow]

1. 사용자 제작 월드를 로드하면서 `CVRGameEventSystem.World.OnWorldLoad`가 발생하면 `WorldPermissionsManager`에서 `WasmPermissions.json`을 불러오고, 파일이 없으면 비어 있는 기본값을 사용합니다. 이어서 `OnPermissionsChanged`를 발생시키고 세션 내 요청 표시 여부를 기록하는 플래그를 초기화합니다. `OnWorldPermissionsChanged`를 정의한 월드 VM에는 현재 권한 상태가 전달됩니다.
2. 스크립트에서 `WorldPermissions.Request(permissions)`를 호출해 권한을 요청합니다. 이 호출을 처리하는 `WorldPermissions_fn_Request_1(structPtr)`는 `CVR` 모듈의 호스트 함수로, 월드 링커에만 바인딩되며 게스트 메모리에서 `WorldPermissionsMarshalStruct`를 읽어 변환합니다.
3. `RequestNewPermissions`에서 이번 세션에 요청을 표시한 적이 없고, 요청이 현재 권한 세트와 다를 때만 권한 페이지를 엽니다. 권한 세트가 같은지는 `IsContentsSame`으로 비교합니다. 따라서 월드를 한 번 로드할 때 요청을 최대 한 번만 표시합니다.
4. `WasmPermissionsPage`에서 플래그별 토글과 저장소 슬라이더, 요청한 도메인의 읽기 전용 목록, 저장소 폴더 열기 버튼과 Apply 버튼을 표시합니다.
5. Apply를 누르면 `AcceptPermissions`에서 권한을 `WasmPermissions.json`에 저장합니다. 현재 월드의 권한을 저장한 경우에는 `OnPermissionsChanged`를 발생시키고 `CurrentPermissions`를 새 권한 세트로 바꿉니다.
6. 권한을 브로드캐스트할 때 VM에서 게스트 익스포트 `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`를 호출하고, 게스트에서 `OnWorldPermissionsChanged`를 정의한 모든 비헤이비어에 이벤트를 전달합니다. 이 이벤트를 구독하는 VM은 월드 VM뿐입니다.

## 저장소 슬라이더 [#storage-slider]

`WasmPermissionsPage`의 슬라이더 값은 1 KB부터 16 GB(`17179869184`바이트)까지 미리 정해 둔 46단계 중 하나로 맞춰집니다.

## 디스크의 파일 배치 [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` 자리에는 게시된 월드의 ID가 들어가며, 그 아래 파일을 배치하는 방식은 [파일 저장소](file-storage.md)에 나와 있습니다.

## 접근 검사와의 관계 [#relation-to-access-checks]

월드 링커와 프롭 링커가 각각 제공하는 기능과 [권한](permissions.md)에 나오는 소유자 검사 및 범위 검사는 그대로 적용되며, 월드 권한은 그 위에 추가로 적용됩니다. 프롭 링커에는 `FileStorage` 함수가 하나도 없으므로 월드 권한으로 프롭이나 아바타에 파일 저장소를 허용할 수 없습니다.

## 현재 권한 조회 [#reading-the-current-state]

게스트 API에서 현재 권한 세트는 `WorldPermissions.CurrentPermissions`로 읽습니다. 일반적으로 권한을 한 번 요청한 뒤 `OnWorldPermissionsChanged`에서 권한 상태에 맞춰 처리하며, 이 이벤트는 월드를 로드할 때도 한 번 발생해 저장된 권한 상태를 전달합니다.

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

## 소스 [#source]

| 타입 | 역할 |
|------|------|
| `WasmWorldPermissions` | 호스트에서 사용하는 권한 세트 |
| `WorldPermissionsManager` | 권한 설정을 불러오고 저장하며, 세션당 요청 표시를 한 번으로 제한합니다. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`의 바인딩을 제공합니다. |
| `WorldPermissionsMarshalStruct` | 게스트와 호스트 사이에 권한을 전달하고 도메인이 `https://`로 시작하는지 검사하는 구조체입니다. |
| `WasmPermissionsPage` | 권한 화면을 표시하고 슬라이더에서 선택할 수 있는 값을 정의합니다. |
| `WasmScripting.WorldPermissions` | 게스트 측 월드 권한 API |

## 관련 문서 [#related]

항상 적용되는 접근 검사는 [권한](permissions.md)에, 월드 권한으로 사용할 수 있게 되는 API는 [파일 저장소](file-storage.md)에 나와 있습니다. 인스턴스 내 [네트워킹](networking.md)은 월드 권한 없이 동작합니다.
