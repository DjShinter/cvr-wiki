---
title: "InstancesAPI"
description: "전역 항목 InstancesAPI로 핑, 연결 상태, 홈 인스턴스 여부, 현재 인스턴스의 ID와 이름 및 공개 범위를 확인합니다."
tags: [lua, api, instances]
source: "ABI_RC.API.InstancesAPI (Assembly-CSharp.dll)"
sourceHash: "a00b4619659b"
---

`InstancesAPI`로 현재 연결된 인스턴스의 핑과 연결 상태를 확인할 수 있습니다. 홈 인스턴스인지 확인하거나 ID, 이름, 공개 범위를 가져올 때도 사용합니다. 연결 상태가 바뀔 때 처리할 작업이 있다면 [인스턴스 이벤트](./events#instances-events)와 함께 사용하세요.

## 정적 속성

| 이름 | 설명 |
| --- | --- |
| `Ping : int` | 게임 서버까지의 핑입니다. |
| `IsConnected : bool` | 로컬 플레이어가 게임 서버에 연결되어 있는지 나타냅니다. |
| `IsHomeInstance : bool` | 현재 인스턴스가 로컬 플레이어의 홈 월드 인스턴스인지 나타냅니다. |
| `InstanceID : string` | 현재 인스턴스의 ID입니다. |
| `InstanceName : string` | 현재 인스턴스의 이름입니다. 표시 이름과 ID를 포함합니다. |
| `InstancePrivacy : string` | 인스턴스의 공개 범위를 문자열로 반환합니다. 값은 `Public`, `FriendsOfFriends`, `Friends`, `Group`, `EveryoneCanInvite`, `OwnerMustInvite`, `GroupPlus`, `GroupPublic` 중 하나이며, 알 수 없으면 `Invalid`입니다. |
