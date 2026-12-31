---
title: "Storage"
description: "전역 항목 Storage는 로컬 플레이어의 컴퓨터에 콘텐츠별 공개 JSON 저장소와 암호화된 비공개 저장소를 두며 다른 콘텐츠의 공개 저장소를 읽기 전용으로 열 수 있습니다."
tags: [lua, api, persistence]
source: "ABI_RC.Scripting.Persistence.PersistenceCollection (Assembly-CSharp.dll)"
sourceHash: "3bd1ad1763e7"
---

`Storage`를 사용하면 스크립트가 설정, 최고 점수, 월드 진행 상황 등을 저장해 다음 접속 때도 사용할 수 있습니다. `Storage.Public`과 `Storage.Private`는 해당 아바타, 프롭 또는 월드의 데이터를 키와 값으로 저장하는 저장소입니다. 로컬 플레이어의 컴퓨터에 저장되며 콘텐츠 소유자만 데이터를 쓸 수 있습니다. 게임이 변경 사항을 자동으로 디스크에 기록하므로 별도로 호출하는 `Save()` 메서드는 없습니다.

## 저장소 동작 방식 [#how-storage-works]

각 플레이어의 컴퓨터에 별도로 파일을 보관하며 네트워크로 공유되는 데이터는 없습니다. 저장소는 로컬 사용자와 하나의 에셋 ID에 귀속되므로 플레이어마다 해당 콘텐츠의 데이터가 따로 저장됩니다. 아바타와 프롭의 실행 토글을 끈 경우 특히 주의해야 합니다. 다른 플레이어의 아바타에서 실행 중인 스크립트도 착용자의 파일 대신 로컬 플레이어의 해당 아바타 파일을 읽습니다.

파일은 게임의 데이터 폴더(Windows에서는 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\`) 아래 `Persistence\<your user id>\<Avatars|Props|Worlds>\<asset id>\`에 있습니다. 공개 저장소는 `public.json`이고 비공개 저장소는 `private.dat`입니다. 스크립트에서는 `Storage.Public.Path`로 전체 경로를 얻을 수 있습니다.

| 콘텐츠 | 저장소별 용량 한도 |
| --- | --- |
| 아바타 | 100 KiB(102400바이트) |
| 프롭 | 100 KiB(102400바이트) |
| 월드 | 4 MiB(4194304바이트) |

용량 한도에는 스크립트가 저장한 데이터만 포함됩니다. 헤더와 암호화로 늘어난 용량은 포함되지 않습니다.

### 저장 [#saving]

게임이 디스크에 기록하기 전까지 변경 사항은 메모리에 남아 있습니다. 게임은 5초마다 변경 사항을 확인하고 저장소마다 변경된 내용을 최대 30초에 한 번 기록합니다. 해당 저장소를 사용하는 마지막 스크립트가 사라질 때(프롭을 삭제하거나 아바타 또는 월드의 로드를 해제할 때)와 게임을 종료할 때도 저장합니다. 게임이 비정상 종료되면 마지막 저장 이후의 변경 사항은 사라집니다.

### 작업별 권한 [#who-can-do-what]

| 작업 | 허용 조건 |
| --- | --- |
| `Storage.Public`의 `Get*`, `HasValue`, `HasData`, `CurrentSize`, `SizeAllowed`, `Path`, `IsEncrypted` | 항상 허용됩니다. |
| 두 저장소의 `Set*`와 `Clear()` | 로컬 플레이어가 콘텐츠를 소유하는 경우입니다. 모든 월드 스크립트, 로컬 플레이어가 착용한 아바타나 소환한 프롭이 해당합니다. |
| 읽기를 포함한 `Storage.Private`의 모든 작업 | 마찬가지로 소유자만 허용됩니다. 다른 플레이어의 아바타나 프롭에서는 `Storage.Private`를 읽기만 해도 오류가 발생합니다. |
| `Storage.GetPublicStorage(...)` | 항상 허용됩니다. |

실행 토글이 켜져 있으면 소유자만 아바타나 프롭 스크립트를 실행하므로 토글을 끌 때만 이러한 권한 제한에 주의하면 됩니다. 토글에 관한 설명은 [컨텍스트와 권한](./context-and-permissions)에 나와 있습니다.

## 전역 항목 Storage [#storage-global]

| 멤버 | 설명 |
| --- | --- |
| `Storage.Public` | [공개 저장소](#public-bin) |
| `Storage.Private` | [비공개 저장소](#private-bin) |
| `Storage.GetPublicStorage(contentType, assetGuid)` | 다른 콘텐츠의 [읽기 전용 공개 저장소](#read-only-public-bin) |

## 저장소 멤버 [#bin-members]

두 저장소는 같은 멤버를 제공합니다.

### 속성 [#properties]

| 이름 | 타입 | 설명 |
| --- | --- | --- |
| `HasData` | `bool` | 파일을 찾아 로드했는지 여부 |
| `SizeAllowed` | `int` | 해당 저장소에 허용되는 바이트 수(위 표 참고) |
| `CurrentSize` | `int` | 게임에서 마지막으로 저장했을 때의 데이터 용량입니다. 공개 저장소는 파일을 로드할 때도 이 값을 설정하며 비공개 저장소는 처음 저장할 때까지 `0`으로 표시됩니다. `Set*`를 호출해도 값은 바뀌지 않습니다. |
| `Path` | `string` | 파일의 전체 경로 |
| `IsEncrypted` | `bool` | 비공개 저장소는 `true`, 공개 저장소는 `false` |

### 메서드 [#methods]

| 이름 | 설명 |
| --- | --- |
| `GetBoolean(string key) : bool?` | 값을 불리언으로 반환하고, 값이 없으면 `nil`을 반환합니다. |
| `GetNumber(string key) : number?` | 값을 숫자로 반환하고, 값이 없으면 `nil`을 반환합니다. |
| `GetString(string key) : string?` | 값을 문자열로 반환하고, 값이 없으면 `nil`을 반환합니다. |
| `GetTable(string key) : table?` | 값을 테이블로 반환하고, 값이 없으면 `nil`을 반환합니다. |
| `HasValue(string key) : bool` | 지정한 키가 있는지 확인합니다. |
| `SetBoolean(string key, bool? value) : void` | 불리언 값을 설정하며 `nil`을 넘기면 키를 삭제합니다. |
| `SetNumber(string key, number? value) : void` | 숫자를 설정하며 `nil`을 넘기면 키를 삭제합니다. |
| `SetString(string key, string? value) : void` | 문자열을 설정하며 `nil`을 넘기면 키를 삭제합니다. |
| `SetTable(string key, table? value) : void` | 테이블의 복사본을 저장하며 `nil`을 넘기면 키를 삭제합니다. |
| `Clear() : void` | 모든 키를 삭제합니다. |

:::caution
`SetTable`은 테이블과 그 안에 중첩된 테이블에서 `nil`, 숫자, 불리언, 문자열, 테이블을 제외한 값을 별도 메시지 없이 제거합니다. 함수, 코루틴, 벡터나 GameObject 같은 userdata는 저장되지 않으므로 `Vector3` 자체를 저장하는 대신 각 성분인 `x`, `y`, `z`를 숫자로 저장합니다.

테이블의 인덱스 `1`에 항목이 있으면 `SetTable`은 리스트 부분(`[1]`, `[2]` 등 처음으로 비어 있는 인덱스 앞까지)만 남기고 이름이 붙은 키를 포함한 그 외의 키를 모두 제거합니다. 중첩된 테이블에도 같은 규칙이 적용됩니다. `{ items = {1, 2, 3}, count = 3 }`처럼 리스트와 이름이 붙은 필드는 별도 테이블에 둡니다.
:::

`SetTable`은 복사본을 저장하므로 이후 원래 테이블을 변경해도 저장된 데이터에 반영되지 않습니다. 테이블을 변경한 뒤 다시 `SetTable`을 호출합니다.

## 공개 저장소 [#public-bin]

`Storage.Public`은 평문 JSON으로 저장됩니다. 사용자가 직접 편집할 수 있는 설정이나 다른 콘텐츠에서도 읽어야 하는 데이터를 저장하기에 적합합니다.

## 비공개 저장소 [#private-bin]

`Storage.Private`는 암호화된 바이너리 형식이며 점수나 진행 상황처럼 사용자가 쉽게 수정하지 못하게 할 상태를 저장할 때 사용합니다. 파일은 여전히 사용자의 컴퓨터에 있으므로 변조를 완전히 막을 수 있다고 가정해서는 안 됩니다([보안 가이드](../security#persistence) 참고).

## 읽기 전용 공개 저장소 [#read-only-public-bin]

`Storage.GetPublicStorage(contentType, assetGuid)`로 다른 에셋의 공개 저장소를 읽기 전용으로 엽니다. 예를 들어 프롭에서 월드가 같은 플레이어용으로 저장한 설정을 읽을 수 있습니다. 반환된 저장소에서는 `HasData`, `HasValue`, `Get*` 메서드만 사용할 수 있습니다. 파일이 없으면 `HasData`는 `false`입니다. 유효한 GUID가 아닌 문자열을 넘기면 오류가 발생해 스크립트가 중단되므로 사용자 입력을 그대로 전달하지 않습니다.

`contentType`은 `CVR.CVRContentType` 값이므로 먼저 `CVR` 모듈을 불러옵니다.

```lua
CVR = require("CVR")

local bin = Storage.GetPublicStorage(CVR.CVRContentType.Spawnable, "f566d0c9-155a-4280-9eb6-7792f66b5597")
if bin.HasData then
    print(bin.GetNumber("num"))
end
```

사용할 수 있는 값은 `CVR.CVRContentType.Avatar`, `CVR.CVRContentType.Spawnable`, `CVR.CVRContentType.World`입니다.

## 저장 오류 [#when-saving-goes-wrong]

저장에 문제가 생겨도 게임은 스크립트에서 오류를 발생시키지 않고 `Player.log`에 기록합니다. 저장하려는 시점에 저장소 용량이 한도를 초과하면 저장을 건너뛰고 디스크의 기존 파일 내용을 유지하며 로그에 `Failed to save the persistence file`로 시작하는 줄을 기록합니다. `CurrentSize`는 게임에서 저장할 때만 갱신되므로 변경 사항이 즉시 반영되지 않으며 저장에 실패하면 마지막으로 정상 저장한 용량이 남습니다. 게임은 저장소에 다시 변경 사항이 생길 때까지 저장을 재시도하지도 않습니다. 계속 늘어나는 리스트는 항목 수를 제한하는 등의 방법으로 스크립트에서 직접 크기를 관리합니다.

콘텐츠를 로드할 때 파일을 읽지 못하면 게임은 해당 저장소를 빈 상태로 시작하고 손상된 파일 이름 뒤에 `.broken.load`를 붙여 기존 파일 옆에 보관합니다. 로그에는 `Failed to load the persistence file ... The file has been Reset...`을 기록합니다. 스크립트에서 보는 `HasData` 값은 최초 실행 때와 마찬가지로 `false`입니다.

## 테스트 [#testing]

최초 실행 상태를 다시 테스트하려면 게임을 종료하는 등 콘텐츠가 로드되어 있지 않은 상태에서 `Persistence` 아래 해당 에셋의 폴더를 삭제합니다. 그렇지 않으면 콘텐츠의 로드가 해제될 때 게임이 아직 저장하지 않은 변경 사항을 다시 기록합니다. 텍스트 에디터에서 `public.json`을 열면 스크립트가 저장한 내용을 가장 빠르게 확인할 수 있습니다.

전체 스크립트는 [데이터 저장 예제](../examples/persistence)에 나와 있습니다.
