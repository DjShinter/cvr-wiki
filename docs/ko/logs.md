---
title: "게임 로그"
description: "ChilloutVR의 게임 로그가 어디에 저장되는지, 게임에서 로그를 어떻게 열고 어떤 내용을 살펴봐야 하는지 설명하며, CCK 빌드 문제를 확인할 때 보는 Unity 에디터 로그도 다룹니다."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "b2193578d8d3"
---

아바타가 차단된 상태로 표시되거나 월드가 로드되지 않거나 스크립트가 예상과 다르게 동작할 때는 대개 게임 로그에서 문제의 단서를 찾을 수 있습니다. ChilloutVR은 게임 로그를 모두 Unity 표준 플레이어 로그 파일인 `Player.log`에 남기며, 문제 해결을 도와주는 사람도 이 파일부터 요청합니다.

## 로그 저장 위치 [#where-the-log-is]

ChilloutVR은 Unity의 영구 데이터 경로에 `Player.log`를 저장하며, 이때 사용하는 `ChilloutVR\ChilloutVR` 폴더는 `AppData\LocalLow` 아래에 있습니다.

| 운영체제 | 폴더 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux (Proton 사용) | ChilloutVR이 설치된 Steam 라이브러리 아래의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Windows에서는 파일 탐색기의 주소 표시줄이나 실행 창(Win+R)에 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR`를 붙여 넣어 로그 폴더를 바로 열 수 있습니다.

게임을 시작할 때마다 새 `Player.log`가 생기고 기존 파일 이름은 `Player-prev.log`로 바뀌므로, 게임을 다시 시작하기 전에 로그를 복사해 둡니다. 이미 한 번 다시 시작했다면 필요한 세션의 로그가 `Player-prev.log`에 남아 있지만, 한 번 더 시작하면 그 기록은 사라집니다.

## 게임 메뉴에서 로그 폴더 열기 [#opening-it-from-the-game]

메인 메뉴에서 Settings를 열어 Support를 선택한 뒤 Open Logs Folder를 누릅니다. Windows에서는 파일 탐색기가 `Player.log`를 선택한 상태로 열리며, 파일이 아직 없으면 폴더만 열립니다. Proton에서는 이 버튼을 누르면 데스크톱의 파일 관리자 대신 Wine에 포함된 파일 탐색기가 열리므로, 위 표에 나온 폴더를 직접 여는 편이 빠릅니다.

## 로그의 주요 항목 [#what-is-in-it]

로그의 첫 몇 줄에는 게임 버전과 실행 중인 Steam 브랜치, 빌드 ID, 게임을 시작할 때 사용한 데이터 경로가 나옵니다. 공개 브랜치인지, public-nightly처럼 별도로 선택하는 브랜치인지에 따라 게임 동작이 달라지는 경우가 많으므로, 문제를 제보할 때는 이 정보를 함께 보냅니다.

게임 자체 로거가 남긴 줄에는 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`처럼 기록 시각과 로그를 남긴 메서드가 표시됩니다. Unity가 직접 남긴 줄에는 시각이 없으며, 뒤에 스택 트레이스가 몇 줄 이어지는 경우가 많습니다. 가장 먼저 살펴볼 항목은 오류와 예외로, 파일에서 `Exception`이나 `Error`를 검색하면 해당 줄을 빠르게 찾을 수 있습니다.

특정 기록을 찾을 때는 다음과 같은 문자열을 검색하면 빠릅니다.

| 검색어 | 해당 로그의 내용 |
| --- | --- |
| `[AssetFilter]` | 콘텐츠를 로드할 때 검사한 내역입니다. 아바타, 프롭, 월드의 필터링 시작(`AF0000`)과 소요 시간(`AF0002`), 제거하지 못한 컴포넌트(`AF0004`), 레거시 콘텐츠의 셰이더를 가능한 범위에서 복구하려 한 기록(`AF0010`)이 표시됩니다. |
| `[Lua]` | Lua 스크립트의 출력과 오류가 기록되며, 뒤에는 스크립트가 연결된 오브젝트의 경로와 스크립트 이름이 나옵니다. |
| `threw` | 스크립트가 WASM 호스트 함수를 호출했을 때 그 함수에서 예외가 발생했다는 뜻입니다. 이 로그를 읽는 방법은 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에서 설명합니다. |

WASM 스크립트에서 `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`로 출력한 메시지와 Lua 스크립트에서 `print`로 출력한 메시지는 모두 같은 파일에 남습니다. WASM 스크립트의 출력에는 별도 태그가 없으므로, 나중에 찾기 쉽도록 메시지 앞에 `[Door]` 같은 표시를 붙입니다.

## 로그 공유 [#sharing-a-log]

로그는 일반 텍스트 파일이므로 어느 텍스트 에디터에서나 열 수 있으며, 버그 제보나 지원 요청 글에 그대로 첨부할 수 있습니다. 다만 로그에는 사용자 이름과 로드한 월드 및 콘텐츠의 ID, Windows 사용자 폴더의 경로가 들어 있을 수 있으므로 공개된 곳에 올리기 전에 내용을 확인합니다.

## Unity 에디터 로그 (CCK 빌드) [#the-unity-editor-log-cck-builds]

CCK로 빌드하거나 업로드하는 동안 발생한 문제는 `Player.log`에 남지 않으며, Unity의 Console과 아래 위치에 있는 에디터 로그에서 확인할 수 있습니다.

| 운영체제 | 에디터 로그 경로 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

플레이어 로그와 마찬가지로 Unity는 이전 에디터 세션의 로그를 같은 폴더에 `Editor-prev.log`라는 이름으로 보관합니다. 에디터가 비정상 종료되면 Console에 표시되지 않는 상세 정보도 에디터 로그에 남습니다.

## 관련 문서 [#related]

[Linux 환경의 ChilloutVR](/linux/)에서는 Proton에서 자주 발생하는 문제의 해결 방법을 다룹니다. WASM 스크립트의 빌드부터 게임 내 실행까지 단계별로 오류를 확인하는 방법은 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에 나와 있으며, Lua 스크립트 작성에 관한 문서는 [Lua 스크립팅](/lua/)에 모여 있습니다.
