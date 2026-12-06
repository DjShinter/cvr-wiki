---
title: "SpawnableAPI"
description: "전역 항목 SpawnableAPI로 프롭 목록을 조회하고, 각 Spawnable 오브젝트에서 식별 정보와 소환한 플레이어를 확인하거나 이미지를 요청합니다."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI`로 인스턴스에 있는 프롭의 목록을 조회할 수 있습니다. 각 [Spawnable](#spawnable) 오브젝트에서 해당 프롭의 ID와 루트 오브젝트, 프롭을 소환한 플레이어를 확인하거나 이미지를 요청할 수 있습니다. Lua에는 프롭을 소환하거나 삭제하는 함수가 없지만, [프롭 이벤트](./events#spawnable-events)로 소환과 삭제에 대응할 수 있습니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | 인스턴스의 전체 프롭 목록 |
| `MySpawnables : List<Spawnable>` | 로컬 플레이어가 소환한 프롭 목록 |
| `OthersSpawnables : List<Spawnable>` | 원격 플레이어가 소환한 프롭 목록 |

## Spawnable [#spawnable]

`Spawnable`은 `SpawnableAPI`에서 가져올 수 있으며, 소환한 [플레이어](./player-api#player)의 `Player.Spawnables`에서도 얻을 수 있습니다.

### 속성 [#properties]

| 속성 | 설명 |
| --- | --- |
| `SpawnableID : string` | 프롭의 에셋 ID |
| `SpawnableInstanceID : string` | 같은 프롭을 여러 번 소환했을 때 각 인스턴스를 구별하는 ID입니다. |
| `IsSpawnedByMe : bool` | 로컬 플레이어가 소환한 프롭인지 여부 |
| `Spawner : Player` | 프롭을 소환한 [플레이어](./player-api#player) |
| `RootGameObject : GameObject` | 프롭의 루트 게임 오브젝트 |
| `RootTransform : Transform` | 프롭의 루트 Transform |

다른 플레이어가 소환한 프롭의 루트 오브젝트는 외부 콘텐츠로 분류되므로 읽을 수만 있습니다. 이 접근 규칙은 [컨텍스트와 권한](./context-and-permissions)에 나와 있습니다.

### 프롭 이미지 [#spawnable-picture]

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 프롭 이미지를 요청하며, `true`를 인수로 넘기면 `Texture2D` 대신 `Texture`를 받습니다. |
| `callback(texture, spawnableId)` | 콜백은 다운로드한 텍스처(실패하면 `nil`)와 프롭 ID를 인수로 받습니다. |

이미지를 요청하고 처리하는 방식은 [플레이어 프로필 및 아바타 이미지 예제](../examples/player-profile-picture)와 같습니다.
