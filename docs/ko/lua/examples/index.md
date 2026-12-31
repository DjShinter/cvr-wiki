---
title: "Lua 스크립트 예제"
description: "ChilloutVR Lua의 전체 스크립트 예제와 적용할 콘텐츠 유형, 초기 설정, 테스트 방법을 제공합니다."
tags: [lua, example]
sourceHash: "6b0aeca5daaf"
---

각 예제에는 `CVR Lua ClientBehaviour`에 사용할 전체 스크립트와 필요한 초기 설정, 테스트할 때 확인할 내용이 들어 있습니다. 스크립트가 아바타, 프롭, 월드 중 어디에 있는지에 따라 사용할 수 있는 기능이 달라지므로 각 예제는 특정 콘텐츠 유형을 기준으로 작성했습니다(자세한 설명은 [컨텍스트와 권한](/lua/api/context-and-permissions/) 참고). 다른 콘텐츠에서 재사용하기 전에 예제의 안내를 확인합니다.

| 예제 | 콘텐츠 | 동작 |
|---------|---------|--------------|
| [회전하는 큐브](/lua/examples/funny-cube/) | 프롭 | 프롭을 임의의 축을 중심으로 회전시키고 위치를 옮깁니다. |
| [홈 인스턴스의 게임 오브젝트 비활성화](/lua/examples/instances-disable-go-in-home/) | 모든 유형 | 홈 인스턴스에 있는 동안 오브젝트를 숨깁니다. |
| [물에서 텔레포트](/lua/examples/player-teleport-away-from-water/) | 월드 | 플레이어가 물에 완전히 잠기면 텔레포트합니다. |
| [엄지를 들어 플레이어 띄우기](/lua/examples/player-thumbs-up-launch/) | 월드 | 양손의 엄지를 들어 올리는 동작을 하면 플레이어를 위로 띄웁니다. |
| [아바타 착용자 시점의 레이캐스트](/lua/examples/viewpoint-raycast/) | 아바타 | 착용자의 시점에서 레이캐스트를 실행합니다. |
| [플레이어 프로필 및 아바타 이미지](/lua/examples/player-profile-picture/) | 모든 유형 | 두 평면에 플레이어 자신의 프로필 이미지와 아바타 이미지를 표시합니다. |
| [데이터 저장](/lua/examples/persistence/) | 월드 | 플레이어의 컴퓨터에 설정과 진행 상황을 저장하고 불러옵니다. |
| [런타임 메시 생성 (흔들리는 큐브)](/lua/examples/runtime-mesh-gen/) | 월드 | 코드로 메시를 생성하고 애니메이션을 적용합니다. |
| [스크립트에 커스텀 이벤트 보내기](/lua/examples/sending-events-to-a-script/) | 모든 유형 | 다른 스크립트의 함수를 호출합니다. |

예제를 테스트하려면 CCK로 콘텐츠를 업로드하고 public-scripting 또는 public-nightly 브랜치의 게임에서 로드합니다. 스크립트의 `print` 출력과 오류는 메인 메뉴의 Lua 콘솔과 `Player.log`에 표시됩니다. 오류로 중단된 스크립트는 프롭을 다시 소환하거나 아바타를 다시 로드하거나 월드에 다시 입장할 때까지 실행되지 않습니다.
