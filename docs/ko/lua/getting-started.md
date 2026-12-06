---
title: "Lua 개발 환경 설정"
description: "VSCode와 LuaLS 확장으로 ChilloutVR Lua 스크립트를 편집하기 위한 CCK 프로젝트 설정 절차입니다."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "84d9b465fa2f"
---

ChilloutVR의 Lua 스크립트는 일반 텍스트 파일이며, CCK에서 지원하는 편집 환경은 `sumneko.lua`(LuaLS) 확장을 설치한 VSCode입니다. VSCode와 확장을 설치한 뒤 Unity에서 CCK 프로젝트마다 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*를 한 번 실행합니다.

## 사전 준비 [#install-the-tools]

1. Unity에서 CCK를 사용할 수 있는 프로젝트를 준비합니다.
2. [Visual Studio Code](https://code.visualstudio.com/)를 설치한 뒤 [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 확장을 추가합니다.

## 프로젝트 설정 [#configure-the-project]

다음 절차는 프로젝트당 한 번만 진행합니다.

1. 설정 파일이 열려 있으면 VSCode가 해당 파일을 덮어쓸 수 있으므로 VSCode 창을 모두 닫습니다.
2. Unity 에디터에서 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*를 선택합니다.

메뉴를 실행하면 CCK가 `LuaStubs/Common` 폴더를 `Lua.workspace.library` 항목에 추가해 프로젝트의 `.vscode/settings.json` 파일에 저장합니다. 설정이 적용된 동안에는 메뉴 항목에 체크 표시가 나타나며, 같은 메뉴를 다시 실행하면 등록한 폴더가 설정에서 빠집니다. 설정이 끝나면 CCK가 확장 페이지와 Lua 문서를 열지 묻습니다.

:::note
CCK 4.0.2 Preview.3에 포함된 `LuaStubs/Common` 폴더에는 `config.json`과 비어 있는 `library` 폴더만 있습니다. 따라서 폴더가 LuaLS에 등록되더라도 읽어 올 API 정의는 거의 없으며, 전혀 없을 수도 있습니다. 실제로 사용할 수 있는 API는 [API 레퍼런스](/lua/api/)와 [바인딩 목록](/lua/api/bindings/)에 나와 있습니다.
:::

## VSCode 작업 영역 [#open-the-project-not-the-file]

VSCode에서 프로젝트 폴더(`Assets`를 담고 있는 상위 폴더)를 엽니다. LuaLS는 이 폴더에서 작업 영역 설정을 읽으므로 개별 `*.lua` 파일만 열면 자동 완성과 린트가 동작하지 않습니다.

## 스크립트 생성 [#create-a-script]

Project 창에서 폴더를 마우스 오른쪽 버튼으로 클릭한 뒤 *Create* > *CVR Lua Script*를 선택합니다. CCK는 본문이 비어 있는 `Start()`와 `Update()` 함수가 포함된 템플릿으로 파일을 생성합니다. 이후 스크립트를 작성하고 실행하는 절차는 [첫 Lua 스크립트](/lua/hello-world/)에 나와 있습니다.
