---
title: "AI를 활용한 Lua 스크립트 작성"
description: "Claude, Gemini, ChatGPT 또는 로컬 모델이 실제 ChilloutVR Lua API 범위에서 작업하도록 하는 시스템 프롬프트, 모델용 참고 문서와 배포 전 점검 사항을 다룹니다."
tags: [lua, ai, workflow]
sourceHash: "08177fa872e5"
---

언어 모델은 일반적으로 표준 Lua 코드를 작성합니다. CVR API에 대한 정보가 부족하면 존재하지 않는 API를 지어내거나 `io.open`, `socket.http`, `os.execute` 같은 기능을 사용하려고 합니다. 이를 막으려면 아래의 제약 조건을 시스템 프롬프트에 붙여 넣고 모델에 참고 문서를 제공한 뒤, 배포 전에 각각의 API 호출을 [바인딩 목록](/lua/api/bindings/)과 대조합니다.

## 시스템 프롬프트 [#system-prompt]

아래 내용을 사용 중인 도구의 시스템 프롬프트에 추가합니다. Claude의 프로젝트, Gemini의 Gem, ChatGPT의 맞춤 지침, Ollama Modelfile의 `SYSTEM` 줄 등에 넣을 수 있습니다. 모델이 없는 기능을 대부분 지어내지 않게 하는 데 필요한 최소한의 정보입니다.

```text
You are helping write a Lua script for ChilloutVR (CVR). It runs in the CVR
client under a modified MoonSharp interpreter. Constraints you MUST respect:

1. The interpreter follows Lua 5.2. Only these standard libraries exist:
   basic functions (print, type, pairs, tostring, select, error, assert,
   ...), string, table, math, coroutine, bit32, metatables and os time
   functions (os.time, os.clock, os.date). There is NO io, NO os.execute,
   NO debug, NO load/loadstring/dofile and NO pcall/xpcall: errors cannot
   be caught. An error inside an event stops the script for good, and an
   error in top-level code skips the rest of the file. There are no // or
   bitwise operators; use math.floor and bit32.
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
5. Entry points are global functions defined at the top level of the
   file, with Unity names (Start, Update, FixedUpdate, LateUpdate,
   OnTriggerEnter, ...) and CVR events (OnPlayerJoined, OnPlayerLeft,
   OnLocalPlayerAvatarLoaded, OnRemotePlayerAvatarLoaded,
   OnInstanceConnected, OnSpawnableCreated, ...). Each call has a 1 second
   limit; never loop for long in one frame.
   A script that handles events with Unity arguments (collisions,
   triggers) must load UnityEngine = require("UnityEngine") first.
6. A script can read almost anything but can only change objects inside
   its own avatar, prop or world. Some calls only work for the content's
   owner (IsWornByMe / IsSpawnedByMe) or only in worlds. A denied call
   raises an error and stops the script, so check before calling.
7. Persistence is Storage.Public / Storage.Private (Get*/Set*/HasValue/Clear).
   There is no Save() call; the game saves automatically.
8. Reference documentation lives at https://cvr.wiki/lua. Read those pages
   before answering API questions.

When you are unsure whether a function exists, say so instead of inventing it.
```

## 모델용 참고 문서 [#pages-to-give-the-model]

모델에 다음 페이지를 직접 가져오도록 요청하거나 내용을 복사해서 대화에 붙여 넣습니다.

| 문서 | 모델에 제공하는 정보 |
| --- | --- |
| `/lua/api/bindings/`와 연결된 모듈별 페이지 | Lua에서 접근할 수 있는 모든 타입과 자주 쓰는 멤버를 `require()`로 불러오는 모듈별로 정리한 목록입니다. |
| `/lua/api/context-and-permissions/` | 스크립트에서 변경할 수 있는 대상과 실행 주체를 설명합니다. 이 정보가 없으면 모델이 런타임에 실패하여 스크립트를 중단시키는 호출을 작성합니다. |
| `/lua/api/globals/` | 실제 전역 항목의 이름을 확인할 수 있습니다. |
| `/lua/api/events/` | 이벤트 함수의 이름과 인수가 나와 있습니다. |
| `/lua/api/storage/` | 데이터 저장 방법을 알려 주어 모델이 `io.open`을 사용하지 않도록 합니다. |
| `/lua/security/` | 모델이 하드코딩한 비밀번호를 '암호화'하려고 할 때 문서 내용을 제공하면 도움이 됩니다. |
| `/lua/examples/`와 `/lua/recipes/` | 실제 구현 사례를 참고할 수 있습니다. |

사용하는 도구에서 웹에 접근할 수 있다면(Claude의 웹 페이지 가져오기, Gemini의 그라운딩, ChatGPT의 웹 검색) 학습 데이터에 의존하지 않고 위 URL의 문서를 직접 열어 확인하도록 요청합니다.

## 도구별 설정 [#tool-notes]

| 도구 | 설정 및 요청 방법 |
| --- | --- |
| Claude | 프로젝트 지침에 제약 조건을 추가합니다. 코드 작성 전에 참고 문서의 URL을 열고, 코드를 그렇게 작성한 이유가 명확하지 않은 경우에만 주석을 추가하도록 요청합니다. |
| Gemini | Gem에 제약 조건을 넣습니다. Gemini는 표준 Lua를 사용하는 방식으로 더 빠르게 되돌아가는 경향이 있으므로 대화가 길어지면 제약 조건을 다시 제시합니다. |
| ChatGPT | 맞춤 지침이나 프로젝트를 사용합니다. 추론 모델은 사용할 바인딩부터 나열하도록 요청하면 좋은 결과를 얻을 수 있습니다. |
| 로컬 모델 | Modelfile에는 제약 조건을 짧은 평서문으로 명확하게 적습니다. 소형 모델은 존재하지 않는 API를 만들어 내기 쉬우므로 먼저 계획을 세우고 그다음 코드를 작성하도록 두 단계로 요청하면 도움이 됩니다. |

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

모델에 사용할 모듈과 이벤트를 먼저 나열하고 확인을 기다리도록 요청하면, 실제 코드에 들어가기 전에 존재하지 않는 API를 대부분 걸러낼 수 있습니다.

## 흔한 실수 [#common-mistakes]

| 실수 | 실제 동작과 올바른 사용법 |
| --- | --- |
| `require("socket")`, `require("http")`, `require("CVR.Network")` | Lua에서는 네트워킹을 지원하지 않으므로 어느 모듈도 로드되지 않습니다. |
| `io.open`, `os.execute` | 사용할 수 없습니다. 데이터 저장에는 `Storage`를, 시간 확인에는 `UnityEngine.Time` 또는 `os.time()`을 사용합니다. |
| `pcall` / `xpcall` | 사용할 수 없습니다. `error`와 `assert`는 제공되지만 발생한 오류를 잡을 수 없으므로 스크립트가 중단됩니다. 호출하기 전에 `IsValid` 등으로 값을 검사합니다. |
| `debug.*`, `load`, `loadstring` | 사용할 수 없습니다. |
| 소문자로 잘못 표기했거나 존재하지 않는 전역 이름(`players`, `boundObjects`, `PublicBin`) | [전역 항목](/lua/api/globals/)에 실제 이름이 나와 있습니다. |
| 긴 반복문이나 코루틴으로 실행 시점 제어 | 이벤트 호출마다 1초의 제한 시간이 있으며 이를 초과하면 스크립트가 중단됩니다. 대신 `Update()`에서 `UnityEngine.Time.deltaTime`을 누적하여 시간을 잽니다. |
| Unity 또는 게임 오브젝트에 몽키 패치 적용 | 이런 오브젝트는 userdata이며 `setmetatable`은 테이블에서만 사용할 수 있습니다. |

## 배포 전 점검 [#checklist-before-you-ship]

1. 모든 `require(...)` 호출이 로드할 수 있는 여덟 가지 모듈 중 하나를 불러오는지 확인합니다.
2. 스크립트에서 쓰는 모든 타입이 바인딩 문서에 있는지 확인하고 거기에서 찾을 수 없는 멤버는 모두 게임에서 테스트합니다. 문서에는 자주 쓰는 멤버만 나열되어 있으며 모든 멤버를 다루지는 않습니다. 존재하지 않는 멤버를 사용하면 오류가 발생하며 Lua 콘솔에서 확인할 수 있습니다.
3. 최상위 코드에서는 선언과 이벤트 함수만 실행되도록 구성하고 모든 이벤트 함수를 그 위치에 전역 함수로 정의합니다.
4. 비밀 정보를 하드코딩하지 않습니다([보안](/lua/security/) 참고).
5. 소유자 전용 호출은 `IsWornByMe` 또는 `IsSpawnedByMe`로 소유 여부를 검사한 뒤에만 실행합니다.
6. 비공개 저장소의 데이터는 세션이 끝나도 유지되므로 원래 저장하려던 키에만 스크립트가 값을 쓰는지 확인합니다.

## 모델이 스크립트 작성에 어려움을 겪을 때 [#when-the-model-is-stuck]

바인딩 문서에서 정확한 타입과 멤버 이름을 찾아 모델에 제공합니다. 예를 들어 `UnityEngine.Camera`와 `fieldOfView`, 또는 `Player.TeleportPlayerTo`와 해당 메서드의 인수 목록을 알려 줍니다. 기능을 설명하는 것보다 실제 이름을 알려 주는 편이 모델에서 올바른 API를 사용하도록 유도하는 데 훨씬 효과적입니다.

스크립트를 작성하기 전에 게임에서 정상 동작 여부를 어떻게 확인할지 모델에 묻습니다. 이 방법으로도 해결되지 않으면 모델마다 취약한 부분이 다르므로 다른 모델을 사용합니다.

## 관련 문서 [#see-also]

[초기 설정](/lua/getting-started/), [API 레퍼런스](/lua/api/), [컨텍스트와 권한](/lua/api/context-and-permissions/), [보안 가이드](/lua/security/)에서 관련 설정과 사용 규칙을 확인할 수 있습니다.
