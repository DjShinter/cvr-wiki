---
title: "레이어"
description: "ChilloutVR의 Unity 예약 레이어, 프롭에서 사용할 수 있는 레이어, 월드 로드 시 예약 레이어 처리, 월드 충돌 매트릭스 및 카메라 전용 레이어를 설명합니다."
tags: [cck, layers, worlds, props, avatars, physics]
source: "ABI_RC.Core.CVRLayers (Assembly-CSharp.dll)"
sourceHash: "f09bd8328f57"
---

ChilloutVR은 Unity 레이어 32개의 대부분에 고정된 용도를 부여하며, 콘텐츠에 허용되지 않는 레이어의 오브젝트는 다른 레이어로 옮깁니다. 월드 충돌이나 플레이어만 막는 장벽, 특정 레이어에 남아야 하는 프롭, 휴대용 카메라에만 보이는 오브젝트를 만들 때 레이어 규칙을 확인합니다.

## 레이어 목록 [#the-layer-table]

CCK는 프로젝트의 태그 관리자에 레이어 이름을 기록합니다. 6번부터 15번까지는 항상 CCK의 이름으로 되돌리며, 16번부터 31번까지는 프로젝트에 지정한 이름을 유지합니다. 13번부터 15번의 경우 게임의 `ABI_RC.Core.CVRLayers` 상수 이름이 조금 다르므로 두 이름을 모두 표에 표시합니다.

| 번호 | CCK 프로젝트 이름 | 게임 상수 | 용도 | 프롭 사용 |
|-------|-----------------------|---------------|----------------|---------------|
| 0 | `Default` | `Default` | 일반 지오메트리에 사용합니다. 허용되지 않는 레이어의 오브젝트가 이 레이어로 이동합니다. | 가능 |
| 1 | `TransparentFX` | `TransparentFX` | Unity 내장 레이어입니다. | 가능 |
| 2 | `Ignore Raycast` | `IgnoreRaycast` | 레이캐스트가 감지하지 않습니다. [Gravity Zone](/cck/components/gravity-zone) 트리거가 이 레이어에 있으며 아바타와 프롭의 파티클은 이 레이어와 충돌하지 않습니다. | 가능 |
| 3 | (비어 있음) | `Layer3` | 게임에서 사용하지 않습니다. | 불가 |
| 4 | `Water` | `Water` | [Fluid Volume](/cck/components/fluid-volume) 트리거가 사용하는 레이어입니다. | 가능 |
| 5 | `UI` | `UI` | 월드와 프롭의 UI에 사용합니다. 휴대용 카메라에서 별도로 표시 여부를 조절할 수 있습니다. | 가능 |
| 6 | `PassPlayer` | `PassPlayer` | `Default`는 막지만 플레이어는 통과합니다. | 가능 |
| 7 | `BlockPlayer` | `BlockPlayer` | 플레이어는 막지만 `Default`는 통과합니다. | 가능 |
| 8 | `PlayerLocal` | `PlayerLocal` | 로컬 아바타와 로컬 플레이어의 충돌에 사용합니다. | 불가 |
| 9 | `PlayerClone` | `PlayerClone` | 게임의 예약 레이어입니다. | 불가 |
| 10 | `PlayerNetwork` | `PlayerNetwork` | 다른 플레이어의 아바타에 사용합니다. | 불가 |
| 11 | `MirrorReflection` | `MirrorReflection` | 거울의 **Reflect Players** 프리셋에 포함됩니다. 플레이어 카메라에도 렌더링됩니다. | 가능 |
| 12 | `Camera Only` | `CameraOnly` | 아래 설명과 같이 휴대용 카메라에는 보이지만 플레이어의 시점에는 보이지 않습니다. | 가능 |
| 13 | `CVRReserved1` | `CVRReserved2` | 게임 자체의 포스트 프로세싱 볼륨에 사용합니다. | 불가 |
| 14 | `CVRReserved2` | `CVRReserved3` | 월드의 거울이 서로 반사하지 않도록 쓰는 레이어입니다. | 불가 |
| 15 | `CVRReserved3` | `UIInternal` | 게임 메뉴와 기타 내부 UI에 사용합니다. | 불가 |
| 16번부터 31번 | `CVRContent1`부터 `CVRContent16` | `CVRContent1`부터 `CVRContent16` | 월드에서 자유롭게 사용할 수 있으며 사용자 지정 충돌 매트릭스가 적용됩니다. | 불가 |

`PassPlayer`와 `BlockPlayer`의 동작은 컴포넌트가 아니라 게임의 물리 설정에서 결정합니다. 이 설정은 게임 코드에 포함되지 않으므로 릴리스 노트를 기준으로 설명합니다. 2024r174부터 `PassPlayer`는 `Ignore Raycast`와도 충돌하며, 게임 메뉴는 두 레이어와 충돌하지 않아 해당 레이어의 장벽에 가로막히지 않습니다. 3인칭 카메라는 `PassPlayer`와 2번, 4번, 8번부터 14번 레이어를 통과합니다.

## 아바타 레이어 [#avatars]

아바타의 레이어는 선택할 수 없습니다. 아바타 복사본을 필터링할 때 게임은 모든 GameObject를 로컬 아바타에서는 `PlayerLocal`(8번), 원격 아바타에서는 `PlayerNetwork`(10번)로 옮깁니다. 차단된 아바타 대신 표시하는 대체 아바타에도 같은 레이어를 적용합니다. 메뉴의 아바타 미리보기는 `Camera Only`(12번)에 두며, 미리보기 카메라는 이 레이어만 렌더링합니다.

## 프롭 레이어 [#props]

프롭에는 0, 1, 2, 4, 5, 6, 7, 11, 12번 레이어만 허용됩니다. `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`의 마스크로는 `6391`입니다. 프롭 번들을 필터링할 때 다른 레이어의 오브젝트는 모두 `Default`로 옮깁니다. 이 처리는 프리팹에 한 번 실행되므로 프롭을 구성하는 모든 오브젝트에 적용됩니다.

이전 릴리스 노트에는 `MirrorReflection`이 빠져 있었지만, 현재 게임 빌드에서는 허용됩니다.

## 월드 레이어 [#worlds]

월드는 게임 내부용으로 예약된 9번(`PlayerClone`), 13번, 14번, 15번을 제외한 모든 레이어를 사용할 수 있습니다. `CVRLayers.IsInternalLayer`는 정확히 이 네 레이어에서만 `true`를 반환합니다. 월드를 로드하면 씬, 나중에 월드가 생성할 프리팹, 지형의 나무 프로토타입에서 이 레이어에 있는 모든 오브젝트를 `Default`로 옮깁니다. 월드 거울은 거울 컴포넌트가 직접 14번 레이어에 배치합니다. 자세한 내용은 [CVR Mirror](/cck/components/cvr-mirror)에 나와 있습니다.

런타임의 Lua에서도 같은 규칙을 적용하므로 `GameObject.layer`에 내부 레이어를 설정하면 `InternalLayerUsedException` 예외가 발생합니다. 그 외의 레이어는 Lua에서 설정할 수 있으며, 프롭과 아바타도 허용 레이어 검사를 로드 시에만 수행하므로 같은 방식으로 설정할 수 있습니다.

## 충돌 매트릭스 [#the-collision-matrix]

게임에서 변경할 수 있는 충돌 쌍에는 16번부터 31번까지의 콘텐츠 레이어가 하나 이상 포함되어야 합니다. 0번부터 15번 사이의 충돌은 게임 자체의 물리 설정을 따르며 변경할 수 없습니다.

사용자 지정 매트릭스가 없으면 `UI` (5번)와 `UIInternal` (15번)을 제외한 모든 레이어가 16번부터 31번까지의 레이어와 충돌합니다. [CVR World](/cck/components/cvr-world)에서 **Use Advanced Settings**와 **Use Custom Collision Matrix**를 켜면 게임은 해당 충돌 쌍에 `collisionMatrix`를 적용합니다. CCK의 Capture Collision Matrix는 프로젝트의 Physics 설정에서 값을 복사하므로 Unity의 Project Settings에서 매트릭스를 구성하고 업로드 전에 캡처합니다.

| 매트릭스 항목 | 게임에서의 효과 |
|------------|----------------|
| 모든 레이어와 16번부터 31번까지의 충돌 | 표에 따라 `Physics.IgnoreLayerCollision`을 설정합니다. |
| `PlayerLocal` (8번)과 16번부터 31번까지의 충돌 | 로컬 플레이어 컨트롤러와 3인칭 카메라가 해당 콘텐츠 레이어에 충돌하는지도 결정합니다. |
| 0번부터 15번 사이의 충돌 | 매트릭스 값을 무시하고 게임 설정을 유지합니다. |

게임은 월드를 로드할 때 매트릭스를 설정하며, 고급 설정이 없는 월드를 로드하면 기본 매트릭스로 돌아갑니다.

## 카메라와 Camera Only 레이어 [#cameras-and-the-camera-only-layer]

월드에 기준 카메라가 있어도 게임은 해당 카메라의 컬링 마스크를 무시합니다. 플레이어 카메라는 12번(`Camera Only`), 13번, 15번을 제외한 모든 레이어를 렌더링합니다. 기준 카메라가 없으면 기본 마스크를 사용하며 역시 이 세 레이어를 제외합니다. 플레이어 카메라의 포스트 프로세싱에는 항상 13번 레이어의 게임 볼륨이 포함되며 12번 레이어의 볼륨은 읽지 않습니다.

휴대용 카메라는 플레이어 카메라의 마스크에 12번을 추가하고 15번을 제외합니다. `UI`(5번), `PlayerLocal`(8번), `PlayerClone`(9번), `PlayerNetwork`(10번)를 개별 설정으로 전환할 수 있으며, 12번 레이어의 포스트 프로세싱 볼륨을 읽습니다. 경로 카메라도 12번을 추가하지만 5번과 15번을 제외합니다.

따라서 `Camera Only`에 배치한 숨겨진 보조 오브젝트, 촬영 배경, 사진용 포스트 프로세싱 볼륨은 휴대용 카메라와 해당 카메라의 경로 모드에서만 보입니다. 거울은 반사 마스크에 이 레이어가 있을 때만 반사하며, CCK는 이 경우 경고를 표시합니다.

## 관련 문서 [#related]

로드 중 오브젝트의 레이어가 바뀌는 과정은 [콘텐츠 필터링](/cck/content-filtering)에, 거울의 레이어 처리는 [CVR Mirror](/cck/components/cvr-mirror)에 나와 있습니다.

## 소스 [#source]

`Assembly-CSharp.dll`의 관련 타입은 `ABI_RC.Core.CVRLayers`, `ABI_RC.Core.Util.ContentFiltering.ComponentHandlers`, `ABI.CCK.Components.CVRWorld`, `ABI_RC.Core.Player.PlayerSetup`, `ABI_RC.Systems.Camera.PortableCamera`입니다.
