---
title: "05: 파일 저장소 메모장"
description: 월드 권한을 요청하고, UI 이벤트로 받은 텍스트를 FileStorage를 통해 디스크에 저장하는 메모장 예제입니다.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

이 메모장은 월드에서만 동작하며, 텍스트를 디스크에 저장해 세션이 끝난 뒤에도 보관합니다. 영구 호출을 재연결하면 `TMP_InputField`의 `onValueChanged(string)`이 현재 텍스트를 `OnTextChanged(string)`로 넘깁니다. 저장과 불러오기 버튼으로 `FileStorage` 파일에 텍스트를 기록하거나 파일에서 읽은 텍스트로 입력 필드를 채우며, 지우기 버튼으로 텍스트를 비울 수 있습니다. 스크립트는 처음 실행될 때 64 KB의 할당량과 함께 `FileStorageApiAllowed`를 요청하며, 사용자가 거부하더라도 상태 메시지로 상황을 알리면서 계속 동작합니다.

## 씬 설정 (월드 컨텍스트) [#scene-setup-world-context]

1. 월드 좌표계에 렌더링되는 `Canvas`를 배치합니다.
2. 텍스트 입력에 사용할 `TMP_InputField`를 자식으로 추가하고, 필요한 경우 여러 줄을 입력할 수 있도록 설정합니다.
3. 불러온 텍스트를 별도로 표시하려면 자식으로 `TextMeshProUGUI`를 추가합니다.
4. 상태 메시지용 `TextMeshProUGUI`를 자식으로 배치합니다.
5. 자식으로 `Button`을 세 개 추가하고 이름을 각각 `SaveBtn`, `LoadBtn`, `ClearBtn`으로 지정합니다.
6. 게임 오브젝트에 `Notepad` 스크립트를 연결한 뒤 `Input Field`에는 `TMP_InputField`를, `Display Label`에는 불러온 텍스트를 표시할 TMP를, `Status Label`에는 상태 메시지용 TMP를 지정합니다. 불러온 텍스트를 별도로 표시하지 않을 경우에는 해당 레이블 필드를 비워 둡니다. `File Name`의 기본값은 `"notepad.txt"`입니다.
7. `TMP_InputField`의 `On Value Changed (String)` 목록에 `Notepad`를 대상으로 하는 호출을 추가한 뒤, 키를 입력할 때마다 현재 텍스트가 전달되도록 동적 인수를 받는 `OnTextChanged` 항목을 선택합니다.
8. 각 버튼의 `Button.OnClick ()`에서 `OnSaveClicked`, `OnLoadClicked`, `OnClearClicked`를 각각 호출하도록 연결합니다.
9. 월드 루트에 `CCKWasmProjectDescriptor`를 배치합니다.

## 코드 [#code]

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

소스는 `examples/05_Notepad.cs` 파일에 있습니다.

TMPro 바인딩 목록에는 `TMP_InputField`와 해당 타입의 `text`, `SetTextWithoutNotify`가 포함됩니다. 텍스트를 불러오거나 지울 때 스크립트는 `SetTextWithoutNotify`로 입력 필드를 갱신해, `onValueChanged` 이벤트가 발생해 `OnTextChanged`를 다시 호출하는 일을 막습니다. 두 작업에서 입력 필드에 값을 쓰려면 필드가 스크립트와 같은 콘텐츠(범위 `Self`)에 속해야 합니다.

## 권한 요청 흐름 [#permission-flow]

1. 스크립트를 처음 실행하면 `Start`가 `WorldPermissions.Request(...)`를 호출해 권한 페이지를 열며, 여기에서 요청을 승인하거나 할당량을 조정하거나 요청을 거부할 수 있습니다. 현재 게임 빌드에서는 `FileStorageReadRawFiles` 권한 없이 새 파일을 처음 저장하면 예외가 발생하므로 이 권한도 함께 요청합니다. 이 동작은 [파일 저장소](../file-storage.md#differences-in-the-current-game-build)에 나와 있으며, 저장 중 이 예외가 발생하면 `try`와 `catch`에서 처리해 상태 메시지에 표시합니다.
2. 호스트가 `OnWorldPermissionsChanged` 게임 이벤트를 보내면, 이름으로 찾은 메서드가 실행되므로 별도의 특성이 필요하지 않습니다. 스크립트는 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed` 값을 다시 읽어 상태 메시지를 갱신합니다.
3. 이후 세션에서는 스크립트 실행 전에 `WasmPermissions.json`에서 저장된 권한을 불러오므로, 앞서 승인한 경우 `FileStorageApiAllowed`가 이미 참으로 설정되어 있습니다. `permissionsRequested`는 한 세션에 권한 요청 창이 두 번 뜨는 것을 막는 데만 쓰입니다.

CVR UI에서는 언제든 권한을 변경할 수 있으며, 변경할 때마다 스크립트가 `OnWorldPermissionsChanged`를 다시 받습니다. 권한을 요청할 때 표시되는 화면은 [월드 권한](../world-permissions.md)에 나와 있습니다.

## 디스크에 저장되는 파일 구조 [#file-layout-on-disk]

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

데이터 파일마다 맨 앞에 `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`가 들어가고, 이어서 XOR로 암호화한 내용이 저장됩니다. 저장할 때는 먼저 `.part.wasmdata` 파일에 기록하고, 기록이 끝나면 그 파일로 기존 파일을 교체합니다. 전체 API와 파일 형식은 [파일 저장소](../file-storage.md)에서 설명합니다.

## 권한 모델 [#permission-model]

`FileStorage.*`, `WorldPermissions.Request`, `WorldSettings.*`는 월드 링커에서만 바인딩됩니다. 프롭이나 아바타 모듈에서는 호스트가 해당 임포트를 빈 스텁으로 채우기 때문에 호출해도 아무 작업 없이 기본값만 반환합니다. 월드에서 `FileStorage`를 호출할 때는 `FileStorageApiAllowed`와 할당량도 확인합니다. 텍스트 처리와 `Encoding.UTF8.GetBytes`, `GetString` 호출은 호스트 바인딩을 거치지 않고 게스트에서 일반 C# 코드로 실행됩니다.

## 권한 거부 시 동작 [#when-permission-is-denied]

각 핸들러는 파일 API를 사용하기 직전에 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`를 다시 확인하고, `try`와 `catch`로 호출 중 발생하는 예외를 처리합니다. 사용자가 권한 요청을 거부하거나 나중에 권한을 철회하더라도 UI는 계속 동작하며, 저장, 불러오기, 지우기에 실패한 이유는 상태 메시지에 표시됩니다.

## 기능 확장 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 메모 관리 | `public`으로 선언하고 `[ExternallyVisible]`을 붙인 `void SetFileName(string)`을 추가한 뒤, `TMP_Dropdown`에서 호출하도록 연결합니다. |
| 자동 저장 | `OnTextChanged`에서 변경 플래그를 설정하고, 1초 동안 추가 입력이 없으면 `Update`에서 저장합니다. |
| 할당량 표시 | `FileStorage.GetTotalSize()`와 `FileStorage.GetTotalCapacity()`의 값을 몇 초마다 읽어 `"Used: 12.3 KB of 64.0 KB"`와 같은 형식으로 표시합니다. |
| 바이너리 형식 | `WasmScripting.BufferWriter`로 저장 데이터를 만든 뒤 `writer.Span`을 `FileStorage.WriteFile`에 전달하고, 불러올 때는 `new BufferReader(file.Bytes)`로 읽습니다. [방치형 게임](world/idle.md)에서 이 방식을 사용합니다. |

입력 필드의 문자열을 `OnTextChanged`까지 전달하는 과정은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에 나와 있습니다.
