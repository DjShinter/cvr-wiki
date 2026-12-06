---
title: "저장소"
description: "전역 항목 Storage는 로컬 플레이어의 컴퓨터에 콘텐츠별 공개 JSON 저장소와 암호화된 비공개 저장소를 제공하며, 다른 콘텐츠의 공개 저장소는 읽기 전용으로 엽니다."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "563efb600b54"
---

`Storage`를 사용하면 스크립트에서 저장한 데이터를 다음 세션에도 불러올 수 있습니다. `Storage.Public`과 `Storage.Private`는 스크립트가 속한 아바타, 프롭 또는 월드의 데이터를 키와 값의 쌍으로 로컬 플레이어의 컴퓨터에 보관하며, 해당 콘텐츠의 소유자만 쓸 수 있습니다. 게임이 변경 사항을 디스크에 자동으로 기록하므로 별도의 `Save()` 메서드는 제공하지 않습니다.

## 저장소 동작 [#how-storage-works]

클라이언트는 저마다 별도의 파일을 관리합니다. 각 저장소는 로컬 사용자와 하나의 에셋 ID에 연결되므로 같은 콘텐츠라도 플레이어마다 별도의 데이터 사본을 사용합니다. 따라서 다른 플레이어가 착용한 아바타에서 스크립트가 실행되어도 착용자의 파일 대신 해당 아바타에 대한 로컬 플레이어의 파일을 읽습니다.

저장소 파일은 게임의 영구 데이터 폴더 아래 `Persistence/<your user id>/<Avatars|Props|Worlds>/<asset id>/`에 있습니다. 공개 저장소는 `public.json`, 비공개 저장소는 `private.dat`에 저장됩니다.

| 콘텐츠 | 저장소당 용량 제한 |
| --- | --- |
| 아바타 | 100 KiB(102,400바이트) |
| 프롭 | 100 KiB(102,400바이트) |
| 월드 | 4 MiB(4,194,304바이트) |

저장소의 용량 제한에는 데이터 자체만 반영되며, 헤더와 암호화에 드는 추가 용량은 포함되지 않습니다.

### 저장 [#saving]

변경 사항은 게임이 파일에 기록할 때까지 메모리에 남아 있습니다. 게임은 5초마다 기록할 변경 사항이 있는지 확인하되, 변경된 저장소 하나당 30초에 한 번까지만 파일에 씁니다. 저장소를 사용하던 마지막 스크립트가 사라지거나 게임이 종료될 때도 파일에 기록합니다.

### 작업별 권한 [#who-can-do-what]

| 작업 | 허용 조건 |
| --- | --- |
| `Get*`, `HasValue`, `CurrentSize`, `IsEncrypted` | 항상 허용 |
| `Set*`, `Clear()` | 스크립트의 소유자가 로컬일 때 허용됩니다. 모든 월드 스크립트와 로컬 플레이어가 착용한 아바타 또는 소환한 프롭의 스크립트가 이에 해당합니다. |
| `Storage.Private` | 쓰기와 같은 조건을 따르므로 다른 플레이어의 아바타나 프롭에서 실행되는 스크립트가 비공개 저장소를 읽으려 하면 예외가 발생합니다. |
| `HasData`, `Path`, `SizeAllowed`, `GetPublicStorage` | 저장소 오브젝트와 스크립트가 같은 콘텐츠에 속할 때만 허용됩니다. |

## 전역 항목 Storage [#storage-global]

| 멤버 | 설명 |
| --- | --- |
| `Storage.Public` | [공개 저장소](#public-bin) |
| `Storage.Private` | [비공개 저장소](#private-bin) |
| `Storage.GetPublicStorage(contentType, assetGuid)` | 다른 콘텐츠의 [읽기 전용 공개 저장소](#read-only-public-bin)를 엽니다. |

## 저장소 멤버 [#bin-members]

공개 저장소와 비공개 저장소의 멤버는 같습니다.

### 속성 [#properties]

| 이름 | 타입 | 설명 |
| --- | --- | --- |
| `HasData` | `bool` | 저장 파일을 찾아 불러왔는지 여부 |
| `SizeAllowed` | `int` | 저장소 하나에 허용되는 최대 바이트 수입니다. 콘텐츠 유형별 한도는 위 표에 나와 있습니다. |
| `CurrentSize` | `int` | 현재 사용 중인 용량(바이트) |
| `Path` | `string` | 저장 파일의 전체 경로 |
| `IsEncrypted` | `bool` | 저장소가 비공개이면 `true`, 공개이면 `false`를 반환합니다. |

### 메서드 [#methods]

| 이름 | 설명 |
| --- | --- |
| `GetBoolean(string key) : bool?` | 해당 키의 값을 불리언으로 반환하며, 키가 없으면 `nil`을 반환합니다. |
| `GetNumber(string key) : number?` | 해당 키의 값을 숫자로 반환하며, 키가 없으면 `nil`을 반환합니다. |
| `GetString(string key) : string?` | 해당 키의 값을 문자열로 반환하며, 키가 없으면 `nil`을 반환합니다. |
| `GetTable(string key) : table?` | 해당 키의 값을 테이블로 반환하며, 키가 없으면 `nil`을 반환합니다. |
| `HasValue(string key) : bool` | 지정한 키가 저장소에 있는지 반환합니다. |
| `SetBoolean(string key, bool? value) : void` | 지정한 키에 불리언 값을 저장하며, `nil`을 넘기면 해당 키를 삭제합니다. |
| `SetNumber(string key, number? value) : void` | 지정한 키에 숫자를 저장하며, `nil`을 넘기면 해당 키를 삭제합니다. |
| `SetString(string key, string? value) : void` | 지정한 키에 문자열을 저장하며, `nil`을 넘기면 해당 키를 삭제합니다. |
| `SetTable(string key, table? value) : void` | 지정한 키에 테이블을 저장하며, `nil`을 넘기면 해당 키를 삭제합니다. |
| `Clear() : void` | 저장소의 키를 모두 삭제합니다. |

:::caution
`SetTable`은 테이블과 그 안에 중첩된 테이블에서 `nil`, 숫자, 불리언, 문자열, 테이블에 해당하는 값만 남기고 나머지는 별도의 알림 없이 제외합니다. 따라서 함수와 코루틴, Lua의 userdata 값은 저장되지 않습니다.
:::

## 공개 저장소 [#public-bin]

`Storage.Public`의 데이터는 평문 JSON으로 저장되므로, 사용자가 직접 편집할 수 있게 둘 설정이나 다른 콘텐츠에서 읽을 데이터를 저장하는 데 적합합니다.

## 비공개 저장소 [#private-bin]

`Storage.Private`는 데이터를 암호화된 바이너리 형식으로 저장하며, 점수나 진행 상황처럼 사용자가 쉽게 수정하지 못하게 할 값에 적합합니다. 다만 파일은 여전히 사용자의 컴퓨터에 있으므로 암호화만으로 변조를 막을 수 있다고 가정해서는 안 됩니다. 자세한 내용은 [보안 가이드의 데이터 저장 항목](../security#persistence)에 나와 있습니다.

## 읽기 전용 공개 저장소 [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)`로 다른 에셋의 공개 저장소를 읽기 전용으로 열 수 있습니다. 이때 반환되는 저장소에서 사용할 수 있는 멤버는 `HasData`, `HasValue`, `Get*` 메서드뿐입니다. 저장 파일이 없으면 `HasData`는 `false`이며, GUID 문자열 자체가 유효하지 않으면 오류가 발생합니다.

`contentType`에는 `CVR.CVRContentType` 값을 넘겨야 하므로 먼저 `CVR` 모듈을 불러옵니다.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

콘텐츠 유형에는 `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable`, `CVR.CVRContentType.World` 중 하나를 사용합니다.

전체 스크립트는 [데이터 저장 예제](../examples/persistence)에 나와 있습니다.
