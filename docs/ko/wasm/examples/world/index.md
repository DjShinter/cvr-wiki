---
title: 월드 컨텍스트와 예제
description: "프롭에서는 쓸 수 없지만 월드에서는 지원하는 WASM 기능과 월드 스크립트의 제약을 설명하고, 게임 예제 전체를 소개합니다."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

월드 스크립트는 프롭에 제공되는 바인딩을 모두 쓸 수 있으며, 권한을 받아 사용하는 `FileStorage` 외에도 `WorldPermissions`, `WorldSettings`, `World`, 월드 전용 Unity 타입을 사용할 수 있습니다. 씬 오브젝트를 변경할 때는 대상이 현재 로드된 월드 씬에 속해 있어야 범위 검사를 통과합니다. 대부분의 게임은 상태를 보존할 저장소가 필요하고 공유 상태를 누가 결정할지도 정해야 하므로 월드에 구현하는 편이 적합합니다.

## 월드 스크립트의 지원 기능 [#what-world-scripts-can-do]

월드 스크립트는 프롭 스크립트가 지원하는 모든 기능을 사용할 수 있으며, `LocalPlayer.CharacterController`의 `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` 등의 메서드로 로컬 플레이어를 움직이거나 이동 특성을 조절할 수도 있습니다. 로컬 플레이어를 재소환하려면 `LocalPlayer.Respawn()`을 호출합니다.

월드별 데이터를 저장하는 데는 `FileStorage`를 사용합니다. 저장소를 쓰려면 `FileStorageApiAllowed` 권한이 필요하고, 현재 게임 빌드에서 파일을 생성하려면 `FileStorageReadRawFiles` 권한도 있어야 합니다. 사용자 신원 정보, HTTP 또는 저장소에 대한 접근 권한은 `WorldPermissions.Request(...)`로 사용자에게 요청합니다. `WorldSettings.SetPropVisibility`와 `WorldSettings.SetPlayerVisibility`는 사용할 수 있지만, CCK 스텁에 있는 나머지 `WorldSettings` 메서드(`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`)에는 아직 호스트 바인딩이 없어 호출해도 아무 동작도 하지 않습니다. 월드 스크립트가 읽을 수 있는 값에는 `World.GetCurrentWorld().Name`과 `ContentId`도 포함됩니다.

월드 씬에 속한 트랜스폼은 범위가 `Self`이므로 읽고 변경할 수 있습니다. `Portal.SetPosition`과 `SetRotation`으로 포털의 위치와 회전을 바꿀 수 있으며, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`도 사용할 수 있습니다.

입력값을 바꾸는 `CVRInput.Set*`는 `OnInputReady()` 메서드 안에서 호출합니다. 월드 VM은 이 이벤트가 끝난 직후 입력값을 게임에 복사하며, 메서드가 없으면 아무 값도 복사하지 않습니다.

## 월드 스크립트의 제약 [#what-world-scripts-still-cannot-do]

원격 아바타는 외부 콘텐츠에 해당하므로 월드 스크립트가 계층 구조를 변경하려 하면 범위 검사를 통과하지 못합니다. 클라이언트가 움직일 수 있는 대상도 로컬 플레이어로 한정되므로, 다른 플레이어를 움직이려면 메시지를 보내 그 플레이어의 클라이언트가 로컬에서 이동을 처리하도록 구성합니다.

월드 스크립트는 포털을 만들거나 프롭을 소환할 수 없으며, `FileStorage`, `Networking`, HTTP 권한이 허용하는 범위 밖에서는 파일 시스템이나 네트워크에 직접 접근할 수 없습니다. `[DefaultExecutionOrder]`는 한 VM 안의 비헤이비어끼리만 순서를 정하므로 Unity나 CVR 시스템을 기준으로 스크립트의 실행 순서를 조정할 수도 없습니다.

## 월드 스크립트의 구현 방식 [#patterns-that-work]

권한은 `Start`에서 한 번 요청한 뒤 `OnWorldPermissionsChanged`에서 다시 확인합니다.

점수, 차례, 게임 단계처럼 공유하는 상태는 한 플레이어에게 처리 권한을 맡깁니다. 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않으므로, 각 클라이언트가 `Player.GetAllPlayers()`의 결과에서 네트워크 ID가 가장 낮은 플레이어를 고르면 모두 같은 플레이어를 선택하게 됩니다. 이때 사용할 헬퍼는 [네트워킹](/wasm/networking#authority-patterns)에 있습니다. 이 방식으로 플레이어를 선택했든 특정 플레이어를 따로 지정했든, 메시지를 받을 때마다 송신자가 처리 권한을 가진 플레이어인지 확인합니다. 메시지는 `BufferWriter`로 쓰고 `BufferReader`로 읽습니다. 1바이트 태그와 기본 타입 값 몇 개로 구성하면 JSON보다 메시지가 작고 같은 입력에 대해 항상 같은 형식으로 인코딩됩니다.

`FileStorage.WriteFile`은 파일 전체를 다시 쓰므로 매 프레임 호출하지 않고, 주요 이벤트가 발생했을 때나 디바운스 타이머가 만료됐을 때 저장합니다. HUD의 TMP 텍스트도 매 프레임 쓰지 않고 상태가 바뀔 때만 갱신합니다. 게임이 끝나면 `LocalPlayer.CharacterController.Reset()`이나 `ResetOverrideGravity()`로 플레이어에 적용한 변경을 되돌립니다.

## 자주 발생하는 구현 실수 [#common-mistakes]

플레이어 목록 검색이나 임시 오브젝트 생성처럼 실행 비용에 상한이 없는 작업은 매 프레임 반복하지 않습니다. 호스트가 게스트를 호출할 때마다 에포크 한도가 적용되며, 현재 게임 빌드의 월드 VM에서는 이 한도인 50 ms를 넘으면 트랩이 발생합니다. 한도 안에서 코드를 실행하는 방법은 [성능](/wasm/performance/)에서 다룹니다.

`OnApplicationQuit`를 포함해 허용되지 않은 이벤트는 전달되지 않으며, Unity의 `[RuntimeInitializeOnLoadMethod]`를 붙인 코드도 실행되지 않습니다. 초기화에는 `Start`나 CCK의 `[WasmRuntimeInitializeOnLoadMethod]`를 사용합니다.

`Time.time`은 씬을 로드할 때 초기화되므로 실제 시각을 구하는 데 적합하지 않습니다. 세션이 달라도 시각을 비교할 수 있어야 한다면 `DateTimeOffset.UtcNow`를 사용합니다.

## 월드 게임 예제 [#included-in-this-book]

| 예제 | 주요 기능 |
|---------|---------------|
| [클리커 게임](/wasm/examples/world/clicker/) | 버튼 하나로 클릭 횟수를 늘리고 정해진 기준값에 도달할 때마다 오브젝트를 해금합니다. |
| [방치형 게임](/wasm/examples/world/idle/) | 시간에 따라 자원이 쌓이며, 접속하지 않은 동안의 진행도 반영합니다. |
| [비주얼 노벨](/wasm/examples/world/visual-novel/) | 트리 형태로 분기하는 대화에서 텍스트를 순차적으로 표시합니다. |
| [턴제 게임](/wasm/examples/world/turn-based/) | 두 플레이어가 격자판에서 겨루며, 처리 권한을 가진 플레이어 한 명이 모든 수를 검증합니다. |
| [RPG](/wasm/examples/world/rpg/) | 싱글 플레이어 게임에서 능력치와 레벨 업, 저장과 불러오기를 구현합니다. |
| [네트워크 RPG](/wasm/examples/world/networked-rpg/) | 처리 권한을 가진 플레이어 한 명이 파티를 관리하는 멀티플레이어 RPG입니다. |

## 관련 문서 [#related]

접근 모델은 [권한](/wasm/permissions/), 사용자의 승인이 필요한 기능은 [월드 권한](/wasm/world-permissions/)에서 다룹니다. 데이터 저장 방법은 [파일 저장소](/wasm/file-storage/), 클라이언트 간 메시지 전송은 [네트워킹](/wasm/networking/)에 나와 있습니다.
