---
title: 월드 컨텍스트 예제
description: "월드의 WASM 스크립트가 프롭보다 더 할 수 있는 일과 여전히 할 수 없는 일, 그리고 전체 게임 예제를 소개합니다."
tags: [wasm, examples, world]
sourceHash: "a955ba124477"
---

월드 스크립트에는 프롭에서 쓰는 바인딩에 더해 `FileStorage`(권한 필요), `WorldPermissions`, `WorldSettings`, `World`와 월드 전용 Unity 타입이 모두 바인딩됩니다. 오브젝트가 현재 로드된 월드 씬에 속해 있으면 그 오브젝트에 대한 쓰기는 범위 검사를 통과합니다. 대부분의 게임은 진행 상태를 저장해야 하고, 여러 플레이어가 같은 상태를 보려면 한쪽에서 그 상태를 결정해야 하므로 월드에 구현하는 편이 적합합니다.

## 월드 스크립트로 할 수 있는 일

월드 스크립트는 프롭 스크립트의 모든 기능을 사용할 수 있습니다. 여기에 더해 `LocalPlayer.CharacterController`의 `TeleportTo`, `SetPosition`, `SetVelocity`, `AddForce`, `LaunchCharacter`, `SetImmobilized`, `SetJumpImpulse`, `SetMaxWalkSpeed`, `SetOverrideGravity`, `IgnoreCollision` 등의 메서드로 로컬 플레이어를 움직이고 이동 특성을 조절할 수 있습니다. `LocalPlayer.Respawn()`을 호출하면 플레이어가 재소환됩니다.

월드별 저장 데이터에는 `FileStorage`를 사용합니다. `FileStorageApiAllowed` 권한이 필요하며, 현재 게임 빌드에서 파일을 만들려면 `FileStorageReadRawFiles`도 필요합니다. 사용자 신원 정보, HTTP 또는 저장소 접근 권한은 `WorldPermissions.Request(...)`로 요청합니다. `WorldSettings.SetPropVisibility`와 `WorldSettings.SetPlayerVisibility`는 동작합니다. CCK 스텁에 있는 나머지 `WorldSettings` 메서드(`SetPropUsability`, `SetPenVisibility`, `SetPenUsability`)는 아직 호스트 바인딩이 없어 아무 작업도 하지 않습니다. 월드 스크립트에서는 `World.GetCurrentWorld().Name`과 `ContentId`도 읽을 수 있습니다.

월드 씬의 트랜스폼을 읽고 변경할 수 있습니다(범위 `Self`). `Portal.SetPosition` / `SetRotation`으로 포털을 옮길 수 있고, `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`도 사용할 수 있습니다.

`CVRInput.Set*`로 입력을 바꾸려면 `OnInputReady()` 메서드 안에서 호출하세요. 월드 VM은 이 이벤트 직후 값을 게임으로 복사합니다. 메서드가 없으면 값이 복사되지 않습니다.

## 월드 스크립트로 할 수 없는 일

아바타는 외부 콘텐츠이므로 월드 스크립트가 원격 아바타의 계층 구조를 바꾸려고 하면 범위 검사를 통과하지 못합니다. 각 클라이언트는 자기 로컬 플레이어만 움직일 수 있습니다. 다른 플레이어를 움직이려면 메시지를 보내고 그 플레이어의 클라이언트에서 직접 이동을 처리하세요.

포털을 만들거나 프롭을 소환할 수 없고, `FileStorage`, `Networking`, HTTP 권한이 제공하는 범위를 벗어나 파일 시스템이나 네트워크에 직접 접근할 수 없습니다. 또한 `[DefaultExecutionOrder]`는 한 VM 안에서 비헤이비어 사이의 순서만 정하므로 Unity나 CVR 시스템을 기준으로 스크립트의 실행 순서를 바꿀 수 없습니다.

## 월드에 적합한 구현 방식

`Start`에서 권한을 한 번 요청하고 `OnWorldPermissionsChanged`에서 다시 확인하세요.

점수, 차례, 게임 단계처럼 공유하는 상태의 처리 권한은 플레이어 한 명에게 주세요. 현재 게임 빌드에서는 `Networking.GetInstanceOwner()`가 실제 플레이어를 반환하지 않습니다. 대신 모든 클라이언트에서 `Player.GetAllPlayers()`를 호출해 네트워크 ID가 가장 낮은 플레이어를 고르면 같은 플레이어를 선택하게 됩니다. 이때 쓸 수 있는 헬퍼는 [네트워킹](/wasm/networking#authority-patterns)에 있습니다. 메시지를 받을 때마다 송신자가 예상한 플레이어인지 확인하세요. 위에서 선택한 플레이어에게 권한을 줘도 되고, 특정 플레이어를 지정해도 됩니다. 메시지는 `BufferWriter`로 쓰고 `BufferReader`로 읽으세요. 1바이트 태그와 기본 타입 값 몇 개로 구성하면 JSON보다 크기가 작고 형식이 일정합니다.

`FileStorage.WriteFile`은 파일 전체를 다시 쓰므로 매 프레임 저장하지 마세요. 주요 이벤트가 발생했을 때 저장하거나 디바운스 타이머를 사용하세요. HUD의 TMP 텍스트도 상태가 바뀔 때만 갱신하세요. 게임이 끝나면 `LocalPlayer.CharacterController.Reset()`이나 `ResetOverrideGravity()`로 플레이어에 적용한 변경을 되돌리세요.

## 자주 하는 실수

플레이어 목록을 검색하거나 임시 오브젝트를 만드는 등 실행 비용에 상한이 없는 작업은 매 프레임 반복하지 마세요. 호스트가 게스트를 호출할 때마다 에포크 한도가 적용됩니다. 현재 게임 빌드에서 월드 VM의 한도는 50 ms이고, 이를 넘으면 VM에 트랩이 발생합니다. 한도 안에서 실행하는 방법은 [성능](/wasm/performance/)에서 확인하세요.

`OnApplicationQuit`를 비롯해 허용되지 않은 이벤트는 전달되지 않으며 Unity의 `[RuntimeInitializeOnLoadMethod]`를 붙인 코드도 실행되지 않습니다. `Start`나 CCK의 `[WasmRuntimeInitializeOnLoadMethod]`를 사용하세요.

`Time.time`은 씬이 바뀌면 초기화되므로 실제 시각을 재는 데 맞지 않습니다. 세션이 바뀌어도 시간을 비교해야 한다면 `DateTimeOffset.UtcNow`를 사용하세요.

## 이 문서에 포함된 예제

| 예제 | 볼 수 있는 기능 |
|---------|---------------|
| [클리커](/wasm/examples/world/clicker/) | 버튼 하나로 클릭 횟수를 쌓고 기준값에 따라 오브젝트를 해금합니다. |
| [방치형 게임](/wasm/examples/world/idle/) | 시간에 따라 자원이 생성되며 오프라인 진행도 반영합니다. |
| [비주얼 노벨](/wasm/examples/world/visual-novel/) | 분기형 대화에서 텍스트를 순차적으로 표시합니다. |
| [턴제 게임](/wasm/examples/world/turn-based/) | 두 플레이어가 격자에서 겨루고, 처리 권한을 가진 플레이어 한 명이 모든 수를 검증합니다. |
| [RPG](/wasm/examples/world/rpg/) | 싱글 플레이어의 능력치, 레벨 업, 저장 및 불러오기를 구현합니다. |
| [네트워크 RPG](/wasm/examples/world/networked-rpg/) | 처리 권한을 가진 플레이어 한 명이 파티를 관리하는 멀티플레이어 버전입니다. |

## 관련 문서

접근 모델은 [권한](/wasm/permissions/)에서, 사용자 승인이 필요한 기능은 [월드 권한](/wasm/world-permissions/)에서 확인하세요. 저장 데이터는 [파일 저장소](/wasm/file-storage/)에서, 클라이언트 간 메시지는 [네트워킹](/wasm/networking/)에서 설명합니다.
