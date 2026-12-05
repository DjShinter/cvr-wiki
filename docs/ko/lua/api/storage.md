---
title: "저장소"
description: "전역 항목 Storage로 로컬 플레이어의 컴퓨터에 콘텐츠별 공개 JSON 저장소와 암호화된 비공개 저장소를 두고, 다른 콘텐츠의 공개 저장소를 읽습니다."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage`를 사용하면 게임을 종료했다가 다시 실행해도 스크립트에서 이전 데이터를 불러올 수 있습니다. `Storage.Public`과 `Storage.Private`는 현재 아바타, 프롭, 월드에 해당하는 키와 값을 로컬 플레이어의 컴퓨터에 저장합니다. 콘텐츠 소유자만 쓸 수 있습니다. 게임이 변경 사항을 자동으로 디스크에 기록하므로 `Save()` 같은 메서드는 따로 제공하지 않습니다.

## 저장소의 동작 방식 [#how-storage-works]

각 클라이언트는 자체 파일을 관리합니다. 저장소는 로컬 사용자와 에셋 ID 하나에 속하므로 플레이어마다 데이터 사본이 따로 있습니다. 다른 사람이 착용한 아바타의 스크립트도 해당 아바타에 대해 로컬 플레이어의 파일을 읽습니다. 아바타를 착용한 사람의 파일에는 접근하지 않습니다.

파일은 게임의 영구 데이터 폴더 안에 있는 `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`에 있습니다. 공개 저장소의 파일명은 `public.json`, 비공개 저장소의 파일명은 `private.dat`입니다.

| 콘텐츠 | 저장소당 용량 제한 |
| --- | --- |
| 아바타 | 100 KiB (102400바이트) |
| 프롭 | 100 KiB (102400바이트) |
| 월드 | 4 MiB (4194304바이트) |

용량을 계산할 때는 저장한 데이터만 셉니다. 헤더와 암호화에 필요한 추가 용량은 포함하지 않습니다.

### 저장 [#saving]

변경 사항은 게임이 파일에 기록할 때까지 메모리에 남아 있습니다. 게임은 5초마다 기록할 내용이 있는지 확인하고, 변경된 저장소당 30초에 최대 한 번 기록합니다. 해당 저장소를 쓰는 마지막 스크립트가 사라지거나 게임을 종료할 때도 저장합니다.

### 작업별 권한 [#who-can-do-what]

| 작업 | 허용 조건 |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | 항상 허용됩니다. |
| `Set*`, `Clear()` | 로컬 플레이어가 스크립트의 소유자일 때 허용됩니다. 모든 월드 스크립트, 내가 착용한 아바타, 내가 소환한 프롭이 이에 해당합니다. |
| `Storage.Private` | 쓰기와 같은 규칙이 적용됩니다. 다른 플레이어의 아바타나 프롭에 있는 스크립트가 비공개 저장소를 읽으려 하면 예외가 발생합니다. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | 저장소 오브젝트가 스크립트가 속한 콘텐츠의 것이어야 합니다. |

## 전역 항목 Storage [#storage-global]

| 멤버 | 설명 |
| --- | --- |
| `Storage.Public` | [공개 저장소](#public-bin)입니다. |
| `Storage.Private` | [비공개 저장소](#private-bin)입니다. |
| `Storage.GetPublicStorage(contentType, assetGuid)` | 다른 콘텐츠의 [읽기 전용 공개 저장소](#read-only-public-bin)입니다. |

## 저장소 멤버 [#bin-members]

두 저장소에서 같은 멤버를 사용할 수 있습니다.

### 속성 [#properties]

| 이름 | 타입 | 설명 |
| --- | --- | --- |
| `HasData` | `bool` | 파일을 찾아 불러왔는지 나타냅니다. |
| `SizeAllowed` | `int` | 이 저장소에 허용된 바이트 수입니다. 위 표를 참고하세요. |
| `CurrentSize` | `int` | 현재 사용 중인 바이트 수입니다. |
| `Path` | `string` | 파일의 전체 경로입니다. |
| `IsEncrypted` | `bool` | 비공개 저장소는 `true`, 공개 저장소는 `false`입니다. |

### 메서드 [#methods]

| 이름 | 설명 |
| --- | --- |
| `GetBoolean(string key) : bool?` | 값을 불리언으로 반환합니다. 값이 없으면 `nil`을 반환합니다. |
| `GetNumber(string key) : number?` | 값을 숫자로 반환합니다. 값이 없으면 `nil`을 반환합니다. |
| `GetString(string key) : string?` | 값을 문자열로 반환합니다. 값이 없으면 `nil`을 반환합니다. |
| `GetTable(string key) : table?` | 값을 테이블로 반환합니다. 값이 없으면 `nil`을 반환합니다. |
| `HasValue(string key) : bool` | 키가 있는지 반환합니다. |
| `SetBoolean(string key, bool? value) : void` | 불리언 값을 설정합니다. `nil`을 전달하면 키를 삭제합니다. |
| `SetNumber(string key, number? value) : void` | 숫자를 설정합니다. `nil`을 전달하면 키를 삭제합니다. |
| `SetString(string key, string? value) : void` | 문자열을 설정합니다. `nil`을 전달하면 키를 삭제합니다. |
| `SetTable(string key, table? value) : void` | 테이블을 설정합니다. `nil`을 전달하면 키를 삭제합니다. |
| `Clear() : void` | 모든 키를 삭제합니다. |

:::caution
`SetTable`은 테이블과 그 안에 중첩된 테이블에서 `nil`, 숫자, 불리언, 문자열, 테이블에 해당하지 않는 값을 오류 없이 제거합니다. 함수, 코루틴, 사용자 데이터는 저장되지 않습니다.
:::

## 공개 저장소 [#public-bin]

`Storage.Public`은 평문 JSON으로 저장됩니다. 사용자가 직접 편집할 설정이나 다른 콘텐츠에서 읽을 데이터를 여기에 두세요.

## 비공개 저장소 [#private-bin]

`Storage.Private`는 암호화된 바이너리 형식으로 저장됩니다. 점수나 진행 상황처럼 사용자가 쉽게 수정하면 곤란한 상태를 저장하는 데 사용하세요. 파일은 사용자의 컴퓨터에 있으므로 암호화해도 변조될 수 있습니다. 자세한 내용은 [보안](../security#persistence)을 참고하세요.

## 읽기 전용 공개 저장소 [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)`는 다른 에셋의 공개 저장소를 읽기 전용으로 엽니다. 반환된 저장소에서는 `HasData`, `HasValue`, `Get*` 메서드만 사용할 수 있습니다. 파일이 없으면 `HasData`가 `false`이고, GUID 문자열이 유효하지 않으면 오류가 발생합니다.

`contentType`은 `CVR.CVRContentType` 값이므로 먼저 `CVR` 모듈을 불러오세요.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

사용할 수 있는 값은 `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable`, `CVR.CVRContentType.World`입니다.

전체 스크립트는 [데이터 저장 예제](../examples/persistence)를 참고하세요.
