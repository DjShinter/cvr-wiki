---
title: API ng CVR
description: "WASM API ng ChilloutVR ayon sa type (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage atbp.), mga signature at kung saan gumagana."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "3dac43cd83bc"
---

Ginagamit ng mga script ang mga type na ito ng ChilloutVR upang maghanap ng mga manlalaro, prop, avatar at portal, igalaw ang lokal na manlalaro, magpadala ng mensahe sa network at mag-save ng mga file. Nakalista ang C# signature ng bawat member, ang ibinabalik o ginagawa nito, ang mga uri ng content kung saan ito gumagana at ang mga detalyeng kailangan sa pagtawag dito.

Saklaw ng mga talahanayan ang CCK 4.0.3-Preview.2-WASM (CCK WASM module 0.0.86) na tumatakbo sa public-scripting 2026-12-31 (build 27800895) ng laro.

## Pagbasa sa mga talahanayan [#reading-the-tables]

Ipinapakita ng kolum na "Gumagana sa" kung saan may epekto ang tawag. Ang "lahat" ay tumutukoy sa mga script ng world, prop at avatar. Ang "world, prop" ay nangangahulugang may pagsusuri ng access ang member. Gumagana ito sa mga world at prop at naglalabas ng exception sa mga script ng avatar dahil walang may-ari ang mga script ng avatar sa kasalukuyang build ng laro, at kailangan ng may-ari sa bawat pagsusuri (tingnan ang [Sariling content](index.md#your-own-content)). Ang "world" ay nangangahulugang para lamang sa mga script ng world. Nako-compile pa rin ang ganoong tawag sa isang prop o avatar, pero wala itong ginagawa at nagbabalik ito ng default na value.

Sa sariling client lamang may epekto ang tawag. Walang ipinapadala sa ibang manlalaro maliban kung nakasaad sa hanay. Gayunman, tumatakbo ang mga script ng world sa bawat client sa instance, at ang mga script ng prop sa bawat client na pumapayag na patakbuhin ang mga ito. Kaya ang isang linya ng code na may epekto sa lokal na manlalaro (respawn, teleport, bilis) ay may epekto sa lahat ng manlalarong pinatatakbo iyon ng client. Kung isang manlalaro lamang ang dapat maapektuhan, magsuri muna, halimbawa gamit ang `player == LocalPlayer.PlayerObject` sa isang trigger event, o `WasmUtils.GetOwnerContext()` sa isang prop.

Ang `Player`, `Prop`, `Avatar` at iba pang object ay mga reference sa mga object ng laro. Magkapareho sa paghahambing gamit ang `==` ang dalawang reference sa iisang manlalaro, at katumbas ng `null` ang reference sa isang object na wala na (manlalarong umalis o prop na binura). Natatanggap ng script ang mga error bilang mga exception na may kasamang mensahe ng laro. Tingnan ang [Mga tawag na hindi gumagana sa kasalukuyang context](index.md#when-a-call-does-not-work-where-you-are).

Ilagay ang `using CVR;` at `using WasmScripting;` sa itaas ng mga script. Ang `Networking` at `SendType` ay nasa `WasmScripting` kapag kino-compile ng Unity ang script at nasa `CVR` naman kapag bina-build ito ng CCK. Kaya papalya ang paggamit ng fully qualified na pangalan sa isa sa dalawang sitwasyon.

## Player [#player]

Ang `CVR.Player` ay kumakatawan sa isang manlalaro sa instance, lokal man o remote.

| Member | Ibinabalik o ginagawa | Gumagana sa | Mga detalye |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Lahat ng manlalaro sa instance | lahat | Nauuna ang mga remote na manlalaro at nasa huli ang lokal na manlalaro |
| `static Player[] GetRemotePlayers()` | Lahat maliban sa lokal na manlalaro | lahat | |
| `string GetUserId()` | User ID ng manlalaro | world, prop | `00000000-0000-0000-0000-000000000000` maliban kung ipinagkaloob ng manlalaro ang `AccessUserIdentity` sa kasalukuyang world, tingnan sa ibaba |
| `string GetUsername()` | Display name ng manlalaro | world, prop | Hindi nangangailangan ng pahintulot |
| `short GetNetworkId()` | ID na ginagamit bilang destinasyon ng mga mensahe sa network | lahat | Ipadala ang ID na ito sa halip na ang object na `Player` upang malaman ng ibang client kung sinong manlalaro ang tinutukoy |
| `GameObject GetGameObject()` | Root object ng manlalaro | lahat | Read-only dahil nasa labas ito ng sariling content ng script |
| `AvatarPoint GetViewPoint()` | Point sa mata ng avatar | lahat | Tingnan ang [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Point kung saan nanggagaling ang boses ng manlalaro | lahat | Nasa ulo, isang kamay o balakang, ayon sa voice parent ng avatar |
| `float GetInitialHeight()` | Taas ng mata ng avatar noong i-upload ito, sa metro | lahat | 1.8 para sa remote na manlalarong hindi pa naka-load ang avatar |
| `float GetCurrentHeight()` | Kasalukuyang taas ng mata mula sa mga paa ng manlalaro, sa metro | lahat | Nagbabago kapag nagka-crouch, dumadapa o nagbabago ang scale ng avatar |
| `Vector3 GetGravity()` | Gravity na nakaaapekto sa manlalaro | lahat | Kasama ang epekto ng mga gravity zone |
| `Avatar GetWornAvatar()` | Avatar ng manlalaro | lahat | `null` habang hindi naka-load ang avatar ng manlalaro sa lokal na client: nagda-download o pinoproseso pa, naghihintay sa gumagamit nito, naka-block o sapilitang pinalitan ng Lookalike dahil sa mga filter o self moderation, nabigong mag-load, o inalis sa memory matapos manatiling nakatago dahil sa distansiya o sa limitasyon sa bilang ng nakikitang avatar sa loob ng 60 segundo (ang default). Pansamantalang makikita ang Lookalike nito, ang fallback na pigura o, para sa generic na avatar, ang generic na pamalit. Para sa lokal na manlalaro, `null` habang naglo-load ang sariling avatar, matapos itong mabigong mag-load o ma-block, at habang naka-preview ang sariling Lookalike. Bago ang 2026.6.0, ibinabalik ang fallback na avatar ng laro kapag na-block o nabigong mag-load ang avatar |
| `Prop[] GetSpawnedProps()` | Mga prop na ini-spawn ng lokal na manlalaro | lahat | Laging ibinabalik ang mga prop ng lokal na manlalaro, sinumang manlalaro ang pinagmulan ng tawag. `null` ang entry habang naglo-load pa ang prop |
| `void SetOriginPosition(Vector3 targetPos)` | Walang ibinabalik | world, prop | Wala pang implementasyon sa kasalukuyang build ng laro. Naglalabas ng exception ang tawag at natatanggap ng script ang `WasmRemoteException` na may mensaheng "The method or operation is not implemented." Gamitin ang `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Walang ibinabalik | world, prop | Wala pang implementasyon sa kasalukuyang build ng laro. Naglalabas ng exception ang tawag at natatanggap ng script ang `WasmRemoteException` na may mensaheng "The method or operation is not implemented." Gamitin ang `LocalPlayer.CharacterController.SetRotation` |

Sinusunod ng `GetUserId()` ang pinili ng manlalaro para sa world na kinaroroonan niya, kahit sa mga script ng prop. Sa loob ng `OnWorldPermissionsChanged` na tatakbo pagkakatanggap mismo ng manlalaro sa prompt, ibinabalik pa rin ang walang laman na ID dahil inilalapat lamang ng laro ang bagong pinili matapos nitong tawagin ang mga script. Basahin ito kalaunan, halimbawa sa susunod na `Update`. Tingnan ang [Mga pahintulot sa world](../world-permissions.md).

## LocalPlayer [#localplayer]

Ang `CVR.LocalPlayer` ay static na class para sa manlalaro sa computer na ito. Nasa `LocalPlayer.CharacterController` ang mga kontrol sa paggalaw at physics, na may sariling pahina: [LocalPlayer.CharacterController](character-controller.md).

| Member | Ibinabalik o ginagawa | Gumagana sa | Mga detalye |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Lokal na manlalaro bilang `Player` | lahat | Ihambing gamit ang `==` upang matukoy ang lokal na manlalaro sa mga event at listahan |
| `static float GetPlaySpaceScale()` | Taas ng avatar ng lokal na manlalaro na hinati sa aktuwal na taas ng manlalaro sa VR, o sa 1.6 m sa desktop | lahat | |
| `static Vector3 GetPlaySpaceOffset()` | Sa VR, layo ng headset mula sa gitna ng playspace, ayon sa posisyon sa sahig | lahat | `Vector3.zero` sa desktop |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Itinatago ang ulo ng avatar ng lokal na manlalaro sa nire-render ng `camera` | world, prop | Kailangang nasa sariling content ng script ang camera. Ipasa ang `false` upang muling ipakita ang ulo |
| `static void Respawn()` | Dinadala ang lokal na manlalaro sa isa sa mga spawn point ng world | world, prop | Sinusunod ang spawn rule at spawn radius ng world, pinatatayo ang manlalaro mula sa upuan, pinananatiling bukas ang mga menu na nakabukas na at tini-trigger ang `OnPlayerRespawned` |

May epekto ang `Respawn()` at bawat setter ng `CharacterController` sa lokal na manlalaro sa bawat client na nagpapatakbo ng linya ng code. Sa isang prop, saklaw nito ang bawat manlalarong pinatatakbo ng client ang script ng prop (bilang default, ang nag-spawn at ang mga kaibigan niya), kaya magre-respawn silang lahat kung tatawag ang prop sa `LocalPlayer.Respawn()` sa `Start`. Sa mga lumang script na tumatawag sa `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` o `IgnoreCollision`, kailangang gamitin ang mga katumbas na member sa `LocalPlayer.CharacterController`.

## Avatar [#avatar]

Ang `CVR.Avatar` ay kumakatawan sa isang avatar na naka-load sa instance. May class ding `Avatar` ang Unity, kaya sa script na parehong may `using CVR;` at `using UnityEngine;`, isulat ang `CVR.Avatar` upang maiwasan ang error na CS0104 sa pag-build.

| Member | Ibinabalik o ginagawa | Gumagana sa | Mga detalye |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Lahat ng naka-load na avatar, kasama ang avatar ng lokal na manlalaro | lahat | |
| `static Avatar GetCurrentAvatar()` | Sa script ng avatar, ang avatar kung saan ito tumatakbo | lahat | `null` sa mga script ng world at prop |
| `Player GetWearer()` | Manlalarong gumagamit ng avatar | lahat | `null` kung walang gumagamit nito |
| `string GetName()` | Pangalan ng avatar noong i-publish ito | lahat | |
| `string GetContentId()` | Content ID ng avatar | lahat | |
| `GameObject GetRootObject()` | Root object ng avatar | lahat | Read-only |
| `Transform GetRootTransform()` | Root transform ng avatar | lahat | Read-only |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Hindi pinapansin ng bawat collider ng avatar ang mga tinukoy na layer sa mga collision | world, prop | Para sa anumang avatar, sa client na ito lamang. Pinapalitan ang sariling exclude layers ng bawat collider, kasama ang mga inactive na collider |
| `LayerMask GetCollisionExcludeLayers()` | Huling mask na itinakda gamit ang API na ito | lahat | `0` hangga't walang nagtatakda rito. Hindi nito binabasa ang mga collider |
| `void ResetCollisionExcludeLayers()` | Inaalis ang exclude layers sa bawat collider ng avatar | world, prop | Inaalis ang lahat ng layer sa mask at hindi ibinabalik ang mga value noong i-upload ang avatar |

## AvatarPoint [#avatarpoint]

Ang `CVR.AvatarPoint` ay point sa avatar ng manlalaro na sinusubaybayan ang paggalaw. Nakukuha ito mula sa `Player.GetViewPoint()` o `Player.GetVoicePoint()`. Walang pagsusuri ng access ang mga member na ito, kaya gumagana ang lahat sa mga script ng world, prop at avatar.

| Member | Ibinabalik |
| --- | --- |
| `Transform GetPointTransform()` | Transform ng point sa avatar, o `null` habang walang naka-load na avatar (tingnan sa ibaba) |
| `Vector3 GetPointPosition()` | Posisyon sa world space |
| `Vector3 GetLocalPointPosition()` | Posisyon relative sa object kung saan nakakabit ang point (bone sa ulo para sa viewpoint, voice parent bone para sa voice point, root ng avatar para sa hindi humanoid na avatar) |
| `Vector3 GetRelativePointPosition()` | Posisyon sa world space na binawasan ng posisyon ng root ng avatar (ng object ng manlalaro habang walang naka-load na avatar), nang walang pag-ikot |
| `Quaternion GetPointRotation()` | Rotation sa world space |
| `Quaternion GetLocalPointRotation()` | Rotation relative sa object kung saan nakakabit ang point |
| `Quaternion GetRelativePointRotation()` | Rotation relative sa rotation ng root ng avatar (ng object ng manlalaro habang walang naka-load na avatar) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Mga axis ng point sa world space |

Kapag nag-load ang avatar, inilalagay ng laro ang viewpoint sa bone sa ulo ng avatar, sa view position nito, at iniikot ito upang tumugma ang forward nito sa forward ng avatar sa rest pose. Nakakabit naman ang voice point sa bone na tinukoy ng voice parent ng avatar, sa voice position. Parehong sumusunod sa kani-kanilang bone ang mga point, kaya sumusunod ang viewpoint sa pagtingala at pagyuko ayon sa pitch ng bone sa ulo ng avatar. Hiwalay ang viewpoint sa camera. Para sa pagtutok na kailangang tumugma sa crosshair sa desktop, gamitin ang `Camera.main` (tingnan ang [Mga camera ng CVR](cvr-camera.md#the-players-view-cameramain)).

Walang bone sa ulo sa hindi humanoid na avatar, kaya ikinakabit ng laro ang parehong point sa root object ng avatar, sa view position at voice position nito. Nagbabalik pa rin ng transform ang `GetPointTransform()`, pero umiikot lamang ang point kasabay ng root ng avatar, kaya walang pitch ang forward vector nito.

Habang ipinapakita ng lokal na client ang remote na manlalaro bilang [Lookalike](/avatars/lookalikes) nito o fallback na pigura (naglo-load ang avatar, nakatago dahil sa distansiya, naka-block o nabigong mag-load), binabasa ng bawat getter maliban sa `GetPointTransform()` ang viewpoint o voice point ng pamalit na iyon, na sumusunod sa ulo nito. Kaya relative sa ulo ng pamalit ang mga lokal na value. Patuloy na ibinabalik ng `GetPointTransform()` ang point ng mismong avatar habang naka-load pa ang nakatagong avatar, at `null` kapag wala nang naka-load na avatar.

Kapag naka-sync sa network bilang generic ang avatar ng manlalaro, ang generic na pamalit ng laro ang makikita ng ibang manlalaro sa halip na humanoid na Lookalike o fallback na pigura, bagaman ang pulang fallback na pigura pa rin ang makikita kapag nabigong mag-load ang avatar. Walang viewpoint o voice point ang pamalit na iyon, kaya binabasa ng mga getter ang point ng nakatagong avatar habang naka-load pa ito. Kapag wala na, ginagamit ang point na 1.6 m sa itaas ng object ng manlalaro, na kapareho ng rotation ng object na iyon. Ginagamit din ang point na ito na 1.6 m ang taas para sa remote na manlalarong walang naka-load na avatar at wala ring Lookalike o fallback na pigura.

Para sa lokal na manlalaro, naka-set up na parang avatar ang fallback na pigurang ginagamit habang naglo-load ang sariling avatar o matapos itong mabigong mag-load o ma-block, pati ang Lookalike habang naka-preview ito. Kaya sumusunod sa mga iyon ang mga point at ang `GetPointTransform()`. Nasa labas ng sariling content ng script ang mga transform ng point, kaya mababasa ang mga ito pero hindi maaaring ilipat.

## Prop [#prop]

Ang `CVR.Prop` ay kumakatawan sa isang prop na ini-spawn sa instance.

| Member | Ibinabalik o ginagawa | Gumagana sa | Mga detalye |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Lahat ng prop sa instance | lahat | `null` ang entry kapag walang naka-load na object para sa prop sa client na ito, halimbawa habang nagda-download o matapos itong itago ng manlalaro |
| `static Prop GetCurrentProp()` | Sa script ng prop, ang prop kung saan ito tumatakbo | lahat | `null` sa mga script ng world at avatar |
| `Player GetSpawner()` | Manlalarong nag-spawn nito | lahat | `null` kapag wala sa instance ang manlalarong iyon |
| `string GetName()` | Pangalan ng prop noong i-publish ito | lahat | |
| `string GetContentId()` | Content ID ng prop | lahat | |
| `GameObject GetRootObject()` | Root object ng prop | lahat | Read-only maliban kung sariling prop ng script |
| `Transform GetRootTransform()` | Root transform ng prop | lahat | Read-only maliban kung sariling prop ng script |
| `void Destroy()` | Inaalis ang prop | world, prop | Sa script ng prop, ang kopya sa client lamang ng nag-spawn ang puwedeng tumawag dito. Naglalabas ng exception ang bawat ibang kopya. Tingnan sa ibaba |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Hindi pinapansin ng bawat collider ng prop ang mga tinukoy na layer sa mga collision | world, prop | Para sa anumang prop, sa client na ito lamang. Pinapalitan ang sariling exclude layers ng bawat collider |
| `LayerMask GetCollisionExcludeLayers()` | Huling mask na itinakda gamit ang API na ito | lahat | `0` hangga't walang nagtatakda rito |
| `void ResetCollisionExcludeLayers()` | Inaalis ang exclude layers sa bawat collider ng prop | world, prop | Inaalis ang lahat ng layer sa mask |

Depende sa kung sino ang nag-spawn ng prop ang epekto ng `Destroy()`. Kung ang lokal na manlalaro ang nag-spawn nito, binubura ang prop para sa lahat. Ang anumang ibang prop ay itinatago lamang sa client na ito, tulad ng pagpili sa Hide sa menu. Walang epekto ang tawag sa mga prop na bahagi ng world o ini-spawn ng laro. Tumatakbo ang script ng world sa bawat client, kaya kapag tinawag ang `Destroy()` sa lahat ng client, mabubura ang prop dahil inaalis ito ng client ng nag-spawn para sa lahat.

Inaalis ng sumusunod na script ng prop ang sarili nitong prop makalipas ang isang minuto. Tanging ang kopya sa client ng nag-spawn ang kumikilos dahil iyon lamang ang puwedeng tumawag sa `Destroy()`:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class TimedProp : WasmBehaviour
{
    public float lifetime = 60f;
    float timer;

    void Update()
    {
        // Every client runs this script. Only the spawner's copy may delete the prop.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        timer += Time.deltaTime;
        if (timer < lifetime) return;

        Prop prop = Prop.GetCurrentProp();
        if (prop != null) prop.Destroy();   // spawned by this player: removed for everyone
        enabled = false;
    }
}
```

## Portal [#portal]

Ang `CVR.Portal` ay kumakatawan sa isang portal sa instance. Natatanggap ng script ang mga portal sa `OnPortalCreated(Portal portal)` at `OnPortalDestroyed(Portal portal)`. Tingnan ang [Mga event](../events.md).

| Member | Ibinabalik o ginagawa | Gumagana sa | Mga detalye |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Manlalarong naglagay nito | lahat | `null` kapag wala na ang portal o kapag wala sa instance ang manlalarong iyon |
| `GameObject RootObject { get; }` | Root object ng portal | lahat | `null` kapag wala na ang portal |
| `Transform RootTransform { get; }` | Root transform ng portal | lahat | `null` kapag wala na ang portal |
| `Vector3 GetPosition()` | Posisyon nito | lahat | `Vector3.zero` kapag wala na ang portal |
| `Quaternion GetRotation()` | Rotation nito | lahat | `Quaternion.identity` kapag wala na ang portal |
| `void SetPosition(Vector3 position)` | Inililipat ang portal | world, prop | Para sa anumang portal, sa client na ito lamang. Binabalewala kapag wala na ang portal |
| `void SetRotation(Quaternion rotation)` | Iniikot ang portal | world, prop | Katulad ng `SetPosition` |
| `bool IsAnchored()` | Kung nakakabit ang portal sa isang parent object | lahat | Karaniwang true lamang para sa mga portal na inilagay sa world gamit ang CCK |

Sa mga ibang type, katumbas ng null ang reference kapag wala na ang object. Ang `Portal` ay hindi kailanman katumbas ng `null` matapos magsara ang portal. Gamitin ang `portal.RootObject == null` sa pagsusuri.

## Networking [#networking]

Nagpapadala ang `Networking` ng mga byte sa pagitan ng mga kopya ng script sa magkakaibang client. Tinatalakay sa [Networking](../networking.md) ang paghahatid ng mga mensahe, mga budget at mga paraan ng pagpili ng may awtoridad.

| Member | Ibinabalik o ginagawa | Gumagana sa | Mga detalye |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Naglalagay sa queue ng mensahe para sa parehong content sa ibang mga client | lahat | Kapag `playerIds` ay `null` o walang laman ang array, ipinapadala sa lahat ng ibang manlalaro. Sa listahan, nilalaktawan ang ID ng lokal na manlalaro at ang mga ID ng manlalarong wala sa instance. Kung walang natira, walang ipinapadala |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Katulad ng nauna, ipinapadala ang `writer.Span` | lahat | Tingnan ang [BufferReader at BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Handler ng script, `void (Player sender, Span<byte> message)` | lahat | Karaniwang delegate field. Idagdag ang handler gamit ang `+=` dahil pinapalitan ng `=` ang mga handler na idinagdag ng ibang behaviour ng content. Sa mismong tawag lamang valid ang span, kaya kopyahin ang anumang data na kailangang itabi |
| `static bool WillMessageBeDropped(int messageSize)` | Kung itatapon sa kasalukuyan ang mensaheng ganoon kalaki | lahat | |
| `static float NetworkCloggedPercentage()` | Bahagi ng budget sa biglaang pagpapadala na ginagamit na | lahat | Fraction mula 0 hanggang 1 at hindi porsiyento |
| `static int Ping { get; }` | Tagal ng pagpapadala sa server ng laro at pagbalik ng tugon, sa millisecond | lahat | |
| `static Player GetInstanceOwner()` | Walang katumbas na aktuwal na manlalaro | lahat | Placeholder sa build na ito. Hindi ito kailanman katumbas ng sinumang manlalaro. Gamitin ang paraan ng pagpili sa pinakamababang network ID sa [Networking](../networking.md) |
| `static long GetServerStartTime()` | `0` | lahat | Placeholder sa build na ito |
| `static long GetServerUptime()` | Kasalukuyang Unix time sa millisecond | lahat | Dahil `0` ang oras ng pagsisimula |

Itinatapon nang walang error ang mensaheng mas mahaba sa 8113 byte o magpapalampas sa 262144 byte sa queue, pati ang lahat ng ipinapadala habang hindi konektado ang client. Ang mga value ng `SendType` ay `Unreliable`, `UnreliableSequenced` at `Reliable`. Sa kasalukuyang build ng laro, pareho ang paraan ng pagpapadala gamit ang `UnreliableSequenced` at `Unreliable`. Kapag `loopback: true`, agad ding tumatakbo ang sariling `OnReceiveMessage` ng script, kung saan ang lokal na manlalaro ang sender, nang hindi dumaraan sa network.

## WasmUtils [#wasmutils]

Nagbibigay ang `WasmScripting.WasmUtils` ng impormasyon tungkol sa mismong script at sa mga object. Walang pagsusuri ng access ang alinman sa mga member nito.

| Member | Ibinabalik | Mga detalye |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` o `Avatar`, ang uri ng content na pinag-build-an ng script | Tinutukoy sa pag-build, kaya walang dagdag na trabaho sa runtime |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` para sa sariling content ng script, `ExternalContent` para sa iba pa, `None` para sa prefab asset | Suriin ito bago baguhin ang object na hindi ginawa ng script. Nananatili ang dating value ng binurang object, kaya suriin muna gamit ang `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` sa client ng nag-spawn, `Other` sa client ng iba. World: `Any`. Avatar: `None` sa build na ito | `Any` ang natatanggap ng world sa halip na `Self` gaya ng nakasaad sa comment ng CCK. Sa code na parehong ginagamit sa mga world at prop, suriin gamit ang `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

Ang mga value ay `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4; `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3; at `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

Idinaragdag ng `WasmScripting.ProxyExtensions` ang `bool IsDestroyed(this object obj)`, na nagbabalik ng true kapag wala na ang object. Pareho ang pagsusuring ito sa ginagawa ng `obj == null`. Mukhang puwedeng idagdag ang isang sariling class na `WasmBehaviour` gamit ang `GameObject.AddComponent<T>()`, pero naglalabas ito ng exception sa kasalukuyang build ng laro (tingnan ang [Mga API na hindi available](not-exposed.md#in-the-module-but-not-callable)). Gumagana sa laro ang `CVR.CVRUtils.CrashVM()`. Pinahihinto nito ang bawat script ng world, o ng kopya ng prop o avatar, sa client na ito hanggang muling mag-load ang content. Nasa API lamang ito ng build, kaya ilagay ang tawag sa loob ng `#if CVR_SCRIPTING_ENVIRONMENT` upang hindi pumalya ang pag-compile ng Unity (tingnan ang [Mga limitasyon](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

Layunin ng `CVR.World` na magbigay ng impormasyon tungkol sa kasalukuyang world. May binding ang tatlong member para lamang sa mga script ng world, at wala pang implementasyon ang mga ito sa kasalukuyang build ng laro. Naglalabas ng exception ang tawag at natatanggap ng script ang `WasmRemoteException` na may mensaheng "The method or operation is not implemented." Hindi kailanman masasalo ito ng `catch (NotImplementedException)`. Saluhin ang `Exception`.

| Member | Nilalayong ibalik |
| --- | --- |
| `static World GetCurrentWorld()` | Kasalukuyang world |
| `string Name { get; }` | Pangalan ng world |
| `string ContentId { get; }` | Content ID ng world |

## WorldSettings [#worldsettings]

Itinatago ng `CVR.WorldSettings` ang mga prop o ibang manlalaro sa lokal na manlalaro. Gumagana lamang sa mga script ng world ang parehong member. Wala silang epekto sa mga prop at avatar. Inilalarawan sa [Mga setting ng world](world-settings.md) ang makikita ng manlalaro.

| Member | Ginagawa |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | Inaalis ng `false` ang mga prop ng lokal na manlalaro, itinatago ang mga prop ng iba at hinaharang ang pag-spawn sa client na ito |
| `static void SetPlayerVisibility(bool visibility)` | Itinatago ng `false` ang lahat ng ibang manlalaro sa client na ito |

## WorldPermissions [#worldpermissions]

Humihingi ang `WasmScripting.WorldPermissions` ng pahintulot sa manlalaro na mag-access ng mga user ID at storage ng file. Para lamang sa mga script ng world ang paghingi ng pahintulot. Ipinapakita sa [Mga pahintulot sa world](../world-permissions.md) ang prompt at ang lokasyon kung saan sine-save ang mga pinili.

| Member | Uri at default na value | Kahulugan |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | Nagbabalik ang `Player.GetUserId()` ng mga aktuwal na ID |
| `FileStorageApiAllowed` | `bool`, `false` | Gumagana ang mga tawag sa `FileStorage` |
| `FileStorageReadRawFiles` | `bool`, `false` | Mababasa ng `FileStorage` ang mga file na inilagay ng manlalaro sa folder ng storage ng world. Sa kasalukuyang build ng laro, kailangan din ito upang gumawa ng bagong file. Tingnan ang [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Quota ng storage sa byte (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Nakalaan para sa hinaharap. Walang HTTP API sa kasalukuyang build ng laro |
| `HttpAllowedDomains` | `string[]`, `null` | Nakalaan para sa hinaharap. Kailangang magsimula sa `https://` ang bawat entry upang hindi maglabas ng exception ang `Request` |
| `static WorldPermissions CurrentPermissions { get; }` | | Mga pahintulot na ipinagkaloob ng manlalaro, na ina-update bago tumakbo ang `OnWorldPermissionsChanged` |
| `static void Request(WorldPermissions permissions)` | | Ipinapakita ang prompt nang hanggang isang beses kada pag-load ng world, at kung iba lamang ang kahilingan sa dati nang pinili ng manlalaro |

Natatanggap ang sagot ng manlalaro sa `void OnWorldPermissionsChanged(WorldPermissions permissions)`, na tumatakbo sa bawat behaviour ng world, naka-enable man o hindi. Kung hindi kailangan ang argument, gumagana rin ang `void OnWorldPermissionsChanged()`.

## FileStorage [#filestorage]

Nagbabasa at nagsusulat ang `WasmScripting.FileStorage` ng mga file na pag-aari ng world na ito sa computer ng manlalaro. Gumagana lamang ito sa mga script ng world, at naglalabas ng exception ang bawat tawag maliban sa `GetTotalCapacity()` hangga't hindi nagbibigay ng pahintulot ang manlalaro para sa storage ng file, na may mensaheng `File Storage API is currently not permitted.` Tinatalakay sa [Storage ng file](../file-storage.md) ang mga pangalan, quota at error.

| Member | Ibinabalik o ginagawa |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Buong file. Naglalabas ng exception kung walang ganoong file, kaya suriin muna gamit ang `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` na byte mula sa `offset`, o walang laman na file kapag lumampas sa dulo ng file ang range |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Pinapalitan ng `bytes` ang laman ng file, o gumagawa ng file (tingnan sa ibaba) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Nilalayong isulat ang `bytes` sa `offset` ng umiiral na file. Sa kasalukuyang build ng laro, pinapalitan ng `offset` na 0 ang data sa simula ng file at pinananatili ang natitira. Kapag higit sa 0 ang `offset`, idinaragdag ang `bytes` sa dulo ng buong file. Naglalabas ng exception kung wala pang file na may ganoong pangalan. Upang baguhin ang mga byte sa gitna, basahin ang file, baguhin ang mga byte at isulat muli ang buong file gamit ang `WriteFile(string, Span<byte>)` (tingnan ang [Storage ng file](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Binubura ang file |
| `static void RenameFile(string oldFileName, string newFileName)` | Pinapalitan ang pangalan nito. Walang ginagawa kung wala ang lumang file at naglalabas ng exception kung may file na sa bagong pangalan |
| `static bool FileExists(string fileName)` | Kung umiiral ang file |
| `static string[] GetFiles()` | Mga pangalan ng file ng world |
| `static int GetFileSize(string fileName)` | Laki ng file sa disk. Para sa mga file na isinulat ng world, kasama rito ang maliit na header, kaya mas malaki ito kaysa sa data |
| `static long GetTotalSize()` | Bilang ng byte na ginagamit ng mga file ng world sa disk |
| `static long GetTotalCapacity()` | Quota na ipinagkaloob ng manlalaro, sa byte |

Sa kasalukuyang build ng laro, natutukoy lamang ang pangalang wala pang katumbas na file kung ipinagkaloob din ng manlalaro ang `FileStorageReadRawFiles`. Kung wala iyon, ang `WriteFile` at `RenameFile` kapag bagong pangalan ang ginamit, pati ang `ReadFile`, `GetFileSize` o `DeleteFile` kapag walang file sa naturang pangalan, ay naglalabas ng `ArgumentNullException`. Kaya hingin ang `FileStorageReadRawFiles` kasama ng `FileStorageApiAllowed` at suriin gamit ang `FileExists` bago magbasa. Nakalista sa [Storage ng file](../file-storage.md) ang lahat ng pagkakaiba.

Ang `CVRFile` ay may `int Length` at `Bytes`. Ang `Bytes` ay `Span<byte>` sa build at `byte[]` sa Unity, kaya gamitin ito bilang span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), na nako-compile sa parehong sitwasyon.

## CVRInput at iba pang API [#cvrinput-and-the-rest]

Binabasa ng `CVR.CVRInput` ang input para sa paggalaw, pagtingin at mga button ng lokal na manlalaro at pinapayagan ang script ng world na i-override ang mga ito. May sarili itong pahina, [CVR Input](cvr-input.md). Lumalabas ang `CVR.CVRClone` at `CVR.CVRCamera` sa ilang bersiyon ng API pero hindi magagamit sa build na ito. Tingnan ang [Mga API na hindi available](not-exposed.md#in-the-module-but-not-callable) at [Mga camera ng CVR](cvr-camera.md).

## Mga kaugnay na pahina [#related]

Ipinapaliwanag sa [Reperensiya ng API](index.md) ang tuntunin tungkol sa sariling content at ang epekto ng mga nabigong tawag. May pahina para sa bawat type sa [Reperensiya ng mga type](/wasm/api/types/), kasama ang mga badge na nagsasaad kung saan magagamit ang mga ito. Mas detalyado namang tinatalakay sa [Mga pahintulot at pagkontrol sa access](../permissions.md) ang mga pagsusuri ng access.
