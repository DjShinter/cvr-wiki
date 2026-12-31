---
title: "Animator Driver 상태 비헤이비어"
description: "Animator 상태에 진입하거나 이탈할 때 Animator 파라미터를 설정하거나 복사하고, 무작위 값 또는 계산 결과를 넣는 상태 비헤이비어입니다."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Animator Driver 상태 비헤이비어는 Animator 상태에 진입할 때와 이탈할 때 서로 다른 파라미터 작업 목록을 실행합니다. 각 작업은 상수, 다른 파라미터의 값, 난수 또는 간단한 계산 결과를 파라미터 하나에 기록합니다. 카운터, 무작위 대기 동작, 메뉴 로직 등 상태가 바뀔 때 한 번씩 처리해야 하는 동작에 사용합니다.

Animator Driver는 Animator 상태에 추가하는 별도의 비헤이비어입니다. [CVR Animator Driver](/cck/components/cvr-animator-driver)는 GameObject에 추가하는 컴포넌트로, 애니메이션으로 값을 바꾸는 부동 소수점 슬롯을 매 프레임 다른 Animator에 복사합니다.

## 필드 [#fields]

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | 비어 있음 | 상태에 진입할 때 작업을 목록 순서대로 실행합니다. On Enter Tasks로 표시됩니다. |
| `ExitTasks` | `List<AnimatorDriverTask>` | 비어 있음 | 상태에서 이탈할 때 작업을 목록 순서대로 실행합니다. On Exit Tasks로 표시됩니다. |
| `localOnly` | `bool` | `false` | 다른 플레이어의 아바타 복사본과 로컬 플레이어가 소환하지 않은 프롭에서는 작업을 실행하지 않습니다. 자세한 내용은 [동기화 규칙](#sync-rules)에 나와 있습니다. |

Inspector에서는 각 작업을 `Counter = Counter + 1`과 같은 수식으로 표시합니다. 유틸리티 메뉴를 통해 개별 작업이나 전체 작업을 진입 목록에서 이탈 목록으로 또는 그 반대로 옮길 수 있습니다. 플레이 모드에서는 드라이버를 편집할 수 없습니다.

## 작업 필드 [#task-fields]

두 목록의 각 항목에는 다음과 같은 필드가 있습니다.

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | 값을 기록할 파라미터의 타입입니다. `None`, `Float`, `Int`, `Bool`, `Trigger` 중 하나이며 파라미터를 선택하면 에디터가 컨트롤러에서 타입을 읽어 설정합니다. |
| `targetName` | `string` | 비어 있음 | 값을 기록할 파라미터의 이름 |
| `op` | `Operator` | `Set` | 적용할 연산(아래 표 참조) |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | 각 피연산자의 값을 가져올 출처로 `Static`, `Parameter`, `Random` 중 하나입니다. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | `Static`이면 상수, `Random`이면 최솟값 |
| `aMax`, `bMax`, `cMax` | `float` | `1` | `Random`의 최댓값 |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | `Parameter`에서 참조할 파라미터의 타입 |
| `aName`, `bName`, `cName` | `string` | 비어 있음 | `Parameter`에서 참조할 파라미터의 이름 |

`Random` 피연산자는 부동 소수점 범위에 대해 `Random.Range(min, max)`로 구합니다. `Parameter` 피연산자는 Bool이면 `1` 또는 `0`으로, Int이면 `GetInteger`로, Float이면 `GetFloat`로 읽습니다. 읽을 타입이 Trigger 또는 `None`이면 `0`으로 처리합니다.

## 연산자 [#operators]

피연산자 A는 항상 읽습니다. B는 `Set`, `IPart`, `FPart`를 제외한 모든 연산자에서 읽으며 C는 `Conditional`에서만 읽습니다. 모든 결과는 값을 기록하기 전까지 부동 소수점 값으로 처리합니다.

| 연산자 | 결과 |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B(C# 부동 소수점 나머지 연산, A의 부호 유지) |
| `Power` | A의 B제곱 |
| `Log` | 밑이 B인 A의 로그 |
| `Equal`, `NotEqual` | `1` 또는 `0` (`Mathf.Approximately`로 비교한 결과) |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` 또는 `0` |
| `IPart` | A 이하인 최대 정수 |
| `FPart` | A에서 A 이하인 최대 정수를 뺀 값 |
| `LogicalAnd`, `LogicalOr` | `1` 또는 `0` (`0.5` 이상을 참으로 간주) |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A와 B의 소수부를 버려 `int`로 변환한 뒤 비트 연산한 값 |
| `LeftShift`, `RightShift` | A의 소수부를 버려 `int`로 변환한 뒤 B만큼 비트를 시프트한 값 |
| `RotateLeft`, `RotateRight` | A의 소수부를 버려 `int`로 변환한 뒤 B를 32로 나눈 나머지만큼 비트를 순환 이동한 값 |
| `Conditional` | A가 `0.5` 이상이면 B, 그 외에는 C |

게임 빌드에서 두 연산자는 `LessThen`과 `MoreThen`으로 표기됩니다. 연산자는 번호로 저장하므로 컨트롤러의 동작에는 영향이 없습니다.

결과를 기록할 때 대상이 Bool이면 `0.5` 이상에서 참이 되고, Int이면 가장 가까운 정수로 반올림합니다(`2.5`처럼 정확히 중간에 위치한 값은 짝수로 반올림). Trigger는 결과가 `0.5` 이상이면 발동합니다. 결과가 이보다 작으면 프롭이나 월드의 Animator 또는 아바타의 하위 Animator에서는 아무 동작도 하지 않습니다. 아바타의 메인 Animator(로컬 아바타와 다른 플레이어 아바타의 로컬 복사본 모두)에서는 트리거를 리셋하므로 설정되었으나 아직 전환에 사용되지 않은 트리거가 해제됩니다.

## 상태 진입과 이탈 [#enter-and-exit]

상태에 진입하면 모든 진입 작업을 순서대로 실행하고, 상태를 벗어날 때까지 아무 작업도 하지 않습니다. 상태를 벗어나면 모든 이탈 작업을 순서대로 실행합니다. 각 작업은 실행하는 시점에 파라미터를 읽습니다. 따라서 앞선 작업에서 Animator에 직접 기록한 값이라면 같은 목록의 후속 작업에서 그 값을 읽을 수 있습니다. Unity의 플레이 모드에서 CCK 드라이버는 동기화 규칙 없이 Animator에 직접 값을 기록합니다.

## 동기화 규칙 [#sync-rules]

비헤이비어가 처음 실행되면 어느 유형의 Animator에 속하는지 판별합니다([상태 비헤이비어](/cck/state-behaviours/) 참조). 이 유형에 따라 작업의 실행 여부와 결과를 기록하는 방식이 결정됩니다.

| Animator | 실행 조건 | 쓰기 방식 |
| --- | --- | --- |
| 로컬 아바타의 메인 Animator | 항상 | Advanced Settings 메뉴와 같은 방식으로 값을 기록합니다. 동기화 파라미터는 평소처럼 다른 플레이어에게 동기화하며 읽기 전용 파라미터는 무시합니다([파라미터 설정 경로](/avatars/parameter-setters) 참조). |
| 다른 플레이어 아바타의 메인 Animator | Local Only가 꺼져 있을 때만 | 다른 플레이어 아바타의 로컬 복사본에만 기록하므로 값은 해당 클라이언트에만 적용됩니다. |
| 프롭을 소환한 플레이어의 클라이언트에 있는 프롭 Animator | 항상 | [CVR Spawnable](/cck/components/cvr-spawnable)의 동기화 값에서 이 파라미터 이름을 사용하고 있으면 해당 값을 설정하고 다른 플레이어에게 동기화합니다. 일치하는 이름이 없으면 Animator에 직접 기록합니다. |
| 그 외의 플레이어 클라이언트에 있는 프롭 Animator | Local Only가 꺼져 있을 때만 | Animator에 직접 기록합니다. 결과는 해당 클라이언트에만 적용됩니다. |
| 월드 Animator와 아바타의 하위 Animator | 항상, Local Only 무시 | 모든 클라이언트에서 Animator에 직접 기록합니다. |

동기화 파라미터에 결과를 기록하는 드라이버에서는 Local Only를 켭니다. 소유자가 한 번만 값을 계산하고 다른 플레이어는 동기화를 통해 받으므로 원격 클라이언트끼리 값이 충돌하지 않습니다. 아바타의 로컬 `#` 파라미터처럼 각 클라이언트에서 직접 값을 구해야 할 때는 Local Only를 끈 상태로 둡니다. 무작위 피연산자의 값은 작업을 실행하는 클라이언트마다 따로 뽑으므로, 소유자가 난수를 뽑아 동기화 파라미터에 넣어야 플레이어마다 같은 값을 사용합니다.

아바타의 하위 Animator는 기타 Animator로 취급합니다. 하위 Animator에 추가한 드라이버는 Local Only 설정과 관계없이 모든 클라이언트에서 실행하며 아바타 파라미터 동기화를 사용하지 않습니다.

## 아바타, 프롭, 월드에서의 동작 [#avatars-props-and-worlds]

| 콘텐츠 | 동작 |
| --- | --- |
| 아바타 | 메인 Animator에서 작동하며 착용자의 클라이언트에서는 모든 동기화 기능을 지원합니다. 변경된 값을 다른 플레이어에게 전달하는 방식은 [파라미터 설정 경로](/avatars/parameter-setters)에 나와 있습니다. |
| 프롭 | 프롭을 소환한 플레이어가 파라미터 이름으로 동기화 값을 제어합니다. 다른 플레이어는 Local Only가 꺼져 있을 때만 작업을 실행하며 결과는 각자의 클라이언트에만 적용됩니다. |
| 월드 | 모든 클라이언트에서 실행됩니다. 드라이버 자체에는 동기화 기능이 없으므로 모든 클라이언트에서 이미 일치하는 값을 바탕으로 제어합니다. |

## 관련 문서 [#related]

Lua에서도 같은 타입에 접근할 수 있습니다. 자세한 내용은 [CCK 바인딩](/lua/api/bindings-cck)에 나와 있습니다.
