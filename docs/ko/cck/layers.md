---
title: "레이어"
description: "ChilloutVR에서 예약한 Unity 레이어, 프롭에서 사용할 수 있는 레이어, 월드 로드 시 예약 레이어의 처리 방식, 월드 충돌 매트릭스와 카메라 전용 레이어를 설명합니다."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "085a62459203"
---

ChilloutVR은 Unity의 32개 레이어 대부분을 정해진 용도로 사용합니다. 콘텐츠에서 사용할 수 없는 레이어에 오브젝트를 배치하면 게임이 다른 레이어로 옮깁니다. 월드의 충돌 처리, 플레이어만 막는 장벽, 특정 레이어에 있어야 하는 프롭이나 휴대용 카메라에만 보일 오브젝트를 만들 때 이 규칙을 알아 두어야 합니다.

## 레이어 목록 [#the-layer-table]

CCK는 프로젝트의 Tag Manager에 레이어 이름을 기록합니다. 6번부터 15번까지는 항상 CCK에서 지정한 이름으로 되돌리고 16번부터 31번까지는 직접 지정한 이름을 유지합니다. 스크립트에서는 `CVRLayers`(Lua에서는 `CVR.CVRLayers`, WASM에서는 `CVRLayers`, 소속 네임스페이스는 `CVR`)에서 레이어 번호를 가져옵니다. 13번부터 15번까지는 CCK와 이름이 다르므로 표에 두 가지 이름을 모두 표시합니다.

| 번호 | CCK 프로젝트의 이름 | 스크립트의 `CVRLayers` 이름 | 용도 | 프롭에서 사용 가능 |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | 일반 지오메트리에 사용합니다. 허용되지 않는 레이어에 있는 오브젝트는 이곳으로 옮겨집니다. | 가능 |
| 1 | `TransparentFX` | `TransparentFX` | Unity 내장 레이어입니다. | 가능 |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | 레이캐스트에 감지되지 않습니다. [Gravity Zone](/cck/components/gravity-zone)의 트리거가 이 레이어에 배치됩니다. 아바타와 프롭의 파티클은 이 레이어와 충돌하지 않습니다. | 가능 |
| 3 | (비어 있음) | `Layer3` | 게임에서 사용하지 않습니다. | 불가 |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume)의 트리거가 배치되는 레이어입니다. | 가능 |
| 5 | `UI` | `UI` | 월드와 프롭의 UI에 사용합니다. 휴대용 카메라에는 이 레이어 전용 토글이 있습니다. | 가능 |
| 6 | `PassPlayer` | `PassPlayer` | `Default`의 오브젝트를 막고 플레이어는 통과시킵니다. | 가능 |
| 7 | `BlockPlayer` | `BlockPlayer` | 플레이어를 막고 `Default`의 오브젝트는 통과시킵니다. | 가능 |
| 8 | `PlayerLocal` | `PlayerLocal` | 로컬 아바타와 로컬 플레이어의 충돌에 사용합니다. | 불가 |
| 9 | `PlayerClone` | `PlayerClone` | 게임에서 예약한 레이어입니다. | 불가 |
| 10 | `PlayerNetwork` | `PlayerNetwork` | 다른 모든 플레이어의 아바타에 사용합니다. | 불가 |
| 11 | `MirrorReflection` | `MirrorReflection` | 거울의 Reflect Players 프리셋에 포함됩니다. 플레이어 카메라에서도 렌더링합니다. | 가능 |
| 12 | `Camera Only` | `CameraOnly` | 휴대용 카메라에는 보이고 플레이어의 시야에는 보이지 않습니다(아래 설명 참조). | 가능 |
| 13 | `CVRReserved1` | `CVRReserved2` | 게임 자체의 포스트 프로세싱 볼륨에 사용합니다. | 불가 |
| 14 | `CVRReserved2` | `CVRReserved3` | 월드에 있는 거울들이 서로 반사하지 않도록 사용합니다. | 불가 |
| 15 | `CVRReserved3` | `UIInternal` | 게임 메뉴와 그 외 내부 UI에 사용합니다. | 불가 |
| 16번부터 31번 | `CVRContent1`부터 `CVRContent16` | `CVRContent1`부터 `CVRContent16` | 월드에서 자유롭게 사용할 수 있고 사용자 지정 충돌 매트릭스의 적용을 받습니다. | 불가 |

`PassPlayer`와 `BlockPlayer`의 동작은 게임 자체의 물리 설정에서 결정하므로 별도 컴포넌트를 사용하지 않습니다. 3인칭 카메라는 `PassPlayer`를 비롯해 2번, 4번, 8번부터 14번까지의 레이어를 통과합니다.

## 아바타 [#avatars]

아바타에서는 레이어를 선택할 수 없습니다. 복사본을 필터링할 때 로컬 아바타의 모든 GameObject는 `PlayerLocal`(8번), 다른 플레이어의 아바타는 `PlayerNetwork`(10번)로 이동합니다. 아바타 대신 표시되는 [Lookalike](/avatars/lookalikes)와 대체 모델에도 같은 규칙을 적용합니다. 로컬 아바타를 로드하거나 Lookalike를 미리 보는 동안 직접 착용하는 모델에는 `PlayerLocal`(8번)을, 다른 플레이어의 모델에는 `PlayerNetwork`(10번)을 사용합니다. 메뉴의 아바타 미리보기는 `Camera Only`(12번)에 배치하고 미리보기 카메라는 그 레이어만 렌더링합니다. 아바타 상세 정보에 있는 Lookalike 미리보기도 같은 방식으로 처리합니다.

## 프롭 [#props]

프롭은 0, 1, 2, 4, 5, 6, 7, 11, 12번 레이어만 사용할 수 있습니다. 프롭을 로드할 때 나머지 레이어에 배치된 오브젝트는 모두 `Default`로 이동합니다. 빌드한 프롭을 로드할 때 한 번만 검사하므로 나중에 스크립트로 설정한 레이어는 다시 검사하지 않습니다.

이전 릴리스 노트에는 `MirrorReflection`이 빠져 있지만 현재 게임 빌드의 허용 레이어에는 포함되어 있습니다.

## 월드 [#worlds]

월드는 게임 내부용으로 취급하는 9번(`PlayerClone`), 13번, 14번, 15번을 제외한 모든 레이어를 사용할 수 있습니다. 스크립트에서 `CVRLayers.IsInternalLayer(layer)`는 이 네 레이어에 대해서만 `true`를 반환합니다. 월드를 로드하면 씬의 오브젝트, 이후 월드에서 생성하는 프리팹, 지형의 나무 프로토타입 중 해당 레이어에 배치된 모든 오브젝트를 `Default`로 옮깁니다. 월드의 거울은 거울 컴포넌트 자체에서 14번 레이어에 배치합니다([CVR Mirror](/cck/components/cvr-mirror) 참조).

Lua에서도 런타임에 같은 규칙을 적용하므로 `GameObject.layer`에 내부 레이어를 설정하면 `InternalLayerUsedException` 예외가 발생합니다. 그 외의 레이어는 Lua에서 설정할 수 있습니다. 프롭과 아바타 역시 콘텐츠 로드 중에만 레이어를 검사하므로 나중에 설정할 수 있습니다. WASM 스크립트의 `GameObject.layer` 설정자는 이러한 검사를 하지 않습니다. 월드와 프롭의 스크립트에서는 스크립트가 속한 콘텐츠의 오브젝트에 모든 레이어를 설정할 수 있으므로 설정하기 전에 `CVRLayers.IsInternalLayer`로 검사합니다. 아바타 스크립트에서는 접근 검사가 있는 모든 호출과 마찬가지로 이 설정자에서 예외가 발생합니다([권한](/wasm/permissions#avatar-scripts) 참조).

## 충돌 매트릭스 [#the-collision-matrix]

게임에서 바꿀 수 있는 충돌 쌍에는 16번부터 31번까지의 콘텐츠 레이어가 하나 이상 포함되어야 합니다. 0번부터 15번까지 서로 간의 충돌은 항상 게임 자체의 물리 설정을 따르며 변경할 수 없습니다.

사용자 지정 매트릭스가 없으면 `UI`(5번)와 `UIInternal`(15번)을 제외한 모든 레이어가 16번부터 31번까지의 레이어와 충돌합니다. [CVR World](/cck/components/cvr-world)에서 Use Advanced Settings와 Use Custom Collision Matrix를 켜면 해당 레이어 쌍에 설정한 `collisionMatrix`를 적용합니다. CCK는 Capture Collision Matrix를 통해 프로젝트의 Physics 설정에서 값을 가져오므로 먼저 Unity의 Project Settings에서 매트릭스를 설정한 뒤 업로드 전에 캡처합니다.

| 매트릭스 항목 | 게임 내 효과 |
|------------|----------------|
| 임의의 레이어와 16번부터 31번까지의 충돌 | 설정한 표에 따라 충돌 여부를 결정합니다. |
| `PlayerLocal`(8번)과 16번부터 31번까지의 충돌 | 로컬 플레이어 컨트롤러와 3인칭 카메라가 해당 콘텐츠 레이어와 충돌할지도 함께 결정합니다. |
| 0번부터 15번까지 서로 간의 충돌 | 지정한 값을 무시하고 게임 자체의 설정을 유지합니다. |

월드를 로드할 때 매트릭스를 설정하고 고급 설정이 없는 월드를 로드하면 기본 매트릭스로 초기화합니다.

## 카메라와 Camera Only 레이어 [#cameras-and-the-camera-only-layer]

월드에 기준 카메라가 있어도 게임은 그 카메라의 컬링 마스크를 무시합니다. 플레이어 카메라에서는 12번(`Camera Only`), 13번, 15번을 제외한 모든 레이어를 렌더링합니다. 기준 카메라가 없으면 기본 마스크를 사용하며 이 세 레이어는 마찬가지로 제외합니다. 플레이어 카메라의 포스트 프로세싱에는 항상 13번 레이어의 게임 볼륨이 포함되며 12번 레이어의 볼륨은 사용하지 않습니다.

휴대용 카메라는 플레이어 카메라의 마스크를 기반으로 12번을 추가하고 15번을 제외합니다. `UI`(5번), `PlayerLocal`(8번), `PlayerClone`(9번), `PlayerNetwork`(10번)는 각각 별도 토글로 조작할 수 있으며 12번 레이어의 포스트 프로세싱 볼륨도 사용합니다. 경로 카메라도 12번을 추가하고 5번과 15번은 제외합니다.

따라서 `Camera Only`에 배치한 오브젝트는 휴대용 카메라와 그 경로 모드에서만 보입니다. 숨겨진 보조 오브젝트, 촬영 배경 또는 사진에만 적용되는 포스트 프로세싱 볼륨에 활용할 수 있습니다. 거울은 반사 마스크에 이 레이어가 포함되어 있을 때만 반사하며 CCK는 이 경우 경고를 표시합니다.

## 관련 문서 [#related]

로드 시 오브젝트를 다른 레이어로 옮기는 과정은 [콘텐츠 필터링](/cck/content-filtering)에, 거울의 레이어 처리 방식은 [CVR Mirror](/cck/components/cvr-mirror)에 나와 있습니다.
