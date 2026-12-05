---
title: "게임 이벤트 수신"
description: "인스턴스, 플레이어, 아바타 이벤트를 로그에 기록하고, 아바타나 프롭에서는 착용자나 소환한 플레이어에게만 기록하는 스크립트입니다."
tags: [lua, recipes]
sourceHash: "db39363a1477"
---

게임 이벤트를 받으려면 이벤트와 같은 이름의 전역 함수를 정의하세요. 아래 스크립트는 인스턴스, 플레이어, 아바타 이벤트를 로그에 기록합니다. 전체 이벤트 목록은 [이벤트](../api/events) 페이지에서 확인할 수 있습니다.

스크립트는 월드, 프롭, 아바타에 붙일 수 있습니다. 아바타와 프롭의 스크립트는 해당 콘텐츠를 불러오는 모든 클라이언트에서 실행됩니다. 그래서 각 함수의 첫 `if` 문에서는 로컬 플레이어가 아바타의 착용자나 프롭을 소환한 플레이어인지 확인하고, 해당하지 않으면 함수를 즉시 종료합니다.

`--#region`과 `--#endregion` 주석은 생략해도 됩니다. 일부 코드 에디터에서는 두 주석 사이의 코드를 접고 펼 수 있습니다.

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