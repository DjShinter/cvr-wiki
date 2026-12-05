---
title: "Lua 스크립팅"
description: "ChilloutVR은 CVRLuaClientBehaviour 컴포넌트로 아바타, 프롭, 월드에 연결한 Lua 스크립트를 수정된 MoonSharp 인터프리터에서 실행합니다."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR은 [Lua](https://lua.org/about.html)를 실행할 때 수정된 [MoonSharp](https://moonsharp.org) 인터프리터를 사용합니다. `CVRLuaClientBehaviour` 컴포넌트로 아바타, 프롭, 월드에 스크립트를 연결하면 해당 콘텐츠를 불러오는 모든 클라이언트가 스크립트를 실행합니다.

스크립트는 직접 선택해야 하는 Steam 브랜치인 public-scripting과 public-nightly를 이용하는 플레이어의 클라이언트에서만 실행됩니다. public-scripting은 안정 버전을 따라갑니다. 기본 public 브랜치에서는 Lua와 WASM 스크립트가 실행되지 않습니다.

## 스크립트로 할 수 있는 일

스크립트는 `Start`, `Update`, 충돌 등 Unity 방식의 이벤트와 플레이어 참가, 아바타 로드, 인스턴스 연결 상태 변경 등 CVR의 게임 이벤트를 받습니다. 전역 API(`PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`)를 사용할 수 있고, `Storage`로 데이터를 로컬에 저장할 수 있습니다. `require(...)`로 Unity 및 CCK 타입의 래퍼도 불러올 수 있습니다. 래퍼의 모든 멤버에는 [실행 환경과 권한](/lua/api/context-and-permissions/)에 설명된 네 가지 기준에 따른 접근 검사가 적용됩니다.

스크립트는 클라이언트에서만 실행됩니다. 각 플레이어의 클라이언트가 스크립트 사본을 따로 실행하며, 현재 게임 빌드에는 Lua 네트워크 모듈이 없습니다.

이름은 포르투갈어로 달을 뜻하는 *Lua*라고 씁니다. 약어가 아닙니다.

## 처음 읽을 페이지

| 페이지 | 내용 |
| --- | --- |
| [Lua 시작하기](/lua/getting-started/) | CCK 프로젝트에서 VSCode를 설정합니다. |
| [첫 스크립트 작성하기](/lua/hello-world/) | "Hello, world!"를 출력하는 프롭을 만들어 업로드합니다. |
| [API 레퍼런스](/lua/api/) | 전역 항목, 이벤트, 바인딩, 권한을 다룹니다. |
| [보안 가이드](/lua/security/) | 클라이언트 스크립트가 보호할 수 있는 범위를 설명합니다. |
| [AI로 스크립트 작성하기](/lua/ai-assisted-authoring/) | LLM이 실제로 지원되는 API만 사용하도록 안내합니다. |

## 예제와 레시피

[예제](/lua/examples/)에는 레이캐스트, 데이터 저장, 런타임 메시 생성 등을 다루는 완성된 스크립트가 있습니다. [레시피](/lua/recipes/)에는 자주 하는 작업에 쓸 수 있는 짧은 코드가 있습니다. 게임 버전별 API 변경 사항은 [변경 기록](/lua/changelog/)에서 확인하세요.
