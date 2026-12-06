---
title: "Lua 스크립팅"
description: "CVRLuaClientBehaviour로 아바타, 프롭, 월드에 연결한 Lua 스크립트는 ChilloutVR의 수정된 MoonSharp 인터프리터에서 실행됩니다."
tags: [lua, overview]
sourceHash: "9eb49572f3dd"
---

ChilloutVR은 [Lua](https://lua.org/about.html) 스크립트를 수정된 [MoonSharp](https://moonsharp.org) 인터프리터로 실행합니다. `CVRLuaClientBehaviour` 컴포넌트를 통해 스크립트를 아바타, 프롭, 월드에 연결할 수 있으며, 해당 콘텐츠를 로드하는 모든 클라이언트에서 스크립트가 실행됩니다.

스크립트가 실행되려면 Steam에서 public-scripting이나 public-nightly 브랜치를 별도로 선택해야 합니다. public-scripting은 안정 릴리스를 기반으로 하며, 기본 공개 브랜치에서는 Lua 스크립트도 WASM 스크립트도 실행되지 않습니다.

## 스크립트 기능과 실행 범위 [#what-a-script-can-do]

스크립트는 `Start`, `Update`, 충돌 같은 Unity 방식의 이벤트뿐 아니라 플레이어 참가, 아바타 로드, 인스턴스 연결 상태 변경 같은 CVR 게임 이벤트도 받습니다. 전역 API로는 `PlayerAPI`, `AvatarAPI`, `InstancesAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`가 제공되며, `Storage`를 사용하면 데이터를 로컬에 저장할 수 있습니다. `require(...)`로 불러오는 Unity와 CCK 타입의 래퍼는 멤버마다 [컨텍스트와 권한](/lua/api/context-and-permissions/)에 설명된 네 가지 기준에 따라 접근이 제한됩니다.

스크립트는 클라이언트에서만 실행되며 각 플레이어의 클라이언트가 스크립트 사본을 따로 실행합니다. 현재 게임 빌드에는 Lua 네트워크 모듈이 없습니다.

이름은 *Lua*로 표기하며, 약어가 아니라 포르투갈어로 달을 뜻하는 단어입니다.

## 입문 문서와 API 레퍼런스 [#start-here]

| 문서 | 주요 내용 |
| --- | --- |
| [Lua 개발 환경 설정](/lua/getting-started/) | CCK 프로젝트의 VSCode 설정 절차 |
| [첫 Lua 스크립트](/lua/hello-world/) | "Hello, world!"를 출력하는 프롭의 스크립트 작성과 업로드 |
| [API 레퍼런스](/lua/api/) | 전역 항목, 이벤트, 바인딩 및 권한 |
| [보안 가이드](/lua/security/) | 클라이언트 스크립트로 보호할 수 있는 범위와 한계 |
| [AI를 활용한 스크립트 작성](/lua/ai-assisted-authoring/) | LLM이 실제로 제공되는 API만 사용해 스크립트를 작성하도록 하는 방법 |

## 예제와 레시피 [#examples-and-recipes]

[예제](/lua/examples/)에는 레이캐스트, 데이터 저장, 런타임 메시 생성 등을 구현한 완성 스크립트가 있으며, [레시피](/lua/recipes/)에는 자주 하는 작업에 쓸 수 있는 짧은 코드 예제가 모여 있습니다. 게임 버전별 API 변경 사항은 [변경 기록](/lua/changelog/)에 정리되어 있습니다.
