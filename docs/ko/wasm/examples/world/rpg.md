---
title: RPG 게임(싱글 플레이어)
description: 체력, 경험치, 레벨, 골드와 레벨 업 곡선을 갖추고 FileStorage로 진행 상태를 저장하는 월드용 싱글 플레이어 RPG입니다.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

이 예제는 RPG를 만들 때 출발점으로 쓸 수 있는 기본 틀입니다. 행동 버튼 세 개(Attack, Heal, Rest)와 능력치 레이블 네 개(HP, Level, XP, Gold)가 있고, 경험치가 기준값에 도달하면 자동으로 레벨이 오릅니다. 진행 상태는 `FileStorage`에 저장합니다. 저장소는 월드별로 나뉘고 파일 내용은 로컬 클라이언트마다 따로 관리되므로, 각 플레이어의 저장 데이터도 따로 유지됩니다. 이 예제에서 관리하는 상태에 적과의 전투, 인벤토리, 퀘스트 등을 얹을 수 있습니다. 스크립트는 주로 `FileStorage`가 필요하기 때문에 월드에서 실행합니다.

## 씬 설정

월드 Canvas를 만들고 TMP 레이블 네 개(`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`)와 행동 결과를 표시할 `statusLabel`을 배치하세요.

Attack, Heal, Rest 버튼을 추가하고 `OnAttackClicked`, `OnHealClicked`, `OnRestClicked`에 각각 연결하세요. Reset 버튼도 추가해 `OnResetClicked`에 연결하세요. 네 메서드는 모두 `public`이며 `[ExternallyVisible]`이 붙어 있습니다.

월드 루트에 `RpgGame` 컴포넌트를 추가하고 레이블을 모두 연결한 뒤 `saveFileName`을 설정하세요. 기본값은 `rpg-save.bin`입니다.

## 저장 형식

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

저장 데이터의 크기는 25바이트입니다. `BufferWriter`로 데이터를 쓰고 `w.Span`을 `FileStorage.WriteFile`에 넘깁니다. 불러온 데이터는 `new BufferReader(file.Bytes)`로 읽습니다. 저장과 불러오기에 필요한 `FileStorage` 호스트 호출은 각각 한 번입니다.

## 레벨 업 곡선

```csharp
private void AddXp(int amount)
{
    xp += amount;
    while (xp >= xpForNext)
    {
        xp -= xpForNext;
        level++;
        maxHp += 10;
        hp = maxHp;
        xpForNext = 100 + (level - 1) * 50;
    }
}
```

레벨이 오를 때마다 최대 체력이 10 증가하고, 체력이 전부 회복되며, 다음 레벨에 필요한 경험치가 50 늘어납니다. 게임에 맞게 이 값을 조절하세요. 한 번에 많은 경험치를 얻어 여러 레벨의 기준값을 넘더라도 `while` 루프가 레벨 업을 하나씩 처리합니다.

## 팁과 자주 하는 실수

이 예제에서는 클릭 한 번에 25바이트만 쓰므로 버튼을 누를 때마다 저장합니다. 일반적으로는 상태에 중요한 변화가 있을 때만 저장하고, `Update`에서는 읽거나 쓰지 마세요. 매 프레임 저장하면 할당량을 금방 초과하고 실질적인 이득도 없습니다. 할당량을 확인하려고 저장할 때마다 `FileStorage.GetTotalSize()`를 호출할 필요도 없습니다. 쓰기가 할당량을 넘기면 실패하고 `catch`에서 오류를 보고합니다.

`StorageReady()`는 `FileStorageApiAllowed`와 `FileStorageReadRawFiles`를 모두 확인합니다. 현재 게임 빌드에서는 두 권한이 있어야 저장 파일을 만들 수 있으므로 하나라도 없으면 권한을 요청합니다. 자세한 내용은 [파일 저장소](../../file-storage.md#differences-in-the-current-game-build)를 참고하세요.

저장 파일이 손상되었거나 없거나 버전이 다르면 초기 상태에서 시작하세요. 이전 진행 내용은 사라지지만 게임은 계속 플레이할 수 있습니다.

상태는 기본 타입으로 저장하세요. `int`와 `byte`는 `BufferWriter`로 작은 크기에 담을 수 있으므로 제작 과정에 실질적인 도움이 될 때만 직렬화 가능한 사용자 정의 클래스를 사용하세요. 체력을 `float` 대신 정수로 저장하면 정밀도 문제를 피하고 바이트 수도 줄일 수 있습니다. 저장 데이터에는 현재 상태의 스냅샷을 담으세요. 모든 행동을 계속 덧붙이는 식으로 파일이 끝없이 커지게 두지 말고, 이력이 필요하면 이벤트나 별도의 로그에서 구하세요. 모듈은 기본적으로 리플렉션을 비활성화하므로 `Newtonsoft.Json`처럼 리플렉션에 의존하는 직렬화기를 쓸 수 없습니다. 일반적으로 `BufferWriter`와 `BufferReader`를 사용합니다.

무작위 값을 뽑을 때는 `UnityEngine.Random.Range(...)`처럼 네임스페이스까지 적으세요. `using System;`을 쓰면 `System.Random`도 함께 들어옵니다.

## 검증기

`RpgGame.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트를 선택하세요. **Avatar**나 **Prop**을 선택하면 검증기가 `FileStorage`와 `WorldPermissions`를 월드 전용으로 표시합니다.

## 더 해보기

| 추가 기능 | 구현 방법 |
| --- | --- |
| 인벤토리 | `int[] itemIds`나 `byte[] itemCounts` 배열을 사용하세요. 길이를 먼저 직렬화하고 뒤에 데이터 바이트를 이어 쓰세요. |
| 적 | `TurnBasedGame`처럼 처리 권한을 한곳에 두고 행동을 처리하세요. 월드가 처리 권한을 맡으며 적은 NPC 로직으로 움직입니다. |
| 퀘스트 | `byte[] questFlags` 배열을 추가하고, 아이템을 줍거나 특정 장소에 도착하면 해당 비트의 값을 바꾸세요. |
| 멀티플레이어 | 같은 월드에서 여러 플레이어가 함께하는 RPG로 확장하는 방법은 [네트워크 RPG](networked-rpg.md)를 참고하세요. |

## 전체 소스

```csharp
using System;
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class RpgGame : WasmBehaviour
{
    public TextMeshProUGUI hpLabel;
    public TextMeshProUGUI levelLabel;
    public TextMeshProUGUI xpLabel;
    public TextMeshProUGUI goldLabel;
    public TextMeshProUGUI statusLabel;
    public string saveFileName = "rpg-save.bin";

    [WasmSerialized] private int  maxHp = 100;
    [WasmSerialized] private int  hp;
    [WasmSerialized] private int  level = 1;
    [WasmSerialized] private int  xp;
    [WasmSerialized] private int  gold;
    [WasmSerialized] private int  xpForNext = 100;
    [WasmSerialized] private bool loaded;
    [WasmSerialized] private bool permissionRequested;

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
            InitializeFresh();
            Refresh();
            return;
        }
        Load();
        Refresh();
    }

    public void OnWorldPermissionsChanged()
    {
        if (StorageReady() && !loaded)
        {
            Load();
            Refresh();
        }
    }

    // --- gameplay buttons ---

    [ExternallyVisible]
    public void OnAttackClicked()
    {
        int roll = UnityEngine.Random.Range(1, 11); // 1..10 damage
        int xpGain = UnityEngine.Random.Range(10, 26);
        int goldGain = UnityEngine.Random.Range(0, 8);
        AddXp(xpGain);
        gold += goldGain;
        SetStatus($"hit for {roll}. +{xpGain} xp, +{goldGain} gp");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnHealClicked()
    {
        int cost = 10;
        if (gold < cost) { SetStatus("not enough gold"); return; }
        gold -= cost;
        hp = Mathf.Min(maxHp, hp + 30);
        SetStatus($"healed (-{cost} gp)");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnRestClicked()
    {
        hp = maxHp;
        SetStatus("fully rested");
        Refresh();
        Save();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        InitializeFresh();
        try { if (FileStorage.FileExists(saveFileName)) FileStorage.DeleteFile(saveFileName); }
        catch (Exception ex) { SetStatus($"reset delete failed: {ex.Message}"); }
        Refresh();
        SetStatus("reset");
    }

    // --- state math ---

    private void InitializeFresh()
    {
        maxHp = 100; hp = maxHp;
        level = 1; xp = 0; gold = 0; xpForNext = 100;
        loaded = true;
    }

    private void AddXp(int amount)
    {
        xp += amount;
        while (xp >= xpForNext)
        {
            xp -= xpForNext;
            level++;
            maxHp += 10;
            hp = maxHp;
            xpForNext = 100 + (level - 1) * 50;
        }
    }

    // --- persistence ---

    private void Save()
    {
        if (!StorageReady()) return;
        try
        {
            using var w = new BufferWriter(48);
            w.Write(SAVE_VERSION);
            w.Write(maxHp);
            w.Write(hp);
            w.Write(level);
            w.Write(xp);
            w.Write(gold);
            w.Write(xpForNext);
            FileStorage.WriteFile(saveFileName, w.Span);
        }
        catch (Exception ex) { SetStatus($"save failed: {ex.Message}"); }
    }

    private void Load()
    {
        try
        {
            if (!FileStorage.FileExists(saveFileName)) { InitializeFresh(); return; }
            CVRFile file = FileStorage.ReadFile(saveFileName);
            if (file == null || file.Length < 25) { InitializeFresh(); return; }
            var r = new BufferReader(file.Bytes);
            r.Read(out byte version);
            if (version != SAVE_VERSION) { InitializeFresh(); return; }
            r.Read(out int mHp);
            r.Read(out int curHp);
            r.Read(out int lvl);
            r.Read(out int x);
            r.Read(out int g);
            r.Read(out int xNext);
            maxHp = mHp; hp = curHp; level = lvl; xp = x; gold = g; xpForNext = xNext;
            loaded = true;
        }
        catch (Exception ex) { SetStatus($"load failed: {ex.Message}"); InitializeFresh(); }
    }

    // --- UI ---

    private void Refresh()
    {
        if (hpLabel != null)    hpLabel.text    = $"HP {hp} / {maxHp}";
        if (levelLabel != null) levelLabel.text = $"Lvl {level}";
        if (xpLabel != null)    xpLabel.text    = $"XP {xp} / {xpForNext}";
        if (goldLabel != null)  goldLabel.text  = $"GP {gold}";
    }

    private void SetStatus(string s) { if (statusLabel != null) statusLabel.text = s; }
}
```

## 관련 문서

저장 API는 [파일 저장소](../../file-storage.md)에서, 바이너리 데이터를 쓰고 읽는 방법은 [BufferReader와 BufferWriter](../../api/buffer-reader-writer.md)에서 확인하세요. [방치형 게임](idle.md)에서는 시간을 기준으로 비슷한 저장 및 불러오기 방식을 사용합니다.
