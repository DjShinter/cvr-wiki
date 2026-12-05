---
title: 클리커 게임
description: 클릭 횟수가 설정한 기준값에 도달할 때마다 씬의 오브젝트가 해금되는 싱글 플레이어용 월드 게임입니다.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

버튼을 누를 때마다 카운터가 올라갑니다. 클릭 횟수가 설정한 기준값에 도달하면 해당 `GameObject`가 표시됩니다. 전시대나 장식, 문 등을 표시할 수 있습니다. 모든 상태는 로컬에서 관리하고 네트워크로 보내지 않으므로 플레이어마다 클릭 횟수가 따로 집계됩니다. 단계 테이블은 Inspector에서 설정하고, 상태는 `[WasmSerialized]` 필드에 담습니다. HUD는 상태가 변할 때만 갱신합니다.

## 씬 설정

월드에 Canvas를 만들고 "Click"(`onClick` → `OnClicked`)과 "Reset"(`onClick` → `OnResetClicked`) 버튼을 추가하세요. 텍스트에는 `TextMeshProUGUI` 두 개를 추가하고 각각 `countLabel`과 `hintLabel`로 이름을 정하세요.

월드 루트에 `Clicker` 컴포넌트를 붙이고 TMP 필드 두 개를 연결한 뒤 Inspector에서 `tiers[]` 배열을 채우세요. 각 단계에는 활성화할 `GameObject`, 해금 기준값, 화면에 표시할 레이블을 지정하세요. 단계별 GameObject는 처음에 비활성화해 두세요. 클릭 횟수가 각 기준값에 도달하면 스크립트가 해당 오브젝트를 활성화합니다.

## 코드

```csharp
public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    // Start, OnResetClicked, ApplyTiers and the label helpers are in the full source below.
}
```

소스 파일은 `examples/world/Clicker.cs`입니다.

`Tier`는 `[Serializable]` 특성이 붙은 구조체로, `GameObject`와 `string`을 담습니다. CCK 소스 생성기가 이 구조체의 직렬화 코드를 만듭니다. 생성된 코드를 결합할 수 있도록 이런 중첩 타입은 `partial`로 선언하세요.

## 팁과 자주 하는 실수

Inspector에서 정한 시작값이 런타임에 전달되도록 `count`에 `[WasmSerialized]`를 유지하세요. 단계 테이블을 사용하는 이유는 드래그 앤 드롭으로 항목을 설정할 수 있기 때문입니다. 런타임에 코드로 배열을 만들기보다 Inspector에서 설정하세요.

단계가 바뀔 때만 씬을 변경하세요. 클릭할 때마다 단계 배열을 순회하는 게스트 코드는 비용이 적습니다. `SetActive` 호출은 `newUnlocked`가 `unlockedIndex`와 다를 때만 실행하므로, 클릭할 때마다 호출할 필요 없이 단계가 바뀔 때만 `SetActive(...)`를 호출합니다. 클릭마다 `StringBuilder`를 만들 필요도 없습니다. 이벤트당 문자열 보간 한 번이면 초당 수천 번을 클릭해도 처리할 수 있습니다.

진행 상황을 저장하려면 매 클릭마다 `count`를 `FileStorage`에 쓰지 마세요. 초기화하거나 단계를 해금했을 때 저장하거나, [방치형 게임](idle.md)처럼 짧은 타이머를 써서 저장하세요. 멀티플레이어 모드가 없다면 클릭 횟수는 네트워크로 동기화할 필요가 없습니다. 클리커 게임은 보통 각자 진행하는 게임이고, 네트워킹을 추가하면 소유권도 관리해야 합니다.

## 검증기

`Clicker.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트를 선택하세요. 월드 전용 기능을 사용하지 않으므로 프롭에서도 실행할 수 있습니다.

## 더 해보기

시간이 지날수록 클릭 횟수를 자동으로 늘리면 [방치형 게임](idle.md)으로 확장할 수 있습니다. 업그레이드에 비용을 붙이려면 해금할 때 `count`에서 비용을 빼고, 초기화할 때 돌려주세요. 소리로 클릭에 반응하려면 자식 오브젝트에 `AudioSource`를 추가하고 `OnClicked`에서 오디오 클립을 재생하세요. `AudioSource.Play()`는 바인딩되어 있습니다.

## 전체 소스

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class Clicker : WasmBehaviour
{
    [System.Serializable]
    public partial struct Tier
    {
        public int threshold;
        public GameObject unlock;
        public string label;
    }

    public TextMeshProUGUI countLabel;
    public TextMeshProUGUI hintLabel;
    public Tier[] tiers;

    [WasmSerialized] private int count;
    [WasmSerialized] private int unlockedIndex = -1;

    void Start()
    {
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        RefreshCountLabel();
        ApplyTiers();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        unlockedIndex = -1;
        ApplyTiers(force: true);
        RefreshCountLabel();
        RefreshHintLabel();
    }

    private void ApplyTiers(bool force = false)
    {
        if (tiers == null) return;
        int newUnlocked = unlockedIndex;
        for (int i = 0; i < tiers.Length; i++)
        {
            if (count >= tiers[i].threshold) newUnlocked = i;
        }
        if (newUnlocked == unlockedIndex && !force) return;

        for (int i = 0; i < tiers.Length; i++)
        {
            if (tiers[i].unlock == null) continue;
            tiers[i].unlock.SetActive(i <= newUnlocked);
        }
        unlockedIndex = newUnlocked;
        RefreshHintLabel();
    }

    private void RefreshCountLabel()
    {
        if (countLabel != null) countLabel.text = $"{count}";
    }

    private void RefreshHintLabel()
    {
        if (hintLabel == null || tiers == null) return;
        int next = unlockedIndex + 1;
        if (next >= tiers.Length)
        {
            hintLabel.text = "All unlocked!";
            return;
        }
        int need = tiers[next].threshold - count;
        hintLabel.text = need > 0
            ? $"{need} more for \"{tiers[next].label}\""
            : $"Next: {tiers[next].label}";
    }
}
```
