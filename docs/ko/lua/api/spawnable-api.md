---
title: "SpawnableAPI"
description: "전역 항목 SpawnableAPI와 Spawnable 오브젝트로 프롭 목록, 식별 정보, 소환한 플레이어, 이미지를 가져옵니다."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "6c7e2df573be"
---

`SpawnableAPI`로 인스턴스에 있는 프롭의 목록을 가져올 수 있습니다. 각 [Spawnable](#spawnable)에서 ID, 소환한 플레이어, 루트 오브젝트를 확인하고 이미지를 요청할 수 있습니다. Lua API에는 프롭을 소환하거나 삭제하는 함수가 없지만, [소환 가능 오브젝트 이벤트](./events#spawnable-events)를 사용하면 소환이나 삭제에 반응할 수 있습니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | 인스턴스에 있는 모든 프롭입니다. |
| `MySpawnables : List<Spawnable>` | 로컬 플레이어가 소환한 프롭입니다. |
| `OthersSpawnables : List<Spawnable>` | 원격 플레이어가 소환한 프롭입니다. |

## Spawnable

`Spawnable`은 `SpawnableAPI`에서 가져오거나 [Player](./player-api#player)의 `Player.Spawnables`로 가져올 수 있습니다.

### 속성 [#properties]

| 속성 | 설명 |
| --- | --- |
| `SpawnableID : string` | 프롭의 에셋 ID입니다. |
| `SpawnableInstanceID : string` | 소환된 인스턴스의 ID입니다. 같은 프롭을 여러 개 소환했을 때 각각을 구분할 수 있습니다. |
| `IsSpawnedByMe : bool` | 로컬 플레이어가 이 프롭을 소환했는지 나타냅니다. |
| `Spawner : Player` | 이 프롭을 소환한 [플레이어](./player-api#player)입니다. |
| `RootGameObject : GameObject` | 프롭의 루트 GameObject입니다. |
| `RootTransform : Transform` | 프롭의 루트 Transform입니다. |

다른 플레이어가 소환한 프롭의 루트 오브젝트는 외부 콘텐츠로 취급되므로 읽기 전용입니다. 자세한 규칙은 [실행 환경과 권한](./context-and-permissions)을 참고하세요.

### 프롭 이미지 [#spawnable-picture]

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 프롭 이미지를 요청합니다. `true`를 전달하면 `Texture2D` 대신 `Texture`로 받습니다. |
| `callback(texture, spawnableId)` | 텍스처(다운로드에 실패한 경우 `nil`)와 프롭 ID를 인수로 받아 호출됩니다. |

사용법은 [플레이어 프로필과 아바타 이미지 예제](../examples/player-profile-picture)와 같습니다.
