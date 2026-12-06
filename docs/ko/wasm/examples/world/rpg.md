---
title: 싱글 플레이어 RPG
description: 체력, 경험치, 레벨, 골드를 관리하는 월드용 싱글 플레이어 RPG입니다. 레벨 업 곡선에 따라 캐릭터가 성장하며, 진행 상태는 FileStorage에 저장합니다.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "de9fd1ab41fd"
---

RPG 제작의 바탕으로 삼을 수 있는 기본 예제입니다. Attack, Heal, Rest 버튼 세 개로 행동을 선택하고 HP, Level, XP, Gold 레이블 네 개로 수치를 확인하며, 경험치가 기준값에 이르면 레벨이 자동으로 오릅니다. 진행 상태는 `FileStorage`에 저장합니다. 저장소는 월드 단위로 나뉘지만 파일 내용은 로컬 클라이언트마다 별도로 관리되므로, 같은 월드에서도 플레이어별로 저장 데이터가 따로 남습니다. 예제가 추적하는 상태를 바탕으로 적과의 조우, 인벤토리, 퀘스트를 추가할 수 있습니다. 스크립트를 월드에서 실행하는 주된 이유는 `FileStorage`를 사용하기 때문입니다.

## 씬 설정 [#scene-setup]

월드에 Canvas를 만들고 수치를 표시할 TMP 레이블 네 개(`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`)와 행동 결과를 표시할 `statusLabel`을 배치합니다.

Attack, Heal, Rest 버튼을 추가해 `OnAttackClicked`, `OnHealClicked`, `OnRestClicked`에 각각 연결하고, Reset 버튼도 추가해 `OnResetClicked`에 연결합니다. 네 메서드는 모두 `public`으로 선언되어 있으며 `[ExternallyVisible]`이 지정되어 있습니다.

월드 루트에 `RpgGame` 컴포넌트를 배치하고 모든 레이블을 연결한 뒤, `saveFileName`에 저장 파일 이름을 지정합니다. 기본값은 `rpg-save.bin`입니다.

## 저장 파일 형식 [#save-format]

```text
[1 byte  ] SAVE_VERSION
[4 bytes ] maxHp
[4 bytes ] hp
[4 bytes ] level
[4 bytes ] xp
[4 bytes ] gold
[4 bytes ] xpForNext
```

저장할 25바이트를 `BufferWriter`에 쓴 뒤 `w.Span`을 `FileStorage.WriteFile`에 넘기고, 파일에서 불러온 데이터는 `new BufferReader(file.Bytes)`로 읽습니다. 저장과 불러오기에는 각각 한 번의 `FileStorage` 호스트 호출만 필요합니다.

## 레벨 업 곡선 [#level-up-curve]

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

레벨이 오를 때마다 최대 체력이 10 늘고 체력이 최대치까지 회복되며, 다음 레벨에 필요한 경험치는 50 늘어납니다. 이 수치는 게임에 맞춰 조정합니다. 한 번의 호출에서 경험치를 많이 얻어 여러 레벨의 기준을 충족하더라도 `while` 루프가 레벨 업을 하나씩 모두 반영합니다.

## 구현 요령과 주의 사항 [#tips-and-common-mistakes]

이 예제는 클릭 한 번에 25바이트만 쓰므로 버튼을 누를 때마다 저장해도 부담이 적습니다. 일반적으로는 상태에 중요한 변화가 있을 때만 저장하고, `Update`에서는 파일을 읽거나 쓰지 않습니다. 프레임마다 저장해도 이점이 없고 할당량만 금방 초과합니다. 저장할 때마다 `FileStorage.GetTotalSize()`로 할당량을 확인할 필요는 없습니다. 할당량을 초과하는 쓰기는 실패하며 `catch`에서 오류를 보고합니다.

`StorageReady()`는 `FileStorageApiAllowed`와 `FileStorageReadRawFiles`를 모두 확인하고, 둘 중 하나라도 없으면 스크립트가 권한을 요청합니다. 현재 게임 빌드에서는 두 권한이 있어야 저장 파일을 만들 수 있으며, 이 동작은 [파일 저장소](../../file-storage.md#differences-in-the-current-game-build)에서 설명합니다.

저장 파일이 없거나 손상됐거나 버전이 맞지 않으면 초기 상태에서 시작합니다. 이전 진행 기록은 사라지지만 게임은 계속 플레이할 수 있습니다.

상태는 기본 타입으로 구성합니다. `int`와 `byte`는 `BufferWriter`로 적은 바이트에 담을 수 있으므로, 직렬화할 수 있는 사용자 정의 클래스는 제작 과정에 실질적인 도움이 될 때만 사용합니다. 체력은 `float` 대신 정수로 저장하면 정밀도 문제를 피하면서 저장 크기도 줄일 수 있습니다. 모든 행동을 덧붙여 파일을 끝없이 키우는 방식은 피하고, 저장 파일에는 현재 상태의 스냅샷을 담습니다. 이력이 필요하면 이벤트나 별도 로그를 통해 얻습니다. 모듈에서 리플렉션을 기본적으로 비활성화하므로 `Newtonsoft.Json`처럼 리플렉션에 의존하는 직렬화기는 사용할 수 없으며, 일반적으로 `BufferWriter`와 `BufferReader`를 사용합니다.

난수를 생성할 때는 `UnityEngine.Random.Range(...)`처럼 네임스페이스를 명시합니다. `using System;`을 쓰면 `System.Random`도 범위에 들어오기 때문입니다.

## 검증기 [#validator]

`RpgGame.cs`의 내용을 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. **Avatar**나 **Prop**을 선택하면 검증기가 `FileStorage`와 `WorldPermissions`를 월드 전용 API로 표시합니다.

## 추가 실습 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 인벤토리 | `int[] itemIds` 또는 `byte[] itemCounts` 배열을 사용해 길이를 먼저 직렬화한 뒤 데이터 바이트를 이어서 씁니다. |
| 적 | `TurnBasedGame`처럼 한곳에서 처리 권한을 맡아 행동을 처리하도록 구성합니다. 여기서는 월드에 처리 권한을 두고 적의 행동은 NPC 로직으로 구현합니다. |
| 퀘스트 | `byte[] questFlags` 배열을 두고 아이템을 줍거나 특정 장소를 방문할 때 해당 비트의 값을 바꿉니다. |
| 멀티플레이어 | [네트워크 RPG](networked-rpg.md)에서는 여러 플레이어가 같은 월드에서 함께하는 RPG로 확장하는 방법을 보여 줍니다. |

## 전체 소스 [#full-source]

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

## 관련 문서 [#related]

저장 API는 [파일 저장소](../../file-storage.md)에서 설명하며, [BufferReader와 BufferWriter](../../api/buffer-reader-writer.md)에서는 데이터를 바이너리 형식으로 모아 쓰는 방법을 다룹니다. [방치형 게임](idle.md) 예제에서도 시간을 기준으로 이와 비슷하게 데이터를 저장하고 불러옵니다.
