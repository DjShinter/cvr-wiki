---
title: "WorldAPI"
description: "전역 항목 WorldAPI와 World 오브젝트를 사용해 현재 월드의 ID를 읽고 이미지를 요청하는 방법입니다."
tags: [lua, api, world]
source: "ABI_RC.API.World (Assembly-CSharp.dll)"
sourceHash: "f84111cdef54"
---

`WorldAPI.CurrentWorld`는 현재 접속한 월드를 나타내며, 이 API에서 가져올 수 있는 정보는 월드의 ID와 이미지뿐입니다.

## 정적 속성 [#static-properties]

| 이름 | 설명 |
| --- | --- |
| `CurrentWorld : World` | 현재 접속한 월드를 나타내는 [World](#world) 오브젝트 |

## World [#world]

### 속성 [#properties]

| 속성 | 설명 |
| --- | --- |
| `WorldID : string` | 월드의 에셋 ID |

### 월드 이미지 [#world-picture]

| 메서드 | 설명 |
| --- | --- |
| `RequestImage(function callback, bool castToTexture = false) : void` | 월드 이미지를 요청하며, `true`를 인수로 넘기면 `Texture2D` 대신 `Texture`를 받습니다. |
| `callback(texture, worldId)` | 콜백은 다운로드한 텍스처(실패하면 `nil`)와 월드 ID를 인수로 받습니다. |

이미지를 요청하고 처리하는 방식은 [플레이어 프로필 및 아바타 이미지 예제](../examples/player-profile-picture)와 같습니다.
