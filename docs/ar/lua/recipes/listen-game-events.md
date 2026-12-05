---
title: "الاستماع إلى أحداث اللعبة"
description: "نص برمجي يسجّل أحداث الجلسة واللاعبين والشخصيات الافتراضية، ويتحقّق من النسخة التي يعمل عليها عند ربطه بشخصية افتراضية أو عنصر قابل للاستدعاء."
tags: [lua, recipes]
sourceHash: "db39363a1477"
---

للاستماع إلى حدث في اللعبة، عرّف دالة عمومية تحمل اسم الحدث. يسجّل هذا النص البرمجي أحداث الجلسة واللاعبين والشخصيات الافتراضية. تجد قائمة الأحداث الكاملة في صفحة [الأحداث](../api/events).

يمكنك وضع النص البرمجي على عالم أو عنصر قابل للاستدعاء أو شخصية افتراضية. تعمل نصوص الشخصيات الافتراضية والعناصر القابلة للاستدعاء لدى كل عميل يحمّلها، لذا تبدأ كل دالة بشرط `if` ينهي تنفيذها مبكرًا ما لم تكن أنت من يرتدي الشخصية الافتراضية أو من استدعى العنصر.

التعليقان `--#region` و`--#endregion` اختياريان. تتعرّف عليهما بعض محرّرات الشيفرة كحدود لمقاطع يمكنك طيّها وتوسيعها.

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