---
title: 파일 저장소
description: CVR 월드 스크립트가 세션을 넘겨 파일을 보관하는 방법, 디스크 저장 형식, 사용자가 승인하는 할당량, 현재 게임 빌드의 문제를 설명합니다.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "1c1571744847"
---

월드 스크립트는 다음 세션에도 남는 데이터를 저장할 수 있습니다. 프롭과 아바타는 이 기능을 사용할 수 없습니다. 파일은 로컬 애플리케이션 데이터 폴더 아래의 월드별 폴더인 `ChilloutVR/WorldData/{worldId}/LocalStorage/`에 저장됩니다. 파일마다 무작위로 생성한 128바이트 키를 사용해 데이터를 XOR로 마스킹합니다. 스크립트는 이름으로 파일을 찾고, 디스크에는 이름의 해시로 저장하므로 키-값 저장소처럼 동작합니다. 할당량은 월드 권한으로 정해지며, 더 큰 용량을 요청하지 않으면 4 MB입니다.

## 사용 조건

월드 스크립트에서만 사용할 수 있습니다. `FileStorage` 함수는 월드 링커에만 있으므로, 프롭이나 아바타에서 호출하면 스텁이 기본값만 반환합니다.

사용자가 월드 권한 `FileStorageApiAllowed`를 승인해야 합니다. 승인하기 전에는 모든 호출에서 "File Storage API is currently not permitted." 메시지와 함께 `WasmAccessDeniedException`이 발생합니다. 자세한 내용은 [월드 권한](world-permissions.md)을 참고하세요. 쓰는 데이터는 모두 사용자가 승인한 `FileStorageStorageLimit` 안에 들어가야 합니다.

현재 게임 빌드에서는 파일을 만들 때 `FileStorageReadRawFiles`도 필요합니다. 이 권한이 없으면 아직 파일이 없는 이름의 조회 결과가 비어 있어, 그 이름으로 처음 `WriteFile`을 호출할 때 `ArgumentNullException`이 발생합니다. 자세한 내용은 [현재 게임 빌드의 차이점](#differences-in-the-current-game-build)을 참고하세요.

## 권한 요청

현재 CCK 스텁의 `WasmScripting.FileStorage`는 모든 호출을 `FileStorageManager`에 그대로 넘기는 래퍼입니다. `CanUseFileStorage`나 `RequestUseFileStorage` 같은 헬퍼가 없으므로 `WorldPermissions.Request`를 직접 호출하세요. 현재 게임 빌드에서 새 파일을 만들려면 원시 파일 읽기 권한도 함께 요청하세요.

```csharp
var granted = WorldPermissions.CurrentPermissions;
if (!granted.FileStorageApiAllowed || !granted.FileStorageReadRawFiles)
{
    WorldPermissions.Request(new WorldPermissions
    {
        FileStorageApiAllowed = true,
        FileStorageReadRawFiles = true,
        FileStorageStorageLimit = 4_194_304,
    });
    return;
}

byte[] save = FileStorage.FileExists("save.dat")
    ? FileStorage.ReadFile("save.dat").Bytes
    : null; // no save yet, start from the initial state
```

사용자가 승인한 뒤 작업을 이어갈 수 있도록 `OnWorldPermissionsChanged`를 처리하세요. 사용자가 저장 권한만 승인하고 원시 파일 읽기는 거부할 수 있으므로 두 플래그를 모두 확인하세요.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## 제공되는 API

`FileStorageBindings`(CCK에서는 `WasmScripting.FileStorageBindings`)는 `CVR` 임포트 모듈에 호스트 함수 11개를 정의하며, 이 함수들은 월드 링커에만 바인딩됩니다. 각 함수는 `(Any, Any, Any)`로 접근 검사를 한 뒤 `FileStorageManager.CheckAPIAccess`를 호출합니다.

| 게스트 API (`WasmScripting.FileStorage`) | 호스트 임포트 | 설명 |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | 파일 전체를 읽습니다. 호스트가 게스트 메모리에 결과를 할당합니다. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | 지정한 범위를 읽습니다. 범위가 파일 끝을 넘으면 빈 파일을 반환합니다. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | 할당량을 확인한 뒤 파일을 통째로 덮어씁니다. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | 지정한 오프셋부터 쓰는 용도입니다. 현재 게임 빌드에서는 파일 끝에 덧붙입니다(아래 참고). |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | 같은 월드 내에서 이름을 바꿉니다. 새 이름의 파일이 이미 있으면 `IOException`이 발생합니다. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | 모든 파일 이름을 반환합니다. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | 현재 게임 빌드에서는 헤더를 포함한 디스크상의 바이트 수를 반환합니다. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | 이 월드에서 사용 중인 바이트 수를 반환합니다. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | 현재 할당량을 반환합니다. |

파일 이름은 게스트와 호스트 사이에서 UTF-8로 전달됩니다(`WasmBindingUtils.ReadString`).

## 디스크 저장 구조

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager`는 각 `.wasmdata` 파일을 다음 형식으로 기록합니다.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

먼저 `{hash}.part.wasmdata`에 데이터를 씁니다. 쓰기 작업이 끝나면 게임이 기존 `{hash}.wasmdata`를 삭제하고 임시 파일을 그 자리로 옮깁니다. 쓰기 도중 예외가 발생해도 파일을 교체하므로, 쓰기에 실패하면 파일이 중간에서 잘릴 수 있습니다.

`index.wasmdata`도 다른 `.wasmdata` 파일과 마찬가지로 할당량과 파일 1,000개 제한에 포함됩니다. 현재 게임 빌드에서 인덱스로 파일을 찾는 작업은 항상 실패합니다. 일치하는 레코드를 만나면 파일을 찾지 못한 채 인덱스 검색을 끝내고 폴더를 직접 훑습니다. 이때 파일을 찾으면 인덱스를 읽다가 멈춘 위치에 (32 + 이름 길이) × 2 + 2바이트 크기의 레코드를 하나 더 씁니다. 인덱스가 작으면 이 위치가 파일 끝이어서 인덱스가 커집니다. 인덱스가 읽기 버퍼보다 크거나 앞쪽에서 일치하는 레코드를 만나 검색이 끝나면 기존 바이트를 덮어쓸 수 있습니다. 어느 경우든 인덱스로 파일 목록을 정확히 파악하기 어렵고, 인덱스의 전체 크기는 할당량에 포함됩니다.

## 파일 이름으로 접근하기

`"player_stats.bin"`이나 `"session/last-run.json"`처럼 스크립트에서 사용할 이름을 전달하세요. 이름을 해시하므로 슬래시가 있어도 하위 폴더가 생기지 않으며, 디스크에서는 각 파일의 이름이 해시 하나로 정해집니다. 단일 네임스페이스이므로 파일을 묶어 구분하려면 이름에 그 구분을 넣으세요.

## 할당량

요청의 기본값은 4 MB입니다(`WorldPermissions`와 CCK 스텁의 `FileStorageStorageLimit = 4194304`). 권한 요청이 한 번도 적용된 적 없는 월드의 한도는 0입니다. 사용자는 처음 권한을 요청받을 때나 나중에 CVR UI에서 한도를 바꿀 수 있습니다. 1 KB부터 16 GB까지 46단계 중에서 고를 수 있습니다.

`FileStorageManager.CheckCanWrite`는 폴더의 파일을 확인합니다. 쓰기 작업으로 `sum(file sizes) + bufferSize`가 `_maxSizeLimit`를 넘으면 예외가 발생합니다. `.wasmdata` 파일이 이미 1,000개 있으면 새 파일을 만들 때도 예외가 발생합니다(`MaxFileLimit = 1000`). `GetTotalCapacity()`는 현재 한도를 반환하고, `GetTotalSize()`는 헤더와 인덱스를 포함한 현재 사용량을 반환합니다.

## 원시 파일

`FileStorageReadRawFiles` 플래그를 추가로 승인하면 월드에서 사용자가 폴더에 넣은 원시 파일(이 스크립트가 쓰지 않은 파일)을 할당량에 관계없이 읽을 수 있습니다. 사용자가 직접 폴더에 넣는 대용량 읽기 전용 콘텐츠 팩을 위한 기능입니다. 파일을 쓸 때는 여전히 할당량이 적용됩니다.

현재 게임 빌드에서 `GetFiles`는 플래그 승인 여부와 관계없이 `LocalStorage/`에서 이름이 `.wasmdata`로 끝나지 않는 파일을 모두 나열합니다. 이름으로 파일을 읽으려면 이 플래그가 필요합니다. 이런 파일은 `IsUserFile`로 분류되며 XOR 처리와 할당량이 적용되지 않습니다. 이런 파일에 `DeleteFile`이나 `RenameFile`을 호출하면 사용자의 파일이 삭제되거나 이동합니다.

## 현재 게임 빌드의 차이점

게임 빌드(public-scripting, 빌드 27001621)의 `FileStorageManager`는 CCK 4.0.3-Preview.2-WASM에 들어 있는 버전보다 오래됐습니다. 에디터의 테스트 모드는 CCK 버전을 실행하므로 Play Mode에서 제대로 저장되는 스크립트도 게임에서는 실패할 수 있습니다. 표에서 현재 게임 빌드의 동작을 기준으로 코드를 작성하세요.

| 호출 | 현재 게임 빌드 | 에디터의 CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 파일이 없는 이름으로 `WriteFile(name, bytes)` 또는 `RenameFile` 호출 | `FileStorageReadRawFiles` 권한이 없으면 `ArgumentNullException` 발생 | 파일 생성 |
| 파일이 없는 이름으로 `WriteFile(name, bytes, offset)` 호출 | 원시 파일 읽기 권한 승인 여부와 관계없이 예외 발생(`ArgumentNullException` 또는 `FileNotFoundException`) | 파일 생성 |
| 파일이 없는 이름으로 `ReadFile(name)` 또는 `GetFileSize(name)` 호출 | 예외 발생(원시 파일 읽기 권한이 없으면 `ArgumentNullException`, 있으면 `FileNotFoundException`) | 빈 파일 또는 `0` 반환 |
| 파일이 없는 이름으로 `DeleteFile(name)` 호출 | 원시 파일 읽기 권한이 없으면 `ArgumentNullException` 발생 | 아무 동작도 하지 않음 |
| `WriteFile(name, bytes, offset)`에서 `offset`이 0보다 큰 경우 | 오프셋 값과 관계없이 기존 내용을 모두 유지하고 끝에 `bytes`를 덧붙임 | 처음 `offset`바이트를 복사하고(파일 끝을 넘는 부분은 0으로 채움), `bytes`를 쓴 뒤 기존 내용의 나머지 부분을 유지 |
| `ReadFile(name, offset, 0)`에서 `offset`이 0보다 큰 경우 | 빈 파일 반환 | `offset`부터 파일 끝까지 읽음 |
| `GetFileSize(name)` | 129바이트 헤더와 이름을 포함한 디스크상의 크기 | 데이터 길이만 반환 |
| `GetFiles()` | 원시 파일 읽기 권한 승인 여부와 관계없이 `.wasmdata`로 끝나지 않는 파일도 모두 나열 | 원시 파일 읽기 권한을 승인한 경우에만 사용자 파일도 나열 |
| 다른 호출로 `LocalStorage/`가 생성되기 전에 `GetTotalSize()` 호출 | `DirectoryNotFoundException` 발생 | `0` 반환 |
| 사용자의 원시 파일에 `DeleteFile` 또는 `RenameFile` 호출 | 파일 삭제 또는 이동 | `UnauthorizedAccessException` 발생 |
| 음수인 `offset` 또는 `length` | 검사하지 않음 | `ArgumentOutOfRangeException` 발생 |
| ASCII 이외의 문자가 포함된 이름 | 저장할 수 있지만 다시 찾을 수 없음. 헤더에는 문자 수를 저장하고, 조회할 때는 이 값을 UTF-8 바이트 수와 비교함 | 정상 동작 |
| `index.wasmdata` | 파일 검색에는 쓰이지 않지만, 기존 파일을 찾은 호출이 인덱스에 기록하므로 파일이 커지거나 레코드가 덮어써질 수 있음 | 사용하지 않음 |

새 코드가 게임에 반영될 때까지 `FileStorageReadRawFiles`를 `FileStorageApiAllowed`와 함께 요청하고, 파일 이름에는 ASCII 문자만 쓰세요. `ReadFile`, `GetFileSize` 또는 `DeleteFile`을 호출하기 전에 `FileExists`로 확인하세요. `FileExists`를 한 번 호출하면 `GetTotalSize`에 필요한 폴더도 생성됩니다. 파일을 만들기 전에는 두 플래그를 모두 확인하세요. 파일의 일부를 수정해야 할 때는 오프셋을 지정해 쓰는 대신 `WriteFile(name, bytes)`로 파일 전체를 다시 쓰세요. 데이터를 덧붙이려면 먼저 `WriteFile(name, bytes)`로 파일을 만든 다음, 파일이 생긴 뒤에만 `WriteFile(name, bytes, GetFileSize(name))`를 사용하세요. 게임 빌드에서는 오프셋이 0보다 크면 항상 파일 끝에 쓰므로 이 방법이 동작합니다.

## 원자성

파일 전체를 쓸 때는 임시 파일을 거치지만, 현재 게임 빌드는 임시 파일을 옮기기 전에 기존 파일을 삭제하며 쓰기에 실패해도 임시 파일을 옮깁니다. 저장 파일을 잃으면 곤란한 경우 사본을 하나 더 두거나 데이터에 버전 바이트를 넣으세요. 파일의 일부만 쓰는 작업도 원자성을 보장하지 않습니다.

## 보안

이 저장소는 암호학적으로 안전하지 않습니다. 파일 내 정해진 위치에 키를 두고 XOR 연산을 적용하면 데이터를 가릴 수는 있지만, 파일 시스템에 접근할 수 있는 사람은 누구나 읽을 수 있습니다. 자격 증명, 토큰 등 비밀 정보는 넣지 말고 일반적인 상태를 저장하는 데 사용하세요.

저장된 내용은 `{worldId}` 폴더에 속하므로 월드마다 할당량과 네임스페이스가 따로 있습니다.

## 바이너리 데이터 다루기

파일에 저장하는 바이트 데이터에는 정해진 타입이 없으므로 직렬화 형식을 직접 선택하세요.

| 데이터 | 형식 |
|------|--------|
| 규모가 작은 구조화된 상태 데이터 | JSON(.NET의 `System.Text.Json`으로 사용 가능). |
| 구조가 고정된 바이너리 데이터 | `BinaryWriter` / `BinaryReader` 또는 `MemoryMarshal.AsBytes`. |
| 기본 타입의 배열 | 빠르게 재사용하려면 `MemoryMarshal.AsBytes`만 사용합니다. |

## 소스

| 타입 | 역할 |
|------|------|
| `FileStorageManager` | 디스크의 XOR 저장 형식을 처리하고 할당량, 파일 1,000개, 이름 100자 제한을 적용합니다. |
| `FileStorageBindings` | 호스트 바인딩(함수 11개). |
| `CVRFile` | 게스트에 반환하는 값을 담는 래퍼(`byte[] Bytes`, `int Length`). |
| `WasmScripting.FileStorage` | 게스트에서 호출하는 호환 코드입니다. |

## 관련 문서

[월드 권한](world-permissions.md)은 권한 플래그와 할당량 슬라이더를 설명하고, [권한](permissions.md)은 월드 밖에서 이 API를 사용할 수 없는 이유를 설명합니다. [파일 저장소 메모장 예제](examples/05-file-storage-notepad.md)에서 이 기능들을 함께 사용하는 방법을 볼 수 있습니다.
