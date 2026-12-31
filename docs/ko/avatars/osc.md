---
title: "OSC와 OSCQuery"
description: "현재 게임 빌드에서 ChilloutVR이 송수신하는 아바타 파라미터, 아바타와 프로필 변경, 눈높이, 입력, ChatBox, 얼굴 추적의 모든 OSC 주소와 포트, 실행 인수, OSCQuery, 로그 및 간단한 예제를 설명합니다."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "8b183c152b8c"
---

ChilloutVR은 소규모 OSC 서버를 실행합니다. PC의 프로그램에서 아바타 파라미터를 제어하거나 아바타를 바꾸고, 플레이어를 움직이고, ChatBox에 문자를 입력할 수 있으며 게임으로부터 아바타 파라미터 값도 받을 수 있습니다. 얼굴 추적, 심박수, 음악 시각화, 컨트롤러 앱 등의 OSC 도구와 연동할 아바타를 제작하거나 이러한 도구를 직접 개발할 때 사용합니다. 얼굴 추적 파라미터의 이름과 바이너리 데이터는 [OSC 얼굴 추적](/avatars/osc-face-tracking/)에서 자세히 다룹니다.

## OSC 활성화 [#turning-osc-on]

Settings > Implementation > OSC > Enable OSC(설정 키 `ImplementationOSCServerEnabled`)에서 켜거나 끌 수 있으며 기본값은 켜짐입니다. 설정을 전환하면 서버가 즉시 시작되거나 중지되므로 게임을 다시 시작할 필요가 없습니다. `--safe-mode`로 게임을 실행하면 이 설정을 끈 상태로 저장하므로 안전 모드 세션을 마친 뒤 다시 켭니다. 이때 로그에 `OSC has been disabled in the settings, this happens when starting the game in safe mode.`가 기록됩니다.

같은 메뉴에 Enable Verbose Logging(`ImplementationOSCVerboseLoggingEnabled`, 기본값 꺼짐)이 있습니다. 이 옵션을 켜면 모든 송수신 메시지, 서버에서 처리하지 못한 모든 메시지, 값이 거부된 이유가 게임 로그에 기록됩니다. 도구가 반응하지 않는 것 같으면 이 설정부터 켭니다. 확인할 로그는 [설정 테스트](#testing-your-setup)에 나와 있습니다.

## 포트, 호스트, 실행 인수 [#ports-host-and-launch-arguments]

게임은 모든 네트워크 인터페이스에서 UDP를 수신하고 같은 소켓으로 송신하므로 응답의 출발 포트는 수신 포트와 같습니다.

| 항목 | 기본값 | 실행 인수 | 허용 값 |
| --- | --- | --- | --- |
| 수신 포트(게임에서 받는 쪽) | `9000` | `--osc-listener-port=<port>` | `1`부터 `65535`까지 |
| 송신 주소(게임에서 보내는 쪽) | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP 주소 또는 실행 시 한 번 조회하는 호스트 이름(첫 번째 주소 사용) |
| 송신 포트 | `9001` | `--osc-sender-port=<port>` | `1`부터 `65535`까지 |
| OSCQuery 서비스 이름 접두사 | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | 비어 있지 않은 문자열 |

유효하지 않거나 범위를 벗어난 값은 로그에 기록한 뒤 무시하며 기본값을 유지합니다. 다른 프로그램이 이미 9000번 포트를 사용 중이면 서버를 시작할 수 없으며, 로그에서 `--osc-listener-port=`로 다른 포트를 지정하도록 안내합니다. Steam에서 게임의 속성 > 일반 > 실행 옵션에 `--osc-listener-port=9010 --osc-sender-port=9011`과 같이 실행 인수를 추가합니다.

## OSCQuery

서버가 시작되면 게임에서 OSCQuery 서비스도 시작합니다. 서비스 이름은 `ChilloutVR-GameClient-3FA91C`처럼 접두사에 하이픈과 무작위 16진수 여섯 자리를 붙인 형태이며 서버가 시작될 때마다 바뀝니다. `--osc-query-prefix=`로는 접두사만 바꿀 수 있고 무작위 접미사는 항상 붙습니다. 특정 서비스 이름을 찾는 OSC 앱에서 ChilloutVR을 인식하지 못할 때 접두사를 바꾸면 도움이 됩니다.

게임은 mDNS로 `_oscjson._tcp`(HTTP 서버)와 `_osc._udp`(OSC 수신 포트) 두 서비스를 알립니다. 두 주소 모두 `127.0.0.1`이므로 같은 PC에서 실행 중인 앱이 서비스를 찾을 때 사용합니다. HTTP 포트는 시작할 때 비어 있는 TCP 포트 중 하나를 선택하며, 로그에서 `Starting OSCQuery Server on`으로 시작하는 줄에 기록합니다.

| HTTP 요청 | 반환값 |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP`(`127.0.0.1`), `OSC_PORT`(수신 포트), `OSC_TRANSPORT`(`UDP`) 및 지원하는 확장 기능(`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | `avatar`, `input`, `chatbox` 노드를 포함한 전체 주소 트리 |
| `GET /avatar` 및 하위 노드 | 해당 노드. 예를 들어 `/avatar/parameters/<name>` 또는 `/avatar/eyeheight` |
| `GET /input` 및 `/input/<name>` | 입력 노드 또는 개별 입력 |

각 노드에는 `FULL_PATH`, `ACCESS`(`0` 접근 불가, `1` 읽기 전용, `2` 쓰기 전용, `3` 읽기 및 쓰기), `TYPE`(`f`, `i`, `T` 또는 `s`), `VALUE`가 있으며 경우에 따라 `DESCRIPTION`과 `RANGE`도 있습니다. 아바타를 불러올 때마다 avatar 노드를 다시 구성하므로 `VALUE`에는 현재 파라미터 값이 들어 있고, 게임에서 쓰기를 허용하지 않는 파라미터의 `ACCESS`는 `1`입니다. `/avatar/profile/change`의 `RANGE`에는 현재 아바타의 프로필 이름 목록이 들어 있습니다.

게임은 `_oscjson._tcp` 서비스를 알리는 다른 앱도 검색합니다. 각 앱의 `?HOST_INFO`와 루트 트리를 읽은 뒤 일반 송신 주소 외에 해당 앱의 `OSC_IP`와 `OSC_PORT`로도 모든 송신 메시지를 전달합니다. `/avatar` 아래의 메시지는 주소 트리에 `avatar` 노드가 있는 앱에만 보냅니다. 앱이 mDNS에서 사라지면 해당 앱으로의 전송을 중단합니다.

이름이 `ChilloutVR-GameClient`로 시작하는 서비스는 대소문자에 관계없이 건너뜁니다. 같은 PC에서 실행 중인 두 번째 클라이언트처럼 별도의 ChilloutVR 클라이언트에 해당하기 때문입니다. 게임은 해당 서비스에 메시지를 보내지 않고 `Ignoring the service <name> because it's another ChilloutVR client`를 로그에 기록합니다. 다른 `--osc-query-prefix=`로 실행한 클라이언트는 이 검사에 걸리지 않아 다른 일반 앱과 동일하게 처리됩니다.

## 값 타입 [#value-types]

| OSC 타입 | 태그 | 사용처 |
| --- | --- | --- |
| 32비트 부동 소수점 | `f` | Float 파라미터, 축, 눈높이 |
| 32비트 정수 | `i` | Int 파라미터, 이모트와 토글 값 |
| 불리언 | `T` 또는 `F` | Bool 파라미터, 버튼, ChatBox 플래그 |
| 문자열 | `s` | 아바타 ID, 프로필 이름, ChatBox 문자, 아바타 이름 |
| 블롭 | `b` | 얼굴 추적 바이너리 데이터 |
| 인수 없음 | | 인수 없는 `/avatar/parameters/<name>` 메시지는 `1`을 기록합니다. |

번들로 전송한 메시지도 받으며 개별 메시지로 풀어서 처리합니다. `/avatar/parameters/`나 `/input/` 같은 주소 접두사는 대소문자를 구별하지 않습니다. 게임은 수신 메시지를 프레임마다 한 번씩 종류별로 적용합니다. 부동 소수점 파라미터 설정처럼 같은 종류의 메시지는 도착한 순서대로 처리하지만 종류마다 따로 일괄 처리하므로 한 프레임에 정수 값과 부동 소수점 값을 모두 보낼 때는 두 값의 적용 순서를 전제로 해서는 안 됩니다. 한 프레임 안에 같은 타입의 파라미터 메시지가 8192개(같은 종류의 입력은 1024개)를 초과하여 도착하면 초과분은 버립니다. 얼굴 추적에도 전달하는 부동 소수점 값은 프레임마다 처음 128개뿐입니다.

## 아바타 주소 [#avatar-addresses]

다음 주소는 로컬 아바타에만 영향을 줍니다.

### 수신 [#received]

| 주소 | 인수 | 효과 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i`, `T`/`F` 중 하나 또는 인수 없음 | `<name>` 파라미터에 값을 기록합니다. 아래 설명을 참조합니다. |
| `/avatar/change` | `s` 아바타 ID(GUID) | 해당 아바타로 교체하고 `Received OSC command to change avatar to <id>. Changing...`를 로그에 기록합니다. 마지막 OSC 아바타 교체 후 3초 동안은 무시하며(로그에 재사용 대기시간이 남아 있다는 경고가 표시됩니다), 문자열이 GUID가 아니어도 무시합니다. |
| `/avatar/profile/change` | `s` 프로필 이름 | 해당 고급 아바타 설정(AAS) 프로필을 불러옵니다. `default`는 기본값을 불러옵니다. 알 수 없는 이름은 무시하며 로그에 현재 아바타의 프로필 이름 목록을 기록합니다. |
| `/avatar/eyeheight` | `f` 미터 | 눈높이를 설정합니다. [크기 조절](#scaling) 참조. |

### 송신 [#sent]

| 주소 | 타입 | 송신 시점 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | 파라미터에 맞는 `f`, `i` 또는 `T`/`F` | 파라미터 값이 바뀔 때마다. 아래 설명 참조. |
| `/avatar/change` | `s` | 아바타 로드가 끝나거나 활성 눈 추적 또는 입 추적 모듈이 바뀔 때. |
| `/avatar/avatarfullfacetracking` | `T`/`F` | 매번 `/avatar/change`를 전송한 직후. |
| `/avatar/profile/change` | `s` | 아바타 로드 시와 프로필 변경 시. 활성 프로필이 없으면 `default`. |
| `/avatar/eyeheight` | `f` | 아바타 로드 시와 눈높이 변경 시. |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | 아바타 로드 시와 월드에서 나갈 때. 현재 빌드에서는 월드에서 범위를 지정할 수 없으므로 항상 게임 내 슬라이더의 범위인 `0.2`와 `5`를 보고합니다. |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | 위와 동일. 현재 빌드에서는 항상 `true`. |

### OSCQuery 전용 [#oscquery-only]

`/avatar/name`은 현재 아바타 이름을 담은 읽기 전용 문자열입니다. 게임은 이를 메시지로 전송하지 않으므로 OSCQuery로 읽습니다. 아바타 노드를 다시 구성할 때 이름이 갱신됩니다. `/avatar/avatarfullfacetracking`도 이 방식으로 읽을 수 있습니다.

### 파라미터 [#parameters]

`/avatar/parameters/` 뒤의 문자열에는 슬래시를 포함해 대소문자까지 정확한 Animator 파라미터 이름을 넣습니다(`/avatar/parameters/v2/JawOpen`은 `v2/JawOpen`이라는 파라미터를 대상으로 합니다). 게임은 아바타의 Animator에서 해당 이름을 찾습니다. 아바타에 이 이름으로 선언한 파라미터가 없으면 상세 로그를 켜 두었더라도 오류 없이 메시지를 버립니다. 부동 소수점 값은 이 경우에도 얼굴 추적 모듈에 전달되므로 모든 표정을 파라미터로 선언하지 않은 아바타에서도 OSC 얼굴 추적이 동작합니다([OSC 얼굴 추적](/avatars/osc-face-tracking/) 참조). 인수가 두 개 이상이거나 문자열 인수가 있는 메시지는 거부합니다.

값은 파라미터에 선언된 타입에 맞게 변환합니다.

| 파라미터 타입 | OSC로 기록되는 값 |
| --- | --- |
| Float | 숫자 그대로 기록. `T`는 `1`, `F`는 `0`. |
| Int | 가장 가까운 정수로 반올림한 값. |
| Bool | `true`(값이 `0.5` 이상일 때). |
| Trigger | 값이 `0.5` 이상이면 트리거를 실행하고, 그보다 작으면 초기화합니다. |

OSC로 값을 설정할 때는 AAS 메뉴와 동일한 파라미터 설정 경로를 사용하므로 메뉴도 갱신됩니다(자세한 내용은 [파라미터 설정 경로](/avatars/parameter-setters/) 참조). 값의 변경이 다른 플레이어에게 전달되는지는 해당 파라미터의 동기화 조건에 따라 정해집니다.

| 파라미터 | OSC로 값 설정 | 다른 플레이어에게 표시 |
| --- | --- | --- |
| AAS가 활성화된 아바타의 일반 이름이며 동기화 한도 이내인 파라미터 | 적용 | 예 |
| `#`으로 시작하는 이름 | 적용 | 아니요, 로컬 전용 |
| Trigger | 적용 | 아니요, 트리거는 동기화되지 않음 |
| 동기화 한도를 초과했거나 아바타에서 AAS를 끈 경우 | 적용 | 아니요 |
| 핵심 파라미터(`GestureLeft`, `Grounded` 등) 또는 애니메이션 커브가 제어하는 파라미터 | 무시 | |

위 표는 [Animator 파라미터](/avatars/animator-parameters/)와 [AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)의 내용을 따릅니다. OSC로 설정한 값은 자동으로 프로필에 저장되지 않습니다. 프로필을 저장하면 그 시점에 메뉴 항목에 들어 있는 값이 저장됩니다.

게임의 파라미터 설정 경로를 통해 선언된 파라미터의 값이 실제로 바뀔 때마다 게임은 그 값을 보고합니다. 여기에는 `GestureLeft`나 `MovementY` 같은 핵심 파라미터, 메뉴 변경, Animator 드라이버, 파라미터 스트림, 트리거, Lua로 변경한 값, OSC로 직접 보낸 값의 회신이 포함됩니다. 마지막 값과 같은 값을 기록하거나 Unity의 `Animator`에 직접 값을 설정하면 보고하지 않습니다. 각 파라미터는 마지막으로 보낸 값과 다를 때만 전송되며 아바타를 교체하면 마지막 값의 기록을 지우므로 새 아바타에서는 각 파라미터의 값이 설정되는 대로 다시 보고합니다.

## 크기 조절 [#scaling]

`/avatar/eyeheight`는 미터 단위로 눈높이를 요청합니다. 유한수가 아니면 무시하고, 그 외에는 `0.01`m부터 `10000`m까지로 제한합니다. 이는 게임 내 슬라이더에서 허용하는 `0.2`m부터 `5`m까지보다 넓은 범위입니다. `/avatar/eyeheightmin`과 `/avatar/eyeheightmax`는 슬라이더 범위를 보고합니다. 현재 빌드에서는 월드에서 어느 범위도 좁힐 수 없습니다([범위](/avatars/scaling-and-culling/#range) 참조). 눈높이가 아바타 스케일에 반영되는 방식은 [크기 조절과 컬링](/avatars/scaling-and-culling/)에 나와 있습니다.

## 얼굴 추적 [#face-tracking]

`/tracking/face/v1`은 Unified Expressions 표정 하나당 1바이트씩, 정확히 102바이트의 바이너리 데이터 하나를 인수로 받습니다. 그 외의 메시지는 무시하며 프레임마다 가장 마지막에 받은 데이터만 사용합니다. OSC 눈 추적 모듈과 입 추적 모듈이 이 데이터를 읽습니다. 얼굴 추적의 부동 소수점 값은 `/avatar/parameters/`를 통해서도 받을 수 있습니다.

게임은 다음 조건이 모두 충족되면 `/avatar/avatarfullfacetracking`을 `true`로 전송합니다. 현재 아바타에 [CVR Face Tracking](/cck/components/cvr-face-tracking) 컴포넌트가 있고, 동기화하는 파라미터 중 이름이 `v2/`로 시작하거나 `/v2/`를 포함하는 것이 없으며, OSC 눈 추적 모듈이나 입 추적 모듈이 실행 중이어야 합니다. 송신 앱은 이 플래그를 읽어 바이너리 데이터와 개별 파라미터 중 어느 방식을 사용할지 정할 수 있습니다. 바이너리 데이터의 바이트 순서, 파라미터 이름, OSCQuery에 추가로 표시되는 `v2/` 항목은 [OSC 얼굴 추적](/avatars/osc-face-tracking/)에 나와 있습니다.

## 입력 주소 [#input-addresses]

`/input/<name>`은 키보드와 컨트롤러 입력에 더해 사용할 수 있는 입력 소스에 값을 전달합니다. 이름은 대소문자를 구별하지 않습니다. 새 값을 보내기 전까지 모든 값이 유지되므로 버튼의 경우 `F` 또는 `0`을 보내야 누른 상태가 해제됩니다.

### 축 [#axes]

축은 부동 소수점, 정수, 숫자 문자열을 받으며 값을 `-1`부터 `1`까지로 제한합니다.

| 이름 | 효과 |
| --- | --- |
| `Horizontal` | 왼쪽(음수)과 오른쪽(양수)으로 이동합니다. |
| `Vertical` | 뒤쪽(음수)과 앞쪽(양수)으로 이동합니다. 가속과 감속 입력에도 값을 전달합니다. |
| `LookHorizontal` | 좌우로 회전합니다. 데스크톱 모드에서만 동작합니다. |
| `LookVertical` | 아래위로 시선을 움직입니다. 데스크톱 모드에서만 동작하며 마우스 감도가 적용됩니다. |
| `MoveHoldFB` | 잡고 있는 오브젝트를 밀거나 당길 때 사용하는 스크롤 값입니다. |
| `GripLeftValue`, `GripRightValue` | 아날로그 그립 값입니다. 값을 다시 `0`부터 `1`까지로 제한합니다. |

### 버튼 [#buttons]

버튼에는 `T`/`F`, 정수 `0` 또는 `1`, 부동 소수점 `0` 또는 `1`, 문자열 `0`, `1`, `true`, `false` 중 하나를 전달할 수 있습니다. 다른 값은 거부합니다. 대부분의 버튼은 누르는 순간(꺼짐에서 켜짐으로 바뀌는 시점)에 동작합니다.

| 이름 | 효과 |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | 누르는 동안 이동하며 축 입력에 합산합니다. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | 누르는 동안 회전합니다. 데스크톱 모드에서만 동작합니다. |
| `Jump` | 누르는 동안 점프하고, 비행 모드에서는 위로 이동합니다. |
| `Run` | 누르는 동안 전력 질주합니다. |
| `Crouch`, `Prone` | 누를 때마다 각각 웅크리거나 엎드리는 상태를 전환합니다. 비행 중 `Crouch`를 누르고 있으면 아래로 이동합니다. |
| `UseLeft`, `UseRight` | 해당 손으로 상호작용(트리거) 입력을 실행합니다. |
| `GrabLeft`, `GrabRight` | 해당 손의 그립 입력을 실행합니다. `GrabLeft`는 VR에서만 동작합니다. |
| `DropLeft`, `DropRight` | 잡고 있는 픽업을 강제로 놓습니다. 데스크톱 모드에서는 두 입력 모두 잡고 있는 오브젝트 하나를 놓습니다. |
| `QuickMenuToggleLeft` | 퀵 메뉴를 열거나 닫습니다. |
| `QuickMenuToggleRight` | 메인 메뉴를 열거나 닫습니다. |
| `Voice` | 음성 키처럼 동작합니다. 누르는 순간과 누르고 있는 상태를 모두 전달하므로 눌러서 말하기와 토글 방식 모두 지원합니다. |
| `IndependentHeadTurn` | 누르는 동안 머리를 독립적으로 돌립니다. 빠르게 두 번 누르면 상태를 전환합니다. |
| `Zoom` | 누르는 동안 확대합니다. |
| `Reload` | 메뉴와 HUD를 다시 불러옵니다. |
| `ToggleNameplates`, `ToggleHUD` | 이름표 또는 HUD의 표시 여부를 전환합니다. |
| `SwitchMode` | 입력은 허용하지만 현재 게임 빌드에서 이 입력으로 실행되는 동작은 없습니다. |
| `ToggleFlightMode` | 비행 상태를 전환합니다. |
| `Respawn` | 리스폰합니다. |
| `ToggleCamera` | 휴대용 카메라를 켜거나 끕니다. |
| `ToggleSeated` | 착석 플레이 상태를 전환합니다. |
| `PanicButton` | 다른 플레이어의 아바타를 모두 숨기고 모든 프롭을 제거합니다. 다시 표시하려면 인스턴스에 재입장해야 할 수 있습니다. |
| `QuitGame` | 게임을 종료합니다. |

### 값 입력 [#values]

값 입력은 부동 소수점, 정수, 숫자 문자열을 받으며 이전에 보낸 값과 다를 때만 적용됩니다.

| 이름 | OSCQuery 타입 | 효과 |
| --- | --- | --- |
| `Emote` | `i` | 해당 번호의 이모트를 재생합니다(초기값은 `-1`이므로 첫 번째 `0`도 변경으로 간주합니다). |
| `Toggle` | `i` | 토글 상태를 설정합니다. |
| `GestureLeft`, `GestureRight` | `f` | [손동작](/avatars/hand-gestures/)에 나와 있는 값의 범위에 따라 해당 손의 손동작 값을 설정합니다. |

44개 입력 이름은 모두 OSCQuery의 `/input` 아래에 쓰기 전용 노드로 표시됩니다.

## ChatBox

ChatBox에는 두 가지 주소가 있습니다. 두 주소를 모두 사용하려면 ChatBox가 활성화되어 있고 Settings > Audio & Comms > ChatBox > Enable OSC Msgs(`ChatBoxOSCMessagesEnabled`, 기본값 켜짐)도 켜져 있어야 합니다. 이 설정을 끈 플레이어는 사용자별로 예외를 지정하지 않는 한 다른 플레이어가 보낸 OSC 메시지도 볼 수 없습니다.

| 주소 | 인수 | 효과 |
| --- | --- | --- |
| `/chatbox/input` | `s` 메시지, `T`/`F` 즉시 전송 여부, 이후 선택 인수로 `T`/`F` 알림음(기본값 꺼짐), `T`/`F` ChatBox 말풍선 표시(기본값 켜짐), `T`/`F` 기록 창 표시(기본값 꺼짐) | 즉시 전송이 거짓이면 메시지를 채운 상태로 키보드를 엽니다. 참이면 메시지를 바로 보냅니다. |
| `/chatbox/typing` | `T`/`F` 입력 중 여부, 이후 선택 인수로 `T`/`F` 알림음(기본값 꺼짐) | 플레이어 머리 위의 입력 표시를 켜거나 끕니다. |

플래그는 불리언 타입이어야 하며 정수는 거부합니다. ChatBox 메시지의 인수 개수나 타입이 잘못되었으면 상세 로그를 꺼 두었더라도 `Attempted to send a ChatBox Msg`, `Attempted to set the ChatBox isTyping`, `Attempted to set ChatBox typing notify value` 중 하나로 시작하는 경고와 함께 잘못된 인수를 기록합니다. 이 방식으로 전송한 메시지에는 일반 ChatBox 제한이 적용됩니다. 메시지당 최대 256자, 인코딩 후 최대 1300바이트(ASCII가 아닌 문자 하나당 최대 4바이트), 임의의 10초 구간에 최대 4개이며 초과 메시지는 알림 없이 버립니다. 줄바꿈과 탭을 제외한 제어 문자는 제거되며, 다른 플레이어에게는 OSC 메시지가 청록색 말풍선으로 보입니다.

## 간단한 도구 예제 [#a-minimal-tool]

다음 Python 예제는 `python-osc` 패키지를 사용합니다. 아바타에 부동 소수점 파라미터와 불리언 파라미터의 값을 설정하고 ChatBox 메시지를 전송합니다. `HairColor-r`와 `HatOn`에는 아바타에 선언한 파라미터 이름을 넣습니다.

```python
from pythonosc.udp_client import SimpleUDPClient

client = SimpleUDPClient("127.0.0.1", 9000)
client.send_message("/avatar/parameters/HairColor-r", 0.5)
client.send_message("/avatar/parameters/HatOn", True)
client.send_message("/chatbox/input", ["Hello from my tool", True])
```

게임에서 보고하는 값을 읽으려면 송신 포트에서 수신 대기합니다.

```python
from pythonosc.dispatcher import Dispatcher
from pythonosc.osc_server import BlockingOSCUDPServer

dispatcher = Dispatcher()
dispatcher.map("/avatar/parameters/*", lambda address, *args: print(address, args))
BlockingOSCUDPServer(("127.0.0.1", 9001), dispatcher).serve_forever()
```

## 설정 테스트 [#testing-your-setup]

게임 로그를 열고 다음 로그 줄을 확인합니다. 로그 위치는 [게임 로그](/logs/)에 나와 있습니다.

| 로그 줄 | 의미 |
| --- | --- |
| `Stating OSC Server. Listener Port: 9000, Sender IP: 127.0.0.1, Sender Port: 9001, OSCQuery Service Name: ...` (원문 그대로) | 해당 포트와 서비스 이름으로 서버를 시작하고 있습니다. |
| `OSC Server started successfully` | 서버가 수신 대기 중입니다. |
| `The port 9000 is already in use, we can't start the OSC Server Listener` | 다른 프로그램이 포트를 사용 중입니다. 해당 프로그램을 종료하거나 `--osc-listener-port=`를 사용합니다. |
| `Found OSC Client for the service <name> :) HttpServer: ..., OSCServer: ...` | OSCQuery가 앱을 찾았으며 이제 해당 앱에서도 게임이 보내는 메시지를 받습니다. |
| `Ignoring the service <name> because it's another ChilloutVR client` | OSCQuery가 다른 ChilloutVR 클라이언트를 찾았으며 해당 클라이언트에는 아무 메시지도 보내지 않습니다. |
| `[Receiving] Found handler and Queued action for <address> with the arguments: ...` | 상세 로그에서만 표시됩니다. 메시지를 수락했습니다. |
| `[Receiving] Failed to find a valid handler for <address> ...` | 상세 로그에서만 표시됩니다. 주소가 잘못되었거나 인수 개수 또는 타입이 잘못되었습니다. |
| `[Sending] Sending OSC message to <address> with the arguments: ...` | 상세 로그에서만 표시됩니다. 게임이 값을 보고했습니다. |

게임이 수락한 파라미터 설정 메시지에 해당하는 파라미터가 아바타에 선언되어 있지 않아도 `[Receiving] Found handler`로 시작하는 로그 줄은 표시되지만 이후에는 아무 동작도 하지 않습니다. 선언된 파라미터의 설정 메시지를 수락한 뒤 동일한 파라미터의 `[Sending]` 로그가 나타나지 않으면 해당 파라미터가 읽기 전용(핵심 파라미터 또는 커브로 제어되는 파라미터)이거나 값이 바뀌지 않은 경우입니다. 다른 플레이어에게 어떻게 보이는지 확인하려면 두 번째 클라이언트에서 아바타를 관찰합니다. 같은 PC의 두 번째 클라이언트에는 별도의 `--osc-listener-port=`를 지정해야 합니다. 첫 번째 클라이언트가 9000번 포트를 사용하고 있기 때문입니다. 기본 서비스 이름 접두사를 사용하면 두 번째 클라이언트는 OSCQuery를 통해 첫 번째 클라이언트의 메시지를 받지 않습니다.
