---
title: 클리커 게임
description: 클릭 횟수가 정해진 기준값에 도달하면 씬의 오브젝트가 해금되는 월드용 싱글 플레이어 클리커 게임입니다.
tags: [wasm, examples, world, game, clicker]
source: docs/examples/world/Clicker.cs
sourceHash: "ad2093759bf5"
---

월드에서 혼자 즐기는 클리커 게임입니다. 버튼을 누를 때마다 카운터가 증가하고 클릭 횟수가 설정한 기준값을 넘으면 해당 `GameObject`가 표시됩니다(전시대, 장식, 문 등). 모든 상태를 로컬에서 관리하며 네트워킹을 사용하지 않으므로 플레이어마다 클릭 횟수가 따로 집계됩니다. 해금 단계의 목록은 Inspector에서 설정하고 스크립트의 상태는 필드에 보관하며 HUD는 상태가 변경될 때만 갱신합니다. 월드 전용 기능을 사용하지 않아 프롭에서도 실행할 수 있습니다.

## 씬 설정 [#scene-setup]

1. 월드 좌표계에 Canvas를 만들고 Click과 Reset 버튼, 클릭 횟수와 힌트를 표시할 `TextMeshProUGUI` 레이블 두 개를 추가합니다.
2. 월드의 GameObject에 `Clicker` 컴포넌트를 추가하고 레이블을 각각 `Count Label`과 `Hint Label`에 드래그해 연결합니다.
3. Click 버튼의 On Click ()을 `OnClicked`에, Reset 버튼은 `OnResetClicked`에 연결합니다.
4. `Tiers` 배열을 채웁니다. 각 단계에서 `Threshold`에 기준값을, `Unlock`에 표시할 GameObject를, `Label`에 힌트 텍스트를 지정합니다.
5. 단계별 GameObject를 비활성화합니다. 클릭 횟수가 각 기준값을 넘으면 스크립트가 해당 오브젝트를 활성화합니다.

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

[/assets/examples/world/Clicker.cs](/assets/examples/world/Clicker.cs)에서 다운로드할 수도 있습니다.

`Tier`는 `[Serializable]` 특성이 붙은 구조체입니다. CCK가 Inspector 값을 저장하는 코드를 생성하므로 이러한 중첩 타입은 비헤이비어와 마찬가지로 `partial`로 선언합니다. `partial`이 없어도 스크립트는 컴파일되지만 구조체의 값을 저장하는 코드가 생성되지 않습니다. 따라서 `Tiers`에 항목이 하나라도 있으면 CCK 빌드에서 Inspector의 값을 저장하는 도중 `InvalidCastException`이 발생해 빌드가 중단됩니다.

## 구현 시 주의 사항 [#tips-and-common-mistakes]

로드할 때마다 `count`는 `0`부터 시작합니다. Inspector에서 시작값을 지정하려면 `[SerializeField] private int count;`로 선언합니다. Unity에서는 `[WasmSerialized]`가 붙은 비공개 필드를 표시하지 않기 때문입니다. 해금 단계 목록은 드래그 앤 드롭으로 연결하기 위한 것이므로 런타임에 코드로 생성하지 말고 Inspector에서 설정합니다.

해금 단계가 바뀔 때만 씬을 변경합니다. 클릭마다 단계 배열을 순회하는 데 드는 비용은 적으며, `SetActive`는 `newUnlocked`와 `unlockedIndex`가 다를 때만 실행되므로 클릭마다 호출할 필요 없이 단계가 바뀔 때 한 번씩 `SetActive(...)`를 호출합니다. 클릭마다 `StringBuilder`를 만들 필요도 없습니다. 이벤트당 문자열을 한 번 보간하는 것으로 초당 수천 번의 클릭도 처리할 수 있습니다.

진행 상황을 저장하려면 클릭마다 `count`를 `FileStorage`에 쓰지 않습니다. 초기화할 때나 해금할 때 저장하거나, [방치형 게임](idle.md)처럼 짧은 유휴 타이머를 사용합니다. 멀티플레이어 모드가 없다면 클릭 횟수는 네트워크로 동기화하지 않습니다. 클리커 게임은 대개 플레이어별 진행을 다루며 네트워킹을 추가하면 소유권 문제도 생깁니다.

## 동작 테스트 [#test-it]

CCK 빌더의 Build & Test를 사용합니다. 첫 기준값을 넘을 때까지 버튼을 눌러 첫 단계의 오브젝트가 나타나고 힌트가 다음 단계로 바뀌는지 확인합니다. Reset을 누르면 모든 오브젝트가 다시 숨겨집니다. 저장되는 값이 없으므로 로드할 때마다 클릭 횟수는 0부터 시작합니다.

## 검증기 [#validator]

`Clicker.cs`를 [검증기](../../validator.mdx)에 붙여 넣고 **World** 컨텍스트로 검증합니다. 월드 전용 기능을 사용하지 않으므로 프롭에서도 실행할 수 있습니다.

## 기능 확장 [#extending-it]

시간이 지나면 클릭 횟수가 자동으로 늘어나는 기능을 추가해 [방치형 게임](idle.md)으로 확장할 수 있습니다. 업그레이드에 비용을 부과하려면 업그레이드를 해금할 때 `count`에서 비용을 빼고 초기화할 때 돌려줍니다. 클릭 시 소리를 재생하려면 자식 오브젝트에 `AudioSource`를 추가하고 `OnClicked`에서 클립을 재생합니다(`AudioSource.Play()`가 바인딩되어 있습니다).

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
