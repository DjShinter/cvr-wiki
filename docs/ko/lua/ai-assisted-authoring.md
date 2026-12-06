---
title: "AI를 활용한 Lua 스크립트 작성"
description: "Claude, Gemini, ChatGPT, 로컬 모델이 실제 ChilloutVR Lua API만 사용하도록 시스템 프롬프트와 참고 문서를 제공하고 배포 전에 스크립트를 점검하는 방법입니다."
tags: [lua, ai, workflow]
sourceHash: "3f5853db64f6"
---

언어 모델은 기본적으로 표준 Lua로 코드를 작성하기 때문에 CVR API를 모르면 없는 API를 만들어 내거나 `io.open`, `socket.http`, `os.execute` 같은 기능을 가져다 씁니다. 아래 제약 조건을 시스템 프롬프트에 넣고 참고 문서를 모델에 제공한 뒤, 배포 전에 모든 호출을 [바인딩 목록](/lua/api/bindings/)과 대조하면 실제 API 범위에서 스크립트를 작성할 수 있습니다.

## 시스템 프롬프트 [#system-prompt]

도구에서 시스템 프롬프트를 설정하는 곳에 아래 내용을 붙여 넣습니다. Claude에서는 프로젝트 지침, Gemini에서는 Gem, ChatGPT에서는 맞춤 지침, Ollama에서는 Modelfile의 `SYSTEM` 줄에 넣습니다. 모델이 없는 기능을 만들어 내는 일을 대부분 막는 데 필요한 최소한의 정보만 담았습니다.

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

## 모델용 참고 문서 [#pages-to-give-the-model]

아래 페이지를 모델에 직접 열도록 요청하거나, 페이지 내용을 복사해 대화에 붙여 넣습니다.

| 문서 | 모델에 제공하는 정보 |
| --- | --- |
| `/lua/api/bindings/`와 여기서 연결되는 모듈별 문서 | Lua에서 접근할 수 있는 모든 타입을 `require()`로 불러오는 모듈별로 확인할 수 있습니다. |
| `/lua/api/context-and-permissions/` | 멤버에 접근할 때 어떤 규칙이 적용되는지 설명합니다. 모델에 이 문서를 주면 런타임에 예외가 발생하는 호출을 피할 수 있습니다. |
| `/lua/api/globals/` | 실제로 제공되는 전역 항목의 이름이 나와 있습니다. |
| `/lua/api/events/` | 이벤트 함수마다 이름과 전달되는 인수가 나와 있습니다. |
| `/lua/api/storage/` | 데이터 저장 방법을 알려 주면 모델이 `io.open`을 끌어다 쓰는 일을 막을 수 있습니다. |
| `/lua/security/` | 모델이 하드코딩한 비밀번호를 ‘암호화’하려고 하면 이 문서의 내용을 대화에 붙여 넣습니다. |
| `/lua/examples/`와 `/lua/recipes/` | 실제로 동작하는 예제에서 구현 방식을 확인할 수 있습니다. |

Claude의 웹 페이지 가져오기, Gemini의 그라운딩, ChatGPT의 웹 검색처럼 웹에 접근하는 기능이 있다면, 학습 데이터에만 의존하지 않도록 위 주소를 직접 열어 문서를 확인하라고 요청합니다.

## 도구별 설정 [#tool-notes]

| 도구 | 설정 및 요청 방법 |
| --- | --- |
| Claude | 제약 조건을 프로젝트 지침에 넣고, 코드 작성 전에 참고 문서의 주소를 열어 확인하도록 요청합니다. 코드를 그렇게 작성한 이유가 드러나지 않는 곳에만 주석을 달도록 합니다. |
| Gemini | 제약 조건은 Gem에 넣습니다. Gemini는 비교적 빨리 원래 쓰던 표준 Lua 방식으로 돌아가는 경향이 있으므로, 대화가 길어지면 제약 조건을 다시 제시합니다. |
| ChatGPT | 맞춤 지침이나 프로젝트를 사용합니다. 추론 모델에는 사용할 바인딩부터 나열하도록 요청하면 결과가 좋아집니다. |
| 로컬 모델 | Modelfile에는 조건을 짧고 명확한 평서문으로 적습니다. 소형 모델은 없는 API를 만들어 내기 쉬우므로, 계획을 먼저 세우고 코드는 그다음에 작성하도록 두 단계로 요청하면 도움이 됩니다. |

## 요청 템플릿 [#request-template]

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

모델에 사용할 모듈과 이벤트부터 나열한 뒤 확인을 기다리도록 요청하면, 존재하지 않는 API를 대부분 코드 작성 전에 걸러낼 수 있습니다.

## 흔한 실수 [#common-mistakes]

| 실수 | 실제 동작과 올바른 사용법 |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | ChilloutVR의 Lua는 네트워킹을 지원하지 않으므로 세 모듈 모두 로드할 수 없습니다. |
| `io.open`, `os.execute` | 두 기능 모두 제공되지 않으므로 데이터는 `Storage`에 저장하고, 시간은 `UnityEngine.Time` 또는 `os.time()`으로 확인합니다. |
| `pcall` / `error` | 오류 처리 라이브러리가 로드되지 않으므로 오류를 잡는 대신 호출 전에 `IsValid` 등으로 값의 유효성을 확인합니다. |
| `debug.*`, `load`, `loadstring` | 세 기능 모두 제공되지 않습니다. |
| 소문자로 잘못 표기한 전역 이름이나 존재하지 않는 전역 이름(`players`, `boundObjects`, `PublicBin`) | 정확한 이름은 [전역 항목](/lua/api/globals/)에 나와 있습니다. |
| 긴 코루틴으로 실행 시점 제어 | 스크립트는 이벤트에 따라 실행되므로 `Update()`에서 타이머를 관리하는 편이 적합합니다. |
| 바인딩된 타입에 몽키 패치 적용 | 래퍼로 감싼 Unity와 CVR 오브젝트는 userdata이므로, 여기에 `setmetatable`을 적용하면 실패합니다. |

## 배포 전 점검 [#checklist-before-you-ship]

1. 모든 `require(...)` 호출이 로드 가능한 여덟 개 모듈 중 하나를 불러오는지 확인합니다.
2. 모든 메서드 호출을 바인딩 레퍼런스에서 확인합니다. 스크립트와 바인딩 문서를 모델에 다시 제공한 뒤, 문서에서 찾지 못한 호출을 표시하도록 요청합니다.
3. 스크립트 최상위에는 선언과 이벤트 함수만 둡니다.
4. 비밀 정보를 코드에 하드코딩하지 않습니다. 자세한 내용은 [보안 가이드](/lua/security/)에 나와 있습니다.
5. 소유자 전용 API는 `IsWornByMe` 또는 `IsSpawnedByMe`로 소유 여부를 확인한 뒤에만 호출합니다.
6. 비공개 저장소의 데이터는 다음 세션에도 남으므로, 저장 대상으로 정한 키에만 스크립트가 값을 쓰는지 확인합니다.

## 모델이 스크립트 작성에 어려움을 겪습니까? [#when-the-model-is-stuck]

바인딩 문서에 나오는 `_LUAINSTANCE_ScriptedCamera` 같은 래퍼 클래스 이름을 모델에 알려 줍니다. 기능을 설명하는 것보다 실제 클래스 이름을 제시하는 편이 모델이 사용할 API를 정확히 짚는 데 더 도움이 됩니다.

코드를 작성하기 전에 게임 안에서 스크립트가 제대로 동작하는지 확인할 방법을 모델에 묻습니다. 그래도 진행이 어렵다면 모델마다 놓치는 부분이 다르므로 다른 모델을 사용합니다.

## 관련 문서 [#see-also]

Lua의 [초기 설정](/lua/getting-started/), [API 레퍼런스](/lua/api/), [컨텍스트와 권한](/lua/api/context-and-permissions/), [보안 가이드](/lua/security/)에서 작성에 필요한 설정과 API 사용 규칙을 확인할 수 있습니다.
