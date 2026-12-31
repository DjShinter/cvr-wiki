---
title: "아바타: 액세서리 토글"
description: "현재 게임 빌드에서 아바타 액세서리를 전환하는 두 가지 방법을 소개합니다. 스크립트 없이 Advanced Settings에 토글을 설정하거나, 착용형 프롭의 스크립트로 액세서리를 순서대로 전환하고 스크립트를 실행하는 다른 플레이어와 상태를 동기화합니다."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

이 예제에서는 아바타의 모자, 안경, 꼬리 같은 액세서리를 표시하거나 숨깁니다. 현재 게임 빌드에서는 아바타 자체에 추가한 스크립트로 이 동작을 구현할 수 없으므로, 실제로 사용할 수 있는 두 가지 방법을 다룹니다. 아바타의 Advanced Settings에 코드 없이 토글을 설정하거나, 아바타에 착용한 프롭의 스크립트로 달리기 버튼을 누를 때마다 액세서리를 전환하고 스크립트를 실행하는 다른 플레이어와 상태를 동기화합니다.

## 아바타에 스크립트를 배치하지 않는 이유 [#why-the-script-is-not-on-the-avatar]

현재 게임 빌드에서 아바타 스크립트로 액세서리를 전환할 수 없는 이유는 세 가지입니다. 이 중 하나만 해당해도 전환 기능은 동작하지 않습니다.

첫째, 아바타 스크립트에서 Unity 오브젝트를 읽거나 변경하는 호출은 모두 실패합니다. 아바타 자신의 자식 오브젝트도 마찬가지입니다. `GameObject.SetActive`, `Renderer.enabled`, `transform` 모두 예외가 발생하며, 쓰기 작업의 경우 `requires Self scope, the target object is ExternalContent.`, 읽기 작업의 경우 `requires Any owner context, this script runs as None.`처럼 이유가 메시지에 표시됩니다.

둘째, `WasmUtils.GetOwnerContext()`는 모든 클라이언트에서 `None`을 반환하므로 착용자와 아바타를 보는 다른 플레이어를 구분할 수 없습니다. 대신 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`를 비교하면 구분할 수 있습니다.

셋째, 착용자와 다른 플레이어의 클라이언트에 있는 아바타 복사본 사이에서는 어느 방향으로도 네트워크 메시지가 전달되지 않습니다. 아바타를 보는 두 플레이어의 클라이언트끼리는 메시지를 주고받을 수 있지만, 상태를 결정해야 하는 착용자는 메시지를 주고받을 수 없습니다.

아바타 스크립트에서 여전히 호출할 수 있는 기능은 [아바타 컨텍스트 예제](index.md#what-runs-on-an-avatar-today)에 나와 있습니다.

## 스크립트 없이 설정하는 Advanced Settings 토글 [#without-a-script-advanced-settings-toggle]

오브젝트의 표시 여부만 바꾸려면 이 방법을 사용합니다. 액세서리의 개수에 관계없이 코드가 필요 없으며 기본 게임 브랜치에서도 동작합니다.

1. 아바타 루트를 선택하고 `CVR Avatar` 컴포넌트를 엽니다.
2. Advanced Settings를 펼쳐 항목을 추가합니다. 유형을 Toggle로 설정하고 `Hat`처럼 이름을 지정합니다. 모자를 처음에 숨기려면 Default Value를 끈 상태로 둡니다.
3. Autogeneration Options 아래의 GameObject Targets에 모자를 추가합니다.
4. 액세서리마다 같은 과정을 반복한 뒤 Create Controller를 눌러 CCK가 Animator 레이어와 파라미터를 생성하도록 합니다.

게임에서는 Quick Menu의 아바타 Advanced Settings에 토글이 나타납니다. 게임이 파라미터를 동기화하므로 나중에 들어온 플레이어를 포함해 모두에게 같은 상태로 보입니다. 액세서리를 한 번에 하나씩만 표시하려면 액세서리마다 옵션을 하나씩 넣은 Dropdown 항목을 사용합니다.

## 스크립트를 사용하는 착용형 액세서리 프롭 [#with-a-script-a-wearable-accessory-prop]

버튼이나 타이머로 액세서리를 순서대로 전환하거나 다른 플레이어의 행동에 반응하는 등의 로직이 필요하다면 스크립트를 사용합니다. 프롭은 아바타에서 제한된 이 기능들을 모두 지원합니다. `WasmUtils.GetOwnerContext()`는 소환한 플레이어의 클라이언트에서 `Self`를, 나머지 클라이언트에서 `Other`를 반환합니다. 모든 클라이언트에서 프롭 자신의 자식 오브젝트에 `SetActive`를 사용할 수 있으며, 같은 프롭의 복사본끼리 서로 보낸 메시지를 받습니다.

Scripts 콘텐츠 필터가 프롭의 스크립트 실행을 허용한 플레이어에게만 선택한 액세서리가 보입니다. 기본 필터 설정에서는 프롭을 소환한 플레이어와 친구만 해당합니다. 그 외의 플레이어에게는 스크립트가 로드되지 않아 모든 액세서리가 비활성화된 빌드 상태 그대로 보입니다. 친구가 아닌 플레이어에게도 액세서리를 표시하려면 위의 Advanced Settings 토글을 사용합니다.

### 씬 설정 (프롭) [#scene-setup-prop]

1. 빈 게임 오브젝트를 프롭 루트로 만들고 `CVR Spawnable` 컴포넌트를 추가합니다.
2. 액세서리를 루트의 자식으로 배치하고 비활성 상태로 둡니다. 스크립트가 선택한 액세서리만 활성화합니다.
3. 루트에 `CVR Attachment`를 추가합니다. Attachment Type을 Bone으로, Bone Type을 Head(또는 액세서리를 달 본)로 설정하고, Max Attachment Distance에 작은 값을 지정해 해당 본 가까이에서 프롭을 들었을 때만 부착되도록 합니다.
4. 루트에 콜라이더와 `CVR Pickup Object`를 추가해 프롭을 집을 수 있도록 합니다.
5. `CVR Interactable`을 추가하고 `OnPickupDrop` 트리거에 Method Call로 `CVRAttachment.Attach`를 호출하는 액션을, `OnPickupGrab`에 `CVRAttachment.DeAttach`를 호출하는 액션을 설정합니다. 각 필드는 [CVR Attachment](/cck/components/cvr-attachment)에서 설명합니다.
6. 루트에 `AccessoryToggle` 컴포넌트를 추가하고 액세서리를 `Accessories`에 끌어다 놓습니다. `Active Index`는 소환할 때 표시할 액세서리이며, `-1`이면 아무것도 표시하지 않습니다.

프롭을 소환한 뒤 집어서 머리 가까이 가져가 놓으면 모든 클라이언트에서 아바타를 따라 움직입니다.

### 주요 코드 [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### 버튼을 누른 순간을 직접 감지하는 이유 [#why-the-press-is-detected-by-hand]

`CVRInput.GetButtonDown`은 Unity의 `Input.GetButtonDown`처럼 버튼을 누른 프레임에만 참인 것이 아니라 버튼을 누르고 있는 내내 참입니다. 현재 CCK 모듈에서는 `CVRInput.WasPressedThisFrame`와 `WasReleasedThisFrame`이 모두 버튼 상태가 바뀔 때마다 참을 반환합니다. 따라서 버튼을 한 번 눌렀다 떼면 액세서리가 두 번 전환됩니다. 스크립트는 이전 프레임의 상태를 `_wasDown`에 저장하고 버튼을 누른 프레임에만 동작합니다. `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)`을 사용하면 별도의 필드 없이 같은 동작을 구현할 수 있습니다. 자세한 내용은 [CVR 입력 사용 시 주의 사항](/wasm/api/cvr-input/#caveats-in-module-0086)에 나와 있습니다.

### 프롭을 소환한 플레이어의 입력만 읽는 이유 [#why-only-the-spawner-reads-input]

`CVRInput`에는 항상 해당 클라이언트의 플레이어 입력이 들어 있으므로, 프롭을 보는 다른 플레이어의 클라이언트에서는 그 플레이어가 달리기 버튼을 누른 입력을 읽게 됩니다. `Update`는 프롭을 소환한 플레이어의 클라이언트에서 실행되는 경우에만 입력을 처리하므로 액세서리는 소환한 플레이어만 제어할 수 있습니다.

### 송신자를 확인하는 이유 [#why-verify-the-sender]

모든 클라이언트가 `MSG_SET_INDEX`를 보낼 수 있습니다. 각 복사본은 `Prop.GetCurrentProp().GetSpawner()`로 확인한 플레이어가 보낸 메시지만 받아들이므로 다른 플레이어가 액세서리를 바꿀 수 없습니다.

### 다른 플레이어가 상태를 요청하는 이유 [#why-viewers-ask-for-the-state]

나중에 들어온 플레이어는 마지막 브로드캐스트 이후에 프롭을 로드하므로 그 메시지를 받지 못합니다. 프롭을 로드할 시점을 추정할 필요 없이, 해당 플레이어의 복사본에서 `Start`가 실행될 때 소환한 플레이어에게 `MSG_REQUEST`를 보내고 요청한 플레이어에게만 응답합니다. 요청은 수신 측 복사본에서 직접 보내므로 해당 복사본이 실행되어 응답을 받을 수 있는 상태가 된 뒤에야 도착합니다.

## 동작 테스트 [#test-it]

현재 게임 빌드에서는 Build & Test로 프롭을 소환할 수 없습니다(ChilloutVR에 "Loading local test prop"이 표시되지만 아무것도 나타나지 않음). 따라서 프롭을 업로드합니다. 로컬 클라이언트에서 소환하고 부착하면 달리기 버튼으로 액세서리를 순서대로 전환할 수 있는지 확인할 수 있습니다. 동기화를 테스트하려면 두 번째 클라이언트(다른 플레이어 또는 두 번째 계정)로 같은 인스턴스에 들어간 뒤 첫 번째 클라이언트에서 프롭을 소환하고 부착합니다. 두 번째 플레이어가 프롭의 스크립트를 실행하려면 소환한 플레이어의 친구이거나 프롭의 Scripts 필터를 Show로 설정해야 합니다.

1. 프롭을 소환한 클라이언트에서 달리기 버튼을 누릅니다. 두 클라이언트에서 액세서리가 바뀝니다.
2. 두 번째 클라이언트에서 달리기 버튼을 누릅니다. 소환한 플레이어의 입력만 처리하므로 아무것도 바뀌지 않습니다.
3. 두 번째 클라이언트로 인스턴스에서 나갔다가 다시 들어옵니다. 로드된 복사본이 현재 액세서리를 요청해 표시합니다.

아무 동작도 하지 않으면 [게임 로그](/logs/)를 열고 스크립트에서 발생한 예외를 확인합니다.

## 팁과 자주 발생하는 실수 [#tips-and-common-mistakes]

`Start`에서 소유자 컨텍스트를 한 번 읽고 그 값으로 입력 처리 여부를 결정합니다. 액세서리 변경 메시지는 누락되면 눈에 띄기 쉽고 재전송 비용도 적으므로 `Reliable`로 전송합니다. 모든 `MSG_SET_INDEX` 메시지의 송신자를 확인하고 인덱스를 유효한 범위로 제한한 뒤 사용합니다. `activeIndex`의 `[WasmSerialized]` 특성은 Inspector에서 선택한 초기 액세서리 값을 게임에 전달합니다. `Cycle`에는 `[ExternallyVisible]`이 지정되어 있으므로 프롭의 `CVR Interactable`이나 UI 버튼에서도 호출할 수 있지만, 소환한 플레이어의 호출만 적용됩니다.

현재 게임 빌드에서는 이 스크립트를 아바타 루트로 옮기지 않습니다. `SetActive`에서 예외가 발생하고 소유자 확인을 통과할 수 없으며 착용자의 메시지도 다른 플레이어에게 전달되지 않습니다. 프롭 스크립트로는 자신의 프롭 안에 있는 오브젝트만 변경할 수 있으므로 프롭 외부의 오브젝트를 전환하는 작업도 실패합니다. 메시지는 필요한 경우에만 보냅니다(이 스크립트는 `Cycle`에서 또는 요청에 응답할 때만 전송하며 `Update`마다 전송하지 않습니다). 매 프레임 실행하는 코드에는 `Debug.Log`를 넣지 않습니다.

## 검증기 [#validator]

[검증기](../../validator.mdx)에 스크립트를 붙여 넣고 Prop 컨텍스트를 선택합니다. 스크립트에는 월드 전용 기능이 없습니다. Avatar 컨텍스트로 바꾸면 검증기에 `GameObject.SetActive`에서 예외가 발생한다고 표시됩니다. 바로 이 때문에 프롭에 스크립트를 배치합니다.

## 확장 방법 [#extending-it]

이름이 있는 의상 세트를 구현하려면 `int activeIndex`를 여러 자식 오브젝트로 이루어진 그룹에 대응하는 의상 번호로 바꿉니다. 손동작으로 전환하려면 `CVRInput.GripLeft`와 `CVRInput.GripRight`를 읽고 원하는 입력 조합에서 `Cycle`을 호출합니다. 액세서리별로 소리를 재생하려면 `Apply`에서 자식 `AudioSource`로 원샷 사운드를 재생합니다.

## 전체 소스 [#full-source]

프롭용 스크립트입니다. [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs)에서도 다운로드할 수 있습니다.

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## 관련 문서 [#related]

[아바타 컨텍스트 예제](/wasm/examples/avatar/)에는 현재 아바타 스크립트에서 호출할 수 있는 기능이 나와 있으며, [프롭 스크립팅 가이드](/wasm/prop-scripting/)에서는 프롭의 입력과 소유권을 설명합니다. [주사위 굴리기](/wasm/examples/prop/dice-roller/)에서도 같은 요청 기반 동기화 방식을 사용합니다. 입력 읽기 및 쓰기 규칙은 [CVR 입력](../../api/cvr-input.md), 접근 모델은 [권한과 접근 제어](../../permissions.md)에 나와 있습니다.
