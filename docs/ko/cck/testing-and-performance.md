---
title: "테스트와 성능 도구"
description: "콘텐츠 테스트와 최적화에 쓰는 게임 내 Shader Performance Viewer, 비 SPI 대체 렌더링, MockHMD, 런타임 기즈모, 로그, 로컬 테스트 콘텐츠, Lookalike 미리보기, 오프라인 프롭, 실행 옵션을 설명합니다."
tags: [cck, testing, performance, debugging, shaders]
source: "ABI_RC.Systems.ShaderPerformanceViewer.ShaderPerformanceViewer (Assembly-CSharp.dll)"
sourceHash: "6a4b05ab0bc3"
---

ChilloutVR에는 Unity 에디터뿐 아니라 실제 게임에서도 콘텐츠를 점검할 수 있는 도구가 있습니다. 각 도구의 위치와 표시 내용, 콘텐츠에 어떤 일이 있었는지 확인할 수 있는 로그, 테스트 중 다른 플레이어에게 보이는 모습을 다룹니다.

렌더링 관련 도구는 대부분 Quick Menu의 Toolbox 탭에 있는 Developer Tools 범주에서 찾을 수 있습니다. Toggle MockHMD, Force Multi-Pass, Shader Performance Viewer 페이지가 여기에 있습니다.

## Shader Performance Viewer [#shader-performance-viewer]

Shader Performance Viewer는 데스크톱과 VR 모두에서 현재 화면에 셰이더 비용을 히트맵으로 덧그려 표시합니다. Quick Menu를 열고 Toolbox, Developer Tools 순서로 이동하여 Shader Performance Viewer 페이지를 엽니다. 페이지 상단의 큰 스위치로 켜고 끕니다.

뷰어를 켜거나 끌 때마다 현재 월드를 다시 로드하며, 스위치를 누르면 5초 동안 다시 조작할 수 없습니다. 세션에서 처음 켤 때는 월드 로드 전에 모든 셰이더를 예열하기 때문에 첫 로드에는 평소보다 시간이 꽤 오래 걸릴 수 있습니다. 소요 시간은 로그에 `Shader warmup completed in`으로 시작하는 줄로 기록됩니다.

뷰어에는 네 가지 표시 모드가 있습니다. 한 번에 하나만 선택할 수 있으며 현재 모드의 버튼은 회색으로 비활성화됩니다. 기본 모드는 Instructions입니다.

| 표시 모드 | 픽셀별 표시 내용 | 기본 히트맵 범위 |
| --- | --- | --- |
| Instruction Visualizer | 해당 픽셀에 영향을 준 모든 드로우에서 실행된 셰이더 명령 수의 합계 | 8192 |
| Texture Fetch Visualizer | 해당 픽셀을 처리하는 동안 셰이더가 텍스처를 샘플링한 횟수 | 256 |
| Overdraw Visualizer | 해당 픽셀에 값을 쓴 횟수 | 128 |
| Surface Instruction Visualizer | 해당 픽셀에 마지막으로 값을 쓴 드로우의 명령 수입니다. 뒤에 가려진 요소의 비용을 합산하지 않아 현재 보이는 표면의 셰이더 비용을 파악할 수 있습니다. | 2048 |

Heatmap Range 슬라이더로 히트맵에서 최댓값에 해당하는 수치를 정합니다. 범위는 `2^(16 × slider)`에 따라 지수적으로 변하며 최저 설정에서는 16, 최고 설정에서는 65536입니다. 슬라이더 위에 현재 수치가 표시됩니다. 설정한 범위를 초과하면 청록색으로 표시되며 다른 표시 모드를 선택할 때는 표에 나와 있는 해당 모드의 기본값으로 돌아갑니다.

다음 순서로 활용할 수 있습니다.

1. 아바타나 월드를 로드하고 평소 콘텐츠를 보는 위치에 섭니다.
2. 뷰어를 켜고 월드 로드가 끝날 때까지 기다립니다.
3. 먼저 Surface Instruction 모드로 비용이 가장 높은 머티리얼 하나를 찾고 Instructions로 전환해 여러 겹의 투명 효과에서 발생하는 누적 비용을 확인합니다.
4. 같은 픽셀에 여러 번 값을 쓰는 주된 원인인 파티클, 헤어 카드, 퍼 셸, 겹쳐 놓은 투명 평면을 Overdraw 모드로 확인합니다.
5. 점검이 끝나면 뷰어를 끕니다. 월드가 한 번 더 로드됩니다.

## Single Pass Instanced 미지원 콘텐츠 [#content-without-single-pass-instanced-support]

게임은 VR에서 Single Pass Instanced(SPI) 방식으로 스테레오 렌더링을 합니다. SPI로 전환되기 전에 빌드된 콘텐츠는 한쪽 눈에만 보이는 등 VR에서 렌더링 문제가 발생할 수 있습니다. API에서는 현재도 업로드된 콘텐츠에 비 SPI 표시를 붙일 수 있지만 게임은 해당 콘텐츠에 대해 더 이상 경고하거나 셰이더를 교체하지 않습니다. 2026.6.0 릴리스 노트에 따르면 이제 ChilloutVR 서버에서 콘텐츠를 패치해 SPI에서도 렌더링할 수 있도록 합니다([콘텐츠 필터링](/cck/content-filtering#shaders-without-single-pass-instanced-support) 참고). 이 표시는 업로드된 콘텐츠의 정보에 따른 것이며 게임에서 셰이더를 직접 검사하지는 않습니다.

| 상황 | 동작 |
| --- | --- |
| VR에서 비 SPI 월드 이용 | 게임은 수동 멀티패스 대체 렌더링을 사용합니다. 해당 월드에서 VR로 전환할 때 더 이상 확인 대화 상자가 표시되지 않습니다. |
| 데스크톱 | 별도 호환 처리를 하지 않습니다. |

Developer Tools에서 Force Multi-Pass를 켜면 모든 월드에서 비 SPI 월드와 같이 수동 멀티패스 대체 렌더링을 사용합니다. VR에서만 효과가 있으며 렌더링 작업량이 두 배가 됩니다. 처음 켤 때는 게임에서 확인을 요청합니다. 대체 렌더링을 적용했을 때와 적용하지 않았을 때 콘텐츠의 모습을 비교하는 데 사용합니다.

## MockHMD [#mockhmd]

MockHMD는 데스크톱에서 왼쪽 눈과 오른쪽 눈의 VR 스테레오 렌더링을 시뮬레이션하므로 헤드셋을 쓰지 않고도 셰이더가 스테레오 렌더링에서 제대로 작동하는지 확인할 수 있습니다. Developer Tools 범주에서 Toggle MockHMD를 누르면 게임에서 확인을 요청합니다. VR을 사용 중이라면 전환할 때 VR 모드가 종료되므로 한 번 더 확인합니다. 버튼을 다시 누르면 일반 데스크톱 모드로 전환됩니다.

MockHMD를 사용 중에도 게임에서는 데스크톱 플레이어로 처리하므로 조작과 메뉴는 데스크톱 모드와 같습니다. 앞 절에서 설명한 비 SPI 호환 처리는 이 모드에서 작동하지 않으므로 콘텐츠의 셰이더가 스테레오로 렌더링되는 모습을 그대로 확인할 수 있습니다. 이 특성 때문에 MockHMD를 사용하는 동안 다른 제작자의 이전 콘텐츠는 화면에서 깨져 보일 수 있습니다.

`--xrloader=mockhmd` 실행 옵션으로 처음부터 MockHMD 모드에서 게임을 실행할 수도 있습니다. Unity에서 CCK가 표시하는 `CVRCameraRenderingMode` 타입과 그 값인 `MockHMD`는 WASM 스크립트의 빌드 대상 API에 없으므로 이를 사용하는 스크립트는 빌드에 실패합니다([CVR 카메라](/wasm/api/cvr-camera) 참고).

## 런타임 기즈모 [#runtime-gizmos]

런타임 기즈모는 게임 실행 중 여러 CCK 컴포넌트의 형태와 상태를 화면에 그려 줍니다. 트리거 영역, 포인터 모양, 픽업을 집을 수 있는 영역, 상호작용 범위, 이동 부모, 물리 영향 컴포넌트, 피해 광선 등이 포함됩니다. 기본 설정은 꺼짐입니다. Settings의 Experimental 탭에서 Runtime Gizmos를 켜면 사용할 수 있으며, 같은 곳에서 기즈모 유형별로 표시 여부도 설정할 수 있습니다.

| 설정 | 기본값 | 동작 |
| --- | --- | --- |
| Enable Gizmos | 꺼짐 | 전체 표시 여부를 설정합니다. 이 설정이 꺼져 있으면 기즈모가 전혀 그려지지 않습니다. |
| Render on Top | 꺼짐 | 기즈모가 지오메트리에 가려지지 않고 그 위에 그려지도록 합니다. |
| Show Text | 켜짐 | 포인터와 트리거의 태그 등 일부 기즈모에 포함된 텍스트 레이블을 표시합니다. |
| Show Own Gizmos | 켜짐 | 로컬 아바타의 오브젝트에 대한 기즈모를 그립니다. 로컬 아바타의 트리거나 포인터가 확인하려는 대상을 가리면 끕니다. |

유형별 표시 설정은 모두 기본적으로 켜져 있습니다.

| 기즈모 유형 설정 | 표시 대상 |
| --- | --- |
| Physics Influencer | [Physics Influencer](/cck/components/physics-influencer) |
| Pointer | 게임에서 플레이어에게 추가하는 포인터를 비롯한 모든 포인터([CVR Pointer](/cck/components/cvr-pointer) 참고) |
| Advanced Avatar Trigger | 아바타에 속하는 트리거([CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger)) |
| Spawnable Trigger | 프롭에 속하는 트리거([CVR Spawnable Trigger](/cck/components/cvr-spawnable-trigger)) |
| Interactable | [CVR Interactable](/cck/components/cvr-interactable) |
| Movement Parent | [CVR Movement Parent](/cck/components/cvr-movement-parent) |
| Pickup Object | [CVR Pickup Object](/cck/components/cvr-pickup-object) |
| Force Applicator | [Force Applicator](/cck/components/force-applicator) |
| Damage Raycaster | [CVR Damage Raycaster](/cck/components/cvr-damage-raycaster), [Object Health](/cck/components/object-health)의 피해 수치 |
| Leg | [CVR Leg](/cck/components/cvr-leg) |
| Wheels | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) 및 [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) |
| LUA Scripts | 기즈모를 직접 그리는 Lua 스크립트. [DebugAPI](/lua/api/debug-api)를 참고합니다. |

포인터와 트리거 기즈모는 카메라에서 15m 이내에 있을 때만 표시됩니다. 트리거 기즈모의 표시 대상은 아바타와 프롭의 트리거로 한정되며 월드에 속한 트리거는 표시되지 않습니다.

Show Own Gizmos는 레이어를 기준으로 동작합니다. 끄면 로컬 아바타가 속한 로컬 플레이어 레이어(8번)에 그려지는 기즈모는 표시하지 않습니다.

### 개별 오브젝트의 기즈모 숨기기 [#hiding-one-objects-gizmo]

GameObject 이름에 `[NoGizmo]`를 넣으면 삽입 위치에 관계없이 해당 오브젝트에 있는 컴포넌트의 런타임 기즈모가 표시되지 않습니다. 이름을 검사할 때 대소문자를 구분하며 컴포넌트가 처음 활성화될 때 한 번만 검사하므로 런타임에 이름을 바꿔도 효과가 없습니다. 상호작용 컴포넌트, 픽업, 이동 부모, 물리 영향 컴포넌트, 힘 적용 컴포넌트, 피해 레이캐스터, 다리, 휠, Lua 스크립트 컴포넌트에 적용됩니다. 포인터와 트리거 기즈모는 오브젝트 이름을 확인하지 않으므로 `[NoGizmo]`로 숨길 수 없습니다.

## 콘텐츠가 표시되지 않는 원인을 확인할 수 있는 로그 [#logs-that-explain-missing-content]

Experimental 탭에 있는 다른 두 설정을 켜면 `Player.log`에 추가 로그를 남깁니다. 파일 위치는 [게임 로그](/logs/)에 나와 있습니다. 이용자가 많은 인스턴스에서는 두 설정 모두 많은 로그를 남기므로 점검이 끝나면 다시 끕니다.

| 설정 | 로그 내용 |
| --- | --- |
| Content Filter, Enable Verbose Logging | 아바타, 프롭, 월드에서 게임이 제거한 모든 컴포넌트와 비활성화한 모든 Unity 이벤트 호출, 각각의 사유와 로드 시 검사에 걸린 시간을 기록합니다. 로그 줄은 [제거된 항목 확인](/cck/allowed-components#finding-out-what-was-removed)에 나와 있습니다. |
| Synced Objects, Enable Verbose Logging | `[sync]`로 시작하는 로그에 동기화된 프롭과 월드 오브젝트의 소유자와 소유권을 요청한 플레이어, 누락된 업데이트(`missed 1 relay(s), asking for a resync`), Animator 파라미터와 일치하지 않는 동기화 값을 기록합니다. 값이 일치하지 않는 경우 로그는 "so something is writing the parameter without going through the spawnable"로 끝납니다. |

다음 로그는 설정과 관계없이 기록됩니다. 아바타나 Lookalike가 표시되지 않을 때 검색합니다.

| 로그 줄 | 의미 |
| --- | --- |
| `Blocked download for <asset id> - <reasons>` | 필터 설정에 의해 아바타 다운로드가 차단되었습니다. 사유는 `Visibility`, `Explicit`, `MaxDownloadSize`, `MaxDecompressedSize` 등의 이름으로 표시됩니다. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>` | 서버가 플레이어의 아바타를 알렸습니다. 서버 처리에 실패했다면 로그 끝에 `, failed job <id>`가 붙습니다. |
| `Lookalike for avatar <id> could not be read: <reason>` | 내려받은 Lookalike 파일을 읽지 못했습니다(다운로드에 실패했다면 대신 `Unable to finish download job for lookalike/<id>`가 기록됩니다). 처음 로드하는 중에 이 문제가 발생하면 로컬 클라이언트에서는 해당 플레이어에게 대체 모델을 표시합니다. |
| `Lookalike for avatar <id> could not be created: <reason>` | Lookalike 파일은 읽었지만 디테일 단계 하나를 구성하지 못했습니다. 앞 행과 동일한 표시 규칙이 적용됩니다. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (또는 `its rig could not be built`) | Wear Lookalike가 실패했습니다. |

자세한 사유는 [Lookalike](/avatars/lookalikes#log-lines), 업로드 후 처리에 실패했을 때 기록되는 로그는 [서버 처리](/cck/content-filtering#server-processing)에 나와 있습니다.

## 로컬 빌드 테스트 [#testing-local-builds]

CCK에서 Build & Test를 누르면 콘텐츠를 빌드하고 `chilloutvr://test/...` 링크를 통해 실행 중인 게임으로 번들을 전달하므로 업로드하지 않고 테스트할 수 있습니다. 아바타와 월드에서 지원하며 HUD에 "Loading local test avatar" 또는 "Loading local test world"가 표시됩니다. 현재 게임 빌드에서는 프롭을 지원하지 않습니다. HUD에 "Loading local test prop"이 표시되더라도 프롭은 소환되지 않고 다른 플레이어에게도 아무것도 전달되지 않습니다. 프롭은 업로드한 뒤 소환해서 테스트합니다(오프라인에서도 가능하며 [오프라인 프롭 소환](#spawning-props-offline)을 참고합니다).

로컬 테스트 월드를 로드할 때는 먼저 현재 인스턴스와의 연결을 끊습니다. 혼자 로컬 테스트 인스턴스에 들어가게 되며 인스턴스 상세 페이지에는 확인할 수 있는 세부 정보가 없다고만 표시됩니다.

### 다른 플레이어에게 보이는 로컬 테스트 아바타 [#local-test-avatars-and-other-players]

온라인 인스턴스에서 로컬 테스트 아바타를 로드하면 게임은 번들을 전송하지 않고 로컬 테스트 아바타로 교체했다는 사실을 서버에 알립니다. 다른 플레이어는 테스트 빌드를 다운로드하지 않습니다. 상대 클라이언트에서는 해당 플레이어의 색상을 적용한 대체 모델(서버가 보낸 Lookalike가 있는 경우에만 해당 Lookalike)이 표시되며 이름표 아래에 Incompatible 상태가 표시됩니다.

로컬 테스트 아바타를 착용하는 동안 게임에서 고급 아바타 설정(AAS)을 전송하지 않으므로 어느 플레이어에게도 파라미터 값이 전달되지 않습니다. 아바타 교체 빈도에 제한이 있으므로 너무 짧은 간격으로 빌드와 테스트를 반복하면 HUD에 "Switching avatar too fast"와 "Others still see your previous avatar"가 표시됩니다.

로컬 테스트 아바타를 착용한 상태에서 아바타를 다시 로드하면 마지막으로 업로드한 아바타를 가져오는 대신 디스크의 동일한 파일을 불러옵니다. 파일이 없어진 경우(새 테스트 번들을 만들 때 CCK가 이전 번들을 삭제합니다) 아무것도 다시 로드하지 않으며 로그에 그 사실을 기록합니다. 게임은 로컬 테스트 번들을 파일 이름, 용량, 마지막 쓰기 시간으로 구별하므로 다시 빌드한 번들의 용량이 이전과 같아도 새 번들로 로드합니다.

### Lookalike 미리보기 [#previewing-your-lookalike]

업로드한 아바타의 상세 페이지에서 Lookalike 패널의 Wear Lookalike를 선택하면 로컬 클라이언트에서 해당 아바타의 Lookalike를 착용합니다([Lookalike](/avatars/lookalikes#wearing-your-lookalike) 참고). 다른 플레이어의 클라이언트에서는 로컬 테스트와 동일하게 처리하여 Incompatible 상태와 함께 대체 모델을 표시하고, 게임은 아바타 설정을 전송하지 않습니다. Reload Avatar를 선택하면 미리보기 전에 착용하던 아바타를 다시 로드하여 미리보기가 종료됩니다. 아바타를 교체해도 미리보기가 종료됩니다.

## 오프라인 프롭 소환 [#spawning-props-offline]

로컬 테스트 월드 등 인스턴스에 연결되어 있지 않은 상태에서도 업로드한 프롭을 소환할 수 있습니다. 인스턴스 연결 없이 프롭을 소환하면 게임은 API에서 해당 프롭의 정보를 가져와 로컬에서만 생성합니다. 동기화는 이루어지지 않으며 로컬 플레이어가 소환한 플레이어로 처리되므로 소유자 전용 로직도 실행됩니다.

ChilloutVR 서버에서 아직 프롭을 처리 중이라면 HUD에 Prop is being processed가 표시됩니다. 같은 월드에 계속 머물러 있으면 처리가 끝난 뒤 프롭이 소환됩니다. 처리에 실패했거나 처리가 일시 중지된 경우에는 HUD에 Cannot spawn prop과 사유가 표시됩니다([서버 처리](/cck/content-filtering#server-processing) 참고).

일반적인 소환 조건도 충족해야 합니다. 월드에서 프롭을 허용하고 콘텐츠 필터에서 프롭을 활성화해야 하며, 월드에서 로컬 플레이어에게 프롭을 숨기고 있지 않아야 합니다. 플레이어별 프롭 한도에는 오프라인 프롭도 포함됩니다.

오프라인 프롭과 인스턴스에서 소환한 프롭은 동시에 존재할 수 없습니다. 인스턴스에 연결하는 즉시 오프라인에서 소환한 프롭이 제거되며, 인스턴스와의 연결을 끊으면 해당 인스턴스에서 소환한 프롭이 제거됩니다.

## 테스트용 실행 옵션 [#launch-options-for-testing]

Steam에서 게임의 속성을 열어 실행 옵션을 입력합니다. 동영상과 VR 관련 옵션은 [Linux에서의 ChilloutVR](/linux)에 나와 있습니다.

| 실행 옵션 | 동작 |
| --- | --- |
| `--xrloader=mockhmd` | MockHMD 모드로 게임을 시작합니다. |
| `--safe-mode` | 선택한 아바타와 홈 월드 대신 기본 아바타와 기본 홈 월드를 로드하며 OSC 서버 설정을 끕니다. 아바타나 홈 월드 때문에 게임이 비정상 종료될 때 사용합니다. 실행 옵션 없이 아바타와 월드만 기본값으로 시작하려면 로그인 후 게임이 월드에 진입하는 동안 왼쪽 Ctrl, 왼쪽 Shift, S 키를 누르고 있습니다. |
| `--profile=<name>` | 프로필 이름별로 별도 파일에 로그인 정보를 저장하므로 주 계정과 테스트 계정에 동시에 로그인한 상태를 유지할 수 있습니다. 파일 이름에 사용할 수 없는 문자는 제거합니다. |
| `--videoplayer-debug` | VLC 동영상 백엔드에서 자세한 로그를 활성화합니다. 월드의 동영상 플레이어가 제대로 동작하지 않을 때 사용합니다. |
