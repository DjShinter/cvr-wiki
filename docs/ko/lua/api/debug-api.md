---
title: "DebugAPI"
description: "전역 항목 DebugAPI와 RuntimeGizmos를 사용해 OnDrawRuntimeGizmos 이벤트에서 선, 화살표, 도형, 콜라이더, 메시, 텍스트를 그리는 방법입니다."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "384fd560a15c"
---

`DebugAPI.RuntimeGizmos`는 실행 중인 게임에 선, 구체, 텍스트 같은 디버그 도형을 그립니다. 레이캐스트가 어느 방향으로 진행되는지, 트리거가 얼마나 큰지, 어떤 대상을 선택했는지 등 스크립트의 동작을 눈으로 확인할 때 유용합니다. 그리기 메서드는 `OnDrawRuntimeGizmos()` 함수 안에서만 호출하며, 기즈모를 보려면 게임 설정에서 실험적 기즈모 기능을 켭니다.

## 기즈모 표시 조건 [#when-gizmos-are-drawn]

스크립트의 최상위에 전역 함수 `OnDrawRuntimeGizmos()`를 정의합니다. 컴포넌트가 활성화되어 있는 동안 게임은 기즈모를 그릴 때마다 이 함수를 호출하며, 다른 이벤트와 마찬가지로 실행 시간은 1초로 제한됩니다. 게임은 설정에서 실험적 기즈모 기능(기본값은 꺼짐)을 켜고 Lua 기즈모 유형(기본값은 켜짐)을 끄지 않은 플레이어에게만 기즈모를 그립니다. 그 밖의 플레이어에게는 기즈모가 전혀 보이지 않으므로 게임 진행에 필요한 동작이나 표시가 기즈모에 의존하지 않도록 구성합니다.

`Update` 등 지정된 콜백 함수 밖에서 그리기 메서드를 호출하면 `Invalid attempt to use RuntimeGizmos outside of the designated gizmos callback context.` 오류가 발생하고 스크립트가 중단됩니다.

## DebugAPI [#debugapi]

| 속성 | 설명 |
| --- | --- |
| `RuntimeGizmos` | 아래에 설명하는 기즈모 그리기 오브젝트 |

## RuntimeGizmos [#runtimegizmos]

### 속성 [#properties]

| 이름 | 설명 |
| --- | --- |
| `Color : Color` | 그리기 호출에서 색상 인수를 생략할 때 적용되는 기본 색상 |
| `Opacity : float` | 그리기 호출에서 불투명도 인수를 생략할 때 적용되는 기본 불투명도 |

### 메서드 [#methods]

각 메서드에는 오버로드가 두 개 더 있으며, 마지막 인수로 `Color`를 추가하거나 `Color`와 `opacity`를 함께 추가할 수 있습니다.

| 메서드 | 설명 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 직선 |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | `from`에서 `to`로 향하는 화살표 |
| `DrawSphere(Vector3 position, float radius)` | 구체 |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 직육면체 |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 원기둥 |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 원뿔 |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | 메시 |
| `DrawCollider(Collider collider)` | 콜라이더 하나의 형태 |
| `DrawColliders(Collider[] colliders)` | 여러 콜라이더의 형태 |
| `DrawText(Vector3 position, string text, float size)` | 텍스트 레이블 |

## 예제 [#example]

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
