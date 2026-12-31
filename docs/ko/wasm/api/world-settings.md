---
title: 월드 설정
description: "CVR.WorldSettings로 공연이나 조용한 방에서 로컬 플레이어에게 프롭이나 다른 플레이어를 숨기는 방법과 표시 결과를 설명합니다."
tags: [wasm, api, world]
source: "CVR.WorldSettings (Assembly-CSharp.dll)"
sourceHash: "1ab004f43061"
---

`CVR.WorldSettings`를 사용하면 영화관이나 공연 중, 혼자 풀어야 하는 퍼즐 등에서 로컬 플레이어에게 프롭이나 다른 플레이어를 숨길 수 있습니다. 두 메서드 모두 호출한 클라이언트에서 보이는 대상만 바꾸며, 월드 스크립트에서만 동작합니다.

## 멤버 [#members]

```csharp
namespace CVR
{
    public static class WorldSettings
    {
        public static void SetPropVisibility(bool visibility);
        public static void SetPlayerVisibility(bool visibility);
    }
}
```

CCK에 있는 클래스에는 `SetPropUsability`, `SetPenVisibility`, `SetPenUsability`도 있지만 모두 주석 처리되어 있어 스크립트에서 사용할 수 없습니다.

프롭이나 아바타 스크립트에서도 두 메서드가 컴파일되지만 아무 동작도 하지 않습니다. 현재 값을 읽는 접근자나 이벤트가 없으므로 설정한 값은 스크립트의 필드에 기록해 둡니다. 이미 설정된 값으로 다시 호출하면 아무 동작도 하지 않고 메시지도 표시하지 않습니다.

## 프롭 표시 여부 [#prop-visibility]

`SetPropVisibility(false)`를 호출하면 해당 클라이언트에서 네 가지가 달라집니다. 로컬 플레이어가 소환한 프롭은 모든 플레이어에게서 삭제되고, HUD에는 "Your props were removed"와 "This world hides props for you"가 표시됩니다. 다른 플레이어가 소환한 프롭은 로드된 채 비활성화되므로 나중에 다시 표시하면 즉시 나타납니다. 프롭 소환은 차단되며 게임은 "This world hides props for you"라는 이유를 표시합니다. 프롭이 숨겨진 동안 다른 플레이어가 새로 소환한 프롭은 다시 프롭을 표시할 때까지 다운로드되지 않습니다.

`SetPropVisibility(true)`를 호출하면 프롭이 다시 활성화되고 대기 중인 프롭이 다운로드되어 나타납니다. 삭제된 로컬 플레이어의 프롭은 직접 다시 소환해야 합니다.

## 플레이어 표시 여부 [#player-visibility]

`SetPlayerVisibility(false)`를 호출하면 해당 클라이언트에서 다른 모든 플레이어의 아바타와 음성이 비활성화됩니다. 이후에 들어오거나 아바타를 바꾼 플레이어도 계속 숨겨집니다. HUD에는 "Player visibility changed by world!"와 "Other players are now hidden for you"가 표시됩니다. `SetPlayerVisibility(true)`를 호출하면 다른 플레이어가 다시 보이며 "Other players are now visible for you"라는 메시지가 표시됩니다.

설정은 해당 클라이언트에만 적용되므로 다른 플레이어는 로컬 플레이어를 계속 보고 음성도 들을 수 있습니다. 프롭은 영향을 받지 않습니다.

## 적용 대상 [#who-it-affects]

월드 스크립트는 모든 클라이언트에서 실행되므로 조건 없이 호출하면 인스턴스에 있는 모든 플레이어의 컴퓨터에서 각각 프롭이나 다른 플레이어가 숨겨집니다. 특정 플레이어에게만 적용하려면 해당 플레이어의 클라이언트에서 조건을 판단합니다. 예를 들어 로컬 플레이어가 트리거에 진입했을 때 호출할 수 있습니다.

다음 월드 스크립트를 트리거 콜라이더에 연결하면 구역 안에 있는 플레이어에게 다른 플레이어가 숨겨지고, 구역을 벗어나면 다시 보입니다.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class QuietZone : WasmBehaviour
{
    bool hidden;

    void OnPlayerTriggerEnter(Player player)
    {
        if (player != LocalPlayer.PlayerObject || hidden) return;
        WorldSettings.SetPlayerVisibility(false);
        hidden = true;
    }

    void OnPlayerTriggerExit(Player player)
    {
        if (player != LocalPlayer.PlayerObject || !hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }

    void OnDisable()
    {
        if (!hidden) return;
        WorldSettings.SetPlayerVisibility(true);
        hidden = false;
    }
}
```

## 스크립트 없이 설정 [#without-a-script]

월드의 `CVRWorld` 컴포넌트에는 같은 기능을 하는 공개 메서드 `SetPlayerPropVisibility(bool)`와 `SetPlayerRemotePlayerVisibility(bool)`가 있습니다. 게임은 월드의 UnityEvents에서 두 메서드를 모두 허용하므로 버튼이나 인터랙터블에서 코드를 작성하지 않고 호출할 수 있습니다.

## 초기화 시점 [#when-it-resets]

플레이어가 월드를 나가면 두 설정 모두 표시 상태로 돌아가므로 다음 월드에는 영향을 주지 않습니다. 같은 월드에서는 값을 바꿀 때까지 설정이 유지됩니다. 표시를 숨겨야 했던 연출이 끝나면 항상 다시 표시하도록 설정하고, 위 예제처럼 `OnDisable`에서도 복원합니다.

## 테스트 [#testing]

Build & Test로 월드를 실행하면 혼자 로컬 테스트 인스턴스에 들어가므로 두 번째 클라이언트로는 참가할 수 없습니다. 월드를 업로드한 뒤 두 번째 클라이언트에서도 같은 인스턴스에 참가합니다. 설정이 바뀔 때마다 HUD 메시지가 한 번씩 표시되는지, 두 번째 클라이언트에서 소환한 프롭이 사라졌다가 다시 나타나는지, 첫 번째 클라이언트에서 다른 플레이어를 숨겼을 때도 두 번째 클라이언트에서는 첫 번째 플레이어가 보이는지 확인합니다. 프롭, 플레이어, HUD는 게임에만 존재하므로 Unity의 Play Mode에서는 이러한 동작을 확인할 수 없습니다.

## 관련 문서 [#related]

나머지 ChilloutVR API는 [CVR API](cvr-bindings.md#worldsettings)에, `OnPlayerTriggerEnter`와 `OnPlayerTriggerExit`는 [이벤트](../events.md)에 나와 있습니다.
