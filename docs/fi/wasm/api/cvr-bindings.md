---
title: CVR:n isäntäfunktiot
description: CVR:n WASM-moduulin tuonnit (Player, Avatar, AvatarPoint, LocalPlayer, Networking, Portal, Prop, WasmUtils, World, WorldSettings, WorldPermissions ja FileStorage) sekä kunkin tuonnin saatavuus linkittäjissä ja sen käyttöoikeustarkistukset.
tags: [wasm, api, cvr]
source: "WasmScripting.PlayerBindings (Assembly-CSharp.dll)"
sourceHash: "95a35387bbbf"
---

Skriptit käyttävät pelin omia toimintoja `CVR`-tuontimoduulin kautta, oli kyse pelaajista, propeista, verkkoliikenteestä tai tiedostotallennuksesta. Moduulissa on 226 käsin kirjoitettua isäntäfunktiota, esimerkiksi `Player_fn_GetUserId_1`. World-, WorldSettings-, WorldPermissions- ja FileStorage-sidonnat ovat käytettävissä vain maailmaskripteissä, muut sidonnat myös propien ja avatarien skripteissä. Useimmat lukumetodit toimivat ilman `CheckAccess`-tarkistusta, kun taas tilaa muuttavat metodit tarkistavat omistajuuden ja käyttöalueen.

Taulukot kuvaavat CCK:n version 4.0.3-Preview.2-WASM (WASM-moduuli 0.0.86) sidonnat pelin public-scripting-haaran 8.12.2026 päivätyssä buildissa (koontitunnus 27217775, skriptausta tukeva vakaa 2026.4.0-julkaisu). CCK:n moduuli tuo kaikki 226 funktiota nimillä, joilla peli määrittelee ne. Moduuli määrittelee myös 12 `CVRClone_*`-tuontia, joille pelissä ei ole vastinetta. Siksi `CVR.CVRClone`-tyyppiä käyttävä koodi kääntyy, vaikka tyyppi toimii kaikissa skripteissä vain tynkänä (katso [Puuttuvat rajapinnat](not-exposed.md#in-the-module-but-not-callable)).

## Merkintätavat [#conventions]

Kaikki tuonnit kuuluvat `CVR`-moduuliin, ja niiden nimet ovat muotoa `<Type>_fn_<Method>_<n>` tai `<Type>_get_<Property>_<n>` (katso [Rajapintaviite](index.md#import-naming)).

Sarakkeessa ”C#-rajapinta” on skriptin käyttämä jäsen CCK:n `CVR`- ja `WasmScripting`-nimiavaruuksien tynkämäärittelyistä (`Assembly-CSharp.dll`). Omistaja- ja Käyttöalue-sarakkeissa näkyvät maskit, jotka funktio välittää kutsuun `CheckAccess(owner, scope, targetScope)`. Merkintä `none` tarkoittaa, ettei funktio kutsu metodia `CheckAccess`. Jos käyttöaluemaskia verrataan argumenttina annetun kahvan käyttöalueeseen, sarakkeessa näkyy myös argumentin nimi, kuten merkinnässä `Self (target)`.

Otsikon alla kerrotaan, missä linkittäjissä sidonnat ovat käytettävissä. Ilmaus ”kummassakin linkittäjässä” tarkoittaa sekä maailman linkittäjää että propien ja avatarien käyttämää propin linkittäjää. Jos sidonta on vain maailman linkittäjässä, se on käytössä vain maailmaskripteissä, ja propin tai avatarin skriptissä sen tilalla on oletusarvon palauttava tynkä.

Jokainen funktio aiheuttaa `InvalidOperationException`-poikkeuksen, jos sitä kutsutaan muualta kuin Unityn pääsäikeestä.

[Rajapintaviitteessä kuvattu avatareja koskeva rajoitus](index.md#world-linker-versus-prop-linker) pätee kaikkiin taulukoihin. Tässä pelin buildissa avatarin skriptin omistajakonteksti on `None`, joten jokainen omistajamaskin tarkistava kutsu aiheuttaa `WasmAccessDeniedException`-poikkeuksen, vaikka maski olisi `Any`. Avatarin skriptissä toimivat vain ne funktiot, joilla on merkintä `none`.

## Player [#player]

C#-tyyppi `CVR.Player` on käytettävissä kummassakin linkittäjässä.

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

Siirrä paikallista pelaajaa luokan [LocalPlayer.CharacterController](character-controller.md) metodeilla, kuten `TeleportTo` tai `SetPosition`, sillä taulukon `SetOrigin*`-funktiot aiheuttavat poikkeuksen.

## LocalPlayer [#localplayer]

C#-tyyppi `CVR.LocalPlayer` on käytettävissä kummassakin linkittäjässä. Paikallisen pelaajan liikkumista ja fysiikkaa varten on sisäkkäinen luokka `LocalPlayer.CharacterController`, jonka sidonnat on kuvattu sivulla [LocalPlayer.CharacterController](character-controller.md).

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `LocalPlayer_get_PlayerObject_1` | `LocalPlayer.PlayerObject` | none | none | Oman pelaajasi `Player`-kahva |
| `LocalPlayer_fn_GetPlaySpaceScale_1` | `GetPlaySpaceScale()` | none | none | |
| `LocalPlayer_fn_GetPlaySpaceOffset_1` | `GetPlaySpaceOffset()` | none | none | |
| `LocalPlayer_fn_SetHeadHiddenCamera_1` | `SetHeadHiddenCamera(Camera, bool)` | Any | Self (camera) | Piilottaa paikallisen avatarin pään kyseiseltä kameralta. Kameran on kuuluttava omaan sisältöösi |
| `LocalPlayer_fn_Respawn_1` | `Respawn()` | Any | Any | |

Päivitä vanhat skriptit käyttämään liikeohjaimen metodeja. Esimerkiksi `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` ja `IgnoreCollision` ovat poistuneet luokasta `LocalPlayer`, ja niiden vastineet löytyvät luokasta `LocalPlayer.CharacterController`.

## Avatar [#avatar]

C#-tyyppi `CVR.Avatar` on käytettävissä kummassakin linkittäjässä.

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

## AvatarPoint [#avatarpoint]

Kummassakin linkittäjässä on sidonnat C#-tyypille `CVR.AvatarPoint`, jonka metodit `Player.GetViewPoint()` ja `GetVoicePoint()` palauttavat. Yksikään tyypin funktioista ei kutsu metodia `CheckAccess`.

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

Seuraavassa taulukossa ovat CCK:n moduulin määrittelemät metodien allekirjoitukset.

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

Peli muodostaa katselu- ja äänipisteet tyypeillä `ABI_RC.Core.Player.AvatarTracking.PlayerAvatarPoint` ja `AvatarHeadPoint` kokoonpanossa `Assembly-CSharp.dll`. Kun peli lataa avatarin, se luo katselupistettä varten viitteenä käytettävän Transformin pääluun lapseksi. Äänipisteen Transformin peli luo sen luun lapseksi, joka on määritetty avatarin asetuksissa äänipisteen emoluuksi. Peli sijoittaa Transformin avatarin katselu- tai äänipisteeseen ja suuntaa sen vastaamaan avatarin etusuuntaa lepoasennossa. Katselupiste siis liikkuu ja kääntyy pääluun mukana, myös silloin kun pääluu kallistuu ylös tai alas. Käytä pääkameraa ominaisuudesta `Camera.main`, kun tähtäyksen on seurattava tarkasti tähtäinristikon suuntaa (katso [CVR:n kamerat](cvr-camera.md#the-players-view-cameramain)).

Jos avatar ei ole humanoidi tai piste on merkitty piilotetuksi, kaikki lukumetodit käyttävät varapistettä, joka on 1,6 metriä pelaajaobjektin yläpuolella. Pelin nykyisessä buildissa mikään ei aseta piilotuslippua. Varapiste käyttää pelaajaobjektin kiertoa, joten sen etusuunta ei kallistu ylös eikä alas. Sekä viitteenä käytettävän Transformin että varapisteen Transformin peliobjektilla on tunniste `ABI_INTERNAL_OBJECT`. Niiden kahvojen käyttöalue `ExternalContent` sallii tietojen lukemisen ja estää objektien siirtämisen.

## Prop [#prop]

Kummassakin linkittäjässä on sidonnat C#-tyypille `CVR.Prop`, joka toimii `CVRSpawnable`-objektin kääreenä.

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

Myös merkinnällä ”Any (target)” varustettu tarkistus hylkää kahvan, jonka käyttöalue on `None` (prefab-resurssi).

## Portal [#portal]

C#-tyyppi `CVR.Portal` on käytettävissä kummassakin linkittäjässä.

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

## Networking [#networking]

C#-tyyppi `WasmScripting.Networking` on käytettävissä kummassakin linkittäjässä, eikä yksikään sen funktioista kutsu metodia `CheckAccess`. Viestien toimitus ja budjetit on kuvattu sivulla [Verkkoliikenne](../networking.md).

| Tuonti | C#-rajapinta | Huomautukset |
| --- | --- | --- |
| `Networking_fn_SendMessage_1` | `SendMessage(Span<byte>` tai `BufferWriter, short[] playerIds = null, SendType = Unreliable, bool loopback = false)` | Isäntä vastaanottaa argumentit `(msgPtr, msgLen, idsPtr, idsLen, sendType)`. Viestin toimitus takaisin lähettäjälle hoidetaan vierasmoduulissa. Isäntä ei jonota viestejä paikalliselle peliasiakkaalle |
| `Networking_fn_WillMessageBeDropped_1` | `WillMessageBeDropped(int)` | Palauttaa toden, jos jonon koko ylittäisi 262144 tavua tai jos yksikin viesti 15 tavun otsaketietoineen ylittäisi 8128 tavun erärajan |
| `Networking_fn_NetworkCloggedPercentage_1` | `NetworkCloggedPercentage()` | Lähetyspurskeen senhetkinen tavumäärä jaettuna luvulla 32768. Tulosta ei rajata |
| `Networking_fn_GetInstanceOwner_1` | `GetInstanceOwner()` | Paikkamerkki nykyisessä koontiversiossa. Funktio palauttaa raakakahvan `0` hakematta omistajaa. Vierasmoduuli saa `Player`-kääreen, joka ei vastaa todellista pelaajaa, joten `GetInstanceOwner() == LocalPlayer.PlayerObject` on aina epätosi. Käytä sivulla [Verkkorajapinta](../networking.md#authority-patterns) kuvattua tapaa valita pelaaja pienimmän verkkotunnisteen perusteella |
| `Networking_get_Ping_1` | `Ping` | Millisekuntia |
| `Networking_fn_GetServerStartTime_1` | `GetServerStartTime()` | Palauttaa arvon `0` tässä pelin koontiversiossa |
| `Networking_fn_GetServerUptime_1` | `GetServerUptime()` | Nykyinen Unix-aika millisekunteina, josta vähennetään käynnistysaika. Tässä koontiversiossa tulos on siis käytännössä nykyinen Unix-aika |

Saapuvat viestit tulevat vierasmoduulin viennin `CVR_Networking_OnReceiveMessage` kautta. Skriptille vienti näkyy delegaattina `Networking.OnReceiveMessage(Player sender, Span<byte> message)`.

## WasmUtils [#wasmutils]

C#-tyyppi `WasmScripting.WasmUtils` on käytettävissä kummassakin linkittäjässä. Vain CCK:n WASM-moduuli kutsuu sisäisesti funktioita `WasmUtils_fn_IsDestroyed_1`, `WasmUtils_fn_AddWasmBehaviour_1` ja `WasmUtils_fn_CrashVM_1`, joille CCK ei tarjoa julkisia tynkiä `CVR.CCK.Wasm`-nimiavaruudessa. Isännässä näiden funktioiden sidonnat jakautuvat luokkien `WasmScripting.UtilBindings` ja `WasmScripting.WasmUtilsBindings` kesken.

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `WasmUtils_fn_GetScopeContext_1` | `WasmUtils.GetScopeContext(Object)` | none | none | Kahvan käyttöalue isännän näkökulmasta |
| `WasmUtils_fn_GetOwnerContext_1` | `WasmUtils.GetOwnerContext()` | none | none | Tämän virtuaalikoneen omistajakonteksti |
| `WasmUtils_fn_IsDestroyed_1` | ajoympäristö | none | none | Palauttaa toden, jos kääreen viittaama objekti on poistettu. Editorissa `ProxyExtensions.IsDestroyed()` tekee saman tarkistuksen C#:lla |
| `WasmUtils_fn_AddWasmBehaviour_1` | ajoympäristö | Any | Self (GameObject) | Lisää `WasmRuntimeBehaviour`-komponentin ja kutsuu metodia `LateInitialize` käyttäytymiskomponentin tunnisteella |
| `WasmUtils_fn_CrashVM_1` | ajoympäristö | none | none | Merkitsee virtuaalikoneen kaatuneeksi ja aiheuttaa poikkeuksen |

Vierasmoduuli käsittelee `WasmUtils.GetObjectContext()`-kutsun itse, joten metodilla ei ole tuontia isännästä.

## World [#world]

C#-tyyppi `CVR.World` on käytettävissä vain maailman linkittäjässä.

| Tuonti | C#-rajapinta | Huomautukset |
| --- | --- | --- |
| `World_fn_GetCurrentWorld_1` | `World.GetCurrentWorld()` | Aiheuttaa `NotImplementedException`-poikkeuksen tässä pelin koontiversiossa |
| `World_get_Name_1` | `Name` | Aiheuttaa `NotImplementedException`-poikkeuksen |
| `World_get_ContentId_1` | `ContentId` | Aiheuttaa `NotImplementedException`-poikkeuksen |

## WorldSettings [#worldsettings]

Vain maailman linkittäjässä käytettävä C#-tyyppi `CVR.WorldSettings` on kuvattu sivulla [Maailman asetukset](world-settings.md).

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Kutsuu |
| --- | --- | --- | --- | --- |
| `WorldSettings_fn_SetPropVisibility_1` | `SetPropVisibility(bool)` | Any | Any | `SpawnableManager.SetSpawnableVisibility` |
| `WorldSettings_fn_SetPlayerVisibility_1` | `SetPlayerVisibility(bool)` | Any | Any | `CVRPlayerManager.SetRemotePlayerVisibility` |

## WorldPermissions [#worldpermissions]

C#-tyyppi `WasmScripting.WorldPermissions` on käytettävissä vain maailman linkittäjässä, ja sen isäntäsidonta on sekä CCK:ssa että pelissä `WasmScripting.WorldPermissionsBindings`. Käyttöoikeuksien pyytämisestä kerrotaan sivulla [Maailman käyttöoikeudet](../world-permissions.md).

| Tuonti | C#-rajapinta | Omistaja | Käyttöalue | Huomautukset |
| --- | --- | --- | --- | --- |
| `WorldPermissions_fn_Request_1` | `WorldPermissions.Request(WorldPermissions)` | Any | Any | Lukee pyydetyt käyttöoikeudet vierasmoduulin muistista ja voi avata käyttöoikeuskyselyn |

Peli välittää myönnetyt käyttöoikeudet vierasmoduulin viennin `CVR_WorldPermissions_OnWorldPermissionsChanged` kautta, minkä jälkeen skripti voi lukea ne ominaisuudesta `WorldPermissions.CurrentPermissions`.

## FileStorage [#filestorage]

C#-tyyppi `WasmScripting.FileStorage` on käytettävissä vain maailman linkittäjässä. Jokainen funktio tarkistaa käyttöoikeudet maskeilla `(Any, Any)`, minkä jälkeen `FileStorageManager` aiheuttaa poikkeuksen, jos maailmalla ei ole käyttöoikeutta `FileStorageApiAllowed`. Rajapinnan käyttö on kuvattu sivulla [Tiedostotallennustila](../file-storage.md).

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

## CVR-moduulin ulkopuoliset rajapinnat [#not-in-the-cvr-module]

Osa CVR:ään liittyvistä rajapinnoista on tämän tuontimoduulin ulkopuolella. `CVR.CVRInput` lukee tietuerakennetta, jonka isäntä kirjoittaa vierasmoduulin muistiin, joten rajapinta toimii ilman isäntäfunktioita (katso [CVR:n syötteet](cvr-input.md)). CCK määrittelee `CVR.CVRCamera`-tyypille tyngät, mutta tässä buildissa tyypillä ei ole isäntäfunktioita (katso [CVR:n kamerat](cvr-camera.md)). Käsin kirjoitetut sidonnat `Debug.Log*`, `Object.Destroy`, `Object.Instantiate`, `GameObject.GetComponent*` ja `AddComponent` kuuluvat `UnityEngine`-tuontimoduuliin, ja niiden toteutus on `WasmScripting.Bindings.Manual`-nimiavaruudessa kokoonpanossa `Assembly-CSharp.dll` (katso [Rajapinnan sidonnat](bindings-surface.mdx)).

## Lähteet [#source]

| Koodi | Tehtävä |
| --- | --- |
| `WasmScripting`-nimiavaruus kokoonpanossa `Assembly-CSharp.dll` | CCK:n versiot isäntäsidonnoista. |
| CCK:n tyngät `CVR`- ja `WasmScripting`-nimiavaruuksissa (`Assembly-CSharp.dll`) | C#-rajapinta, jota vasten skripti käännetään. |
| `PlayerBindings`, `WasmScripting.LocalPlayerBindings`, `WasmScripting.AvatarBindings`, `WasmScripting.PropBindings`, `WasmScripting.PortalBindings`, `WasmScripting.NetworkingBindings`, `WasmScripting.UtilBindings`, `WasmScripting.WasmUtilsBindings`, `WasmScripting.WorldBindings`, `WasmScripting.WorldSettingsBindings`, `WasmScripting.WorldPermissionsBindings`, `WasmScripting.FileStorageBindings` | Pelin versiot isäntäsidonnoista. |
| `BindingManager` | Määrittää, mitkä ryhmät kukin linkittäjä saa. |
| `WasmNetworkManager` | Verkkoviestien jono ja käyttörajat. |

## Aiheesta lisää [#related]

Linkittäjien työnjako ja käyttöoikeustarkistusten periaatteet on kuvattu [rajapintaviitteessä](index.md). Lisätietoa on sivuilla [LocalPlayer.CharacterController](character-controller.md) ja [Käyttöoikeudet ja pääsynhallinta](../permissions.md).
