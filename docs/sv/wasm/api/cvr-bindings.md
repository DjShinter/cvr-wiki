---
title: CVR-API
description: "ChilloutVR:s WASM-API per typ (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage med flera), med signaturer och var de fungerar."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "f0fec2f7b4db"
---

Skript använder typerna i ChilloutVR:s API för att hitta spelare, props, avatarer och portaler, flytta den lokala spelaren, skicka nätverksmeddelanden och spara filer. För varje medlem anges C#-signaturen, vad medlemmen returnerar eller gör, vilka innehållstyper den fungerar i och vad som gäller vid anropet.

Tabellerna gäller CCK 4.0.3-Preview.2-WASM (CCK:s WASM-modul 0.0.86) med spelbuilden public-scripting 2027-01-01 (build 27823568).

## Tabellernas innehåll [#reading-the-tables]

Kolumnen Fungerar i anger var ett anrop får effekt. "alla" omfattar världs-, prop- och avatarskript. "värld, prop" betyder att medlemmen gör en åtkomstkontroll. Anropet fungerar i världar och props men kastar ett undantag i avatarskript, eftersom avatarskript saknar ägare i den aktuella spelbuilden och varje åtkomstkontroll kräver en ägare (se [Eget innehåll](index.md#your-own-content)). "värld" betyder att anropet bara fungerar i världsskript. I props och avatarer går ett sådant anrop fortfarande att kompilera, men det gör ingenting och returnerar ett standardvärde.

Ett anrop verkar på den klient som kör skriptet. Inga uppgifter skickas till andra spelare om det inte anges på respektive rad. Världsskript körs dock på varje klient i instansen och propskript på varje klient som tillåter körningen. En kodrad som ändrar den lokala spelaren (respawn, teleportering, fart) påverkar därför varje spelare vars klient kör den. Om bara en spelare ska påverkas behövs först en kontroll, exempelvis `player == LocalPlayer.PlayerObject` i en utlösarhändelse eller `WasmUtils.GetOwnerContext()` i en prop.

`Player`, `Prop`, `Avatar` och de andra objekten är referenser till objekt i spelet. Två referenser till samma spelare ger sant vid jämförelse med `==`, och en referens till ett objekt som försvunnit (en spelare som lämnat instansen eller en prop som raderats) är lika med `null` vid jämförelse. Fel når skriptet som undantag med spelets felmeddelande, se [Anrop som inte fungerar i aktuell innehållstyp](index.md#when-a-call-does-not-work-where-you-are).

Ange både `using CVR;` och `using WasmScripting;` överst i skripten. `Networking` och `SendType` ligger i namnrymden `WasmScripting` när Unity kompilerar skriptet och i `CVR` när CCK bygger det. Ett fullständigt kvalificerat namn fungerar därför bara i det ena fallet.

## Player [#player]

`CVR.Player` representerar den lokala spelaren eller en annan spelare i instansen.

| Medlem | Returvärde eller funktion | Fungerar i | Kommentarer |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Alla spelare i instansen | alla | Andra spelare först, den lokala spelaren sist |
| `static Player[] GetRemotePlayers()` | Alla utom den lokala spelaren | alla | |
| `string GetUserId()` | Spelarens användar-ID | värld, prop | `00000000-0000-0000-0000-000000000000` om spelaren inte beviljat den aktuella världen `AccessUserIdentity`, se nedan |
| `string GetUsername()` | Spelarens visningsnamn | värld, prop | Kräver ingen behörighet |
| `short GetNetworkId()` | ID för adressering av nätverksmeddelanden | alla | Skicka detta ID i stället för `Player`-objektet för att ange en viss spelare för andra klienter |
| `GameObject GetGameObject()` | Spelarens rotobjekt | alla | Skrivskyddat, ligger utanför skriptets eget innehåll |
| `AvatarPoint GetViewPoint()` | Avatarens vypunkt | alla | Se [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Punkten som spelarens röst kommer från | alla | Huvudet, en hand eller höfterna, beroende på avatarens inställning för röstens föräldraobjekt |
| `float GetInitialHeight()` | Avatarens uppladdade ögonhöjd i meter | alla | 1,8 för en annan spelare vars avatar ännu inte lästs in |
| `float GetCurrentHeight()` | Aktuell ögonhöjd över spelarens fötter i meter | alla | Ändras när spelaren hukar sig, lägger sig ner eller skalar avataren |
| `Vector3 GetGravity()` | Gravitationen som verkar på spelaren | alla | Inklusive gravitationszoner |
| `Avatar GetWornAvatar()` | Spelarens avatar | alla | `null` så länge spelarens avatar inte är inläst på den lokala klienten, exempelvis under nedladdning eller bearbetning, i väntan på spelaren som bär avataren, vid blockering eller om klientens filter eller individuell moderering tvingar fram en Lookalike, om inläsningen misslyckats eller om avataren tagits ur minnet efter att ha varit dold av avstånd eller gränsen för antalet visade avatarer i 60 sekunder (standardvärdet). Under tiden visas spelarens Lookalike, reservfigur eller, för en generisk avatar, spelets generiska ersättningsmodell. För den lokala spelaren returneras `null` medan avataren läses in, efter misslyckad inläsning eller blockering och vid förhandsvisning av spelarens Lookalike. Före 2026.6.0 returnerades spelets reservavatar vid blockering eller misslyckad inläsning |
| `Prop[] GetSpawnedProps()` | Props som den lokala spelaren spawnat | alla | Returnerar alltid den lokala spelarens props oavsett vilken spelare metoden anropas på. En post är `null` medan propen fortfarande läses in |
| `void SetOriginPosition(Vector3 targetPos)` | Inget | värld, prop | Saknar implementation i den aktuella spelbuilden. Anropet kastar ett undantag och skriptet får en `WasmRemoteException` med meddelandet "The method or operation is not implemented." Använd `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Inget | värld, prop | Saknar implementation i den aktuella spelbuilden. Anropet kastar ett undantag och skriptet får en `WasmRemoteException` med meddelandet "The method or operation is not implemented." Använd `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` följer spelarens behörighetsval för den aktuella världen även i propskript. I `OnWorldPermissionsChanged` direkt efter att spelaren godkänt begäran returneras fortfarande det tomma ID:t, eftersom spelet tillämpar det nya valet först efter att skripten har anropats. Läs av ID:t senare, exempelvis i nästa `Update`. Se [Världsbehörigheter](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` är en statisk klass för spelaren vid den aktuella datorn. Rörelse och fysik hanteras i `LocalPlayer.CharacterController`, som har en egen sida: [LocalPlayer.CharacterController](character-controller.md).

| Medlem | Returvärde eller funktion | Fungerar i | Kommentarer |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Den lokala spelaren som ett `Player`-objekt | alla | Jämför med `==` för att hitta den lokala spelaren i händelser och listor |
| `static float GetPlaySpaceScale()` | Den lokala avatarens höjd delad med spelarens verkliga längd i VR eller med 1,6 m i skrivbordsläge | alla | |
| `static Vector3 GetPlaySpaceOffset()` | I VR, headsetets avstånd från spelytans mittpunkt längs golvet | alla | `Vector3.zero` i skrivbordsläge |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Döljer den lokala avatarens huvud i bilden som `camera` renderar | värld, prop | Kameran måste ingå i skriptets eget innehåll. Ange `false` för att visa huvudet igen |
| `static void Respawn()` | Flyttar den lokala spelaren till en av världens spawnpunkter | värld, prop | Följer världens spawnregel och spawnradie, reser spelaren från en sittplats, lämnar öppna menyer öppna och utlöser `OnPlayerRespawned` |

`Respawn()` och alla skrivmetoder i `CharacterController` påverkar spelaren på den klient som kör kodraden. För en prop innebär det varje spelare vars klient kör propens skript (som standard spelaren som spawnade propen och den spelarens vänner). Om propen anropar `LocalPlayer.Respawn()` i `Start` får alltså alla dessa spelare spawna igen. Äldre skript som anropar `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` eller `IgnoreCollision` behöver använda motsvarande metoder i `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` representerar en avatar som är inläst i instansen. Unity har också en klass som heter `Avatar`. I skript med både `using CVR;` och `using UnityEngine;` måste därför `CVR.Avatar` anges, annars misslyckas bygget med CS0104.

| Medlem | Returvärde eller funktion | Fungerar i | Kommentarer |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Alla inlästa avatarer, inklusive den lokala spelarens | alla | |
| `static Avatar GetCurrentAvatar()` | Avataren som det aktuella avatarskriptet körs på | alla | `null` i världs- och propskript |
| `Player GetWearer()` | Spelaren som bär avataren | alla | `null` om ingen bär den |
| `string GetName()` | Avatarens publicerade namn | alla | |
| `string GetContentId()` | Avatarens innehålls-ID | alla | |
| `GameObject GetRootObject()` | Avatarens rotobjekt | alla | Skrivskyddat |
| `Transform GetRootTransform()` | Avatarens rottransform | alla | Skrivskyddad |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Får alla avatarens colliders att ignorera de angivna lagren | värld, prop | Valfri avatar, bara på den aktuella klienten. Ersätter varje colliders egna undantagna lager, även för inaktiva colliders |
| `LayerMask GetCollisionExcludeLayers()` | Den senast angivna lagermasken via detta API | alla | `0` tills värdet anges. Läser inte av colliders |
| `void ResetCollisionExcludeLayers()` | Tar bort alla undantagna lager för varje collider på avataren | värld, prop | Tömmer lagermaskerna utan att återställa avatarens uppladdade värden |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` är en punkt som följer en spelares avatar och hämtas med `Player.GetViewPoint()` eller `Player.GetVoicePoint()`. Ingen av medlemmarna gör en åtkomstkontroll, så alla fungerar i världs-, prop- och avatarskript.

| Medlem | Returvärde |
| --- | --- |
| `Transform GetPointTransform()` | Punktens transformkomponent på avataren, eller `null` när ingen avatar är inläst (se nedan) |
| `Vector3 GetPointPosition()` | Position i världskoordinater |
| `Vector3 GetLocalPointPosition()` | Position relativt objektet där punkten är fäst (huvudbenet för vypunkten, röstens föräldraskelettben för röstpositionen eller avatarens rotobjekt för en icke-humanoid avatar) |
| `Vector3 GetRelativePointPosition()` | Position i världskoordinater minus avatarens rotposition (spelarobjektets position om ingen avatar är inläst), utan rotation |
| `Quaternion GetPointRotation()` | Rotation i världskoordinater |
| `Quaternion GetLocalPointRotation()` | Rotation relativt objektet där punkten är fäst |
| `Quaternion GetRelativePointRotation()` | Rotation relativt rotationen för avatarens rotobjekt (spelarobjektets rotation om ingen avatar är inläst) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Punktens axlar i världskoordinater |

När en avatar läses in placerar spelet vypunkten på huvudbenet vid den position som angetts för avataren och riktar den framåt längs avatarens framåtvektor i viloläget. Punkten för rösten placeras vid avatarens röstposition på det ben som angetts som förälder för rösten. Båda följer respektive skelettben, så vypunkten följer huvudets lutning uppåt och nedåt i den mån huvudbenet lutar. För att sikta exakt efter hårkorset i skrivbordsläge behövs kameran `Camera.main` (se [CVR-kameror](cvr-camera.md#the-players-view-cameramain)).

En icke-humanoid avatar saknar huvudben. Spelet fäster då båda punkterna på avatarens rotobjekt, vid de positioner som angetts för avatarens vypunkt respektive röst. `GetPointTransform()` returnerar fortfarande en transformkomponent, men punkten roterar bara med avatarens rotobjekt, så framåtvektorn lutar aldrig uppåt eller nedåt.

Medan klienten visar en annan spelare som spelarens [Lookalike](/avatars/lookalikes) eller som reservfiguren (avataren läses in, är dold på grund av avstånd, är blockerad eller kunde inte läsas in) läser alla läsmetoder utom `GetPointTransform()` av ersättningsmodellens vypunkt eller röstposition, som följer figurens huvud. De lokala värdena blir då relativa till ersättningsmodellens huvud. `GetPointTransform()` fortsätter att returnera punkten på själva avataren, alltså den dolda avatarens punkt medan den är inläst och `null` när ingen avatar längre är inläst.

För en spelare vars avatar synkroniseras över nätverket som generisk visas spelets generiska ersättningsmodell i stället för en humanoid Lookalike eller reservfiguren. Om avataren inte kunde läsas in visas dock fortfarande den röda reservfiguren. Den generiska ersättningsmodellen saknar vypunkt och röstposition, så läsmetoderna läser i detta fall av den dolda avatarens punkt medan avataren fortfarande är inläst och annars en punkt 1,6 m ovanför spelarobjektet med samma rotation som spelarobjektet. Samma punkt 1,6 m upp används för en annan spelare som varken har en inläst avatar, en Lookalike eller en reservfigur.

För den lokala spelaren konfigureras reservfiguren, som används medan avataren läses in eller efter misslyckad inläsning eller blockering, och spelarens Lookalike vid förhandsvisning på samma sätt som en avatar. Punkterna och `GetPointTransform()` följer därför dessa figurer. Punkternas transformkomponenter ligger utanför skriptets eget innehåll och kan därför läsas av men inte flyttas.

## Prop [#prop]

`CVR.Prop` representerar en prop som spawnats i instansen.

| Medlem | Returvärde eller funktion | Fungerar i | Kommentarer |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Alla props i instansen | alla | En post är `null` om propen saknar ett inläst objekt på den aktuella klienten, exempelvis under nedladdning eller efter att spelaren dolt den |
| `static Prop GetCurrentProp()` | Propen som det aktuella propskriptet körs på | alla | `null` i världs- och avatarskript |
| `Player GetSpawner()` | Spelaren som spawnade propen | alla | `null` om spelaren inte befinner sig i instansen |
| `string GetName()` | Propens publicerade namn | alla | |
| `string GetContentId()` | Propens innehålls-ID | alla | |
| `GameObject GetRootObject()` | Propens rotobjekt | alla | Skrivskyddat utom för den egna propen |
| `Transform GetRootTransform()` | Propens rottransform | alla | Skrivskyddad utom för den egna propen |
| `void Destroy()` | Tar bort propen | värld, prop | I en prop får bara skriptkopian hos spelaren som spawnade propen göra anropet. Alla andra kopior kastar ett undantag. Se nedan |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Får alla propens colliders att ignorera de angivna lagren | värld, prop | Valfri prop, bara på den aktuella klienten. Ersätter varje colliders egna undantagna lager |
| `LayerMask GetCollisionExcludeLayers()` | Den senast angivna lagermasken via detta API | alla | `0` tills värdet anges |
| `void ResetCollisionExcludeLayers()` | Tar bort alla undantagna lager för varje collider på propen | värld, prop | Tömmer lagermaskerna |

Vad `Destroy()` gör beror på vem som spawnade propen. Om spelaren vid den aktuella datorn spawnade den raderas propen för alla. Alla andra props döljs bara på den aktuella klienten, precis som med menyalternativet Hide. Props som ingår i världen eller spawnats av spelet påverkas inte. Ett världsskript körs på varje klient, så ett anrop till `Destroy()` på samtliga klienter raderar propen, eftersom klienten hos spelaren som spawnade den tar bort den för alla.

Det här propskriptet tar bort den egna propen efter en minut. Bara kopian hos spelaren som spawnade propen utför åtgärden, eftersom enbart den kopian får anropa `Destroy()`.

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

`CVR.Portal` representerar en portal i instansen. Skriptet tar emot portaler i `OnPortalCreated(Portal portal)` och `OnPortalDestroyed(Portal portal)`, se [Händelser](../events.md).

| Medlem | Returvärde eller funktion | Fungerar i | Kommentarer |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Spelaren som placerade portalen | alla | `null` när portalen försvunnit eller när spelaren inte befinner sig i instansen |
| `GameObject RootObject { get; }` | Portalens rotobjekt | alla | `null` när portalen försvunnit |
| `Transform RootTransform { get; }` | Portalens rottransform | alla | `null` när portalen försvunnit |
| `Vector3 GetPosition()` | Portalens position | alla | `Vector3.zero` när portalen försvunnit |
| `Quaternion GetRotation()` | Portalens rotation | alla | `Quaternion.identity` när portalen försvunnit |
| `void SetPosition(Vector3 position)` | Flyttar portalen | värld, prop | Valfri portal, bara på den aktuella klienten. Anropet ignoreras när portalen försvunnit |
| `void SetRotation(Quaternion rotation)` | Vrider portalen | värld, prop | Samma som `SetPosition` |
| `bool IsAnchored()` | Om portalen är fäst vid ett föräldraobjekt | alla | Normalt sant bara för portaler som placerats i världen med CCK |

Till skillnad från de andra typerna ger jämförelse av en `Portal` med `null` aldrig likhet efter att portalen stängts. Använd jämförelsen `portal.RootObject == null` i stället.

## Networking [#networking]

`Networking` skickar byte mellan skriptets kopior på olika klienter. [Nätverk](../networking.md) beskriver leverans, budgetar och mönster för skrivrätt.

| Medlem | Returvärde eller funktion | Fungerar i | Kommentarer |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Köar ett meddelande till samma innehåll på andra klienter | alla | Med `playerIds` satt till `null` eller en tom array skickas meddelandet till alla andra spelare. I en lista hoppas den lokala spelarens ID och ID:n för spelare som inte befinner sig i instansen över. Om inget ID återstår skickas ingenting |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Samma funktion, med `writer.Span` som meddelandedata | alla | Se [BufferReader och BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Händelsehanteraren, `void (Player sender, Span<byte> message)` | alla | Ett vanligt delegatfält. Lägg till hanteraren med `+=`, eftersom `=` ersätter de hanterare som andra skriptkomponenter lagt till. Meddelandets span är bara giltigt under anropet, så data som ska sparas måste kopieras |
| `static bool WillMessageBeDropped(int messageSize)` | Om ett meddelande av den angivna storleken skulle kasseras just nu | alla | |
| `static float NetworkCloggedPercentage()` | Hur stor del av budgeten för sändningstoppar som används | alla | En kvot från 0 till 1, inte ett procenttal |
| `static int Ping { get; }` | Svarstid till spelservern och tillbaka i millisekunder | alla | |
| `static Player GetInstanceOwner()` | Ingen verklig spelare | alla | Platshållare i den här builden. Returvärdet är aldrig lika med någon spelare. Använd mönstret med lägsta nätverks-ID på sidan [Nätverk](../networking.md) |
| `static long GetServerStartTime()` | `0` | alla | Platshållare i den här builden |
| `static long GetServerUptime()` | Aktuell Unix-tid i millisekunder | alla | Eftersom starttiden är `0` |

Meddelanden som är längre än 8113 byte eller som skulle få kön att överstiga 262144 byte kasseras utan felmeddelande. Detsamma gäller alla meddelanden som skickas medan klienten saknar anslutning. `SendType` har värdena `Unreliable`, `UnreliableSequenced` och `Reliable`. I den aktuella spelbuilden skickas `UnreliableSequenced` på samma sätt som `Unreliable`. Med `loopback: true` körs även skriptets egen `OnReceiveMessage` omedelbart med den lokala spelaren som avsändare, utan att meddelandet passerar nätverket.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` ger information om skriptet självt och om objekt. Ingen av medlemmarna gör en åtkomstkontroll.

| Medlem | Returvärde | Kommentarer |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` eller `Avatar`, innehållstypen som skriptet byggts för | Bestäms vid bygget och kostar därför ingen körtid |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` för skriptets eget innehåll, `ExternalContent` för övrigt innehåll, `None` för en prefabresurs | Kontrollera värdet före ändring av objekt som skriptet inte skapat. Ett förstört objekt behåller sitt tidigare värde, så testa först med `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` på klienten hos spelaren som spawnade propen, `Other` på alla andras klienter. Värld: `Any`. Avatar: `None` i den här builden | En värld får `Any` och inte `Self` som kommentaren i CCK anger. Använd testet `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` i kod som delas mellan världar och props |

Värdena är `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4, för `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3 och för `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` lägger till `bool IsDestroyed(this object obj)`, som returnerar sant när objektet inte längre finns. Kontrollen motsvarar `obj == null`. Att lägga till en egen `WasmBehaviour`-klass med `GameObject.AddComponent<T>()` verkar möjligt men kastar ett undantag i den aktuella spelbuilden (se [API:er som saknas](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` fungerar däremot i spelet och stoppar alla skript i världen eller i den aktuella kopian av propen eller avataren på klienten tills innehållet läses in igen. Metoden finns bara i buildens API, så anropet måste ligga inom `#if CVR_SCRIPTING_ENVIRONMENT` för att kompileringen i Unity ska lyckas (se [Gränser](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` är avsedd att beskriva den aktuella världen. Alla tre medlemmarna har bindningar enbart för världsskript och ingen av dem är implementerad i den aktuella spelbuilden. Anropet kastar ett undantag och skriptet får en `WasmRemoteException` med meddelandet "The method or operation is not implemented." En `catch (NotImplementedException)` matchar aldrig undantaget. Fånga `Exception`.

| Medlem | Avsett returvärde |
| --- | --- |
| `static World GetCurrentWorld()` | Den aktuella världen |
| `string Name { get; }` | Världens namn |
| `string ContentId { get; }` | Världens innehålls-ID |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` döljer props eller andra spelare för den lokala spelaren. Båda medlemmarna fungerar bara i världsskript. I props och avatarer får anropen ingen effekt. [Världsinställningar](world-settings.md) beskriver vad spelaren ser.

| Medlem | Funktion |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` tar bort den lokala spelarens props, döljer alla andras och hindrar spelaren från att spawna props på den aktuella klienten |
| `static void SetPlayerVisibility(bool visibility)` | `false` döljer alla andra spelare på den aktuella klienten |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` ber spelaren om åtkomst till användar-ID:n och fillagring. Behörigheter kan bara begäras i världsskript. [Världsbehörigheter](../world-permissions.md) visar behörighetsdialogen och var spelarens val sparas.

| Medlem | Typ och standardvärde | Betydelse |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` returnerar riktiga ID:n |
| `FileStorageApiAllowed` | `bool`, `false` | Anrop till `FileStorage` fungerar |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` kan läsa filer som spelaren lagt i världens lagringsmapp. I den aktuella spelbuilden krävs detta även för att skapa nya filer, se [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Lagringskvot i byte (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Reserverad, den aktuella spelbuilden saknar HTTP-API |
| `HttpAllowedDomains` | `string[]`, `null` | Reserverad. Varje post måste börja med `https://`, annars kastar `Request` ett undantag |
| `static WorldPermissions CurrentPermissions { get; }` | | De behörigheter som spelaren beviljat, uppdateras innan `OnWorldPermissionsChanged` körs |
| `static void Request(WorldPermissions permissions)` | | Visar behörighetsdialogen högst en gång per inläsning av världen, och bara om begäran skiljer sig från spelarens tidigare val |

Spelarens svar kommer i `void OnWorldPermissionsChanged(WorldPermissions permissions)`, som körs på varje skriptkomponent i världen, även inaktiverade sådana. När argumentet inte behövs fungerar även `void OnWorldPermissionsChanged()`.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` läser och skriver filer som tillhör den aktuella världen på spelarens dator. API:t fungerar bara i världsskript, och varje anrop utom `GetTotalCapacity()` kastar ett undantag tills spelaren har beviljat fillagring, med meddelandet `File Storage API is currently not permitted.` [Fillagring](../file-storage.md) beskriver filnamn, kvoter och fel.

| Medlem | Returvärde eller funktion |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Hela filen. Kastar ett undantag om filen saknas, så kontrollera först med `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` byte från `offset` eller en tom fil om intervallet sträcker sig förbi filens slut |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Ersätter filen med `bytes` eller skapar den (se nedan) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Avsedd att skriva `bytes` vid positionen `offset` i en befintlig fil. I den aktuella spelbuilden skriver `offset` 0 över början av filen och behåller resten, medan varje `offset` över 0 lägger till `bytes` sist i hela filen. Kastar ett undantag om ingen fil med namnet finns ännu. För att ändra byte mitt i filen, läs in filen, ändra aktuella byte och skriv tillbaka hela filen med `WriteFile(string, Span<byte>)` (se [Fillagring](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Raderar filen |
| `static void RenameFile(string oldFileName, string newFileName)` | Byter namn på filen. Gör ingenting om den gamla filen saknas, kastar ett undantag om det nya namnet redan finns |
| `static bool FileExists(string fileName)` | Om filen finns |
| `static string[] GetFiles()` | Namnen på världens filer |
| `static int GetFileSize(string fileName)` | Filens storlek på disk. För filer som världen skrivit ingår ett litet filhuvud, så storleken är större än själva datamängden |
| `static long GetTotalSize()` | Antalet byte som världens filer upptar på disk |
| `static long GetTotalCapacity()` | Den kvot som spelaren beviljat, i byte |

I den aktuella spelbuilden hittas ett namn som ännu saknar en fil bara när spelaren även har beviljat `FileStorageReadRawFiles`. Utan den behörigheten kastar `WriteFile` och `RenameFile` med ett nytt namn samt `ReadFile`, `GetFileSize` och `DeleteFile` med namnet på en saknad fil en `ArgumentNullException`. Begär därför `FileStorageReadRawFiles` tillsammans med `FileStorageApiAllowed` och kontrollera med `FileExists` före läsning. Alla skillnader anges i [Fillagring](../file-storage.md).

`CVRFile` har `int Length` och `Bytes`. `Bytes` är en `Span<byte>` i builden och en `byte[]` i Unity. Använd därför värdet som ett span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), så går koden att kompilera i båda fallen.

## CVRInput och övriga typer [#cvrinput-and-the-rest]

`CVR.CVRInput` läser av den lokala spelarens rörelser, blickriktning och knapptryckningar och låter världsskript åsidosätta dem. Typen har en egen sida, [CVR:s insignaler](cvr-input.md). `CVR.CVRClone` och `CVR.CVRCamera` förekommer i vissa utgåvor av API:t men kan inte användas i den här builden, se [API:er som saknas](not-exposed.md#in-the-module-but-not-callable) och [CVR-kameror](cvr-camera.md).

## Vidare läsning [#related]

[API-referensen](index.md) förklarar regeln om eget innehåll och vad som händer när anrop misslyckas. [Typreferensen](/wasm/api/types/) har en sida per typ med etiketter för tillgänglighet, och [Behörigheter](../permissions.md) beskriver åtkomstkontrollerna närmare.
