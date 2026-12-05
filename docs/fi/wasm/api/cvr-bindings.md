---
title: CVR:n isäntäfunktiot
description: CVR:n WASM-moduulin kaikki tuonnit (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions, FileStorage), niiden saatavuus eri linkittäjissä ja käyttöoikeustarkistukset.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "0faae41ce16c"
---

Kaikki skriptin kutsumat CVR-kohtaiset toiminnot kulkevat `CVR`-tuontimoduulin kautta. Niihin kuuluvat niin pelaajat ja esineet kuin verkkorajapinta ja tiedostotallennustila. Moduulissa on 226 käsin kirjoitettua isäntäfunktiota, kuten `Player_fn_GetUserId_1`. World, WorldSettings, WorldPermissions ja FileStorage on sidottu vain maailman skripteille. Muut sidonnat ovat käytettävissä maailmoissa, esineissä ja avatareissa. Useimmat lukumetodit ohittavat `CheckAccess`-tarkistuksen. Muuttavat metodit tarkistavat omistajan ja käyttöalueen.

Alla olevat taulukot koskevat CCK:n versiota 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86) ja pelin public-scripting-koontiversiota 2026-11-28 (koontitunnus 27001621). CCK:n moduuli tuo jokaisen pelin 226 funktiosta samalla nimellä kuin peli. Se määrittelee myös 12 `CVRClone_*`-tuontia, joille pelissä ei ole määrittelyä. Siksi `CVR.CVRClone` kääntyy, mutta toimii kaikissa skripteissä vain tynkänä (katso [Rajapinnasta puuttuvat jäsenet](not-exposed.md#in-the-module-but-not-callable)).

## Merkintätavat

Kaikki tuonnit ovat `CVR`-moduulissa. Nimet noudattavat muotoa `<Type>_fn_<Method>_<n>` tai `<Type>_get_<Property>_<n>` (katso [Rajapintaviite](index.md#import-naming)).

Taulukon C#-rajapinta-sarakkeessa on jäsen, jota käytät koodissasi. Jäsenet tulevat CCK:n tyngistä `CVR`- ja `WasmScripting`-nimiavaruuksista (`Assembly-CSharp.dll`). Omistaja- ja Käyttöalue-sarakkeissa ovat metodille `CheckAccess(owner, scope, targetScope)` välitettävät maskit. Merkintä `none` tarkoittaa, että funktio ei kutsu metodia `CheckAccess`. Jos käyttöaluemaskia verrataan argumenttina annettuun kahvaan, taulukossa on myös argumentin nimi, kuten merkinnässä `Self (target)`. Kunkin otsikon alla mainitaan, kummassa linkittäjässä sidonnat ovat. Merkintä ”kaikki” kattaa sekä maailmojen linkittäjän että esineiden ja avatarien yhteisen linkittäjän. Merkintä ”maailmat” tarkoittaa, että sidonnat toimivat vain maailman skripteissä. Vain maailmoille sidottu tuonti palauttaa esineen tai avatarin skriptissä oletusarvon.

Jokainen funktio aiheuttaa myös `InvalidOperationException`-poikkeuksen, jos kutsut sitä Unityn pääsäikeen ulkopuolelta.

Pidä mielessä [rajapintaviitteessä](index.md#world-linker-versus-prop-linker) kuvattu avatareja koskeva rajoitus. Tässä pelin koontiversiossa avatarin skriptin omistajakonteksti on `None`. Siksi omistajamaskin tarkistavat kutsut aiheuttavat avatarin skriptissä `WasmAccessDeniedException`-poikkeuksen myös silloin, kun maski on `Any`. Avatarin skriptissä toimivat vain rivit, joilla on merkintä `none`.

## Player

Käytössä kaikissa linkittäjissä. C#-tyyppi on `CVR.Player`.

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `Player_fn_GetAllPlayers_1` | `Player.GetAllPlayers()` | none | none | Sisältää paikallisen pelaajan |
| `Player_fn_GetRemotePlayers_1` | `Player.GetRemotePlayers()` | none | none | |
| `Player_fn_GetUserId_1` | `GetUserId()` | Any | Any | Palauttaa arvon `Guid.Empty`, jos maailma ei ole myöntänyt käyttöoikeutta `AccessUserIdentity` |
| `Player_fn_GetUsername_1` | `GetUsername()` | Any | Any | Toimii maailman käyttöoikeuksista riippumatta |
| `Player_fn_GetNetworkId_1` | `GetNetworkId()` | none | none | `short`-tyyppinen verkkotunniste, jolla osoitat verkkoviestit vastaanottajille |
| `Player_fn_GetGameObject_1` | `GetGameObject()` | none | none | |
| `Player_fn_GetViewPoint_1` | `GetViewPoint()` | none | none | Palauttaa `AvatarPoint`-olion |
| `Player_fn_GetVoicePoint_1` | `GetVoicePoint()` | none | none | Palauttaa `AvatarPoint`-olion |
| `Player_fn_GetInitialHeight_1` | `GetInitialHeight()` | none | none | |
| `Player_fn_GetCurrentHeight_1` | `GetCurrentHeight()` | none | none | |
| `Player_fn_GetGravity_1` | `GetGravity()` | none | none | |
| `Player_fn_SetOriginPosition_1` | `SetOriginPosition(Vector3)` | Any | Any | Aiheuttaa `NotImplementedException`-poikkeuksen |
| `Player_fn_SetOriginRotation_1` | `SetOriginRotation(Quaternion)` | Any | Any | Aiheuttaa `NotImplementedException`-poikkeuksen |
| `Player_fn_GetWornAvatar_1` | `GetWornAvatar()` | none | none | Palauttaa `CVR.Avatar`-olion |
| `Player_fn_GetSpawnedProps_1` | `GetSpawnedProps()` | none | none | Palauttaa `CVR.Prop[]`-taulukon |

Liikuta paikallista pelaajaa [LocalPlayer.CharacterController](character-controller.md)-luokan metodeilla, kuten `TeleportTo` ja `SetPosition`. Yllä luetellut `SetOrigin*`-funktiot aiheuttavat poikkeuksen.

## LocalPlayer

Käytössä kaikissa linkittäjissä. C#-tyyppi on `CVR.LocalPlayer`. Paikallisen pelaajan liikkumista ja fysiikkaa hallitsee sisäkkäinen luokka `LocalPlayer.CharacterController`, josta kerrotaan sivulla [LocalPlayer.CharacterController](character-controller.md).

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Oman pelaajasi `Player`-kahva |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Piilottaa paikallisen avatarin pään kyseiseltä kameralta. Kameran on kuuluttava omaan sisältöösi |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Kun päivität vanhaa skriptiä, huomaa, että `LocalPlayer.SetPosition`-, `SetVelocity`-, `SetRotation`-, `SetImmobilized`- ja `IgnoreCollision`-metodit on poistettu luokasta `LocalPlayer`. Niiden vastineet ovat luokassa `LocalPlayer.CharacterController`.

## Avatar

Käytössä kaikissa linkittäjissä. C#-tyyppi on `CVR.Avatar`.

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `Avatar_fn_GetAllAvatars_1` | `Avatar.GetAllAvatars()` | none | none | |
| `Avatar_fn_GetCurrentAvatar_1` | `Avatar.GetCurrentAvatar()` | none | none | Avatar, jolla tämä skripti toimii. Avatarin ulkopuolella arvo on `null` |
| `Avatar_fn_GetWearer_1` | `GetWearer()` | none | none | |
| `Avatar_fn_GetName_1` | `GetName()` | none | none | |
| `Avatar_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Avatar_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Avatar_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Avatar_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any | Maailman tai esineen skripti voi tehdä asetuksen mille tahansa avatarille ilman käyttöaluerajoitusta |
| `Avatar_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Avatar_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any | |

## AvatarPoint

Käytössä kaikissa linkittäjissä. C#-tyyppi `CVR.AvatarPoint` on metodien `Player.GetViewPoint()` ja `GetVoicePoint()` palautustyyppi. Nämä funktiot toimivat ilman `CheckAccess`-tarkistusta.

| Tuonti | C#-rajapinta |
| --- | --- |
| `AvatarPoint_fn_GetPointTransform_1` | `GetPointTransform()` |
| `AvatarPoint_fn_GetPointPosition_1` | `GetPointPosition()` (maailmakoordinaatistossa) |
| `AvatarPoint_fn_GetLocalPointPosition_1` | `GetLocalPointPosition()` |
| `AvatarPoint_fn_GetRelativePointPosition_1` | `GetRelativePointPosition()` |
| `AvatarPoint_fn_GetPointRotation_1` | `GetPointRotation()` (maailmakoordinaatistossa) |
| `AvatarPoint_fn_GetLocalPointRotation_1` | `GetLocalPointRotation()` |
| `AvatarPoint_fn_GetRelativePointRotation_1` | `GetRelativePointRotation()` |
| `AvatarPoint_fn_GetPointForward_1` | `GetPointForward()` |
| `AvatarPoint_fn_GetPointRight_1` | `GetPointRight()` |
| `AvatarPoint_fn_GetPointUp_1` | `GetPointUp()` |

Alla ovat allekirjoitukset sellaisina kuin CCK:n moduuli ne määrittelee.

| C#-rajapinta | Palautusarvo | Mitä peli palauttaa |
| --- | --- | --- |
| `Transform GetPointTransform()` | `Transform` | Viitteenä käytettävä Transform tai `null`, jos avatarilla ei ole sellaista (katso alta) |
| `Vector3 GetPointPosition()` | Sijainti maailmakoordinaatistossa | Viitteenä käytettävän Transformin sijainti tai varapisteen sijainti |
| `Vector3 GetLocalPointPosition()` | Sijainti paikallisessa koordinaatistossa | Suhteessa pääluuhun (katselupiste) tai äänipisteen emoluuhun |
| `Vector3 GetRelativePointPosition()` | `Vector3` | Pisteen sijainti, josta on vähennetty avatarin juuriobjektin sijainti |
| `Quaternion GetPointRotation()` | Kierto maailmakoordinaatistossa | |
| `Quaternion GetLocalPointRotation()` | Kierto paikallisessa koordinaatistossa | |
| `Quaternion GetRelativePointRotation()` | `Quaternion` | Pisteen kierto suhteessa avatarin juuriobjektin kiertoon |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Suunnat maailmakoordinaatistossa | Viitteenä käytettävän Transformin akselit tai varapisteen akselit |

Pisteet muodostavat `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` ja `AvatarHeadPoint` kokoonpanossa `Assembly-CSharp.dll`. Kun avatar latautuu, peli luo katselupistettä varten viitteenä käytettävän Transformin pääluun lapseksi. Äänipisteessä käytetään avatarin asetuksissa äänipisteen emoluuksi valittua luuta. Transform sijoitetaan avatarin katselu- tai äänipisteeseen ja kierretään niin, että sen etusuunta vastaa avatarin etusuuntaa lepoasennossa. Katselupiste liikkuu ja kääntyy siis pääluun mukana. Myös pään kallistus ylös ja alas välittyy siltä osin kuin pääluu kallistuu. Käytä tarkkaan tähtäinristikon mukaiseen tähtäykseen kameran suuntaa ominaisuudesta `Camera.main` (katso [CVR:n kamerat](cvr-camera.md#the-players-view-cameramain)).

Jos avatar ei ole humanoidi tai piste on merkitty piilotetuksi, jokainen lukumetodi käyttää varapistettä 1,6 metriä pelaajaobjektin yläpuolella. Nykyisessä koontiversiossa mikään ei aseta piilotuslippua. Varapisteen kierto on sama kuin pelaajaobjektin, joten etusuunta ei kallistu ylös tai alas. Viitteenä käytettävä Transform ja varapisteen Transform ovat peliobjekteja, joilla on tunniste `ABI_INTERNAL_OBJECT`. Niiden kahvojen käyttöalue on `ExternalContent`, joten voit lukea niiden tietoja, mutta et voi siirtää niitä.

## Prop

Käytössä kaikissa linkittäjissä. C#-tyyppi `CVR.Prop` on tyypin `CVRSpawnable` kääre.

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `Prop_fn_GetAllProps_1` | `Prop.GetAllProps()` | none | none | |
| `Prop_fn_GetCurrentProp_1` | `Prop.GetCurrentProp()` | none | none | Esine, jossa tämä skripti toimii. Esineen ulkopuolella arvo on `null` |
| `Prop_fn_GetSpawner_1` | `GetSpawner()` | none | none | |
| `Prop_fn_GetName_1` | `GetName()` | none | none | |
| `Prop_fn_GetContentId_1` | `GetContentId()` | none | none | |
| `Prop_fn_GetRootObject_1` | `GetRootObject()` | none | none | |
| `Prop_fn_GetRootTransform_1` | `GetRootTransform()` | none | none | |
| `Prop_fn_Destroy_1` | `Destroy()` | Self | Any (target) | Kutsuu metodia `CVRSpawnable.Delete()`. Toimii maailman skripteissä sekä esineen skriptissä sen maailmaan tuoneen pelaajan peliasiakkaalla |
| `Prop_fn_SetCollisionExcludeLayers_1` | `SetCollisionExcludeLayers(LayerMask)` | Any | Any (target) | |
| `Prop_fn_GetCollisionExcludeLayers_1` | `GetCollisionExcludeLayers()` | none | none | |
| `Prop_fn_ResetCollisionExcludeLayers_1` | `ResetCollisionExcludeLayers()` | Any | Any (target) | |

Merkintä ”Any (target)” ei kata kahvaa, jonka käyttöalue on `None` (prefab-resurssi).

## Portal

Käytössä kaikissa linkittäjissä. C#-tyyppi on `CVR.Portal`.

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `Portal_fn_GetPosition_1` | `GetPosition()` | none | none | |
| `Portal_fn_GetRotation_1` | `GetRotation()` | none | none | |
| `Portal_fn_SetPosition_1` | `SetPosition(Vector3)` | Any | Any (target) | Kutsu ohitetaan, jos portaali ei enää kelpaa kohteeksi |
| `Portal_fn_SetRotation_1` | `SetRotation(Quaternion)` | Any | Any (target) | |
| `Portal_fn_IsAnchored_1` | `IsAnchored()` | none | none | |
| `Portal_get_Spawner_1` | `Spawner` | none | none | |
| `Portal_get_RootObject_1` | `RootObject` | none | none | |
| `Portal_get_RootTransform_1` | `RootTransform` | none | none | |

## Networking

Käytössä kaikissa linkittäjissä. C#-tyyppi on `WasmScripting.Networking`. Nämä funktiot toimivat ilman `CheckAccess`-tarkistusta. Viestien kulku ja käyttörajat on kuvattu sivulla [Verkkorajapinta](../networking.md).

| Tuonti | C#-rajapinta | Huomautukset |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` tai `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Isäntä vastaanottaa argumentit `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Viestin toimitus takaisin lähettäjälle hoidetaan vierasmoduulissa. Isäntä ei jonota viestejä paikalliselle peliasiakkaalle |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Palauttaa toden, jos jonon koko ylittäisi 262144 tavua tai jos yksikin viesti 15 tavun otsaketietoineen ylittäisi 8128 tavun erärajan |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Lähetyspurskeen senhetkinen tavumäärä jaettuna luvulla 32768. Tulosta ei rajata |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Paikkamerkki nykyisessä koontiversiossa. Funktio palauttaa raakakahvan `0` hakematta omistajaa. Vierasmoduuli saa `Player`-kääreen, joka ei vastaa todellista pelaajaa, joten `GetInstanceOwner() == LocalPlayer.PlayerObject` on aina epätosi. Käytä sivulla [Verkkorajapinta](../networking.md#authority-patterns) kuvattua tapaa valita pelaaja pienimmän verkkotunnisteen perusteella |
| `Networking_get_Ping_1` | `Ping` | Millisekuntia |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Palauttaa arvon `0` tässä pelin koontiversiossa |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Nykyinen Unix-aika millisekunteina, josta vähennetään käynnistysaika. Tässä koontiversiossa tulos on siis käytännössä nykyinen Unix-aika |

Saapuvat viestit välitetään vierasmoduulin viennin `CVR_Networking_OnReceiveMessage` kautta. Skriptissäsi se näkyy delegaattina `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils

Käytössä kaikissa linkittäjissä. C#-tyyppi on `WasmScripting.WasmUtils`. Funktioilla `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` ja `WasmUtils_fn_CrashVM_1` ei ole julkista CCK-tynkää `CVR.CCK.Wasm`-nimiavaruudessa. Vain CCK:n WASM-moduuli kutsuu niitä. Isännässä funktiot jakautuvat luokkiin `WasmScripting.UtilBindings` ja `WasmScripting.WasmUtilsBindings`.

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Kahvan käyttöalue isännän näkökulmasta |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Tämän virtuaalikoneen omistajakonteksti |
| `WasmUtils_fn_IsDestroyed_1` | ajoympäristö | none | none | Palauttaa toden, jos kääreen viittaama objekti on poistettu. Editorissa `ProxyExtensions.IsDestroyed()` tekee saman tarkistuksen C#:lla |
| `WasmUtils_fn_AddWasmBehaviour_1` | ajoympäristö | Any | Self (GameObject) | Lisää `WasmRuntimeBehaviour`-komponentin ja kutsuu metodia `LateInitialize` käyttäytymiskomponentin tunnisteella |
| `WasmUtils_fn_CrashVM_1` | ajoympäristö | none | none | Merkitsee virtuaalikoneen kaatuneeksi ja aiheuttaa poikkeuksen |

`WasmUtils.GetObjectContext()` ei tarvitse isäntätuontia, koska vierasmoduuli vastaa kutsuun itse.

## World

Käytössä vain maailmojen linkittäjässä. C#-tyyppi on `CVR.World`.

| Tuonti | C#-rajapinta | Huomautukset |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Aiheuttaa `NotImplementedException`-poikkeuksen tässä pelin koontiversiossa |
| `World_get_Name_1` | `Name` | Aiheuttaa `NotImplementedException`-poikkeuksen |
| `World_get_ContentId_1` | `ContentId` | Aiheuttaa `NotImplementedException`-poikkeuksen |

## WorldSettings

Käytössä vain maailmojen linkittäjässä. C#-tyyppi on `CVR.WorldSettings`. Katso [Maailman asetukset](world-settings.md).

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Kutsuu |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions

Käytössä vain maailmojen linkittäjässä. C#-tyyppi on `WasmScripting.WorldPermissions`. Isäntäsidonta on sekä CCK:ssa että pelissä `WasmScripting.WorldPermissionsBindings`. Katso [Maailman käyttöoikeudet](../world-permissions.md).

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lukee pyydetyt käyttöoikeudet vierasmoduulin muistista ja voi avata käyttöoikeuskyselyn |

Myönnetyt käyttöoikeudet palaavat vierasmoduulin viennin `CVR_WorldPermissions_OnWorldPermissionsChanged` kautta. Voit lukea ne ominaisuudesta `WorldPermissions.CurrentPermissions`.

## FileStorage

Käytössä vain maailmojen linkittäjässä. C#-tyyppi on `WasmScripting.FileStorage`. Jokainen funktio tarkistaa maskit `(Any, Any)`. Sen jälkeen `FileStorageManager` aiheuttaa poikkeuksen, jos maailmalla ei ole käyttöoikeutta `FileStorageApiAllowed`. Katso [Tiedostotallennustila](../file-storage.md).

| Tuonti | C#-rajapinta |
| --- | --- |
| `FileStorage_fn_ReadFile_1` | `ReadFile(string)` |
| `FileStorage_fn_ReadFile_2` | `ReadFile(string, int offset, int length)` |
| `FileStorage_fn_WriteFile_1` | `WriteFile(string, Span<byte>)` |
| `FileStorage_fn_WriteFile_2` | `WriteFile(string, Span<byte>, int offset)` |
| `FileStorage_fn_DeleteFile_1` | `DeleteFile(string)` |
| `FileStorage_fn_RenameFile_1` | `RenameFile(string, string)` |
| `FileStorage_fn_FileExists_1` | `FileExists(string)` |
| `FileStorage_fn_GetFiles_1` | `GetFiles()` |
| `FileStorage_fn_GetFileSize_1` | `GetFileSize(string)` |
| `FileStorage_fn_GetTotalSize_1` | `GetTotalSize()` |
| `FileStorage_fn_GetTotalCapacity_1` | `GetTotalCapacity()` |

## CVR-moduulin ulkopuoliset rajapinnat

Jotkin CVR:ään liittyvät rajapinnat ovat tämän moduulin ulkopuolella. `CVR.CVRInput` lukee tietuerakenteen, jonka isäntä kirjoittaa vierasmoduulin muistiin. Sillä ei siksi ole isäntäfunktioita (katso [CVR:n syötteet](cvr-input.md)). `CVR.CVRCamera`-tyypillä on CCK:ssa tyngät. Tässä koontiversiossa sille ei ole isäntäfunktioita (katso [CVR:n kamerat](cvr-camera.md)). `Debug.Log*`, `Object.Destroy`, `Object.Instantiate` sekä `GameObject.GetComponent*` ja `AddComponent` ovat `UnityEngine`-tuontimoduulin käsin kirjoitettuja sidontoja. Ne on toteutettu `WasmScripting.Bindings.Manual`-nimiavaruudessa kokoonpanossa `Assembly-CSharp.dll` (katso [Rajapinnan sidonnat](bindings-surface.mdx)).

## Lähde

| Koodi | Tehtävä |
| --- | --- |
| `WasmScripting`-nimiavaruus kokoonpanossa `Assembly-CSharp.dll` | CCK:n versiot isäntäsidonnoista. |
| CCK:n tyngät `CVR`- ja `WasmScripting`-nimiavaruuksissa (`Assembly-CSharp.dll`) | C#-rajapinta, jota vasten skripti käännetään. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Pelin versiot isäntäsidonnoista. |
| `BindingManager` | Määrittää, mitkä ryhmät kukin linkittäjä saa. |
| `WasmNetworkManager` | Verkkoviestien jono ja käyttörajat. |

## Katso myös

[Rajapintaviite](index.md) kuvaa linkittäjien työnjaon ja käyttöoikeustarkistukset. Katso myös [LocalPlayer.CharacterController](character-controller.md) ja [Käyttöoikeudet](../permissions.md).
