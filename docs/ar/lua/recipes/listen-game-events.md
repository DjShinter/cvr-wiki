---
title: "الاستماع إلى الأحداث"
description: "نص برمجي يسجّل أحداث الجلسة واللاعبين والأفاتارات، ويتحقّق من اللاعب المحلي قبل التسجيل عند تشغيل نسخ النص على الأفاتارات والعناصر القابلة للاستدعاء."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

يستمع النص البرمجي إلى أحد أحداث اللعبة بتعريف دالة عمومية تحمل اسمه. ويسجّل هذا المثال أحداث الجلسة واللاعبين والأفاتارات، وترد القائمة الكاملة في صفحة [الأحداث](../api/events).

يمكن ربط النص البرمجي بعالم أو عنصر قابل للاستدعاء أو أفاتار. عندما يكون خيار التشغيل في المكوّن مفعّلًا (وهي الحالة الافتراضية)، لا يشغّل النص على الأفاتار أو العنصر القابل للاستدعاء إلا اللاعب الذي يستخدم الأفاتار أو استدعى العنصر. ومع ذلك تبدأ كل دالة بشرط `if` ينهي تنفيذها مبكرًا على عميل أي لاعب آخر، وبذلك يستمر تسجيل كل حدث مرة واحدة حتى عند إلغاء تفعيل الخيار وتشغيل كل عميل نسخته الخاصة من النص.

لاختبار المثال، يُرفع المحتوى ويُحمّل في اللعبة، ثم ينضم أحد الأصدقاء ويبدّل أفاتاره ويغادر، أو يبدّل اللاعب المحلي أفاتاره. يطبع كل حدث سطرًا في وحدة تحكّم Lua في القائمة الرئيسية. يبدأ تشغيل نص العالم قبل انضمام اللاعب إلى الجلسة، لذا يتلقّى حدث `OnPlayerJoined` لكل لاعب موجود فيها مسبقًا، باستدعاء واحد لكل لاعب عند ظهوره بعد الانضمام، ثم لكل لاعب ينضم لاحقًا. أما نص الأفاتار أو العنصر القابل للاستدعاء الذي يبدأ تشغيله بعد تحميل لاعبين بالفعل، مثل نص عنصر يستدعيه اللاعب، فلا يتلقّى إلا أحداث انضمام اللاعبين بعد بدء تشغيله. وللوصول إلى اللاعبين الآخرين تُقرأ `PlayerAPI.RemotePlayers` في `Start`.

التعليقان `--#region` و`--#endregion` اختياريان. وتتعرّف عليهما بعض محرّرات الشيفرة لتحديد مقاطع قابلة للطيّ والتوسيع.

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
