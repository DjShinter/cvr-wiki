---
title: "Lua 시작하기"
description: "VSCode와 LuaLS 확장으로 ChilloutVR Lua 스크립트를 편집할 수 있도록 CCK 프로젝트를 설정합니다."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR용 Lua 스크립트는 일반 텍스트 파일입니다. CCK는 `sumneko.lua`(LuaLS) 확장을 설치한 VSCode를 지원합니다. VSCode와 확장을 설치한 뒤, Unity에서 프로젝트마다 한 번씩 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*를 실행하세요.

## 도구 설치

1. Unity에서 CCK가 정상 동작하는 프로젝트를 준비하세요.
2. [Visual Studio Code](https://code.visualstudio.com/)와 [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 확장을 설치하세요.

## 프로젝트 설정

이 설정은 프로젝트마다 한 번만 하면 됩니다.

1. VSCode 창을 모두 닫으세요. 설정 파일이 열려 있으면 VSCode가 변경 사항을 덮어쓸 수 있습니다.
2. Unity 에디터에서 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*를 실행하세요.

이 메뉴는 CCK의 `LuaStubs/Common` 폴더를 `Lua.workspace.library`에 추가하고, 이 설정을 프로젝트의 `.vscode/settings.json`에 저장합니다. 다시 실행하면 추가된 항목이 제거되며, 설정이 적용된 동안에는 메뉴에 체크 표시가 나타납니다. 설정을 마치면 CCK에서 확장 페이지와 Lua 문서를 열 수 있습니다.

:::note
CCK 4.0.2 Preview.3의 `LuaStubs/Common` 폴더에는 `config.json`과 빈 `library` 폴더만 들어 있습니다. 따라서 LuaLS에서 폴더를 읽어도 API 정의는 거의 또는 전혀 불러오지 못합니다. 실제로 사용할 수 있는 API는 [API 레퍼런스](/lua/api/)와 [바인딩 목록](/lua/api/bindings/)에서 확인하세요.
:::

## 프로젝트 폴더 열기

VSCode에서 프로젝트 폴더(`Assets`의 상위 폴더)를 여세요. 개별 `*.lua` 파일만 열면 LuaLS가 프로젝트 폴더의 작업 영역 설정을 읽지 못해 자동 완성과 린트가 작동하지 않습니다.

## 스크립트 만들기

Project 창에서 폴더를 마우스 오른쪽 버튼으로 클릭하고 *Create* > *CVR Lua Script*를 선택하세요. 새 파일은 CCK 템플릿에서 만들어지며, 본문이 비어 있는 `Start()`와 `Update()` 함수가 들어 있습니다. 다음 단계는 [첫 스크립트 작성하기](/lua/hello-world/)를 참고하세요.
