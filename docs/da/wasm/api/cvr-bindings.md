---
title: CVR-API
description: "ChilloutVRs WASM-API efter type (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage m.fl.) med signaturer og tilgængelighed."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "f0fec2f7b4db"
---

Disse typer i ChilloutVR bruges i scripts til at finde spillere, props, avatarer og portaler, flytte den lokale spiller, sende netværksbeskeder og gemme filer. For hvert medlem viser tabellerne C#-signaturen, returværdien eller virkningen, de understøttede indholdstyper og de forhold, du skal kende ved kaldet.

Tabellerne gælder CCK 4.0.3-Preview.2-WASM (CCK's WASM-modul 0.0.86) sammen med klientbuildet public-scripting fra 2027-01-01 (build 27823568).

## Læsevejledning til tabellerne [#reading-the-tables]

Kolonnen Virker i angiver, hvor et kald har virkning. »alle« omfatter verdensscripts, propscripts og avatarscripts. »verden, prop« betyder, at medlemmet foretager en adgangskontrol. Kaldet virker i verdener og props, men udløser en undtagelse i avatarscripts, fordi det aktuelle klientbuild ikke tildeler dem en ejer, og hver kontrol kræver en ejer (se [Dit eget indhold](index.md#your-own-content)). »verden« betyder, at medlemmet er forbeholdt verdensscripts. Kaldet kan stadig kompileres i et prop- eller avatarscript, men har ingen virkning og returnerer en standardværdi.

Et kald virker på din egen klient. Ingen oplysninger sendes til andre spillere, medmindre det fremgår af tabellens række. Verdensscripts kører dog på alle klienter i instansen, og propscripts kører på alle klienter, der tillader dem. En kodelinje, der ændrer den lokale spiller (respawn, teleportering, hastighed), påvirker derfor alle spillere, hvis klient kører den. Hvis kun én spiller skal påvirkes, så kontrollér det først, f.eks. med `player == LocalPlayer.PlayerObject` i en triggerhændelse eller `WasmUtils.GetOwnerContext()` i en prop.

`Player`, `Prop`, `Avatar` og de øvrige objekter er referencer til objekter i spillet. To referencer til samme spiller er lig hinanden ved sammenligning med `==`, og en reference til et objekt, der ikke længere findes (en spiller, der har forladt instansen, eller en slettet prop), er lig `null`. Fejl når scriptet som undtagelser med spillets fejlmeddelelse, se [Kald, der ikke virker i den aktuelle indholdstype](index.md#when-a-call-does-not-work-where-you-are).

Sæt både `using CVR;` og `using WasmScripting;` øverst i dine scripts. `Networking` og `SendType` ligger i `WasmScripting`, når Unity kompilerer scriptet, og i `CVR`, når CCK bygger det, så det fuldt kvalificerede navn giver fejl i det ene tilfælde.

## Player [#player]

`CVR.Player` repræsenterer én spiller i instansen, dig selv eller en anden.

| Medlem | Returværdi eller virkning | Virker i | Bemærkninger |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Alle spillere i instansen | alle | De øvrige spillere først, dig selv som sidste element |
| `static Player[] GetRemotePlayers()` | Alle andre spillere end dig selv | alle | |
| `string GetUserId()` | Spillerens bruger-id | verden, prop | `00000000-0000-0000-0000-000000000000`, medmindre spilleren har givet den aktuelle verden tilladelsen `AccessUserIdentity`, se nedenfor |
| `string GetUsername()` | Spillerens visningsnavn | verden, prop | Kræver ingen tilladelse fra spilleren |
| `short GetNetworkId()` | Det id, der bruges til at adressere netværksbeskeder | alle | Send dette id, når andre klienter skal vide, hvilken spiller der menes. Undlad at sende selve `Player`-objektet |
| `GameObject GetGameObject()` | Spillerens rodobjekt | alle | Skrivebeskyttet, da det ligger uden for dit eget indhold |
| `AvatarPoint GetViewPoint()` | Avatarens synspunkt | alle | Se [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Punktet, spillerens stemme kommer fra | alle | Hovedet, en hånd eller hoften, afhængigt af avatarens indstilling for Voice Parent |
| `float GetInitialHeight()` | Avatarens øjenhøjde ved upload i meter | alle | 1,8 for en anden spiller, hvis avatar endnu ikke er indlæst |
| `float GetCurrentHeight()` | Den aktuelle øjenhøjde over spillerens fødder i meter | alle | Ændrer sig, når spilleren sætter sig på hug, lægger sig ned eller skalerer avataren |
| `Vector3 GetGravity()` | Tyngdekraften, der virker på spilleren | alle | Inklusive tyngdekraftszoner |
| `Avatar GetWornAvatar()` | Spillerens avatar | alle | `null`, når spillerens avatar ikke er indlæst på din klient: under hentning eller behandling, mens den venter på spilleren, der bruger den, når dine filtre eller din personlige moderation blokerer den eller tvinger dens Lookalike frem, når indlæsningen mislykkes, eller når den fjernes fra hukommelsen efter at have været skjult på grund af afstand eller din grænse for antallet af viste avatarer i 60 sekunder (standardværdien). I mellemtiden ser du spillerens Lookalike, reservefiguren eller spillets generiske erstatningsfigur, hvis avataren er generisk. For dig selv er værdien `null`, mens din avatar indlæses, efter en mislykket indlæsning eller blokering, og mens du forhåndsviser din Lookalike. Før 2026.6.0 returnerede en blokeret avatar eller en avatar med mislykket indlæsning spillets reserveavatar |
| `Prop[] GetSpawnedProps()` | De props, du har spawnet | alle | Returnerer dine egne props, uanset hvilken spiller metoden kaldes på. Et element er `null`, mens den pågældende prop indlæses |
| `void SetOriginPosition(Vector3 targetPos)` | Intet | verden, prop | Ikke implementeret i det aktuelle klientbuild. Kaldet udløser en undtagelse, og scriptet modtager en `WasmRemoteException` med meddelelsen "The method or operation is not implemented." Brug `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Intet | verden, prop | Ikke implementeret i det aktuelle klientbuild. Kaldet udløser en undtagelse, og scriptet modtager en `WasmRemoteException` med meddelelsen "The method or operation is not implemented." Brug `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` følger spillerens valg for den verden, spilleren befinder sig i, også i propscripts. Under kaldet til `OnWorldPermissionsChanged`, lige efter at spilleren har accepteret dialogen, returnerer metoden stadig det tomme id, fordi spillet først anvender det nye valg efter at have kaldt dine scripts. Læs id'et senere, f.eks. ved næste kald til `Update`. Se [Verdenstilladelser](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` er en statisk klasse for spilleren ved denne computer. Bevægelse og fysik håndteres af `LocalPlayer.CharacterController`, som har sin egen side, [LocalPlayer.CharacterController](character-controller.md).

| Medlem | Returværdi eller virkning | Virker i | Bemærkninger |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Dig selv som `Player` | alle | Sammenlign med `==` for at finde dig selv i hændelser og lister |
| `static float GetPlaySpaceScale()` | Din avatars højde divideret med din faktiske højde i VR eller med 1,6 m i skrivebordstilstand | alle | |
| `static Vector3 GetPlaySpaceOffset()` | I VR, headsettets forskydning langs gulvet fra spilleområdets midtpunkt | alle | `Vector3.zero` i skrivebordstilstand |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Skjuler din egen avatars hoved i visningen fra `camera` | verden, prop | Kameraet skal ligge i dit eget indhold. Angiv `false` for at vise hovedet igen |
| `static void Respawn()` | Sender dig til et af verdenens spawnpunkter | verden, prop | Følger verdenens spawnregel og spawnradius, rejser dig fra en eventuel siddeplads, lader åbne menuer forblive åbne og udløser `OnPlayerRespawned` |

`Respawn()` og alle skrivemetoder i `CharacterController` påvirker den spiller, hvis klient kører kodelinjen. For en prop gælder det alle spillere, hvis klient kører proppens script (som standard spilleren, der spawnede proppen, og dennes venner). En prop, der kalder `LocalPlayer.Respawn()` i `Start`, får derfor dem alle til at respawne. Ældre scripts, der kalder `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` eller `IgnoreCollision`, skal bruge de tilsvarende metoder i `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` repræsenterer en indlæst avatar i instansen. Unity har også en klasse ved navn `Avatar`, så i scripts med både `using CVR;` og `using UnityEngine;` skal du skrive `CVR.Avatar`, ellers mislykkes buildet med fejlkoden CS0104.

| Medlem | Returværdi eller virkning | Virker i | Bemærkninger |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Alle indlæste avatarer, inklusive din egen | alle | |
| `static Avatar GetCurrentAvatar()` | I et avatarscript, den avatar, scriptet kører på | alle | `null` i verdensscripts og propscripts |
| `Player GetWearer()` | Spilleren, der bruger avataren | alle | `null`, hvis ingen bruger den |
| `string GetName()` | Avatarens navn ved udgivelsen | alle | |
| `string GetContentId()` | Avatarens indholds-id | alle | |
| `GameObject GetRootObject()` | Avatarens rodobjekt | alle | Skrivebeskyttet |
| `Transform GetRootTransform()` | Avatarens rodtransform | alle | Skrivebeskyttet |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Får alle avatarens collidere til at ignorere de angivne lag | verden, prop | Virker på alle avatarer, men kun på denne klient. Erstatter listen over udeladte lag på hver collider, også inaktive collidere |
| `LayerMask GetCollisionExcludeLayers()` | Den senest angivne lagmaske via dette API | alle | `0`, indtil masken angives. Metoden aflæser ikke colliderne |
| `void ResetCollisionExcludeLayers()` | Fjerner alle udeladte lag på hver collider på avataren | verden, prop | Tømmer maskerne helt, også hvis de havde udeladte lag ved upload |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` er et sporet punkt på en spillers avatar. Hent det med `Player.GetViewPoint()` eller `Player.GetVoicePoint()`. Ingen af disse medlemmer foretager en adgangskontrol, så alle virker i verdensscripts, propscripts og avatarscripts.

| Medlem | Returværdi |
| --- | --- |
| `Transform GetPointTransform()` | Punktets transform på avataren eller `null`, mens ingen avatar er indlæst (se nedenfor) |
| `Vector3 GetPointPosition()` | Position i verdensrummet |
| `Vector3 GetLocalPointPosition()` | Position i forhold til objektet, punktet er knyttet til (hovedknoglen for synspunktet, knoglen valgt i Voice Parent for stemmepunktet, avatarens rodobjekt på en ikke-humanoid avatar) |
| `Vector3 GetRelativePointPosition()` | Position i verdensrummet minus avatarens rodposition (spillerobjektets position, mens ingen avatar er indlæst), uden rotation |
| `Quaternion GetPointRotation()` | Rotation i verdensrummet |
| `Quaternion GetLocalPointRotation()` | Rotation i forhold til objektet, punktet er knyttet til |
| `Quaternion GetRelativePointRotation()` | Rotation i forhold til avatarens rodrotation (spillerobjektets rotation, mens ingen avatar er indlæst) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Punktets akser i verdensrummet |

Når en avatar indlæses, placerer spillet synspunktet på avatarens hovedknogle i avatarens synsposition og drejer det, så det peger fremad i samme retning som avataren i hvile. Stemmepunktet sidder på den knogle, der er valgt i Voice Parent, i avatarens stemmeposition. Begge punkter følger deres knogle, så synspunktet følger hovedknoglens lodrette hældning. Brug selve kameraet via `Camera.main`, hvis sigtet skal flugte med sigtekornet i skrivebordstilstand (se [CVR-kameraer](cvr-camera.md#the-players-view-cameramain)).

En avatar, der ikke er sat op som Humanoid, har ingen hovedknogle, så spillet knytter begge punkter til avatarens rodobjekt i avatarens syns- og stemmeposition. `GetPointTransform()` returnerer stadig en transform, men punktet drejer kun med avatarens rodobjekt, så dets fremadvektor aldrig hælder lodret.

Når din klient viser en anden spiller som spillerens [Lookalike](/avatars/lookalikes) eller reservefiguren (avataren indlæses, er skjult på grund af afstand, er blokeret eller kunne ikke indlæses), aflæser alle læsemetoder på nær `GetPointTransform()` erstatningsfigurens syns- eller stemmepunkt, som følger figurens hoved. De lokale værdier er dermed relative til figurens hoved. `GetPointTransform()` returnerer fortsat punktet på selve avataren, dvs. den skjulte avatars punkt, så længe avataren er indlæst, og `null`, når ingen avatar længere er indlæst.

Når en spillers avatar registreres som generisk over netværket, ser andre spillere spillets generiske erstatningsfigur i stedet for en humanoid Lookalike eller reservefiguren. Hvis avatarens indlæsning mislykkes, vises den røde reservefigur dog stadig. Den generiske erstatningsfigur har intet syns- eller stemmepunkt, så læsemetoderne aflæser den skjulte avatars punkt, så længe avataren er indlæst, og ellers et punkt 1,6 m over spillerobjektet med samme rotation som spillerobjektet. Det samme punkt 1,6 m over spillerobjektet bruges for en anden spiller, som hverken har en indlæst avatar, en Lookalike eller en reservefigur.

For dig selv er reservefiguren, som du bruger under indlæsning af din avatar eller efter mislykket indlæsning eller blokering, og din Lookalike under forhåndsvisning sat op som en avatar. Dine punkter og `GetPointTransform()` følger derfor disse figurer. Punkternes transformer ligger uden for dit eget indhold, så de kan aflæses, men ikke flyttes.

## Prop [#prop]

`CVR.Prop` repræsenterer en prop, der er spawnet i instansen.

| Medlem | Returværdi eller virkning | Virker i | Bemærkninger |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Alle props i instansen | alle | Et element er `null`, når den pågældende prop ikke har et indlæst objekt på denne klient, f.eks. under hentning eller efter at spilleren har skjult den |
| `static Prop GetCurrentProp()` | I et propscript, den prop, scriptet kører på | alle | `null` i verdensscripts og avatarscripts |
| `Player GetSpawner()` | Spilleren, der spawnede proppen | alle | `null`, når spilleren ikke er i instansen |
| `string GetName()` | Proppens navn ved udgivelsen | alle | |
| `string GetContentId()` | Proppens indholds-id | alle | |
| `GameObject GetRootObject()` | Proppens rodobjekt | alle | Skrivebeskyttet, medmindre det er din egen prop |
| `Transform GetRootTransform()` | Proppens rodtransform | alle | Skrivebeskyttet, medmindre det er din egen prop |
| `void Destroy()` | Fjerner proppen | verden, prop | I et propscript må kun kopien hos spilleren, der spawnede proppen, kalde metoden. Alle andre kopier får en undtagelse. Se nedenfor |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Får alle proppens collidere til at ignorere de angivne lag | verden, prop | Virker på alle props, men kun på denne klient. Erstatter listen over udeladte lag på hver collider |
| `LayerMask GetCollisionExcludeLayers()` | Den senest angivne lagmaske via dette API | alle | `0`, indtil masken angives |
| `void ResetCollisionExcludeLayers()` | Fjerner alle udeladte lag på hver collider på proppen | verden, prop | Tømmer maskerne helt |

Virkningen af `Destroy()` afhænger af, hvem der spawnede proppen. Hvis spilleren ved denne computer spawnede den, slettes proppen for alle. Andre props skjules kun på denne klient, ligesom når spilleren vælger Hide i menuen. Props, der er en del af verdenen eller er spawnet af spillet, berøres ikke. Et verdensscript kører på alle klienter, så et kald til `Destroy()` på alle klienter sletter proppen, fordi klienten hos spilleren, der spawnede den, fjerner den for alle.

Dette propscript fjerner sin egen prop efter et minut. Kun kopien hos spilleren, der spawnede proppen, handler, fordi kun den kopi må kalde `Destroy()`:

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

`CVR.Portal` repræsenterer en portal i instansen. Scriptet modtager portaler i `OnPortalCreated(Portal portal)` og `OnPortalDestroyed(Portal portal)`, se [Hændelser](../events.md).

| Medlem | Returværdi eller virkning | Virker i | Bemærkninger |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Spilleren, der placerede den | alle | `null`, når portalen er forsvundet, eller spilleren ikke er i instansen |
| `GameObject RootObject { get; }` | Portalens rodobjekt | alle | `null`, når portalen er forsvundet |
| `Transform RootTransform { get; }` | Portalens rodtransform | alle | `null`, når portalen er forsvundet |
| `Vector3 GetPosition()` | Portalens position | alle | `Vector3.zero`, når portalen er forsvundet |
| `Quaternion GetRotation()` | Portalens rotation | alle | `Quaternion.identity`, når portalen er forsvundet |
| `void SetPosition(Vector3 position)` | Flytter portalen | verden, prop | Virker på alle portaler, men kun på denne klient. Ignoreres, når portalen er forsvundet |
| `void SetRotation(Quaternion rotation)` | Drejer portalen | verden, prop | Samme vilkår som `SetPosition` |
| `bool IsAnchored()` | Om portalen er knyttet til et overordnet objekt | alle | Normalt kun sandt for portaler, der er placeret i verdenen med CCK |

En `Portal` bliver i modsætning til de andre typer aldrig lig `null` ved sammenligning, efter at portalen er lukket. Kontrollér det med `portal.RootObject == null`.

## Networking [#networking]

`Networking` sender byte mellem kopierne af dit script på forskellige klienter. Siden [Netværk](../networking.md) beskriver levering, budgetter og modeller for styring.

| Medlem | Returværdi eller virkning | Virker i | Bemærkninger |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Sætter en besked til samme indhold på andre klienter i kø | alle | Hvis `playerIds` er `null` eller et tomt array, sendes beskeden til alle andre. I en liste springes dit eget id og id'er for spillere, der ikke er i instansen, over. Hvis ingen id'er er tilbage, sendes intet |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Samme funktion, som sender `writer.Span` | alle | Se [BufferReader og BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Din hændelsesmetode, `void (Player sender, Span<byte> message)` | alle | Et almindeligt delegatfelt. Tilføj din hændelsesmetode med `+=`, fordi `=` erstatter de metoder, dine øvrige scriptkomponenter har tilføjet. Spannet er kun gyldigt under kaldet, så kopiér de data, du vil beholde |
| `static bool WillMessageBeDropped(int messageSize)` | Om en besked af den angivne størrelse ville blive kasseret nu | alle | |
| `static float NetworkCloggedPercentage()` | Hvor stor en del af sendebudgettet for kortvarig spidsbelastning der er i brug | alle | En brøk fra 0 til 1, angivet uden omregning til procent |
| `static int Ping { get; }` | Tur-retur-tiden til spilserveren i millisekunder | alle | |
| `static Player GetInstanceOwner()` | Ingen gyldig spiller | alle | Pladsholder i dette build. Returværdien er aldrig lig nogen spiller ved sammenligning. Brug modellen med det laveste netværks-id på siden [Netværk](../networking.md) |
| `static long GetServerStartTime()` | `0` | alle | Pladsholder i dette build |
| `static long GetServerUptime()` | Den aktuelle Unix-tid i millisekunder | alle | Fordi starttidspunktet er `0` |

Spillet kasserer beskeder på over 8113 byte og beskeder, der ville få din kø til at overstige 262144 byte, uden at give en fejl. Det samme gælder alt, hvad du sender, mens klienten ikke er forbundet. `SendType` har værdierne `Unreliable`, `UnreliableSequenced` og `Reliable`. Det aktuelle klientbuild sender `UnreliableSequenced` på samme måde som `Unreliable`. Med `loopback: true` kører din egen `OnReceiveMessage` også med det samme, med dig som afsender og uden at gå gennem netværket.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` giver oplysninger om selve scriptet og om objekter. Ingen af klassens medlemmer foretager en adgangskontrol.

| Medlem | Returværdi | Bemærkninger |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` eller `Avatar`, alt efter hvilken indholdstype du har bygget til | Fastlægges under build og har derfor ingen omkostning under kørsel |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` for dit eget indhold, `ExternalContent` for alt andet, `None` for et prefabasset | Kontrollér værdien, før du ændrer et objekt, du ikke selv har oprettet. Et slettet objekt beholder den tidligere værdi, så kontrollér først med `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` på klienten hos spilleren, der spawnede proppen, `Other` på alle andres klienter. Verden: `Any`. Avatar: `None` i dette build | En verden får `Any`, selv om kommentaren i CCK siger `Self`. Brug `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` i kode, der deles mellem verdener og props |

Værdierne er `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4, dernæst `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3 samt `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` tilføjer `bool IsDestroyed(this object obj)`, som returnerer sandt, når objektet ikke længere findes. Metoden foretager samme kontrol som `obj == null`. Det ser ud til at være muligt at tilføje en af dine egne `WasmBehaviour`-klasser med `GameObject.AddComponent<T>()`, men kaldet udløser en undtagelse i det aktuelle klientbuild (se [API'er uden bindinger](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` virker i spillet og stopper alle scripts i din verden eller i den pågældende kopi af din prop eller avatar på denne klient, indtil indholdet indlæses igen. Metoden findes kun i buildets API, så placér kaldet inden for `#if CVR_SCRIPTING_ENVIRONMENT`, ellers mislykkes kompileringen i Unity (se [Grænser](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` er beregnet til at beskrive den aktuelle verden. Alle tre medlemmer har kun bindinger til verdensscripts, og ingen er implementeret i det aktuelle klientbuild. Kaldet udløser en undtagelse, og scriptet modtager en `WasmRemoteException` med meddelelsen "The method or operation is not implemented." En `catch (NotImplementedException)` fanger aldrig undtagelsen. Fang `Exception`.

| Medlem | Tilsigtet returværdi |
| --- | --- |
| `static World GetCurrentWorld()` | Den aktuelle verden |
| `string Name { get; }` | Verdenens navn |
| `string ContentId { get; }` | Verdenens indholds-id |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` skjuler props eller andre spillere for den lokale spiller. Begge medlemmer virker kun i verdensscripts. I props og avatarer har de ingen virkning. Siden [Verdensindstillinger](world-settings.md) beskriver, hvad spilleren ser.

| Medlem | Virkning |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` fjerner dine egne props, skjuler alle andres og forhindrer spawning på denne klient |
| `static void SetPlayerVisibility(bool visibility)` | `false` skjuler alle andre spillere på denne klient |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` beder spilleren om adgang til bruger-id'er og fillager. Anmodninger virker kun i verdensscripts. På siden [Verdenstilladelser](../world-permissions.md) kan du se dialogen, og hvor valgene gemmes.

| Medlem | Type og standardværdi | Betydning |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` returnerer de faktiske id'er |
| `FileStorageApiAllowed` | `bool`, `false` | Kald til `FileStorage` virker |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` kan læse filer, spilleren har placeret i verdenens lagermappe. I det aktuelle klientbuild kræves tilladelsen også for at oprette nye filer, se [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Lagerkvote i byte (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Reserveret. Det aktuelle klientbuild har intet HTTP-API |
| `HttpAllowedDomains` | `string[]`, `null` | Reserveret. Hvert element skal begynde med `https://`, ellers udløser `Request` en undtagelse |
| `static WorldPermissions CurrentPermissions { get; }` | | Spillerens tildelte tilladelser, opdateret inden `OnWorldPermissionsChanged` kører |
| `static void Request(WorldPermissions permissions)` | | Viser dialogen højst én gang pr. indlæsning af verdenen og kun hvis anmodningen afviger fra spillerens tidligere valg |

Spillerens svar kommer i `void OnWorldPermissionsChanged(WorldPermissions permissions)`, som kører på alle verdenens scriptkomponenter, også de deaktiverede. Hvis argumentet ikke er nødvendigt, virker `void OnWorldPermissionsChanged()` også.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` læser og skriver filer, der tilhører denne verden på spillerens computer. Klassen virker kun i verdensscripts, og alle kald undtagen `GetTotalCapacity()` udløser en undtagelse, indtil spilleren har givet tilladelse til fillager, med meddelelsen `File Storage API is currently not permitted.` Siden [Fillager](../file-storage.md) gennemgår filnavne, kvoter og fejl.

| Medlem | Returværdi eller virkning |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Hele filen. Udløser en undtagelse, hvis filen ikke findes, så kontrollér først med `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` byte fra `offset` eller en tom fil, når området strækker sig ud over filens slutning |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Erstatter filens indhold med `bytes` eller opretter filen (se nedenfor) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Beregnet til at skrive `bytes` ved `offset` i en eksisterende fil. I det aktuelle klientbuild overskriver `offset` 0 begyndelsen af filen og bevarer resten, mens enhver værdi for `offset` over 0 føjer `bytes` til slutningen af hele filen. Udløser en undtagelse, hvis der endnu ikke findes en fil med navnet. Hvis du vil ændre byte midt i filen, skal du læse filen, ændre dem og skrive hele filen tilbage med `WriteFile(string, Span<byte>)` (se [Fillager](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Sletter filen |
| `static void RenameFile(string oldFileName, string newFileName)` | Omdøber filen. Har ingen virkning, hvis den gamle fil mangler, og udløser en undtagelse, hvis det nye navn allerede findes |
| `static bool FileExists(string fileName)` | Om filen findes |
| `static string[] GetFiles()` | Navnene på verdenens filer |
| `static int GetFileSize(string fileName)` | Filens størrelse på disken. For filer, verdenen selv har skrevet, medregnes et lille filhoved, så størrelsen er større end datamængden |
| `static long GetTotalSize()` | Hvor mange byte verdenens filer optager på disken |
| `static long GetTotalCapacity()` | Den lagerkvote, spilleren har tildelt, i byte |

I det aktuelle klientbuild kan et filnavn, der endnu ikke har en tilhørende fil, kun slås op, hvis spilleren også har givet tilladelsen `FileStorageReadRawFiles`. Uden tilladelsen udløser `WriteFile` og `RenameFile` med et nyt filnavn samt `ReadFile`, `GetFileSize` og `DeleteFile` med et manglende filnavn en `ArgumentNullException`. Anmod derfor om `FileStorageReadRawFiles` sammen med `FileStorageApiAllowed`, og kontrollér med `FileExists`, inden du læser. Siden [Fillager](../file-storage.md) beskriver alle afvigelserne.

`CVRFile` har medlemmerne `int Length` og `Bytes`. `Bytes` er et `Span<byte>` i buildet og et `byte[]` i Unity, så brug det som et span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), hvilket kan kompileres i begge tilfælde.

## CVRInput og øvrige typer [#cvrinput-and-the-rest]

`CVR.CVRInput` aflæser den lokale spillers bevægelse, blikretning og knapper og lader et verdensscript tilsidesætte dem. Typen har sin egen side, [CVR-input](cvr-input.md). `CVR.CVRClone` og `CVR.CVRCamera` findes i visse udgaver af API'et, men kan ikke bruges i dette build, se [API'er uden bindinger](not-exposed.md#in-the-module-but-not-callable) og [CVR-kameraer](cvr-camera.md).

## Relaterede sider [#related]

[API-reference](index.md) forklarer reglen om eget indhold, og hvad der sker, når et kald mislykkes. [Typereference](/wasm/api/types/) har en side for hver type med statusmærker for tilgængelighed, og [Tilladelser](../permissions.md) gennemgår adgangskontrollen mere detaljeret.
