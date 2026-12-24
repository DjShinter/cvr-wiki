---
title: "OSC와 OSCQuery"
description: "현재 ChilloutVR이 송수신하는 아바타 파라미터, 아바타와 프로필 변경, 눈높이, 입력, ChatBox, 얼굴 추적의 OSC 주소와 포트, 실행 인수, OSCQuery를 설명합니다."
tags: [avatars, osc, oscquery, input, chatbox]
source: "ABI_RC.Systems.OSC.OSCServer (Assembly-CSharp.dll)"
sourceHash: "423a10ba56c0"
---

ChilloutVR의 OSC 서버를 이용하면 PC에서 실행하는 프로그램으로 아바타 파라미터를 제어하거나 아바타를 바꾸고, 플레이어를 움직이고, ChatBox에 입력할 수 있으며 게임에서 아바타 파라미터 값도 받을 수 있습니다. 얼굴 추적, 심박수, 음악 시각화, 컨트롤러 앱 등의 OSC 도구와 연동하는 아바타를 만들거나 도구 자체를 개발할 때 사용합니다. 얼굴 추적 파라미터 이름과 바이너리 데이터 형식은 [OSC 얼굴 추적](/avatars/osc-face-tracking/)에서 자세히 설명합니다.

## OSC 활성화 [#turning-osc-on]

**Settings > Implementation > OSC > Enable OSC**의 설정 키는 `ImplementationOSCServerEnabled`이며 기본값은 켜짐입니다. 설정을 바꾸면 서버가 즉시 시작하거나 중지되므로 게임을 다시 시작할 필요가 없습니다. `--safe-mode`로 게임을 실행하면 이 설정을 끈 상태로 저장하므로 안전 모드 세션이 끝나면 다시 켭니다.

같은 메뉴의 **Enable Verbose Logging**(`ImplementationOSCVerboseLoggingEnabled`)은 기본적으로 꺼져 있습니다. 켜면 게임 로그에 모든 송수신 메시지와 어느 모듈도 처리하지 않은 메시지, 값이 거부된 이유가 기록됩니다. 도구가 반응하지 않으면 먼저 이 설정을 켭니다.

## 포트, 호스트, 실행 인수 [#ports-host-and-launch-arguments]

게임은 모든 네트워크 인터페이스에서 UDP를 수신하며 같은 소켓으로 송신하므로 응답의 출발 포트는 수신 포트와 같습니다.

| 항목 | 기본값 | 실행 인수 | 허용 값 |
| --- | --- | --- | --- |
| 수신 포트 | `9000` | `--osc-listener-port=<port>` | `1`부터 `65535`까지 |
| 송신 주소 | `127.0.0.1` | `--osc-sender-ip=<ip or host>` | IP 주소 또는 시작할 때 한 번 조회하는 호스트 이름(첫 번째 주소를 사용) |
| 송신 포트 | `9001` | `--osc-sender-port=<port>` | `1`부터 `65535`까지 |
| OSCQuery 서비스 이름 접두사 | `ChilloutVR-GameClient` | `--osc-query-prefix=<name>` | 비어 있지 않은 문자열 |

값이 유효하지 않거나 범위를 벗어나면 게임은 로그를 남기고 기본값을 유지합니다. 다른 프로그램이 이미 포트 9000을 사용 중이면 서버가 시작되지 않으며, 로그에서 `--osc-listener-port=`로 다른 포트를 지정하도록 안내합니다. Steam에서 게임의 **Properties > General > Launch Options**에 `--osc-listener-port=9010 --osc-sender-port=9011`과 같은 실행 인수를 추가합니다.

## OSCQuery [#oscquery]

서버를 시작하면 게임은 OSCQuery 서비스(`OSCQuery.dll`의 `ABI_RC.Systems.OSC.OSCQuery.OscQueryServer`)도 시작합니다. 이름은 `ChilloutVR-GameClient-3FA91C`처럼 접두사에 하이픈과 무작위 16진수 여섯 자리를 붙이며, 서버가 시작될 때마다 바뀝니다. `--osc-query-prefix=`는 접두사만 바꾸며 무작위 접미사는 항상 붙습니다. 특정 서비스 이름을 찾는 OSC 앱이 ChilloutVR을 인식하지 못할 때 접두사를 바꿀 수 있습니다.

게임은 mDNS로 `_oscjson._tcp`(HTTP 서버)와 `_osc._udp`(OSC 수신 포트)를 모두 `127.0.0.1`에 등록하므로 같은 PC의 앱에서 서비스를 검색하는 용도입니다. 시작할 때 비어 있는 TCP 포트를 HTTP에 할당하며, 로그에서 `Starting OSCQuery Server on`으로 시작하는 줄에 기록합니다.

| HTTP 요청 | 반환 값 |
| --- | --- |
| `GET /?HOST_INFO` | `NAME`, `OSC_IP`(`127.0.0.1`), `OSC_PORT`(수신 포트), `OSC_TRANSPORT`(`UDP`)와 지원 확장(`ACCESS`, `RANGE`, `TYPE`, `VALUE`) |
| `GET /` | `avatar`, `input`, `chatbox` 노드가 포함된 전체 주소 트리 |
| `GET /avatar`와 그 아래의 노드 요청 | 해당 노드(예: `/avatar/parameters/<name>`, `/avatar/eyeheight`) |
| `GET /input`과 `/input/<name>` | 입력 노드 또는 개별 입력 |

각 노드에는 `FULL_PATH`, `ACCESS`(`0` 접근 불가, `1` 읽기 전용, `2` 쓰기 전용, `3` 읽기와 쓰기), `TYPE`(`f`, `i`, `T`, `s` 중 하나), `VALUE`가 있으며, 노드에 따라 `DESCRIPTION`과 `RANGE`도 있습니다. 아바타를 로드할 때마다 아바타 노드를 다시 구성하며 `VALUE`에는 현재 파라미터 값이 들어갑니다. 게임에서 값을 쓰지 못하게 한 파라미터의 `ACCESS`는 `1`입니다.

게임은 `_oscjson._tcp`를 알리는 다른 앱도 검색합니다. 앱마다 `?HOST_INFO`와 루트 트리를 읽고, 기본 송신 주소뿐 아니라 해당 앱의 `OSC_IP`와 `OSC_PORT`에도 송신 메시지를 보냅니다. `/avatar` 아래의 메시지는 트리에 `avatar` 노드가 있는 앱에만 보냅니다. 앱이 mDNS에서 사라지면 메시지 전송을 중단합니다.

## 값 타입 [#value-types]

| OSC 타입 | 태그 | 게임에서의 용도 |
| --- | --- | --- |
| 32비트 부동 소수점 | `f` | Float 파라미터, 축, 눈높이 |
| 32비트 정수 | `i` | Int 파라미터, 이모트와 토글 값 |
| 불리언 | `T` 또는 `F` | Bool 파라미터, 버튼, ChatBox 플래그 |
| 문자열 | `s` | 아바타 ID, 프로필 이름, ChatBox 메시지, 아바타 이름 |
| 블롭 | `b` | 얼굴 추적 바이너리 데이터 |
| 인수 없음 | | `/avatar/parameters/<name>`에 인수 없이 보내면 `1`을 씁니다. |

게임은 번들도 받아 개별 메시지로 풀어 처리합니다. `/avatar/parameters/`나 `/input/` 같은 주소 접두사는 대소문자를 구분하지 않습니다. 네트워크 스레드에서 메시지를 큐에 넣고 메인 스레드에서 프레임마다 한 번씩 적용합니다. 큐의 한도는 파라미터 타입당 8192개, 입력 유형당 1024개이며 한도를 초과한 메시지는 버립니다.

## 아바타 주소 [#avatar-addresses]

`ABI_RC.Systems.OSC.Modules.OSCAvatarModule`이 이 주소를 처리하며 로컬 아바타에만 영향을 줍니다.

### 수신 주소 [#received]

| 주소 | 인수 | 효과 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | `f`, `i`, `T`/`F` 중 하나 또는 없음 | 아래 설명에 따라 `<name>` 파라미터에 값을 씁니다. |
| `/avatar/change` | `s` 아바타 ID(GUID) | 해당 아바타로 교체합니다. 마지막 OSC 아바타 변경 후 3초 동안은 무시하며, 문자열이 GUID가 아니어도 무시합니다. |
| `/avatar/profile/change` | `s` 프로필 이름 | 해당 고급 아바타 설정 프로필을 불러옵니다. `default`는 기본값을 불러오며, 알 수 없는 이름은 로그를 남기고 무시합니다. |
| `/avatar/eyeheight` | `f` 미터 | 눈높이를 설정합니다. 자세한 내용은 [크기 조절](#scaling)에 나와 있습니다. |

### 송신 주소 [#sent]

| 주소 | 타입 | 전송 시점 |
| --- | --- | --- |
| `/avatar/parameters/<name>` | 파라미터에 맞는 `f`, `i` 또는 `T`/`F` | 아래 설명과 같이 파라미터에 새 값이 쓰일 때마다 |
| `/avatar/change` | `s` | 아바타 로드가 끝났을 때와 활성 눈 또는 입 추적 모듈이 바뀌었을 때 |
| `/avatar/avatarfullfacetracking` | `T`/`F` | 모든 `/avatar/change` 메시지 직후 |
| `/avatar/profile/change` | `s` | 아바타 로드 시와 프로필 변경 시. 활성 프로필이 없으면 `default`를 전송합니다. |
| `/avatar/eyeheight` | `f` | 아바타 로드 시와 눈높이 변경 시 |
| `/avatar/eyeheightmin`, `/avatar/eyeheightmax` | `f` | 아바타 로드 시와 월드의 크기 조절 규칙 변경 시 |
| `/avatar/eyeheightscalingallowed` | `T`/`F` | 위와 동일 |

### OSCQuery 전용 주소 [#oscquery-only]

`/avatar/name`은 현재 아바타 이름을 담은 읽기 전용 문자열입니다. 게임은 이 값을 메시지로 보내지 않으며, 아바타 노드를 재구성할 때 갱신하는 OSCQuery에서 읽을 수 있습니다. `/avatar/avatarfullfacetracking`도 OSCQuery에서 읽을 수 있습니다.

### 파라미터 [#parameters]

`/avatar/parameters/` 뒤의 문자열은 슬래시와 대소문자까지 Animator 파라미터 이름과 정확히 일치해야 합니다. 예를 들어 `/avatar/parameters/v2/JawOpen`은 `v2/JawOpen`을 지정합니다. 게임은 로컬 아바타의 Animator에서 이름을 찾고, 해당 파라미터가 선언되지 않았으면 자세한 로깅이 켜져 있어도 오류를 기록하지 않고 메시지를 버립니다. 이때도 부동 소수점 값은 얼굴 추적 모듈에 전달되므로 모든 표정을 선언하지 않은 아바타에서도 OSC 얼굴 추적을 사용할 수 있습니다. 자세한 방식은 [OSC 얼굴 추적](/avatars/osc-face-tracking/)에 나와 있습니다. 인수가 둘 이상이거나 문자열 인수가 들어 있으면 메시지를 거부합니다.

값은 파라미터에 선언된 타입으로 변환합니다.

| 파라미터 타입 | OSC에서 쓰는 값 |
| --- | --- |
| Float | 숫자를 그대로 쓰며, `T`는 `1`, `F`는 `0`으로 씁니다. |
| Int | 가장 가까운 정수로 반올림한 값 |
| Bool | 값이 `0.5` 이상이면 `true`입니다. |
| Trigger | 값이 `0.5` 이상이면 발동하고, 그 외에는 초기화합니다. |

쓰기는 모두 `OSC`를 출처로 지정해 고급 아바타 설정 메뉴와 같은 `PlayerSetup.ChangeAnimatorParam` 경로를 거치므로 메뉴에도 값이 반영됩니다. 자세한 동작은 [파라미터 설정 경로](/avatars/parameter-setters/)에 나와 있습니다. 다른 플레이어에게 변경 사항이 전달되는지는 파라미터의 동기화 조건에 따라 결정됩니다.

| 파라미터 | OSC 쓰기 | 다른 플레이어에게 전달 |
| --- | --- | --- |
| 고급 아바타 설정이 켜진 아바타의 일반 이름이며 동기화 한도 안에 드는 파라미터 | 적용 | 전달 |
| 이름이 `#`으로 시작하는 파라미터 | 적용 | 로컬에만 적용 |
| Trigger | 적용 | 전달하지 않음(Trigger는 동기화되지 않음) |
| 동기화 한도를 넘거나 고급 아바타 설정이 꺼진 아바타의 파라미터 | 적용 | 전달하지 않음 |
| 핵심 파라미터(`GestureLeft`, `Grounded` 등) 또는 애니메이션 커브가 제어하는 파라미터 | 무시 | |

세부 규칙은 [Animator 파라미터](/avatars/animator-parameters/)와 [AAS 동기화와 저장 규칙](/avatars/aas-bookkeeping/)에 나와 있습니다. OSC로 쓴 값은 프로필에 저장되지 않습니다.

파라미터 송신 메시지는 Animator 관리자의 변경 이벤트에서 생성됩니다. 게임은 `GestureLeft`나 `MovementY` 같은 핵심 파라미터, 메뉴, Animator 드라이버, 파라미터 스트림, Lua를 통해 선언된 파라미터에 새 값이 쓰이면 이를 알리며, 수신한 OSC 쓰기의 결과도 되돌려 보냅니다. 접촉, 센서, WASM처럼 Unity의 `Animator`에 직접 쓰는 값은 보내지 않습니다. 파라미터별로 마지막에 전송한 값과 다른 값만 보내며, 아바타를 바꾸면 이 기록을 지우므로 새 아바타에서는 값이 쓰일 때 다시 전송합니다.

## 크기 조절 [#scaling]

`/avatar/eyeheight`는 `ABI_RC.Systems.AvatarScaling.UniversalScaling`에 출처를 `External`로 지정해 미터 단위의 눈높이를 요청합니다. 월드에서 수동 크기 조절을 꺼 `/avatar/eyeheightscalingallowed`가 거짓이거나 값이 유한수가 아니면 무시합니다. 그 외에는 월드가 지정한 최솟값과 최댓값 사이로 제한하며, 월드에서 범위를 정하지 않으면 `0.01`m부터 `10000`m까지 허용합니다. 이 범위는 게임 슬라이더의 기본 범위인 `0.2`m부터 `5`m보다 넓습니다. 월드에서 범위를 정하지 않았을 때 `/avatar/eyeheightmin`과 `/avatar/eyeheightmax`가 돌려주는 값은 슬라이더의 기본 범위입니다.

## 얼굴 추적 [#face-tracking]

`/tracking/face/v1`은 Unified Expressions 표정당 1바이트씩 정확히 102바이트를 담은 블롭 인수 하나를 받습니다. 형식에 맞지 않는 메시지는 무시하고 프레임마다 가장 최근의 블롭만 사용합니다. OSC 눈 추적 및 입 추적 모듈이 이 데이터를 읽으며, 얼굴 추적용 부동 소수점 값은 `/avatar/parameters/`로도 받을 수 있습니다.

현재 아바타가 얼굴 추적을 지원하고, 이름이 `v2/`로 시작하거나 `/v2/`를 포함하는 동기화 파라미터가 없으며, OSC 눈 또는 입 추적 모듈이 실행 중일 때 게임은 `/avatar/avatarfullfacetracking`을 `true`로 보냅니다. 송신 앱은 이 플래그를 읽고 블롭과 개별 파라미터 중 어느 형식을 사용할지 결정할 수 있습니다. 표정 순서와 파라미터 이름, OSCQuery가 추가로 공개하는 `v2/` 항목은 [OSC 얼굴 추적](/avatars/osc-face-tracking/)에 나와 있습니다.

## 입력 주소 [#input-addresses]

`/input/<name>`은 키보드 및 컨트롤러와 함께 동작하는 입력 모듈인 `ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_OSC`에 값을 전달합니다. 이름은 대소문자를 구분하지 않습니다. 새 값을 보낼 때까지 이전 값이 유지되므로 버튼은 `F`나 `0`을 보낼 때까지 눌린 상태로 남습니다.

### 축 입력 [#axes]

축은 부동 소수점, 정수, 숫자 문자열을 받으며 값을 `-1`부터 `1`까지로 제한합니다.

| 이름 | 효과 |
| --- | --- |
| `Horizontal` | 음수는 왼쪽, 양수는 오른쪽으로 이동합니다. |
| `Vertical` | 음수는 뒤로, 양수는 앞으로 이동합니다. 가속과 제동 입력에도 사용합니다. |
| `LookHorizontal` | 좌우로 회전합니다. 데스크톱 모드에서만 동작합니다. |
| `LookVertical` | 시점을 위아래로 움직입니다. 데스크톱 모드에서만 동작하며 마우스 감도를 적용합니다. |
| `MoveHoldFB` | 잡은 오브젝트를 밀거나 당기는 데 쓰는 스크롤 값입니다. |
| `GripLeftValue`, `GripRightValue` | 아날로그 그립 입력이며 `0`부터 `1`까지의 범위로 다시 제한합니다. |

### 버튼 입력 [#buttons]

버튼은 `T`/`F`, 정수 `0` 또는 `1`, 부동 소수점 `0` 또는 `1`, 문자열 `0`, `1`, `true`, `false`를 받습니다. 다른 값은 거부합니다. 대부분의 버튼은 눌리는 순간, 즉 꺼짐에서 켜짐으로 바뀔 때 동작합니다.

| 이름 | 효과 |
| --- | --- |
| `MoveForward`, `MoveBackward`, `MoveLeft`, `MoveRight` | 누르는 동안 이동하며 축 입력에 합산합니다. |
| `LookLeft`, `LookRight`, `ComfortLeft`, `ComfortRight` | 누르는 동안 회전합니다. 데스크톱 모드에서만 동작합니다. |
| `Jump` | 누르는 동안 점프하며, 비행 모드에서는 위로 이동합니다. |
| `Run` | 누르는 동안 전력 질주합니다. |
| `Crouch`, `Prone` | 누르는 순간 웅크리거나 엎드리는 상태를 전환합니다. 비행 중에 `Crouch`를 누르고 있으면 아래로 이동합니다. |
| `UseLeft`, `UseRight` | 해당 손의 상호작용(트리거) 입력을 실행합니다. |
| `GrabLeft`, `GrabRight` | 해당 손의 그립 입력을 실행합니다. `GrabLeft`는 VR에서만 동작합니다. |
| `DropLeft`, `DropRight` | 잡은 픽업을 강제로 놓습니다. 데스크톱 모드에서는 두 입력 모두 잡고 있는 오브젝트 하나를 놓습니다. |
| `QuickMenuToggleLeft` | 퀵 메뉴를 열거나 닫습니다. |
| `QuickMenuToggleRight` | 메인 메뉴를 열거나 닫습니다. |
| `Voice` | 음성 키와 같은 동작을 합니다. 누르는 순간과 누르고 있는 상태를 모두 전달하므로 눌러서 말하기와 토글 모두에서 동작합니다. |
| `IndependentHeadTurn` | 누르는 동안 머리를 독립적으로 돌립니다. 빠르게 두 번 누르면 상태를 전환합니다. |
| `Zoom` | 누르는 동안 확대합니다. |
| `Reload` | 메뉴와 HUD를 다시 불러옵니다. |
| `ToggleNameplates`, `ToggleHUD` | 이름표 또는 HUD 표시를 전환합니다. |
| `SwitchMode` | 입력은 받아들이지만 현재 게임 빌드에서 이 입력을 처리하는 기능은 없습니다. |
| `ToggleFlightMode` | 비행 모드를 전환합니다. |
| `Respawn` | 리스폰합니다. |
| `ToggleCamera` | 휴대용 카메라를 켜거나 끕니다. |
| `ToggleSeated` | 착석 플레이를 전환합니다. |
| `PanicButton` | 다른 플레이어의 아바타를 모두 숨기고 모든 프롭을 제거합니다. 다시 표시하려면 인스턴스에 재입장해야 할 수 있습니다. |
| `QuitGame` | 게임을 종료합니다. |

### 값 입력 [#values]

값 입력은 부동 소수점, 정수, 숫자 문자열을 받으며 이전에 전송한 값과 다를 때만 적용합니다.

| 이름 | OSCQuery 타입 | 효과 |
| --- | --- | --- |
| `Emote` | `i` | 해당 번호의 이모트를 재생합니다. 초기값은 `-1`이므로 첫 `0`도 변경으로 처리합니다. |
| `Toggle` | `i` | 토글 상태를 설정합니다. |
| `GestureLeft`, `GestureRight` | `f` | [손동작](/avatars/hand-gestures/)의 값 범위에 따라 해당 손의 동작 값을 설정합니다. |

입력 이름 44개는 모두 OSCQuery의 `/input` 아래에 쓰기 전용 노드로 표시됩니다.

## ChatBox [#chatbox]

`ABI_RC.Systems.OSC.Modules.OSCChatBoxModule`은 주소 두 개를 처리합니다. 두 주소 모두 ChatBox가 활성 상태이고 **Settings > Audio & Comms > ChatBox > Enable OSC Msgs**(`ChatBoxOSCMessagesEnabled`, 기본값 켜짐)가 켜져 있어야 합니다. 이 설정을 끄면 사용자별로 예외를 지정하지 않는 한 다른 플레이어가 보낸 OSC 메시지도 보이지 않습니다.

| 주소 | 인수 | 효과 |
| --- | --- | --- |
| `/chatbox/input` | `s` 메시지, `T`/`F` 즉시 전송 여부, 이후 선택 인수로 `T`/`F` 알림음(기본값 꺼짐), `T`/`F` ChatBox 말풍선 표시(기본값 켜짐), `T`/`F` 기록 창 표시(기본값 꺼짐) | 즉시 전송이 거짓이면 메시지를 채운 상태로 키보드를 엽니다. 참이면 메시지를 바로 보냅니다. |
| `/chatbox/typing` | `T`/`F` 입력 중 여부, 이후 선택 인수로 `T`/`F` 알림음(기본값 꺼짐) | 플레이어 머리 위의 입력 표시를 켜거나 끕니다. |

플래그는 반드시 불리언 타입이어야 하며 정수는 거부합니다. 이 방식으로 보낸 메시지에는 `ABI_RC.Systems.ChatBox.ChatBoxNetwork`의 일반 ChatBox 제한을 적용합니다. 메시지당 최대 256자, 인코딩 후 최대 1300바이트, 임의의 10초 구간에 최대 4개이며 초과 메시지는 알림 없이 버립니다. 줄바꿈과 탭을 제외한 제어 문자는 제거되며, 다른 플레이어에게는 OSC 메시지가 청록색 말풍선으로 보입니다.
