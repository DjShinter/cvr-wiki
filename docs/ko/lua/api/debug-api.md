---
title: "DebugAPI"
description: "전역 항목 DebugAPI의 RuntimeGizmos로 OnDrawRuntimeGizmos 이벤트에서 선과 화살표, 도형, 콜라이더, 메시, 텍스트를 표시하는 방법입니다."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos`는 실행 중인 게임에 선, 구체, 텍스트 같은 디버그 표시를 그려 스크립트의 동작을 눈으로 확인할 수 있게 합니다. 그리기 메서드는 `OnDrawRuntimeGizmos()` 함수 안에서만 호출하며, 화면에서 기즈모를 보려면 게임 설정에서 실험적 기즈모 기능과 Lua 기즈모 유형을 모두 켜야 합니다.

## 기즈모 표시 조건 [#when-gizmos-are-drawn]

전역 함수 `OnDrawRuntimeGizmos()`를 정의하면 Lua 스크립트 컴포넌트가 활성화되어 있는 동안 런타임 기즈모를 등록합니다. 게임은 플레이어가 설정에서 실험적 기즈모 기능과 Lua 기즈모 유형을 모두 켰을 때만 기즈모를 그리며, 그릴 때마다 이 함수를 호출합니다. 두 설정 중 하나라도 꺼져 있으면 플레이어에게 기즈모가 보이지 않으므로, 게임 진행에 필요한 동작이나 표시는 기즈모에 의존하지 않도록 구성합니다.

그리기 메서드를 `OnDrawRuntimeGizmos()` 함수 밖에서 호출하면 오류가 발생합니다.

## DebugAPI [#debugapi]

| 속성 | 설명 |
| --- | --- |
| `RuntimeGizmos` | 아래 속성과 메서드를 제공하는 기즈모 그리기 오브젝트 |

## RuntimeGizmos [#runtimegizmos]

### 속성 [#properties]

| 이름 | 설명 |
| --- | --- |
| `Color : Color` | 그리기 메서드를 호출할 때 색상 인수를 생략하면 적용되는 기본 색상 |
| `Opacity : float` | 그리기 메서드를 호출할 때 불투명도 인수를 생략하면 적용되는 기본 불투명도 |

### 메서드 [#methods]

각 메서드에는 기본 시그니처 외에 오버로드가 두 개씩 있으며, 끝에 `Color`만 추가하거나 `Color`와 `opacity`를 함께 추가해 호출할 수 있습니다.

| 메서드 | 설명 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 직선 |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | `from`에서 `to`로 향하는 화살표 |
| `DrawSphere(Vector3 position, float radius)` | 구체 |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 직육면체 |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 원기둥 |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 원뿔 |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | 메시 |
| `DrawCollider(Collider collider)` | 콜라이더 한 개의 형태 |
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
