---
title: "아바타: 액세서리 토글"
description: "현재 게임 빌드에서 아바타 액세서리를 전환하는 두 가지 방법입니다. 스크립트 없이 Advanced Settings의 토글을 쓰거나, 착용 가능한 프롭에 스크립트를 넣어 액세서리를 순서대로 바꾸고 모든 클라이언트에 동기화할 수 있습니다."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "50a9e356ae9d"
---

현재 게임 빌드에서는 아바타에 붙인 스크립트로 오브젝트를 표시하거나 숨길 수 없습니다. 이 예제에서는 지금 사용할 수 있는 두 가지 방법으로 액세서리를 전환합니다. 코드 없이 하려면 `CVR Avatar` 컴포넌트의 Advanced Settings에 토글을 추가하세요. 토글로 액세서리를 바꾸면 게임이 그 상태를 동기화합니다. 코드로 제어하려면 액세서리를 아바타에 부착할 수 있는 프롭에 넣으세요. 프롭을 소환한 플레이어가 달리기 버튼을 누를 때마다 다음 액세서리로 바뀌고, 선택한 항목은 `Reliable`로 전송됩니다. 나중에 프롭을 로드한 클라이언트는 소환한 플레이어에게 현재 상태를 요청합니다.

## 스크립트를 아바타에 붙이지 않는 이유

현재 게임 빌드에서 아바타 스크립트로 액세서리를 전환할 수 없는 이유는 세 가지입니다. 이 중 하나만 있어도 아바타에 붙인 스크립트로는 이 예제를 구현할 수 없습니다.

첫째, 아바타 루트에는 소유자 컨텍스트가 할당되지 않으므로 접근 검사를 거치는 멤버는 모두 `WasmAccessDeniedException`을 던집니다. `GameObject.SetActive`, `Renderer.enabled`, `transform` 모두 검사 대상이므로 스크립트는 자기 자식 오브젝트도 변경할 수 없습니다.

둘째, 어느 클라이언트에서든 `WasmUtils.GetOwnerContext()`는 `None`을 반환하므로 이 값으로는 착용자와 아바타를 보는 다른 플레이어를 구분할 수 없습니다. `Avatar.GetCurrentAvatar().GetWearer()`와 `LocalPlayer.PlayerObject`는 둘 다 접근 검사를 거치지 않으므로 두 반환값을 비교하면 착용자를 구분할 수 있습니다.

셋째, 착용자가 보낸 메시지는 다른 클라이언트의 아바타 복사본에 닿지 않습니다. 각 VM은 루트 오브젝트의 이름을 기준으로 네트워크 ID를 얻습니다. 다른 모든 클라이언트에서 내 아바타는 내 사용자 ID를 이름으로 쓰는 플레이어 오브젝트 아래에 있지만, 내 클라이언트에서는 `_PLAYERLOCAL` 아래에 있습니다. 그래서 내 클라이언트의 복사본만 다른 네트워크 ID를 갖습니다. 착용자가 보낸 메시지 묶음에는 그 ID가 들어가므로 다른 클라이언트에서 폐기되거나, 수신자의 아바타에 스크립트가 있다면 그 스크립트에 전달됩니다. 아바타를 보는 다른 클라이언트끼리는 복사본의 ID가 같으므로 서로 메시지를 주고받을 수 있습니다.

아바타에서 실행할 수 있는 호출은 [아바타 컨텍스트 예제](index.md#current-state-on-402-preview3-wasm44)에 정리되어 있습니다.

## 스크립트 없이 Advanced Settings 토글 사용하기

액세서리를 표시하거나 숨기기만 하려면 이 방법을 쓰세요. 액세서리 개수에 관계없이 코드 없이 설정할 수 있습니다.

아바타 루트를 선택한 뒤 `CVR Avatar` 컴포넌트를 여세요. **Advanced Settings**를 펼쳐 항목을 추가하고 유형을 **Toggle**로 설정한 뒤 `Hat` 같은 이름을 지정하세요. 모자가 처음에 숨겨져 있어야 한다면 **Default Value**를 꺼 두세요. **Autogeneration Options** 아래의 **GameObject Targets**에 모자를 추가하세요. 액세서리마다 이 과정을 반복한 다음 **Create Controller**를 눌러 CCK에서 Animator 레이어와 파라미터를 만들도록 하세요.

게임에서는 Quick Menu에서 아바타의 Advanced Settings를 열면 토글을 찾을 수 있습니다. 게임이 파라미터를 동기화하므로 나중에 들어온 플레이어도 같은 상태를 봅니다. 액세서리를 한 번에 하나만 표시하려면 **Dropdown** 항목을 만들고 액세서리마다 옵션을 하나씩 추가하세요.

## 스크립트로 착용 가능한 액세서리 프롭 만들기

버튼이나 타이머로 다음 액세서리로 넘어가거나 다른 플레이어의 행동에 반응하게 하려면 스크립트를 사용하세요. 프롭의 소유자 컨텍스트는 소환한 플레이어의 클라이언트에서 `Self`, 그 밖의 클라이언트에서는 `Other`입니다. 어느 클라이언트에서든 프롭의 자식 오브젝트에 `SetActive`를 쓸 수 있고, 프롭의 모든 복사본이 같은 네트워크 ID를 공유합니다.

### 씬 설정(프롭 계층 구조)

빈 루트를 만들고 `CVR Spawnable` 컴포넌트를 추가한 다음, 모자나 안경, 꼬리 같은 액세서리를 자식으로 배치하세요. 스크립트가 선택한 인덱스의 액세서리만 활성화하므로 업로드할 때는 모두 비활성 상태로 두세요. 루트에 `CVR Attachment`를 추가하고 **Attachment Type**은 Bone으로, **Bone Type**은 Head 또는 액세서리를 달 본으로 설정하세요. 프롭을 집어 그 본에 가져다 놓을 수 있도록 콜라이더와 `CVR Pickup Object`도 추가하세요. 마지막으로 루트에 `AccessoryToggle` 컴포넌트를 추가하고 `accessories[]`를 채우세요.

프롭을 소환한 뒤 집어서 지정한 본에 갖다 대고 있으면 부착됩니다. 부착된 프롭은 모든 클라이언트에서 아바타를 따라 움직입니다.

### 코드에서 볼 부분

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

### 버튼을 누른 순간을 직접 판정하는 이유

현재 CCK 모듈에서는 버튼 상태가 바뀔 때마다 `WasPressedThisFrame`과 `WasReleasedThisFrame`이 모두 참을 반환합니다. 버튼을 누를 때와 뗄 때 한 번씩 적용되므로, 한 번 눌렀다 떼도 액세서리는 두 번 바뀝니다. 스크립트는 이전 프레임의 버튼 상태를 `_wasDown`에 저장하고 버튼을 누른 프레임에서만 전환합니다. 자세한 내용은 [CVR 입력의 주의 사항](/wasm/api/cvr-input/#caveats-in-module-0086)을 참고하세요.

### 프롭을 소환한 플레이어의 입력만 읽는 이유

각 VM에서 `CVRInput`은 해당 클라이언트의 입력을 담습니다. 따라서 아바타를 보는 클라이언트에서 달리기 입력을 읽으면 그 클라이언트의 플레이어가 누른 버튼을 읽게 됩니다. `Update`는 소유자 컨텍스트가 `Self`일 때만 계속 실행됩니다. 프롭을 소환한 플레이어의 클라이언트에서만 이 조건이 성립하므로 그 플레이어만 액세서리를 바꿀 수 있습니다.

### 송신자를 확인하는 이유

어느 클라이언트에서든 `MSG_SET_INDEX`를 보낼 수 있습니다. 각 복사본은 `Prop.GetCurrentProp().GetSpawner()`가 반환한 플레이어의 메시지만 받아들입니다. 이렇게 하면 다른 플레이어가 내 액세서리를 바꾸지 못합니다.

### 보는 쪽에서 상태를 요청하는 이유

나중에 들어온 플레이어는 마지막 브로드캐스트가 끝난 뒤 프롭을 로드하므로 그 메시지를 받지 못합니다. 로드가 끝나는 시점을 짐작해서 보내는 대신, 나중에 로드된 복사본이 소환한 플레이어에게 `MSG_REQUEST`를 보냅니다. 요청을 보내는 시점은 `Start`입니다. 소환한 플레이어는 요청을 보낸 플레이어에게만 응답합니다. 요청이 보는 쪽의 VM에서 출발하므로 그 VM이 응답을 받을 수 있는 상태가 된 뒤에야 요청이 도착합니다.

## 팁과 자주 하는 실수

`Start`에서 소유자 컨텍스트를 한 번 읽고, 그 값으로 입력을 처리할지 결정하세요. 외형 갱신이 누락되면 눈에 잘 띄고 재전송 비용은 적으므로 `Reliable`로 보내세요. `MSG_SET_INDEX`를 받을 때마다 송신자를 확인하고, 인덱스를 사용하기 전에 유효 범위 안으로 제한하세요. `[WasmSerialized]`를 `activeIndex`에 붙이면 Inspector에서 선택한 첫 액세서리가 런타임에 반영됩니다. `Cycle`에 `[ExternallyVisible]`이 붙어 있으므로 프롭에 있는 `CVR Interactable`이나 UI 버튼에서도 호출할 수 있습니다. 이때도 프롭을 소환한 플레이어의 호출만 적용됩니다.

현재 게임 빌드에서는 이 스크립트를 아바타 루트로 옮기지 마세요. `SetActive`는 예외를 던지고 소유자 검사를 통과하지 못하며 착용자가 보낸 메시지도 폐기됩니다. 프롭 밖의 오브젝트를 전환하는 작업도 범위 검사에서 거부됩니다. 메시지는 필요한 때만 보내세요. 이 스크립트는 `Cycle`을 호출하거나 요청에 응답할 때만 보내며, 매 `Update`마다 전송하지 않습니다. 로그 하나마다 호스트를 호출하므로 자주 실행하는 코드에는 `Debug.Log`를 넣지 마세요.

## 검증기

[검증기](../../validator.mdx)에 스크립트를 붙여 넣고 **Prop** 컨텍스트를 선택하세요. 이 스크립트에는 월드 전용 호출이 없습니다. **Avatar** 컨텍스트로 바꾸면 검증기가 `GameObject.SetActive` 호출에서 예외가 발생한다고 표시합니다. 그래서 이 스크립트는 프롭에서 실행합니다.

## 기능 확장하기

이름을 붙인 의상 세트를 만들려면 `int activeIndex` 대신 자식 오브젝트 묶음에 대응하는 의상 번호를 사용하세요. 손동작으로 전환하려면 `CVRInput.GripLeft`와 `CVRInput.GripRight`를 읽어 원하는 조합에서 `Cycle`을 호출하세요. 액세서리마다 소리를 넣으려면 자식 `AudioSource`의 소리를 `Apply`에서 한 번 재생하세요.

## 전체 소스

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

## 관련 문서

현재 아바타 스크립트에서 호출할 수 있는 API는 [아바타 컨텍스트 예제](/wasm/examples/avatar/)에 있습니다. 프롭의 입력과 소유권은 [프롭 스크립팅 가이드](/wasm/prop-scripting/)에서 다룹니다. [주사위 굴리기](/wasm/examples/prop/dice-roller/)에도 같은 요청 기반 동기화 방식이 나옵니다. 입력 읽기와 쓰기 규칙은 [CVR 입력](../../api/cvr-input.md)에서, 접근 모델은 [권한](../../permissions.md)에서 확인하세요.
