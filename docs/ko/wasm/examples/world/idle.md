---
title: 방치형 게임
description: 플레이어가 자리를 비운 동안에도 자원이 쌓이고 FileStorage에 진행 상태를 저장하는 월드용 방치형 게임입니다.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "0eeb88ef122b"
---

이 방치형 게임에서는 플레이어가 월드에 없는 동안에도 초당 `perSecond`만큼 자원이 쌓입니다. 월드에 다시 들어오면 저장된 밀리초 단위의 Unix 타임스탬프를 기준으로 오프라인 진행을 계산합니다. `BufferWriter`와 `BufferReader`로 작은 바이너리 형식의 저장 데이터를 쓰고 읽으며, `FileStorage`에 저장하므로 `FileStorageApiAllowed` 월드 권한이 필요합니다. 현재 게임 빌드에서는 `FileStorageReadRawFiles` 권한도 필요합니다. `FileStorage`와 `WorldPermissions`는 월드 전용이므로 월드에서만 동작하며, 프롭에서 호출하면 아무 동작도 하지 않습니다.

## 씬 설정 [#scene-setup]

1. 월드 좌표계로 Canvas를 만들고 자원량과 상태 메시지를 표시할 `TextMeshProUGUI` 레이블을 각각 하나씩 배치합니다.
2. Save, Load, Reset 버튼을 추가하고 각 버튼의 On Click ()을 `OnSaveClicked`, `OnLoadClicked`, `OnResetClicked`에 연결합니다.
3. 월드의 게임 오브젝트에 `Idle` 컴포넌트를 추가하고 각 레이블을 `Resource Label`과 `Status Label`에 끌어다 놓습니다. `Per Second`에 원하는 초당 생산량을 지정하고 `Save File Name`(기본값 `idle-save.bin`)은 그대로 유지합니다. 나중에 파일 이름을 바꾸면 새 저장 데이터로 시작합니다.

## 저장 형식 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

저장 데이터 하나의 크기는 17바이트입니다. 스크립트에서 데이터를 바이너리로 구성하므로 저장 시 `FileStorage.WriteFile(saveFileName, w.Span)`, 불러오기 시 `FileStorage.ReadFile`을 각각 한 번씩만 호출하면 됩니다.

## 오프라인 진행 [#offline-progress]

자원량이 어느 시점의 값인지 알 수 있도록 자원량과 마지막 갱신 시각을 `(resources, lastTickUnixMs)`로 함께 저장합니다. 스크립트가 저장 데이터를 불러오는 과정은 다음과 같습니다.

1. 저장된 `(resources, lastTickUnixMs)`를 읽습니다.
2. `offlineSeconds = (now - lastTickUnixMs) / 1000`으로 오프라인 경과 시간을 초 단위로 계산합니다.
3. `resources += offlineSeconds * perSecond`로 그동안 쌓인 자원을 더합니다.
4. `lastTickUnixMs = now`로 마지막 갱신 시각을 현재 시각으로 설정합니다.

이후 `Update` 루프는 마지막 틱을 기준으로 실시간으로 자원을 쌓으면서 플레이어가 접속 중인 동안의 진행만 처리하면 됩니다.

## 구현 시 주의 사항 [#tips-and-common-mistakes]

실제 시각은 `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`로 가져옵니다. 스크립트에서도 실제 UTC 시각을 얻을 수 있습니다. `Time.time`은 게임을 실행한 시점부터 경과한 시간을 계산하므로 플레이어가 자리를 비운 시간을 알 수 없습니다.

버튼을 누르거나 업그레이드하는 등 특정 이벤트가 발생할 때 저장하고 매 프레임 저장하지 않습니다. `FileStorage.WriteFile`은 파일 전체를 다시 쓰며 할당량이 적용됩니다. 스크립트에는 `OnApplicationQuit` 이벤트가 전달되지 않으므로 저장 버튼을 두거나 몇 분마다 저장하는 편이 안전합니다.

저장 데이터의 처음에 버전 번호를 1바이트로 기록합니다. 이 값이 있으면 저장 형식이 달라졌을 때 기존 데이터를 잃지 않고 별도 안내 없이 새 형식으로 변환할 수 있습니다. JSON은 사용하지 않습니다. 리플렉션 기반 직렬화기에 필요한 리플렉션은 `CCK Wasm Project Descriptor`의 Enable Reflection을 선택해야 활성화되며, 17바이트짜리 바이너리 데이터를 처리하는 편이 텍스트를 파싱하는 것보다 훨씬 가볍습니다. 자원량은 `double`이나 정수 타입에 저장합니다. `float`는 값이 약 1,600만을 넘으면 정밀도가 떨어집니다.

파일에 접근할 때마다 `StorageReady()`로 `FileStorageApiAllowed`와 `FileStorageReadRawFiles`를 모두 확인하면 새 월드나 권한 요청을 거절한 사용자도 게임을 이용할 수 있습니다. 저장 파일이 없는 경우도 처리합니다. 처음 플레이하는 사용자는 저장 데이터가 없으므로 `FileExists`로 확인하고 초기 상태에서 시작합니다. 현재 게임 빌드에서 없는 파일에 `ReadFile`을 호출하면 빈 `CVRFile`을 반환하는 대신 예외가 발생합니다. 이 빌드에서는 두 권한 플래그가 모두 있어야 저장 파일을 생성할 수 있으므로 하나라도 없으면 권한을 요청합니다. 자세한 내용은 [파일 저장소](../../file-storage.md#differences-in-the-current-game-build)에 나와 있습니다.

## 동작 테스트 [#test-it]

1. CCK 빌더의 Build & Test를 실행합니다. 권한 요청에서 File Storage와 Read User Files를 활성화하고 허용한 뒤 자원량이 늘어나는지 확인합니다.
2. Save를 누르고 월드를 나간 다음 1분 후 다시 들어옵니다. 월드를 떠나 있던 동안 쌓인 자원도 반영됩니다.
3. Reset을 눌러 저장 데이터를 삭제합니다. 권한 요청을 다시 표시하려면 [05: 파일 저장소 메모장](../05-file-storage-notepad.md#where-the-note-is-saved)에 설명된 대로 해당 월드의 `WasmPermissions.json`을 삭제합니다.

## 검증기 [#validator]

`Idle.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. **Avatar** 또는 **Prop**에서는 `FileStorage`와 `WorldPermissions`가 월드 전용이라는 진단이 표시됩니다.

## 확장 방법 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 종류의 자원 | 자원 종류의 개수를 1바이트로 기록한 뒤 종류마다 `(tag, value)` 쌍을 하나씩 이어 씁니다. |
| 클릭으로 자원 획득 | [클리커 게임](clicker.md)과 결합합니다. `OnClicked`에서 일정량의 자원을 한꺼번에 더하고 `Update`에서는 시간에 따라 자원이 계속 쌓이게 합니다. |
| `perSecond`에 배율을 적용하는 업그레이드 | 구매한 업그레이드 단계는 `int[]`에 저장하고 불러올 때 초당 생산량을 다시 계산합니다. |
| 순위표 | `resources`를 가끔 `Networking.SendMessage`로 브로드캐스트하고 각 항목에 송신자의 `GetUsername()`으로 얻은 사용자 이름을 표시합니다. |

## 전체 소스 [#full-source]

[/assets/examples/world/Idle.cs](/assets/examples/world/Idle.cs)에서 다운로드할 수도 있습니다.

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Idle : WasmBehaviour
{
    public TextMeshProUGUI resourceLabel;
    public TextMeshProUGUI statusLabel;
    public float perSecond = 1.0f;
    public string saveFileName = "idle-save.bin";

    [WasmSerialized] private double resources;
    [WasmSerialized] private long  lastTickUnixMs;
    [WasmSerialized] private bool  permissionRequested;

    private const byte SAVE_VERSION = 1;

    // The current game build needs both flags before it can create the save file.
    static bool StorageReady() => WorldPermissions.CurrentPermissions.FileStorageApiAllowed
        && WorldPermissions.CurrentPermissions.FileStorageReadRawFiles;

    void Start()
    {
        if (!StorageReady())
        {
            if (!permissionRequested)
            {
                WorldPermissions.Request(new WorldPermissions { FileStorageApiAllowed = true, FileStorageReadRawFiles = true });
                permissionRequested = true;
            }
            SetStatus("waiting for storage permission...");
            return;
        }

        Load();
        ApplyOfflineProgress();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady())
        {
            Load();
            ApplyOfflineProgress();
            Refresh();
        }
    }

    void Update()
    {
        if (!StorageReady()) return;
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double delta = (now - lastTickUnixMs) / 1000.0;
        if (delta <= 0.0) return;
        lastTickUnixMs = now;
        resources += delta * perSecond;
        Refresh();
    }

    [ExternallyVisible]
    public void OnSaveClicked()
    {
        Save();
        SetStatus("saved");
    }

    [ExternallyVisible]
    public void OnLoadClicked()
    {
        Load();
        ApplyOfflineProgress();
        Refresh();
        SetStatus("loaded");
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        resources = 0.0;
        lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); return; }
        Refresh();
        SetStatus("reset");
    }

    private void ApplyOfflineProgress()
    {
        if (lastTickUnixMs <= 0L) { lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(); return; }
        long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        double offlineSeconds = (now - lastTickUnixMs) / 1000.0;
        if (offlineSeconds < 0.0) offlineSeconds = 0.0;
        resources += offlineSeconds * perSecond;
        lastTickUnixMs = now;
    }

    private void Save()
    {
        try
        {
            using var w = new BufferWriter(32);
            w.Write(SAVE_VERSION);
            w.Write(resources);
            w.Write(lastTickUnixMs);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName))
            {
                resources = 0.0;
                lastTickUnixMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
                return;
            }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 17) return;
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) return;
            r.Read(out double loadedResources);
            r.Read(out long loadedTick);
            resources = loadedResources;
            lastTickUnixMs = loadedTick;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); }
    }

    private void Refresh()
    {
        if (resourceLabel != null) resourceLabel.text = $"{resources:N0}";
    }
    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## 관련 문서 [#related]

저장 API는 [파일 저장소](../../file-storage.md), 권한 요청 과정은 [월드 권한](../../world-permissions.md)에서 다룹니다. 바이너리 형식으로 데이터를 구성하는 방법은 [BufferReader와 BufferWriter](../../api/buffer-reader-writer.md)에 나와 있습니다.
