---
title: cvr.wiki
description: CCK 컴포넌트와 아바타부터 WASM 및 Lua 스크립팅까지 다루는 ChilloutVR 콘텐츠 제작용 비공식 참고 문서입니다.
tags: [cvr, overview]
sourceHash: "a633c58d0920"
---

cvr.wiki는 아바타, 프롭, 월드, 스크립트 등 ChilloutVR 콘텐츠를 만드는 분을 위한 비공식 참고 문서입니다. 각 문서의 내용은 현재 CCK(4.0.3)와 게임 빌드에서 확인했습니다. 만들려는 콘텐츠에 맞는 항목을 선택하세요.

## 문서 목록

| 항목 | 주요 내용 |
|---------|--------|
| [Linux에서 ChilloutVR 사용하기](/linux/) | Proton에서 게임을 실행하거나 콘텐츠를 빌드할 때 생기는 문제의 해결 방법을 다룹니다. 동영상 플레이어, yt-dlp 업데이트 이후 재생 오류, VR, CCK 관련 문제가 포함됩니다. |
| [게임 로그](/logs/) | 게임이 `Player.log`를 저장하는 위치, 파일을 여는 방법, 로그에서 확인할 내용과 CCK 빌드 문제를 확인하는 Unity 에디터 로그를 다룹니다. |
| [아바타](/avatars/) | Animator 파라미터, 손동작, 오버라이드 슬롯, OSC 얼굴 추적, 파라미터 스트림, Advanced Avatar Settings 동기화를 다룹니다. |
| [CCK 컴포넌트](/cck/) | 모든 CCK 컴포넌트의 속성, 런타임 동작, 예외적인 상황에서의 동작을 설명합니다. |
| [Lua 스크립팅](/lua/) | MoonSharp Lua 런타임의 전역 항목, 이벤트, 바인딩, 권한, 예제와 변경 기록을 다룹니다. |
| [WASM 스크립팅](/wasm/) | 샌드박스에서 실행되는 WASM 런타임의 API 레퍼런스, 예제, UdonSharp 이식 예제와 검증기를 제공합니다. |

## 출처

문서의 내용은 배포된 CCK 및 WASM CCK 패키지와 현재 게임 빌드를 기준으로 확인합니다. 직접 찾아볼 수 있도록 필요한 문서의 `source:` 필드에는 `ABI.CCK.Components.CVRAvatar (Assembly-CSharp.dll)`처럼 문서에서 다루는 클래스를 적어 둡니다.

이 사이트는 Alpha Blend Interactive와 제휴 관계가 없습니다.
