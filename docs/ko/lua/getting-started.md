---
title: "Lua 개발 환경 설정"
description: "VSCode와 LuaLS 확장으로 ChilloutVR Lua 스크립트를 편집할 수 있도록 CCK 프로젝트를 설정하고 첫 스크립트 에셋을 만듭니다."
tags: [lua, setup, vscode]
source: "ABI.CCK.Scripting.LuaMenuItems (Assembly-CSharp-Editor.dll)"
sourceHash: "9325510391c0"
---

ChilloutVR의 Lua 스크립트는 Unity 외부에서 편집하는 일반 텍스트 파일입니다. CCK에서 지원하는 편집 환경은 `sumneko.lua`(LuaLS) 확장을 설치한 VSCode입니다. 둘 다 설치한 뒤 Unity에서 프로젝트마다 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*를 한 번 실행합니다.

## 도구 설치 [#install-the-tools]

Unity에서 정상적으로 동작하는 CCK 프로젝트와 [Visual Studio Code](https://code.visualstudio.com/)가 필요하며, VSCode에는 [sumneko.lua](https://marketplace.visualstudio.com/items?itemName=sumneko.lua) 확장이 설치되어 있어야 합니다.

기본 Steam 브랜치에서는 스크립트가 실행되지 않으므로 게임 내에서 테스트하려면 public-scripting 또는 public-nightly 브랜치를 사용해야 합니다.

## 프로젝트 설정 [#configure-the-project]

프로젝트마다 한 번만 설정하면 됩니다.

1. VSCode 창을 모두 닫습니다. 설정 파일이 열린 상태라면 VSCode가 이 파일을 덮어쓸 수 있습니다.
2. Unity 에디터에서 *ChilloutVR CCK* > *Scripting* > *Set Up VSCode*를 실행합니다.

이 메뉴 항목을 실행하면 프로젝트의 `.vscode/settings.json`에서 `Lua.workspace.library`에 CCK의 `LuaStubs/Common` 폴더가 추가됩니다. 토글 방식으로 동작하므로 다시 실행하면 항목이 제거되며, 설정이 적용된 상태에서는 메뉴에 체크 표시가 나타납니다. 설정을 마치면 CCK에서 확장 페이지와 Lua 문서를 열지 묻습니다.

:::note
CCK 4.0.3 Preview.2의 `LuaStubs/Common` 폴더에는 `config.json`과 비어 있는 `library` 폴더만 포함되어 있습니다. 따라서 LuaLS에 폴더를 등록해도 API 정의를 읽어 올 수 없어 게임 API에 대한 자동 완성이 동작하지 않습니다. 실제 API는 [API 레퍼런스](/lua/api/)와 [바인딩 목록](/lua/api/bindings/)에서 확인합니다.
:::

## VSCode에서 프로젝트 폴더 열기 [#open-the-project-not-the-file]

VSCode에서 개별 `*.lua` 파일 대신 프로젝트 폴더(`Assets`가 들어 있는 상위 폴더)를 엽니다. LuaLS는 이 폴더에서 작업 영역 설정을 읽으며, 이 설정이 없으면 자동 완성과 린트가 동작하지 않습니다.

## 스크립트 생성 [#create-a-script]

Project 창에서 폴더를 마우스 오른쪽 버튼으로 클릭하고 *Create* > *CVR Lua Script*를 선택합니다. 새 파일은 CCK 템플릿으로 생성되며 이름을 바꾸기 전까지는 `NewLuaScript.lua`입니다. 템플릿에는 본문이 비어 있는 `Start()`와 `Update()` 함수가 들어 있습니다. 파일을 `CVR Lua ClientBehaviour` 컴포넌트의 Script Asset 필드에 끌어다 놓습니다. 이 필드에는 `.lua` 파일만 등록할 수 있습니다.

Unity는 파일을 임포트할 때 스크립트의 텍스트를 에셋에 저장하며, 업로드에는 이 텍스트가 포함됩니다. VSCode에서 스크립트를 편집했다면 빌드 전에 Unity로 돌아가 변경 사항을 반영합니다. 컴포넌트의 Inspector에 현재 저장된 텍스트가 표시되므로 빠르게 확인할 수 있습니다.

다음 단계는 [첫 Lua 스크립트](/lua/hello-world/)에 나와 있습니다.
