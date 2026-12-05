---
title: CVR 입력
description: "CVR.CVRInput으로 모든 스크립트에서 로컬 플레이어의 이동, 시점, 버튼 상태를 읽고, 월드 스크립트에서는 입력을 덮어쓸 수도 있습니다."
tags: [wasm, api, input]
source: "CVR.CVRInput (Assembly-CSharp.dll)"
sourceHash: "ad6a08bdee09"
---

`CVR.CVRInput`으로 로컬 플레이어의 이동, 시점, 상호작용, 그립, 버튼 입력을 읽을 수 있습니다. 이전 프레임 값과 변화량도 제공하며, 월드, 프롭, 아바타 스크립트에서 모두 읽을 수 있습니다. 월드 스크립트는 `Set*` 메서드로 입력을 덮어쓸 수도 있습니다. 변경한 값이 게임에 반영되려면 월드 VM에서 실행해야 하며 월드에 `OnInputReady`가 정의되어 있어야 합니다.

호스트는 입력 프레임마다 `CVRInputStruct`를 모듈 메모리에 복사합니다. 스크립트는 메모리에서 바로 값을 읽으므로 호스트 함수를 호출할 때 드는 비용이 없습니다.

## 동작 방식

게임의 `CVRInputModuleWasm`은 입력 관리자의 값으로 `CVRInputStruct`를 구성합니다. 매 프레임 `Update_Interaction`에서 구조체를 구성한 직후 `OnInputReady` 이벤트를 발생시킵니다. 각 `WasmVM`은 `CallOnInputReady`에서 이 이벤트를 처리합니다.

1. 초기화할 때 VM은 게스트 익스포트 `CVR_Input_GetInputPointer()`를 한 번 호출해 게스트가 입력 상태를 저장하는 위치를 찾습니다.
2. 입력 프레임마다 VM이 정상 동작 중이고 활성 비헤이비어가 있으면, 호스트는 기존 구조체를 현재 값 바로 뒤에 있는 이전 값 슬롯으로 옮기고 새 구조체를 씁니다.
3. VM의 비헤이비어에 `OnInputReady`가 정의되어 있으면 호스트는 활성 비헤이비어마다 `CVR_WasmBehaviour_OnInputReady`를 호출합니다.
4. 호출이 끝나면 호스트는 월드 VM(`ScriptContext.RunningInWorld`)에서만 구조체를 다시 읽어 `CVRInputModuleWasm.Instance.Input`에 대입합니다. 입력 모듈이 이 값을 입력 관리자에 쓰면 스크립트가 덮어쓴 입력이 플레이어 조작에 반영됩니다.

프롭과 아바타 VM은 3단계까지만 실행합니다. 따라서 스크립트가 쓴 값은 해당 VM의 메모리에만 남습니다. 입력은 계속 읽을 수 있습니다. 프롭에는 `UnityEngine.Input`이 바인딩되어 있지 않아 항상 `0`이나 `false`를 반환하므로, 프롭에서 클릭을 읽으려면 이 API를 사용하세요.

## 버튼 대응표

| 필드와 버튼 비트 | 데스크톱(기본 입력 바인딩) | VR |
| --- | --- | --- |
| `InteractRight`, `CVRButton.InteractRight` | 마우스 왼쪽 버튼(Interact 동작) | 오른쪽 컨트롤러 트리거 |
| `GripRight`, `CVRButton.GripRight` | 마우스 오른쪽 버튼(Grab 동작) | 오른쪽 컨트롤러 그립 |
| `InteractLeft`, `GripLeft` | 마우스 입력과 연결되지 않음 | 왼쪽 컨트롤러 트리거와 그립 |

데스크톱에서 이 매핑을 처리하는 타입은 `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`입니다. `Interact`와 `Grab`은 `DesktopControls`에서 각각 `<Mouse>/leftButton`과 `<Mouse>/rightButton`에 바인딩됩니다. 이 두 동작이 입력 관리자의 상호작용과 그립 필드를 채웁니다. 모두 `Assembly-CSharp.dll`에 있습니다. 데스크톱에서 입력값은 `0` 또는 `1`이며, VR에서는 아날로그 값입니다.

`CVRInput`에는 메뉴가 열려 있는지, 텍스트를 입력 중인지 알려 주는 상태가 없습니다. 메뉴에 포커스가 있을 때 게임이 상호작용과 그립 입력을 0으로 만드는지도 확인되지 않았습니다. 프롭에서 메뉴를 조작하는 클릭을 무시해야 한다면 [프롭 스크립팅 가이드](../prop-scripting.md#read-clicks-on-desktop-and-in-vr)를 참고하세요.

## 입력 읽기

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

가장 최근 입력 프레임의 값이므로 `Update`와 그 이후에 실행되는 이벤트에서 최신 값을 읽을 수 있습니다.

## 모듈 0.0.86에서 주의할 점

CCK WASM 모듈 0.0.86의 헬퍼는 이름에서 예상하는 것과 다르게 동작합니다. 실제 반환값은 다음과 같습니다.

| 멤버 | 실제 반환값 |
| --- | --- |
| `GetButtonDown(b)` | 버튼을 누르고 있는 모든 프레임에서 `true` |
| `WasButtonDown(b)` | 이전 입력 프레임에서 버튼을 누르고 있었다면 `true` |
| `WasPressedThisFrame(b)` | 이 프레임에 버튼을 눌렀거나 떼서 상태가 바뀌면 `true` |
| `WasReleasedThisFrame(b)` | `WasPressedThisFrame(b)`와 같은 값 |
| `MovementDelta`, `LookDelta`, `InteractRightDelta` 및 기타 변화량 | 이전 프레임 값에서 현재 프레임 값을 뺀 값으로, 일반적인 변화량과 부호가 반대입니다. |

버튼을 누르거나 뗀 순간을 감지하려면 두 프레임의 버튼 상태를 비교하세요.

```csharp
bool held     = CVRInput.GetButtonDown(CVRButton.InteractRight);
bool pressed  = held && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool released = !held && CVRInput.WasButtonDown(CVRButton.InteractRight);
```

## 버튼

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

게임에서 쓰는 `CVRButton`도 값이 같습니다.

## 입력 덮어쓰기(월드 스크립트)

```csharp
CVRInput.SetMovement(new Vector3(0f, 0f, 1f));
CVRInput.SetLook(new Vector2(0.2f, 0f));
CVRInput.SetInteractRight(1f);
CVRInput.SetGripLeft(0f);
CVRInput.SetButton(CVRButton.Jump, true);
CVRInput.SetAllButtons(CVRButton.Sprint | CVRButton.Jump);
```

설정자는 게스트 메모리에 있는 구조체에 값을 씁니다. 호스트는 이벤트를 전달한 뒤에만 구조체를 다시 읽습니다. 변경을 게임에 반영하려면 스크립트가 월드 VM에서 실행되어야 하고, 월드의 비헤이비어 중 적어도 하나에 `OnInputReady`가 정의되어 있어야 합니다.

값을 설정하는 코드도 `OnInputReady` 안에 넣으세요. 호스트가 이벤트를 전달하기 직전에 구조체를 새 입력으로 덮어쓰므로 `Update`에서 설정한 값은 다음 입력 프레임에 사라집니다.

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

입력 모듈은 상호작용과 그립 버튼의 상태가 바뀌는 순간을 감지합니다. 한 프레임에서 버튼을 켜고 다음 프레임에서 끄면 버튼을 눌렀다가 뗀 것으로 처리합니다.

## OnInputReady

`void OnInputReady()`는 초기화 이후에도 모든 VM에서 이 메서드를 정의한 비헤이비어마다 입력 프레임당 한 번씩 실행됩니다. 입력 갱신 중에 실행되고 다른 이벤트와 같은 호출당 연산 한도가 적용되므로 처리 코드를 짧게 유지하세요. [제한](../limits.md)을 참고하세요.

## CVRInputStruct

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

호스트는 이 구조체를 게스트 메모리에 복사하고 바로 뒤에 이전 프레임의 구조체를 둡니다. 평소에는 `CVRInput`의 속성으로 값을 읽으세요.

## 관련 문서

[이벤트](../events.md)에서는 `OnInputReady`와 이벤트 전달 방식을 설명합니다. 플레이어의 이동 물리를 바꾸려면 [LocalPlayer.CharacterController](character-controller.md)를 사용하세요. `UnityEngine.Input`이 월드 스크립트에만 바인딩되는 내용은 [바인딩 목록](bindings-surface.mdx)에서 확인할 수 있습니다.
