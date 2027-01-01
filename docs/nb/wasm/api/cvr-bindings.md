---
title: CVR-API
description: "ChilloutVRs WASM-API etter type (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage og flere) med signaturer og bruksområder."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "f0fec2f7b4db"
---

Med typene i ChilloutVR-API-et kan skriptet finne spillere, propper, avatarer og portaler, flytte den lokale spilleren, sende nettverksmeldinger og lagre filer. For hvert medlem finner du C#-signaturen, hva det returnerer eller gjør, hvilke innholdstyper det fungerer i, og det du trenger å vite for å bruke det.

Tabellene gjelder CCK 4.0.3-Preview.2-WASM (CCK WASM-modul 0.0.86) sammen med spillbuilden public-scripting fra 2027-01-01 (build 27823568).

## Tabellforklaring [#reading-the-tables]

Kolonnen Fungerer i viser hvor kallet har virkning. «alle» betyr verdensskript, propskript og avatarskript. «verden, prop» betyr at medlemmet kontrollerer tilgangen. Kallet fungerer i verdener og propper, men kaster et unntak i avatarskript fordi disse mangler en eier i den gjeldende spillbuilden og alle tilgangskontroller krever en eier (se [Eget innhold](index.md#your-own-content)). «verden» betyr bare verdensskript. I en prop eller avatar kompileres kallet fortsatt, men det har ingen virkning og returnerer en standardverdi.

Et kall virker på din egen klient. Spillet sender bare endringen til andre spillere der tabellen angir det. Verdensskript kjører imidlertid på alle klienter i instansen, og propskript på alle klienter som tillater at de kjører. En kodelinje som endrer noe ved den lokale spilleren (gjenoppliving, teleportering, fart), påvirker dermed alle spillerne hvis klienter kjører den. Hvis bare én spiller skal påvirkes, må skriptet sjekke dette først, for eksempel med `player == LocalPlayer.PlayerObject` i en triggerhendelse eller `WasmUtils.GetOwnerContext()` i en prop.

`Player`, `Prop`, `Avatar` og de andre objektene er referanser til objekter i spillet. To referanser til samme spiller gir likhet ved sammenligning med `==`. En referanse til noe som er borte (en spiller som har forlatt instansen eller en prop som er slettet), gir likhet ved sammenligning med `null`. Feil kommer til skriptet som unntak med spillets feilmelding. Se [Kall som ikke fungerer i gjeldende kontekst](index.md#when-a-call-does-not-work-where-you-are).

Legg inn både `using CVR;` og `using WasmScripting;` øverst i skriptene dine. `Networking` og `SendType` ligger i `WasmScripting` når Unity kompilerer skriptet, og i `CVR` når CCK bygger det. Et fullstendig kvalifisert navn gir derfor feil i én av kompileringene.

## Player [#player]

`CVR.Player` representerer én spiller i instansen, enten deg selv eller en annen spiller.

| Medlem | Resultat eller virkning | Fungerer i | Merknader |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Alle spillere i instansen | alle | Spillerne på andre klienter kommer først, den lokale spilleren sist |
| `static Player[] GetRemotePlayers()` | Alle unntatt den lokale spilleren | alle | |
| `string GetUserId()` | Spillerens bruker-ID | verden, prop | `00000000-0000-0000-0000-000000000000` med mindre spilleren har gitt den gjeldende verdenen tillatelsen `AccessUserIdentity`, se nedenfor |
| `string GetUsername()` | Spillerens visningsnavn | verden, prop | Krever ingen tillatelse |
| `short GetNetworkId()` | ID-en som brukes til å adressere nettverksmeldinger til spilleren | alle | Send denne verdien i stedet for `Player`-objektet når andre klienter skal vite hvilken spiller skriptet mener |
| `GameObject GetGameObject()` | Spillerens rotobjekt | alle | Skrivebeskyttet fordi det ligger utenfor skriptets eget innhold |
| `AvatarPoint GetViewPoint()` | Avatarens synspunkt | alle | Se [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Punktet spillerens stemme kommer fra | alle | Hodet, en hånd eller hoftene, avhengig av avatarens Voice Parent-innstilling |
| `float GetInitialHeight()` | Avatarens øyehøyde ved opplasting, i meter | alle | 1,8 for en spiller på en annen klient når avataren ikke er lastet inn |
| `float GetCurrentHeight()` | Gjeldende øyehøyde over spillerens føtter, i meter | alle | Endres når spilleren setter seg på huk, legger seg ned eller skalerer avataren |
| `Vector3 GetGravity()` | Tyngdekraften som virker på spilleren | alle | Omfatter også tyngdefelt |
| `Avatar GetWornAvatar()` | Spillerens avatar | alle | `null` så lenge spillerens avatar ikke er lastet inn på din klient. Det gjelder under nedlasting eller behandling, mens avataren venter på spilleren som bruker den, når filtre eller egenmoderering blokkerer avataren eller tvinger fram spillerens Lookalike, ved innlastingsfeil eller hvis spillet har lastet ut avataren etter at avstand eller grensen for antall viste avatarer har holdt den skjult i 60 sekunder (standardverdien). I mellomtiden vises spillerens Lookalike, reservefiguren eller, for en generisk avatar, den generiske erstatningsmodellen. For den lokale spilleren er resultatet `null` mens avataren lastes inn, etter en innlastingsfeil eller blokkering og under forhåndsvisning av egen Lookalike. Før 2026.6.0 returnerte en blokkert avatar eller en avatar med innlastingsfeil spillets reserveavatar |
| `Prop[] GetSpawnedProps()` | Propper den lokale spilleren har satt ut | alle | Returnerer egne propper uansett hvilken spiller metoden kalles på. En oppføring er `null` mens proppen lastes inn |
| `void SetOriginPosition(Vector3 targetPos)` | Ingenting | verden, prop | Ikke implementert i den gjeldende spillbuilden. Kallet kaster et unntak, og skriptet mottar `WasmRemoteException` med meldingen "The method or operation is not implemented." Bruk `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Ingenting | verden, prop | Ikke implementert i den gjeldende spillbuilden. Kallet kaster et unntak, og skriptet mottar `WasmRemoteException` med meldingen "The method or operation is not implemented." Bruk `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` følger spillerens valg for verdenen spilleren befinner seg i, også i propskript. I skriptets `OnWorldPermissionsChanged` rett etter at spilleren har godtatt forespørselen, returnerer metoden fortsatt den tomme ID-en. Spillet tar først i bruk det nye valget etter at det har kalt skriptene. Les derfor ID-en senere, for eksempel i neste `Update`. Se [Verdenstillatelser](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` er en statisk klasse for spilleren på denne klienten. Bevegelse og fysikk styres gjennom `LocalPlayer.CharacterController`, som er beskrevet under [LocalPlayer.CharacterController](character-controller.md).

| Medlem | Resultat eller virkning | Fungerer i | Merknader |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | Den lokale spilleren som et `Player`-objekt | alle | Sammenlign med `==` for å finne den lokale spilleren i hendelser og lister |
| `static float GetPlaySpaceScale()` | Avatarens høyde delt på spillerens faktiske høyde i VR, eller på 1,6 m i skrivebordsmodus | alle | |
| `static Vector3 GetPlaySpaceOffset()` | Hodesettets avstand fra midten av spilleområdet langs gulvet i VR | alle | `Vector3.zero` i skrivebordsmodus |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Skjuler hodet på den lokale avataren i bildet fra `camera` | verden, prop | Kameraet må ligge i skriptets eget innhold. Send inn `false` for å vise hodet igjen |
| `static void Respawn()` | Flytter den lokale spilleren til ett av verdenens startpunkter | verden, prop | Følger verdenens regel for valg av startpunkt og radius rundt startpunktet, får spilleren opp fra et eventuelt sete, lar åpne menyer forbli åpne og utløser `OnPlayerRespawned` |

`Respawn()` og alle setterne i `CharacterController` påvirker spilleren på klienten som kjører kodelinjen. I en prop gjelder det alle spillere hvis klienter kjører propskriptet (som standard spilleren som satte ut proppen, og vedkommendes venner). En prop som kaller `LocalPlayer.Respawn()` i `Start`, gjenoppliver derfor alle disse spillerne. Eldre skript som kaller `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` eller `IgnoreCollision`, må bruke variantene i `LocalPlayer.CharacterController`.

## Avatar [#avatar]

`CVR.Avatar` representerer en avatar som er lastet inn i instansen. Unity har også en klasse med navnet `Avatar`, så i et skript med både `using CVR;` og `using UnityEngine;` må du skrive `CVR.Avatar`. Ellers mislykkes byggingen med CS0104.

| Medlem | Resultat eller virkning | Fungerer i | Merknader |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Alle innlastede avatarer, inkludert den lokale avataren | alle | |
| `static Avatar GetCurrentAvatar()` | I et avatarskript, avataren skriptet kjører på | alle | `null` i verdensskript og propskript |
| `Player GetWearer()` | Spilleren som bruker avataren | alle | `null` hvis ingen bruker den |
| `string GetName()` | Avatarens publiserte navn | alle | |
| `string GetContentId()` | Avatarens innholds-ID | alle | |
| `GameObject GetRootObject()` | Avatarens rotobjekt | alle | Skrivebeskyttet |
| `Transform GetRootTransform()` | Avatarens rottransform | alle | Skrivebeskyttet |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Får alle avatarens collidere til å ignorere de angitte lagene | verden, prop | En hvilken som helst avatar, bare på denne klienten. Erstatter hver colliders egne ekskluderte lag, også for inaktive collidere |
| `LayerMask GetCollisionExcludeLayers()` | Lagmasken sist satt gjennom dette API-et | alle | `0` til noe setter masken. Metoden leser ikke colliderne |
| `void ResetCollisionExcludeLayers()` | Tømmer masken for ekskluderte lag på alle avatarens collidere | verden, prop | Fjerner alle ekskluderte lag, også de avataren hadde ved opplasting |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` representerer et sporet punkt på en spillers avatar. Hent et slikt punkt med `Player.GetViewPoint()` eller `Player.GetVoicePoint()`. Ingen av medlemmene kontrollerer tilgangen, så alle fungerer i verdensskript, propskript og avatarskript.

| Medlem | Resultat |
| --- | --- |
| `Transform GetPointTransform()` | Punktets transform på avataren, eller `null` når ingen avatar er lastet inn (se nedenfor) |
| `Vector3 GetPointPosition()` | Posisjon i verdenskoordinater |
| `Vector3 GetLocalPointPosition()` | Posisjon i forhold til objektet punktet er festet til (hodebeinet for synspunktet, beinet valgt i Voice Parent for stemmepunktet, avatarens rotobjekt på en ikke-humanoid avatar) |
| `Vector3 GetRelativePointPosition()` | Posisjonen i verdenskoordinater minus posisjonen til avatarens rotobjekt (spillerobjektets posisjon når ingen avatar er lastet inn), uten rotasjon av resultatet |
| `Quaternion GetPointRotation()` | Rotasjon i verdenskoordinater |
| `Quaternion GetLocalPointRotation()` | Rotasjon i forhold til objektet punktet er festet til |
| `Quaternion GetRelativePointRotation()` | Rotasjon i forhold til rotasjonen til avatarens rotobjekt (spillerobjektets rotasjon når ingen avatar er lastet inn) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | Punktets akser i verdenskoordinater |

Når spillet laster inn en avatar, plasserer det synspunktet på hodebeinet der avatarens synsposisjon er angitt. Punktet orienteres slik at framoverretningen samsvarer med avatarens framoverretning i hvilepositur. Stemmepunktet plasseres på beinet valgt i Voice Parent, ved den angitte stemmeposisjonen. Begge punktene følger hvert sitt bein, slik at synspunktet vipper opp og ned i samme grad som hodebeinet. Synspunktet er uavhengig av kameraet. Bruk `Camera.main` når sikteretningen må samsvare med trådkorset i skrivebordsmodus (se [CVR-kameraer](cvr-camera.md#the-players-view-cameramain)).

På en ikke-humanoid avatar finnes det ikke noe hodebein. Spillet fester derfor begge punktene til avatarens rotobjekt ved avatarens synsposisjon og stemmeposisjon. `GetPointTransform()` returnerer fortsatt en transform, men punktet roterer bare med rotobjektet, slik at framovervektoren aldri vipper opp eller ned.

Mens klienten viser en annen spiller med spillerens [Lookalike](/avatars/lookalikes) eller reservefiguren (avataren lastes inn, er skjult på grunn av avstand, er blokkert eller kunne ikke lastes inn), leser alle lesemetodene unntatt `GetPointTransform()` synspunktet eller stemmepunktet på figuren som vises. Punktet følger figurens hode, og de lokale verdiene er relative til dette hodet. `GetPointTransform()` returnerer fortsatt punktet på selve avataren, altså punktet på den skjulte avataren så lenge den er lastet inn, og `null` når ingen avatar lenger er lastet inn.

Hvis avataren til en spiller synkroniseres over nettverket som en generisk avatar, ser andre spillere den generiske erstatningsmodellen i stedet for en humanoid Lookalike eller reservefigur. Hvis innlastingen av avataren mislykkes, vises likevel den røde reservefiguren. Den generiske erstatningsmodellen har verken synspunkt eller stemmepunkt. Lesemetodene bruker derfor punktet på den skjulte avataren så lenge den er lastet inn. Ellers bruker de et punkt 1,6 m over spillerobjektet med samme rotasjon som spillerobjektet. Det samme punktet 1,6 m over spillerobjektet brukes for en spiller på en annen klient som verken har en innlastet avatar, en Lookalike eller en reservefigur.

På den lokale spilleren er reservefiguren som brukes under innlasting eller etter en innlastingsfeil eller blokkering, og spillerens egen Lookalike under forhåndsvisning, satt opp som en avatar. Punktene og `GetPointTransform()` følger derfor disse figurene. Punktenes transformobjekter ligger utenfor skriptets eget innhold, så skriptet kan lese dem, men kan ikke flytte dem.

## Prop [#prop]

`CVR.Prop` representerer en prop som er satt ut i instansen.

| Medlem | Resultat eller virkning | Fungerer i | Merknader |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Alle propper i instansen | alle | En oppføring er `null` når proppen ikke har et innlastet objekt på denne klienten, for eksempel under nedlasting eller etter at spilleren har skjult den |
| `static Prop GetCurrentProp()` | I et propskript, proppen skriptet kjører på | alle | `null` i verdensskript og avatarskript |
| `Player GetSpawner()` | Spilleren som satte ut proppen | alle | `null` når spilleren ikke er i instansen |
| `string GetName()` | Proppens publiserte navn | alle | |
| `string GetContentId()` | Proppens innholds-ID | alle | |
| `GameObject GetRootObject()` | Proppens rotobjekt | alle | Skrivebeskyttet med mindre proppen er skriptets eget innhold |
| `Transform GetRootTransform()` | Proppens rottransform | alle | Skrivebeskyttet med mindre proppen er skriptets eget innhold |
| `void Destroy()` | Fjerner proppen | verden, prop | I et propskript kan bare kopien på klienten til spilleren som satte ut proppen, kalle metoden. Alle andre kopier får et unntak. Se nedenfor |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Får alle proppens collidere til å ignorere de angitte lagene | verden, prop | En hvilken som helst prop, bare på denne klienten. Erstatter hver colliders egne ekskluderte lag |
| `LayerMask GetCollisionExcludeLayers()` | Lagmasken sist satt gjennom dette API-et | alle | `0` til noe setter masken |
| `void ResetCollisionExcludeLayers()` | Tømmer masken for ekskluderte lag på alle proppens collidere | verden, prop | Fjerner alle ekskluderte lag |

Virkningen av `Destroy()` avhenger av hvem som satte ut proppen. Hvis den lokale spilleren satte den ut, fjernes proppen for alle. Andre propper skjules bare på denne klienten, på samme måte som når spilleren velger Hide i menyen. Metoden påvirker ikke propper som er en del av verdenen eller satt ut av spillet. Et verdensskript kjører på alle klienter, så et kall til `Destroy()` på alle klienter sletter proppen fordi klienten til spilleren som satte den ut, fjerner den for alle.

Dette propskriptet fjerner sin egen prop etter ett minutt. Bare kopien på klienten til spilleren som satte ut proppen, gjør noe, fordi bare den kan kalle `Destroy()`.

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

`CVR.Portal` representerer en portal i instansen. Skriptet mottar portaler i `OnPortalCreated(Portal portal)` og `OnPortalDestroyed(Portal portal)`, se [Hendelser](../events.md).

| Medlem | Resultat eller virkning | Fungerer i | Merknader |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | Spilleren som plasserte portalen | alle | `null` når portalen er borte eller spilleren ikke er i instansen |
| `GameObject RootObject { get; }` | Portalens rotobjekt | alle | `null` når portalen er borte |
| `Transform RootTransform { get; }` | Portalens rottransform | alle | `null` når portalen er borte |
| `Vector3 GetPosition()` | Portalens posisjon | alle | `Vector3.zero` når portalen er borte |
| `Quaternion GetRotation()` | Portalens rotasjon | alle | `Quaternion.identity` når portalen er borte |
| `void SetPosition(Vector3 position)` | Flytter portalen | verden, prop | En hvilken som helst portal, bare på denne klienten. Spillet ignorerer kallet når portalen er borte |
| `void SetRotation(Quaternion rotation)` | Roterer portalen | verden, prop | Samme vilkår som for `SetPosition` |
| `bool IsAnchored()` | Om portalen er festet til et overordnet objekt | alle | Vanligvis bare sann for portaler som er plassert i verdenen med CCK |

En `Portal` skiller seg fra de andre typene ved at referansen aldri gir likhet med `null` etter at portalen er lukket. Bruk testen `portal.RootObject == null` for å sjekke om portalen er borte.

## Networking [#networking]

`Networking` sender byte mellom kopiene av skriptet på ulike klienter. [Nettverk](../networking.md) beskriver levering, nettverksbudsjetter og mønstre for fordeling av styringsrett.

| Medlem | Resultat eller virkning | Fungerer i | Merknader |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Legger en melding til samme innhold på andre klienter i kø | alle | Med `playerIds` satt til `null` eller en tom tabell går meldingen til alle andre. Hvis du oppgir en liste, hopper metoden over den lokale spillerens ID og ID-ene til spillere som ikke er i instansen. Hvis ingen gjenstår, sendes ingenting |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Samme virkning, med `writer.Span` som meldingsinnhold | alle | Se [BufferReader og BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | Skriptets hendelsesbehandler, `void (Player sender, Span<byte> message)` | alle | Et vanlig delegatfelt. Legg til hendelsesbehandleren med `+=`, siden `=` erstatter behandlerne andre skriptkomponenter har lagt til. Utsnittet av bufferen er bare gyldig under kallet, så kopier dataene du vil beholde |
| `static bool WillMessageBeDropped(int messageSize)` | Om en melding av denne størrelsen ville blitt forkastet nå | alle | |
| `static float NetworkCloggedPercentage()` | Hvor stor andel av budsjettet for sendetopper som er i bruk | alle | En andel fra 0 til 1, ikke en prosentverdi |
| `static int Ping { get; }` | Tur-retur-tiden til spillserveren i millisekunder | alle | |
| `static Player GetInstanceOwner()` | Ingen faktisk spiller | alle | Plassholder i denne builden. Resultatet gir aldri likhet med noen spiller. Bruk mønsteret med laveste nettverks-ID under [Nettverk](../networking.md) |
| `static long GetServerStartTime()` | `0` | alle | Plassholder i denne builden |
| `static long GetServerUptime()` | Gjeldende Unix-tid i millisekunder | alle | Fordi starttiden er `0` |

Spillet forkaster meldinger på mer enn 8113 byte og meldinger som ville økt meldingskøen til over 262144 byte, uten å gi noen feilmelding. Det samme skjer med alt du sender mens klienten er frakoblet. `SendType` har verdiene `Unreliable`, `UnreliableSequenced` og `Reliable`. I den gjeldende spillbuilden sendes `UnreliableSequenced` på samme måte som `Unreliable`. Med `loopback: true` kjører også skriptets egen `OnReceiveMessage` med én gang, med den lokale spilleren som avsender, uten at meldingen går over nettverket.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` gir informasjon om selve skriptet og om objekter. Ingen av medlemmene kontrollerer tilgangen.

| Medlem | Resultat | Merknader |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` eller `Avatar`, avhengig av hvilken innholdstype skriptet ble bygd for | Verdien bestemmes under bygging, så den har ingen kostnad under kjøring |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` for skriptets eget innhold, `ExternalContent` for alt annet og `None` for en prefab-ressurs | Sjekk verdien før du endrer et objekt du ikke opprettet. Et slettet objekt beholder sin tidligere verdi, så sjekk `== null` først |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` på klienten til spilleren som satte ut proppen, `Other` på alle andre klienter. Verden: `Any`. Avatar: `None` i denne builden | En verden får `Any`, selv om kommentaren i CCK sier `Self`. Bruk testen `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` i kode som brukes i både verdener og propper |

Verdiene er `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2 og `World` 4, `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2 og `Any` 3, samt `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2 og `Any` 3.

`WasmScripting.ProxyExtensions` legger til `bool IsDestroyed(this object obj)`, som returnerer sann når objektet ikke lenger finnes. Dette er samme test som `obj == null`. Det ser ut som om du kan legge til en av dine egne `WasmBehaviour`-klasser med `GameObject.AddComponent<T>()`, men kallet kaster et unntak i den gjeldende spillbuilden (se [API-er som ikke er tilgjengelige](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` fungerer i spillet. Metoden stanser alle skriptene i verdenen din, eller i denne kopien av proppen eller avataren din, på denne klienten til innholdet lastes inn igjen. Metoden finnes bare i API-et som brukes under bygging, så legg kallet innenfor `#if CVR_SCRIPTING_ENVIRONMENT` for å unngå kompileringsfeil i Unity (se [Grenser](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` er ment å beskrive den gjeldende verdenen. Alle tre medlemmene har bindinger bare for verdensskript, og ingen er implementert i den gjeldende spillbuilden. Kallet kaster et unntak, og skriptet mottar `WasmRemoteException` med meldingen "The method or operation is not implemented." En `catch (NotImplementedException)` fanger aldri opp dette unntaket. Fang opp `Exception`.

| Medlem | Tiltenkt returverdi |
| --- | --- |
| `static World GetCurrentWorld()` | Den gjeldende verdenen |
| `string Name { get; }` | Verdenens navn |
| `string ContentId { get; }` | Verdenens innholds-ID |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` skjuler propper eller andre spillere for den lokale spilleren. Begge medlemmene fungerer bare i verdensskript. I propper og avatarer har de ingen virkning. [Verdensinnstillinger](world-settings.md) beskriver hva spilleren ser.

| Medlem | Virkning |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` fjerner den lokale spillerens egne propper, skjuler alle andres og hindrer at nye propper settes ut på denne klienten |
| `static void SetPlayerVisibility(bool visibility)` | `false` skjuler alle andre spillere på denne klienten |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` ber spilleren om tilgang til bruker-ID-er og fillagring. Forespørsler fungerer bare i verdensskript. [Verdenstillatelser](../world-permissions.md) viser dialogen og hvor spillet lagrer valgene.

| Medlem | Type og standardverdi | Betydning |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` returnerer faktiske bruker-ID-er |
| `FileStorageApiAllowed` | `bool`, `false` | Kall til `FileStorage` fungerer |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` kan lese filer som spilleren har lagt i verdenens lagringsmappe. I den gjeldende spillbuilden kreves tillatelsen også for å opprette nye filer, se [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Lagringskvote i byte (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Reservert. Den gjeldende spillbuilden har ikke noe HTTP-API |
| `HttpAllowedDomains` | `string[]`, `null` | Reservert. Hver oppføring må begynne med `https://`, ellers kaster `Request` et unntak |
| `static WorldPermissions CurrentPermissions { get; }` | | Tillatelsene spilleren har gitt. Verdien oppdateres før `OnWorldPermissionsChanged` kjører |
| `static void Request(WorldPermissions permissions)` | | Viser dialogen høyst én gang per innlasting av verdenen og bare hvis forespørselen avviker fra spillerens tidligere valg |

Spillerens svar kommer i `void OnWorldPermissionsChanged(WorldPermissions permissions)`, som kjører på alle skriptkomponenter i verdenen, enten de er aktivert eller ikke. Hvis du ikke trenger argumentet, fungerer også `void OnWorldPermissionsChanged()`.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` leser og skriver filer som tilhører denne verdenen på spillerens datamaskin. Det fungerer bare i verdensskript. Fram til spilleren har gitt tillatelse til fillagring, kaster alle kall unntatt `GetTotalCapacity()` et unntak med meldingen `File Storage API is currently not permitted.` [Fillagring](../file-storage.md) beskriver filnavn, lagringskvoter og feil.

| Medlem | Resultat eller virkning |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Hele filen. Kaster et unntak hvis filen ikke finnes, så sjekk `FileExists` først |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` byte fra `offset`, eller en tom fil hvis intervallet går forbi slutten av filen |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Erstatter filen med `bytes` eller oppretter den (se nedenfor) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Er ment å skrive `bytes` ved `offset` i en eksisterende fil. I den gjeldende spillbuilden overskriver `offset` 0 begynnelsen av filen og beholder resten, mens enhver `offset` over 0 legger `bytes` til etter hele filens innhold. Kaster et unntak hvis filnavnet ikke finnes ennå. Hvis du vil endre byte midt i filen, les hele filen, endre verdiene og skriv tilbake hele filen med `WriteFile(string, Span<byte>)` (se [Fillagring](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Sletter filen |
| `static void RenameFile(string oldFileName, string newFileName)` | Endrer filnavnet. Har ingen virkning hvis den gamle filen mangler, og kaster et unntak hvis det nye navnet finnes |
| `static bool FileExists(string fileName)` | Om filen finnes |
| `static string[] GetFiles()` | Navnene på verdenens filer |
| `static int GetFileSize(string fileName)` | Filens størrelse på disk. For filer verdenen din har skrevet, omfatter størrelsen et lite filhode og er derfor større enn selve dataene |
| `static long GetTotalSize()` | Antall byte verdenens filer opptar på disk |
| `static long GetTotalCapacity()` | Lagringskvoten spilleren har gitt, i byte |

I den gjeldende spillbuilden finner spillet bare et navn som ennå ikke har en tilhørende fil, hvis spilleren også har gitt tillatelsen `FileStorageReadRawFiles`. Uten denne tillatelsen kaster `WriteFile` med et nytt navn, `RenameFile` med et nytt navn og `ReadFile`, `GetFileSize` eller `DeleteFile` med et filnavn som mangler, alle `ArgumentNullException`. Be derfor om `FileStorageReadRawFiles` sammen med `FileStorageApiAllowed`, og sjekk `FileExists` før du leser filen. [Fillagring](../file-storage.md) beskriver alle avvikene.

`CVRFile` har `int Length` og `Bytes`. `Bytes` er en `Span<byte>` i builden og en `byte[]` i Unity, så bruk verdien som et utsnitt av bufferen (`new BufferReader(file.Bytes)`, `file.Bytes.Length`). Da kompileres koden i begge tilfeller.

## CVRInput og øvrige API-er [#cvrinput-and-the-rest]

`CVR.CVRInput` leser den lokale spillerens bevegelser, blikkretning og knappetrykk og lar et verdensskript overstyre dem. Se [CVR-inndata](cvr-input.md). `CVR.CVRClone` og `CVR.CVRCamera` finnes i enkelte utgaver av API-et, men kan ikke brukes i denne builden. Se [API-er som ikke er tilgjengelige](not-exposed.md#in-the-module-but-not-callable) og [CVR-kameraer](cvr-camera.md).

## Relaterte sider [#related]

[API-referansen](index.md) forklarer regelen for eget innhold og hva som skjer når kall mislykkes. [Typereferansen](/wasm/api/types/) har en side per type med merker som viser hvor medlemmene er tilgjengelige. [Tillatelser](../permissions.md) beskriver tilgangskontrollene nærmere.
