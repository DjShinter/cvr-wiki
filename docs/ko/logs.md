---
title: "게임 로그"
description: "ChilloutVR 로그의 저장 위치, 게임에서 로그를 여는 방법과 확인할 내용, CCK 빌드에 필요한 Unity 에디터 로그를 안내합니다."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

아바타가 차단된 상태로 표시되거나 월드가 로드되지 않거나 스크립트가 예상과 다르게 동작하면 게임 로그부터 확인하세요. ChilloutVR은 로그를 Unity의 표준 플레이어 로그인 `Player.log`에 기록합니다. 다른 사람에게 도움을 요청할 때도 보통 이 파일부터 확인합니다.

## 로그 저장 위치

게임은 Unity의 영구 데이터 경로에 `Player.log`를 저장합니다. ChilloutVR에서는 `ChilloutVR\ChilloutVR` 폴더가 이 경로에 해당하며, `AppData\LocalLow` 아래에 있습니다.

| 운영체제 | 폴더 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux (Proton 사용) | 게임이 설치된 Steam 라이브러리의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Windows에서는 탐색기 주소 표시줄이나 실행 창(Win+R)에 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR`를 붙여 넣으면 바로 열 수 있습니다.

게임을 실행할 때마다 새 `Player.log`가 만들어지고, 이전 로그는 `Player-prev.log`로 이름이 바뀝니다. 게임을 다시 시작하기 전에 로그를 복사해 두세요. 이미 한 번 다시 시작했다면 필요한 세션의 기록은 `Player-prev.log`에 있습니다. 두 번 다시 시작하면 그 기록이 사라집니다.

## 게임에서 로그 열기

메인 메뉴에서 Settings를 열고 Support 항목의 "Open Logs Folder"를 누르세요. Windows에서는 탐색기가 열리면서 `Player.log`가 선택됩니다. 아직 파일이 없다면 폴더만 열립니다. Proton에서는 이 버튼이 데스크톱의 파일 관리자 대신 Wine의 탐색기를 실행하므로, 위 표에 나온 경로를 직접 여는 편이 빠릅니다.

## 로그에 기록되는 내용

첫 몇 줄에는 게임 버전, 실행 중인 Steam 브랜치와 빌드 ID, 게임을 시작할 때 사용한 데이터 경로가 기록됩니다. 공개 브랜치와 public-nightly처럼 직접 선택해서 들어가는 브랜치의 동작이 다른 경우가 많으므로 문제를 제보할 때 이 정보를 함께 보내세요.

게임이 직접 기록한 줄에는 기록 시각과 로그를 남긴 메서드가 표시됩니다. 예를 들면 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`와 같습니다. Unity가 직접 기록한 줄에는 시각이 표시되지 않으며, 그 아래에 스택 트레이스가 몇 줄 이어지는 경우가 많습니다. 오류와 예외부터 살펴보세요. 파일에서 `Exception`이나 `Error`를 검색하면 빠르게 찾을 수 있습니다.

찾는 내용이 정해져 있다면 다음 문자열로 검색하세요.

| 검색어 | 확인할 수 있는 내용 |
| --- | --- |
| `[AssetFilter]` | 콘텐츠를 로드할 때 검사한 내용입니다. 아바타, 프롭, 월드의 필터링 시작 시점(`AF0000`), 걸린 시간(`AF0002`), 제거하지 못한 컴포넌트(`AF0004`), 오래된 콘텐츠의 셰이더를 가능한 범위에서 복구한 기록(`AF0010`)이 표시됩니다. |
| `[Lua]` | Lua 스크립트의 출력과 오류입니다. 스크립트가 붙어 있는 오브젝트의 경로와 스크립트 이름이 뒤에 이어집니다. |
| `threw` | 스크립트에서 호출한 WASM 호스트 함수가 예외를 발생시켰다는 뜻입니다. [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에서 이 로그를 읽는 방법을 확인할 수 있습니다. |

WASM 스크립트의 `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`와 Lua 스크립트의 `print` 출력은 모두 같은 파일에 기록됩니다. WASM 출력에는 별도 태그가 붙지 않으므로, 메시지 앞에 `[Door]`처럼 검색하기 쉬운 표시를 붙여 두세요.

## 로그 공유하기

로그는 일반 텍스트 파일입니다. 아무 텍스트 에디터에서나 열 수 있고, 버그 제보나 지원 요청 글에 파일 그대로 첨부할 수 있습니다. 사용자 이름, 로드한 월드와 콘텐츠의 ID, Windows 사용자 폴더 경로가 들어 있을 수 있으니 공개된 곳에 올리기 전에 내용을 훑어보세요.

## Unity 에디터 로그 (CCK 빌드) [#the-unity-editor-log-cck-builds]

CCK로 빌드하거나 업로드할 때 생긴 문제는 `Player.log`에 기록되지 않습니다. Unity의 Console에 표시되며, 다음 위치의 에디터 로그에도 남습니다.

| 운영체제 | 에디터 로그 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

플레이어 로그와 마찬가지로 Unity는 이전 세션의 로그를 같은 폴더에 `Editor-prev.log`로 보관합니다. 에디터가 비정상 종료되어 Console을 볼 수 없을 때도 에디터 로그에서 상세 내용을 확인할 수 있습니다.

## 관련 문서

Linux에서 자주 생기는 Proton 문제는 [Linux에서 ChilloutVR 사용하기](/linux/)를 참고하세요. 스크립트에 문제가 있다면 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에서 빌드부터 게임 실행까지 WASM 오류를 확인하는 방법을 볼 수 있습니다. Lua 스크립팅은 [Lua 문서](/lua/)에서 다룹니다.
