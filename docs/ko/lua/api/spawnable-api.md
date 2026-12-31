---
title: "SpawnableAPI"
description: "전역 항목 SpawnableAPI와 Spawnable 오브젝트로 프롭 목록, 식별 정보, 소환한 플레이어를 조회하고 프롭 이미지를 요청합니다."
tags: [lua, api, props]
source: "ABI_RC.API.Spawnable (Assembly-CSharp.dll)"
sourceHash: "a4798356247b"
---

`SpawnableAPI`에서 인스턴스에 있는 프롭 목록을 가져올 수 있습니다. 각 [Spawnable](#spawnable) 오브젝트는 프롭의 ID, 소환한 플레이어, 루트 오브젝트를 제공하며 이미지도 요청할 수 있습니다. 이 API로 프롭을 소환할 수는 없지만 [프롭 이벤트](./events#spawnable-events)를 통해 소환과 삭제에 대응할 수 있습니다.

프롭 스크립트는 자신이 속한 프롭을 삭제할 수 있습니다. `require("CVR.CCK")`로 CCK 모듈을 불러오고 `gameObject.GetComponentInParent("ABI.CCK.Components.CVRSpawnable")`로 프롭의 `CVRSpawnable` 컴포넌트를 찾아 `Delete()`를 호출합니다. 프롭을 소환한 플레이어의 클라이언트에서 호출하면 모든 플레이어에게서 프롭이 삭제됩니다. 그 외의 클라이언트에서는 해당 플레이어에게만 프롭이 숨겨집니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `AllSpawnables : List<Spawnable>` | 인스턴스에 있는 모든 프롭 |
| `MySpawnables : List<Spawnable>` | 로컬 플레이어가 소환한 프롭 |
| `OthersSpawnables : List<Spawnable>` | 원격 플레이어가 소환한 프롭 |

## Spawnable [#spawnable]

`Spawnable`은 `SpawnableAPI` 또는 [Player](./player-api#player)의 `Player.Spawnables`에서 얻을 수 있습니다.

### 속성 [#properties]

| 속성 | 설명 |
| --- | --- |
| `SpawnableID : string` | 프롭의 에셋 ID |
| `SpawnableInstanceID : string` | 소환된 인스턴스의 ID로, 같은 프롭을 여러 번 소환했을 때 각 인스턴스를 구별합니다. |
| `IsSpawnedByMe : bool` | 로컬 플레이어가 해당 프롭을 소환했는지 여부 |
| `Spawner : Player` | 프롭을 소환한 [플레이어](./player-api#player) |
| `RootGameObject : GameObject` | 프롭의 루트 게임 오브젝트 |
| `RootTransform : Transform` | 프롭의 루트 Transform |

다른 플레이어의 프롭에 있는 루트 오브젝트는 외부 콘텐츠에 해당하므로 읽기만 가능하고 변경할 수 없습니다. 자세한 접근 규칙은 [컨텍스트와 권한](./context-and-permissions)에 나와 있습니다.

### 프롭 이미지 [#spawnable-picture]

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 프롭의 이미지를 요청합니다. `true`를 넘기면 `Texture2D` 대신 `Texture`를 받습니다. |
| `callback(texture, spawnableId)` | 텍스처(다운로드에 실패하면 `nil`)와 프롭 ID를 인수로 받는 콜백입니다. |

이미지 요청은 [플레이어 프로필 및 아바타 이미지 예제](../examples/player-profile-picture)와 같은 방식으로 동작합니다.
