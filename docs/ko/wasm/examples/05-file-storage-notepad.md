---
title: "05: 파일 저장소 메모장"
description: FileStorage로 텍스트를 디스크에 저장하고, 월드 권한을 요청하며, UI 이벤트로 입력을 받는 월드 메모장입니다.
tags: [wasm, examples, storage]
source: docs/examples/05_Notepad.cs
sourceHash: "789074d8c654"
---

이 월드 전용 메모장은 세션이 끝나도 디스크에 텍스트를 보관합니다. `TMP_InputField`의 `onValueChanged(string)`는 영구 호출 재연결을 거쳐 `OnTextChanged(string)`를 호출합니다. Save, Load, Clear 버튼으로 `FileStorage` 파일에 텍스트를 저장하거나, 불러온 텍스트를 입력 필드에 표시하거나, 텍스트를 지울 수 있습니다. 처음 실행할 때 스크립트는 64 KB의 할당량과 함께 `FileStorageApiAllowed` 권한을 요청합니다. 사용자가 거부해도 메모장은 계속 동작하며 상태 메시지로 상황을 알립니다.

## 씬 설정(월드 컨텍스트)

1. 월드 좌표계에서 렌더링하는 `Canvas`를 만드세요.
2. 텍스트를 입력할 자식 `TMP_InputField`를 추가하세요. 필요하면 여러 줄 입력을 허용하세요.
3. 불러온 텍스트를 따로 보여 주려면 자식 `TextMeshProUGUI`를 추가하세요.
4. 상태 메시지를 표시할 자식 `TextMeshProUGUI`를 추가하세요.
5. 자식 `Button` 세 개를 만들고 이름을 `SaveBtn`, `LoadBtn`, `ClearBtn`으로 지정하세요.
6. GameObject에 `Notepad` 스크립트를 붙이세요. `Input Field`에는 `TMP_InputField`를, `Display Label`에는 불러온 텍스트를 보여 줄 TMP를, `Status Label`에는 상태를 표시할 TMP를 연결하세요. 불러온 텍스트를 따로 표시하지 않으려면 해당 필드를 비워 두세요. `File Name`의 기본값은 `"notepad.txt"`입니다.
7. `TMP_InputField`의 `On Value Changed (String)` 목록에 `Notepad`를 대상으로 하는 호출을 추가하고 동적 인수를 받는 `OnTextChanged` 항목을 선택하세요. 키 입력으로 텍스트가 바뀔 때마다 현재 텍스트가 전달됩니다.
8. 각 버튼의 `Button.OnClick ()`에 `OnSaveClicked`, `OnLoadClicked`, `OnClearClicked`를 각각 연결하세요.
9. 월드 루트에 `CCKWasmProjectDescriptor`를 추가하세요.

## 코드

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

소스 파일은 `examples/05_Notepad.cs`입니다.

`TMP_InputField`는 TMPro 바인딩 목록에 포함되며, `text`와 `SetTextWithoutNotify`도 바인딩되어 있습니다. 스크립트는 텍스트를 불러오거나 지울 때 `SetTextWithoutNotify`를 사용합니다. 이렇게 하면 입력 필드에 값을 쓸 때 `onValueChanged`가 `OnTextChanged`를 다시 호출하지 않습니다. 두 경우 모두 값을 쓰려면 입력 필드가 스크립트와 같은 콘텐츠(범위 `Self`) 안에 있어야 합니다.

## 권한 요청 과정

1. 처음 실행할 때 `Start`가 `WorldPermissions.Request(...)`를 호출합니다. 권한 페이지가 열리면 사용자가 요청을 승인하거나 할당량을 조정하거나 요청을 거부할 수 있습니다. 현재 게임 빌드에서는 `FileStorageReadRawFiles` 권한이 없으면 새 파일을 처음 저장할 때 예외가 발생하므로 이 권한도 함께 요청합니다([파일 저장소](../file-storage.md#differences-in-the-current-game-build) 참고). 저장을 감싼 `try`와 `catch`가 이 예외를 처리해 상태 메시지에 표시합니다.
2. 호스트가 `OnWorldPermissionsChanged` 게임 이벤트를 발생시킵니다. 메서드는 이름으로 찾으므로 별도 특성을 붙일 필요가 없습니다. 스크립트는 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`를 다시 읽어 상태 메시지를 갱신합니다.
3. 이후 세션에서는 스크립트가 실행되기 전에 `WasmPermissions.json`에서 저장된 권한을 불러오므로, 앞서 승인했다면 `FileStorageApiAllowed`는 이미 참입니다. `permissionsRequested`는 같은 세션에서 권한 요청 창을 두 번 띄우지 않도록 하는 데만 쓰입니다.

사용자는 언제든 CVR UI에서 권한을 변경할 수 있으며, 변경하면 스크립트가 `OnWorldPermissionsChanged`를 다시 받습니다. 권한 요청 시 사용자에게 보이는 화면은 [월드 권한](../world-permissions.md)에서 확인할 수 있습니다.

## 디스크의 파일 형식

```text
%LOCALAPPDATA%/ChilloutVR/WorldData/{worldId}/
├── WasmPermissions.json
└── LocalStorage/
    ├── index.wasmdata
    └── {hash-of-"notepad.txt"}.wasmdata
```

각 데이터 파일은 `[1 byte filename length][N bytes UTF-8 filename][128 bytes random XOR key]`로 시작하고, 그 뒤에 XOR로 암호화한 내용이 이어집니다. 먼저 `.part.wasmdata` 파일에 쓴 뒤 쓰기가 끝나면 이 파일로 기존 파일을 교체합니다. 전체 API와 파일 형식은 [파일 저장소](../file-storage.md)에서 확인할 수 있습니다.

## 권한 모델

`FileStorage.*`, `WorldPermissions.Request`, `WorldSettings.*`는 월드 링커에만 바인딩됩니다. 프롭이나 아바타 모듈에서는 호스트가 이 임포트를 빈 스텁으로 채우므로, 호출해도 기본값만 반환합니다. 월드에서는 `FileStorage`를 호출할 때마다 `FileStorageApiAllowed`와 할당량도 확인합니다. 텍스트 처리와 `Encoding.UTF8.GetBytes`, `GetString`은 게스트의 C#에서 바인딩 없이 실행됩니다.

## 권한을 거부했을 때

각 핸들러는 파일 API를 호출하기 전에 `WorldPermissions.CurrentPermissions.FileStorageApiAllowed`를 다시 확인하고, 호출을 `try`와 `catch`로 감쌉니다. 사용자가 권한을 거부하거나 나중에 철회해도 UI는 계속 동작합니다. 저장, 불러오기, 지우기를 시도하면 상태 메시지로 실패 이유를 알려 줍니다.

## 기능 확장하기

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 메모 | `public`으로 선언하고 `[ExternallyVisible]`을 붙인 `void SetFileName(string)`을 추가한 뒤 `TMP_Dropdown`에서 호출하도록 연결하세요. |
| 자동 저장 | `OnTextChanged`에서 변경 플래그를 설정하고, 입력이 1초 동안 없으면 `Update`에서 저장하세요. |
| 할당량 표시 | 몇 초마다 `FileStorage.GetTotalSize()`와 `FileStorage.GetTotalCapacity()`를 읽어 `"Used: 12.3 KB of 64.0 KB"`처럼 표시하세요. |
| 바이너리 형식 | `WasmScripting.BufferWriter`로 저장할 데이터를 만들고 `writer.Span`을 `FileStorage.WriteFile`에 넘기세요. 다시 읽을 때는 `new BufferReader(file.Bytes)`를 사용하세요. [방치형 게임](world/idle.md) 예제에서 이 방식을 사용합니다. |

입력 필드의 문자열이 `OnTextChanged`에 전달되는 과정은 [Unity 이벤트 재연결](../unity-events-rewiring.md)에서 확인할 수 있습니다.
