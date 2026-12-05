---
title: "Lua로 Hello World 출력하기"
description: "프롭에서 \"Hello, world!\"를 출력하는 첫 ChilloutVR Lua 스크립트를 작성하면서 기본 용어를 익힙니다."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

첫 스크립트에서는 큐브를 소환할 때 "Hello, world!"를 출력합니다. 큐브에 `CVRLuaClientBehaviour`를 추가하고 새 CVR Lua Script를 연결해 `print("Hello, world!")`를 `Start()`에서 호출한 뒤, 큐브를 프롭으로 업로드합니다. 이 과정에서 필요한 Lua 기본 용어도 함께 살펴봅니다.

## 컴포넌트 추가

`CVRLuaClientBehaviour`는 연결된 스크립트를 실행하는 컴포넌트입니다.

1. Unity 에디터에서 *GameObject* > *3D Object* > *Cube*를 선택해 큐브를 만드세요.
2. 큐브를 선택하세요.
3. Inspector 하단의 *Add Component*를 누르고 `cvrlua`를 검색한 뒤 *CVR Lua Client Behaviour*를 선택하세요.

## 스크립트 만들기

1. 스크립트를 모아 둘 폴더를 만드세요. 예를 들어 `Lua/Hello World`를 사용할 수 있습니다. 폴더는 선택 사항이지만 파일을 정리하기 쉽습니다.
2. 폴더를 마우스 오른쪽 버튼으로 클릭하고 *Create* > *CVR Lua Script*를 선택하세요.
3. 파일 이름을 `helloworld.lua`로 지정하고 컴포넌트의 스크립트 필드에 할당하세요.
4. VSCode에서 `Assets`의 상위 폴더인 프로젝트 폴더를 연 다음 `helloworld.lua`를 여세요. VSCode를 아직 설정하지 않았다면 [Lua 시작하기](/lua/getting-started/)를 참고하세요.

## 템플릿의 구성

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

템플릿에는 Lua의 두 가지 기능인 함수와 주석이 이미 들어 있습니다.

*함수*는 키워드 `function`과 함수 이름으로 시작합니다. 이름에는 공백을 넣을 수 없고 숫자로 시작할 수도 없습니다. 이름 뒤의 괄호에는 *인수*를 넣으며, 인수가 없다면 괄호를 비워 둡니다. 그 뒤에는 실행할 *문장*을 쓰고 마지막에 `end`를 붙입니다. 함수는 *숫자*, *문자열*(텍스트), *테이블*(목록 또는 키와 값의 구조) 등 여러 타입의 인수를 받을 수 있고, 값을 *반환*할 수도 있습니다.

하이픈 두 개(`--`)로 *주석*을 시작합니다. 인터프리터는 주석을 무시하므로 코드를 읽는 사람을 위한 설명을 넣을 수 있습니다.

Unity의 `MonoBehaviour`처럼 Lua Behaviour는 CVR이 아바타, 프롭 또는 월드 오브젝트를 인스턴스화할 때 시작되고 해당 오브젝트가 파괴될 때까지 유지됩니다. CVR은 스크립트가 시작될 때 `Start()`를 한 번 호출하고, 컴포넌트가 활성 상태인 동안 매 프레임 `Update()`를 호출합니다. CVR이 호출할 수 있는 모든 함수는 [이벤트](/lua/api/events/)에 정리되어 있습니다.

## 메시지 출력하기

`print` 호출을 아래와 같이 `Start()` 안에 추가하세요.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

`print`는 내장 함수입니다. CVR에서는 메시지를 게임 로그와 게임 내 스크립트 콘솔에 기록합니다.

인수가 문자열 리터럴 하나뿐이면 Lua에서는 괄호를 생략할 수 있으므로 `print "Hello, world!"`도 같은 호출입니다. 이렇게 같은 동작을 더 간단히 표현하는 문법을 *문법 설탕*이라고 부릅니다.

Lua는 인수를 *위치*로 구분합니다. 첫 번째로 넘긴 값은 함수의 첫 번째 파라미터에, 두 번째 값은 두 번째 파라미터에 들어갑니다.

## 업로드하기

큐브에 `CVRSpawnable`을 추가하고 프롭으로 업로드하세요. 게임에서 이 프롭을 소환하면 게임 로그와 스크립트 콘솔에 "Hello, world!"가 표시됩니다.
