---
title: 싱글 플레이어 RPG
description: 체력, 경험치, 레벨, 골드, 레벨 업 곡선과 FileStorage 저장 기능을 갖춘 월드용 싱글 플레이어 RPG입니다.
tags: [wasm, examples, world, game, rpg]
source: docs/examples/world/RpgGame.cs
sourceHash: "170fd737bfe1"
---

RPG를 제작할 때 바탕으로 삼을 수 있는 기본 예제입니다. 행동 버튼 세 개(Attack, Heal, Rest)와 능력치 레이블 네 개(HP, Level, XP, Gold)가 있으며, 경험치가 기준값에 도달하면 자동으로 레벨 업하고 진행 상태는 `FileStorage`에 저장합니다. 저장소는 월드별로 나뉘고 파일 내용은 로컬 클라이언트마다 별도로 관리하므로 플레이어별로 저장 데이터가 따로 남습니다. 이미 관리하는 상태를 바탕으로 적과의 조우, 인벤토리, 퀘스트를 추가할 수 있습니다. `FileStorage`가 필요하므로 월드에서만 동작하며, 프롭에서는 저장 관련 호출이 아무 동작도 하지 않습니다.

## 씬 설정 [#scene-setup]

월드에 Canvas를 만들고 TMP 레이블 네 개(`hpLabel`, `levelLabel`, `xpLabel`, `goldLabel`)와 행동 결과를 표시할 `statusLabel`을 배치합니다.

Attack, Heal, Rest 버튼을 추가해 `OnAttackClicked`, `OnHealClicked`, `OnRestClicked`에 각각 연결합니다. Reset 버튼도 추가해 `OnResetClicked`에 연결합니다. 네 메서드 모두 `public`으로 선언하고 `[ExternallyVisible]` 특성을 지정합니다.

월드의 게임 오브젝트에 `RpgGame` 컴포넌트를 추가하고 모든 레이블을 끌어다 놓은 뒤 `Save File Name`을 설정합니다. 기본값은 `rpg-save.bin`입니다.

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

저장 데이터의 크기는 25바이트입니다. `BufferWriter`에 기록한 데이터를 `w.Span`으로 `FileStorage.WriteFile`에 넘기고 파일에 저장된 데이터는 `new BufferReader(file.Bytes)`로 읽습니다. 따라서 저장과 불러오기에는 각각 한 번의 `FileStorage` 호출만 필요합니다.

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

레벨 업할 때마다 최대 HP가 10씩 증가하고 HP가 모두 회복되며, 다음 레벨에 필요한 경험치가 50씩 늘어납니다. 게임에 맞게 수치를 조정합니다. 한 번에 받은 경험치가 여러 기준값을 넘을 때 모든 레벨 업을 반영하려면 `while` 루프가 필요합니다.

## 구현 시 주의 사항 [#tips-and-common-mistakes]

이 예제에서는 클릭 한 번당 25바이트만 기록하면 되므로 버튼을 누를 때마다 저장합니다. 일반적으로 중요한 상태 변화가 있을 때만 저장하고 `Update`에서는 파일을 읽거나 쓰지 않습니다. 매 프레임 저장하면 그때마다 디스크에 기록하므로 프레임 처리 시간과 스크립트의 실행 시간 한도를 소모합니다. 할당량은 파일 크기만 계산하므로 동일한 작은 파일에 반복해서 기록해도 할당량이 가득 차지 않습니다. 할당량 확인을 위해 저장할 때마다 `FileStorage.GetTotalSize()`를 호출할 필요도 없습니다. 할당량을 초과하는 쓰기는 실패하며 `catch`에서 이를 알립니다.

`StorageReady()`는 `FileStorageApiAllowed`와 `FileStorageReadRawFiles`를 모두 확인하고 하나라도 없으면 권한을 요청합니다. 현재 게임 빌드에서는 두 권한이 모두 있어야 저장 파일을 생성할 수 있기 때문입니다. 자세한 내용은 [파일 저장소](../../file-storage.md#differences-in-the-current-game-build)에 나와 있습니다.

저장 데이터가 손상되었거나 누락되었거나 버전이 다르면 초기 상태에서 시작합니다. 사용자의 진행 데이터는 사라지지만 게임을 계속 플레이할 수 있습니다.

상태는 기본 타입으로 관리합니다. `int`와 `byte`는 `BufferWriter`로 빈 공간 없이 기록할 수 있으므로 제작 과정에 도움이 되는 경우에만 직렬화할 수 있는 사용자 정의 클래스를 사용합니다. HP는 정밀도 문제를 피하고 저장 용량을 줄이기 위해 `float` 대신 정수로 저장합니다. 모든 행동을 추가하는 방식처럼 끝없이 커지는 형식 대신 스냅샷으로 저장하고, 이력은 이벤트나 별도 로그에서 얻습니다. `Newtonsoft.Json`과 같은 리플렉션 기반 직렬화기는 `CCK Wasm Project Descriptor`에서 Enable Reflection을 선택해야 리플렉션이 활성화되므로 사용하지 않습니다. 일반적으로 `BufferWriter`와 `BufferReader`를 사용합니다.

난수를 생성할 때는 네임스페이스를 명시한 `UnityEngine.Random.Range(...)`를 사용합니다. `using System;`을 사용하면 `System.Random`도 참조할 수 있기 때문입니다.

## 동작 테스트 [#test-it]

1. CCK 빌더의 Build & Test를 실행하고 권한 요청에서 File Storage와 Read User Files를 활성화한 뒤 허용합니다.
2. 레벨이 오를 때까지 Attack을 여러 번 누른 뒤 Heal과 Rest를 누릅니다.
3. 월드에 다시 들어옵니다. 저장 데이터에서 레벨, 경험치, 골드가 복원됩니다.
4. Reset을 눌러 처음부터 시작합니다. 권한 요청을 다시 표시하려면 [05: 파일 저장소 메모장](../05-file-storage-notepad.md#where-the-note-is-saved)에 설명된 대로 해당 월드의 `WasmPermissions.json`을 삭제합니다.

## 검증기 [#validator]

`RpgGame.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 컨텍스트를 **World**로 설정합니다. **Avatar** 또는 **Prop**에서는 `FileStorage`와 `WorldPermissions`가 월드 전용이라는 진단이 표시됩니다.

## 확장 방법 [#extending-it]

| 추가 기능 | 구현 방법 |
| --- | --- |
| 인벤토리 | `int[] itemIds` 또는 `byte[] itemCounts` 배열을 사용합니다. 길이를 기록한 뒤 데이터의 바이트를 이어 직렬화합니다. |
| 적 | `TurnBasedGame`과 같은 방식으로 처리 권한을 가진 쪽에서 루프를 실행하되, 소유자는 월드이고 적은 NPC 로직으로 구성합니다. |
| 퀘스트 | `byte[] questFlags` 배열을 사용하고 아이템을 줍거나 특정 장소를 방문하면 해당 비트를 반전합니다. |
| 멀티플레이어 | [네트워크 RPG](networked-rpg.md)에서 이 예제를 월드 상태를 공유하는 멀티플레이어 RPG로 확장하는 방법을 확인할 수 있습니다. |

## 전체 소스 [#full-source]

[/assets/examples/world/RpgGame.cs](/assets/examples/world/RpgGame.cs)에서 다운로드할 수도 있습니다.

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

저장 API는 [파일 저장소](../../file-storage.md), 바이너리 형식으로 데이터를 구성하는 방법은 [BufferReader와 BufferWriter](../../api/buffer-reader-writer.md)에서 다룹니다. [방치형 게임](idle.md)에서는 시간을 기준으로 이와 비슷한 저장 및 불러오기 방식을 사용합니다.
