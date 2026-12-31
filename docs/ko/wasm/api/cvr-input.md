---
title: CVR 입력
description: "CVR.CVRInput은 월드, 프롭, 아바타 스크립트로 로컬 플레이어 이동, 시점, 버튼 상태를 읽고 월드에서 입력을 덮어쓸 수 있게 합니다."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "88d2cd075136"
---

`CVR.CVRInput`으로 현재 컴퓨터에서 플레이하는 사람의 이동, 시점 조작, 상호작용, 그립, 점프, 달리기 입력과 이전 입력 프레임의 값을 읽을 수 있습니다. 게임이 입력 프레임마다 스크립트에 값을 전달하므로 월드, 프롭, 아바타 스크립트 모두에서 별도의 호출 비용 없이 읽을 수 있습니다. 월드 스크립트에서는 입력을 덮어쓸 수도 있습니다.

## 입력을 읽는 대상 [#whose-input-you-read]

`CVRInput`은 항상 현재 컴퓨터에서 플레이하는 사람의 입력을 반환합니다. 프롭이나 아바타를 로드하고 스크립트 실행을 허용한 모든 클라이언트에서 각각 스크립트가 실행되므로, 각 스크립트 인스턴스는 소환한 플레이어나 착용자의 입력 대신 해당 클라이언트의 플레이어 입력을 읽습니다. 다음 조건으로 어느 스크립트 인스턴스가 입력에 반응할지 정합니다.

| 스크립트 위치 | 반응할 플레이어 | 검사 조건 |
| --- | --- | --- |
| 프롭 | 소환한 플레이어 | `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` |
| 아바타 | 착용자 | `CVR.Avatar.GetCurrentAvatar().GetWearer() == LocalPlayer.PlayerObject` |
| 월드 | 각 클라이언트의 로컬 플레이어 | 검사 불필요 |

다음 프롭 스크립트는 프롭을 소환한 플레이어의 트리거 클릭 횟수만 셉니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public int presses;

    void Update()
    {
        // Every client runs this prop script and reads its own player's input.
        // Count only the spawner's clicks.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        bool held = CVRInput.GetButtonDown(CVRButton.InteractRight);
        bool pressed = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
        if (pressed) presses++;
    }
}
```

## 버튼 대응표 [#which-button-is-which]

| 필드 및 버튼 | 데스크톱 | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | 마우스 왼쪽 버튼 (Interact) | 오른쪽 컨트롤러의 트리거 |
| `GripRight`, `CVRButton.GripRight` | 마우스 오른쪽 버튼 (Grab) | 오른쪽 컨트롤러의 그립 |
| `InteractLeft`, `GripLeft` | 마우스에 연결된 동작 없음 | 왼쪽 컨트롤러의 트리거와 그립 |
| `CVRButton.Jump` | Space | 컨트롤러에 지정된 점프 입력 |
| `CVRButton.Sprint` | Shift | 컨트롤러에 지정된 달리기 입력 |
| `Movement` | 이동 키 | 이동 스틱 |
| `Look` | 마우스 움직임 | 회전 스틱 |

데스크톱에서 상호작용과 그립 값은 `0` 또는 `1`이며, VR에서는 0부터 1까지의 아날로그 값입니다. 표의 데스크톱 열은 게임에 고정된 키보드와 마우스 바인딩을 나타내며 현재 게임 빌드에서는 변경할 수 없습니다. Keyboard Sprint Mode를 Always로 설정하면 달리기 입력이 항상 활성화되므로 Shift를 누르지 않아도 `CVRButton.Sprint`가 눌린 상태로 읽힐 수 있습니다. `CVRInput`으로는 메뉴가 열려 있는지나 텍스트를 입력 중인지 알 수 없습니다. 메뉴 조작용 클릭에 프롭이 반응하지 않도록 하는 방법은 [프롭 스크립팅 가이드](../prop-scripting.md)에 나와 있습니다.

## 입력 읽기 [#reading]

가장 최근 입력 프레임의 값이 전달되므로 `Update`와 그 이후 이벤트에서 최신 값을 읽을 수 있습니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class InputRead : WasmBehaviour
{
    void Update()
    {
        // Buttons (see the caveats below before you use the other helpers)
        bool sprinting    = CVRInput.GetButtonDown(CVRButton.Sprint);    // held now
        bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);    // held last input frame
        bool jumpPressed  = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);

        // Analog values
        Vector3 move  = CVRInput.Movement;
        Vector2 look  = CVRInput.Look;
        float trigger = CVRInput.InteractRight;   // 0..1
        float grip    = CVRInput.GripLeft;        // 0..1

        // Previous input frame
        Vector3 lastMove = CVRInput.LastMovement;
    }
}
```

| 현재 값 | 이전 입력 프레임 | 변화량 |
| --- | --- | --- |
| `Vector3 Movement` | `LastMovement` | `MovementDelta` |
| `Vector2 Look` | `LastLook` | `LookDelta` |
| `float InteractRight`, `float InteractLeft` | `LastInteractRight`, `LastInteractLeft` | `InteractRightDelta`, `InteractLeftDelta` |
| `float GripRight`, `float GripLeft` | `LastGripRight`, `LastGripLeft` | `GripRightDelta`, `GripLeftDelta` |

## 모듈 0.0.86의 주의 사항 [#caveats-in-module-0086]

CCK WASM 모듈 0.0.86의 버튼 검사 메서드와 변화량 값은 이름에서 예상할 수 있는 동작과 차이가 있습니다.

| 멤버 | 실제 반환값 |
| --- | --- |
| `bool GetButtonDown(CVRButton button)` | 처음 누른 프레임을 포함해 버튼을 누르고 있는 동안 `true` |
| `bool WasButtonDown(CVRButton button)` | 이전 입력 프레임에 버튼을 누르고 있었다면 `true` |
| `bool WasPressedThisFrame(CVRButton button)` | 현재 프레임에 버튼 상태가 바뀌면 `true` (버튼을 누르거나 뗄 때 모두 해당) |
| `bool WasReleasedThisFrame(CVRButton button)` | `WasPressedThisFrame`과 같은 값 |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` 등 변화량 | 이전 값에서 현재 값을 뺀 값으로, 일반적인 변화량과 부호가 반대입니다. |

버튼을 누르거나 떼는 시점을 감지하려면 현재와 이전의 버튼 상태를 비교합니다.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## 버튼 [#buttons]

```csharp
[Flags]
public enum CVRButton : ulong
{
    Jump          = 1ul << 0,
    Sprint        = 1ul << 1,
    InteractRight = 1ul << 2,
    InteractLeft  = 1ul << 3,
    GripRight     = 1ul << 4,
    GripLeft      = 1ul << 5,
}
```

## 입력 덮어쓰기 (월드 스크립트) [#overriding-world-scripts]

```csharp
public static void SetButton(CVRButton button, bool state);
public static void SetAllButtons(CVRButton buttons);
public static void SetMovement(Vector3 movement);
public static void SetLook(Vector2 look);
public static void SetInteractRight(float interact);
public static void SetInteractLeft(float interact);
public static void SetGripRight(float grip);
public static void SetGripLeft(float grip);
```

설정한 값은 해당 입력 프레임에서 플레이어의 실제 이동, 시점 조작, 점프, 달리기, 상호작용과 그립 입력을 대체합니다. 세 가지 조건을 충족해야 합니다. 월드 스크립트여야 하며 월드 내 비헤이비어 중 적어도 하나에 `OnInputReady`가 정의되어 있어야 하고, `OnInputReady` 안에서 값을 설정해야 합니다. 게임이 호출할 때마다 먼저 새 입력을 기록하고 호출 직후에만 스크립트가 설정한 값을 가져가기 때문입니다. 프롭과 아바타에서도 설정자 호출은 컴파일되지만 해당 스크립트 인스턴스의 값만 바뀌며 게임에는 반영되지 않습니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class AutoWalk : WasmBehaviour
{
    public bool active;

    void OnInputReady()
    {
        if (!active) return;
        CVRInput.SetMovement(Vector3.forward);
        CVRInput.SetButton(CVRButton.Jump, false);   // block jumping
    }
}
```

게임은 상호작용과 그립 버튼의 상태 변화로 버튼을 누르거나 떼는 동작을 처리합니다. 따라서 한 프레임 동안 버튼을 강제로 누른 상태로 만들고 다음 프레임에 떼면 클릭으로 처리됩니다.

## OnInputReady [#oninputready]

`void OnInputReady()`는 클라이언트에서 실행되는 모든 월드, 프롭, 아바타 스크립트 중 이 메서드를 정의한 활성 비헤이비어마다 입력 프레임당 한 번 호출됩니다. 이름과 달리 초기화 시 한 번만 호출되는 이벤트가 아닙니다. 게임의 입력 갱신 중에 실행되며 다른 이벤트와 같은 실행 시간 제한이 적용되므로([제한](../limits.md) 참조) 짧게 처리합니다.

## CVRInputStruct [#cvrinputstruct]

```csharp
public struct CVRInputStruct
{
    public CVRButton Buttons;
    public Vector3   Move;
    public Vector2   Look;
    public float     InteractRightValue;
    public float     InteractLeftValue;
    public float     GripRightValue;
    public float     GripLeftValue;
}
```

입력 프레임 하나의 데이터를 담는 구조체입니다. 일반적으로는 `CVRInput`의 속성으로 값을 읽습니다.

## 관련 문서 [#related]

[이벤트](../events.md)에는 `OnInputReady`를 비롯한 다른 이벤트가 정리되어 있습니다. 입력 대신 이동의 물리 동작을 바꾸려면 [LocalPlayer.CharacterController](character-controller.md)를 사용합니다. `UnityEngine.Input`은 월드 스크립트에서만 동작하며 자세한 내용은 [UnityEngine 바인딩 목록](unity-surface.md#input)에 나와 있습니다.
