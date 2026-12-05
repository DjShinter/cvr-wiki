---
title: "WorldAPI"
description: "전역 항목 WorldAPI와 World 오브젝트로 현재 월드의 ID와 이미지를 가져옵니다."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld`는 지금 있는 월드를 나타냅니다. 이 API로 가져올 수 있는 정보는 월드 ID와 이미지 두 가지입니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `CurrentWorld : World` | 현재 [World](#world)입니다. |

## World

### 속성 [#properties]

| 속성 | 설명 |
| --- | --- |
| `WorldID : string` | 월드의 에셋 ID입니다. |

### 월드 이미지 [#world-picture]

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 월드 이미지를 요청합니다. `true`를 전달하면 `Texture2D` 대신 `Texture`로 받습니다. |
| `callback(texture, worldId)` | 텍스처(다운로드에 실패한 경우 `nil`)와 월드 ID를 인수로 받아 호출됩니다. |

사용법은 [플레이어 프로필과 아바타 이미지 예제](../examples/player-profile-picture)와 같습니다.
