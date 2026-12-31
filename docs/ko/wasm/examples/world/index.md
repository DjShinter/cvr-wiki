---
title: 월드 컨텍스트와 예제
description: "프롭에 비해 월드 WASM 스크립트가 지원하는 추가 기능과 제약을 설명하고 게임 예제 전체를 소개합니다."
tags: [wasm, examples, world]
sourceHash: "95b9cd8260ea"
---

월드 스크립트는 가장 많은 기능을 사용할 수 있습니다. 프롭에서 쓸 수 있는 모든 기능에 더해 플레이어의 권한을 받아 사용하는 `FileStorage`, `WorldPermissions`, `WorldSettings`, 런타임 오브젝트 생성, 월드 전용 Unity 타입을 사용할 수 있고 월드 자체 씬의 모든 오브젝트를 변경할 수 있습니다. 대부분의 게임은 진행 데이터를 저장하고 모든 플레이어가 상태를 공유해야 하므로 월드에 구현하는 편이 적합합니다.

## 월드 스크립트의 지원 기능 [#what-world-scripts-can-do]

월드 스크립트는 프롭 스크립트의 모든 기능을 사용할 수 있습니다. 여기에는 `LocalPlayer.CharacterController`의 메서드(`TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` 등)로 로컬 플레이어를 움직이거나 이동 특성을 조절하는 기능, `LocalPlayer.Respawn()`으로 재소환하는 기능, `Portal.SetPosition`과 `SetRotation`으로 포털을 이동시키는 기능이 포함됩니다. 다음은 월드에서만 사용할 수 있는 기능입니다.

플레이어별, 월드별 데이터를 저장하려면 `FileStorage`를 사용합니다. 플레이어가 `FileStorageApiAllowed` 권한을 허용해야 하며, 현재 게임 빌드에서 새 파일을 만들려면 `FileStorageReadRawFiles` 권한도 필요합니다. `WorldPermissions.Request(...)`로 사용자 신원 정보, 파일 저장소 또는 HTTPS 접근 권한을 요청하면 `OnWorldPermissionsChanged`에서 플레이어의 선택을 확인할 수 있습니다. `WorldSettings.SetPropVisibility`와 `WorldSettings.SetPlayerVisibility`는 정상적으로 동작합니다. CCK의 `WorldSettings`에 있는 `SetPropUsability`, `SetPenVisibility`, `SetPenUsability`는 주석 안에만 있으므로 Unity와 스크립트 모듈 어디에도 없으며 호출하는 스크립트는 컴파일되지 않습니다. `World.GetCurrentWorld()`는 존재하지만 현재 게임 빌드에서는 예외가 발생하고 게임 로그에 `NotImplementedException`이 표시됩니다. `Name`과 `ContentId`도 마찬가지입니다.

월드 스크립트는 월드 씬의 모든 오브젝트를 읽고 변경할 수 있습니다. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`로 오브젝트를 생성할 수 있으며, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`도 사용할 수 있습니다.

월드 스크립트는 플레이어의 입력도 바꿀 수 있습니다. `OnInputReady()`라는 이름의 메서드 안에서 `CVRInput.Set*`로 값을 설정하면 해당 프레임의 플레이어 입력을 대체합니다. `OnInputReady` 외부에서 값을 설정하거나 프롭과 아바타에서 호출하면 아무 효과도 없습니다.

## 월드 스크립트의 제약 [#what-world-scripts-still-cannot-do]

프롭이나 아바타가 월드에 있더라도 다른 사람의 콘텐츠이므로 월드 스크립트에서 변경할 수 없습니다. 값을 쓰려고 하면 대상이 스크립트가 속한 콘텐츠가 아니라는 예외가 발생합니다. 프롭 제거는 예외입니다. `prop.Destroy()`는 로컬 플레이어가 소환한 프롭을 삭제하며 다른 사람이 소환한 프롭은 메뉴에서 Hide를 선택했을 때처럼 해당 클라이언트에서만 숨깁니다. 월드 스크립트는 모든 클라이언트에서 실행되므로 각 클라이언트에서 호출하면 모든 플레이어에게서 프롭이 사라집니다([CVR API](/wasm/api/cvr-bindings/#prop)). 다른 플레이어를 직접 움직일 수도 없습니다. 각 클라이언트는 자신의 로컬 플레이어만 움직일 수 있으므로 메시지를 보내 대상 플레이어의 클라이언트에서 이동을 처리하도록 합니다.

월드 스크립트는 포털을 생성하거나 프롭을 소환할 수 없으며, `FileStorage`와 `Networking` 외의 방법으로 파일 시스템이나 네트워크에 접근할 수 없습니다. 월드 권한에는 HTTPS Requests 권한이 있지만 현재 CCK 모듈에는 스크립트에서 요청을 보내는 API가 없습니다. `[DefaultExecutionOrder]`는 빌드되지만 현재 CCK에서는 효과가 없으므로 작성한 스크립트를 비롯해 어떤 실행 순서도 조정할 수 없습니다. 순서가 중요하면 한 스크립트에서 다른 스크립트를 호출합니다.

## 월드 스크립트의 구현 방식 [#patterns-that-work]

`Start`에서 권한을 한 번 요청하고 `OnWorldPermissionsChanged`에서 처리합니다. 이 이벤트는 월드를 로드할 때 저장된 권한 설정과 함께 전달되며, 플레이어가 새 설정을 적용할 때마다 다시 전달됩니다.

점수, 차례, 게임 단계처럼 공유하는 상태는 한 플레이어에게 처리 권한을 맡깁니다. 현재 게임 빌드의 `Networking.GetInstanceOwner()`는 실제 플레이어를 반환하지 않아 이 용도로 쓸 수 없으므로, 각 클라이언트가 `Player.GetAllPlayers()`에서 네트워크 ID가 가장 낮은 플레이어를 선택하면 모두 같은 플레이어를 선택하게 됩니다. 이때 사용할 헬퍼는 [네트워킹](/wasm/networking#authority-patterns)에 있습니다. 메시지를 받을 때마다 송신자가 예상한 처리 권한을 가진 플레이어인지 확인합니다. 메시지는 `BufferWriter`로 쓰고 `BufferReader`로 읽습니다. 1바이트 태그와 몇 개의 값으로 구성하면 JSON보다 크기가 작고 형식을 예측하기 쉽습니다.

`FileStorage.WriteFile`은 파일 전체를 다시 쓰므로 중요한 이벤트가 발생했을 때나 타이머에 따라 저장하고 매 프레임 저장하지 않습니다. HUD 텍스트도 상태가 바뀔 때만 갱신합니다. 게임이 끝나면 `LocalPlayer.CharacterController.Reset()` 또는 `ResetOverrideGravity()`로 플레이어에 적용한 변경을 되돌립니다.

## 자주 발생하는 구현 실수 [#common-mistakes]

매 프레임 긴 플레이어 목록을 검색하거나 큰 임시 오브젝트를 생성하는 등 한 이벤트에서 실행량에 상한이 없는 작업은 피합니다. 스크립트를 호출할 때마다 실행 시간 제한이 적용됩니다. 월드에서는 10~200ms이며, 시간을 초과하면 호출이 중단되고 게임 로그에 오류가 남습니다. 구체적인 수치는 [제한](/wasm/limits/), 한도 내에서 실행하는 방법은 [성능](/wasm/performance/)에 나와 있습니다.

`OnApplicationQuit`, `OnApplicationFocus`, `OnApplicationPause`, `OnGUI`는 호출되지 않습니다. Unity의 `[RuntimeInitializeOnLoadMethod]`와 CCK의 `[WasmRuntimeInitializeOnLoadMethod]`는 스크립트에서 사용할 수 없어 빌드되지 않으므로 초기화 코드는 `Awake` 또는 `Start`에 작성합니다.

`Time.time`은 게임을 실행한 시점부터 초 단위로 경과 시간을 계산하므로 세션 간 시간 측정이나 클라이언트 간 시각 비교에 적합하지 않습니다. 스크립트에서도 실제 UTC 시각을 얻을 수 있는 `DateTimeOffset.UtcNow`를 사용합니다.

## 월드 스크립트 테스트 [#testing-world-scripts]

CCK 빌더의 Build & Test는 로컬 클라이언트에 월드를 로드합니다. 싱글 플레이어 로직, 저장 기능, 권한 요청을 테스트할 수 있습니다. 네트워킹 기능을 테스트하려면 월드를 업로드하고 두 번째 클라이언트(다른 플레이어 또는 두 번째 계정)에서 같은 인스턴스에 들어옵니다. 월드에 저장된 파일과 권한 설정을 초기화하려면 [05: 파일 저장소 메모장](../05-file-storage-notepad.md)에 설명된 대로 `%LOCALAPPDATA%\ChilloutVR\WorldData\` 아래의 해당 월드 폴더를 삭제합니다. Build & Test는 별도 월드 ID를 사용하므로 업로드한 월드와 폴더가 다릅니다.

## 이 섹션의 예제 [#examples-in-this-section]

| 예제 | 주요 내용 |
|---------|---------------|
| [클리커 게임](/wasm/examples/world/clicker/) | 버튼 하나로 수치를 늘리고 기준값에 도달하면 기능을 해금하는 게임 |
| [방치형 게임](/wasm/examples/world/idle/) | 오프라인 진행을 포함한 시간 기반 자원 생산 |
| [비주얼 노벨](/wasm/examples/world/visual-novel/) | 텍스트가 순차적으로 표시되는 분기형 대화 트리 |
| [턴제 게임](/wasm/examples/world/turn-based/) | 처리 권한을 가진 플레이어 한 명이 모든 수를 검증하는 2인용 격자 게임 |
| [RPG](/wasm/examples/world/rpg/) | 싱글 플레이어 능력치, 레벨 업, 저장과 불러오기 |
| [네트워크 RPG](/wasm/examples/world/networked-rpg/) | 처리 권한을 가진 플레이어 한 명이 파티를 관리하는 멀티플레이어 버전 |

## 관련 문서 [#related]

접근 모델은 [권한](/wasm/permissions/), 플레이어가 선택하는 권한 설정은 [월드 권한](/wasm/world-permissions/)에서 다룹니다. 데이터 저장은 [파일 저장소](/wasm/file-storage/), 클라이언트 간 메시지 전송은 [네트워킹](/wasm/networking/)에 나와 있습니다.
