---
title: "DebugAPI"
description: "전역 항목 DebugAPI의 RuntimeGizmos로 OnDrawRuntimeGizmos 이벤트에서 선, 화살표, 도형, 콜라이더, 메시, 텍스트를 그리는 방법을 설명합니다."
tags: [lua, api, debug, gizmos]
source: "ABI_RC.API.RuntimeGizmosAPI (Assembly-CSharp.dll)"
sourceHash: "edc42c7f388d"
---

`DebugAPI.RuntimeGizmos`는 실행 중인 게임에 선, 구, 텍스트 같은 디버그 표시를 그립니다. 스크립트가 어떤 동작을 하는지 눈으로 확인할 때 사용하세요. 그리기 메서드는 `OnDrawRuntimeGizmos()` 함수 안에서만 호출하세요. 기즈모를 보려면 게임 설정에서 실험적 기즈모 기능을 켜고 Lua 기즈모 유형도 활성화하세요.

## 기즈모가 그려지는 조건

스크립트에 전역 함수 `OnDrawRuntimeGizmos()`를 정의하면 컴포넌트가 활성화되어 있는 동안 런타임 기즈모가 등록됩니다. 게임은 기즈모를 그릴 때마다 이 함수를 호출합니다. 기즈모는 플레이어가 실험적 기즈모 기능과 Lua 기즈모 유형을 모두 켰을 때만 그려집니다. 설정을 끈 플레이어에게는 기즈모가 보이지 않으므로 플레이에 필요한 표시는 기즈모에 의존하지 않도록 하세요.

`OnDrawRuntimeGizmos()` 밖에서 그리기 메서드를 호출하면 오류가 발생합니다.

## DebugAPI

| 속성 | 설명 |
| --- | --- |
| `RuntimeGizmos` | 아래에 설명하는 기즈모 그리기 오브젝트입니다. |

## RuntimeGizmos

### 속성

| 이름 | 설명 |
| --- | --- |
| `Color : Color` | 그리기 호출에 색상을 전달하지 않았을 때 사용하는 기본 색상입니다. |
| `Opacity : float` | 그리기 호출에 불투명도를 전달하지 않았을 때 사용하는 기본 불투명도입니다. |

### 메서드

각 메서드에는 오버로드가 두 개씩 있습니다. 마지막 인수로 `Color`를 받거나 `Color`와 `opacity`를 함께 받습니다.

| 메서드 | 설명 |
| --- | --- |
| `DrawLine(Vector3 from, Vector3 to, float thickness)` | 선을 그립니다. |
| `DrawArrow(Vector3 from, Vector3 to, float thickness)` | `from`에서 `to`로 향하는 화살표를 그립니다. |
| `DrawSphere(Vector3 position, float radius)` | 구를 그립니다. |
| `DrawCube(Vector3 position, Quaternion rotation, Vector3 size)` | 직육면체를 그립니다. |
| `DrawCylinder(Vector3 position, Quaternion rotation, float height, float radius)` | 원기둥을 그립니다. |
| `DrawCone(Vector3 position, Quaternion rotation, float height, float radius)` | 원뿔을 그립니다. |
| `DrawMesh(Mesh mesh, Vector3 position, Quaternion rotation, Vector3 scale)` | 메시를 그립니다. |
| `DrawCollider(Collider collider)` | 콜라이더 하나의 형태를 그립니다. |
| `DrawColliders(Collider[] colliders)` | 여러 콜라이더의 형태를 그립니다. |
| `DrawText(Vector3 position, string text, float size)` | 텍스트 레이블을 그립니다. |

## 예제

```lua
UnityEngine = require("UnityEngine")

function OnDrawRuntimeGizmos()
    local gizmos = DebugAPI.RuntimeGizmos
    local origin = transform.position
    gizmos.DrawArrow(origin, origin + transform.forward, 0.01, UnityEngine.Color.green)
    gizmos.DrawText(origin + UnityEngine.Vector3.up * 0.2, name, 0.05)
end
```
