---
title: "Lua API 레퍼런스"
description: "ChilloutVR Lua API의 전역 항목, 이벤트, 게임 API, 저장소, 바인딩, 권한 모델을 한곳에서 찾아볼 수 있습니다."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

ChilloutVR Lua 스크립트에서 호출할 수 있는 API를 모두 정리했습니다. Lua 스크립팅을 처음 시작하는 경우 [전역 항목](./globals)에서 `require` 없이 쓸 수 있는 항목을 먼저 확인한 뒤, [이벤트](./events)에서 ChilloutVR이 어떤 함수를 호출하는지 살펴봅니다. API 호출에서 예외가 발생했는데 이유가 분명하지 않다면, 대개 [컨텍스트와 권한](./context-and-permissions)에서 원인을 찾을 수 있습니다.

## 스크립트 기초 [#script-basics]

| 문서 | 주요 내용 |
| --- | --- |
| [전역 항목](./globals) | 미리 등록되는 전역 항목, 모듈, 헬퍼 함수 |
| [이벤트](./events) | Unity 이벤트와 ChilloutVR 게임 이벤트를 처리하는 함수 |
| [Lua 스크립트 컴포넌트](./lua-behaviour) | 전역 항목 `Script`와 다른 스크립트의 함수 호출 방법 |
| [컨텍스트와 권한](./context-and-permissions) | 래퍼가 제공하는 모든 멤버에 적용하는 네 가지 접근 검사 기준 |

## 게임 API [#game-apis]

| 문서 | 주요 내용 |
| --- | --- |
| [PlayerAPI](./player-api) | 플레이어, 핵심 파라미터, 이동 및 IK 제어 |
| [AvatarAPI](./avatar-api) | 아바타, 본, Animator 파라미터, 아바타 이미지 |
| [InstancesAPI](./instances-api) | 현재 인스턴스 정보 |
| [SpawnableAPI](./spawnable-api) | 프롭 |
| [WorldAPI](./world-api) | 현재 월드 정보 |
| [DebugAPI](./debug-api) | 런타임 기즈모 그리기 |
| [저장소](./storage) | 로컬 데이터 저장 |

## 바인딩 [#bindings]

| 문서 | 주요 내용 |
| --- | --- |
| [바인딩 목록](./bindings) | 래퍼의 동작 방식, `_CVRSpecial`, `System`, `CVR`, `TextMeshPro`, 컴포넌트 헬퍼 |
| [UnityEngine 바인딩](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI`, `UnityEngine.UI` |
| [CCK 및 RCC 바인딩](./bindings-cck) | `CVR.CCK`와 `RCC` |
