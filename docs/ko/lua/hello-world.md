---
title: "첫 Lua 스크립트"
description: "ChilloutVR 프롭에서 \"Hello, world!\"를 출력하는 스크립트를 만들며 Lua의 기본 용어를 익힙니다."
tags: [lua, tutorial]
sourceHash: "b842d4249a8b"
---

이 예제에서는 큐브를 소환할 때 "Hello, world!"를 출력하는 Lua 스크립트를 작성합니다. 큐브에 `CVRLuaClientBehaviour`를 추가한 뒤, `print("Hello, world!")`를 `Start()`에서 호출하는 새 CVR Lua Script를 연결하고 큐브를 프롭으로 업로드합니다. 스크립트를 작성하는 데 필요한 Lua 용어도 이 과정에서 함께 설명합니다.

## 컴포넌트 추가 [#the-component]

`CVRLuaClientBehaviour`는 Lua 스크립트를 연결하고 실행하는 컴포넌트입니다.

1. Unity 에디터에서 *GameObject* > *3D Object* > *Cube*를 선택해 큐브를 생성합니다.
2. 생성한 큐브를 선택합니다.
3. Inspector 하단에서 *Add Component*를 클릭한 뒤 `cvrlua`로 검색해 *CVR Lua Client Behaviour*를 추가합니다.

## 스크립트 생성과 연결 [#the-script]

1. 스크립트를 정리할 폴더를 만듭니다. 별도 폴더가 필수는 아니며, 이름은 예를 들어 `Lua/Hello World`로 지정할 수 있습니다.
2. 폴더를 마우스 오른쪽 버튼으로 클릭한 뒤 *Create* > *CVR Lua Script*를 선택합니다.
3. 파일 이름을 `helloworld.lua`로 정하고 컴포넌트에서 스크립트를 지정하는 필드에 할당합니다.
4. VSCode에서 `Assets`를 담고 있는 프로젝트 폴더를 연 뒤 `helloworld.lua`를 엽니다. VSCode 설정이 필요한 경우 [Lua 개발 환경 설정](/lua/getting-started/)의 절차를 먼저 진행합니다.

## 템플릿 구성 [#what-the-template-contains]

```lua
-- Start is called before the first frame update
function Start()

end

-- Update is called once per frame
function Update()

end
```

Lua에서 함수와 주석을 어떻게 쓰는지 템플릿에서 바로 확인할 수 있습니다.

*함수*를 정의할 때는 키워드 `function` 다음에 이름을 씁니다. 이름에는 공백을 넣을 수 없으며 첫 글자에 숫자를 쓸 수 없습니다. 이름 뒤의 괄호에는 *매개변수*를 필요한 만큼 적고, 함수가 인수를 받지 않으면 괄호를 비워 둡니다. 이어서 실행할 *문장*을 적고 `end`로 정의를 마칩니다. 함수는 *숫자*, *문자열*(텍스트), *테이블*(목록이나 키와 값으로 이루어진 구조) 등 여러 타입의 인수를 받을 수 있으며, 값을 *반환*할 수도 있습니다.

하이픈 두 개(`--`)로 시작하는 부분은 *주석*입니다. 인터프리터가 주석을 무시하므로 코드를 읽는 사람에게만 필요한 설명을 여기에 적습니다.

Unity의 `MonoBehaviour`와 마찬가지로 Lua 스크립트 컴포넌트는 CVR이 아바타, 프롭 또는 월드 오브젝트의 인스턴스를 생성할 때 시작되며 그 오브젝트가 파괴될 때까지 유지됩니다. CVR은 스크립트 시작 시 `Start()`를 한 번 호출한 뒤 컴포넌트가 활성 상태인 동안 프레임마다 `Update()`를 호출합니다. CVR이 호출할 수 있는 함수의 전체 목록은 [이벤트](/lua/api/events/)에 나와 있습니다.

## 메시지 출력 [#print-the-message]

아래 예제와 같이 `print`를 `Start()` 안에서 호출합니다.

```lua
-- Start is called before the first frame update
function Start()
    print("Hello, world!")
end

-- Update is called once per frame
function Update()

end
```

Lua 내장 함수인 `print`를 호출하면 CVR이 메시지를 게임 로그와 게임 내 스크립트 콘솔에 출력합니다.

Lua에서 인수가 문자열 리터럴 하나뿐이라면 괄호를 생략한 `print "Hello, world!"`도 같은 함수 호출입니다. 같은 동작을 더 간단하게 표현하는 이런 문법을 *문법 설탕*이라고 합니다.

Lua에서는 인수의 *위치*에 따라 값을 받을 매개변수가 정해집니다. 첫 번째 값은 첫 번째 매개변수에, 두 번째 값은 두 번째 매개변수에 들어가며 나머지도 같은 방식으로 순서대로 전달됩니다.

## 프롭 업로드 [#upload]

큐브에 `CVRSpawnable`을 추가한 뒤 프롭으로 업로드합니다. 게임에서 프롭을 소환하면 "Hello, world!"가 게임 로그와 스크립트 콘솔에 표시됩니다.
