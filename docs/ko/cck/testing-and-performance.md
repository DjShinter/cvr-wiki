---
title: "테스트와 성능 도구"
description: "콘텐츠 테스트와 최적화에 쓰는 게임 내 Shader Performance Viewer, 비 SPI 경고, MockHMD, 런타임 기즈모, 로컬 테스트 콘텐츠, 오프라인 프롭, 실행 옵션을 설명합니다."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "08a196c60258"
---

ChilloutVR은 Unity 에디터에서 확인하기 어려운 동작을 게임 안에서 확인할 수 있는 도구를 제공합니다. 도구의 위치와 표시 내용, 테스트 중 다른 플레이어의 화면에 보이는 내용을 확인할 때 이 문서를 참고합니다.

렌더링 도구는 대부분 Quick Menu의 Toolbox 탭에서 Developer Tools 범주에 있습니다. Toggle MockHMD, Force Multi-Pass, Shader Performance Viewer 페이지가 여기에 포함됩니다.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer는 데스크톱과 VR에서 셰이더 비용을 화면 위에 히트맵으로 표시합니다. Quick Menu를 열고 Toolbox에서 Developer Tools로 이동한 뒤 Shader Performance Viewer 페이지를 엽니다. 상단의 큰 스위치로 기능을 켜거나 끕니다.

뷰어를 켜거나 끄면 현재 월드를 다시 로드하며, 스위치는 누른 뒤 5초 동안 잠깁니다. 세션에서 처음 켜면 게임이 월드를 불러오기 전에 모든 셰이더를 예열하므로 첫 로드에는 시간이 더 걸릴 수 있습니다. 로그에서 `Shader warmup completed in`으로 시작하는 줄에 예열 시간이 기록됩니다.

뷰어에는 표시 모드가 네 가지 있으며 한 번에 하나만 사용할 수 있습니다. 활성 모드의 버튼은 회색으로 표시되며 기본값은 Instructions입니다.

| 표시 모드 | 픽셀별 표시 값 | 기본 히트맵 범위 |
| --- | --- | --- |
| Instruction Visualizer | 해당 픽셀에 영향을 준 모든 드로우에서 실행한 셰이더 명령 수의 합계 | 8192 |
| Texture Fetch Visualizer | 해당 픽셀에서 셰이더가 텍스처를 샘플링한 횟수 | 256 |
| Overdraw Visualizer | 해당 픽셀에 값을 쓴 횟수 | 128 |
| Surface Instruction Visualizer | 해당 픽셀에 마지막으로 값을 쓴 드로우의 명령 수입니다. 뒤에 가려진 드로우까지 합산하지 않으므로 눈에 보이는 표면의 셰이더 비용을 확인할 수 있습니다. | 2048 |

Heatmap Range 슬라이더는 히트맵의 최댓값을 정합니다. 범위는 `2^(16 × slider)`에 따라 지수적으로 변하며, 최저 설정에서는 16, 최고 설정에서는 65536입니다. 슬라이더 위에는 현재 값이 표시되며, 범위를 넘는 픽셀은 청록색으로 그려집니다. 표시 모드를 선택하면 슬라이더가 표의 모드별 기본값으로 돌아갑니다.

다음 순서로 셰이더 비용을 확인할 수 있습니다.

1. 아바타나 월드를 로드하고 평소에 콘텐츠를 보는 위치에 섭니다.
2. 뷰어를 켜고 월드가 다시 로드될 때까지 기다립니다.
3. Surface Instruction으로 비용이 가장 큰 머티리얼을 찾은 다음 Instructions로 전환해 겹치는 투명 효과의 누적 비용을 확인합니다.
4. 파티클, 헤어 카드, 퍼 셸, 겹친 투명 평면은 같은 픽셀에 여러 번 그리는 주요 원인이므로 Overdraw로 확인합니다.
5. 확인을 마치면 뷰어를 끕니다. 이때 월드가 다시 로드됩니다.

## Single Pass Instanced 미지원 콘텐츠 [#content-without-single-pass-instanced-support]

게임은 VR에서 Single Pass Instanced(SPI) 방식으로 스테레오 렌더링을 수행합니다. 이 방식으로 전환되기 전에 빌드한 콘텐츠는 한쪽 눈에만 보이는 등 VR에서 잘못 렌더링될 수 있습니다. API는 업로드마다 `ABI_RC.Core.Networking.API.Responses.CompatibilityVersions`의 호환성 버전인 `NotSpi`, `ShouldBeSpi`, `Unity2022` 중 하나를 저장합니다. 게임은 `NotSpi` 표시가 있는 콘텐츠에 경고와 우회 처리를 적용합니다. 경고 여부는 업로드에 저장된 플래그로 결정하며, 개별 셰이더를 검사하지 않습니다.

| 상황 | 동작 |
| --- | --- |
| 아바타와 프롭의 상세 페이지 | 페이지에 업로드가 `NotSpi`로 전달되므로 메뉴에서 착용하거나 소환하기 전에 경고할 수 있습니다. |
| 월드 상세 정보 | 월드 데이터에도 같은 플래그가 포함됩니다. |
| `NotSpi` 월드에서 VR로 전환 | NonSpi World Detected 대화 상자에 더 느린 멀티패스 렌더링을 사용하며, 이 월드에서는 아바타나 프롭의 셰이더를 교체하지 않는다고 표시합니다. |
| VR의 `NotSpi` 월드 | 게임은 수동 멀티패스 대체 렌더링을 사용합니다. |
| VR에서 SPI 월드에 있는 `NotSpi` 아바타와 프롭 | 게임은 가능한 대체 셰이더로 교체합니다. 로그에는 [게임 로그](/logs/)에 나오는 `AF0010` 에셋 필터 줄이 기록됩니다. |
| 데스크톱 | 별도 호환 처리를 실행하지 않습니다. |

애니메이션으로 교체하는 머티리얼에도 오브젝트의 초기 머티리얼과 같은 셰이더 필터를 적용하므로, 애니메이션에서 바꾼 머티리얼의 셰이더도 교체됩니다.

Developer Tools의 Force Multi-Pass를 켜면 모든 월드가 `NotSpi` 월드와 마찬가지로 수동 멀티패스 대체 렌더링을 사용합니다. VR에서만 작동하고 렌더링 작업량이 두 배가 되며, 처음 켤 때 게임이 확인을 요청합니다. 대체 렌더링 적용 전후의 콘텐츠를 비교할 때 사용합니다.

## MockHMD [#mockhmd]

MockHMD는 데스크톱에서 왼쪽 눈과 오른쪽 눈의 VR 스테레오 렌더링을 시뮬레이션하므로 헤드셋을 쓰지 않고도 셰이더가 스테레오에서 제대로 보이는지 확인할 수 있습니다. Developer Tools 범주에서 Toggle MockHMD를 누르면 게임이 확인을 요청합니다. 이미 VR에 있으면 전환할 때 VR에서 나가므로 다시 확인을 요청합니다. 버튼을 한 번 더 누르면 일반 데스크톱 모드로 돌아갑니다.

MockHMD가 활성 상태여도 게임은 데스크톱 플레이어로 처리하므로 조작과 메뉴는 데스크톱과 같습니다. 이 모드에서는 앞 절의 비 SPI 호환 처리가 실행되지 않아 콘텐츠 자체 셰이더의 스테레오 렌더링 결과를 그대로 볼 수 있습니다. 이때 다른 제작자의 레거시 콘텐츠는 깨져 보일 수 있습니다.

`--xrloader=mockhmd` 실행 옵션으로 처음부터 MockHMD에서 게임을 시작할 수도 있습니다. WASM 스크립트에서 카메라의 렌더링 모드는 `CVRCameraRenderingMode.MockHMD`로 확인할 수 있습니다. 관련 API는 [CVR Camera](/wasm/api/cvr-camera)에 나와 있습니다.

## 런타임 기즈모 [#runtime-gizmos]

런타임 기즈모는 실행 중인 게임에서 트리거 영역, 포인터 모양, 픽업을 잡을 수 있는 영역, 상호작용 범위, 이동 부모, 물리 영향 범위, 피해 광선 등 여러 CCK 컴포넌트의 모양과 상태를 표시합니다. 기본적으로 꺼져 있으며, Experimental 설정에서 켤 수 있습니다. 같은 메뉴에서 유형별로 표시 여부를 바꿀 수 있습니다.

| 설정 | 기본값 | 동작 |
| --- | --- | --- |
| Gizmos enabled (`ExperimentalGizmosEnabled`) | 꺼짐 | 기즈모 전체를 켜거나 끕니다. 꺼져 있으면 아무것도 표시하지 않습니다. |
| Always on top (`ExperimentalGizmosAlwaysOnTop`) | 꺼짐 | 기즈모가 지오메트리에 가려지지 않도록 그 위에 표시합니다. |
| Show text (`ExperimentalGizmosShowText`) | 켜짐 | 텍스트 레이블을 추가하는 기즈모에서 레이블을 표시합니다. |
| Show Own Gizmos (`ExperimentalGizmosDrawLocalAvatar`) | 켜짐 | 로컬 아바타에 있는 오브젝트의 기즈모를 표시합니다. 로컬 아바타의 트리거나 포인터가 시야를 가릴 때 끕니다. |

유형별 설정은 모두 기본으로 켜져 있습니다.

| 기즈모 유형 설정 | 표시 대상 |
| --- | --- |
| `ExperimentalGizmosShowPhysicsInfluencer` | [Physics Influencer](/cck/components/physics-influencer) |
| `ExperimentalGizmosShowPointer` | 포인터(모든 접촉 송신기). 자세한 내용은 [CVR Pointer](/cck/components/cvr-pointer)에 나와 있습니다. |
| `ExperimentalGizmosShowAdvancedAvatarTrigger` | 아바타에 속한 트리거([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| `ExperimentalGizmosShowSpawnableTrigger` | 프롭에 속한 트리거([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| `ExperimentalGizmosShowInteractable` | [CVR Interactable](/cck/components/cvr-interactable) |
| `ExperimentalGizmosShowMovementParent` | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| `ExperimentalGizmosShowPickupObject` | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| `ExperimentalGizmosShowForceApplicator` | [Force Applicator](/cck/components/force-applicator) |
| `ExperimentalGizmosShowDamageRaycaster` | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster)와 [Object Health](/cck/components/object-health)의 피해 수치 |
| `ExperimentalGizmosShowLeg` | [CVR Leg](/cck/components/cvr-leg) |
| `ExperimentalGizmosShowWheels` | [CVR Wheel Controller](/cck/components/cvr-wheel-controller)와 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| `ExperimentalGizmosShowLUA` | 자체 기즈모를 그리는 Lua 스크립트. 자세한 내용은 [DebugAPI](/lua/api/debug-api)에 나와 있습니다. |

접촉 시스템이 포인터와 트리거 기즈모를 그리며, 카메라에서 15m 이내의 접촉 요소만 표시합니다. 트리거 기즈모는 아바타와 프롭에 있는 트리거를 표시합니다.

Show Own Gizmos는 레이어를 기준으로 동작합니다. 설정이 꺼져 있으면 로컬 아바타가 사용하는 로컬 플레이어 레이어(8번)의 기즈모는 표시하지 않습니다.

### 개별 오브젝트의 기즈모 숨기기 [#hiding-one-objects-gizmo]

GameObject 이름 어디에든 `[NoGizmo]`를 넣으면 해당 오브젝트의 컴포넌트에 런타임 기즈모를 표시하지 않습니다. 검사는 대소문자를 구분하며 컴포넌트를 처음 활성화할 때 한 번만 수행하므로 런타임에 이름을 바꿔도 영향이 없습니다. 상호작용 컴포넌트, 픽업, 이동 부모, 물리 영향 컴포넌트, 힘 적용 컴포넌트, 피해 레이캐스터, 다리, 휠, Lua 비헤이비어처럼 런타임 기즈모를 직접 등록하는 컴포넌트에 적용됩니다. 포인터와 트리거 기즈모는 접촉 시스템에서 그리며 오브젝트 이름을 읽지 않습니다.

## 로컬 빌드 테스트 [#testing-local-builds]

CCK에서 Build & Test를 누르면 콘텐츠를 빌드하고 실행 중인 게임에 `chilloutvr://test/...` 링크로 번들을 넘기므로 업로드 없이 테스트할 수 있습니다. 아바타, 월드, 프롭에서 사용할 수 있으며 HUD에는 콘텐츠에 따라 Loading local test avatar, Loading local test prop 또는 Loading local test world가 표시됩니다.

로컬 테스트 월드를 로드하면 먼저 현재 인스턴스와의 연결을 끊습니다. 로컬 테스트 인스턴스에는 혼자 입장하며, 인스턴스 상세 페이지에는 표시할 정보가 없다고 나옵니다.

### 다른 플레이어에게 보이는 로컬 테스트 아바타 [#local-test-avatars-and-other-players]

온라인 인스턴스에서 로컬 테스트 아바타를 로드하면 게임은 번들을 보내는 대신 서버에 로컬 테스트로 전환했다고 알립니다. 다른 플레이어는 테스트 빌드를 다운로드하지 않습니다. 다른 클라이언트에는 로드할 수 없는 콘텐츠에 쓰이는 대체 아바타가 Content Incompatible 표시와 함께 나타납니다.

로컬 테스트 아바타를 착용하는 동안 게임은 고급 아바타 설정을 전송하지 않으므로 다른 플레이어에게 파라미터 값이 전달되지 않습니다. 아바타 교체 빈도에는 제한이 있습니다. 너무 빠르게 빌드와 테스트를 반복하면 HUD에 Switching avatar too fast와 Others still see your previous avatar가 표시됩니다.

로컬 테스트 아바타를 착용한 채 다시 불러오면 마지막으로 업로드한 아바타를 가져오는 대신 디스크의 같은 파일을 읽습니다. CCK가 새 테스트 번들을 만들면서 이전 번들을 삭제하는 등 파일이 사라졌으면 다시 로드하지 않고 그 사실을 로그에 기록합니다.

## 오프라인 프롭 소환 [#spawning-props-offline]

로컬 테스트 월드처럼 인스턴스에 연결되어 있지 않을 때도 업로드한 프롭을 소환할 수 있습니다. 연결 없이 소환하면 게임은 API에서 프롭 정보를 받아 로컬에만 생성합니다. 동기화는 이루어지지 않으며 로컬 플레이어가 소환자로 처리되므로 소유자 전용 로직도 실행됩니다.

일반적인 조건은 그대로 적용됩니다. 월드가 프롭을 허용해야 하고, 콘텐츠 필터에서 프롭이 활성화되어 있어야 하며, 월드가 해당 플레이어에게 프롭을 숨기지 않아야 합니다. 플레이어별 프롭 한도에도 오프라인에서 소환한 프롭을 포함합니다.

오프라인 프롭과 인스턴스 프롭은 동시에 유지되지 않습니다. 인스턴스에 연결하는 즉시 오프라인에서 소환한 프롭이 제거되며, 인스턴스에서 연결을 끊으면 해당 인스턴스에서 소환한 프롭이 제거됩니다.

## 테스트용 실행 옵션 [#launch-options-for-testing]

실행 옵션은 Steam의 게임 Properties에 입력합니다. 동영상과 VR 관련 옵션은 [Linux에서의 ChilloutVR](/linux)에 나와 있습니다.

| 실행 옵션 | 동작 |
| --- | --- |
| `--xrloader=mockhmd` | 게임을 MockHMD 모드로 시작합니다. |
| `--safe-mode` | 착용 중이던 아바타와 홈 월드 대신 기본 아바타와 기본 홈 월드를 로드하고 OSC 서버 설정을 끕니다. 아바타나 홈 월드 때문에 게임이 종료될 때 사용합니다. 실행 옵션 없이 아바타와 월드만 기본값으로 시작하려면 로그인 후 게임이 월드에 입장할 때 왼쪽 Ctrl, 왼쪽 Shift, S를 누르고 있습니다. |
| `--profile=<name>` | 로그인 정보를 프로필 이름에 해당하는 별도 파일에 저장하므로 기본 계정과 함께 테스트 계정에도 로그인한 상태를 유지할 수 있습니다. 파일 이름에 사용할 수 없는 문자는 제거합니다. |
| `--videoplayer-debug` | VLC 동영상 백엔드의 자세한 로깅을 켭니다. 월드의 동영상 플레이어에 문제가 있을 때 사용합니다. |
