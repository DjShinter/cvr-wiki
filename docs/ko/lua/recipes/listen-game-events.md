---
title: "게임 이벤트 수신"
description: "인스턴스, 플레이어, 아바타 이벤트를 로그에 기록하는 스크립트입니다. 아바타에서는 착용자, 프롭에서는 소환한 플레이어의 클라이언트에서만 기록합니다."
tags: [lua, recipes]
sourceHash: "db39363a1477"
---

수신할 게임 이벤트와 이름이 같은 전역 함수를 정의합니다. 아래 스크립트는 이 방식으로 인스턴스, 플레이어, 아바타 이벤트를 받아 로그에 기록하며, 전체 이벤트 목록은 [이벤트](../api/events)에 나와 있습니다.

이 스크립트는 월드, 프롭, 아바타에 연결할 수 있습니다. 아바타나 프롭에 연결하면 해당 콘텐츠를 로드하는 모든 클라이언트에서 실행되므로, 각 이벤트 처리 함수의 첫 `if` 문에서 로컬 플레이어를 확인합니다. 아바타에서는 로컬 플레이어가 착용자가 아닐 때, 프롭에서는 소환한 플레이어가 아닐 때 함수를 즉시 종료합니다.

`--#region`과 `--#endregion`은 일부 코드 에디터에서 접고 펼 수 있는 코드 영역을 표시하는 주석으로, 필요하지 않으면 생략해도 됩니다.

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