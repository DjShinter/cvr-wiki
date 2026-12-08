---
title: cvr.wiki
description: ChilloutVR 콘텐츠 제작을 위한 비공식 가이드로, CCK 컴포넌트와 아바타부터 WASM과 Lua 스크립팅까지 다룹니다.
tags: [cvr, overview]
sourceHash: "5d5b610eb5d4"
---

cvr.wiki는 아바타, 프롭, 월드, 스크립트 등 ChilloutVR 콘텐츠를 제작할 때 참고할 수 있는 비공식 가이드입니다. 현재 CCK(4.0.3)와 게임 빌드에서 확인한 내용을 정리했으며, 아래에서 제작할 콘텐츠에 맞는 문서를 찾을 수 있습니다.

## 문서 목록 [#sections]

| 항목 | 다루는 내용 |
|---------|--------|
| [Linux 환경의 ChilloutVR](/linux/) | Proton에서 게임을 실행하거나 콘텐츠를 빌드할 때 겪는 문제의 해결 방법입니다. 동영상 플레이어와 yt-dlp 업데이트 이후의 재생 오류부터 VR과 CCK 관련 문제까지 다룹니다. |
| [게임 로그](/logs/) | 게임이 `Player.log`를 어디에 저장하는지, 파일을 어떻게 열고 무엇을 살펴봐야 하는지 설명합니다. CCK 빌드 중 문제가 생겼을 때 살펴볼 Unity 에디터 로그도 안내합니다. |
| [아바타](/avatars/) | Animator 파라미터, 손동작, 오버라이드 슬롯, OSC 얼굴 추적, 파라미터 스트림과 고급 아바타 설정(AAS) 동기화를 설명합니다. |
| [CCK 컴포넌트](/cck/) | CCK의 모든 컴포넌트를 대상으로 어떤 속성이 있는지, 런타임과 특수한 조건에서 어떻게 동작하는지 설명합니다. |
| [Lua 스크립팅](/lua/) | MoonSharp Lua 런타임의 전역 항목과 이벤트, 바인딩, 권한을 설명하며 예제와 변경 기록도 제공합니다. |
| [WASM 스크립팅](/wasm/) | 샌드박스에서 실행되는 WASM 런타임을 다루며, API 레퍼런스와 예제, UdonSharp 이식 예제, 검증기를 제공합니다. |

## 출처 [#sources]

각 문서의 내용은 실제로 배포된 CCK와 WASM CCK 패키지, 현재 게임 빌드와 대조해 확인합니다. 필요에 따라 `source:` 필드에 `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`처럼 문서에서 설명하는 클래스의 이름을 적어 직접 찾아볼 수 있도록 합니다.

cvr.wiki는 ChilloutVR 개발사인 Disconeering LLC 및 ChilloutVR Team과 제휴 관계에 있지 않습니다.
