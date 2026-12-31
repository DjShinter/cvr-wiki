---
title: "첫 Lua 스크립트"
description: "프롭에서 \"Hello, world!\"를 출력하는 첫 Lua 스크립트를 작성, 업로드하고 게임에서 출력을 확인하며 기본 용어를 익힙니다."
tags: [lua, tutorial]
sourceHash: "2d783b45639c"
---

첫 스크립트로 큐브 프롭을 소환할 때 "Hello, world!"를 출력하는 기능을 만듭니다. 큐브에 `CVR Lua ClientBehaviour`를 추가하고 `Start()`에서 `print("Hello, world!")`를 호출하는 새 CVR Lua Script를 연결한 뒤, 큐브를 프롭으로 업로드해 게임에서 메시지를 확인합니다. 이 과정에서 필요한 Lua의 기본 용어도 함께 설명합니다.

## 큐브 설정 [#set-up-the-cube]

1. Unity 에디터에서 *GameObject* > *3D Object* > *Cube*를 선택해 큐브를 생성합니다.
2. 큐브를 선택하고 *Add Component*를 눌러 *CVR Spawnable*을 추가합니다. 이제 큐브를 프롭으로 사용할 수 있습니다.
3. *Add Component*를 다시 누르고 `Lua`를 검색해 *ChilloutVR* 아래의 *CVR Lua ClientBehaviour*를 선택합니다. 이 컴포넌트는 스크립트를 연결하고 실행하는 역할을 합니다.

컴포넌트에는 두 영역이 표시됩니다. Lua Script에는 기본으로 켜져 있어 프롭을 소환한 플레이어만 스크립트를 실행하도록 하는 "Run only for Prop's Spawner" 토글, Script Asset 필드, 스크립트 내용 미리보기가 있습니다. Bound Objects에는 스크립트에 필요한 다른 오브젝트를 등록하지만, 이 예제에서는 등록할 오브젝트가 없습니다.

## 스크립트 생성 [#create-the-script]

1. `Lua/Hello World`처럼 스크립트를 모아 둘 폴더를 생성합니다. 필수는 아니지만 파일을 정리하기 편합니다.
2. 폴더를 마우스 오른쪽 버튼으로 클릭하고 *Create* > *CVR Lua Script*를 선택합니다.
3. 이름을 `helloworld.lua`로 지정하고 컴포넌트의 Script Asset 필드로 끌어다 놓습니다.
4. VSCode에서 프로젝트 폴더(`Assets`의 상위 폴더)를 연 뒤 `helloworld.lua`를 엽니다. VSCode를 아직 설정하지 않았다면 [Lua 개발 환경 설정](/lua/getting-started/)을 참고합니다.

## 템플릿 구성 [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

템플릿에는 이미 Lua의 두 가지 요소인 함수와 주석이 들어 있습니다.

*함수*는 키워드 `function`과 이름으로 시작합니다. 이름에는 공백을 넣거나 첫 글자로 숫자를 쓸 수 없습니다. 이름 뒤의 괄호 안에 필요한 만큼 *매개변수*를 적고, 이어서 실행할 *문장*을 작성한 다음 `end`로 마칩니다. 함수는 *숫자*, *문자열*(텍스트), *테이블*(목록이나 키와 값으로 이루어진 구조) 등 여러 타입의 인수를 받을 수 있으며 값을 *반환*할 수도 있습니다.

하이픈 두 개(`--`)로 시작하는 부분은 *주석*입니다. 인터프리터가 주석을 무시하므로 코드를 읽는 사람을 위한 설명을 적는 데 사용합니다.

`Start`와 `Update`는 *이벤트*입니다. 정해진 이름을 가진 함수로, 게임이 알아서 호출합니다. Unity의 `MonoBehaviour`와 마찬가지로 게임이 아바타, 프롭 또는 월드 오브젝트를 로드할 때 스크립트가 시작되고, 해당 오브젝트가 파괴될 때까지 유지됩니다. 게임은 스크립트 시작 시 `Start()`를 한 번 호출하고 컴포넌트가 활성 상태인 동안 매 프레임 `Update()`를 호출합니다. 게임이 호출할 수 있는 함수 전체 목록은 [이벤트](/lua/api/events/)에 나와 있습니다.

## 메시지 출력 [#print-the-message]

`Start()` 안에 `print` 호출을 추가하고, 이 스크립트에서 필요 없는 빈 `Update()`를 삭제합니다.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end
```

`print`는 내장 함수입니다. ChilloutVR에서는 스크립트 로그에 메시지를 기록하며, 게임에서 그 내용을 확인할 수 있습니다.

인수가 문자열 리터럴 하나뿐이면 Lua에서는 괄호를 생략할 수 있으므로 `print "Hello, world!"`도 같은 함수 호출입니다. 이렇게 간단히 표현할 수 있는 문법을 *문법 설탕*이라고 합니다.

인수는 *위치*에 따라 전달됩니다. 처음 넘긴 값은 함수의 첫 번째 매개변수에, 두 번째 값은 두 번째 매개변수에 들어가며 나머지도 같은 방식으로 전달됩니다.

파일을 저장하고 Unity로 돌아갑니다. 컴포넌트의 스크립트 미리보기에 새 코드가 표시되면 Unity에서 변경 사항을 불러온 것입니다.

## 업로드 및 테스트 [#upload-and-test]

1. 기본 브랜치에서는 스크립트가 실행되지 않으므로 Steam에서 public-scripting 또는 public-nightly 브랜치를 사용 중인지 확인합니다.
2. CCK로 큐브를 프롭으로 업로드합니다.
3. 게임에서 프롭을 소환합니다.
4. 메인 메뉴를 열고 Lua 콘솔을 확인합니다. 실행 중인 스크립트가 스크립트 에셋 이름으로 표시되므로 `helloworld`를 선택합니다. 로그에 `print: Hello, world!`가 표시됩니다.

게임의 `Player.log`에도 `[Lua]` 접두사와 큐브의 경로 및 이름에 이어 같은 내용이 기록됩니다.

```text
[Lua] /<path of the object>:Client Lua[<object name>]: print: Hello, world!
```

`Player.log`의 위치는 [게임 로그](/logs/)에 나와 있습니다.

"Run only for Prop's Spawner" 토글이 켜져 있으므로 프롭을 소환한 플레이어의 클라이언트에서만 스크립트가 실행됩니다. 친구에게도 큐브는 보이지만 친구의 클라이언트에서는 스크립트가 실행되지 않고 로그에도 아무것도 남지 않습니다. 토글을 끄면 콘텐츠 필터에서 해당 프롭의 스크립트를 허용하는 모든 플레이어가 각자의 클라이언트에서 스크립트 사본을 실행하고 메시지를 출력합니다. 프롭의 Scripts 필터는 기본적으로 친구가 아닌 플레이어의 프롭에 있는 스크립트를 차단하므로, 기본 설정에서는 친구만 해당합니다.

## 아무것도 출력되지 않습니까? [#if-nothing-shows-up]

컴포넌트의 Script Asset 필드가 설정되어 있는지, 미리보기에 코드가 표시되는지, 스크립팅 브랜치를 사용 중인지 확인합니다. Lua 콘솔에 `Syntax Error:`로 시작하는 항목이 있다면 스크립트 구문을 분석하지 못해 코드가 전혀 실행되지 않은 것입니다. `Player.log`에서는 같은 오류 문구가 `[Lua] ...:` 접두사 뒤에 나타납니다. `Script Runtime Exception (Deferred):`로 시작하는 항목은 구문 분석은 성공했지만 `Start` 등의 이벤트에서 오류가 발생했다는 뜻입니다. 예를 들어 함수 이름을 `prnt`처럼 잘못 적고 호출한 경우입니다. 메시지에는 스크립트 경로와 줄 번호가 표시되며 프롭을 다시 소환할 때까지 스크립트가 중지된 상태로 남습니다. 프롭의 Scripts 필터를 모든 플레이어 차단으로 설정하지 않았다면 직접 소환한 프롭의 스크립트는 콘텐츠 필터를 통과합니다.
