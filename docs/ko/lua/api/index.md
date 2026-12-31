---
title: "Lua API 레퍼런스"
description: "ChilloutVR Lua API의 전역 항목, 이벤트, 게임 API, 저장소, 바인딩 및 권한 모델을 정리한 색인입니다."
tags: [lua, api]
sourceHash: "528b7858f4f3"
---

ChilloutVR Lua 스크립트에서 호출할 수 있는 모든 API의 레퍼런스입니다. 처음 시작하는 경우 [전역 항목](./globals)에서 `require` 없이 제공되는 항목을 먼저 확인한 뒤, [이벤트](./events)에서 게임이 스크립트의 어떤 함수를 호출하는지 살펴봅니다. API를 호출했을 때 오류와 함께 스크립트가 중단되면 대개 [컨텍스트와 권한](./context-and-permissions)에서 원인을 찾을 수 있습니다.

## 스크립트 기초 [#script-basics]

| 문서 | 주요 내용 |
| --- | --- |
| [전역 항목](./globals) | 모든 스크립트에 기본으로 제공되는 전역 항목, Bound Objects, 모듈, 표준 라이브러리 |
| [이벤트](./events) | Unity 및 게임 이벤트 함수, 시작 시 실행 순서, 실행 시간 제한, 오류 |
| [Lua 스크립트 컴포넌트](./lua-behaviour) | 전역 항목 `Script`와 다른 스크립트의 함수 호출 |
| [컨텍스트와 권한](./context-and-permissions) | 스크립트를 실행하는 플레이어, 변경할 수 있는 대상, 소유자 전용 호출, 접근 오류 |

## 게임 API [#game-apis]

| 문서 | 주요 내용 |
| --- | --- |
| [PlayerAPI](./player-api) | 플레이어, 핵심 파라미터, 이동 및 IK 제어 |
| [AvatarAPI](./avatar-api) | 아바타, 본, Animator 파라미터, 아바타 이미지 |
| [InstancesAPI](./instances-api) | 현재 인스턴스 |
| [SpawnableAPI](./spawnable-api) | 프롭 |
| [WorldAPI](./world-api) | 현재 월드 |
| [DebugAPI](./debug-api) | 런타임 기즈모 |
| [저장소](./storage) | 로컬 데이터 저장 |

## 바인딩 [#bindings]

| 문서 | 주요 내용 |
| --- | --- |
| [바인딩 목록](./bindings) | Lua에서 Unity 타입의 동작 방식, 게임 API 오브젝트, 컴포넌트 검색, `System`, `CVR`, `TextMeshPro` 모듈 |
| [UnityEngine 바인딩](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI`, `UnityEngine.UI` |
| [CCK 및 RCC 바인딩](./bindings-cck) | `CVR.CCK` 및 `RCC` |
