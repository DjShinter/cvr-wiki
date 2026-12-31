---
title: "파라미터 스트림"
description: "CVR Parameter Stream의 모든 유형과 저장 번호, 읽는 값과 범위, 값 적용 방식 및 아바타에서의 동작을 설명합니다."
tags: [avatars, animator, parameter-stream, runtime]
source: "ABI.CCK.Components.CVRParameterStreamEntry (Assembly-CSharp.dll)"
sourceHash: "add4fa130a4f"
---

[CVR Parameter Stream](/cck/components/cvr-parameter-stream)은 시각, 마이크 음소거 상태, 핑, 리지드바디의 속력 등 실시간 게임 데이터를 스크립트 없이 Animator 파라미터에 전달하는 컴포넌트입니다. 이 문서에서는 모든 스트림 유형의 CCK 저장 번호와 읽는 값, 값의 범위를 정리하고 값 적용 방식을 설명합니다. 컴포넌트의 필드와 업데이트 조건, 각 유형에 필요한 다른 컴포넌트는 컴포넌트 문서에서 확인할 수 있습니다.

## 아바타의 파라미터 스트림 [#streams-on-an-avatar]

아바타의 CVR Parameter Stream은 착용자의 클라이언트에 있는 복사본에서만 실행됩니다. 게임이 다른 플레이어의 클라이언트에 아바타를 로드할 때 해당 컴포넌트를 제거합니다. 아바타의 Inspector에서는 두 가지 출력을 선택할 수 있습니다.

| Output | 값을 쓰는 대상 | 다른 플레이어에게 전달되는지 여부 |
| --- | --- | --- |
| Avatar Animator | 아바타 자체의 `Animator`에 있는 파라미터에 Advanced Settings 메뉴와 같은 경로로 값을 씁니다. | 예, 파라미터에 동기화 슬롯이 있을 때 |
| Sub Animator | 아바타 내부에 있는 다른 `Animator`의 파라미터에 직접 값을 씁니다. | 아니요 |

Avatar Animator 출력은 [파라미터 설정 규칙](/avatars/parameter-setters/)을 따릅니다. 핵심 파라미터는 건너뛰고 값을 파라미터의 타입으로 변환하며, 동기화 슬롯이 있는 파라미터의 값만 다른 플레이어에게 전달합니다([AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)). 착용자만 볼 필요가 있는 음소거 아이콘처럼 로컬 화면에만 표시할 값을 쓰려면 파라미터 이름을 `#`으로 시작합니다.

스트림은 착용자의 클라이언트에서만 실행되므로 로컬 플레이어의 값을 읽는 유형은 모두 착용자의 값을 읽습니다. 프롭이나 월드에서는 컴포넌트의 업데이트 조건에 의해 중단되지 않는 한 각 클라이언트에서 자체 데이터를 사용해 스트림을 실행합니다. 따라서 프롭에서 Local Ping을 사용하면 각 플레이어에게 자신의 핑이 표시됩니다.

대부분의 유형은 매 프레임 업데이트됩니다. CVR Variable Buffer에 값을 쓰는 항목은 느린 업데이트 주기에 맞춰 약 1초에 두 번만 업데이트됩니다.

## 시간 [#time]

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `0` | Time Seconds | 현지 시각 기준 자정부터 경과한 시간(초)이며, 소수부는 밀리초를 나타냅니다. |
| `10` | Time Seconds Utc | UTC 기준으로 같은 값을 읽습니다. |

## 헤드셋, 창 포커스, 확대 배율 [#headset-focus-and-zoom]

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `20` | Device Mode | VR에서는 `1`, 데스크톱에서는 `0`입니다. |
| `30` | Headset On Head | 헤드셋의 근접 센서가 착용 상태를 감지하는 동안 `1`입니다. |
| `31` | Game Focused | 게임 창에 포커스가 있는 동안 `1`입니다. |
| `40` | Zoom Factor | 현재 데스크톱 화면의 확대 배율입니다. 확대하지 않으면 `0`이고 기본 확대 배율에서는 서서히 `0.5`에 도달합니다. 확대 중 스크롤하면 `0`부터 `0.9`까지 조절할 수 있습니다. |
| `50` | Zoom Factor Curve | Zoom Factor와 같은 값입니다. |
| `130` | Time Since Headset Removed | 헤드셋을 벗은 뒤 경과한 시간(초)이며, 착용 중에는 `0`입니다. |
| `131` | Time Since Game Unfocused | 게임 창이 포커스를 잃은 뒤 경과한 시간(초)이며, 포커스가 있는 동안에는 `0`입니다. |
| `132` | Time Since AFK | 자리 비움 상태에 들어간 뒤 경과한 시간(초)이며, 자리 비움 상태가 아닐 때는 `0`입니다. |

## 눈과 립싱크 [#eyes-and-lip-sync]

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `60`, `70` | Eye Movement Left X, Left Y | 아바타의 왼쪽 눈이 안쪽과 바깥쪽(X), 아래쪽과 위쪽(Y) 중 어느 방향을 보는지 나타냅니다. 눈의 회전 각도 한도를 기준으로 `-1`부터 `1`까지의 값입니다. |
| `80`, `90` | Eye Movement Right X, Right Y | 오른쪽 눈에 대해 같은 값을 읽습니다. |
| `100`, `110` | Eye Blinking Left, Right | 해당 눈을 감은 정도로, 범위는 `0`부터 `1`까지입니다. |
| `120` | Viseme Level | 립싱크의 음량으로, 핵심 파라미터인 `VisemeLoudness`와 같은 값입니다. |

## 아바타와 로컬 플레이어 [#avatar-and-local-player]

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `140` | Time Since Local Avatar Loaded | 게임이 마지막으로 플레이어의 몸체를 적용한 뒤 경과한 시간(초)입니다. 아바타 로드를 마쳤을 때뿐 아니라 아바타를 바꾸기 시작할 때 적용되는 대체 모델이나 미리보기로 착용하는 Lookalike도 포함됩니다. 착용 중인 아바타에서는 해당 아바타를 로드한 시점부터 시간을 세지만 프롭이나 월드에서는 아바타 변경을 시작하자마자 다시 세므로 값이 작다고 해서 새 아바타의 로드가 끝났다고 판단할 수는 없습니다. |
| `150` | Local World Download Percentage | 입장할 월드를 다운로드하는 동안에는 `0`부터 `1`까지의 진행률이며, 그 외에는 `0`입니다. |
| `160` | Local FPS | 직전 프레임에 걸린 시간으로 계산한 프레임 레이트입니다. |
| `170` | Local Ping | 현재 인스턴스의 게임 서버까지의 핑이며, 연결되어 있지 않으면 `0`입니다. |
| `180` | Local Player Count | 로컬 플레이어를 포함한 인스턴스의 플레이어 수입니다. |
| `190` | Local Time Since First World Join | 현재 세션에서 처음 월드에 입장한 뒤 경과한 시간(초)입니다. |
| `200` | Local Time Since World Join | 현재 월드에 입장한 뒤 경과한 시간(초)입니다. |
| `210` | Local Player Muted | 마이크를 음소거했거나 텍스트 음성 변환 메시지를 준비 또는 재생하는 동안 `1`입니다. |
| `220` | Local Player Hud Enabled | HUD를 표시하는 동안 `1`입니다. |
| `230` | Local Player Nameplates Enabled | 다른 플레이어의 이름표를 표시하는 동안 `1`입니다. |
| `240` | Local Player Height | 미터 단위의 Player Height 설정값을 `1.084`로 나눈 값입니다. |
| `250`, `251` | Local Player Left Controller Type, Right Controller Type | 해당 손의 컨트롤러를 나타내는 번호입니다. 번호 목록은 컴포넌트 문서에 나와 있습니다. |
| `260` | Local Player Full Body Enabled | 전신 추적이 활성화된 동안 `1`입니다. |
| `265` | Local Player Eye Tracking | 게임에 로컬 플레이어의 눈 추적 데이터가 있는 동안 `1`입니다. |
| `266` | Local Player Mouth Tracking | 게임에 로컬 플레이어의 입 추적 데이터가 있는 동안 `1`입니다. |
| `400` | Avatar Height | 스케일을 반영한 아바타 시점(눈)의 높이(미터)입니다. |
| `401` | Avatar Upright | 현재 시점 높이를 서 있을 때의 높이로 나눈 값입니다. 범위는 `0`부터 `1`까지이며, 웅크리거나 엎드리거나 몸을 기울이면 값이 줄어듭니다. |

## 손과 입력 [#hands-and-input]

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `270`, `280` | Trigger Left Value, Trigger Right Value | 트리거를 당긴 정도로, 범위는 `0`부터 `1`까지입니다. 데스크톱에서는 왼손 값이 항상 `0`입니다. |
| `290`, `300` | Grip Left Value, Grip Right Value | 그립을 당긴 정도로, 범위는 `0`부터 `1`까지입니다. 데스크톱에서는 왼손 값이 항상 `0`입니다. |
| `310`, `320` | Gripped Object Left, Gripped Object Right | 해당 손에 오브젝트를 들고 있는 동안 `1`입니다. 데스크톱에서는 오른손 값이 하나의 오브젝트를 들고 있는지 여부를 나타내며 왼손 값은 `0`으로 유지됩니다. |
| `1000`~`1004` | Input Car Steering, Accelerate, Brake, Handbrake, Boost | 로컬 플레이어의 차량 조작 입력값입니다. |
| `1100`, `1101` | Input Movement X, Y | 좌우(X) 및 전후(Y) 이동 입력값입니다. |
| `1110`, `1111` | Input Look X, Y | 가공하기 전의 시점 조작 입력값입니다. |
| `1120` | Input Jump | 점프 입력을 누르고 있는 동안 `1`입니다. |
| `1150`, `1151` | Input Gesture Left, Right | 해당 손의 손동작으로, `GestureLeft`와 `GestureRight`와 같은 값입니다([손동작](/avatars/hand-gestures/) 참고). |

## Transform [#transform]

CVR Parameter Stream 컴포넌트가 배치된 게임 오브젝트의 Transform에서 값을 읽습니다.

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `500`~`502` | Transform Global Position X, Y, Z | 월드 좌표계에서의 위치 |
| `510`~`512` | Transform Global Rotation X, Y, Z | 월드 좌표계에서의 오일러 각, `0`부터 `360`까지 |
| `513`~`515` | Transform Global Scale X, Y, Z | 월드 좌표계에서의 근사 스케일(lossy scale) |
| `520`~`522` | Transform Local Position X, Y, Z | 로컬 좌표계에서의 위치 |
| `530`~`532` | Transform Local Rotation X, Y, Z | 로컬 좌표계에서의 오일러 각, `0`부터 `360`까지 |
| `533`~`535` | Transform Local Scale X, Y, Z | 로컬 스케일 |

## 유체 영역 [#fluid-volumes]

아바타에서는 착용자의 값을 읽고, 프롭에서는 스트림이 배치된 게임 오브젝트나 상위 오브젝트에 있는 [Physics Influencer](/cck/components/physics-influencer)의 값을 읽습니다.

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `600` | Fluid Volume Submerged | 아바타는 착용자가 어깨까지 유체에 잠겨 있을 때, 프롭은 유체에 들어가 있을 때 `1`입니다. |
| `601` | Fluid Volume Depth | 플레이어나 프롭이 유체에 잠긴 깊이 |
| `602` | Fluid Volume Time Since Entered | 유체에 들어간 뒤 경과한 시간(초) |
| `603` | Fluid Volume Time Since Exit | 유체에서 나온 뒤 경과한 시간(초) |

## 인스턴스와 메뉴 [#instance-and-menus]

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `1400` | Current Instance Type | 인스턴스의 공개 범위를 나타내는 번호입니다. 번호 목록은 컴포넌트 문서에 나와 있습니다. |
| `1401` | Is Private Instance | 비공개 인스턴스에서 `1`입니다. |
| `1402` | Is Public Instance | 인스턴스가 비공개가 아니면 `1`입니다. |
| `1403` | Is Group Instance | 그룹 인스턴스에서 `1`입니다. |
| `3000` | Is Any Menu Open | 게임 메뉴 중 하나라도 열려 있으면 `1`입니다. |
| `3001` | Is Main Menu Open | Main Menu가 열려 있는 동안 `1`입니다. |
| `3002` | Is Quick Menu Open | Quick Menu가 열려 있는 동안 `1`입니다. |
| `10000` | ChatBox Is Typing | 로컬 플레이어의 채팅 입력 표시가 나타나는 동안 `1`입니다. |

## 물리, 차량, 전투, 내비게이션 [#physics-vehicles-combat-and-navigation]

각 유형은 스트림이 배치된 게임 오브젝트나 상위 오브젝트의 컴포넌트에서 값을 읽으며 해당 컴포넌트가 없으면 `0`으로 유지됩니다.

| ID | Inspector 이름 | 데이터를 읽는 대상 | 값 |
|----|----------------|-------|-------|
| `1600` | Rigidbody/Speed | `Rigidbody` | 속력(미터/초) |
| `1601`~`1603` | Rigidbody/Velocity X, Y, Z | `Rigidbody` | 월드 좌표계에서의 속도 |
| `1604`~`1606` | Rigidbody/Local Velocity X, Y, Z | `Rigidbody` | 리지드바디의 로컬 좌표계에서의 속도 |
| `1610` | Rigidbody/Acceleration | `Rigidbody` | 1초당 속도 변화량의 크기 |
| `1611`~`1613` | Rigidbody/Acceleration X, Y, Z | `Rigidbody` | 월드 좌표계에서의 가속도 |
| `1614`~`1616` | Rigidbody/Local Acceleration X, Y, Z | `Rigidbody` | 로컬 좌표계에서의 가속도 |
| `1700` | WheelHubController/Current Speed | [CVR Wheel Hub Controller](/cck/components/cvr-wheel-hub-controller) | 전방 속도 |
| `1701` | WheelHubController/Speed Factor | Wheel Hub Controller | 속도 계수 |
| `1710` | WheelHubController/Is Grounded | Wheel Hub Controller | 휠이 하나라도 지면에 닿아 있는 동안 `1`입니다. |
| `1720` | WheelController/Is Grounded | [CVR Wheel Controller](/cck/components/cvr-wheel-controller) | 해당 휠이 지면에 닿아 있는 동안 `1`입니다. |
| `1721` | WheelController/RPM | Wheel Controller | 해당 휠의 분당 회전수 |
| `1800`~`1802` | Current Health, Current Armor, Current Shield | 아바타에서는 월드의 [Combat System](/cck/components/combat-system), 프롭에서는 [Object Health](/cck/components/object-health) | 현재 수치 |
| `1900` | NavMeshAgent/Speed | `NavMeshAgent` | 속력 |
| `1901` | NavMeshAgent/Remaining Distance | `NavMeshAgent` | 경로의 남은 거리 |
| `1902` | NavMeshAgent/Has Path | `NavMeshAgent` | 에이전트에 경로가 있는 동안 `1`입니다. |
| `1903` | NavMeshAgent/On OffMeshLink | `NavMeshAgent` | Off Mesh Link 위에 있는 동안 `1`입니다. |
| `1904` | NavMeshAgent/OffMeshLink Type | `NavMeshAgent` | 활성화된 링크가 있을 때 해당 링크의 타입 |
| `2000` | Leg/Is on ground | [CVR Leg](/cck/components/cvr-leg) | 해당 발이 지면에 닿아 있는 동안 `1`입니다. |

## 소유자, 시드, 플레이어 색상 [#owner-seeds-and-player-colours]

아바타와 프롭에서 동작하며 월드에서는 `0`으로 유지됩니다. 소유자는 아바타의 착용자 또는 프롭을 소환한 플레이어입니다.

| ID | Inspector 이름 | 값 |
|----|----------------|-------|
| `90000` | Seed Owner | 소유자의 사용자 ID로 계산한 CRC32이며, 모든 클라이언트에서 같은 번호를 읽습니다. |
| `90001` | Seed Instance | 프롭의 인스턴스 ID로 계산한 CRC32입니다. 프롭에서만 사용할 수 있습니다. |
| `90010` | Is Owner | 로컬 플레이어가 소환한 프롭에서는 `1`, 다른 플레이어가 소환한 프롭에서는 `0`입니다. 아바타의 스트림은 착용자의 복사본에서만 실행되므로 항상 `1`입니다. |
| `90100`~`90102` | Owner Primary Color R, G, B | 소유자의 주 색상이며 각 채널의 값은 `0`부터 `1`까지입니다. |
| `90103`~`90105` | Owner Secondary Color R, G, B | 소유자의 보조 색상 |
| `90106`~`90108` | Owner Emission Color R, G, B | 소유자의 발광 색상입니다. 주 색상을 발광에 사용하도록 설정했으면 주 색상을, 그 외에는 보조 색상을 읽습니다. |

CRC32는 최대 약 43억까지의 정수입니다. 부동 소수점 타입은 약 1670만까지의 정수만 정확히 표현할 수 있고 CRC32 값의 절반은 Int 파라미터의 범위에도 들어가지 않습니다. 따라서 시드에는 아래의 정수 연산을 사용하는 `Mod` 방식을 적용합니다. Seed Owner에 `Mod`를 적용하고 고정값을 `4`로 설정하면 각 플레이어마다 `0`부터 `3`까지의 값 중 하나가 일정하게 유지됩니다. 소유자가 인스턴스에 없으면 ChilloutVR의 기본 색상을 읽습니다.

## 값 적용 방식 [#application-modes]

각 항목은 스트림에서 읽은 값을 고정값(Static Value) 또는 대상의 현재 값과 조합한 뒤 결과를 씁니다.

| ID | 방식 | 결과 |
|----|------|--------|
| `0` | Override | `value` |
| `10` | AddToCurrent | `current + value` |
| `21` | AddToStatic | `static + value` |
| `30` | SubtractFromCurrent | `current - value` |
| `41` | SubtractFromStatic | `static - value` |
| `50` | SubtractWithCurrent | `value - current` |
| `61` | SubtractWithStatic | `value - static` |
| `70` | MultiplyWithCurrent | `value * current` |
| `81` | MultiplyWithStatic | `value * static` |
| `91`, `101`, `111`, `121`, `131` | CompareLessThen, CompareLessThenEquals, CompareEquals, CompareMoreThenEquals, CompareMoreThen | `1`은 `value`가 `static`보다 작거나, 이하이거나, 같거나, 이상이거나, 큰 조건 중 해당 방식의 조건을 만족한다는 뜻입니다. 만족하지 않으면 `0`입니다. |
| `141` | Mod | `value % static`을 계산하며 `static`의 절댓값을 사용하고 최솟값은 `0.0001`로 제한합니다. Seed Owner와 Seed Instance의 경우 `static`의 절댓값에서 소수부를 버리고 최소 `1`로 제한한 정수로 나머지 연산을 합니다. |
| `151` | Pow | `value`의 `static`제곱 |

CCK는 ID가 `1`로 끝나는 방식에서만 Static Value 필드를 표시합니다. 네 가지 `Current` 방식은 업데이트할 때마다 대상의 현재 값을 읽습니다. Avatar Animator에서는 아바타 자체의 파라미터 값(불리언은 `1` 또는 `0`), `Animator`에서는 지정된 이름의 파라미터에 있는 부동 소수점 값, Variable Buffer에서는 버퍼의 값, 사용자 지정 부동 소수점 값에서는 동기화된 값을 읽습니다. 빌드 27541677(2026-12-20) 이전에는 `Animator` 대상에서 항상 `0`을 읽었으며 SubtractWithCurrent는 모든 대상에서 `0`을 읽었습니다.
