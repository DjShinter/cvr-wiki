---
title: "Pelitapahtumien kuuntelu"
description: "Skripti, joka kirjaa instanssin, pelaajien ja avatarien tapahtumat lokiin ja rajaa tapahtumien käsittelyn avatarin ja propin skriptikopioissa."
tags: [lua, recipes]
sourceHash: "a15a9061795c"
---

Määritä pelitapahtumalle samanniminen globaali funktio, jotta skripti voi kuunnella tapahtumaa. Esimerkkiskripti kirjaa instanssin, pelaajien ja avatarien tapahtumat lokiin. Kaikki tapahtumat on lueteltu sivulla [Tapahtumat](../api/events).

Skriptin voi liittää maailmaan, propiin tai avatariin. Kun komponentin suoritusvalinta on käytössä (oletusasetus), avatarin tai propin skripti suoritetaan vain avatarin käyttäjällä tai propin maailmaan tuoneella pelaajalla. Kunkin funktion alussa on silti `if`-ehto, joka päättää funktion heti muiden pelaajien peliasiakkailla. Näin skripti tulostaa kunkin tapahtuman edelleen vain kerran, vaikka suoritusvalinta poistettaisiin käytöstä ja jokainen peliasiakas suorittaisi oman kopionsa.

Testaa skripti lähettämällä sisältö peliin ja lataamalla se. Pyydä ystävää liittymään instanssiin, vaihtamaan avataria ja poistumaan, tai vaihda itse avataria. Jokaisesta tapahtumasta tulee rivi päävalikon Lua-konsoliin. Maailmaskripti käynnistyy ennen kuin paikallinen pelaaja liittyy instanssiin. Siksi se saa tapahtuman `OnPlayerJoined` jokaisesta siellä jo olevasta pelaajasta kerran sitä mukaa, kun nämä ilmestyvät paikallisen pelaajan liityttyä, ja sen jälkeen kaikista myöhemmin liittyvistä pelaajista. Jos avatarin tai propin skripti käynnistyy vasta, kun muita pelaajia on jo ladattu, esimerkiksi kun prop tuodaan maailmaan, se saa tapahtuman vain myöhemmin liittyvistä pelaajista. Lue siis `PlayerAPI.RemotePlayers` funktiossa `Start`, jotta aiemmin liittyneet pelaajat saadaan mukaan.

Kommentit `--#region` ja `--#endregion` ovat valinnaisia. Jotkin koodieditorit tunnistavat niiden rajaamat lohkot, jotka voi supistaa ja laajentaa editorissa.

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
