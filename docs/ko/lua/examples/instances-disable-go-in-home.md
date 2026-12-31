---
title: "홈 인스턴스의 게임 오브젝트 비활성화"
description: "InstancesAPI.IsHomeInstance와 Bound Object를 사용해 로컬 플레이어가 오프라인 홈 인스턴스에 있을 때 콘텐츠의 게임 오브젝트를 숨깁니다."
tags: [lua, example]
sourceHash: "67106baf3dd7"
---

이 스크립트는 오프라인 홈 인스턴스에서 게임 오브젝트 하나를 숨깁니다. 예를 들어 홈 월드에서는 다른 곳에서 해당 월드로 방문하도록 안내하는 표지판이 필요하지 않습니다. 이 예제로 Bound Object를 통해 다른 오브젝트에 접근하고 바인딩이 정상적으로 되었는지 확인하며 `InstancesAPI`에서 인스턴스 상태를 읽는 방법을 익힐 수 있습니다.

`SetActive`는 스크립트가 속한 콘텐츠의 오브젝트에서만 동작하므로 숨길 오브젝트가 같은 콘텐츠에 있다면 아바타, 프롭, 월드에서 모두 사용할 수 있습니다.

## 초기 설정 [#setup]

1. 콘텐츠의 GameObject 중 하나에 `CVR Lua ClientBehaviour`를 추가합니다.
2. Bound Objects에서 Add Bound Object를 누르고 이름에 `TargetGameObject`를 입력한 뒤 숨길 오브젝트를 값 필드에 드래그합니다.
3. 아래 코드로 CVR Lua Script를 만들고 Script Asset에 드래그합니다.

## 코드 [#code]

```lua
-- Start is called before the first frame update
function Start()
    -- Get the bound GameObject
    local targetGameObject = BoundObjects.TargetGameObject
    if not targetGameObject then
        print("Error! Target GameObject not bound.")
        return
    end

    -- Check if the current instance is the home instance
    local isHomeInstance = InstancesAPI.IsHomeInstance

    if isHomeInstance then
        targetGameObject.SetActive(false)
        print("The current instance is the home instance. Disabling the target GameObject.")
    else
        print("The current instance is not the home instance. The target GameObject remains active.")
    end
end
```

## 동작 방식 [#how-it-works]

항목이 비어 있거나 스크립트가 속한 콘텐츠 밖의 오브젝트를 가리키면 `BoundObjects.TargetGameObject`가 `nil`입니다. 따라서 스크립트는 먼저 이 값을 확인하고 오류로 중단되는 대신 메시지를 출력합니다. 확인 없이 `nil`에 `SetActive`를 호출하면 오류가 발생해 스크립트가 중단됩니다.

`InstancesAPI.IsHomeInstance`는 오프라인 홈 인스턴스에서만 `true`입니다. 오프라인 홈 인스턴스는 게임이 서버에 연결하지 않고 로드한 홈 월드의 복사본입니다. 예를 들어 Settings의 General에서 Home Instance Privacy를 Offline으로 설정했거나 게임에서 온라인 인스턴스를 생성하지 못한 경우에 로드합니다. 다른 공개 범위로 설정하면 게임을 시작하거나 홈으로 이동할 때 홈 월드의 온라인 인스턴스가 생성되며, 이곳에서도 다른 인스턴스와 마찬가지로 값은 `false`입니다. 스크립트는 `Start`에서 한 번만 값을 읽으므로 콘텐츠가 로드된 인스턴스의 상태를 반영합니다.

오브젝트의 상태는 스크립트를 실행한 클라이언트에서만 변경됩니다. 월드에서는 모든 플레이어가 스크립트를 실행하고 각자의 홈 인스턴스 여부를 확인합니다. 실행 토글을 켠 아바타나 프롭에서는 착용자 또는 소환한 플레이어만 스크립트를 실행하므로 해당 플레이어의 화면에서만 오브젝트가 숨겨집니다.

## 테스트 [#test-it]

오브젝트가 있는 월드를 홈으로 지정하거나 아바타 또는 프롭을 그곳으로 가져갑니다. Home Instance Privacy를 Offline으로 설정하고 홈으로 이동하면 오브젝트가 숨겨지고 Lua 콘솔에 "Disabling" 메시지가 표시됩니다. 다른 공개 범위 설정으로 홈에 이동해 생성된 인스턴스를 포함해 모든 온라인 인스턴스에서는 오브젝트가 계속 보이고 콘솔에 다른 메시지가 표시됩니다. "Target GameObject not bound"가 표시되면 Bound Objects 항목과 스크립트 로그에서 원인을 확인합니다.
