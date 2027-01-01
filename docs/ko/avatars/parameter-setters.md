---
title: "파라미터 설정 경로"
description: "아바타 Animator 파라미터 변경(Advanced Settings 메뉴, OSC, 트리거, 스트림, Lua, WASM) 경로와 동기화."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "a0b26afff082"
---

아바타의 Animator 파라미터는 Advanced Settings 메뉴, OSC 앱, 아바타에 배치된 CCK 컴포넌트, 스크립트 등 여러 곳에서 변경할 수 있습니다. 다른 플레이어에게도 변경 사항이 보이는지는 값을 설정한 경로와 파라미터 자체에 따라 달라집니다. 착용자의 화면에서만 값이 바뀌거나 값을 써도 아무 반응이 없다면 이 문서에서 해당 경로의 동작을 확인합니다.

## 파라미터 변경 경로 [#who-can-change-a-parameter]

| 경로 | 설정할 항목 | 다른 플레이어에게 전달되는지 여부 |
| --- | --- | --- |
| Quick Menu 또는 Main Menu의 Advanced Settings 메뉴 | [CVR Avatar](/cck/components/cvr-avatar)의 Advanced Settings 목록에 항목 추가 | 예 |
| 프로필 및 메뉴 기본값 | 별도 설정 없음. 플레이어가 프로필을 저장하며, 기본값은 제작자가 설정한 메뉴 항목에서 가져옵니다. | 예 |
| OSC `/avatar/parameters/<name>` | 착용자의 PC에서 실행하는 OSC 앱, [OSC](/avatars/osc/) 참고 | 예 |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | 포인터가 들어갈 수 있도록 아바타에 트리거 영역 설정 | 예 |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), Output을 Avatar Animator로 설정 | 아바타의 스트림 항목, [파라미터 스트림](/avatars/parameter-streams/) 참고 | 예 |
| CVR Parameter Stream, Output을 Sub Animator로 설정 | 아바타 내부의 다른 `Animator`를 대상으로 하는 스트림 항목 | 아니요 |
| 아바타 자체의 `Animator`를 대상으로 하는 [CVR Animator Driver](/cck/components/cvr-animator-driver) | 애니메이션으로 슬롯 값을 변경하는 드라이버 | 예 |
| 아바타 컨트롤러의 [Animator Driver](/cck/state-behaviours/animator-driver) 상태 비헤이비어 | 상태 진입 및 이탈 시 실행할 작업 | 예, 착용자의 클라이언트에서 실행될 때 |
| Lua `SetParameter` | Lua 스크립트, [AvatarAPI](/lua/api/avatar-api#animator-parameters) 참고 | 로컬 플레이어 본인의 아바타에서는 예, 다른 플레이어의 아바타에서는 아니요 |
| WASM | 현재 스크립팅 빌드에서는 사용 불가, [WASM 스크립트](#wasm-scripts) 참고 | |

표에서 '예'는 착용자의 클라이언트에서 값을 쓴 뒤 고급 아바타 설정(AAS) 동기화를 통해 다른 모든 플레이어에게 전달한다는 뜻입니다. 동기화 슬롯이 있는 파라미터에만 해당합니다. CVR Avatar에서 Advanced Settings 체크박스를 선택하고, 이름이 `#`으로 시작하지 않으며, 트리거가 아니고, 3200비트 한도 안에 들어가는 파라미터여야 합니다([AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)). 슬롯이 없으면 어느 경로에서 값을 쓰든 착용자의 화면에서만 변경됩니다.

CVR Parameter Stream과 CVR Advanced Avatar Settings Trigger는 착용자의 클라이언트에 있는 아바타 복사본에서만 실행됩니다. 게임이 다른 플레이어의 클라이언트에서 아바타를 로드할 때 두 컴포넌트를 모두 제거하므로 Sub Animator 스트림 항목은 착용자의 화면에 있는 해당 `Animator`만 변경합니다.

Animator Driver 상태 비헤이비어는 Local Only를 선택하지 않으면 다른 플레이어의 클라이언트에 있는 복사본에서도 실행되며, 이때는 해당 복사본만 변경합니다. 모든 애니메이터 유형의 동작은 [동기화 규칙](/cck/state-behaviours/animator-driver#sync-rules) 표에서 확인할 수 있습니다. 아바타 자체의 `Animator`를 대상으로 하는 CVR Animator Driver도 각 플레이어의 클라이언트에서 애니메이션이 슬롯 값을 바꿀 때마다 해당 복사본의 파라미터를 변경합니다.

## 모든 경로의 공통 규칙 [#rules-every-path-shares]

메뉴, 프로필, OSC, 트리거, Avatar Animator 스트림 출력, Animator Driver 상태 비헤이비어, Lua는 모두 게임의 공통 파라미터 설정 기능을 거칩니다. 아바타 자체의 `Animator`를 대상으로 하는 CVR Animator Driver도 착용자의 클라이언트에서는 같은 기능을 사용합니다. 다음 규칙이 적용됩니다.

1. 이름은 대소문자까지 포함해 아바타의 `Animator`에 있는 파라미터와 정확히 일치해야 합니다. 컨트롤러에 선언되지 않은 이름으로 값을 쓰면 아무 메시지 없이 무시됩니다.
2. `GestureLeft`, `Grounded` 등의 [핵심 파라미터](/avatars/animator-parameters/) 25개와 애니메이션 커브로 제어되는 파라미터는 읽기 전용입니다. 값을 써도 무시됩니다.
3. 값은 파라미터에 선언된 타입으로 변환됩니다. Float는 그대로 쓰고, Int는 가장 가까운 정수로 반올림합니다. Bool은 `true`가 되는 기준이 `0.5` 이상이며, Trigger는 `0.5` 이상이면 설정되고 그 미만이면 리셋됩니다.
4. 부동 소수점, 정수, 불리언 파라미터에 게임이 마지막으로 쓴 값과 같은 값을 쓰면 건너뜁니다. [중복 값 쓰기 생략](#repeated-values-are-skipped)을 참고합니다.
5. 착용자의 클라이언트에서 동기화 슬롯이 있는 파라미터에 쓴 값만 다른 플레이어에게 전달됩니다. 트리거는 동기화되지 않습니다.

두 컴포넌트는 이 규칙 중 일부를 따르지 않습니다. CVR Animator Driver의 Bool 슬롯은 `true`가 되는 기준이 `0.5` 초과입니다. Trigger 슬롯은 `Animator`에서 직접 트리거를 발동하며, 값이 `0.5`를 초과하는 값으로 바뀔 때마다 위 검사를 거치지 않고 발동합니다. CVR Parameter Stream의 Sub Animator 출력도 대상 `Animator`에 직접 값을 씁니다. Int 값은 반올림하지 않고 소수부를 버리며, Bool은 `true`가 되는 기준이 `0.5` 이상입니다. Trigger 파라미터에는 값을 쓰지 않으며 커브로 제어되는 파라미터도 건너뜁니다. 다른 플레이어의 클라이언트에 있는 복사본에서는 CVR Animator Driver가 해당 `Animator`에 직접 값을 씁니다. Float와 Int 슬롯은 커브로 제어되는 파라미터만 건너뛰고, Bool과 Trigger 슬롯은 모든 파라미터에 값을 쓰므로 `Grounded`와 같은 핵심 파라미터나 커브로 제어되는 불리언 파라미터도 변경할 수 있습니다.

## 중복 값 쓰기 생략 [#repeated-values-are-skipped]

게임은 파라미터마다 마지막으로 쓴 부동 소수점, 정수, 불리언 값을 기억합니다. 같은 값을 다시 쓰면 `Animator`의 현재 값을 확인하지 않고 건너뜁니다. 이렇게 생략한 값은 다른 플레이어에게 전달되지 않으며 OSC로도 전송되지 않습니다. 트리거는 예외로, 값을 쓸 때마다 발동합니다.

이는 게임의 공통 설정 기능을 거치지 않고 `Animator`의 값을 바꿨을 때만 문제가 됩니다. 예를 들어 Lua 스크립트에서 Unity의 `Animator` 설정 메서드를 직접 호출하는 경우입니다. 그 뒤 이 문서에 나오는 경로로 이전 값을 다시 쓰면 다른 값을 쓸 때까지 아무 동작도 하지 않습니다. 한 파라미터에 두 가지 쓰기 방식을 섞어 쓰지 않습니다. 게임은 컨트롤러를 재구성할 때마다 기억한 값을 지웁니다. 착석 또는 사망 애니메이션을 [오버라이드 슬롯](/avatars/override-slots-and-layers/)에 교체 적용할 때, 숨겨진 원격 아바타를 다시 표시할 때, 플레이어의 클라이언트에서 원격 아바타의 휴머노이드 리그를 제거하거나 복원할 때(Dehumanize Remote Avatars)가 이에 해당합니다. 2026.4.0 이전에는 모든 쓰기가 `Animator`에 반영되었습니다.

## 메뉴에 표시되는 값 [#what-the-menus-show]

Quick Menu와 Main Menu의 Advanced Settings 조작 항목에는 메뉴 자체, OSC, 트리거, Avatar Animator 스트림 출력, Animator Driver 상태 비헤이비어, Lua에서 변경한 값이 반영됩니다. CVR Animator Driver는 메뉴에 알리지 않고 파라미터를 변경하므로 드라이버에서도 값을 쓰는 메뉴 항목에는 이전 값이 표시될 수 있습니다.

Main Menu의 아바타 설정 페이지에는 Apply Changes 버튼 옆에 Auto Apply Changes 토글이 있습니다(설정 이름은 `AvatarSettingsAutoApply`이며 기본적으로 켜져 있습니다). 토글을 끄면 페이지에서 변경한 설정은 미리보기 아바타에만 반영됩니다. 플레이어가 Apply Changes를 눌러야 실제 아바타에 적용되고 다른 플레이어에게도 전달됩니다.

## WASM 스크립트 [#wasm-scripts]

현재 스크립팅 빌드(public-scripting, 빌드 27823568)에서는 WASM 스크립트로 아바타 파라미터에 값을 쓸 수 없습니다. 게임이 아바타 스크립트에 소유자 컨텍스트나 스크립트 자체의 콘텐츠를 제공하지 않으므로 아바타 스크립트에서 `Animator`의 모든 설정 메서드(`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`)를 호출하면 예외가 발생합니다. 게임 로그에는 `WasmAccessDeniedException`으로 기록되지만, 스크립트에서는 `WasmScripting.WasmRemoteException`을 받습니다. 여기에 `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`와 같은 게임의 오류 메시지가 담겨 있으므로 예외를 `Exception`으로 잡습니다([스크립트에서 발생하는 예외](/wasm/errors-and-debugging#exceptions-in-your-script) 참고). 월드나 프롭의 스크립트도 자신이 속한 월드나 프롭 내부의 애니메이터에서만 해당 메서드를 호출할 수 있으므로 누구의 아바타에도 값을 쓸 수 없습니다. 대신 Advanced Settings 항목이나 Lua를 사용합니다. Lua도 스크립팅 빌드에서만 실행됩니다. 월드와 프롭의 스크립트에서는 값을 읽을 수 있으며, 자세한 내용은 [Animator 파라미터](/avatars/animator-parameters/#scripting-view)를 참고합니다.

## 테스트 [#testing]

어떤 쓰기가 반영되는지 확인하려면 Settings > Implementation > OSC > Enable Verbose Logging을 켭니다. 게임은 OSC로 전송하는 모든 아바타 파라미터를 로그에 남기며, 값을 써서 실제로 변경된 경우에만 전송하므로 생략되거나 무시된 쓰기는 기록되지 않습니다([OSC](/avatars/osc/) 참고). 다른 플레이어의 화면에서 어떻게 보이는지 확인하려면 두 번째 클라이언트로 같은 인스턴스에 입장하거나 지인에게 확인을 부탁합니다. 업로드한 아바타를 착용해야 합니다. Build & Test로 만든 아바타는 파라미터 값을 전송하지 않고 다른 플레이어에게 Incompatible로 표시되기 때문입니다. 다른 플레이어의 클라이언트에 있는 아바타 복사본에는 동기화된 값만 정확히 반영되며 로컬에만 남은 값은 표시되지 않습니다.
