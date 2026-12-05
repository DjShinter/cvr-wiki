---
title: "AI로 Lua 스크립트 작성하기"
description: "Claude, Gemini, ChatGPT 또는 로컬 모델이 실제 ChilloutVR Lua API만 사용하도록 시스템 프롬프트와 참고 문서를 제공하고, 배포 전에 스크립트를 점검하는 방법을 소개합니다."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

언어 모델은 기본적으로 표준 Lua 코드를 작성합니다. CVR API를 모르면 없는 API를 지어내거나 `io.open`, `socket.http`, `os.execute` 같은 기능을 쓰기도 합니다. 아래의 제약 조건을 시스템 프롬프트에 넣고 모델에 참고 문서를 제공하세요. 배포 전에는 모든 호출을 [바인딩 목록](/lua/api/bindings/)과 대조하세요.

## 시스템 프롬프트

아래 블록을 사용하는 도구의 시스템 프롬프트에 넣으세요. Claude에서는 프로젝트 지침, Gemini에서는 Gem, ChatGPT에서는 맞춤 지침, Ollama에서는 Modelfile의 `SYSTEM` 줄에 넣으면 됩니다. 모델이 없는 기능을 지어내는 일을 대부분 막을 수 있도록 꼭 필요한 조건만 담았습니다.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. Only these standard libraries exist: basic functions (print, type, pairs,
   tostring, select, ...), string, table, math, coroutine, bit32, metatables
   and os time functions (os.time, os.clock, os.date). There is NO io, NO
   os.execute, NO debug, NO load/loadstring/dofile, NO pcall/xpcall/error.
2. require() only loads these modules: "System", "UnityEngine",
   "UnityEngine.AI", "UnityEngine.UI", "CVR", "CVR.CCK", "TextMeshPro", "RCC".
   Anything else returns nil.
3. Globals that exist without require: PlayerAPI, AvatarAPI, InstancesAPI,
   SpawnableAPI, WorldAPI, DebugAPI, Storage, BoundObjects, Script,
   gameObject, transform, name, Hash, IsValid, cast, typeof, RunningOnClient,
   RunningOnServer, RunningInAvatar, RunningInProp, RunningInWorld,
   IsWornByMe (avatars only), IsSpawnedByMe (props only).
4. The script is client-side. Every player runs their own copy. There is no
   Lua networking API; do not invent one.
5. Entry points are global functions with Unity names (Start, Update,
   FixedUpdate, LateUpdate, OnTriggerEnter, ...) and CVR events
   (OnPlayerJoined, OnPlayerLeft, OnLocalPlayerAvatarLoaded,
   OnRemotePlayerAvatarLoaded, OnInstanceConnected, OnSpawnableCreated, ...).
6. Every wrapped member is gated by Environment x Object x Owner x Scope.
   Writes usually require the target to be inside the script's own content.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## 모델에 제공할 문서

모델에 아래 페이지를 열어 보라고 요청하거나 페이지 내용을 대화에 직접 붙여 넣으세요.

| 페이지 | 모델이 참고할 내용 |
| --- | --- |
| `/lua/api/bindings/` 및 연결된 모듈 페이지 | Lua에서 사용할 수 있는 모든 타입을 `require()`로 불러오는 모듈별로 정리합니다. |
| `/lua/api/context-and-permissions/` | 접근 규칙을 설명합니다. 이 규칙을 모르면 모델이 런타임에 예외가 발생하는 호출을 작성합니다. |
| `/lua/api/globals/` | 실제로 사용할 수 있는 전역 항목 이름을 확인할 수 있습니다. |
| `/lua/api/events/` | 이벤트 함수의 이름과 인수를 확인할 수 있습니다. |
| `/lua/api/storage/` | 데이터를 저장하는 방법을 설명합니다. 이 문서를 주면 모델이 `io.open`을 쓰는 일을 막을 수 있습니다. |
| `/lua/security/` | 모델이 하드코딩한 비밀번호를 ‘암호화’하려 할 때 제공하세요. |
| `/lua/examples/` and `/lua/recipes/` | 실제로 동작하는 예제와 활용 방법을 볼 수 있습니다. |

도구가 웹 문서를 열 수 있다면(예를 들어 Claude의 웹 가져오기, Gemini의 그라운딩, ChatGPT의 웹 검색) 모델에 학습한 내용에만 의존하지 말고 위 주소를 직접 열어 보라고 하세요.

## 도구별 설정

| 도구 | 사용 방법 |
| --- | --- |
| Claude | 제약 조건을 프로젝트 지침에 넣으세요. 코드를 작성하기 전에 참고 문서를 열고, 이유가 코드만으로 드러나지 않는 곳에만 주석을 달라고 요청하세요. |
| Gemini | 제약 조건을 Gem에 넣으세요. Gemini는 표준 Lua로 더 빨리 돌아가는 경향이 있으므로 대화가 길어지면 제약 조건을 다시 알려 주세요. |
| ChatGPT | 맞춤 지침이나 프로젝트를 사용하세요. 추론 모델에는 먼저 사용할 바인딩을 나열해 달라고 하면 결과가 좋아집니다. |
| 로컬 모델 | Modelfile에는 조건을 짧고 단정한 문장으로 적으세요. 소형 모델은 API를 지어내기 쉬우므로 먼저 계획을 세우고 그다음에 코드를 작성하도록 나눠 요청하세요. |

## 요청 양식

```text
Goal: <one sentence, for example "a button that teleports the local player to a spot when clicked">

Required behaviour:
- <bullet 1>
- <bullet 2>

Constraints:
- Runs as a CVRLuaClientBehaviour on a <world | avatar | prop>.
- Uses only the bindings listed on /lua/api/bindings/.

Output:
- One Lua file.

Before writing, list the modules you will require() and the events you will
define, and wait for me to confirm.
```

모델에 사용할 모듈과 이벤트부터 나열하고 확인을 기다리라고 하면, 존재하지 않는 API가 코드에 들어가기 전에 대부분 걸러낼 수 있습니다.

## 자주 하는 실수

| 실수 | 실제 동작과 사용 방법 |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Lua에서 네트워킹을 지원하지 않으므로 어느 모듈도 로드되지 않습니다. |
| `io.open`, `os.execute` | 사용할 수 없습니다. 데이터는 `Storage`에 저장하고, 시간은 `UnityEngine.Time` 또는 `os.time()`으로 확인하세요. |
| `pcall` / `error` | 오류 처리 라이브러리는 로드되지 않습니다. 호출하기 전에 `IsValid` 등으로 값이 유효한지 확인하세요. |
| `debug.*`, `load`, `loadstring` | 사용할 수 없습니다. |
| 소문자로 잘못 쓰거나 지어낸 전역 항목(`players`, `boundObjects`, `PublicBin`) | 실제 이름은 [전역 항목](/lua/api/globals/)에 나와 있습니다. |
| 타이밍을 맞추기 위해 코루틴을 길게 실행 | 스크립트는 이벤트 중심으로 동작하므로 `Update()`에서 타이머를 관리하는 편이 좋습니다. |
| 바인딩된 타입을 몽키 패치로 수정 | 래퍼로 감싼 Unity 및 CVR 오브젝트는 userdata이므로 `setmetatable`을 호출하면 실패합니다. |

## 배포 전 점검

1. 모든 `require(...)` 호출은 로드할 수 있는 모듈 여덟 개 중 하나를 사용합니다.
2. 모든 메서드 호출을 바인딩 레퍼런스에서 확인할 수 있어야 합니다. 모델에 스크립트와 바인딩 페이지를 다시 제공하고, 문서에서 찾을 수 없는 호출을 표시해 달라고 하세요.
3. 최상위 수준에는 선언과 이벤트 함수만 둡니다.
4. 비밀번호나 키 같은 비밀 정보를 하드코딩하지 않습니다. [보안](/lua/security/)을 참고하세요.
5. 소유자만 실행할 수 있는 호출은 `IsWornByMe` 또는 `IsSpawnedByMe`로 확인한 뒤 실행합니다.
6. 비공개 저장소의 데이터는 세션이 끝난 뒤에도 남으므로, 스크립트는 의도한 저장소 키에만 값을 씁니다.

## 모델이 막힐 때

래퍼 클래스 이름을 알려 주세요. 바인딩 페이지에는 `_LUAINSTANCE_ScriptedCamera` 같은 클래스 이름이 나옵니다. 동작만 설명하는 것보다 실제 이름을 알려 주면 모델이 어떤 API를 써야 할지 더 정확히 파악합니다.

코드를 작성하기 전에 게임에서 스크립트가 작동하는지 어떻게 확인할 수 있는지 물어보세요. 그래도 진전이 없으면 다른 모델을 써 보세요. 모델마다 놓치는 부분이 다릅니다.

## 함께 보기

[시작하기](/lua/getting-started/), [API 레퍼런스](/lua/api/), [실행 환경과 권한](/lua/api/context-and-permissions/), [보안 가이드](/lua/security/)를 참고하세요.
