---
title: "Animator Driver 상태 비헤이비어"
description: "Animator 상태에 진입하거나 이탈할 때 파라미터를 설정, 복사, 무작위 선택 또는 계산하는 상태 비헤이비어입니다."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Animator Driver는 상태에 진입할 때와 이탈할 때 각각 별도의 파라미터 작업 목록을 실행합니다. 각 작업은 상수나 다른 파라미터의 값, 난수 또는 간단한 계산 결과를 파라미터 하나에 씁니다. 카운터, 무작위 대기 동작, 메뉴 로직처럼 상태가 바뀔 때마다 한 번씩 처리할 동작에 사용합니다.

이 비헤이비어는 Animator 상태에 붙습니다. 별개인 [CVR Animator Driver](/cck/components/cvr-animator-driver) 컴포넌트는 GameObject에 붙으며, 애니메이션으로 제어되는 부동 소수점 슬롯을 매 프레임 다른 Animator에 복사합니다.

## 필드 [#fields]

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | 비어 있음 | `OnStateEnter`에서 목록 순서대로 실행하는 작업입니다. On Enter Tasks로 표시됩니다. |
| `ExitTasks` | `List<AnimatorDriverTask>` | 비어 있음 | `OnStateExit`에서 목록 순서대로 실행하는 작업입니다. On Exit Tasks로 표시됩니다. |
| `localOnly` | `bool` | `false` | 원격 아바타 복사본과 로컬 플레이어가 소환하지 않은 프롭에서는 작업을 건너뜁니다. 자세한 내용은 [동기화 규칙](#sync-rules)에 나와 있습니다. |

Inspector는 각 작업을 `Counter = Counter + 1`과 같은 식으로 표시합니다. 유틸리티 메뉴에서 작업 하나 또는 전체를 진입 목록과 이탈 목록 사이에서 옮길 수 있습니다. 플레이 모드에서는 드라이버를 편집할 수 없습니다.

## 작업 필드 [#task-fields]

각 항목의 타입은 `ABI.CCK.Components.AnimatorDriverTask`입니다.

| 이름 | 타입 | 기본값 | 설명 |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | 값을 쓸 파라미터의 타입으로, `None`, `Float`, `Int`, `Bool`, `Trigger` 중 하나입니다. 파라미터를 선택하면 에디터가 컨트롤러에서 타입을 읽어 채웁니다. |
| `targetName` | `string` | 비어 있음 | 값을 쓸 파라미터의 이름 |
| `op` | `Operator` | `Set` | 아래 표에 나오는 연산자 |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | 각 피연산자의 값 출처로, `Static`, `Parameter`, `Random` 중 하나입니다. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | `Static`의 상수 또는 `Random`의 최솟값 |
| `aMax`, `bMax`, `cMax` | `float` | `1` | `Random`의 최댓값 |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | `Parameter`에서 읽을 파라미터의 타입 |
| `aName`, `bName`, `cName` | `string` | 비어 있음 | `Parameter`에서 읽을 파라미터의 이름 |

`Random` 피연산자는 부동 소수점 범위에서 `Random.Range(min, max)`로 값을 구합니다. `Parameter` 피연산자는 Bool을 `1` 또는 `0`으로 읽고, Int는 `GetInteger`, Float는 `GetFloat`로 읽습니다. 타입이 Trigger 또는 `None`이면 `0`으로 읽습니다.

## 연산자 [#operators]

피연산자 A는 항상 읽습니다. B는 `Set`, `IPart`, `FPart`를 제외한 모든 연산에서 읽고, C는 `Conditional`에서만 읽습니다. 결과는 파라미터에 기록하기 전까지 모두 부동 소수점 값입니다.

| 연산자 | 결과 |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B(C# 부동 소수점 나머지 연산, A의 부호 유지) |
| `Power` | A의 B제곱 |
| `Log` | 밑이 B인 A의 로그 |
| `Equal`, `NotEqual` | `Mathf.Approximately`로 비교한 결과, `1` 또는 `0` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` 또는 `0` |
| `IPart` | A 이하의 가장 큰 정수 |
| `FPart` | A에서 A 이하의 가장 큰 정수를 뺀 값 |
| `LogicalAnd`, `LogicalOr` | `0.5` 이상을 참으로 간주하며, 결과는 `1` 또는 `0`입니다. |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A와 B의 소수부를 버리고 `int`로 변환한 뒤 비트 연산을 적용합니다. |
| `LeftShift`, `RightShift` | A의 소수부를 버리고 `int`로 변환한 뒤 B만큼 시프트합니다. |
| `RotateLeft`, `RotateRight` | A의 소수부를 버리고 `int`로 변환한 뒤 B를 32로 나눈 나머지만큼 비트를 순환 이동합니다. |
| `Conditional` | A가 `0.5` 이상이면 B, 그 외에는 C |

게임 빌드에서는 연산자 두 개를 `LessThen`과 `MoreThen`으로 표기합니다. 연산자는 숫자로 저장되므로 컨트롤러에는 영향이 없습니다.

결과를 쓸 때 Bool 대상은 `0.5` 이상이면 참이 되고, Int 대상은 `Mathf.RoundToInt`로 반올림합니다. Trigger 대상은 `0.5` 이상일 때만 발동합니다.

## 상태 진입과 이탈 [#enter-and-exit]

상태에 진입하면 진입 작업을 목록 순서대로 실행하며, 상태를 벗어날 때까지 추가 작업은 실행되지 않습니다. 상태에서 이탈하면 이탈 작업을 순서대로 실행합니다. 작업은 실행 시점에 파라미터를 읽으므로 앞선 작업이 Animator에 직접 쓴 값은 같은 목록의 뒤 작업에서 읽을 수 있습니다. Unity의 플레이 모드에서 CCK의 드라이버는 동기화 규칙을 적용하지 않고 Animator에 직접 값을 씁니다.

## 동기화 규칙 [#sync-rules]

비헤이비어가 처음 실행될 때 자신이 붙은 Animator의 유형을 판별합니다. 작업을 실행할지와 결과를 어떻게 쓸지는 이 유형에 따라 결정됩니다. 유형별 판별 방식은 [상태 비헤이비어](/cck/state-behaviours/)에 나와 있습니다.

| Animator | 실행 조건 | 쓰기 방식 |
| --- | --- | --- |
| 로컬 아바타의 메인 Animator | 항상 | 메뉴와 같은 경로인 `PlayerSetup.ChangeAnimatorParam`을 사용합니다. 동기화 대상 파라미터는 다른 플레이어에게 전달되며 읽기 전용 파라미터는 무시합니다. |
| 다른 플레이어 아바타의 메인 Animator | Local Only가 꺼져 있을 때만 | 원격 복사본의 Animator 관리자를 사용합니다. 값은 해당 클라이언트에만 적용됩니다. |
| 프롭 Animator, 소환자의 클라이언트 | 항상 | [CVR Spawnable](/cck/components/cvr-spawnable)의 동기화 값에 이 파라미터 이름이 지정되어 있으면 그 값을 설정해 다른 플레이어에게 동기화합니다. 해당하는 동기화 값이 없으면 Animator에 직접 씁니다. |
| 프롭 Animator, 다른 플레이어의 클라이언트 | Local Only가 꺼져 있을 때만 | Animator에 직접 쓰며, 값은 해당 클라이언트에만 적용됩니다. |
| 월드 Animator와 아바타의 하위 Animator | 항상, Local Only 무시 | 모든 클라이언트에서 Animator에 직접 씁니다. |

드라이버가 동기화 대상 파라미터에 값을 쓸 때는 Local Only를 켭니다. 그러면 소유자가 한 번 계산한 결과를 나머지 클라이언트가 동기화로 받아 서로 다른 값을 쓰지 않게 됩니다. 아바타의 로컬 `#` 파라미터처럼 클라이언트마다 값을 계산해야 하면 Local Only를 끕니다. 난수는 작업을 실행하는 클라이언트마다 별도로 뽑으므로, 소유자가 난수를 뽑아 동기화 대상 파라미터에 기록해야 모든 플레이어가 같은 값을 사용합니다.

아바타의 하위 Animator는 기타 Animator에 해당합니다. 하위 Animator에 붙은 드라이버는 Local Only 설정과 관계없이 모든 클라이언트에서 실행되며 아바타 파라미터 동기화 경로를 거치지 않습니다.

## 아바타, 프롭, 월드에서의 동작 [#avatars-props-and-worlds]

| 콘텐츠 | 동작 |
| --- | --- |
| 아바타 | 착용자의 메인 Animator에서 동작하며 동기화를 지원합니다. 값이 다른 플레이어에게 전달되는 경로는 [파라미터 설정 경로](/avatars/parameter-setters)에 나와 있습니다. |
| 프롭 | 소환자는 파라미터 이름으로 동기화 값을 제어합니다. 다른 플레이어는 Local Only가 꺼져 있을 때만 작업을 실행하며, 쓴 값은 각자의 클라이언트에만 적용됩니다. |
| 월드 | 모든 클라이언트에서 실행됩니다. 드라이버 자체는 값을 동기화하지 않으므로 모든 클라이언트에서 이미 일치하는 값을 입력으로 사용합니다. |

## 관련 문서 [#related]

Lua에서도 같은 타입에 접근할 수 있습니다. 자세한 방법은 [CCK 바인딩](/lua/api/bindings-cck)에 나와 있습니다.
