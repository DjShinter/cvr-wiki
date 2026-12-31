---
title: "Lookalike"
description: "아바타가 표시되지 않을 때 다른 플레이어에게 보이는 Lookalike(ChilloutVR 서버에서 업로드된 아바타마다 생성하는 모델), 대체 모델, 이름표 상태, Lookalike 설정, 플레이어의 선택 항목과 테스트 방법을 설명합니다."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "f67e0101e231"
---

Lookalike는 ChilloutVR 서버에서 업로드된 아바타를 바탕으로 만드는 경량 복제 모델입니다. 아바타를 다운로드하는 중이거나 거리에 따라 숨겨진 경우, 상대방의 필터에 의해 차단된 경우, 상대방의 플랫폼에 맞는 버전이 없는 경우 등 아바타 자체가 표시되지 않을 때 다른 플레이어의 게임에서 대신 표시합니다. Unity에서 별도로 설정할 항목은 없지만 다른 플레이어에게 Lookalike를 제공할지는 직접 결정할 수 있으므로, 어떤 요소가 표시되는지 알아두면 좋습니다.

## Lookalike의 구성 [#what-a-lookalike-is]

CCK 4.0.3-Preview.2에는 Lookalike 관련 컴포넌트나 설정이 없습니다. 업로드하면 서버에서 Lookalike를 생성합니다. 아바타를 착용하면 해당 Lookalike를 표시할 수 있는 각 플레이어의 게임에서 다른 콘텐츠와 마찬가지로 다운로드하므로, 아바타 자체가 표시되지 않을 때 바로 사용할 수 있습니다. 용량 제한은 원본 아바타에만 적용되므로 상대방의 용량 제한을 초과하는 아바타라도 Lookalike는 다운로드됩니다.

Lookalike에는 최대 세 가지 디테일 단계가 있습니다. 각 단계는 메시 하나와 최대 8192 × 8192픽셀의 압축 텍스처 하나로 구성됩니다. 휴머노이드 아바타의 메시는 원본 아마추어를 복제한 리그에 스키닝되며, Generic 아바타는 정적 모델로 만들어집니다. 파일에는 시점과 음성 지점도 저장됩니다.

게임은 Lookalike를 렌더링할 때 자체 셰이더만 사용하며 아바타의 머티리얼은 사용하지 않습니다. 월드의 조명과 라이트 프로브가 적용되고 반사 프로브는 적용되지 않습니다. PC에서는 가장 높은 디테일 단계에 전체 셰이딩이 적용되며 실시간 그림자를 드리우고 받습니다. 나머지 두 단계와 Android의 모든 단계에는 버텍스 단위 조명이 적용되며 그림자는 없습니다. 다른 플레이어의 Lookalike는 원격 아바타와 같은 `PlayerNetwork` 레이어(10)에 렌더링되므로 다른 플레이어를 비추는 거울과 카메라에도 표시됩니다.

## 다른 플레이어에게 표시되는 조건 [#when-other-players-see-it]

각 클라이언트에서는 아바타가 표시되지 않는 원격 플레이어마다 Lookalike, 대체 모델, Generic 대체 모델 중 하나를 선택해 표시합니다. 대체 모델은 게임에 내장된 모델로, 해당 플레이어의 주 색상과 보조 색상이 적용되고 Lookalike와 같은 방식으로 움직입니다.

| 상대방의 클라이언트에서 발생한 상황 | 상대방에게 보이는 모습 |
| --- | --- |
| 아바타가 다운로드 대기 중이거나 다운로드 또는 준비 중인 경우, 상대방의 사본이 착용자의 클라이언트를 기다리는 경우 | 착용자의 Lookalike |
| Avatar Distance Disabling(Disable Avatars at Distance 또는 Max Shown Avatar Limit)에 의해 아바타가 숨겨진 경우, Unload Hidden Avatars After에 의해 언로드된 뒤에도 동일 | 착용자의 Lookalike. 상대방의 시야에 들어오거나 Cull Avatars by View가 꺼져 있을 때 표시됩니다. |
| 상대방의 시야 밖에 있어 Cull Avatars by View에 의해 숨겨진 경우 | 표시되는 모델 없음 |
| 상대방의 Show Avatars for 설정, 다운로드 또는 압축 해제 후 용량 제한, Flashing Effects, Screen Effects 또는 Jumpscare 태그 필터에 의해 아바타가 차단된 경우 | 착용자의 Lookalike |
| 상대방이 사용할 수 있는 버전이 없는 경우(예를 들어 Android에서 PC 전용 아바타를 보는 경우), 해당 게임에서 업로드된 아바타를 사용할 수 없는 경우, 서버에서 아직 처리 중인 경우 | 착용자의 Lookalike |
| 상대방이 플레이어나 아바타에 Force Lookalike를 선택한 경우 | 착용자의 Lookalike |
| 사용할 수 있는 Lookalike가 없는 경우. 예를 들어 제공 설정을 꺼서 전송되지 않았거나 파일을 다운로드하거나 읽지 못한 경우 | 대체 모델 |
| 상대방의 Show Lookalikes for 설정에 착용자가 포함되지 않는 경우 | 대체 모델 |
| 상대방이 아바타를 강제로 숨긴 경우 | 대체 모델 |
| 성인 콘텐츠 또는 Explicit, Suggestive, Violence, Gore, Horror 태그 때문에 아바타가 차단되었고, 해당 베이크에 원본 아바타의 태그에 해당하는 요소가 없다고 표시하지 않은 경우 | 대체 모델 |
| 아바타가 삭제되었거나 서버 처리가 일시 중지된 경우 | 대체 모델 |
| Build & Test 아바타를 착용하거나 자신의 Lookalike를 미리 보고 있는 경우 | 대체 모델(서버에서 Lookalike를 전송한 경우에만 Lookalike) |
| 상대방의 아바타 사본 로드에 실패했거나 서버 처리에 실패한 경우, 착용자의 클라이언트에서 아바타 로드 실패를 보고한 경우 | 붉은 홀로그램 형태의 대체 모델 |

아바타가 로드되는 동안 Lookalike가 대신 표시되지 않으면(상대방의 설정에서 착용자가 제외되었거나, 아바타의 Lookalike가 없거나, Lookalike 자체가 로드 중인 경우) 대체 모델이 홀로그램 형태로 표시됩니다.

Generic 아바타를 착용했거나 착용자의 클라이언트에서 IK를 구성하지 못한 경우, 상대방의 게임은 휴머노이드 Lookalike나 대체 모델을 착용자의 키에 맞게 크기를 조절한 게임 내 Generic 대체 모델로 교체합니다([크기 조절과 컬링](/avatars/scaling-and-culling) 참고). Generic 아바타에서 생성한 Lookalike는 그대로 사용하며, 로드 실패를 나타내는 붉은 홀로그램은 교체하지 않습니다.

아바타를 이미 착용한 상태에서 Lookalike를 사용할 수 있게 되면 서버에서 전송하는 즉시 상대방의 게임에서 해당 모델로 전환됩니다. 상대방의 컬링 설정으로 아바타가 숨겨진 동안에는 아바타 다운로드도 보류되므로 다시 범위 안에 들어갈 때까지 Lookalike로 표시됩니다.

## 움직임 [#how-it-moves]

Lookalike는 매 프레임 착용자의 네트워크 IK 데이터에 따라 자세를 갱신합니다. 손가락을 포함한 휴머노이드 본은 상대방의 게임에서 수신한 자세를 따릅니다. 골반도 네트워크 자세를 따르지만 착용자의 클라이언트에서 새로운 모델을 적용한 직후 잠시 기준 위치를 유지합니다. 머리카락, 꼬리, 귀, 치마, 액세서리 등 휴머노이드 리그에 포함되지 않는 본은 기준 자세를 유지합니다.

Lookalike에는 블렌드셰이프가 없으므로 표정, 비짐, 눈 깜박임, 시선 이동은 표시되지 않습니다. 원본 아바타의 토글, 머티리얼 애니메이션, 파티클, 조명, 오디오, Dynamic Bones, Magica Cloth, 컨스트레인트, 스크립트도 동작하지 않습니다.

손가락은 네트워크 IK에서 아바타의 손가락 자세를 복사하므로 손동작 애니메이션이나 손가락 추적이 아바타의 손가락에 적용된 모습이 그대로 표시됩니다. 단, 상대방의 게임에서 손가락 데이터를 수신하는 동안에만 가능하므로 상대방의 시야에 들어오고 충분히 가까워야 합니다. 거리나 순위에 따라 숨겨져 Lookalike로 표시되는 플레이어의 경우 상대방의 게임에서 몸의 자세 데이터만 요청하므로 손가락은 더 이상 따라 움직이지 않습니다. 손동작 자체에 관한 내용은 [손동작](/avatars/hand-gestures)에서 다룹니다.

Lookalike의 크기는 착용자의 현재 눈높이를 따르므로 범용 아바타 크기 조절이 적용됩니다. Generic 아바타에서 생성한 Lookalike는 착용자의 키에 맞게 크기가 조절되는 정적 모델입니다. Lookalike가 표시되는 동안 이름표는 모델의 머리 위에 표시되고, 음성과 시점도 모델의 머리를 따라갑니다.

## 디테일 단계 [#detail-levels]

어떤 단계로 표시될지는 상대방의 화면에서 Lookalike가 얼마나 크게 보이는지에 따라 달라집니다. 컬링 판정에 포함되는 카메라 중 가장 가까운 카메라를 기준으로 Lookalike 전체 높이가 화면 높이에서 차지하는 비율을 사용합니다([컬링 판정에 사용하는 카메라](/avatars/scaling-and-culling#cameras-that-count) 참고).

| | PC | Android |
| --- | --- | --- |
| 가장 높은 디테일 단계 | 화면 높이의 약 6%부터 | 약 18%부터 |
| 중간 단계 | 약 2%부터 | 약 6%부터 |
| 가장 낮은 단계 | 그 미만 | 그 미만 |
| 가장 높은 단계로 동시에 표시할 수 있는 Lookalike 수 | 제한 없음 | 20 |
| 전체 셰이딩 및 실시간 그림자 | 가장 높은 디테일 단계 | 없음 |
| Lookalike 생성에 할당된 프레임당 시간 | 2 ms | 1 ms |

게임은 먼저 디테일이 낮은 두 단계를 로드합니다. 화면에서 Lookalike가 충분히 커졌을 때만 가장 높은 단계를 로드하며, 마지막으로 필요했던 시점에서 약 10초가 지나면 다시 해제합니다. 따라서 Lookalike에 가까이 다가가도 더 선명해지기까지 시간이 조금 걸릴 수 있으며, 인스턴스에 사람이 많으면 새로운 Lookalike가 표시되기까지 몇 프레임이 걸릴 수 있습니다.

## 콘텐츠 태그와 필터 [#content-tags-and-filters]

상대방의 게임은 아바타를 표시하지 않는 이유가 모두 다음 범위에 속할 때만 Lookalike를 사용합니다. 아바타를 로드 중이거나 Avatar Distance Disabling에 의해 숨겨진 경우, Show Avatars for 설정, 다운로드 또는 압축 해제 후 용량 제한, Flashing Effects, Screen Effects 또는 Jumpscare 태그 필터, 호환되지 않거나 아직 처리 중인 업로드, Build & Test 아바타나 Lookalike 미리보기, Force Lookalike가 이에 해당합니다. 또한 상대방이 Force Lookalike로 강제 표시하도록 설정한 경우가 아니라면 상대방의 Show Lookalikes for 설정에 착용자가 포함되어야 합니다.

성인 콘텐츠 차단(아바타에 `Explicit` 또는 `Gore` 태그가 있고 상대방이 성인 콘텐츠를 꺼 둔 경우)과 `Explicit`, `Suggestive`, `Violence`, `Gore`, `Horror` 태그 필터는 Lookalike도 숨깁니다. 단, 현재 베이크에 원본 아바타의 태그에 해당하는 요소가 없다고 표시한 경우에는 이러한 이유로 아바타가 차단되어도 Lookalike가 표시됩니다. 강제로 숨긴 상대방이나 아바타 사본을 로드하지 못한 상대방에게는 항상 대체 모델이 표시됩니다.

공식 Lookalike 문서에는 콘텐츠 태그가 하나라도 차단되면 Lookalike도 숨겨진다고 나와 있습니다. 현재 게임 빌드에서는 Explicit, Suggestive, Violence, Gore, Horror에 해당하는 설명이며, 상대방이 Flashing Effects, Screen Effects 또는 Jumpscare를 차단한 경우에는 Lookalike가 계속 표시됩니다. 필터를 확인하는 전체 순서는 [콘텐츠 필터링](/cck/content-filtering#mature-content-and-content-tags)에 나와 있습니다.

## 플레이어의 선택 항목 [#what-players-choose]

| 선택 항목 | 위치 | 동작 |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters(`ContentFilterLookalikes`로 저장) | Nobody, Friends, Everyone(기본값) 중에서 선택합니다. Friends는 아바타를 착용한 플레이어가 로컬 플레이어의 친구인 경우를 뜻합니다. 대상에서 제외된 플레이어는 Lookalike가 표시될 상황에 대체 모델로 표시됩니다. 이 설정이나 친구 목록이 바뀌면 인스턴스의 모든 플레이어에게 즉시 적용됩니다. |
| Avatar Visibility | Quick Menu의 플레이어 페이지 | Force Hide, Force Lookalike, Use Content Filter(기본값), Force Show 중에서 선택합니다. |
| 아바타별 Self Moderation 선택 항목 | 해당 아바타의 Self Moderation 설정 | 동일한 Lookalike 표시 옵션이 있으며, 해당 아바타를 착용한 모든 플레이어에게 적용됩니다. 플레이어별 선택이 아바타별 선택보다 우선합니다. |
| Avatar Distance Disabling | Settings, Content Filters | 이 기능에 의해 숨겨진 아바타는 Lookalike로 표시됩니다. 새 설정에서는 친구를 포함해 25 m 기준으로 기능이 켜져 있습니다([크기 조절과 컬링](/avatars/scaling-and-culling#why-an-avatar-gets-culled) 참고). |
| Highlight Players As Capsule | 플레이어 설정(`GeneralPlayerHighlightCapsule`, 기본적으로 꺼짐, Android에서는 항상 켜짐) | 플레이어를 가리키면 아바타 대신 캡슐이 강조 표시됩니다. Lookalike나 대체 모델로 표시되는 플레이어는 항상 캡슐이 강조 표시됩니다. |

Force Lookalike를 선택하면 Show Lookalikes for 설정에서 제외된 플레이어도 항상 Lookalike로 표시되고 상태는 Lookalike로 나타납니다. 해당 아바타는 로컬 클라이언트에 다운로드되지 않습니다. 단, 성인 콘텐츠에는 예외가 있습니다. 아바타에 `Explicit` 또는 `Gore` 태그가 있고 성인 콘텐츠를 꺼 두면 상태가 Mature로 나타납니다. 소유자가 베이크에 아바타의 태그에 해당하는 요소가 없다고 표시했고 Show Lookalikes for 설정에 착용자가 포함된 경우에만 Lookalike가 표시되며, 그 밖에는 대체 모델이 표시됩니다. Force Hide는 대체 모델과 Self Moderation 상태를 표시하고, Force Show는 아바타가 로드되면 Shown 상태를 추가합니다.

## 이름표 상태 [#the-nameplate-status]

플레이어의 이름표에는 아바타가 표시되지 않는 이유와 로드 진행 상황이 짧은 상태 문구로 나타납니다. 이름표 자체가 표시되는 동안에만 상태가 나타나므로 플레이어가 시야 안에 있고 25 m 이내에 있어야 합니다. 로드된 아바타가 거리에 따라 숨겨진 플레이어에게는 별도의 상태가 표시되지 않습니다. 단, Force Show로 강제 표시한 경우(Shown)나 대신 표시할 Lookalike를 아직 로드 중인 경우(Loading)에는 상태가 표시됩니다. 게임에 표시되는 문구는 다음과 같습니다.

| 상태 | 표시 조건 |
| --- | --- |
| Queued | 아바타 다운로드가 순서를 기다리거나 플레이어가 다시 범위 안에 들어오기를 기다리는 중입니다. |
| Downloading N% | 아바타를 다운로드하는 중입니다. |
| Loading | 아바타의 다운로드가 끝나고 표시 준비 중이거나, 대신 표시할 Lookalike를 로드하는 중입니다. |
| Waiting for wearer | 아바타 사본의 준비가 끝났으며 착용자의 클라이언트에서 아바타를 로드하고 자세와 아바타 설정을 전송하기를 기다리고 있습니다([AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping#how-values-reach-other-players) 참고). |
| Processing | ChilloutVR 서버에서 아직 아바타를 처리하는 중입니다. |
| Processing paused | 유지 보수로 인해 서버 처리가 일시 중지되었습니다. |
| Failed to load | 번들을 로드하지 못했거나 표시 준비 중 오류가 발생한 경우(예를 들어 Lua 또는 WASM 스크립트가 30초 이내에 초기 설정을 마치지 못함), 서버 처리에 실패한 경우 또는 착용자의 클라이언트에서 아바타 로드 실패를 보고한 경우입니다. |
| Removed | 더 이상 사용할 수 없는 아바타입니다. |
| Incompatible | 상대방이 사용할 수 있는 버전이 없거나(플랫폼 불일치, 지원되지 않는 버전, 유효한 키 없음), 해당 플레이어가 Build & Test 아바타를 착용했거나 Lookalike를 미리 보는 중입니다. |
| Download size, Decompressed size | 아바타가 상대방의 다운로드 또는 압축 해제 후 용량 제한을 초과합니다. |
| Mature | 아바타에 `Explicit` 또는 `Gore` 태그가 있으며 상대방이 성인 콘텐츠를 꺼 둔 상태입니다. |
| Lookalike | 상대방이 Force Lookalike를 선택했습니다. |
| Self Moderation | 상대방이 플레이어나 아바타를 강제로 숨겼습니다. |
| Visibility | 상대방의 Show Avatars for 설정에 의해 숨겨졌습니다. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | 상대방이 필터링하는 태그입니다. |
| Shown | 상대방이 Force Show를 선택했으며 아바타의 로드가 끝났습니다. |
| Not logged in | 로그인 룸에서 자신의 이름표에 표시됩니다. |

해당하는 이유가 여러 개이면 Self Moderation, Visibility, 위 표의 태그 순서로 가장 먼저 해당하는 상태를 표시하고 ` +`를 덧붙입니다. 예를 들어 `Visibility +`로 표시됩니다.

## 자신의 Lookalike 설정 [#your-lookalike-settings]

직접 업로드한 아바타의 상세 페이지에는 Lookalike 패널이 있습니다. 다른 사람의 아바타에는 이 패널이 없습니다. 패널에는 게임이 약 5초 이내에 로드할 수 있었던 가장 높은 디테일 단계의 Lookalike가 기준 자세로 표시되며, 드래그해서 회전시킬 수 있습니다. 두 가지 설정을 켜거나 끌 수 있으며, ChilloutVR 서버에 해당 아바타별로 저장됩니다. 아래 항목 이름은 공식 문서의 표기를 따릅니다.

| 설정 | 동작 |
| --- | --- |
| Show my Lookalike to others | 다른 플레이어에게 Lookalike를 제공할지 결정합니다. 끄면 상대방에게 전송되지 않으므로 Lookalike가 표시될 상황에 대체 모델이 표시됩니다. |
| My Lookalike has none of my avatar's tags | 아바타의 성인 콘텐츠 또는 Explicit, Suggestive, Violence, Gore, Horror 태그 때문에 대체 모델을 보게 될 플레이어에게도 Lookalike를 표시하도록 허용합니다. 베이크마다 따로 설정됩니다. |

저장하면 다음 메시지 중 하나가 표시됩니다.

| 메시지 | 의미 |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | 저장되었습니다. 같은 인스턴스에 이미 들어와 있는 플레이어에게는 아바타를 바꾸거나 인스턴스에 다시 들어간 뒤에 변경 사항이 전달됩니다. |
| This lookalike was replaced. Check the new preview before confirming. | 확인하고 있던 베이크가 더 최신 베이크로 교체되었습니다. 패널에는 새 베이크가 표시됩니다. |
| Could not save lookalike settings. | 저장에 실패했습니다. |
| Unable to load your lookalike settings. Try again. | 패널에서 설정을 가져오지 못했습니다. |

게임 자체에서는 새로운 베이크를 요청할 수 없습니다. 서버에서 Lookalike를 베이크하는 방식, Community Hub에서 새 베이크를 요청하는 방법, 제대로 베이크되지 않는 머티리얼은 공식 [Lookalike](https://docs.chilloutvr.net/cck/avatar/lookalikes/) 문서에 나와 있습니다.

## 자신의 Lookalike 착용 [#wearing-your-lookalike]

패널에서 Wear Lookalike를 선택하면 자신의 클라이언트에서만 해당 아바타의 Lookalike를 착용할 수 있어, 거울을 보며 움직임을 확인할 수 있습니다. 업로드한 아바타를 착용하고 로드까지 끝난 상태여야 합니다. 게임은 설정을 다시 가져오고 가장 높은 디테일 단계를 최대 5초 동안 기다린 뒤 아바타를 IK로 제어되는 휴머노이드 리그의 Lookalike로 교체합니다(Generic 아바타의 Lookalike는 정적 모델로 착용). 이때 "Wearing lookalike locally" 메시지가 표시됩니다.

| 메시지 | 의미 |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | 업로드된 아바타를 착용하지 않았거나 아직 로드 중인 경우, Build & Test 아바타를 착용한 경우 또는 이미 미리 보는 중인 경우입니다. |
| No owner preview is available for this avatar on this platform. | 게임에서 Lookalike 설정을 가져오지 못했거나 현재 플랫폼에 맞는 해당 아바타의 Lookalike가 없습니다. |
| The lookalike changed. Review the new bake first. | 패널을 연 뒤 베이크가 변경되었습니다. 이제 패널에 새 베이크가 표시됩니다. |
| Could not load the owner preview. | 미리보기를 시작하는 중 오류가 발생했습니다. |
| Failed to wear the lookalike. | 파일을 로드하지 못했거나 리그를 구성하지 못했습니다. 리그 구성에 실패하면 원래 아바타를 다시 로드합니다. |

미리보기 중에는 다른 플레이어에게 로컬 테스트 중인 상태로 표시됩니다. 착용자의 플레이어 색상이 적용된 대체 모델과 Incompatible 상태가 표시되며 아바타 설정은 전달되지 않습니다. Reload Avatar를 선택하면 이전에 착용하던 아바타를 다시 로드하면서 미리보기가 종료됩니다. 다른 아바타로 바꿔도 종료됩니다.

## 자신의 아바타를 로드하는 동안의 모습 [#your-own-avatar-while-it-loads]

자신의 아바타를 다운로드하고 로드하는 동안에는 플레이어 색상이 적용된 홀로그램 형태의 대체 모델을 착용합니다. IK로 제어되는 휴머노이드 리그를 사용하며 모델이 전환되어도 설정한 키가 유지됩니다. 자신의 이름표에는 Queued, Downloading N%, Loading 상태가 나타납니다. 자신의 클라이언트에서 어떤 이유로든 아바타를 로드하지 못하거나 차단한 경우에는 붉은 홀로그램 형태의 대체 모델을 착용합니다. 단, 로그인 룸에서는 일반적인 대체 모델이 표시되고 상태는 Not logged in으로 나타납니다. 자신의 아바타에는 자신이 설정한 용량 제한이 적용되지 않습니다.

데스크톱에서는 로드 중에 사용하는 대체 모델을 착용한 동안 기존 시점을 기준으로 한 시야의 오프셋이 유지됩니다. 새 아바타의 로드가 끝나면 해당 아바타의 시점으로 부드럽게 이동합니다.

## 베이크에 표시되는 요소 [#what-a-bake-can-show]

Lookalike의 외형은 전적으로 베이크 결과에 따릅니다. 각 단계의 텍스처 하나를 게임 자체 셰이더로 렌더링합니다. 실행 중에 원본 아바타의 셰이더, 블렌드셰이프 또는 애니메이션이 필요한 요소는 표시할 수 없으며, 파티클이나 스크립트가 그리는 요소도 마찬가지입니다. Generic 아바타에도 Lookalike가 생성되며 정적 모델로 표시됩니다.

태그 설정은 베이크별로 저장되므로 패널에서 확인한 베이크에 적용됩니다. Lookalike가 없거나 사용할 수 없거나 손상된 경우에는 대체 모델이 표시됩니다. 상대방의 플랫폼에 맞는 아바타 버전이 없더라도 사용할 수 있는 Lookalike가 있다면 상대방에게 표시됩니다.

## 포인터, 강조 표시, 스크립트 [#pointers-highlighting-and-scripts]

로컬 클라이언트에서 Lookalike나 대체 모델로 표시되는 플레이어에게는 원본 아바타의 콜라이더, 포인터, 접촉 컴포넌트가 없습니다. 게임에서도 대체용 모델에 이러한 요소를 추가하지 않습니다. 플레이어 캡슐만 남으므로 아바타가 표시될 때까지 해당 플레이어의 손이나 머리로 로컬 클라이언트의 트리거 또는 접촉 컴포넌트를 작동시킬 수 없습니다. 자신의 아바타를 로드하는 동안 착용하는 대체 모델은 휴머노이드 리그이며 게임에서 생성한 접촉 컴포넌트도 적용됩니다.

스크립트에서는 해당 클라이언트에서 아바타를 로드하지 않은 플레이어의 아바타를 가져올 수 없습니다. 아바타가 로드 중이거나 착용자를 기다리는 경우, 차단되거나 필터링된 경우, Lookalike로 강제 표시된 경우, 너무 오래 숨겨져 언로드된 경우에는 WASM의 `Player.GetWornAvatar()`가 `null`을 반환합니다. 오직 거리나 순위에 따라 숨겨져 Lookalike로 표시되는 플레이어의 경우 아바타가 언로드될 때까지 루트가 비활성화된 원본 아바타를 반환합니다([Animator 파라미터](/avatars/animator-parameters#scripting-view) 참고). Lua의 아바타 로드 및 제거 이벤트는 실제 아바타에 대해서만 발생하며 Lookalike나 대체 모델에 대해서는 발생하지 않습니다. 원격 플레이어의 시점과 음성 지점(WASM의 `Player.GetViewPoint()`와 `GetVoicePoint()`)은 Lookalike가 표시되는 동안 그 모델의 머리를 따라갑니다.

## 로그 줄 [#log-lines]

Lookalike가 표시되지 않거나 착용할 수 없는 이유는 `Player.log`([게임 로그](/logs/) 참고)의 다음 로그에서 확인할 수 있습니다.

| 로그 줄 | 의미 |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | 다운로드한 파일을 복호화하거나 읽지 못했습니다(Lookalike 다운로드에 실패한 경우 대신 `Unable to finish download job for lookalike/<id>`가 기록됩니다). 이유로는 `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>`, `Lookalike file ended early` 등이 있습니다. Lookalike를 처음 로드할 때 발생하면 로그를 기록한 클라이언트에 대체 모델이 표시되며, 나중에 가장 높은 디테일 단계를 로드할 때 발생하면 낮은 디테일 단계가 유지됩니다. |
| `Lookalike for avatar <id> could not be created: <reason>` | 파일은 읽었지만 특정 디테일 단계를 구성하지 못했습니다. 위와 같은 규칙이 적용됩니다. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (또는 `its rig could not be built`) | Wear Lookalike에 실패했습니다. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Wear Lookalike에 필요한 리그를 구성하지 못했습니다. 예를 들어 `its file has no usable humanoid`가 해당합니다. |
| `Could not display lookalike: <reason>` | Lookalike 패널에서 미리보기에 실패했습니다. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | 서버에서 처리에 실패한 아바타를 통지했습니다. 문제를 보고할 때 작업 ID를 함께 전달합니다. |

## 테스트 [#testing]

1. 업로드한 아바타의 상세 페이지에서 Lookalike 패널을 열고 미리보기 모델을 회전시켜 베이크 결과를 확인합니다.
2. Wear Lookalike를 누르고 거울 앞에서 움직이면서 Lookalike가 어떻게 굽혀지는지 확인합니다.
3. 아바타를 다시 로드한 뒤 두 번째 클라이언트나 친구와 함께 인스턴스에 들어갑니다. 상대방의 Quick Menu에서 착용자의 Avatar Visibility를 Force Lookalike로 설정하고 Lookalike 상태와 모델이 표시되는지 확인합니다. 상대방 가까이에서 손동작을 취해 보면 Lookalike의 손가락이 원본 아바타를 따라 움직이고 얼굴은 움직이지 않습니다.
4. 아바타에 콘텐츠 태그가 있다면 해당 태그를 차단하는 계정에서 태그 설정을 바꾸기 전과 후를 비교합니다. 저장된 변경 사항은 아바타를 바꾸거나 인스턴스에 다시 들어간 뒤에만 다른 플레이어에게 전달됩니다.
5. Avatar Visibility를 다시 Use Content Filter로 설정합니다.

## 관련 문서 [#related]

거리 기준 숨김과 Generic 아바타는 [크기 조절과 컬링](/avatars/scaling-and-culling), 필터와 판정 순서는 [콘텐츠 필터링](/cck/content-filtering), 테스트 중 다른 플레이어에게 보이는 모습은 [테스트와 성능 도구](/cck/testing-and-performance#local-test-avatars-and-other-players)에 나와 있습니다.
