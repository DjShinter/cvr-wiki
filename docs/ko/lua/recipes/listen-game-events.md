---
title: "게임 이벤트 수신"
description: "인스턴스, 플레이어, 아바타의 게임 이벤트를 로그에 기록하며 아바타와 프롭의 스크립트 사본에서 중복 출력을 막는 예제입니다."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

게임 이벤트를 수신하려면 이벤트와 이름이 같은 전역 함수를 정의합니다. 이 스크립트는 인스턴스, 플레이어, 아바타 이벤트를 로그에 기록합니다. 전체 이벤트 목록은 [이벤트](../api/events) 문서에 나와 있습니다.

스크립트는 월드, 프롭 또는 아바타에 연결할 수 있습니다. 컴포넌트의 실행 토글이 켜져 있는 기본 상태에서는 아바타와 프롭의 스크립트가 각각 착용자와 소환한 플레이어에게만 실행됩니다. 각 함수의 시작 부분에는 다른 플레이어의 클라이언트에서 함수를 즉시 종료하는 `if` 조건문을 두었습니다. 따라서 토글을 끄고 모든 클라이언트가 각자의 스크립트 사본을 실행하더라도 각 이벤트를 한 번씩만 출력합니다.

테스트하려면 콘텐츠를 업로드하고 로드한 뒤 친구가 인스턴스에 참가해 아바타를 바꾸고 나가도록 하거나, 직접 아바타를 변경합니다. 이벤트가 발생할 때마다 메인 메뉴의 Lua 콘솔에 로그가 한 줄씩 출력됩니다. 월드 스크립트는 로컬 플레이어가 인스턴스에 참가하기 전에 시작됩니다. 따라서 이미 인스턴스에 있던 플레이어가 참가 후 로드될 때 각각 한 번씩 `OnPlayerJoined`를 받고 이후 새로 들어오는 플레이어에 대해서도 이벤트를 받습니다. 프롭을 소환하는 경우처럼 플레이어가 이미 로드된 상태에서 아바타나 프롭 스크립트가 시작되면 그 이후에 참가한 플레이어의 이벤트만 받습니다. 먼저 참가한 플레이어는 `Start`에서 `PlayerAPI.RemotePlayers`를 읽어 확인합니다.

`--#region`과 `--#endregion` 주석은 생략해도 됩니다. 일부 코드 에디터에서는 이 주석을 접고 펼 수 있는 코드 영역의 표시로 인식합니다.

```lua

function Start()
    print("Starting the Listening to Events example script")
end

--#region Instances Events

function OnInstanceConnected()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Connected to an instance.")
end

function OnInstanceDisconnected()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Disconnected to an instance.")
end

function OnInstanceConnectionLost()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Lost Connection to an instance.")
end

function OnInstanceConnectionRecovered()
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("We have Recovered Connection to an instance.")
end

--#endregion

--#region Player Events

function OnPlayerJoined(remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("A remote player has joined instance: " .. remotePlayer.Username)
end

function OnPlayerLeft(remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("A remote player has left the Instance: " .. remotePlayer.Username)
end

--#endregion

--#region Avatar Events

function OnLocalPlayerAvatarLoaded(avatar, localPlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The local player " .. localPlayer.Username .. " has Loaded INTO the avatar with the ID: " .. avatar.AvatarID)
end

function OnLocalPlayerAvatarClear(avatar, localPlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The local player " .. localPlayer.Username .. " has Cleared OUT of the avatar with the ID: " .. avatar.AvatarID)
end

function OnRemotePlayerAvatarLoaded(avatar, remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The remote player " .. remotePlayer.Username .. " has Loaded INTO the avatar with the ID: " .. avatar.AvatarID)
end

function OnRemotePlayerAvatarClear(avatar, remotePlayer)
    if (RunningInProp and not IsSpawnedByMe) or (RunningInAvatar and not IsWornByMe) then return end
    print("The remote player " .. remotePlayer.Username .. " has Cleared OUT of the avatar with the ID: " .. avatar.AvatarID)
end

--#endregion

```
