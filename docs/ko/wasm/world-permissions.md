---
title: 월드 권한
description: "월드 스크립트의 선택 권한(실제 사용자 ID, 파일 저장소, 플레이어 자신의 파일) 요청, 플레이어에게 보이는 내용과 응답 처리 방법입니다."
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "6c3a99053c37"
---

월드 스크립트는 플레이어의 실제 사용자 ID, 할당량이 정해진 파일 저장소, 플레이어가 월드의 저장소 폴더에 넣은 파일 읽기 등의 선택적 권한을 요청할 수 있습니다. `WorldPermissions.Request`로 요청하면 플레이어가 퀵 메뉴의 권한 페이지에서 승인 여부를 결정하고, 스크립트는 `OnWorldPermissionsChanged`에서 응답을 받습니다. 월드 스크립트만 권한을 요청할 수 있으며 플레이어가 거부해도 월드는 계속 동작해야 합니다.

## 권한별 기능 [#what-each-permission-unlocks]

권한은 `WasmScripting.WorldPermissions` 클래스의 필드로 지정합니다. 아무 값도 설정하지 않고 `new WorldPermissions()`로 인스턴스를 만들면 다음 기본값을 갖습니다.

| 필드 | 타입 | 기본값 | 허용되는 기능 | 권한이 없는 경우 |
| --- | --- | --- | --- | --- |
| `AccessUserIdentity` | `bool` | `false` | `Player.GetUserId()`가 각 플레이어의 실제 사용자 ID를 반환합니다. | `GetUserId()`는 모든 플레이어에 대해 `00000000-0000-0000-0000-000000000000`을 반환합니다. `GetUsername()`은 권한과 관계없이 동작합니다. |
| `FileStorageApiAllowed` | `bool` | `false` | [파일 저장소](file-storage.md) API를 사용할 수 있습니다. | 모든 `FileStorage` 호출에서(`GetTotalCapacity()` 제외) 메시지가 `File Storage API is currently not permitted.`로 시작하는 예외가 발생합니다. |
| `FileStorageReadRawFiles` | `bool` | `false` | 플레이어가 월드의 저장소 폴더에 복사해 넣은 파일을 읽을 수 있습니다. 현재 게임 빌드에서는 `WriteFile`로 아직 존재하지 않는 파일을 생성할 때도 필요합니다. | 저장된 파일이 없는 이름으로 읽기 또는 삭제를 시도하면 `ArgumentNullException`이 발생합니다. 새 파일에 처음 쓸 때도 동일한 예외가 발생합니다. |
| `FileStorageStorageLimit` | `long` | `4194304` (4 MB) | 월드가 쓰는 모든 데이터의 할당량을 바이트 단위로 지정합니다. | 플레이어가 권한 요청에 응답한 적이 없는 월드의 할당량은 0입니다. |
| `HttpApiAllowed` | `bool` | `false` | 아직 지원하는 기능은 없습니다. 현재 게임 빌드에는 스크립트용 HTTP API가 없어 선택한 값만 저장합니다. | |
| `HttpAllowedDomains` | `string[]` | `null` | 아직 지원하는 기능은 없습니다. 도메인 목록을 플레이어에게 표시하고 선택한 권한과 함께 저장합니다. 모든 항목은 `https://`로 시작해야 합니다. | |

사용자 ID에 대한 권한 설정은 월드 자체의 스크립트에만 적용되는 것이 아닙니다. `Player.GetUserId()`는 현재 접속한 월드의 권한 설정에 따라 값을 반환하므로 월드에 해당 권한이 허용되면 같은 클라이언트의 프롭에서도 실제 ID를 얻을 수 있습니다.

## 권한 요청 [#asking]

```csharp
public static void Request(WorldPermissions permissions);
public static WorldPermissions CurrentPermissions { get; }
```

월드에 필요한 권한을 `WorldPermissions`의 필드에 지정하고 `Request`에 전달합니다. 설정하지 않은 필드는 기본값을 유지하므로 파일 저장소 권한만 지정해도 4 MB의 할당량을 함께 요청합니다.

```csharp
using UnityEngine;
using WasmScripting;

public partial class AskForIdentity : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions { AccessUserIdentity = true });
    }

    void OnWorldPermissionsChanged()
    {
        Debug.Log("[Ask] user IDs allowed: " + WorldPermissions.CurrentPermissions.AccessUserIdentity);
    }
}
```

`Request`는 즉시 반환하며 응답을 알려 주지 않습니다. 나중에 `OnWorldPermissionsChanged`에서 응답을 받고, 플레이어가 요청 창을 무시하면 응답을 받지 못합니다. 플레이어에게 요청 창이 표시되는 조건은 다음과 같습니다.

| 규칙 | 스크립트에 미치는 영향 |
| --- | --- |
| 월드 로드당 최대 한 번 표시 | 처음으로 요청 창을 표시하는 요청에서 해당 월드 로드의 표시 기회를 사용합니다. 같은 방문 중 이후의 `Request`는 다른 권한을 요청하더라도 아무 동작도 하지 않습니다. 월드에 다시 입장하면 새로 로드됩니다. |
| 설정이 같으면 표시되지 않음 | 요청 내용이 플레이어가 이 월드에 저장한 설정(모든 플래그, 할당량, 도메인 목록)과 정확히 같으면 요청 창이 열리지 않습니다. 차이가 있으면 권한을 줄여서 요청하는 경우에도 창이 열립니다. |
| 월드별 권한 설정 저장 | 응답은 해당 월드에 대해 저장되며 게임을 재시작하더라도 이후 방문할 때마다 불러옵니다. |
| `Start`부터 요청 | 게임은 월드 로드가 끝난 뒤에야 로드당 한 번이라는 표시 제한을 초기화하고 저장된 설정을 읽습니다. `Awake` 또는 월드 로드 중 호출되는 `OnWorldPermissionsChanged` 안에서 요청하면 이전 월드에서 이미 요청 창이 표시된 경우 요청이 무시될 수 있습니다. |
| 슬라이더에서 선택 가능한 할당량 요청 | 요청 창의 슬라이더는 정해진 단계만 선택할 수 있으며 플레이어의 응답에는 요청한 값에 가장 가까운 단계가 저장됩니다. 요청한 할당량이 정해진 단계에 없으면 저장한 설정이 요청 내용과 일치할 수 없어 방문할 때마다 요청 창이 나타납니다. |
| 도메인은 `https://`로 시작 | 빈 항목이 있거나 다른 스킴을 사용하면 `Request`에서 메시지가 `only https protocol is allowed in http api`인 예외가 발생하고 요청 창이 표시되지 않습니다. 아직 창이 표시되지 않았으므로 목록을 수정해 같은 방문 중 다시 요청할 수 있습니다. |

할당량은 1, 2, 3, 4, 6, 8, 12, 16, 24, 32, 48, 64, 96, 128, 192, 256, 384, 512, 768 KB와 같은 숫자의 MB 단위 값, 그리고 1, 2, 3, 4, 6, 8, 12, 16 GB에서 선택할 수 있습니다. 1 KB는 1024바이트입니다. 기본값인 4 MB와 `64 * 1024`도 선택 가능한 값입니다.

일부 권한만 허용한 경우에도 그대로 저장됩니다. 플레이어가 권한 일부를 끄면 다음 방문 시 저장된 설정이 요청 내용과 달라져 방문당 한 번씩 요청 창이 다시 열립니다. 일반적으로 의도한 동작이지만, 한 번만 요청하려면 플레이어가 이미 응답했을 때 요청하지 않도록 처리합니다.

```csharp
using WasmScripting;

public partial class AskOnce : WasmBehaviour
{
    bool heardSavedChoices;

    void OnWorldPermissionsChanged()
    {
        heardSavedChoices = true;
    }

    void Start()
    {
        // Every saved answer has a quota of at least 1 KB (the slider's lowest step).
        // A world this player has never answered reports 0.
        bool answeredBefore = heardSavedChoices
            && WorldPermissions.CurrentPermissions.FileStorageStorageLimit > 0;
        if (answeredBefore) return;

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
        });
    }
}
```

## 플레이어에게 표시되는 화면 [#what-the-player-sees]

권한을 요청하면 퀵 메뉴가 열리고 "World Requesting Permissions"라는 제목의 대화 상자가 나타납니다. "This World is requesting certain permissions to function fully. Would you like to review and approve the requested permissions?"라는 메시지로 권한을 검토하고 승인할지 묻습니다. Review와 Ignore 버튼이 있습니다.

Ignore를 누르면 메뉴가 닫힙니다. 아무 설정도 저장되지 않고 스크립트에도 응답이 전달되지 않으므로 이번 방문에서는 거부한 것으로 처리합니다. Review를 누르면 "Configure World Permissions" 페이지가 열립니다. 제목 아래에 월드 ID와 함께 토글의 초기값이 월드에서 권장하는 설정이라는 설명이 표시됩니다.

| 컨트롤 | 동작 |
| --- | --- |
| User Identity | `AccessUserIdentity`를 설정합니다. 툴팁에는 사용자 이름도 포함된다고 안내하지만 실제로 권한이 필요한 기능은 사용자 ID 조회뿐입니다. |
| File Storage | `FileStorageApiAllowed`를 설정합니다. |
| Read User Files | `FileStorageReadRawFiles`를 설정합니다. File Storage를 끄면 비활성화됩니다. |
| Open Storage Folder | 월드의 `LocalStorage` 폴더를 파일 탐색기에서 엽니다(Proton에서는 Wine의 자체 파일 브라우저). |
| File Storage Limit | 정해진 할당량 단계 중 하나를 선택하는 슬라이더로, 값이 "4 MB"와 같은 텍스트로 표시됩니다. File Storage를 끄면 비활성화됩니다. |
| HTTPS Requests | `HttpApiAllowed`를 설정하며 요청에 지정한 도메인 목록이 아래에 표시됩니다. |
| Apply | 해당 월드의 권한 설정을 저장하고 스크립트에 전달합니다. |

각 토글의 초기값은 요청 내용과 같지만 플레이어는 Apply를 누르기 전에 어느 토글이든 바꾸거나 슬라이더를 올리고 내릴 수 있습니다. 따라서 모든 권한을 허용할 수도 있고, 일부만 허용하거나(Read User Files 없이 파일 저장소만 허용하거나 요청보다 작은 할당량을 선택하는 경우) 모두 거부할 수도 있습니다. 스크립트는 모든 경우를 처리해야 합니다.

## 스크립트의 응답 수신 시점 [#when-your-script-learns-the-answer]

월드의 임의의 `WasmBehaviour`에 다음 형식 중 하나로 이벤트를 정의합니다.

```csharp
void OnWorldPermissionsChanged();
void OnWorldPermissionsChanged(WorldPermissions granted);
```

월드 로드 중 이벤트가 한 번 실행되면서 플레이어가 해당 월드에 저장해 둔 설정이 전달됩니다(응답한 적이 없으면 모든 권한이 꺼져 있고 할당량은 0). 요청 창에서 또는 나중에 메뉴에서 해당 월드의 Apply를 누를 때마다 다시 실행됩니다. 비활성 오브젝트에 붙은 비헤이비어를 포함해 이벤트를 정의한 모든 비헤이비어에 전달됩니다. 이벤트 실행 전에 `WorldPermissions.CurrentPermissions`가 갱신되며 매개변수가 있는 형식에서는 같은 오브젝트가 전달됩니다. 처음 이벤트가 호출되기 전까지 `CurrentPermissions`는 첫 번째 표에 표시된 클래스의 기본값을 갖습니다.

이벤트 실행 중에는 새로운 권한 설정이 이미 `FileStorage`에 적용되어 있으므로 그 자리에서 저장 데이터를 불러올 수 있습니다. `Player.GetUserId()`는 예외입니다. 플레이어가 Apply를 눌러 이벤트가 호출된 경우 이벤트가 반환될 때까지 `GetUserId()`는 이전 권한 설정에 따라 값을 반환합니다. 예를 들어 플래그를 설정해 두고 `Update`에서 처리하는 방식으로 한 프레임 뒤에 사용자 ID를 읽습니다.

이 이벤트 안에서 예외를 직접 처리합니다. 대부분의 이벤트는 스크립트 밖으로 전파되는 예외를 처리하고 로그에 기록하지만 이 이벤트에서는 그렇게 하지 않습니다. 해당 스크립트에서 이벤트 호출이 중단되고 아직 차례가 오지 않은 스크립트는 이벤트를 받지 못합니다(`WorldPermissions.CurrentPermissions`에는 이미 새 설정이 들어 있습니다). 로그에는 원래 예외나 메시지 없이 `TrapException`만 표시됩니다. 스크립트는 계속 실행되며 이후 이벤트도 받지만, 플레이어가 Apply를 누른 뒤 이런 상황이 발생하면 월드를 다시 로드할 때까지 `Player.GetUserId()`는 이전 설정에 따라 값을 반환합니다.

## 이후 권한 설정 변경 및 철회 [#changing-or-revoking-a-choice-later]

플레이어는 언제든 권한 설정을 변경할 수 있습니다. 메인 메뉴에서 월드 상세 페이지를 열고 Permissions를 누르면 저장된 설정으로 동일한 페이지가 열립니다. 설정을 변경하면 Apply 버튼이 활성화됩니다. 현재 접속 중인 월드라면 스크립트에서 즉시 `OnWorldPermissionsChanged`를 받습니다.

권한 철회도 포함됩니다. File Storage를 끄면 그 순간부터 모든 `FileStorage` 호출에서 다시 예외가 발생하므로 다음 저장이 실패할 때까지 기다리지 말고 이벤트 안에서 저장을 중단합니다.

## 프롭과 아바타 [#props-and-avatars]

프롭과 아바타에도 이 API가 있지만 실질적으로 활용할 수 있는 기능은 없습니다. `Request`는 컴파일되며 요청 창을 띄우거나 예외를 발생시키지 않고 반환합니다. 프롭은 `OnWorldPermissionsChanged`를 받지 않으므로 `CurrentPermissions`가 클래스의 기본값을 유지합니다. 다른 플레이어의 클라이언트에 로드된 아바타도 마찬가지입니다. 현재 게임 빌드에서는 착용자 자신의 클라이언트에서 월드의 `OnWorldPermissionsChanged`를 아바타에도 전달하므로 이때 `CurrentPermissions`에는 월드의 권한 설정이 반영됩니다. 그래도 아바타는 권한을 요청하거나 `FileStorage`를 사용할 수 없습니다. 여러 콘텐츠 유형에서 코드를 공유한다면 권한을 처리하는 부분을 `#if CVR_SCRIPTING_CONTEXT_WORLD`로 감쌉니다.

## 테스트 [#testing]

게임은 월드 폴더의 `WasmPermissions.json`에 권한 설정을 저장합니다. 파일 저장소에서 사용하는 `LocalStorage` 폴더와 같은 위치에 있습니다.

| 시스템 | 폴더 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\ChilloutVR\WorldData\<world ID>\` |
| Proton을 사용하는 Linux | 게임이 설치된 Steam 라이브러리 내의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/Local/ChilloutVR/WorldData/<world ID>/` |

월드 ID는 권한 페이지의 제목 아래에 표시됩니다. Build & Test 세션에서는 게시된 월드의 ID를 사용하지 않습니다. CCK가 테스트 빌드에 별도의 ID를 부여하므로 테스트 세션의 권한 설정과 파일은 별도로 보관됩니다.

1. 월드를 Build & Test로 실행하고 권한 요청에 응답합니다.
2. 월드를 나간 뒤 `WasmPermissions.json`을 삭제하고(저장 데이터까지 지우려면 월드 폴더 전체를 삭제) 월드를 다시 로드합니다. 파일은 월드 로드 시 읽으므로 월드에 접속한 상태에서 삭제해도 다음 로드 전까지는 아무 변화가 없습니다.
3. 모든 권한을 켜고 Apply, File Storage를 켜고 Read User Files를 끈 상태에서 Apply, 모든 권한을 끄고 Apply, 요청보다 작은 할당량 선택, Ignore 등 각 응답으로 반복해서 테스트합니다.
4. 게시된 월드에 접속한 상태에서 월드 상세 페이지의 권한 설정을 변경하고 스크립트가 변경된 설정을 따르는지 확인합니다.

게임은 권한 요청 창에 관한 내용을 로그에 기록하지 않으므로 `Debug.Log("[Save] storage=" + p.FileStorageApiAllowed + " raw=" + p.FileStorageReadRawFiles + " limit=" + p.FileStorageStorageLimit)`과 같이 이벤트에서 받은 값을 로그에 남깁니다. 로그 위치는 [컴파일러 오류와 디버깅](errors-and-debugging.md#where-the-log-is)에 나와 있습니다.

## 전체 예제 [#complete-example]

이 월드 스크립트는 월드에 다시 방문해도 음악 볼륨 설정을 유지합니다. 저장소 권한이 없어도 볼륨 조절은 동작하며 다음 방문 시 볼륨만 초기값으로 돌아갑니다. 그 이유는 텍스트 레이블로 플레이어에게 알려 줍니다. 저장소 권한이 있지만 Read User Files가 꺼져 있으면 현재 게임 빌드에서는 기존 저장 파일을 갱신할 수는 있어도 새 파일을 만들 수는 없으므로 해당 상태를 안내합니다. 플레이어가 저장소 권한을 허용하기 전에 선택한 볼륨도 유지하며 권한이 허용되면 저장합니다. 파일 쓰기에 실패해도(할당량이 너무 작거나 방금 저장소 권한이 철회된 경우) 로그에 기록하고 슬라이더는 계속 동작합니다.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

// World script. Remembers the music volume between visits when the player allows
// file storage, and keeps it for the current visit only when they don't.
public partial class MusicVolumeSave : WasmBehaviour
{
    public AudioSource music;
    public TMP_Text status;

    const string FileName = "settings.bin";
    const byte FormatVersion = 1;

    float volume = 0.5f;
    bool changedThisVisit; // the player moved the slider before storage was allowed
    bool storage;          // FileStorage calls are allowed
    bool canCreate;        // the save file may be created (see UsePermissions)
    bool hasFile;          // the save file exists
    bool loaded;

    void Start()
    {
        ApplyVolume();
        UsePermissions(WorldPermissions.CurrentPermissions);

        WorldPermissions.Request(new WorldPermissions
        {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 64 * 1024, // a step on the quota slider
        });
    }

    void OnWorldPermissionsChanged(WorldPermissions granted)
    {
        try
        {
            UsePermissions(granted);
        }
        catch (Exception e)
        {
            Debug.LogError("[MusicVolumeSave] " + e.GetBaseException().Message);
        }
    }

    // Wired to a UI Slider's On Value Changed (dynamic float).
    [ExternallyVisible]
    public void SetVolume(float value)
    {
        volume = Mathf.Clamp01(value);
        changedThisVisit = true;
        ApplyVolume();
        Save();
    }

    void UsePermissions(WorldPermissions p)
    {
        storage = p.FileStorageApiAllowed;
        // In the current game build, creating a file that does not exist yet
        // also needs FileStorageReadRawFiles. An existing file can be read and
        // overwritten with FileStorageApiAllowed alone.
        canCreate = storage && p.FileStorageReadRawFiles;

        if (storage && !loaded)
        {
            loaded = true;
            Load(apply: !changedThisVisit);
            if (changedThisVisit) Save(); // keep what the player chose this visit
        }
        ShowStatus();
    }

    void Load(bool apply)
    {
        try
        {
            hasFile = FileStorage.FileExists(FileName);
            if (!hasFile || !apply) return;
            CVRFile file = FileStorage.ReadFile(FileName);
            var reader = new BufferReader(file.Bytes);
            if (reader.Remaining < 5) return;
            reader.Read(out byte version);
            reader.Read(out float saved);
            if (version != FormatVersion || float.IsNaN(saved)) return;
            volume = Mathf.Clamp01(saved);
            ApplyVolume();
        }
        catch (Exception e)
        {
            Debug.LogWarning("[MusicVolumeSave] could not read the save: " + e.GetBaseException().Message);
        }
    }

    void Save()
    {
        if (!storage || (!canCreate && !hasFile)) return;
        try
        {
            using var writer = new BufferWriter(8);
            writer.Write(FormatVersion);
            writer.Write(volume);
            FileStorage.WriteFile(FileName, writer.Span);
            hasFile = true;
        }
        catch (Exception e)
        {
            // Quota reached, or storage was turned off a moment ago.
            Debug.LogWarning("[MusicVolumeSave] could not save: " + e.GetBaseException().Message);
        }
        ShowStatus();
    }

    void ApplyVolume()
    {
        if (music != null) music.volume = volume;
    }

    void ShowStatus()
    {
        if (status == null) return;
        if (!storage)
            status.text = "Your volume is kept for this visit only. Allow File Storage in this world's permissions to keep it.";
        else if (canCreate || hasFile)
            status.text = "Your volume is saved for your next visit.";
        else
            status.text = "Saving also needs Read User Files in this game build.";
    }
}
```

UI Slider의 On Value Changed를 `SetVolume`에 연결하고 Inspector에서 음악을 재생하는 소스와 텍스트 레이블을 할당합니다. 위 테스트 절차에 따라 각 응답에서 슬라이더가 계속 동작하는지, 모든 권한을 허용했을 때만 다음 방문에 볼륨이 복원되는지 확인합니다.

## 관련 문서 [#related]

[파일 저장소](file-storage.md)에서는 이 권한으로 사용할 수 있는 API와 할당량, 현재 게임 빌드 특유의 동작을 다룹니다. [권한](permissions.md)에서는 플레이어의 허용 여부와 관계없이 모든 스크립트에 적용되는 검사를 다룹니다. [네트워킹](networking.md)은 별도의 권한 없이 사용할 수 있습니다.
