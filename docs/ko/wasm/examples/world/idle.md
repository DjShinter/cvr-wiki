---
title: 방치형 게임
description: 플레이어가 자리를 비운 동안에도 자원이 쌓이고 FileStorage로 진행 상태를 저장하는 월드용 방치형 게임입니다.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

이 방치형 게임에서는 플레이어가 월드에 없어도 초당 `perSecond`만큼 자원이 쌓입니다. 플레이어가 돌아오면 저장해 둔 Unix 타임스탬프(밀리초)를 기준으로 오프라인 진행량을 계산합니다. `BufferWriter`와 `BufferReader`로 상태를 작은 바이너리 형식으로 쓰고 읽으며, `FileStorage`로 저장합니다. 따라서 `FileStorageApiAllowed` 월드 권한이 필요하고, 현재 게임 빌드에서는 `FileStorageReadRawFiles`도 필요합니다. `FileStorage`와 `WorldPermissions`는 월드에만 바인딩되므로 이 스크립트는 월드에서만 실행됩니다.

## 씬 설정

월드 Canvas에 TMP 텍스트 `resourceLabel`과 `statusLabel`, 그리고 Save, Load, Reset 버튼을 배치하세요. 세 버튼을 `[ExternallyVisible]` 메서드인 `OnSaveClicked`, `OnLoadClicked`, `OnResetClicked`에 각각 연결하세요.

월드 루트에 `Idle` 컴포넌트를 추가하고 TMP 필드를 연결하세요. `perSecond`에 원하는 초당 자원 생산량을 설정하고, `saveFileName`에는 세션이 바뀌어도 같은 파일을 찾을 수 있도록 고정 경로를 지정하세요. 기본값은 `idle-save.bin`입니다.

## 저장 형식

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

한 번 저장할 때 17바이트를 씁니다. 데이터는 일반 게스트 코드로 묶으므로 호스트 호출은 저장할 때의 `FileStorage.WriteFile(saveFileName, w.Span)`과 불러올 때의 `FileStorage.ReadFile`이 각각 한 번씩입니다.

## 오프라인 진행

현재 자원량과 함께 마지막 갱신 시각도 기록하도록 `(resources, lastTickUnixMs)`를 저장하세요. 스크립트는 저장 데이터를 불러올 때 다음 순서로 처리합니다.

1. 저장한 `(resources, lastTickUnixMs)`를 읽습니다.
2. `offlineSeconds = (now - lastTickUnixMs) / 1000`을 계산합니다.
3. `resources += offlineSeconds * perSecond`로 자원을 더합니다.
4. `lastTickUnixMs = now`로 갱신합니다.

이후 `Update` 루프는 플레이어가 접속한 동안의 진행만 처리합니다. 마지막 틱 이후에 지난 시간만큼 실시간으로 자원을 쌓습니다.

## 팁과 자주 하는 실수

실제 시각이 필요하면 `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`를 사용하세요. 모듈이 WASI를 통해 시계를 읽으므로 샌드박스 안에서도 정확한 UTC 시각을 얻습니다. `Time.time`은 씬을 다시 로드하면 초기화되고 플레이어가 자리를 비운 동안에는 흐르지 않으므로 이 용도에 맞지 않습니다.

버튼을 누르거나 업그레이드하거나 게임을 나갈 때처럼 특정 이벤트에 맞춰 저장하세요. `FileStorage.WriteFile`은 파일 전체를 다시 쓰는 호스트 호출이고 할당량도 있으므로 매 프레임 호출하면 안 됩니다.

저장 데이터 맨 앞에 버전을 1바이트로 기록하세요. 형식이 바뀌었을 때 이 값으로 기존 저장 데이터를 새 형식에 맞게 자동으로 변환할 수 있습니다. JSON은 피하세요. 리플렉션 기반 직렬화기는 모듈에서 기본적으로 꺼져 있는 리플렉션이 필요하고, 17바이트짜리 바이너리 데이터를 읽는 편이 텍스트를 파싱하는 것보다 훨씬 가볍습니다. 자원량은 `double`이나 정수 타입에 담으세요. `float`는 값이 약 1,600만을 넘으면 정밀도가 떨어집니다.

파일에 접근할 때마다 `StorageReady()`로 `FileStorageApiAllowed`와 `FileStorageReadRawFiles`를 모두 확인하세요. 그래야 월드를 처음 열었거나 사용자가 권한을 거절해도 게임이 동작합니다. 파일이 없는 경우도 처리하세요. 처음 플레이하는 사람에게는 저장 파일이 없으므로 `FileExists`로 확인하고, 파일이 없으면 초기 상태에서 시작하세요. 현재 게임 빌드에서는 없는 파일에 `ReadFile`을 호출하면 빈 `CVRFile`을 반환하는 대신 예외가 발생합니다. 현재 빌드에서 저장 파일을 만들려면 두 플래그가 모두 필요하므로 하나라도 빠져 있으면 권한을 요청합니다. 자세한 내용은 [파일 저장소](../../file-storage.md#differences-in-the-current-game-build)를 참고하세요.

## 검증기

`Idle.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트를 선택하세요. **Avatar**나 **Prop**을 선택하면 검증기가 `FileStorage`와 `WorldPermissions`를 월드 전용으로 표시합니다.

## 더 해보기

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 종류의 자원 | 자원 종류 수를 1바이트로 쓰고, 각 자원의 `(tag, value)` 쌍을 뒤에 이어 쓰세요. |
| 클릭으로 자원 얻기 | [클리커](clicker.md)와 결합하세요. `OnClicked`에서 자원을 한꺼번에 더하고, `Update`에서는 시간에 따라 계속 쌓이게 하세요. |
| `perSecond`에 배율을 적용하는 업그레이드 | 구매한 업그레이드 레벨을 `int[]`로 저장하고, 불러올 때 초당 생산량을 다시 계산하세요. |
| 순위표 | `resources`를 `Networking.SendMessage`로 가끔 브로드캐스트하고, 각 항목에 송신자의 `GetUsername()`으로 가져온 이름을 붙이세요. |

## 전체 소스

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

## 관련 문서

저장 API는 [파일 저장소](../../file-storage.md)에서, 권한 요청 흐름은 [월드 권한](../../world-permissions.md)에서 확인하세요. 바이너리 데이터를 쓰고 읽는 방법은 [BufferReader와 BufferWriter](../../api/buffer-reader-writer.md)에서 설명합니다.
