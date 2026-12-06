---
title: "InstancesAPI"
description: "전역 항목 InstancesAPI에서 제공하는 핑, 연결 상태, 홈 인스턴스 여부, 현재 인스턴스의 ID와 이름, 공개 범위를 정리합니다."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI`로 현재 연결된 인스턴스의 핑과 연결 상태는 물론 홈 인스턴스 여부, ID, 이름, 공개 범위까지 확인할 수 있습니다. 연결 상태가 바뀔 때 실행할 로직이 있다면 [인스턴스 이벤트](./events#instances-events)와 함께 사용합니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `Ping : int` | 게임 서버와의 통신 지연 시간(핑) |
| `IsConnected : bool` | 로컬 플레이어와 게임 서버의 연결 여부 |
| `IsHomeInstance : bool` | 현재 인스턴스가 로컬 플레이어의 홈 월드 인스턴스인지 나타냅니다. |
| `InstanceID : string` | 현재 인스턴스 ID |
| `InstanceName : string` | 현재 인스턴스 이름(표시 이름과 ID 포함) |
| `InstancePrivacy : string` | 인스턴스의 공개 범위를 문자열로 나타냅니다. 가능한 값은 `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus`, `GroupPublic`이며, 공개 범위를 알 수 없으면 `Invalid`입니다. |
