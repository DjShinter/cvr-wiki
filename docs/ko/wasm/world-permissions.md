---
title: 월드 권한
description: CVR 월드 스크립트가 사용자에게 요청할 수 있는 추가 권한입니다. 사용자 ID 접근, 파일 저장소, 저장소 할당량, HTTP 도메인 등이 포함됩니다.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

월드 스크립트의 일부 기능은 사용자가 권한을 승인해야 사용할 수 있습니다. 스크립트는 `WorldPermissions.Request(...)`로 실제 사용자 ID에 대한 접근, 파일 저장소와 할당량, 원시 파일 읽기 또는 HTTPS 도메인 목록을 요청합니다. 사용자는 권한 페이지에서 요청을 검토합니다. 승인 여부는 로컬 애플리케이션 데이터 폴더 아래 `ChilloutVR/WorldData/{worldId}/WasmPermissions.json`에 월드별로 저장됩니다. 이 API는 월드 링커에만 바인딩되어 있어 프롭과 아바타에서는 사용할 수 없습니다.

## 권한 세트

권한 세트는 게스트 측에서 `WasmScripting.WorldPermissions`(`WasmScripting.WorldPermissions`), 호스트 측에서 `WasmWorldPermissions`로 표현됩니다.

| 필드 | 게스트 기본값 | 동작 |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | 권한이 없으면 `Player.GetUserId()`는 `Guid.Empty`를 문자열로 반환합니다. `GetUsername()`은 이 권한과 관계없이 사용할 수 있습니다. |
| `FileStorageApiAllowed` | `false` | 권한이 없으면 모든 `FileStorage` 호출에서 예외가 발생합니다. |
| `FileStorageReadRawFiles` | `false` | 파일을 읽을 때 저장소 데이터에 없으면 사용자가 월드의 `LocalStorage` 폴더에 넣은 일반 파일도 찾습니다. 현재 게임 빌드에서는 새 파일을 만들 때도 이 권한이 필요합니다. 자세한 내용은 [파일 저장소](file-storage.md#differences-in-the-current-game-build)를 참고하세요. |
| `FileStorageStorageLimit` | `4194304` (4 MB) | 바이트 단위의 할당량입니다. |
| `HttpApiAllowed` | `false` | 값이 저장되고 브로드캐스트됩니다. 이 빌드에는 HTTP 호스트 바인딩이 없습니다. |
| `HttpAllowedDomains` | 없음 | 각 항목은 `https://`로 시작해야 합니다. 이 조건을 어기면 요청 시 "only https protocol is allowed in http api" 예외가 발생합니다. |

저장된 권한 파일이 없는 월드에서는 호스트가 새 `WasmWorldPermissions`를 사용합니다. 사용자가 요청을 적용하기 전까지는 모든 플래그가 꺼져 있고 저장소 할당량은 0입니다.

## 권한 요청 과정

1. 월드 로드 단계에서 사용자 제작 월드의 `CVRGameEventSystem.World.OnWorldLoad`가 발생하면 `WorldPermissionsManager`가 `WasmPermissions.json`을 불러옵니다. 파일이 없으면 비어 있는 기본값을 사용합니다. 이어서 `OnPermissionsChanged` 이벤트를 발생시키고 이번 세션에서 요청을 표시했는지 기록하는 플래그를 초기화합니다. `OnWorldPermissionsChanged`를 정의한 월드 VM은 현재 권한 상태를 받습니다.
2. 스크립트가 `WorldPermissions.Request(permissions)`를 호출해 권한을 요청합니다. 이 호출을 받는 호스트 함수는 `WorldPermissions_fn_Request_1(structPtr)`입니다. 이 함수는 `CVR` 모듈에 있으며 월드 링커에만 바인딩됩니다. 함수는 게스트 메모리에서 `WorldPermissionsMarshalStruct`를 읽고 변환합니다.
3. `RequestNewPermissions`는 이번 세션에 권한 요청을 표시한 적이 없고 요청이 현재 권한 세트와 다를 때만 페이지를 엽니다(`IsContentsSame`). 따라서 월드가 로드될 때마다 권한 요청을 최대 한 번 표시할 수 있습니다.
4. 사용자는 `WasmPermissionsPage`에서 각 플래그의 토글, 저장소 슬라이더, 읽기 전용으로 표시된 요청 도메인 목록, 저장소 폴더를 여는 버튼, Apply 버튼을 확인할 수 있습니다.
5. 사용자가 Apply를 누르면 `AcceptPermissions`가 `WasmPermissions.json`에 권한을 저장합니다. 저장 대상이 현재 월드라면 `OnPermissionsChanged`를 발생시키고 `CurrentPermissions`를 새 권한 세트로 바꿉니다.
6. 권한을 브로드캐스트할 때 VM은 게스트 익스포트인 `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`를 호출합니다. 게스트는 `OnWorldPermissionsChanged`를 정의한 모든 비헤이비어에 이벤트를 전달합니다. 이 알림은 월드 VM만 구독합니다.

## 저장소 슬라이더

`WasmPermissionsPage`의 슬라이더에서는 1 KB부터 16 GB(`17179869184` 바이트)까지 정해진 46단계 중 하나를 선택할 수 있습니다.

## 디스크에 저장되는 파일

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}`는 게시된 월드의 ID입니다. 저장소 구조는 [파일 저장소](file-storage.md)에서 설명합니다.

## 접근 검사와의 관계

월드 권한은 월드 링커와 프롭 링커의 구분, 그리고 [권한](permissions.md)에서 설명하는 소유자 및 범위 검사에 더해 적용됩니다. 프롭 링커에는 `FileStorage` 함수가 없으므로 월드 권한을 받아도 프롭이나 아바타에서 파일 저장소를 사용할 수 없습니다.

## 현재 권한 상태 읽기

게스트 API에서는 `WorldPermissions.CurrentPermissions`로 현재 권한 세트를 읽을 수 있습니다. 일반적으로 권한을 한 번 요청한 뒤 `OnWorldPermissionsChanged`에서 결과를 처리합니다. 이 이벤트는 월드가 로드될 때도 저장된 권한 상태를 전달하기 위해 한 번 발생합니다.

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

## 소스

| 타입 | 역할 |
|------|------|
| `WasmWorldPermissions` | 호스트 측 권한 세트입니다. |
| `WorldPermissionsManager` | 권한을 불러오고 저장하며 세션마다 최대 한 번 요청을 표시합니다. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`을 바인딩합니다. |
| `WorldPermissionsMarshalStruct` | 게스트와 호스트 사이에서 권한을 전달하는 구조체로, `https://`를 검사합니다. |
| `WasmPermissionsPage` | 권한 UI와 슬라이더의 단계별 값을 정의합니다. |
| `WasmScripting.WorldPermissions` | 게스트 API입니다. |

## 관련 문서

[권한](permissions.md)에서는 항상 적용되는 접근 검사를, [파일 저장소](file-storage.md)에서는 월드 권한을 받으면 사용할 수 있는 API를 설명합니다. 같은 인스턴스 안에서 사용하는 [네트워킹](networking.md)에는 월드 권한이 필요하지 않습니다.
