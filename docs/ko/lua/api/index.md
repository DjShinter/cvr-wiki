---
title: "Lua API 레퍼런스"
description: "ChilloutVR Lua API의 전역 항목, 이벤트, 게임 API, 저장소, 바인딩, 권한 모델을 안내합니다."
tags: [lua, api]
sourceHash: "a82eeb5ff4b9"
---

ChilloutVR Lua 스크립트에서 사용할 수 있는 API를 정리한 문서입니다. 처음이라면 [전역 항목](./globals)에서 `require` 없이 사용할 수 있는 항목을 먼저 확인하고, [이벤트](./events)에서 ChilloutVR이 스크립트의 어떤 함수를 호출하는지 살펴보세요. 호출 중 예외가 발생했다면 [실행 환경과 권한](./context-and-permissions)에서 원인을 찾아보세요.

## 스크립트 기초

| 페이지 | 내용 |
| --- | --- |
| [전역 항목](./globals) | 미리 등록된 전역 항목, 모듈, 헬퍼 함수입니다. |
| [이벤트](./events) | Unity와 ChilloutVR의 이벤트 함수입니다. |
| [Lua Behaviour](./lua-behaviour) | 전역 항목 `Script`와 다른 스크립트를 호출하는 방법입니다. |
| [실행 환경과 권한](./context-and-permissions) | 래퍼가 모든 멤버에 적용하는 네 가지 접근 검사 기준입니다. |

## 게임 API

| 페이지 | 내용 |
| --- | --- |
| [PlayerAPI](./player-api) | 플레이어, 핵심 파라미터, 이동, IK 제어를 다룹니다. |
| [AvatarAPI](./avatar-api) | 아바타, 본, Animator 파라미터, 아바타 이미지를 다룹니다. |
| [InstancesAPI](./instances-api) | 현재 인스턴스의 정보를 제공합니다. |
| [SpawnableAPI](./spawnable-api) | 프롭을 다룹니다. |
| [WorldAPI](./world-api) | 현재 월드의 정보를 제공합니다. |
| [DebugAPI](./debug-api) | 런타임 기즈모를 그립니다. |
| [저장소](./storage) | 데이터를 로컬에 보존합니다. |

## 바인딩

| 페이지 | 내용 |
| --- | --- |
| [바인딩 목록](./bindings) | 래퍼의 동작 방식과 `_CVRSpecial`, `System`, `CVR`, `TextMeshPro`, 컴포넌트 헬퍼를 다룹니다. |
| [UnityEngine 바인딩](./bindings-unityengine) | `UnityEngine`, `UnityEngine.AI`, `UnityEngine.UI`를 다룹니다. |
| [CCK 및 RCC 바인딩](./bindings-cck) | `CVR.CCK`와 `RCC`를 다룹니다. |
