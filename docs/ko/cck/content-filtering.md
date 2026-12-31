---
title: "콘텐츠 필터링"
description: "ChilloutVR의 아바타, 프롭, 월드 로드 처리: 필터 설정, 용량 제한, 차단, Lookalike, 서버 처리, 셰이더 필터."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "6862615d6623"
---

모든 아바타, 프롭, 월드는 씬에 로드되기 전에 게임의 콘텐츠 필터를 거칩니다. 게임은 허용되지 않는 컴포넌트와 콘텐츠를 보는 플레이어가 끈 컴포넌트를 제거하고, 필요에 따라 셰이더를 교체하며 로드한 복사본마다 머티리얼을 복사합니다. 필터의 동작을 알면 에디터에서 작동하던 기능이 게임에서 사라지는 이유를 파악하고, 다른 플레이어에게도 의도한 모습으로 보이도록 콘텐츠를 구성할 수 있습니다.

## 콘텐츠 로드 처리 순서 [#what-happens-when-content-loads]

1. ChilloutVR 서버에서 아직 업로드한 콘텐츠를 처리 중이면 작업이 끝날 때까지 기다립니다([서버 처리](#server-processing) 참조).
2. 아바타를 다운로드하기 전에 콘텐츠를 보는 플레이어의 개인 차단 설정, 콘텐츠 태그, Show Avatars for 설정, 다운로드 및 압축 해제 후 용량 제한을 확인해 아바타를 표시할 수 있는지 판단합니다. 표시할 수 없다면 다운로드하지 않고 착용자의 Lookalike나 대체 모델을 표시하며, 착용자의 이름표에 사유를 상태 문구로 표시합니다([차단된 콘텐츠, Lookalike와 이름표 상태](#blocked-content-lookalikes-and-the-nameplate-status) 참조). 자신의 아바타는 항상 다운로드하며 자신이 설정한 용량 제한은 적용하지 않습니다. 다만 로드할 때 성인용 콘텐츠 설정을 적용하고 Filter Own Avatar가 켜져 있으면 태그 필터도 적용합니다([성인용 콘텐츠와 콘텐츠 태그](#mature-content-and-content-tags) 참조). 이 설정에 의해 차단되면 착용자에게 붉은 홀로그램 형태의 대체 모델을 적용합니다.
3. 번들을 로드할 때 업로드한 콘텐츠에 비 SPI 표시가 있는지 확인합니다. 이 표시는 더 이상 아바타나 프롭에 영향을 주지 않으며, 월드에서는 VR의 수동 멀티패스 대체 렌더링 적용 여부만 결정합니다([Single Pass Instanced 미지원 셰이더](#shaders-without-single-pass-instanced-support) 참조). 이전 번들에 [레거시 콘텐츠 보정](#legacy-content-fixes)을 적용하지도 않습니다.
4. 번들마다 해당 콘텐츠 유형에서 허용되지 않는 모든 컴포넌트([허용 컴포넌트](/cck/allowed-components)의 목록 참조)를 제거하고 허용되지 않는 Unity Event 호출을 비활성화합니다. 모든 GameObject의 태그를 `Untagged`로 초기화하고 레이어를 보정합니다.
5. 복사본이 생성될 때마다 콘텐츠를 보는 플레이어의 필터 설정을 적용하고 복사본별 개수 제한을 확인합니다. 아바타를 플레이어 레이어로 옮기고 필요한 머티리얼을 복사합니다. 한꺼번에 많은 콘텐츠를 로드하면 작업을 여러 프레임에 나누어 수행하므로 콘텐츠가 표시되기까지 시간이 조금 걸릴 수 있습니다.
6. 복사본을 준비하는 작업에 실패하면 아바타를 제거하고 붉은 홀로그램 형태의 대체 모델을 표시하며 착용자의 이름표에 Failed to load가 나타납니다. 컴포넌트 하나에서만 문제가 발생하면 해당 컴포넌트를 제거하고 나머지는 계속 처리합니다.

월드는 씬을 로드할 때 4단계와 5단계를 함께 거치며 이후 프리팹을 생성할 때마다 같은 처리를 반복합니다. 월드에는 콘텐츠를 보는 플레이어의 필터 설정을 적용하지 않으므로 아래 설정으로 제거되는 월드 요소는 없습니다.

## 필터 설정 [#filter-settings]

각 플레이어는 Settings의 Content Filters 탭에서 아바타와 프롭의 필터를 별도로 설정합니다. 아바타 충돌 관련 설정 중 일부는 Interactions 탭에 있습니다. 각 필터에는 세 가지 선택 항목이 있습니다.

| 선택 항목 | 의미 |
|--------|---------|
| Hide (충돌 설정에서는 Disable) | 모든 플레이어의 콘텐츠에서 제거합니다. |
| Friends | 친구가 착용한 아바타와 소환한 프롭을 제외한 나머지 콘텐츠에서 제거합니다. 자신의 아바타와 프롭도 친구의 콘텐츠로 취급합니다. |
| Show (충돌 설정에서는 Everyone) | 제거하지 않습니다. |

다음 표에는 설정별 제거 항목과 기본값이 나와 있습니다. 프롭 기본값이 비어 있는 설정은 프롭에 적용되지 않습니다.

| 메뉴 설정 | 제거 또는 변경 항목 | 아바타 기본값 | 프롭 기본값 |
|--------------|-----------|----------------|--------------|
| Loud Audio | 음량과 관계없이 모든 `AudioSource`, 모든 [CVR Particle Sound](/cck/components/cvr-particle-sound), 모든 오디오 필터 | Show | Show |
| Audio Filters | Unity 오디오 필터(코러스, 왜곡, 에코, 하이패스, 로우패스, 리버브)와 `SteamAudioSource` | Friends | Friends |
| Long Range Audio | 제거되는 항목은 없습니다. 대신 아바타나 프롭의 `AudioSource`와 [CVR Particle Sound](/cck/components/cvr-particle-sound)를 근거리 오디오로 설정합니다([오디오](#audio) 참조). | Show | Show |
| Particle Systems | `ParticleSystem`과 해당 렌더러 및 힘 필드 | Show | Show |
| Cameras | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | Show | Show |
| Lights | `Light`를 제거하고 파티클 시스템의 Lights 모듈을 끕니다. | Show | Show |
| Collider/Trigger (프롭은 Prop Animator Triggers Interaction 아래) | Box Collider, Capsule Collider, Sphere Collider, Mesh Collider (아바타는 Wheel Collider도 포함) | Show | Show |
| Enable Colliders (아바타는 Interactions 탭, 프롭은 Prop Physics Intercollision) | 아바타에서는 로컬 아바타의 트리거를 제외한 모든 콜라이더를 제거합니다. 프롭에서는 일반 콜라이더를 제거하고 트리거와 Wheel Collider는 남기되 로컬 플레이어와 충돌하지 않게 합니다. | Everyone | Everyone |
| Enable Selfcollision (Interactions 탭의 켜기/끄기 설정) | 끄면 로컬 아바타의 일반 콜라이더를 제거합니다. | On | |
| Enable Particle Collision (아바타는 Interactions 탭, 프롭은 Prop Physics Intercollision) | 파티클과 로컬 플레이어 레이어의 충돌 | Everyone | Everyone |
| Bone Dynamics | Dynamic Bone과 Magica Cloth의 본 천 및 본 스프링 | Show | Show |
| Cloth Dynamics | Magica Cloth의 메시 천 | Show | Show |
| Dynamics Colliders | Dynamic Bone과 Magica Cloth의 콜라이더 | Show | Show |
| Enable Movement Parent (Interactions 탭, 아바타와 프롭 공통) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | Everyone | Everyone |
| Video Players | [CVR Video Player](/cck/components/cvr-video-player) | | Friends |
| Wind Zones | Unity와 Magica의 바람 영역 | | Show |
| Fluid Volumes | [Fluid Volume](/cck/components/fluid-volume) | | Show |
| Gravity Zones | [Gravity Zone](/cck/components/gravity-zone) | | Friends |
| Custom Shaders | 제거되는 항목은 없으며 셰이더를 교체합니다(아래 설명 참조). | Show | Show |
| Scripts | Lua 스크립트를 시작하지 않습니다. 스크립팅 브랜치에서는 WASM 스크립트도 제거합니다. | Friends | Friends |

메뉴의 일부 툴팁은 실제 동작을 정확하게 설명하지 않습니다. Loud Audio는 소리의 크기와 관계없이 모든 오디오 소스를 제거하며, Long Range Audio는 오디오를 제거하는 대신 들리는 범위를 줄입니다.

스크립팅 브랜치(public-scripting)에서 Scripts 필터는 아바타와 프롭의 WASM 스크립트를 제거하므로 숨기도록 설정한 플레이어의 클라이언트에는 스크립트 복사본 자체가 존재하지 않습니다. 기본 설정에서는 착용자나 프롭을 소환한 플레이어와 그 친구의 클라이언트에서 스크립트가 실행됩니다. 월드에는 필터를 적용하지 않으므로 월드 스크립트는 모든 플레이어의 클라이언트에서 실행됩니다.

Quick Menu의 플레이어 목록에서 Avatar Visibility는 Force Hide, Force Lookalike, Use Content Filter(기본값), Force Show를 제공하며 Prop Visibility는 Force Hide, Use Content Filter, Force Show를 제공합니다. 개인 차단 설정에서 플레이어나 특정 아바타에 Force Show를 선택하면 필터가 제거하도록 설정된 카메라, 조명, 동적 본, 동적 메시, 동적 물리 콜라이더, 스크립트도 유지합니다. 오디오, 파티클, 콜라이더, 셰이더 필터는 계속 적용됩니다. 프롭에 Force Show를 적용해도 이처럼 유지되는 항목은 없습니다.

Filter Own Avatar(기본값으로 켜짐)가 켜져 있으면 자신의 아바타를 친구의 아바타로 취급해 필터를 적용합니다. 끄면 자신의 아바타에 Force Show를 선택한 것처럼 처리합니다. 테스트할 때는 자신의 Friends 설정에 따라 착용한 아바타의 모습이 달라질 수 있다는 점을 고려합니다.

기본 `public` 브랜치에서는 Lua와 WASM 스크립트가 허용 목록에 없으므로 모든 아바타, 프롭, 월드에서 제거합니다. 스크립팅 브랜치(public-scripting)에서만 실행됩니다.

아바타에서 제거되지 않은 콜라이더에 Rigidbody가 없으면 중력이 없는 키네마틱 `Rigidbody`를 추가합니다. 로컬 아바타의 골반 본 아래에 있는 일반 콜라이더는 착용자를 밀어내지 않도록 항상 제거합니다. 아바타와 프롭의 파티클은 2번 레이어(`Ignore Raycast`)와 충돌하지 않으며, 콜라이더 힘은 최대 `1000000`으로 제한됩니다.

Show Lookalikes for(Nobody, Friends, Everyone 중 선택, 기본값 Everyone, `ContentFilterLookalikes`로 저장)는 콘텐츠를 제거하는 설정이 아닙니다. 표시되지 않는 아바타를 대신해 누구의 Lookalike를 표시할지 결정하며, 설정에서 제외된 플레이어에게는 대체 모델을 표시합니다([Lookalike](/avatars/lookalikes) 참조).

### 용량 제한 [#size-limits]

각 플레이어는 아바타와 프롭에 각각 두 가지 용량 제한을 설정합니다. 다운로드 용량 제한의 기본값은 `200` MB(`ContentFilterMaxDownloadSize`, 프롭은 `ContentFilterPropsMaxDownloadSize`), 압축 해제 후 용량 제한의 기본값은 `500` MB(`ContentFilterMaxDecompressedSize`, `ContentFilterPropsMaxDecompressedSize`)입니다. 여기서 1 MB는 1,048,576바이트입니다. 다운로드 용량은 파일 크기이며, 압축 해제 후 용량은 ChilloutVR 서버에서 업로드한 콘텐츠에 대해 제공하는 수치로 2026.6.0 릴리스 노트에서는 예상 메모리 사용량이라고 설명합니다. 게임은 다운로드 용량을 먼저 확인하며, 제한값 `0`은 제한 없음을 뜻합니다. 압축 해제 후 용량 수치가 제공되지 않는 콘텐츠는 항상 해당 검사를 통과합니다. 이전에 하나의 용량 제한만 있던 설정에서 제한값을 지정한 경우 그 값을 다운로드 용량 제한으로 유지합니다.

자신의 아바타, Build & Test 아바타, 개인 차단 설정에서 Force Show를 선택한 아바타와 프롭, 월드는 용량을 검사하지 않습니다. 자신의 프롭은 로컬 프롭 필터링(`PlayerLocalPropFiltering`, 기본값으로 켜짐)이 활성 상태인 동안 자신이 설정한 용량 제한을 적용받습니다. 제한을 초과한 프롭을 소환하면 Prop spawn refused와 함께 "Over your max download size" 또는 "Over your max decompressed size"가 나타납니다. 제한을 초과한 프롭을 그래도 받게 되면 Your prop was removed 메시지와 함께 제거됩니다.

## 필터링 중 적용하는 제한 [#limits-applied-while-filtering]

일부 컴포넌트는 로드한 복사본마다 개수를 확인해 한도를 넘은 항목을 제거합니다. 아바타와 프롭에는 오디오 소스와 오디오 필터를 각각 100개까지, 프롭에는 동영상 플레이어를 하나까지 유지합니다. 나머지 수치와 플레이어가 켤 수 있는 실험 설정 Advanced Safety의 한도는 [콘텐츠 제한](/cck/content-limits)에 나와 있습니다.

## 오디오 [#audio]

각 복사본을 준비할 때 모든 `AudioSource`는 아바타, 프롭 또는 월드의 믹서 그룹으로 연결되고 초기 우선순위가 지정됩니다. 월드는 64, 아바타는 128, 프롭은 192입니다. 게임은 로드 시 한 번만 우선순위를 설정하고 이후 다시 설정하지 않습니다.

아바타와 프롭의 오디오 소스는 Spatial Blend 값과 관계없이 항상 Spatialize가 켜지며 게임의 공간화 플러그인을 거칩니다. 게임은 공간화 플러그인에 아바타 소스는 40 m, 프롭 소스는 80 m, 근거리 소스는 15 m의 범위 제한을 지정합니다. 콘텐츠를 보는 플레이어가 Long Range Audio에서 해당 아바타나 프롭의 장거리 오디오를 숨기도록 설정하면 소스 자체는 유지하고 근거리 소스로 설정합니다. 월드의 오디오 소스는 제작 시 지정한 Spatialize 설정을 유지합니다. [CVR Particle Sound](/cck/components/cvr-particle-sound)의 소리도 소속된 콘텐츠에 따라 같은 아바타, 프롭, 월드 규칙을 따릅니다.

## 차단된 콘텐츠, Lookalike와 이름표 상태 [#blocked-content-lookalikes-and-the-nameplate-status]

콘텐츠를 보는 플레이어에게 아바타를 로드할 수 없거나 로드하지 않아야 할 때 게임은 더 이상 사유가 적힌 대체 아바타로 교체하지 않습니다. 대신 착용자의 [Lookalike](/avatars/lookalikes) 또는 착용자의 플레이어 색상이 적용된 게임 내장 대체 모델을 표시하며, 착용자의 이름표에 사유를 상태 문구로 표시합니다. 착용자가 Generic 아바타를 사용하면 휴머노이드 Lookalike나 대체 모델을 게임의 Generic 대체 모델로 바꿉니다.

아바타가 표시되지 않는 사유가 모두 다음 항목에 해당할 때만 Lookalike를 사용합니다. 호환되지 않는 콘텐츠, Build & Test 아바타 또는 Lookalike 미리보기, 두 가지 용량 제한, Show Avatars for 설정, Flashing Effects, Screen Effects 또는 Jumpscare 태그, 서버 처리, Force Lookalike입니다. 제작자가 Lookalike에는 아바타의 태그가 하나도 적용되지 않는다고 표시한 경우 성인용 콘텐츠와 Explicit, Suggestive, Violence, Gore, Horror 태그로 차단되더라도 Lookalike를 사용합니다. Force Lookalike를 제외하면 콘텐츠를 보는 플레이어의 Show Lookalikes for 설정에 착용자가 포함되어야 합니다. Force Hide를 선택한 플레이어에게는 항상 대체 모델을 표시합니다. 아바타 복사본 로드에 실패한 플레이어에게도 붉은 홀로그램 형태의 대체 모델을 표시합니다.

이전 대체 아바타의 문구에 대응하는 이름표 상태는 다음과 같습니다.

| 이전 대체 아바타의 문구 | 이름표 상태 |
|---------------------------------|------------------|
| Not Logged In | Not logged in, 로그인 룸에서 자신의 이름표에 표시 |
| Avatar Removed | Removed |
| Failed to load Avatar, Bundle Load Failure, Async Error, Error | Failed to load, 서버 처리에 실패하거나 착용자 자신의 클라이언트에서 아바타를 로드하지 못한 경우도 포함 |
| Content Incompatible | Incompatible, Build & Test 아바타와 이제는 Lookalike 미리보기도 포함 |
| Blocked by Max Size | Download size 또는 Decompressed size |
| Avatar Blocked by Self Moderation | Self Moderation, Force Hide를 선택한 경우에도 표시 |
| Avatar Blocked by Visibility | Visibility, Show Avatars for 설정에 의해 차단된 경우 |
| Avatar Blocked for Mature Content | Mature |
| Avatar Blocked by (태그 이름) | 태그 이름, 사유가 더 있으면 뒤에 ` +` 표시 |

로드 진행 상황과 개인 차단 설정을 나타내는 상태 문구도 새로 추가되었습니다. Queued, Downloading N%, Loading, Waiting for wearer, Processing, Processing paused, Lookalike, Shown이 있습니다. 모든 상태와 의미는 [Lookalike](/avatars/lookalikes#the-nameplate-status)에 나와 있습니다.

자신의 아바타를 로드하지 못하면 붉은 홀로그램 형태의 대체 모델을 착용합니다. Lookalike와 대체 모델에는 아바타에 적용되는 필터링과 준비 작업을 수행하지 않습니다. 렌더링할 때는 아바타와 같은 플레이어 레이어를 사용합니다. 자신의 모델은 `PlayerLocal`(8), 다른 모든 플레이어의 모델은 `PlayerNetwork`(10)입니다.

프롭에는 대체 모델이 없으므로 차단되면 소환되지 않습니다. 자신의 프롭이 차단되면 HUD에 Your prop was removed와 함께 사유("Prop Blocked by Self Moderation", "Blocked by Download Size", "Blocked by Decompressed Size", 태그 이름)가 표시됩니다. 자신의 프롭에는 표시 필터를 적용하지 않으며 시스템이 소환한 프롭은 차단하지 않습니다.

## 성인용 콘텐츠와 콘텐츠 태그 [#mature-content-and-content-tags]

태그는 업로드 시 설정한 콘텐츠 메타데이터에서 가져옵니다. `Gore`, `Horror`, `Jumpscare`, `Explicit`(노출), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects`, `LongRangeAudio`가 있으며 다음 순서로 확인합니다.

1. 개인 차단 설정에서 플레이어나 특정 아바타에 Force Lookalike를 선택했으면 다른 검사를 하기 전에 Lookalike(없으면 대체 모델)를 표시하며 상태는 Lookalike로 나타납니다. `Explicit` 또는 `Gore` 태그가 있고 성인용 콘텐츠 설정이 꺼져 있으면 성인용 콘텐츠로 차단하며 상태는 Mature입니다. 자신의 아바타에는 강제 표시를 적용하지 않습니다.
2. Force Hide를 선택한 아바타나 프롭은 차단합니다. 아바타에는 Self Moderation 상태가, 프롭에는 Prop Blocked by Self Moderation 메시지가 나타납니다.
3. `Explicit` 또는 `Gore` 태그가 있는 콘텐츠는 성인용 콘텐츠로 처리합니다. 플레이어의 성인용 콘텐츠 설정이 꺼져 있으면 차단합니다(계정에서 잠금을 해제하고 설정을 켜야 표시됩니다). 상태는 Mature(프롭은 Prop Blocked for Mature Content)이며 개인 차단 설정에서 강제로 표시해도 차단은 해제되지 않습니다.
4. 이 단계부터 Force Show를 선택한 콘텐츠는 표시합니다.
5. `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror`, `Jumpscare` 태그별로 Avatar Tag Blocking 또는 Prop Tag Blocking의 해당 설정이 착용자나 소환한 플레이어의 콘텐츠를 숨기도록 되어 있으면 차단합니다. Explicit과 Gore, Death, Cruelty의 기본값은 Hide이고 나머지는 Show입니다.
6. Show Avatars for 또는 Show Props for 설정을 적용합니다(상태는 Visibility). 자신의 아바타와 프롭은 이 설정을 적용하지 않습니다.
7. 지금까지 검사를 통과한 아바타와 프롭은 다운로드 용량 제한에 이어 압축 해제 후 용량 제한을 검사합니다. Force Show를 선택한 콘텐츠와 자신의 아바타는 제외합니다.

5단계와 6단계가 모두 적용될 수 있으며, 이 경우 상태에는 Visibility를 먼저 표시하고 ` +`를 덧붙입니다. 아바타의 경우 Force Lookalike, Visibility, 용량 제한, Flashing Effects, Screen Effects, Jumpscare 태그로 표시되지 않더라도 착용자의 Lookalike를 표시합니다. Force Lookalike를 제외하면 콘텐츠를 보는 플레이어의 Show Lookalikes for 설정에 착용자가 포함되어야 합니다. 성인용 콘텐츠와 나머지 태그에 의해 차단된 경우 제작자가 Lookalike에는 아바타의 태그가 하나도 적용되지 않는다고 표시해야 Lookalike를 사용하며, Force Hide를 선택한 아바타는 항상 대체 모델을 표시합니다. 자세한 내용은 [Lookalike](/avatars/lookalikes#content-tags-and-filters)에 나와 있습니다.

`LoudAudio`와 `LongRangeAudio` 태그는 아바타나 프롭 전체를 차단하지 않습니다. 위 표의 오디오 필터는 태그와 관계없이 컴포넌트에 적용됩니다.

아바타의 [고급 태그 지정](/cck/components/cvr-avatar)을 사용하면 GameObject마다 태그를 지정할 수 있습니다. 항목은 Enable Advanced Tagging(`enableAdvancedTagging`)이 켜져 있을 때만 적용되며, 꺼져 있으면 목록을 채워도 아래의 모든 검사에서 무시합니다. 복사본을 준비할 때 콘텐츠를 보는 플레이어의 태그 필터에 걸리는 항목을 제거하고 해당 항목의 `fallbackGameObject`를 활성화합니다. 플레이어의 성인용 콘텐츠 설정이 꺼져 있으면 `Explicit` 또는 `Gore` 태그가 있는 항목도 제거합니다. 계정에서 성인용 콘텐츠의 잠금을 해제하지 않았다면 번들을 로드할 때 이미 제거됩니다.

## 서버 처리 [#server-processing]

ChilloutVR 서버에서는 업로드된 아바타, 프롭, 월드를 처리합니다. API에서 아직 업로드한 콘텐츠를 처리 중이라고 알려 주면 게임은 파일을 다운로드하기 전에 시간 제한 없이 작업이 끝날 때까지 기다립니다. 2026.6.0 릴리스 노트에 따르면 현재 Unity 버전에 맞게 콘텐츠를 수정하고 비 SPI 셰이더가 VR에서 렌더링되도록 보정합니다. Build & Test 번들은 로컬 디스크에서 로드하며 서버 처리를 거치지 않습니다.

| 콘텐츠 | 처리 중 | 처리 실패 | 처리 일시 중지 |
|---------|-----------------------|-------------------|-------------------|
| 월드 | 로드 진행 표시기에 Server Processing World가 나타납니다. | HUD에 World unavailable, "Processing it failed, job <id>" 경고가 나타납니다. 로드 진행 표시기에는 Processing Failed가 표시됩니다. | HUD에 World unavailable, "Processing is paused for maintenance" 경고가 나타납니다. 로드 진행 표시기에는 Processing Paused가 표시됩니다. |
| 자신의 아바타 | 대체 모델을 착용하고 이름표에 Processing 상태가 나타납니다. | HUD에 Avatar unavailable, "Processing it failed, job <id>"가 나타나고 붉은 홀로그램 형태의 대체 모델을 착용합니다. | HUD에 Avatar unavailable, "Processing is paused for maintenance"가 나타나고 붉은 홀로그램 형태의 대체 모델을 착용합니다. |
| 다른 플레이어의 아바타 | 착용자의 이름표에 Processing이 표시되며 Lookalike 또는 대체 모델이 보입니다. | Failed to load 상태, 붉은 홀로그램 형태의 대체 모델 | Processing paused 상태, 대체 모델 |
| 인스턴스 내 프롭 | 모든 플레이어에게 프롭이 로드 중인 상태로 유지되다가 처리가 완료되면 로드됩니다. | 소환한 플레이어에게 Your prop was removed, "Processing it failed, job <id>"가 나타나고 프롭은 삭제됩니다. | 프롭이 로드되지 않습니다. |
| 오프라인에서 소환한 프롭 | HUD에 Prop is being processed, "It spawns once it's ready"가 나타납니다. 같은 월드에 있을 때만 소환됩니다. | HUD에 Cannot spawn prop, "Processing it failed, job <id>"가 나타납니다. | HUD에 Cannot spawn prop, "Processing is paused for maintenance"가 나타납니다. |

프롭 소환이 거부되면 Prop spawn refused와 함께 "Prop is being processed", "Processing it failed" 또는 "Processing is paused for maintenance"가 나타날 수도 있습니다. 월드 처리에 실패하면 로그에 `Server side processing failed for world <name> (<id>). This content will be unavailable. You can report this with job ID <id>`, 처리가 일시 중지되면 `Server side processing is paused for maintenance. World <name> (<id>) will be unavailable until it resumes`가 기록됩니다. 프롭 처리 실패 시에는 `Prop <prop id> (<instance id>) failed processing, job <id>`가 기록됩니다. 업로드한 콘텐츠의 처리 실패를 제보할 때는 작업 ID도 전달합니다.

## 커스텀 셰이더 필터링 [#custom-shader-filtering]

Custom Shaders에서 아바타나 프롭의 셰이더를 숨기도록 설정하면 해당 복사본의 모든 머티리얼을 개별 인스턴스로 만들고 `Shader.Find`로 인스턴스의 셰이더를 이름으로 다시 찾습니다. 같은 이름의 셰이더가 있으면 해당 셰이더를 사용하고, 없으면 Unity의 `Standard` 셰이더로 대체합니다. 애니메이션으로 머티리얼을 교체할 때만 사용하는 머티리얼도 포함하므로 교체 애니메이션으로 원래 셰이더가 다시 나타날 수 없습니다. 메뉴의 아바타 미리보기에는 파티클과 커스텀 셰이더 필터만 적용합니다.

`Standard` 셰이더는 이름이 같은 속성의 값을 유지하므로 기본 텍스처를 `_MainTex`에, 색상을 `_Color`에 저장하는 머티리얼은 대체 후에도 대체로 비슷한 모습으로 보입니다.

## Single Pass Instanced 미지원 셰이더 [#shaders-without-single-pass-instanced-support]

ChilloutVR은 VR에서 Single Pass Instanced(SPI) 방식으로 스테레오 렌더링을 수행합니다. 이전의 더블 와이드 스테레오 경로용 셰이더는 한쪽 눈에만 보일 수 있습니다. API에서는 업로드한 콘텐츠를 여전히 비 SPI로 표시할 수 있지만 상세 페이지에서는 더 이상 이에 대한 경고가 나타나지 않으며 어떤 월드에서도 비 SPI 아바타와 프롭의 셰이더를 교체하지 않습니다. 2026.6.0 릴리스 노트에 따르면 이제 ChilloutVR 서버에서 비 SPI 콘텐츠를 SPI 방식으로 렌더링할 수 있도록 보정합니다.

게임에서 여전히 비 SPI로 처리하는 월드는 VR에서 수동 멀티패스 방식으로 렌더링합니다. 눈마다 별도의 카메라로 렌더링하고 전역 셰이더 키워드 `CVR_NON_SPI_HACK`을 켭니다. 로그에는 `World loaded, non-SPI world detected. Manual multi-pass mitigation strategy selected.`가 기록됩니다. 이러한 월드에서 VR 모드로 전환할 때 더 이상 확인을 요청하지 않습니다. 데스크톱 모드에는 영향이 없으므로 이전 콘텐츠는 VR에서 테스트합니다.

## 레거시 콘텐츠 보정 [#legacy-content-fixes]

현재 게임 빌드는 이전 버전의 번들을 로드할 때 더 이상 보정하지 않습니다. 메시를 읽을 수 없는 `MeshCollider`는 그대로 두며, 비 SPI로 표시된 콘텐츠는 기존 셰이더를 유지합니다. Unity 2019 월드의 지형에 있는 풀을 번들의 흔들리는 풀 셰이더로 되돌리지 않습니다. Unity 6 이전 버전으로 빌드한 콘텐츠의 TextMeshPro 텍스트에 `keepGammaVertexColors`도 더 이상 적용하지 않습니다. 2026.6.0 릴리스 노트에 따르면 대신 ChilloutVR 서버에서 업로드한 콘텐츠를 현재 Unity 버전에 맞게 수정합니다([서버 처리](#server-processing) 참조). Unity 6 이전 버전으로 빌드한 월드의 TextMeshPro 머티리얼은 여전히 셰이더 이름으로 다시 조회합니다.

Mesh Collider에서 Cooking Options가 기본값과 다르거나 스케일이 균일하지 않으면 Unity가 콜라이더를 생성하기 위해 메시를 읽어야 합니다. 게임은 더 이상 읽을 수 있는 복사본을 만들지 않으므로 해당 메시의 Read/Write를 켭니다.

## 머티리얼 인스턴스 생성 [#material-instancing]

아바타와 프롭은 항상 모든 머티리얼을 개별 복사하는 것은 아닙니다. Minimal Instancing(Settings, Experimental, Content Filter에서 설정, 기본값으로 켜짐)이 켜져 있으면 렌더 텍스처를 사용하는 머티리얼만 로드한 복사본마다 개별 인스턴스로 생성합니다. 콘텐츠에 Lua 또는 WASM 스크립트가 있거나 커스텀 셰이더 필터가 셰이더를 교체하거나 플레이어가 해당 설정을 끄면 모든 머티리얼을 복사합니다. 나머지 머티리얼은 번들의 공유 머티리얼로 남아 해당 아바타나 프롭의 모든 로드된 복사본에서 사용합니다.

복사한 머티리얼이 사용하는 렌더 텍스처, 카메라 대상 텍스처, 동영상 플레이어 출력 텍스처도 각각 복사하며 실시간 Custom Render Texture는 Unity 대신 게임에서 갱신합니다. 머티리얼을 하나라도 복사하면 Animator Controller도 복사해 머티리얼 교체 애니메이션에서 복사본을 참조하도록 합니다. 월드에는 복사본별 머티리얼을 생성하지 않습니다.

공유 머티리얼의 값을 바꾸면 인스턴스에 있는 모든 복사본에 변경 사항이 적용됩니다. [CVR Material Driver](/cck/components/cvr-material-driver)는 공유 머티리얼에 값을 쓰므로 아바타마다 다르게 표시하려면 렌더러의 머티리얼 속성을 애니메이션합니다. 이 경우 Unity는 에셋을 변경하지 않고 렌더러마다 개별 적용합니다.

## 필터의 공통 처리 [#other-things-the-filter-always-does]

| 대상 | 변경 사항 |
|----|--------|
| 모든 콘텐츠 | 모든 GameObject의 태그를 `Untagged`로 바꿉니다. 대상이 없거나 해당 콘텐츠 유형에서 허용하지 않는 타입이나 메서드를 호출하거나 콘텐츠 밖의 오브젝트를 참조하는 UnityEvent 호출은 비활성화합니다. |
| 아바타와 프롭 | 렌더러의 정렬 레이어는 `0`, 정렬 순서는 최대 `1`로 설정합니다. 대상 텍스처가 없는 `Camera`는 제거하고 카메라 깊이는 `1`부터 `99`까지로 제한합니다. 모든 오디오 소스의 Spatialize를 켭니다([오디오](#audio) 참조). |
| 월드 | 대상 텍스처가 없는 `Camera`는 비활성화합니다. 예약 레이어에 있는 오브젝트는 `Default`로 옮깁니다([레이어](/cck/layers) 참조). |
| 프롭 | 프롭에서 사용할 수 없는 레이어의 오브젝트를 `Default`로 옮깁니다([레이어](/cck/layers) 참조). |
| 아바타 | 모든 오브젝트를 로컬 또는 원격 플레이어 레이어로 옮깁니다. |

## 필터를 고려한 콘텐츠 구성 [#making-your-content-survive-the-filter]

| 사용하는 항목 | 구성 방법 |
|------------|---------|
| 오디오 | 오디오 소스를 100개 미만으로 유지하고, 모든 곳에서 소리가 들리도록 Spatial Blend에 의존하는 대신 공간화 플러그인의 범위 제한 안에서 소리가 잘 들리도록 구성합니다([오디오](#audio) 참조). 대부분의 플레이어가 친구의 오디오 필터만 허용하므로 오디오 필터에 의존하지 않도록 구성합니다. |
| 카메라와 프로젝터 | 모든 카메라에 대상 렌더 텍스처를 지정하고 필터링을 통해 카메라를 제거해도 콘텐츠가 자연스럽게 보이도록 구성합니다. |
| 커스텀 셰이더 | `_MainTex`와 `_Color`를 지정해 `Standard` 셰이더로 대체된 후에도 자연스럽게 보이도록 하고 SPI를 지원하는 셰이더를 사용합니다. |
| 이전 업로드 | 최신 CCK로 다시 업로드합니다. 게임은 이전 콘텐츠를 로드할 때 더 이상 자체적으로 보정하지 않습니다. |
| 메시 콜라이더 | Cooking Options가 기본값과 다르거나 스케일이 균일하지 않은 Mesh Collider에 사용하는 메시의 Read/Write를 켭니다. |
| 태그가 지정된 부위 | 아바타의 실제 내용에 맞게 태그를 지정하고 Advanced Tagging 항목에 `fallbackGameObject`를 추가해 필터링되는 부위에 대체 오브젝트가 표시되도록 합니다. |
| 콜라이더, 천, 조명 | 콘텐츠를 보는 플레이어가 각각 끌 수 있으므로 없어도 동작하도록 구성합니다. |
| 스크립트 | 스크립트가 실행되지 않아도 콘텐츠를 사용할 수 있도록 구성합니다. 기본 설정에서 Lua 스크립트는 착용자나 프롭을 소환한 플레이어와 그 친구의 클라이언트에서만 시작되며, 스크립팅 브랜치의 WASM 스크립트도 이들의 클라이언트에만 존재합니다. 공개 브랜치에서는 Lua와 WASM 스크립트를 모두 제거합니다. |
| 파일 크기 | 모든 플레이어의 초기 제한값인 다운로드 용량 200 MB, 압축 해제 후 용량 500 MB 미만으로 아바타와 프롭을 구성합니다. 제한값을 낮춘 플레이어도 고려해 가능한 한 더 줄입니다. |
| 아바타가 표시되지 않을 때의 모습 | 다른 플레이어가 아바타를 필터링하거나 숨기거나 아직 로드하지 않았을 때 보이는 [Lookalike](/avatars/lookalikes)를 확인합니다. |
| GameObject 태그 | 모두 `Untagged`로 초기화되므로 태그에 의존하지 않도록 구성합니다. |
| UnityEvent | 같은 콘텐츠 내부에서 허용되는 대상만 호출합니다. |
| 공유 머티리얼 | 위 설명과 같이 개별 인스턴스로 생성하지 않은 머티리얼의 변경 사항은 모든 복사본에 나타난다는 점을 고려합니다. |

## 텍스처에 렌더링하는 카메라 [#cameras-that-render-to-a-texture]

카메라가 `targetTexture`에 한 번이라도 렌더링하면 게임은 카메라의 동작을 해당 GameObject의 활성 상태와 연결합니다. GameObject를 비활성화할 때 카메라가 켜져 있으면 카메라를 끄고, GameObject를 다시 활성화할 때는 그사이에 스크립트나 애니메이션에서 카메라를 껐더라도 다시 켭니다. 따라서 GameObject가 비활성 상태일 때 카메라 컴포넌트를 꺼도 GameObject를 다시 활성화하면 카메라가 켜질 수 있습니다.

## 관련 문서 [#related]

콘텐츠 유형별로 유지할 수 있는 컴포넌트와 제거된 항목을 확인하는 방법은 [허용 컴포넌트](/cck/allowed-components), 콘텐츠별 개수 한도는 [콘텐츠 제한](/cck/content-limits), 레이어 규칙은 [레이어](/cck/layers), 아바타가 표시되지 않을 때 다른 플레이어에게 보이는 모습은 [Lookalike](/avatars/lookalikes)에 나와 있습니다. [CCK 컴포넌트](/cck/components/)의 개별 페이지에서는 컴포넌트별 필터 범주를 확인할 수 있습니다.
