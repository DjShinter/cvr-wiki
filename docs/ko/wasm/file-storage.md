---
title: 파일 저장소
description: 월드에 다시 방문해도 유지되는 데이터를 월드 스크립트에서 저장하는 방법을 다룹니다. API, 할당량과 초과 시 동작, 파일 이름 규칙, 현재 게임 빌드의 특이 사항, 테스트용 파일 위치를 설명합니다.
tags: [wasm, storage]
source: "WasmScripting.FileStorageManager (Assembly-CSharp.dll)"
sourceHash: "7033cfb34f2f"
---

`FileStorage`를 사용하면 월드 스크립트에서 게임 진행 상황, 설정, 최고 점수 등을 플레이어의 컴퓨터에 파일로 저장하고 다음 방문 때 다시 읽을 수 있습니다. 월드 스크립트에서만 사용할 수 있으며, 플레이어가 권한을 승인하고 지정한 할당량 범위 안에서 동작합니다. 저장 파일은 각 플레이어의 컴퓨터에 따로 보관되며 공유되거나 동기화되지 않습니다. 다른 플레이어에게 필요한 데이터는 [네트워킹](networking.md)으로 전송합니다.

## 사용 조건 [#before-you-can-use-it]

월드 스크립트에서만 동작합니다. 프롭이나 아바타에서는 모든 `FileStorage` 호출이 컴파일되지만 실제 동작은 하지 않습니다. `FileExists`는 `false`, `ReadFile`은 빈 파일, `GetFiles`는 빈 배열을 반환하고, 용량을 조회하면 0을 반환하며, 쓰기 요청은 무시됩니다. 어느 경우에도 예외는 발생하지 않습니다.

플레이어가 파일 저장소 권한도 승인해야 합니다. 승인하기 전에는 `GetTotalCapacity()`를 제외한 모든 호출에서 `File Storage API is currently not permitted.`로 시작하는 메시지와 함께 예외가 발생합니다. `WorldPermissions.Request`로 권한을 요청하고 `OnWorldPermissionsChanged`에서 `FileStorageApiAllowed`가 승인되었음을 확인한 뒤 저장소를 사용합니다. 권한 요청, 일부 권한만 승인한 경우의 처리, 테스트 방법은 [월드 권한](world-permissions.md)에서 다룹니다.

현재 게임 빌드에서는 `FileStorageReadRawFiles`도 함께 요청합니다. 이 권한이 없으면 존재하지 않는 파일을 만들 수 없으며, 새로운 이름으로 처음 `WriteFile`을 호출할 때 `ArgumentNullException`이 발생합니다. 기존 파일을 읽거나 덮어쓰는 작업은 `FileStorageApiAllowed`만 승인되어도 가능합니다. 자세한 내용은 [현재 게임 빌드의 차이점](#differences-in-the-current-game-build)에 나와 있습니다.

## API [#api]

`WasmScripting.FileStorage`의 모든 멤버는 정적 멤버입니다. 파일 이름은 문자열, 내용은 바이트 데이터이며 형식은 필요에 따라 정할 수 있습니다.

| 멤버 | 현재 게임 빌드에서의 동작 |
| --- | --- |
| `CVRFile ReadFile(string fileName)` | 파일 전체를 읽습니다. 해당 이름의 파일이 없으면 예외가 발생하므로 먼저 `FileExists`를 호출합니다. |
| `CVRFile ReadFile(string fileName, int offset, int length)` | `offset` 위치부터 `length`바이트를 읽습니다. 읽는 범위가 파일 끝을 넘거나 `length`가 0이고 `offset`이 0보다 크면 빈 파일을 반환합니다. |
| `void WriteFile(string fileName, Span<byte> bytes)` | 기존 파일을 `bytes`로 덮어쓰거나 새 파일을 만듭니다. |
| `void WriteFile(string fileName, Span<byte> bytes, int offset)` | 지정한 오프셋부터 쓰기 위한 메서드입니다. `offset`이 0이면 파일의 앞부분을 덮어쓰고 나머지는 유지합니다. `offset`이 0보다 크면 그 값에 관계없이 파일 끝에 `bytes`를 덧붙입니다. 해당 이름의 파일이 아직 없으면 예외가 발생합니다. |
| `void DeleteFile(string fileName)` | 파일을 삭제하기 위한 메서드입니다. 스크립트로 저장한 파일을 삭제하려고 하면 현재 게임 빌드에서는 이름을 조회할 때 열어 둔 파일이 닫히지 않아 `IOException`이 발생하고("The process cannot access the file ... because it is being used by another process"), 파일은 그대로 남습니다. Read User Files 권한이 있으면 플레이어가 폴더에 직접 넣은 파일은 실제로 삭제됩니다. |
| `void RenameFile(string oldFileName, string newFileName)` | 기존 이름의 파일이 없으면 아무 동작도 하지 않습니다. 새 이름이 이미 사용 중이면 "Target file already exists." 메시지와 함께 `IOException`이 발생합니다. 저장한 파일의 경우 새 이름으로 사본을 저장한 뒤(이 빌드에서는 Read User Files 권한 필요) 기존 파일을 삭제하다가 `IOException`이 발생하므로 두 이름의 파일이 모두 남습니다. |
| `bool FileExists(string fileName)` | 해당 이름의 파일이 없으면 예외를 발생시키지 않고 `false`를 반환하므로 `ReadFile`, `GetFileSize` 또는 `DeleteFile`을 호출하기 전에 사용합니다. [파일 이름 규칙](#file-names)에서 허용하지 않는 이름(`.wasmdata`로 끝나거나 허용되지 않는 문자를 제거한 뒤 아무 문자도 남지 않는 이름)은 여전히 예외를 발생시킵니다. |
| `string[] GetFiles()` | 저장한 모든 파일과 플레이어가 폴더에 직접 넣은 모든 파일의 이름을 반환합니다. |
| `int GetFileSize(string fileName)` | 디스크상의 파일 크기입니다. 저장한 데이터에 129바이트의 헤더와 이름이 포함됩니다. |
| `long GetTotalSize()` | 해당 월드의 사용량을 할당량과 같은 기준으로 계산해 바이트 단위로 반환합니다. 다른 호출로 월드의 폴더를 만들기 전에는 `DirectoryNotFoundException`이 발생합니다. `FileExists`를 한 번 호출하면 폴더가 만들어집니다. |
| `long GetTotalCapacity()` | 할당량을 바이트 단위로 반환합니다. 권한 없이도 호출할 수 있으며 플레이어가 권한 요청에 한 번도 응답하지 않은 월드에서는 0을 반환합니다. |

`CVRFile`에는 `Bytes`와 `int Length` 두 멤버가 있습니다. 게임에서 `Bytes`는 `CVRFile`이 소유한 메모리를 가리키는 `Span<byte>`이며, 해당 오브젝트가 가비지 컬렉션으로 회수되면 메모리도 해제됩니다. 잠깐 읽는 용도를 넘어 데이터를 보관하려면 `file.Bytes.ToArray()`로 복사합니다. Unity에서 스크립트를 컴파일할 때 사용하는 CCK 쪽 선언에서는 `Bytes`의 타입이 `byte[]`이므로, `using System.Linq;`를 추가하면 두 환경에서 모두 해당 코드를 컴파일할 수 있습니다.

이 페이지에 나오는 예외 타입은 게임 로그에 표시되는 타입입니다. 스크립트에서는 `Exception`으로 예외를 잡고 `e.GetBaseException().Message`로 게임의 오류 메시지를 확인할 수 있습니다. ([컴파일러 오류와 디버깅](errors-and-debugging.md#exceptions-in-your-script)에서 그 이유를 설명합니다.) 저장소를 사용하는 코드는 `try`/`catch`로 감쌉니다.

## 할당량 [#the-quota]

할당량은 플레이어가 해당 월드에 대해 저장한 `FileStorageStorageLimit` 값입니다. 권한 요청에 응답할 때 슬라이더에서 정한 값이 적용되며, 요청의 기본값을 그대로 승인하면 4 MB, 한 번도 응답하지 않았다면 0입니다. `GetTotalCapacity()`는 할당량을, `GetTotalSize()`는 현재 사용량을 반환합니다.

저장한 파일마다 디스크상의 크기(데이터 크기 + 129바이트 + 이름 길이)가 사용량에 포함됩니다. 폴더에는 기존 파일을 찾는 호출이 있을 때마다 게임이 자동으로 내용을 기록하는 `index.wasmdata`도 있습니다. 실제 파일을 찾는 데 사용되지는 않지만 이 파일도 할당량에 포함됩니다. 플레이어가 폴더에 직접 넣은 파일은 포함되지 않습니다.

| 제한 | 동작 |
| --- | --- |
| 할당량 | 전체 사용량이 할당량을 넘게 되는 쓰기 요청은 실제 쓰기 전에 예외가 발생하므로 기존 파일은 그대로 남습니다. 메시지는 "The directory size limit was reach. Writing of files that crosses this limit is not allowed. Delete or overwrite files to write more"입니다. 파일을 덮어쓸 때는 크기의 차이만 계산하며, 쓰려는 바이트 수를 검사할 때 새 파일의 헤더 크기는 포함하지 않으므로 폴더의 전체 용량이 헤더 크기만큼 한도를 초과할 수 있습니다. |
| 파일 1,000개 | 폴더에 저장한 파일이 이미 1,000개 있으면 새 파일을 만들 때 "The max file limit was reached. Creating more files are not allowed. Delete other files to create more" 메시지와 함께 예외가 발생합니다. 게임의 인덱스 파일도 1,000개에 포함됩니다. 현재 게임 빌드에서는 `DeleteFile`로 저장한 파일을 삭제할 수 없으므로 새 이름을 만들기보다 기존 이름을 재사용합니다. |
| 할당량 축소 | 플레이어가 현재 사용량보다 작게 할당량을 줄여도 파일은 남아 있고 계속 읽을 수 있습니다. 다만 쓰기 작업 후의 전체 사용량이 할당량 이내일 때만 쓰기에 성공합니다. 현재 게임 빌드에서는 `DeleteFile`로 저장한 파일을 삭제할 수 없으므로 파일을 더 작은 데이터로 덮어써야 사용량을 줄일 수 있습니다. 이때 한 번의 쓰기만으로 전체 사용량을 할당량 이내로 줄여야 합니다(덮어쓸 때는 크기의 차이만 계산합니다). |

저장 공간이 더 필요하면 슬라이더 단계 중 더 큰 값으로 `FileStorageStorageLimit`를 지정해 다시 요청합니다. 또는 플레이어가 직접 할당량을 늘릴 수 있도록 메인 메뉴의 해당 월드 Permissions 페이지를 안내합니다.

## 파일 이름 [#file-names]

스크립트에서 이름을 지정해 파일에 접근하면 게임은 이름의 해시를 실제 파일 이름으로 사용합니다. 저장소의 모든 파일은 하위 폴더 없이 같은 위치에 있으므로 파일을 그룹별로 구분하려면 `slot1-progress.bin`처럼 이름에 구분을 넣습니다.

| 규칙 | 결과 |
| --- | --- |
| Windows에서 파일 이름에 허용하지 않는 문자(`\ / : * ? " < > \|` 및 제어 문자)를 제거하고 앞뒤 공백을 잘라냅니다. | `saves/slot1.bin`과 `savesslot1.bin`은 같은 파일입니다. 아무 문자도 남지 않으면 "Given file name is not valid" 메시지와 함께 `ArgumentException`이 발생합니다. |
| `.wasmdata`로 끝나는 이름은 허용하지 않습니다. | "Accessing raw contents of internal files is not allowed." 메시지와 함께 `UnauthorizedAccessException`이 발생합니다. |
| ASCII 문자만 사용합니다. | 다른 문자가 들어간 이름으로 저장은 되지만 현재 게임 빌드에서는 다시 찾을 수 없습니다. `FileExists`는 `false`를 반환하고 파일은 여전히 할당량에 포함되며 `GetFiles`는 깨진 이름을 반환합니다. |
| 이름은 100자 이내로 정합니다. | 더 긴 이름은 101자로 잘립니다. 101자인 이름의 파일이 하나라도 생기면 `GetFiles`에서 예외가 발생합니다. |
| 대소문자를 구별합니다. | `Save.bin`과 `save.bin`은 서로 다른 파일입니다. |

## 플레이어가 직접 넣은 파일 읽기 [#reading-the-players-own-files]

`FileStorageReadRawFiles`(권한 요청 화면의 Read User Files)가 승인되면 `ReadFile`로 플레이어가 월드의 `LocalStorage` 폴더에 복사해 넣은 파일도 이름으로 찾을 수 있으며, 디스크상의 내용 그대로 반환합니다. 이런 파일은 할당량에 포함되지 않습니다. 에뮬레이터의 ROM처럼 플레이어가 직접 제공하는 콘텐츠를 월드에서 불러올 때 사용하는 기능입니다. 같은 이름으로 저장한 파일이 있으면 그 파일이 우선합니다.

`GetFiles`는 Read User Files 권한 승인 여부와 관계없이 플레이어가 넣은 파일을 나열합니다. 실제로 읽을 때만 이 권한이 필요합니다. 권한 요청 화면에는 월드가 이 파일들을 수정할 수 없다고 안내하지만, 현재 게임 빌드에서는 Read User Files 권한을 승인한 상태에서 해당 이름으로 `DeleteFile`을 호출하면 플레이어의 파일이 삭제되므로 건드리지 않습니다. `RenameFile`을 호출하면 새 이름으로 사본을 저장한 뒤 예외가 발생하며 플레이어의 파일은 그대로 남습니다. 같은 이름으로 `WriteFile`을 호출하면 저장 파일이 새로 생겨 이후부터는 플레이어가 넣은 파일 대신 그 파일이 조회됩니다.

## 현재 게임 빌드의 차이점 [#differences-in-the-current-game-build]

public-scripting 빌드 27800895의 파일 저장소 코드는 CCK 4.0.3-Preview.2-WASM에 들어 있는 코드보다 오래되었으며, Unity 에디터의 테스트 모드에서는 CCK 쪽 코드를 실행합니다. 에디터에서 정상적으로 저장하던 스크립트도 게임에서는 실패할 수 있으므로 표의 현재 게임 빌드를 기준으로 코드를 작성합니다.

| 호출 | 현재 게임 빌드 | 에디터의 CCK 4.0.3-Preview.2-WASM |
| --- | --- | --- |
| 아직 파일이 없는 이름으로 `WriteFile(name, bytes)` 또는 `RenameFile` 호출 | `FileStorageReadRawFiles` 권한이 없으면 `ArgumentNullException` 발생 | 파일 생성 |
| 아직 파일이 없는 이름으로 `WriteFile(name, bytes, offset)` 호출 | 원시 파일 읽기 권한과 관계없이 예외 발생(`ArgumentNullException` 또는 `FileNotFoundException`) | 파일 생성 |
| 존재하지 않는 파일에 `ReadFile(name)` 또는 `GetFileSize(name)` 호출 | 예외 발생(원시 파일 읽기 권한이 없으면 `ArgumentNullException`, 있으면 `FileNotFoundException`) | 빈 파일 또는 `0` 반환 |
| 존재하지 않는 파일에 `DeleteFile(name)` 호출 | 원시 파일 읽기 권한이 없으면 `ArgumentNullException` 발생 | 동작 없음 |
| 저장한 파일에 `DeleteFile` 호출 | `IOException` 발생, 파일 유지 | 파일 삭제 |
| 저장한 파일에 `RenameFile` 호출 | 새 이름으로 저장한 뒤 `IOException` 발생, 두 이름 모두 유지 | 이름 변경 |
| `WriteFile(name, bytes, offset)`에 0보다 큰 `offset` 전달 | 오프셋과 관계없이 기존 내용 전체를 유지하고 `bytes`를 덧붙임 | 앞부분 `offset`바이트를 복사하고(파일 끝을 넘는 부분은 0으로 채움) `bytes`를 쓴 뒤 기존 내용의 나머지를 유지 |
| `ReadFile(name, offset, 0)`에 0보다 큰 `offset` 전달 | 빈 파일 반환 | `offset`부터 파일 끝까지 읽음 |
| `GetFileSize(name)` | 129바이트 헤더와 이름을 포함한 디스크상의 크기 | 데이터 길이만 반환 |
| `GetFiles()` | 원시 파일 읽기 권한과 관계없이 플레이어가 폴더에 넣은 모든 파일도 나열 | 원시 파일 읽기 권한이 있을 때만 플레이어의 파일 나열 |
| 다른 호출이 폴더를 만들기 전에 `GetTotalSize()` 호출 | `DirectoryNotFoundException` 발생 | `0` 반환 |
| 플레이어가 넣은 파일에 `DeleteFile` 호출 | 파일 삭제 | `UnauthorizedAccessException` 발생 |
| 플레이어가 넣은 파일에 `RenameFile` 호출 | 새 이름으로 사본을 저장한 뒤 `IOException` 발생, 플레이어의 파일 유지 | `UnauthorizedAccessException` 발생 |
| 음수 `offset` 또는 `length` | 검사 없음 | `ArgumentOutOfRangeException` 발생 |
| ASCII 범위 밖의 문자가 들어간 이름 | 저장되지만 다시 찾을 수 없음 | 정상 동작 |
| `index.wasmdata` | 파일 검색에는 사용되지 않지만 기존 파일을 찾는 호출에서 기록하며 할당량에 포함 | 사용하지 않음 |

최신 코드가 게임 빌드에 반영될 때까지는 `FileStorageReadRawFiles`를 `FileStorageApiAllowed`와 함께 요청하고, 파일 이름을 짧게 정해 ASCII 문자만 사용합니다. `ReadFile`, `GetFileSize` 또는 `DeleteFile`을 호출하기 전에 `FileExists`로 파일이 있는지 확인합니다(`FileExists`를 한 번 호출하면 `GetTotalSize`에 필요한 폴더도 만들어집니다). 파일을 만들기 전에는 두 플래그를 모두 확인하고, 파일을 수정할 때 특정 오프셋에 쓰는 대신 `WriteFile(name, bytes)`로 전체 내용을 다시 씁니다. 데이터를 덧붙이려면 `WriteFile(name, bytes)`로 파일을 먼저 만들고, 파일이 존재할 때만 `WriteFile(name, bytes, GetFileSize(name))`를 사용합니다. 현재 게임 빌드에서는 0보다 큰 오프셋을 넘기면 끝에 덧붙이므로 이 방식이 동작합니다.

## 안전한 저장 [#saving-safely]

파일 전체를 쓸 때는 임시 파일에 저장한 뒤 기존 파일을 교체합니다. 현재 게임 빌드에서는 기존 파일을 먼저 삭제하고, 디스크 공간 부족 등으로 쓰기에 실패해도 교체하므로 일부만 기록된 파일이 남을 수 있습니다. 할당량 검사에 실패한 경우에는 파일에 손대기 전에 예외가 발생하므로 문제가 없습니다. 저장 데이터를 잃으면 곤란한 경우에는 아래 예제처럼 사본을 두 개 보관하고 번갈아 쓰며, 손상되거나 오래된 형식의 파일을 식별할 수 있도록 데이터에 버전 번호를 넣습니다.

게임은 각 파일에 무작위 키를 저장하고 그 키로 내용을 가립니다. 권한 요청 화면에서는 암호화된다고 안내하지만, 얼핏 내용을 알아볼 수 없게 하는 정도에 불과하며 누구나 자신의 저장 파일을 읽거나 수정할 수 있습니다. 파일 저장소에는 비밀 정보를 넣지 않으며, 플레이어가 데이터를 변경할 수 있으므로 불러오는 모든 값을 검사합니다.

## 예제 [#example]

이 월드 스크립트는 저장 슬롯 두 개에 번갈아 저장한 뒤 정상적으로 읽을 수 있는 가장 최신 데이터를 불러옵니다. 값이 바뀐 뒤 버튼이나 직접 작성한 코드에서 `Save`를 호출합니다.

```csharp
using System;
using System.Linq;
using UnityEngine;
using WasmScripting;

// World script. Keeps two save slots and writes them in turn, so a write that fails
// partway can only damage the older copy. Loads the newest slot that reads back cleanly.
public partial class TwoSlotSave : WasmBehaviour
{
    const uint Magic = 0x31564153; // "SAV1"
    static readonly string[] Slots = { "save-a.bin", "save-b.bin" };

    public int coins;
    public int level = 1;

    uint sequence;  // goes up by one with every save
    bool canRead;   // FileStorageApiAllowed
    bool canCreate; // FileStorageReadRawFiles as well, needed to create files in this game build
    bool loaded;

    void Start()
    {
        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions p)
    {
        try
        {
            canRead = p.FileStorageApiAllowed;
            canCreate = canRead && p.FileStorageReadRawFiles;
            if (canRead && !loaded)
            {
                loaded = true;
                LoadNewest();
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Save] " + e.GetBaseException().Message);
        }
    }

    [ExternallyVisible]
    public void Save()
    {
        if (!canRead) return;
        string slot = Slots[(int)((sequence + 1) % 2)];
        try
        {
            if (!canCreate && !FileStorage.FileExists(slot)) return;
            using var w = new BufferWriter(16);
            w.Write(Magic);
            w.Write(sequence + 1);
            w.Write(coins);
            w.Write(level);
            FileStorage.WriteFile(slot, w.Span);
            sequence++;
        }
        catch (Exception e)
        {
            // The quota or the file limit was reached, or storage was just turned off.
            Debug.LogWarning("[Save] could not save " + slot + ": " + e.GetBaseException().Message);
        }
    }

    void LoadNewest()
    {
        bool found = false;
        foreach (string slot in Slots)
        {
            if (!TryRead(slot, out uint seq, out int savedCoins, out int savedLevel)) continue;
            if (found && seq <= sequence) continue;
            found = true;
            sequence = seq;
            coins = savedCoins;
            level = savedLevel;
        }
    }

    static bool TryRead(string slot, out uint seq, out int coins, out int level)
    {
        seq = 0;
        coins = 0;
        level = 1;
        try
        {
            if (!FileStorage.FileExists(slot)) return false;
            // Copy the bytes out: in the game, CVRFile.Bytes points at memory the
            // CVRFile frees later. (System.Linq makes this line compile in Unity too.)
            byte[] data = FileStorage.ReadFile(slot).Bytes.ToArray();
            var r = new BufferReader(data);
            if (r.Remaining != 16) return false;
            r.Read(out uint magic);
            r.Read(out seq);
            r.Read(out coins);
            r.Read(out level);
            // Players can edit or damage their files, so check every value.
            return magic == Magic && coins >= 0 && level >= 1 && level <= 100;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Save] could not read " + slot + ": " + e.GetBaseException().Message);
            return false;
        }
    }
}
```

[BufferWriter와 BufferReader](api/buffer-reader-writer.md)를 사용하면 위 예제처럼 바이트 데이터를 간편하게 구성할 수 있습니다. [파일 저장소 메모장](examples/05-file-storage-notepad.md) 예제에서는 텍스트를 저장하며, [월드 권한](world-permissions.md#complete-example) 문서에는 플레이어가 저장 권한을 거부해도 계속 동작하는 설정 저장 예제가 있습니다.

## 파일 저장 위치 [#where-the-files-are]

월드마다 폴더가 따로 있으므로 각 월드는 독립된 할당량과 파일 이름을 사용합니다.

| 운영체제 | 폴더 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\LocalStorage\` |
| Proton을 사용하는 Linux | 게임이 설치된 Steam 라이브러리 안의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/LocalStorage/` |

월드의 권한 페이지에서 Open Storage Folder 버튼을 누르면 해당 폴더가 열립니다. 저장한 파일은 `<hash>.wasmdata`라는 이름으로 기록되므로 파일 이름만으로 구별할 수 없으며, 플레이어가 직접 넣은 파일의 이름은 그대로 유지됩니다. Build & Test 세션은 게시된 월드와 별개의 월드 ID를 사용합니다. 테스트 중 저장소를 초기화하려면 월드에서 나와 `LocalStorage` 폴더를 삭제한 뒤 월드를 다시 로드합니다. 권한 요청 화면도 다시 표시하려면 같은 위치에 있는 `WasmPermissions.json`도 삭제합니다.

## 관련 문서 [#related]

[월드 권한](world-permissions.md)에서는 저장 권한과 할당량을 요청하는 방법을 다룹니다. [제한](limits.md)에는 모든 제한 사항이 정리되어 있으며, [권한](permissions.md)에서는 저장소 이외에 스크립트가 접근할 수 있는 대상을 설명합니다.
