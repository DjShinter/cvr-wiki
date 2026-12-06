---
title: CVR 입력
description: "CVR.CVRInput은 모든 스크립트에 로컬 플레이어의 이동, 시점, 버튼 상태를 제공하며 월드 스크립트에는 입력을 덮어쓰는 기능도 제공합니다."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput`은 로컬 플레이어의 이동과 시점, 상호작용과 그립 입력, 버튼 상태를 제공합니다. 월드, 프롭, 아바타 스크립트에서 현재 입력뿐 아니라 이전 프레임의 값과 변화량도 읽을 수 있습니다. `Set*` 메서드로 덮어쓴 입력은 스크립트가 월드 VM에서 실행되고 월드에 `OnInputReady`가 정의되어 있을 때만 게임에 반영됩니다.

호스트가 입력 프레임마다 `CVRInputStruct`를 모듈 메모리에 복사하므로 스크립트는 호스트 함수를 호출하는 비용 없이 메모리에서 바로 값을 읽습니다.

## 동작 방식 [#how-it-works]

게임의 `CVRInputModuleWasm`은 입력 관리자에서 가져온 값으로 `CVRInputStruct`를 채웁니다. 매 프레임 `Update_Interaction`에서 이 작업을 마친 뒤 `OnInputReady`를 발생시키면 각 `WasmVM`은 `CallOnInputReady`에서 다음 순서로 이벤트를 처리합니다.

1. 초기화할 때 게스트 익스포트 `CVR_Input_GetInputPointer()`를 한 번 호출해 게스트 메모리에서 입력 상태를 보관하는 위치를 확인합니다.
2. 입력 프레임마다 VM이 비정상 종료 상태가 아니고 활성 비헤이비어가 있으면, 호스트는 기존 구조체를 바로 뒤의 이전 프레임 슬롯으로 옮긴 뒤 현재 프레임 슬롯에 새 구조체를 씁니다.
3. VM의 비헤이비어에 `OnInputReady`가 정의되어 있으면 호스트는 모든 활성 비헤이비어에 대해 `CVR_WasmBehaviour_OnInputReady`를 호출합니다.
4. 호출이 끝나면 호스트는 월드 VM(`ScriptContext.RunningInWorld`)에서만 구조체를 다시 읽어 `CVRInputModuleWasm.Instance.Input`에 대입합니다. 이어 입력 모듈이 이 값을 입력 관리자에 쓰면 플레이어 조작에 스크립트가 바꾼 입력값이 적용됩니다.

프롭과 아바타 VM에서도 입력을 읽을 수 있지만 3단계까지만 처리하므로, 스크립트에서 쓴 값은 VM 메모리에만 남고 게임에는 전달되지 않습니다. 프롭에는 `UnityEngine.Input` 바인딩이 전혀 없어 항상 `0`이나 `false`가 반환되므로 프롭 스크립트에서 클릭을 감지할 때는 이 API로 입력을 읽습니다.

## 버튼 대응표 [#which-button-is-which]

| 필드 및 버튼 비트 | 데스크톱 (기본 입력 바인딩) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | 마우스 왼쪽 버튼 (Interact 동작) | 오른쪽 컨트롤러의 트리거 |
| `GripRight`, `CVRButton.GripRight` | 마우스 오른쪽 버튼 (Grab 동작) | 오른쪽 컨트롤러의 그립 |
| `InteractLeft`, `GripLeft` | 마우스에 연결된 동작 없음 | 왼쪽 컨트롤러의 트리거와 그립 |

데스크톱에서는 `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`가 `Interact`와 `Grab` 동작의 값을 입력 관리자의 상호작용 필드와 그립 필드에 각각 전달합니다. `DesktopControls`에는 두 동작이 `<Mouse>/leftButton`과 `<Mouse>/rightButton`에 각각 바인딩되어 있으며, 관련 코드는 모두 `Assembly-CSharp.dll`에 있습니다. 데스크톱에서는 입력값이 `0` 또는 `1`이고 VR에서는 누르는 정도에 따라 달라지는 아날로그 값입니다.

`CVRInput`으로는 메뉴가 열려 있는지나 텍스트를 입력 중인지 알 수 없으며, 메뉴에 포커스가 있을 때 게임이 상호작용과 그립 입력을 0으로 처리하는지도 확인되지 않았습니다. 메뉴 조작에 쓰인 클릭을 프롭에서 무시하는 방법은 [프롭 스크립팅 가이드](../prop-scripting.md#read-clicks-on-desktop-and-in-vr)에 나와 있습니다.

## 입력 읽기 [#reading]

```csharp
// Buttons
// WasPressedThisFrame and WasReleasedThisFrame both fire on any change, see Caveats
bool jumpPressed = CVRInput.GetButtonDown(CVRButton.Jump) && !CVRInput.WasButtonDown(CVRButton.Jump);
bool sprinting = CVRInput.GetButtonDown(CVRButton.Sprint);     // held now
bool wasSprinting = CVRInput.WasButtonDown(CVRButton.Sprint);  // held last frame

// Analog
Vector3 move  = CVRInput.Movement;
Vector2 look  = CVRInput.Look;
float trigger = CVRInput.InteractRight;   // 0..1
float grip    = CVRInput.GripLeft;        // 0..1

// Previous frame and delta
Vector3 lastMove  = CVRInput.LastMovement;
Vector3 moveDelta = CVRInput.MovementDelta;
```

| 현재 프레임 | 이전 프레임 | 변화량 |
| --- | --- | --- |
| `Movement` (`Vector3`) | `LastMovement` | `MovementDelta` |
| `Look` (`Vector2`) | `LastLook` | `LookDelta` |
| `InteractRight` / `InteractLeft` (`float`) | `LastInteractRight` / `LastInteractLeft` | `InteractRightDelta` / `InteractLeftDelta` |
| `GripRight` / `GripLeft` (`float`) | `LastGripRight` / `LastGripLeft` | `GripRightDelta` / `GripLeftDelta` |

각 값은 가장 최근 입력 프레임에서 가져오므로 `Update`나 이후에 실행되는 이벤트에서 읽어도 최신 입력 상태를 얻습니다.

## 모듈 0.0.86의 입력 헬퍼 동작 [#caveats-in-module-0086]

CCK WASM 모듈 0.0.86에는 이름에서 예상하는 동작과 실제 반환값이 다른 입력 헬퍼가 있습니다.

| 멤버 | 실제 반환값 |
| --- | --- |
| `GetButtonDown(b)` | 버튼을 처음 누른 프레임부터 누르고 있는 동안 계속 `true` |
| `WasButtonDown(b)` | 이전 입력 프레임에 버튼이 눌린 상태였다면 `true` |
| `WasPressedThisFrame(b)` | 현재 프레임에서 버튼을 누르거나 떼어 눌림 상태가 바뀌면 `true` |
| `WasReleasedThisFrame(b)` | 버튼을 눌렀는지 뗐는지와 관계없이 `WasPressedThisFrame(b)`와 같은 값 |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` 등 변화량 | 이전 프레임 값에서 현재 값을 빼므로 일반적인 변화량과 부호가 반대입니다. |

버튼을 누른 프레임과 뗀 프레임을 구별하려면 이전 프레임과 현재 프레임의 눌림 상태를 비교합니다.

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

게임 내부의 `CVRButton`에도 버튼별로 동일한 값이 할당됩니다.

## 입력 덮어쓰기(월드 스크립트) [#overriding-world-scripts]

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

설정자는 게스트 메모리의 구조체에 값을 쓰며, 호스트는 이벤트를 전달한 뒤에만 구조체를 다시 읽습니다. 따라서 덮어쓴 입력이 게임에 반영되려면 스크립트가 월드 VM에서 실행되고 월드의 비헤이비어 중 적어도 하나에 `OnInputReady`가 정의되어 있어야 합니다.

값을 덮어쓰는 코드도 `OnInputReady` 안에 둡니다. 호스트가 이벤트를 전달할 때마다 먼저 구조체를 새 입력으로 채우므로 `Update`에서 설정한 값은 다음 입력 프레임에 사라집니다.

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

입력 모듈은 상호작용과 그립 입력의 상태가 바뀌는 순간을 보고 버튼을 눌렀는지 뗐는지 판단합니다. 따라서 한 프레임에 버튼을 누른 상태로 설정하고 다음 프레임에 해제하면 버튼을 한 번 눌렀다가 뗀 것으로 처리합니다.

## OnInputReady [#oninputready]

`void OnInputReady()`는 이름과 달리 초기화할 때 한 번만 호출되는 이벤트가 아닙니다. 어느 VM에서든 이 메서드를 정의한 비헤이비어마다 입력 프레임당 한 번씩 호출됩니다. 입력 갱신 도중에 실행되는 데다 다른 이벤트와 같은 호출당 연산 한도가 적용되므로 처리 코드는 짧게 작성합니다. 연산 한도는 [제한](../limits.md)에 나와 있습니다.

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

위 코드는 호스트가 게스트 메모리에 복사하는 구조체의 레이아웃입니다. 메모리에서 이 구조체 바로 뒤에 이전 프레임의 복사본이 있으며, 일반적으로 입력값은 구조체에 직접 접근하지 않고 `CVRInput`의 속성으로 읽습니다.

## 관련 문서 [#related]

[이벤트](../events.md)에는 `OnInputReady`가 언제 어떻게 전달되는지 나와 있습니다. 입력값을 덮어쓰는 대신 플레이어 이동에 적용되는 물리 동작을 바꾸려면 [LocalPlayer.CharacterController](character-controller.md)를 사용합니다. `UnityEngine.Input`이 월드 스크립트에만 바인딩되는 점은 [바인딩 목록](bindings-surface.mdx)에서 확인할 수 있습니다.
