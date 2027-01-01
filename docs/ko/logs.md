---
title: "게임 로그"
description: "ChilloutVR 로그 파일(Player.log)의 위치, 게임에서 여는 방법과 내용, CCK 빌드에 관한 Unity 에디터 로그를 설명합니다."
tags: [logs, troubleshooting, support]
source: "ABI_RC.Core.InteractionSystem.ViewManager (Assembly-CSharp.dll)"
sourceHash: "95a54ed3536a"
---

게임에서 아바타가 차단된 모습으로 표시되거나 월드가 로드되지 않거나 스크립트가 제대로 동작하지 않을 때는 대개 게임 로그에서 원인을 찾을 수 있습니다. ChilloutVR은 모든 기록을 Unity의 표준 플레이어 로그인 `Player.log`에 남기며, 문제 해결을 도와주는 사람도 이 파일을 가장 먼저 요청합니다.

## 로그 저장 위치 [#where-the-log-is]

게임은 Unity의 영구 데이터 경로에 `Player.log`를 기록합니다. ChilloutVR에서는 `AppData\LocalLow` 아래의 `ChilloutVR\ChilloutVR` 폴더가 이 경로에 해당합니다.

| 운영체제 | 폴더 |
| --- | --- |
| Windows | `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR\` |
| Linux (Proton 사용) | 게임이 설치된 Steam 라이브러리 내의 `steamapps/compatdata/661130/pfx/drive_c/users/steamuser/AppData/LocalLow/ChilloutVR/ChilloutVR/` |

Windows에서는 파일 탐색기 주소 표시줄이나 실행 창(Win+R)에 `%USERPROFILE%\AppData\LocalLow\ChilloutVR\ChilloutVR`를 붙여 넣어 바로 열 수 있습니다.

게임을 실행할 때마다 새로운 `Player.log`가 생성되며 직전 파일은 `Player-prev.log`로 이름이 바뀝니다. 게임을 재시작하기 전에 로그를 복사해 둡니다. 이미 한 번 재시작했다면 필요한 세션의 기록은 `Player-prev.log`에 있으며, 두 번째로 재시작하면 사라집니다.

## 게임에서 로그 폴더 열기 [#opening-it-from-the-game]

메인 메뉴를 열고 Settings에서 Support를 선택한 후 "Open Logs Folder"를 누릅니다. Windows에서는 파일 탐색기가 열리면서 `Player.log`가 선택됩니다. 파일이 아직 없다면 폴더만 열립니다. Proton에서 이 버튼을 누르면 데스크톱 파일 관리자 대신 Wine 자체의 파일 탐색기가 실행되므로 위 표에 나오는 폴더를 직접 여는 편이 빠릅니다.

## 로그의 내용 [#what-is-in-it]

로그의 첫 부분에는 게임 버전과 현재 실행 중인 Steam 브랜치, 빌드 ID, 시작 시 사용한 데이터 경로가 기록됩니다. 공개 브랜치와 public-nightly 같이 별도로 선택해서 사용하는 브랜치 사이에는 동작이 다른 경우가 많으므로 문제를 제보할 때 이 정보도 포함합니다.

게임 자체 로거로 기록한 줄에는 `2026-11-28 21:44:10 (WasmScriptingBridge.Initialize:49 | Info) Scene loaded, setting up Wasm scripting for all objects.`처럼 기록 시각과 해당 로그를 남긴 메서드가 표시됩니다. Unity에서 직접 출력한 줄에는 시각이 없고 뒤에 스택 트레이스가 몇 줄 붙는 경우가 많습니다. 우선 오류와 예외부터 확인합니다. 파일에서 `Exception` 또는 `Error`를 검색하면 빠르게 해당 줄을 찾을 수 있습니다.

특정 기능의 기록을 찾으려면 다음 문자열을 검색합니다.

| 검색어 | 로그 내용 |
| --- | --- |
| `[AssetFilter]` | 콘텐츠를 로드하면서 검사한 기록입니다. 아바타, 프롭, 월드의 필터링 시작 시점(`AF0000`), 소요 시간(`AF0002`), 제거하지 못한 컴포넌트(`AF0004`)가 나옵니다. |
| `[Lua]` | Lua 스크립트의 출력과 오류입니다. 뒤에는 해당 스크립트가 있는 오브젝트의 경로와 스크립트 이름이 표시됩니다. |
| `threw` | 스크립트 안에서 WASM 호스트 함수가 예외를 발생시켰음을 뜻합니다. 해당 줄을 읽는 방법은 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에서 설명합니다. |

WASM 스크립트의 `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`와 Lua 스크립트의 `print` 출력은 모두 같은 파일에 기록됩니다. WASM 출력에는 전용 태그가 없으므로 `[Door]`처럼 검색하기 쉬운 문자열을 메시지 앞에 붙입니다.

## 로그 공유 [#sharing-a-log]

로그는 일반 텍스트이므로 아무 텍스트 에디터에서나 열어 볼 수 있고 버그 제보나 지원 요청 글에 그대로 첨부할 수 있습니다. 사용자 이름, 로드한 월드와 콘텐츠의 ID, Windows 사용자 폴더의 경로가 포함될 수 있으므로 공개적으로 게시하기 전에 내용을 살펴봅니다.

## Unity 에디터 로그 (CCK 빌드) [#the-unity-editor-log-cck-builds]

CCK에서 빌드하거나 업로드할 때 생기는 문제는 `Player.log`에 기록되지 않습니다. Unity의 Console에 표시되며 다음 위치의 에디터 로그에도 기록됩니다.

| 운영체제 | 에디터 로그 |
| --- | --- |
| Windows | `%LOCALAPPDATA%\Unity\Editor\Editor.log` |
| Linux | `~/.config/unity3d/Editor.log` |
| macOS | `~/Library/Logs/Unity/Editor.log` |

플레이어 로그와 마찬가지로 Unity는 이전 세션의 기록을 같은 위치에 `Editor-prev.log`라는 이름으로 보관합니다. 에디터가 비정상 종료되어 Console에 표시할 시간이 없었던 상세 정보도 에디터 로그에서 확인할 수 있습니다.

## 관련 문서 [#related]

Linux에서는 [Linux 환경의 ChilloutVR](/linux/)에서 흔히 발생하는 Proton 문제의 해결 방법을 확인할 수 있습니다. 스크립트 문제가 있다면 [컴파일러 오류와 디버깅](/wasm/errors-and-debugging/)에서 WASM 오류를 빌드부터 게임 실행까지 단계별로 다루며, [Lua 스크립팅](/lua/)에서는 Lua 스크립트 작성을 다룹니다.
