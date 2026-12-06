---
title: "아바타: 액세서리 토글"
description: "현재 게임 빌드에서 아바타 액세서리를 전환하는 두 가지 방법을 설명합니다. Advanced Settings의 토글은 스크립트 없이 설정할 수 있으며, 착용형 프롭에 스크립트를 추가하면 액세서리를 순서대로 전환하고 모든 클라이언트에 같은 상태를 표시할 수 있습니다."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

현재 게임 빌드에서는 아바타 자체에 추가한 스크립트로 오브젝트를 표시하거나 숨길 수 없으므로, 이 예제에서는 액세서리를 전환할 수 있는 두 가지 방법을 다룹니다. 코드 없이 설정하려면 `CVR Avatar` 컴포넌트의 Advanced Settings에 토글을 추가합니다. 토글로 액세서리를 전환하면 게임이 상태를 동기화합니다. 코드로 제어하려면 아바타에 부착할 수 있는 프롭에 액세서리를 넣습니다. 프롭을 소환한 플레이어가 달리기 버튼을 누를 때마다 다음 액세서리로 넘어가며, 스크립트는 선택한 항목을 `Reliable`로 전송합니다. 프롭을 나중에 로드한 클라이언트는 소환한 플레이어에게 현재 상태를 요청합니다.

## 아바타 스크립트의 제약 [#why-the-script-is-not-on-the-avatar]

현재 게임 빌드에는 아바타 스크립트의 액세서리 전환을 막는 제약이 세 가지 있으며, 그중 어느 하나만으로도 아바타에서 이 예제를 실행할 수 없습니다.

첫째, 아바타 루트에는 소유자 컨텍스트가 할당되지 않아 접근 검사를 거치는 멤버를 호출하면 모두 `WasmAccessDeniedException`이 발생합니다. `GameObject.SetActive`, `Renderer.enabled`, `transform`도 검사 대상이어서 스크립트로는 해당 아바타의 자식 오브젝트조차 변경할 수 없습니다.

둘째, `WasmUtils.GetOwnerContext()`가 모든 클라이언트에서 `None`을 반환하므로 소유자 컨텍스트로는 착용자와 아바타를 보는 다른 플레이어를 구분할 수 없습니다. 접근 검사를 거치지 않는 `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`의 반환값을 비교하면 착용자를 구분할 수 있습니다.

셋째, 착용자가 보낸 메시지는 다른 클라이언트에 있는 같은 아바타의 복사본에 도달하지 않습니다. 각 VM의 네트워크 ID는 루트 오브젝트 이름에서 정해집니다. 다른 클라이언트에서 아바타는 착용자의 사용자 ID를 이름으로 쓰는 플레이어 오브젝트 아래에 있지만, 착용자의 클라이언트에서는 `_PLAYERLOCAL` 아래에 있어 이 복사본만 네트워크 ID가 다릅니다. 착용자가 보내는 메시지 묶음에는 이 ID가 들어가므로 다른 클라이언트에서는 메시지를 폐기하거나, 수신자 자신의 아바타에 스크립트가 있으면 그쪽으로 전달합니다. 아바타를 보는 클라이언트끼리는 복사본의 ID가 같아 서로 메시지를 주고받을 수 있습니다.

아바타에서 실행할 수 있는 API 호출 목록은 [아바타 컨텍스트 예제](index.md#current-state-on-402-preview3-wasm44)에 나와 있습니다.

## 스크립트 없이 설정하는 Advanced Settings 토글 [#without-a-script-advanced-settings-toggle]

액세서리의 표시 여부만 바꾸는 경우에는 개수에 관계없이 코드 없이 설정할 수 있습니다.

아바타 루트를 선택하고 `CVR Avatar` 컴포넌트에서 **Advanced Settings**를 펼칩니다. 항목을 추가해 유형을 **Toggle**로 설정한 뒤 `Hat` 같은 이름을 지정합니다. 모자를 처음에 숨기려면 **Default Value**를 꺼 둡니다. **Autogeneration Options** 아래의 **GameObject Targets**에 모자를 추가하고, 액세서리마다 같은 과정을 반복합니다. 설정을 마친 뒤 **Create Controller**를 누르면 CCK가 Animator 레이어와 파라미터를 생성합니다.

게임에서는 Quick Menu의 아바타 Advanced Settings에 토글이 표시되며, 게임이 파라미터를 동기화하므로 나중에 들어온 플레이어를 포함해 모두에게 같은 상태로 보입니다. 액세서리를 한 번에 하나만 표시하려면 **Dropdown** 항목에 액세서리별로 옵션을 하나씩 추가합니다.

## 스크립트를 사용하는 착용형 액세서리 프롭 [#with-a-script-a-wearable-accessory-prop]

버튼이나 타이머로 다음 액세서리로 넘어가거나 다른 플레이어의 행동에 반응하도록 하려면 프롭에 스크립트를 추가합니다. 프롭의 소유자 컨텍스트는 소환한 플레이어의 클라이언트에서 `Self`이고 다른 클라이언트에서는 `Other`입니다. 모든 클라이언트에서 프롭의 자식 오브젝트에 `SetActive`를 호출할 수 있으며, 프롭의 복사본은 모두 같은 네트워크 ID를 사용합니다.

### 씬 설정 (프롭 계층 구조) [#scene-setup-prop-hierarchy]

빈 루트 오브젝트에 `CVR Spawnable` 컴포넌트를 추가하고 모자, 안경, 꼬리 같은 액세서리를 자식으로 배치합니다. 스크립트가 현재 인덱스에 해당하는 액세서리를 활성화하므로 업로드할 때는 모두 비활성 상태로 둡니다. 루트에 `CVR Attachment`를 추가한 뒤 **Attachment Type**을 Bone으로, **Bone Type**을 Head 또는 액세서리를 달 본으로 설정합니다. 콜라이더와 `CVR Pickup Object`도 추가해 프롭을 집어서 해당 본에 가져다 놓을 수 있게 합니다. 마지막으로 루트에 `AccessoryToggle` 컴포넌트를 추가한 뒤 `accessories[]`에 액세서리를 지정합니다.

소환한 프롭을 집어 지정한 본에 댄 채로 유지하면 아바타에 부착되어, 이후에는 모든 클라이언트에서 아바타의 움직임을 따라갑니다.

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

### 버튼을 누른 순간을 직접 판정하는 이유 [#why-the-press-is-detected-by-hand]

현재 CCK 모듈에서는 버튼 상태가 바뀌면 `WasPressedThisFrame`과 `WasReleasedThisFrame`이 둘 다 참을 반환합니다. 누를 때와 뗄 때 모두 참이 되므로 이 반환값으로 전환하면 버튼을 한 번 눌렀다 떼는 사이에 액세서리가 두 번 바뀝니다. 스크립트는 이전 프레임의 버튼 상태를 `_wasDown`에 저장해 버튼을 누른 프레임에서만 전환합니다. 두 메서드의 동작은 [CVR 입력의 주의 사항](/wasm/api/cvr-input/#caveats-in-module-0086)에서 자세히 설명합니다.

### 프롭을 소환한 플레이어의 입력 처리 [#why-only-the-spawner-reads-input]

각 VM의 `CVRInput`에는 해당 클라이언트 사용자의 입력이 들어 있으므로, 아바타를 보는 클라이언트에서 읽는 달리기 입력은 그 클라이언트의 사용자가 누른 버튼입니다. `Update`는 소유자 컨텍스트가 `Self`가 아니면 즉시 종료되며, 이 조건을 통과하는 클라이언트는 프롭을 소환한 플레이어의 클라이언트뿐입니다. 따라서 소환한 플레이어만 액세서리를 바꿀 수 있습니다.

### 메시지 송신자 확인 [#why-verify-the-sender]

어느 클라이언트에서든 `MSG_SET_INDEX`를 보낼 수 있으므로 각 프롭 복사본은 `Prop.GetCurrentProp().GetSpawner()`가 반환한 플레이어의 메시지만 받아들입니다. 이렇게 하면 프롭을 소환한 플레이어의 액세서리를 다른 플레이어가 바꿀 수 없습니다.

### 프롭 로드 후 상태 요청 [#why-viewers-ask-for-the-state]

나중에 들어온 플레이어는 마지막 브로드캐스트가 끝난 뒤 프롭을 로드하므로 그 메시지를 받지 못합니다. 로드가 끝나는 시점을 추정할 필요 없이, 해당 클라이언트의 프롭 복사본이 `MSG_REQUEST`를 `Start`에서 소환한 플레이어에게 보냅니다. 소환한 플레이어는 요청한 플레이어에게만 응답합니다. 요청을 보내는 쪽과 응답을 받는 쪽이 같은 VM이므로, 그 VM에서 응답을 받을 수 있게 된 뒤에야 요청이 도착합니다.

## 구현 지침과 흔한 실수 [#tips-and-common-mistakes]

`Start`에서 소유자 컨텍스트를 한 번 읽어 입력을 처리할지 결정합니다. 외형 변경이 누락되면 눈에 잘 띄고 재전송 비용은 작으므로 `Reliable`로 보내며, `MSG_SET_INDEX`를 받을 때마다 송신자를 확인하고 인덱스를 허용 범위 안으로 제한한 뒤 사용합니다. `[WasmSerialized]`가 붙은 `activeIndex`에는 Inspector에서 지정한 시작 액세서리가 런타임에 반영됩니다. `Cycle`에는 `[ExternallyVisible]`이 붙어 있어 프롭의 `CVR Interactable`이나 UI 버튼에서도 호출할 수 있지만, 소환한 플레이어가 호출했을 때만 적용됩니다.

현재 게임 빌드에서는 이 스크립트를 아바타 루트로 옮기지 않습니다. 아바타에서 실행하면 `SetActive` 호출에 예외가 발생하고 소유자 검사도 통과하지 못하며, 착용자가 보낸 메시지도 폐기됩니다. 프롭 외부 오브젝트의 표시 여부를 바꾸는 호출 역시 범위 검사에서 거부됩니다. 메시지 전송은 꼭 필요한 때로 제한합니다. 이 스크립트는 `Cycle`이 실행되거나 요청에 응답할 때만 메시지를 보내며, `Update`가 실행될 때마다 보내지는 않습니다. 로그를 남길 때마다 호스트를 호출하므로 자주 실행되는 코드에는 `Debug.Log`를 넣지 않습니다.

## 검증기 [#validator]

[스크립트 검증기](../../validator.mdx)에 코드를 붙여 넣고 **Prop** 컨텍스트를 선택합니다. 이 스크립트에는 월드 전용 호출이 없으며, **Avatar** 컨텍스트로 바꾸면 검증기에 `GameObject.SetActive` 호출 시 예외가 발생한다고 표시됩니다. 바로 이 제약 때문에 스크립트를 프롭에서 실행합니다.

## 기능 확장 [#extending-it]

이름이 있는 의상 세트를 구성하려면 `int activeIndex`를 자식 오브젝트 그룹에 대응하는 의상 번호로 바꿉니다. 손동작으로 전환하려면 `CVRInput.GripLeft`와 `CVRInput.GripRight`를 읽고 지정한 입력 조합이 들어왔을 때 `Cycle`을 호출합니다. 액세서리별로 소리를 내려면 자식 오브젝트의 `AudioSource`를 `Apply`에서 한 번 재생합니다.

## 전체 소스 [#full-source]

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

[아바타 컨텍스트 예제](/wasm/examples/avatar/)에서는 현재 아바타 스크립트에서 호출할 수 있는 API를, [프롭 스크립팅 가이드](/wasm/prop-scripting/)에서는 프롭의 입력과 소유권을 다룹니다. [주사위 굴리기](/wasm/examples/prop/dice-roller/)는 같은 요청 기반 동기화 방식을 사용합니다. 입력을 읽고 쓰는 규칙은 [CVR 입력](../../api/cvr-input.md)에, 접근 모델은 [권한과 접근 제어](../../permissions.md)에 나와 있습니다.
