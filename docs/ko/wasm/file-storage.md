---
title: 파일 저장소
description: CVR 월드 스크립트에서 세션이 끝난 뒤에도 데이터를 보관하는 방법과 디스크 저장 형식, 사용자가 승인하는 할당량, 현재 게임 빌드의 문제를 설명합니다.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "e0f2cca18d79"
---

월드 스크립트는 세션이 끝나도 남도록 데이터를 파일에 저장할 수 있지만, 프롭과 아바타 스크립트에는 이 기능이 제공되지 않습니다. 게임은 로컬 애플리케이션 데이터 폴더 아래의 월드별 경로인 `ChilloutVR/WorldData/{worldId}/LocalStorage/`에 파일을 저장하며, 파일마다 무작위로 생성한 128바이트 키로 데이터를 XOR 처리합니다. 스크립트에서 파일 이름을 넘기면 게임이 그 이름의 해시를 디스크상의 파일 이름으로 사용하므로, 사실상 키-값 저장소처럼 동작합니다. 할당량은 월드 권한에서 정하며, 권한을 요청할 때 더 큰 용량을 지정하지 않으면 4 MB입니다.

## 사용 조건 [#prerequisites]

이 기능을 쓰려면 월드 스크립트여야 합니다. `FileStorage` 함수는 월드 링커에만 바인딩되므로, 프롭이나 아바타에서 호출하면 실제 처리를 하지 않는 스텁이 기본값만 반환합니다.

사용자가 월드 권한 `FileStorageApiAllowed`를 승인하기 전에는 어떤 함수를 호출해도 "File Storage API is currently not permitted."라는 메시지와 함께 `WasmAccessDeniedException`이 발생합니다. 권한 승인 과정은 [월드 권한](world-permissions.md)에 나와 있으며, 파일에 쓰는 데이터는 모두 사용자가 승인한 `FileStorageStorageLimit` 이내여야 합니다.

현재 게임 빌드에서는 새 파일을 만들려면 `FileStorageReadRawFiles` 권한도 필요합니다. 이 권한 없이 아직 존재하지 않는 이름을 조회하면 결과가 비어 있으므로, 그 이름으로 처음 `WriteFile`을 호출할 때 `ArgumentNullException`이 발생합니다. 에디터와 게임에서 다르게 동작하는 경우는 [현재 게임 빌드의 차이점](#differences-in-the-current-game-build)에 정리되어 있습니다.

## 권한 요청 [#permission-request]

현재 CCK 스텁에서 `WasmScripting.FileStorage`는 모든 호출을 `FileStorageManager`로 그대로 전달하는 래퍼입니다. `CanUseFileStorage`나 `RequestUseFileStorage` 같은 헬퍼를 제공하지 않으므로 `WorldPermissions.Request`를 직접 호출합니다. 현재 게임 빌드에서 새 파일을 만들 수 있도록 원시 파일 읽기 권한도 함께 요청합니다.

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

사용자가 권한을 승인하면 중단했던 작업을 이어갈 수 있도록 `OnWorldPermissionsChanged`를 처리합니다. 사용자가 저장 권한은 승인하고 원시 파일 읽기는 거부할 수 있으므로 플래그를 둘 다 확인합니다.

```csharp
void OnWorldPermissionsChanged()
{
    var granted = WorldPermissions.CurrentPermissions;
    if (granted.FileStorageApiAllowed && granted.FileStorageReadRawFiles) LoadFromDisk();
}
```

## 제공되는 API [#api-surface]

`FileStorageBindings`(CCK의 `WasmScripting.FileStorageBindings`)는 `CVR` 임포트 모듈에 호스트 함수 11개를 정의하며, 이 함수는 모두 월드 링커에만 바인딩됩니다. 각 함수는 `(Any, Any, Any)`를 기준으로 접근을 검사한 뒤 `FileStorageManager.CheckAPIAccess`를 호출합니다.

| 게스트 API (`WasmScripting.FileStorage`) | 호스트 임포트 | 동작 |
| --- | --- | --- |
| `CVRFile ReadFile(string name)` | `FileStorage_fn_ReadFile_1` | 파일 전체를 읽어 반환하며, 결과를 담을 공간은 호스트가 게스트 메모리에 할당합니다. |
| `CVRFile ReadFile(string name, int offset, int length)` | `FileStorage_fn_ReadFile_2` | 지정한 범위를 읽되, 범위가 파일 끝을 넘으면 빈 파일을 반환합니다. |
| `void WriteFile(string name, Span<byte> bytes)` | `FileStorage_fn_WriteFile_1` | 할당량 범위 내에서 파일 전체를 덮어씁니다. |
| `void WriteFile(string name, Span<byte> bytes, int offset)` | `FileStorage_fn_WriteFile_2` | 지정한 오프셋에 쓰기 위한 함수입니다. 아래에 설명한 대로 현재 게임 빌드에서는 데이터를 파일 끝에 덧붙입니다. |
| `void DeleteFile(string name)` | `FileStorage_fn_DeleteFile_1` | |
| `void RenameFile(string oldName, string newName)` | `FileStorage_fn_RenameFile_1` | 같은 월드 안에서 파일 이름을 바꾸며, 바꾸려는 이름의 파일이 이미 있으면 `IOException`이 발생합니다. |
| `bool FileExists(string name)` | `FileStorage_fn_FileExists_1` | |
| `string[] GetFiles()` | `FileStorage_fn_GetFiles_1` | 저장소에 있는 모든 파일의 이름을 반환합니다. |
| `int GetFileSize(string name)` | `FileStorage_fn_GetFileSize_1` | 현재 게임 빌드에서는 헤더까지 포함해 디스크에 저장된 파일 크기를 바이트 단위로 반환합니다. |
| `long GetTotalSize()` | `FileStorage_fn_GetTotalSize_1` | 해당 월드가 사용 중인 저장 용량을 바이트 단위로 반환합니다. |
| `long GetTotalCapacity()` | `FileStorage_fn_GetTotalCapacity_1` | 현재 적용 중인 할당량을 반환합니다. |

파일 이름은 게스트에서 호스트로 UTF-8로 전달되며, 호스트는 `WasmBindingUtils.ReadString`으로 이를 읽습니다.

## 디스크 저장 구조 [#on-disk-layout]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json       permission decisions (see World Permissions)
  LocalStorage/
    index.wasmdata           hash to original-name map
    {hash}.wasmdata          one committed file per entry
```

`FileStorageManager`가 디스크에 기록하는 `.wasmdata` 파일의 형식은 다음과 같습니다.

```text
[ 1 byte      ] filename length (N), limit 100 chars
[ N bytes     ] UTF-8 filename
[ 128 bytes   ] random XOR key (one per file)
[ remaining   ] data XOR-masked with the 128-byte key (repeating)
```

게임은 먼저 `{hash}.part.wasmdata`에 데이터를 쓴 뒤 기존 `{hash}.wasmdata`를 삭제하고 임시 파일을 그 자리에 옮깁니다. 쓰기 도중 예외가 발생해도 이 순서대로 기존 파일을 교체하므로, 일부만 기록된 파일이 남을 수 있습니다.

`index.wasmdata`도 다른 `.wasmdata` 파일과 마찬가지로 전체 사용량과 파일 1,000개 제한에 포함됩니다. 현재 게임 빌드에서는 일치하는 레코드를 만나도 파일을 찾아내지 못한 채 인덱스 검색을 끝내므로, 결국 게임이 폴더를 직접 검색합니다. 폴더에서 파일을 찾으면 인덱스를 읽다가 멈춘 위치에 (32 + 이름 길이) × 2 + 2바이트 크기의 레코드를 하나 더 기록합니다. 작은 인덱스에서는 이 위치가 파일 끝이어서 파일이 커지지만, 인덱스가 읽기 버퍼보다 크거나 앞쪽의 일치 항목에서 검색을 멈췄다면 기존 바이트를 덮어쓸 수 있습니다. 어느 경우든 인덱스만으로는 실제 파일을 정확히 파악할 수 없으며, 인덱스 파일은 크기가 얼마든 그 전체가 할당량에 포함됩니다.

## 파일 이름을 통한 접근 [#addressing]

API에는 `"player_stats.bin"`이나 `"session/last-run.json"`처럼 스크립트에서 사용할 이름을 넘깁니다. 저장할 때는 그 이름을 해시 하나로 바꾸므로 슬래시가 들어 있어도 디스크에 하위 폴더가 생기지 않습니다. 모든 파일이 같은 네임스페이스에 있으므로 그룹을 구분하려면 그 구분을 파일 이름에 넣습니다.

## 할당량 [#quota]

권한을 요청할 때 적용되는 기본값은 4 MB입니다(`WorldPermissions`와 CCK 스텁의 `FileStorageStorageLimit = 4194304`). 권한 요청이 한 번도 적용되지 않은 월드의 한도는 0이며, 사용자는 첫 권한 요청 화면이나 이후 CVR UI에서 1 KB부터 16 GB까지 46단계로 한도를 조정할 수 있습니다.

`FileStorageManager.CheckCanWrite`는 폴더 안의 파일을 훑어 `sum(file sizes) + bufferSize`가 `_maxSizeLimit`를 넘으면 쓰기를 거부하고 예외를 발생시킵니다. `.wasmdata` 파일이 이미 1,000개인 상태에서 새 파일을 만들 때도 예외가 발생합니다(`MaxFileLimit = 1000`). `GetTotalCapacity()`는 현재 한도를, `GetTotalSize()`는 헤더와 인덱스까지 포함한 현재 사용량을 반환합니다.

## 원시 파일 [#raw-files]

`FileStorageReadRawFiles` 플래그를 추가로 승인하면 월드 스크립트가 직접 쓰지 않고 사용자가 폴더에 넣은 원시 파일을 할당량과 별도로 읽을 수 있습니다. 사용자가 폴더에 직접 넣는 대용량 읽기 전용 콘텐츠 팩을 위한 기능이며, 파일을 쓸 때는 여전히 할당량을 적용합니다.

현재 게임 빌드에서 `GetFiles`는 플래그를 승인했는지와 관계없이 `LocalStorage/`에서 이름이 `.wasmdata`로 끝나지 않는 파일을 모두 나열하지만, 이름을 지정해 파일을 읽으려면 이 플래그가 필요합니다. 이런 파일은 `IsUserFile`로 분류되므로 XOR 처리와 할당량이 적용되지 않으며, `DeleteFile`이나 `RenameFile`을 호출하면 사용자가 넣은 파일 자체가 삭제되거나 이동합니다.

## 현재 게임 빌드의 차이점 [#differences-in-the-current-game-build]

현재 게임(public-scripting 2026-12-08, 빌드 27217775, 스크립팅을 지원하는 2026.4.0 정식 릴리스)의 `FileStorageManager`는 여전히 CCK 4.0.3-Preview.2-WASM에 들어 있는 버전보다 오래된 구현입니다. 에디터 테스트 모드에서는 CCK 쪽 코드를 실행하므로 Play Mode에서 정상적으로 저장되더라도 게임에서는 같은 스크립트가 실패할 수 있습니다. 코드는 표의 현재 게임 빌드 열을 기준으로 작성합니다.

| 호출 조건 | 현재 게임 빌드 | 에디터의 CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 아직 파일이 없는 이름을 대상으로 `WriteFile(name, bytes)` 또는 `RenameFile` 호출 | `FileStorageReadRawFiles` 권한이 없으면 `ArgumentNullException` 발생 | 파일 생성 |
| 아직 파일이 없는 이름을 대상으로 `WriteFile(name, bytes, offset)` 호출 | 원시 파일 읽기 권한 승인 여부와 관계없이 예외 발생(`ArgumentNullException` 또는 `FileNotFoundException`) | 파일 생성 |
| 존재하지 않는 파일에 `ReadFile(name)` 또는 `GetFileSize(name)` 호출 | 원시 파일 읽기 권한이 없으면 `ArgumentNullException`, 있으면 `FileNotFoundException` 발생 | 빈 파일 또는 `0` 반환 |
| 존재하지 않는 파일에 `DeleteFile(name)` 호출 | 원시 파일 읽기 권한이 없으면 `ArgumentNullException` 발생 | 동작 없음 |
| `WriteFile(name, bytes, offset)`에 0보다 큰 `offset` 전달 | 오프셋 값과 관계없이 기존 내용 전체를 남겨 두고 끝에 `bytes`를 덧붙임 | 앞부분 `offset`바이트를 복사하고 파일 끝을 넘는 부분은 0으로 채운 뒤, `bytes`를 쓰고 기존 내용의 나머지는 유지 |
| `ReadFile(name, offset, 0)`에 0보다 큰 `offset` 전달 | 빈 파일 반환 | `offset`부터 파일 끝까지 읽음 |
| `GetFileSize(name)` | 129바이트 헤더와 파일 이름을 포함해 디스크에 저장된 크기 반환 | 데이터 길이만 반환 |
| `GetFiles()` | 원시 파일 읽기 권한을 승인했는지와 관계없이 이름이 `.wasmdata`로 끝나지 않는 파일도 모두 나열 | 원시 파일 읽기 권한을 승인한 경우에만 사용자 파일까지 나열 |
| 다른 호출이 `LocalStorage/`를 만들기 전에 `GetTotalSize()` 호출 | `DirectoryNotFoundException` 발생 | `0` 반환 |
| 사용자가 넣은 원시 파일에 `DeleteFile` 또는 `RenameFile` 호출 | 해당 파일을 삭제하거나 이동 | `UnauthorizedAccessException` 발생 |
| `offset` 또는 `length`에 음수 전달 | 검사 없음 | `ArgumentOutOfRangeException` 발생 |
| 이름에 ASCII 범위 밖의 문자가 포함된 경우 | 파일은 저장되지만 다시 조회할 수 없습니다. 헤더에 기록한 문자 수를 조회 시 UTF-8 바이트 수와 비교하기 때문입니다. | 정상 동작 |
| `index.wasmdata` | 인덱스로 파일을 찾아내지는 못하지만, 호출 중 기존 파일을 찾으면 인덱스에 기록하므로 파일이 커지거나 기존 레코드를 덮어쓸 수 있습니다. | 사용하지 않음 |

새 코드가 게임에 반영될 때까지는 `FileStorageReadRawFiles`를 `FileStorageApiAllowed`와 함께 요청하고 파일 이름에는 ASCII 문자만 사용합니다. `ReadFile`, `GetFileSize` 또는 `DeleteFile`을 호출하기 전에 `FileExists`로 파일이 있는지 확인합니다. `FileExists`를 한 번 호출하면 `GetTotalSize`에 필요한 폴더도 만들어집니다. 파일을 만들기 전에는 두 플래그가 모두 승인되었는지 확인합니다. 파일의 일부를 바꿀 때도 오프셋에 새 데이터를 쓰지 않고 `WriteFile(name, bytes)`로 파일 전체를 다시 씁니다. 데이터를 덧붙일 때는 `WriteFile(name, bytes)`로 파일을 먼저 만든 뒤, 파일이 있는 상태에서만 `WriteFile(name, bytes, GetFileSize(name))`를 호출합니다. 현재 게임 빌드에서는 0보다 큰 오프셋을 넘기면 항상 파일 끝에 쓰므로 이 방식으로 덧붙일 수 있습니다.

## 원자성 [#atomicity]

전체 쓰기는 임시 파일을 거치지만, 현재 게임 빌드에서는 기존 파일을 먼저 삭제하며 쓰기에 실패해도 임시 파일을 그 자리에 옮깁니다. 저장 파일을 잃었을 때 문제가 되는 경우에는 사본을 하나 더 보관하거나 데이터에 버전 바이트를 넣습니다. 일부만 쓰는 작업도 원자성을 보장하지 않습니다.

## 보안 [#security]

파일 안의 알려진 위치에 키를 저장하고 XOR를 적용하는 방식은 데이터를 가리는 데 그치므로, 암호학적 보호를 제공하지 않습니다. 파일 시스템에 접근할 수 있으면 누구든 데이터를 읽을 수 있으므로, 자격 증명이나 토큰 같은 비밀 정보는 넣지 않고 일반적인 상태 데이터만 저장합니다.

저장한 내용은 `{worldId}` 폴더에 속하므로 각 월드는 별도의 할당량과 네임스페이스를 사용합니다.

## 바이너리 데이터 처리 [#working-with-binary-data]

파일에는 타입이 정해지지 않은 바이트 데이터가 들어가므로, 데이터에 맞는 직렬화 형식을 선택합니다.

| 데이터 | 형식 |
|------|--------|
| 소량의 구조화된 상태 데이터 | JSON 형식(.NET의 `System.Text.Json` 사용 가능) |
| 형식이 고정된 바이너리 데이터 | `BinaryWriter`와 `BinaryReader` 또는 `MemoryMarshal.AsBytes` |
| 기본 타입 배열 | `MemoryMarshal.AsBytes`만 사용하면 배열을 빠르게 재사용할 수 있습니다. |

## 소스 [#source]

| 타입 | 역할 |
|------|------|
| `FileStorageManager` | 디스크에 XOR 형식으로 저장하며, 할당량과 파일 1,000개 및 이름 100자 제한을 적용합니다. |
| `FileStorageBindings` | 함수 11개의 호스트 바인딩 |
| `CVRFile` | 게스트에 돌려줄 결과를 담는 래퍼(`byte[] Bytes`, `int Length`) |
| `WasmScripting.FileStorage` | 게스트에서 파일 저장소를 호출하는 데 쓰는 호환 코드 |

## 관련 문서 [#related]

권한 플래그와 할당량 슬라이더는 [월드 권한](world-permissions.md)에서 다루며, 월드 밖에서 이 API를 사용할 수 없는 이유는 [권한](permissions.md)에서 설명합니다. 이 기능들을 함께 사용하는 코드는 [파일 저장소 메모장 예제](examples/05-file-storage-notepad.md)에 나와 있습니다.
