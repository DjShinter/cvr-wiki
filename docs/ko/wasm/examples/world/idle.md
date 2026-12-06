---
title: 방치형 게임
description: 플레이어가 월드를 떠나 있는 동안에도 자원이 쌓이고, 진행 상태는 FileStorage에 저장되는 월드용 방치형 게임입니다.
tags: [wasm, examples, world, game, idle]
source: docs/examples/world/Idle.cs
sourceHash: "7da250cdb21e"
---

이 방치형 게임에서는 플레이어가 월드를 떠나 있는 동안에도 초당 `perSecond`만큼 자원이 쌓이며, 돌아오면 저장해 둔 밀리초 단위의 Unix 타임스탬프를 기준으로 오프라인 동안 늘어난 자원량을 계산합니다. 저장 데이터는 `BufferWriter`와 `BufferReader`로 쓰고 읽는 작은 바이너리 형식이며, 파일 저장에 쓰는 `FileStorage`에는 `FileStorageApiAllowed` 월드 권한이 필요하며 현재 게임 빌드에서는 `FileStorageReadRawFiles` 권한도 필요합니다. `FileStorage`와 `WorldPermissions`는 월드에만 바인딩되므로 이 스크립트는 월드에서만 실행할 수 있습니다.

## 씬 설정 [#scene-setup]

월드에 Canvas를 만들고 TMP 텍스트 `resourceLabel`과 `statusLabel`을 배치합니다. Save, Load, Reset 버튼도 추가해 `[ExternallyVisible]` 특성이 붙은 `OnSaveClicked`, `OnLoadClicked`, `OnResetClicked` 메서드에 각각 연결합니다.

월드 루트에 `Idle` 컴포넌트를 추가해 TMP 필드를 연결한 뒤, `perSecond`에는 초당 자원 생산량을, `saveFileName`에는 매번 같은 파일을 찾을 수 있도록 고정 경로를 지정합니다. 기본 저장 경로는 `idle-save.bin`입니다.

## 저장 형식 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[8 bytes ] resources (double)
[8 bytes ] lastTickUnixMs (long)
```

저장 데이터의 크기는 17바이트입니다. 데이터는 일반 게스트 코드에서 바이너리로 변환하므로 호스트 호출은 저장할 때의 `FileStorage.WriteFile(saveFileName, w.Span)`과 불러올 때의 `FileStorage.ReadFile`이 각각 한 번씩입니다.

## 오프라인 진행 [#offline-progress]

오프라인 동안 지난 시간을 계산할 수 있도록 자원량과 마지막 갱신 시각을 `(resources, lastTickUnixMs)`로 함께 저장합니다. 스크립트가 저장 데이터를 불러오는 과정은 다음과 같습니다.

1. 저장 데이터에서 `(resources, lastTickUnixMs)`를 읽습니다.
2. `offlineSeconds = (now - lastTickUnixMs) / 1000`으로 오프라인 상태에서 지난 시간을 초 단위로 계산합니다.
3. `resources += offlineSeconds * perSecond`로 그동안 쌓인 자원을 더합니다.
4. `lastTickUnixMs = now`로 마지막 갱신 시각을 현재 시각으로 바꿉니다.

불러오기가 끝나면 `Update` 루프는 마지막 틱을 기준으로 실시간으로 자원을 더하면서 플레이어가 접속해 있는 동안의 진행만 처리합니다.

## 구현 시 주의 사항 [#tips-and-common-mistakes]

실제 시각은 `DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()`로 가져옵니다. 모듈이 WASI를 통해 시각을 읽으므로 샌드박스 안에서도 정확한 UTC 시각을 얻을 수 있습니다. `Time.time`은 씬을 로드하면 초기화되고 플레이어가 월드에 없는 동안에는 흐르지 않아 이 용도에 적합하지 않습니다.

`FileStorage.WriteFile`은 파일 전체를 다시 쓰는 호스트 호출이며 할당량이 적용됩니다. 매 프레임 호출하지 않고, 버튼 조작이나 업그레이드, 게임 종료처럼 특정 이벤트가 발생할 때만 저장합니다.

저장 데이터의 맨 앞에 버전 번호를 1바이트로 기록해 두면 저장 형식이 바뀌어도 기존 데이터를 잃지 않고 별도 안내 없이 새 형식으로 변환할 수 있습니다. 리플렉션 기반 직렬화기는 모듈에서 기본으로 비활성화된 리플렉션을 필요로 하고, 17바이트짜리 바이너리 데이터를 처리하는 편이 텍스트를 파싱하는 것보다 훨씬 가벼우므로 JSON은 피합니다. 자원량을 저장할 때는 `double`이나 정수 타입을 사용합니다. `float`의 경우 값이 약 1,600만을 넘으면 정밀도가 떨어지기 때문입니다.

파일에 접근하기 전에 항상 `StorageReady()`로 `FileStorageApiAllowed`와 `FileStorageReadRawFiles`가 모두 있는지 확인합니다. 이렇게 하면 월드를 처음 열었거나 사용자가 권한 요청을 거절해도 게임은 동작합니다. 처음 플레이할 때는 저장 파일이 없으므로 `FileExists`로 먼저 확인하고, 파일이 없으면 초기 상태에서 시작합니다. 현재 게임 빌드에서 존재하지 않는 파일에 `ReadFile`을 호출하면 빈 `CVRFile`이 반환되는 대신 예외가 발생합니다. 또 이 빌드에서 저장 파일을 만들려면 두 권한 플래그가 모두 필요하므로, 하나라도 빠져 있으면 권한을 요청합니다. 자세한 내용은 [파일 저장소](../../file-storage.md#differences-in-the-current-game-build)에 나와 있습니다.

## 검증기 [#validator]

`Idle.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트에서 검증합니다. **Avatar**나 **Prop**을 선택하면 검증기는 `FileStorage`와 `WorldPermissions`를 월드 전용으로 표시합니다.

## 확장 방법 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 여러 종류의 자원 | 자원 종류의 개수를 1바이트로 기록한 뒤, 자원 종류마다 `(tag, value)` 쌍을 하나씩 이어 씁니다. |
| 클릭으로 자원 획득 | [클리커 게임](clicker.md)과 결합해 `OnClicked`에서 일정량의 자원을 한꺼번에 더하고 `Update`에서는 시간에 따라 자원이 계속 쌓이게 합니다. |
| `perSecond`에 배율을 적용하는 업그레이드 | 구매한 업그레이드 단계는 `int[]`에 저장하고, 데이터를 불러올 때 초당 생산량을 다시 계산합니다. |
| 순위표 | `resources`를 `Networking.SendMessage`로 간헐적으로 브로드캐스트하고, 각 항목에는 송신자의 `GetUsername()`으로 가져온 사용자 이름을 표시합니다. |

## 전체 소스 [#full-source]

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

저장 API는 [파일 저장소](../../file-storage.md), 권한을 요청하는 과정은 [월드 권한](../../world-permissions.md)에서 다룹니다. 바이너리 데이터의 저장 형식을 구성하는 방법은 [BufferReader와 BufferWriter](../../api/buffer-reader-writer.md)에 나와 있습니다.
