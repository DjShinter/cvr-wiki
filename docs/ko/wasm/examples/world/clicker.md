---
title: 클리커 게임
description: 클릭 횟수가 정해 둔 기준값에 도달할 때마다 씬의 오브젝트가 해금되는 월드용 싱글 플레이어 클리커 게임입니다.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "8af844f52b72"
---

버튼을 누를 때마다 클릭 횟수가 늘어나며, 설정한 기준값에 도달하면 전시대나 장식, 문에 해당하는 `GameObject`가 화면에 나타납니다. 게임 상태는 네트워크로 공유하지 않고 로컬에서만 관리하므로 플레이어마다 클릭 횟수가 따로 집계됩니다. 해금 단계는 Inspector에서 설정하고 상태는 `[WasmSerialized]` 필드에 저장하며, HUD는 상태가 바뀔 때만 갱신합니다.

## 씬 설정 [#scene-setup]

월드에 Canvas를 만든 뒤 "Click" 버튼의 `onClick`을 `OnClicked`에, "Reset" 버튼의 `onClick`을 `OnResetClicked`에 연결합니다. `TextMeshProUGUI` 두 개도 추가하고 각각 `countLabel`과 `hintLabel`로 이름을 지정합니다.

월드 루트에 `Clicker` 컴포넌트를 추가하고 TMP 필드 두 개를 연결한 뒤, Inspector에서 `tiers[]` 배열을 채웁니다. 각 단계에는 활성 상태를 전환할 `GameObject`와 해금 기준값, 화면에 표시할 레이블을 지정합니다. 단계별 게임 오브젝트를 비활성화해 두면 클릭 횟수가 각 기준값에 도달할 때마다 스크립트가 해당 오브젝트를 활성화합니다.

## 코드 [#code]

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

이 예제의 소스 파일은 `examples/world/Clicker.cs`입니다.

`Tier`는 `[Serializable]` 특성이 붙은 구조체로 `GameObject`와 `string`을 포함하며, CCK 소스 생성기가 이 구조체의 직렬화 코드를 만듭니다. 생성된 코드가 같은 타입의 일부로 컴파일되도록 이런 중첩 타입은 `partial`로 선언합니다.

## 구현 시 주의 사항 [#tips-and-common-mistakes]

Inspector에서 설정한 시작값을 런타임에 사용하려면 `count`의 `[WasmSerialized]` 특성을 유지합니다. 단계 테이블을 두는 목적은 항목을 드래그 앤 드롭으로 연결할 수 있게 하는 데 있으므로, 런타임에 코드로 배열을 만드는 대신 Inspector에서 구성합니다.

씬은 해금 단계가 바뀔 때만 변경합니다. 클릭할 때마다 단계 배열을 순회하는 것은 실행 비용이 낮은 게스트 코드이며, `SetActive`는 `newUnlocked`가 `unlockedIndex`와 다를 때만 실행되므로 클릭할 때마다 호출하지 않고 단계가 바뀔 때마다 `SetActive(...)`를 한 번 호출합니다. 클릭할 때마다 `StringBuilder`를 만드는 대신 이벤트당 문자열을 한 번 보간하는 것만으로 초당 클릭 수천 건을 처리할 수 있습니다.

진행 상황을 보존할 때는 매 클릭마다 `count`를 `FileStorage`에 쓰지 않습니다. 초기화하거나 새 단계를 해금할 때 저장하거나, [방치형 게임](idle.md)처럼 짧은 대기 타이머로 저장 시점을 정합니다. 클리커 게임은 대개 플레이어별로 진행하고 네트워킹을 추가하면 소유권 문제도 생기므로, 멀티플레이어 모드가 없다면 클릭 횟수는 네트워크로 동기화하지 않습니다.

## 검증기 [#validator]

`Clicker.cs`를 [검증기](../../validator.mdx)에 붙여 넣은 뒤 **World** 컨텍스트에서 검증합니다. 스크립트에 월드 전용 기능이 없어 프롭에서도 실행할 수 있습니다.

## 확장 방법 [#extending-it]

시간이 지남에 따라 클릭 횟수를 자동으로 늘리는 기능을 추가하면 [방치형 게임](idle.md)으로 확장할 수 있습니다. 업그레이드 비용을 적용하려면 해금할 때 `count`에서 비용을 빼고 초기화할 때 돌려줍니다. 클릭에 소리로 반응하려면 자식 오브젝트에 `AudioSource`를 추가하고 `OnClicked`에서 오디오 클립을 재생합니다. 재생에 쓰는 `AudioSource.Play()`는 바인딩되어 있습니다.

## 전체 소스 [#full-source]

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
