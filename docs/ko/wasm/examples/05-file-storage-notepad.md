---
title: "05: 파일 저장소 메모장"
description: FileStorage로 텍스트를 디스크에 저장하고, 월드 권한을 요청하며 UI 이벤트로 입력을 받는 월드용 메모장입니다.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "0defd506ec88"
---

이 월드용 메모장은 플레이어가 월드를 나갔다 다시 들어와도 입력한 텍스트를 컴퓨터에 보관합니다. 플레이어는 `TMP_InputField`에 텍스트를 입력하고 Save, Load, Clear 버튼으로 `FileStorage` 파일에 저장하거나 불러오거나 삭제할 수 있습니다. 처음 로드할 때 스크립트는 64 KB의 할당량과 함께 파일 저장소 권한을 요청하며, 플레이어가 거부하더라도 상태 메시지를 표시하면서 계속 동작합니다. 파일 저장소는 월드에서만 사용할 수 있습니다.

## 씬 설정 [#scene-setup]

1. 월드에 월드 좌표계 `Canvas`를 만듭니다.
2. 텍스트 입력용 `TMP_InputField`를 자식으로 추가합니다. 여러 줄 입력은 선택 사항입니다.
3. 상태 메시지용 `TextMeshProUGUI`를 자식으로 추가합니다. 불러온 텍스트를 별도로 표시하려면 하나 더 추가합니다.
4. 자식으로 `Button`을 세 개 추가하고 각각 `SaveBtn`, `LoadBtn`, `ClearBtn`으로 이름을 지정합니다.
5. 게임 오브젝트를 만들고 `Notepad` 컴포넌트를 추가합니다. `Input Field`에 입력 필드를, `Status Label`에 상태 메시지용 레이블을, `Display Label`에 불러온 텍스트를 표시할 레이블을 지정합니다(필요 없으면 비워 둡니다). `File Name`의 기본값은 `notepad.txt`입니다.
6. 입력 필드의 On Value Changed (String) 목록에 `Notepad`를 대상으로 하는 항목을 추가하고, 위쪽의 동적 인수 영역에서 `OnTextChanged`를 선택합니다. 키를 입력할 때마다 현재 텍스트가 전달됩니다.
7. 각 버튼의 On Click () 목록에서 `OnSaveClicked`, `OnLoadClicked`, `OnClearClicked`를 각각 선택합니다.

## 코드 [#code]

월드용 스크립트입니다.

```csharp
using System;
using System.Text;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Notepad : WasmBehaviour
{
    public TMP_InputField inputField;
    public TextMeshProUGUI displayLabel;
    public TextMeshProUGUI statusLabel;
    public string fileName = "notepad.txt";

    [WasmSerialized] private string pendingText = string.Empty;
    [WasmSerialized] private bool permissionsRequested;

    void Start()
    {
        if (!permissionsRequested)
        {
            WorldPermissions.Request(new WorldPermissions
            {
                FileStorageApiAllowed = true,
                // The current game build cannot create a file without this.
                FileStorageReadRawFiles = true,
                FileStorageStorageLimit = 64 * 1024,
            });
            permissionsRequested = true;
        }
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnTextChanged(string text)
    {
        pendingText = text ?? string.Empty;
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("FileStorage permission not granted.");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            byte[] bytes = Encoding.UTF8.GetBytes(pendingText);
            FileStorage.WriteFile(fileName, bytes.AsSpan());
            SetStatus($"Saved {bytes.Length} bytes.");
        }
        catch (Exception ex)
        {
            SetStatus($"Save failed: {ex.Message}");
        }
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        LoadFromDisk();
    }

    [ExternallyVisible]
    public void OnClearClicked()
    {
        try
        {
            if (FileStorage.FileExists(fileName))
                FileStorage.DeleteFile(fileName);
            pendingText = string.Empty;
            if (inputField != null) inputField.SetTextWithoutNotify(string.Empty);
            if (displayLabel != null) displayLabel.text = string.Empty;
            SetStatus("Cleared.");
        }
        catch (Exception ex)
        {
            SetStatus($"Clear failed: {ex.Message}");
        }
    }

    public void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Permission granted.");
            LoadFromDisk();
        }
        else
        {
            SetStatus("Permission denied.");
        }
    }

    private void LoadFromDisk()
    {
        if (!WorldPermissions.CurrentPermissions.FileStorageApiAllowed)
        {
            SetStatus("Waiting for storage permission...");
            return;
        }
        if (string.IsNullOrEmpty(fileName))
        {
            SetStatus("File name is empty.");
            return;
        }

        try
        {
            if (!FileStorage.FileExists(fileName))
            {
                SetStatus("No saved note.");
                return;
            }

            CVRFile file = FileStorage.ReadFile(fileName);
            string text = (file != null && file.Length > 0)
                ? Encoding.UTF8.GetString(file.Bytes)
                : string.Empty;

            pendingText = text;
            if (inputField != null) inputField.SetTextWithoutNotify(text);
            if (displayLabel != null) displayLabel.text = text;
            SetStatus($"Loaded {text.Length} chars.");
        }
        catch (Exception ex)
        {
            SetStatus($"Load failed: {ex.Message}");
        }
    }

    private void SetStatus(string text)
    {
        if (statusLabel != null) statusLabel.text = text;
    }
}
```

[/assets/examples/05_Notepad.cs](/assets/examples/05_Notepad.cs)에서도 다운로드할 수 있습니다.

스크립트에서는 `TMP_InputField`와 그 멤버인 `text`, `SetTextWithoutNotify`를 사용할 수 있습니다. 텍스트를 불러오거나 지울 때는 `SetTextWithoutNotify`로 입력 필드를 갱신해 On Value Changed 이벤트가 발생하여 `OnTextChanged`를 다시 호출하는 일을 막습니다. 다른 쓰기 작업과 마찬가지로 스크립트가 속한 월드의 입력 필드에만 값을 쓸 수 있습니다.

## 플레이어에게 표시되는 화면 [#what-the-player-sees]

`Start`의 `WorldPermissions.Request(...)` 호출은 퀵 메뉴를 열고 권한을 검토할지 묻는 "World Requesting Permissions" 안내를 띄웁니다. 플레이어는 Review 또는 Ignore 버튼을 누를 수 있습니다. Review를 누르면 Configure World Permissions 페이지가 열리고 요청한 설정값이 미리 적용됩니다. File Storage와 Read User Files 토글이 켜져 있고, 저장 한도 슬라이더에는 "File Storage Limit: 64 KB"가 표시됩니다. 플레이어는 모든 설정을 변경할 수 있으며 Apply를 눌러 확정합니다.

게임은 월드를 로드할 때마다 안내를 최대 한 번만 표시하며, 요청한 권한이 플레이어가 이전에 해당 월드에 저장한 설정과 다를 때만 표시합니다. 저장 한도를 비롯한 모든 필드를 비교하므로 플레이어가 슬라이더의 값을 바꿨다면 월드에 다시 들어왔을 때 다음 요청을 다른 설정으로 판단해 안내를 다시 띄웁니다.

## 권한 요청 흐름 [#permission-flow]

1. 월드를 로드하면 게임은 플레이어가 해당 월드에 저장한 권한 설정을 읽고 그 설정이 적용된 상태에서 `OnWorldPermissionsChanged`를 실행합니다. 메서드는 이름으로 찾으므로 별도의 특성이 필요하지 않습니다. 첫 방문 때는 아직 허용된 권한이 없습니다.
2. `Start`에서 권한을 요청합니다. 현재 게임 빌드에서는 `FileStorageReadRawFiles` 권한 없이 새 파일을 처음 저장하면 예외가 발생하므로 이 권한도 함께 요청합니다([파일 저장소](../file-storage.md#differences-in-the-current-game-build) 참고). 저장 작업을 감싼 `try`와 `catch`에서 이 경우를 처리해 상태 메시지에 표시합니다.
3. 플레이어가 Apply를 누르면 게임은 권한 설정을 저장하고 `OnWorldPermissionsChanged`를 다시 실행합니다. 스크립트는 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`를 다시 읽고 메모를 불러옵니다.
4. 이후 방문에서도 같은 방식으로 저장된 설정이 적용되므로 권한 요청 없이 메모를 불러옵니다. `permissionsRequested`는 한 세션에서 스크립트가 권한을 두 번 요청하지 않도록 하는 데만 쓰입니다.

플레이어는 나중에 게임 메뉴에서 해당 월드의 권한 페이지를 다시 열 수 있습니다. 변경 사항을 적용하면 스크립트가 `OnWorldPermissionsChanged`를 다시 받습니다. 권한 요청 화면은 [월드 권한](../world-permissions.md)에 자세히 나와 있습니다.

## 권한 거부 시 동작 [#when-permission-is-denied]

File Storage가 꺼져 있으면 `GetTotalCapacity()`를 제외한 모든 `FileStorage` 호출에서 예외가 발생합니다. 메시지의 첫 줄은 `File Storage API is currently not permitted.`이고 둘째 줄은 `You must request permissions from the user and the user must accept.`입니다. 따라서 Save와 Load는 먼저 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`를 확인하고, 모든 핸들러는 파일 관련 호출을 `try`와 `catch`로 감쌉니다(Clear는 예외 처리에만 의존합니다). 플레이어가 권한을 거부하거나 나중에 끄더라도 UI는 계속 동작하며 Save, Load, Clear는 실패 원인을 상태 메시지에 표시합니다.

그 밖에도 할당량(한도를 초과하는 쓰기 작업에서는 `The directory size limit was reach...` 예외가 발생합니다), 파일 1000개 제한, 파일 이름과 관련된 오류가 발생할 수 있습니다. 파일 이름에 쓸 수 없는 문자는 제거되고 이름은 약 100자로 잘리며, `.wasmdata`로 끝나는 이름은 거부됩니다. 현재 게임 빌드에서는 존재하지 않는 파일을 `ReadFile`로 읽으면 예외가 발생하므로 먼저 `FileExists`로 확인합니다.

## 메모 저장 위치 [#where-the-note-is-saved]

게임은 각 월드의 데이터를 `%LOCALAPPDATA%\ChilloutVR\WorldData\` 아래에 월드 ID를 이름으로 하는 폴더를 만들어 보관합니다. 스크립트가 작성한 파일은 그 안의 `LocalStorage` 폴더에 암호화된 상태로 저장되고, 플레이어의 권한 설정은 같은 위치의 `WasmPermissions.json`에 저장됩니다. 권한 페이지에서 Open Storage Folder 버튼을 누르면 `LocalStorage` 폴더가 열립니다.

Build & Test에서는 업로드한 월드와 다른 ID를 사용하므로 테스트 세션의 폴더, 저장된 메모와 권한 설정이 따로 관리됩니다. 업로드한 월드에서는 권한 요청이 다시 표시됩니다. 권한 페이지(요청 화면에서 Review를 누르면 열림)의 제목 아래에는 월드 ID가 표시되며, Open Storage Folder 버튼을 누르면 해당 월드의 `LocalStorage` 폴더가 열립니다.

테스트를 처음부터 다시 진행하려면 `WasmPermissions.json`을 삭제해 권한 요청이 다시 표시되도록 합니다. 저장한 메모까지 지우려면 폴더 전체를 삭제합니다.

## 동작 범위 [#where-it-works]

`FileStorage`, `WorldPermissions`, `OnWorldPermissionsChanged`는 월드용입니다. 프롭에서는 호출이 컴파일되지만 아무 동작도 하지 않습니다. `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`가 계속 `false`이므로 이 스크립트는 "Waiting for storage permission..."만 표시합니다. 현재 게임 빌드의 아바타에서는 상태 레이블에 값을 써도 예외가 발생하므로 아무것도 표시되지 않습니다. 착용자 자신의 클라이언트에 있는 아바타는 월드의 `OnWorldPermissionsChanged`를 받지만 `FileStorage` 호출은 여전히 아무 동작도 하지 않습니다([월드 권한](../world-permissions.md#props-and-avatars) 참고). 텍스트 처리와 `Encoding.UTF8`은 모든 콘텐츠에서 동작합니다.

`FileStorage`는 플레이어별, 월드별로 관리됩니다. 각 플레이어는 자신의 컴퓨터에 별도의 `notepad.txt`를 보관하며 다른 플레이어는 해당 파일을 읽을 수 없습니다.

## 동작 테스트 [#test-it]

1. CCK 빌더에서 Build & Test를 실행합니다. 월드가 로드되면 권한 요청이 표시됩니다. Review를 누르고 File Storage와 Read User Files가 켜져 있는지 확인한 뒤 Apply를 누릅니다. 상태 메시지에 "No saved note."가 표시됩니다(스크립트는 먼저 "Permission granted."를 표시하지만 같은 프레임에서 불러오기 결과로 바꿉니다).
2. 텍스트를 입력하고 Save를 누릅니다. 상태 메시지에 저장한 바이트 수가 표시됩니다.
3. 월드에 다시 들어가 Load를 누릅니다(스크립트가 시작할 때 자동으로 불러오므로 기다려도 됩니다). 입력했던 텍스트가 다시 표시됩니다.
4. 위에서 설명한 대로 `WasmPermissions.json`을 삭제하고 월드에 다시 들어간 뒤 이번에는 Ignore를 누릅니다. Save, Load, Clear가 이제 아무 메시지 없이 실패하는 대신 권한이 없음을 알립니다.

## 기능 확장 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 메모 관리 | `public`으로 선언하고 `[ExternallyVisible]`을 붙인 `void SetFileName(string)`을 추가한 뒤 `TMP_Dropdown`에서 호출하도록 연결합니다. |
| 자동 저장 | `OnTextChanged`에서 변경 플래그를 설정하고 1초 동안 추가 입력이 없으면 `Update`에서 저장합니다. |
| 할당량 표시 | `FileStorage.GetTotalSize()`와 `FileStorage.GetTotalCapacity()`를 몇 초마다 읽어 `"Used: 12.3 KB of 64.0 KB"`와 같은 형식으로 표시합니다. |
| 바이너리 형식 | `WasmScripting.BufferWriter`로 저장 데이터를 만들고 `writer.Span`을 `FileStorage.WriteFile`에 전달한 뒤 `new BufferReader(file.Bytes)`로 다시 읽습니다. [방치형 게임](world/idle.md)에서 이 방식을 사용합니다. |

입력 필드의 텍스트가 `OnTextChanged`에 전달되는 방식은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에 나와 있습니다.
