---
title: "Nasłuchiwanie zdarzeń"
description: "Skrypt zapisujący w logu zdarzenia instancji, graczy i avatarów, z zabezpieczeniem przed powielaniem wpisów przez kopie skryptu na avatarach i propach."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Aby nasłuchiwać zdarzenia gry, zdefiniuj funkcję globalną o nazwie tego zdarzenia. Poniższy skrypt zapisuje w logu zdarzenia dotyczące instancji, graczy i avatarów. Pełny wykaz zdarzeń zawiera strona [Zdarzenia](../api/events).

Skrypt może działać w świecie, propie lub avatarze. Przy włączonym przełączniku ograniczającym uruchamianie skryptu do właściciela (ustawienie domyślne) skrypt avatara lub propa wykonuje się tylko u gracza korzystającego z avatara albo gracza, który przywołał prop. Każda funkcja zaczyna się jednak od warunku `if`, który kończy jej działanie na kliencie każdego innego gracza. Dzięki temu skrypt nadal wypisuje każde zdarzenie tylko raz, nawet po wyłączeniu przełącznika, gdy każdy klient uruchamia własną kopię.

Aby przetestować skrypt, prześlij zawartość, wczytaj ją i poproś znajomego o dołączenie do instancji, zmianę avatara i opuszczenie instancji lub samodzielnie zmień avatar. Każde zdarzenie powoduje wypisanie wiersza w konsoli Lua w menu głównym. Skrypt świata uruchamia się przed dołączeniem lokalnego gracza do instancji, więc odbiera `OnPlayerJoined` dla każdego gracza, który już tam jest, po jednym wywołaniu w miarę ich pojawiania się po dołączeniu lokalnego gracza, a następnie dla wszystkich dołączających później. Skrypt avatara lub propa uruchomiony po wczytaniu innych graczy, na przykład skrypt przywołanego propa, odbiera tylko zdarzenia dotyczące graczy, którzy dołączą po jego uruchomieniu. Aby uwzględnić pozostałych graczy, odczytaj `PlayerAPI.RemotePlayers` w `Start`.

Komentarze `--#region` i `--#endregion` są opcjonalne. Niektóre edytory kodu rozpoznają je jako granice bloków, które można zwijać i rozwijać.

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
