---
title: CVR-API
description: "ChilloutVR WASM-API per type (Player, LocalPlayer, Avatar, Prop, Portal, Networking, World, FileStorage en meer), met signaturen en beschikbaarheid."
tags: [wasm, api, cvr]
source: "CVR.Player (Assembly-CSharp.dll)"
sourceHash: "f0fec2f7b4db"
---

Met deze ChilloutVR-typen kan een script spelers, props, avatars en portalen vinden, de lokale speler verplaatsen, netwerkberichten versturen en bestanden opslaan. Per API-element staat de C#-signatuur vermeld, met de retourwaarde of werking, de ondersteunde contenttypen en bijzonderheden voor de aanroep.

De tabellen gelden voor CCK 4.0.3-Preview.2-WASM (CCK WASM-module 0.0.86) in de spelbuild public-scripting van 2027-01-01 (build 27823568).

## Toelichting bij de tabellen [#reading-the-tables]

De kolom Beschikbaar in geeft aan waar een aanroep effect heeft. ‘Alle’ staat voor scripts in werelden, props en avatars. ‘Wereld, prop’ betekent dat het API-element een toegangscontrole uitvoert: in werelden en props werkt de aanroep, maar in avatarscripts leidt die tot een uitzondering. In de huidige spelbuild hebben avatarscripts namelijk geen eigenaar, terwijl elke controle een eigenaar vereist (zie [Eigen content](index.md#your-own-content)). ‘Wereld’ staat voor uitsluitend wereldscripts. In een prop of avatar compileert zo'n aanroep wel, maar heeft die geen effect en levert die een standaardwaarde op.

Een aanroep werkt op de lokale client. Alleen als de tabel dit uitdrukkelijk vermeldt, stuurt het spel iets naar andere spelers. Wereldscripts draaien echter op elke client in de instantie en propscripts op elke client die ze toestaat. Een regel die iets aan de lokale speler verandert (respawn, teleportatie, snelheid), heeft dus invloed op elke speler van wie de client deze regel uitvoert. Controleer eerst welke speler het betreft als de wijziging maar voor één speler bedoeld is, bijvoorbeeld met `player == LocalPlayer.PlayerObject` in een triggergebeurtenis of met `WasmUtils.GetOwnerContext()` in een prop.

`Player`, `Prop`, `Avatar` en de overige objecten zijn referenties naar objecten in het spel. Twee referenties naar dezelfde speler zijn gelijk bij vergelijking met `==`. Een referentie naar een verdwenen object (een speler die de instantie heeft verlaten of een verwijderde prop) is gelijk aan `null`. Het script ontvangt fouten als uitzonderingen met de foutmelding van het spel. Zie [Aanroepen die in de huidige context niet werken](index.md#when-a-call-does-not-work-where-you-are).

Plaats zowel `using CVR;` als `using WasmScripting;` bovenaan het script. `Networking` en `SendType` staan in `WasmScripting` wanneer Unity het script compileert en in `CVR` wanneer de CCK het bouwt. Een volledig gekwalificeerde naam werkt daardoor in een van beide gevallen niet.

## Player [#player]

`CVR.Player` vertegenwoordigt één speler in de instantie, de lokale speler of een andere speler.

| API-element | Retourwaarde of werking | Beschikbaar in | Opmerkingen |
| --- | --- | --- | --- |
| `static Player[] GetAllPlayers()` | Alle spelers in de instantie | alle | Eerst de andere spelers, als laatste de lokale speler |
| `static Player[] GetRemotePlayers()` | Alle spelers behalve de lokale speler | alle | |
| `string GetUserId()` | Het gebruikers-ID van de speler | wereld, prop | `00000000-0000-0000-0000-000000000000`, tenzij de speler de huidige wereld het recht `AccessUserIdentity` heeft gegeven (zie hieronder) |
| `string GetUsername()` | De weergavenaam van de speler | wereld, prop | Vereist geen afzonderlijk recht |
| `short GetNetworkId()` | Het ID waarmee netwerkberichten aan de speler worden geadresseerd | alle | Verstuur dit ID in plaats van het `Player`-object om aan andere clients door te geven om welke speler het gaat |
| `GameObject GetGameObject()` | Het hoofdobject van de speler | alle | Alleen-lezen, omdat het buiten de eigen content valt |
| `AvatarPoint GetViewPoint()` | Het kijkpunt van de avatar | alle | Zie [AvatarPoint](#avatarpoint) |
| `AvatarPoint GetVoicePoint()` | Het punt waar de stem van de speler vandaan komt | alle | Het hoofd, een hand of de heupen, afhankelijk van Voice Parent op de avatar |
| `float GetInitialHeight()` | De ooghoogte van de avatar zoals die is geüpload, in meters | alle | 1,8 voor een andere speler van wie de avatar nog niet is geladen |
| `float GetCurrentHeight()` | De huidige ooghoogte boven de voeten van de speler, in meters | alle | Verandert bij hurken, liggen en het schalen van de avatar |
| `Vector3 GetGravity()` | De zwaartekracht die op de speler werkt | alle | Inclusief zwaartekrachtzones |
| `Avatar GetWornAvatar()` | De avatar van de speler | alle | `null` zolang de avatar van die speler op de lokale client niet geladen is: tijdens het downloaden of verwerken, tijdens het wachten op de drager, bij blokkering of gedwongen weergave als Lookalike door kijkersfilters of zelfmoderatie, bij een mislukte laadpoging of nadat de avatar uit het geheugen is verwijderd omdat die 60 seconden (de standaardwaarde) door afstand of de limiet op zichtbare avatars verborgen bleef. Intussen verschijnt de Lookalike, de vervangende figuur of bij een Generic-avatar het generieke vervangende model. Voor de lokale speler is de retourwaarde `null` tijdens het laden van de avatar, na een mislukte laadpoging of blokkering en tijdens het bekijken van de eigen Lookalike. Vóór 2026.6.0 leverde een geblokkeerde of niet succesvol geladen avatar de vervangende avatar van het spel op |
| `Prop[] GetSpawnedProps()` | De props die de lokale speler heeft gespawnd | alle | Geeft altijd de eigen props terug, ongeacht de speler waarop de aanroep plaatsvindt. Een element is `null` zolang die prop nog laadt |
| `void SetOriginPosition(Vector3 targetPos)` | Geen retourwaarde | wereld, prop | In de huidige spelbuild nog niet geïmplementeerd: de aanroep leidt tot een `WasmRemoteException` met de melding "The method or operation is not implemented." Gebruik `LocalPlayer.CharacterController.SetPosition` |
| `void SetOriginRotation(Quaternion targetRot)` | Geen retourwaarde | wereld, prop | In de huidige spelbuild nog niet geïmplementeerd: de aanroep leidt tot een `WasmRemoteException` met de melding "The method or operation is not implemented." Gebruik `LocalPlayer.CharacterController.SetRotation` |

`GetUserId()` volgt ook in propscripts de keuze die de speler voor de huidige wereld heeft gemaakt. In `OnWorldPermissionsChanged` levert de aanroep direct na aanvaarding van het toestemmingsverzoek nog het lege ID op, omdat het spel de nieuwe keuze pas toepast nadat het de scripts heeft aangeroepen. Lees het ID later uit, bijvoorbeeld in de volgende `Update`. Zie [Wereldrechten](../world-permissions.md).

## LocalPlayer [#localplayer]

`CVR.LocalPlayer` is een statische klasse voor de speler op de lokale computer. Beweging en fysica zijn ondergebracht in `LocalPlayer.CharacterController`, met een eigen pagina: [LocalPlayer.CharacterController](character-controller.md).

| API-element | Retourwaarde of werking | Beschikbaar in | Opmerkingen |
| --- | --- | --- | --- |
| `static Player PlayerObject { get; }` | De lokale speler als `Player` | alle | Vergelijk met `==` om de lokale speler in gebeurtenissen en lijsten te herkennen |
| `static float GetPlaySpaceScale()` | De avatarhoogte gedeeld door de werkelijke lengte van de speler in VR, of door 1,6 m in desktopmodus | alle | |
| `static Vector3 GetPlaySpaceOffset()` | In VR, de horizontale verplaatsing van de headset ten opzichte van het midden van de speelruimte | alle | `Vector3.zero` in desktopmodus |
| `static void SetHeadHiddenCamera(Camera camera, bool hideHead)` | Verbergt het hoofd van de lokale avatar in het beeld van `camera` | wereld, prop | De camera moet tot de eigen content behoren. Geef `false` mee om het hoofd opnieuw zichtbaar te maken |
| `static void Respawn()` | Verplaatst de lokale speler naar een spawnpunt van de wereld | wereld, prop | Volgt de spawnregel en spawnradius van de wereld, laat de speler opstaan uit een zitplaats, laat geopende menu's open en activeert `OnPlayerRespawned` |

`Respawn()` en alle setters van `CharacterController` werken op de speler van wie de client de regel uitvoert. Bij een prop geldt dat voor elke speler van wie de client het propscript uitvoert (standaard de speler die de prop heeft gespawnd en diens vrienden). Een prop die `LocalPlayer.Respawn()` in `Start` aanroept, laat hen dus allemaal respawnen. Oudere scripts die `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation`, `SetImmobilized` of `IgnoreCollision` aanroepen, moeten de overeenkomstige functies van `LocalPlayer.CharacterController` gebruiken.

## Avatar [#avatar]

`CVR.Avatar` vertegenwoordigt een geladen avatar in de instantie. Unity heeft ook een klasse `Avatar`. Schrijf daarom in een script dat zowel `using CVR;` als `using UnityEngine;` bevat de naam als `CVR.Avatar`, anders mislukt de build met CS0104.

| API-element | Retourwaarde of werking | Beschikbaar in | Opmerkingen |
| --- | --- | --- | --- |
| `static Avatar[] GetAllAvatars()` | Alle geladen avatars, inclusief die van de lokale speler | alle | |
| `static Avatar GetCurrentAvatar()` | In een avatarscript, de avatar waarop het draait | alle | `null` in wereldscripts en propscripts |
| `Player GetWearer()` | De speler die de avatar draagt | alle | `null` als niemand de avatar draagt |
| `string GetName()` | De naam waaronder de avatar is gepubliceerd | alle | |
| `string GetContentId()` | Het content-ID van de avatar | alle | |
| `GameObject GetRootObject()` | Het hoofdobject van de avatar | alle | Alleen-lezen |
| `Transform GetRootTransform()` | De transform van het hoofdobject van de avatar | alle | Alleen-lezen |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Laat elke collider van de avatar de opgegeven lagen negeren | wereld, prop | Voor elke avatar, uitsluitend op de lokale client. Vervangt de eigen uitgesloten lagen van elke collider, ook van inactieve colliders |
| `LayerMask GetCollisionExcludeLayers()` | Het masker dat het laatst via deze API is ingesteld | alle | `0` totdat een aanroep het masker instelt. Leest de colliders zelf niet uit |
| `void ResetCollisionExcludeLayers()` | Verwijdert de uitgesloten lagen van alle colliders van de avatar | wereld, prop | Maakt de lijst leeg en herstelt de instellingen waarmee de avatar is geüpload dus niet |

## AvatarPoint [#avatarpoint]

`CVR.AvatarPoint` is een punt op de avatar waarvan het spel de beweging volgt. Het is beschikbaar via `Player.GetViewPoint()` of `Player.GetVoicePoint()`. Geen van de API-elementen voert een toegangscontrole uit, dus ze werken allemaal in wereldscripts, propscripts en avatarscripts.

| API-element | Retourwaarde |
| --- | --- |
| `Transform GetPointTransform()` | De transform van het punt op de avatar, of `null` zolang er geen avatar geladen is (zie hieronder) |
| `Vector3 GetPointPosition()` | Positie in het wereldcoördinatenstelsel |
| `Vector3 GetLocalPointPosition()` | Positie ten opzichte van het bovenliggende object van het punt (de bone van het hoofd voor het kijkpunt, de bone bij Voice Parent voor het stempunt, het hoofdobject bij een niet-humanoïde avatar) |
| `Vector3 GetRelativePointPosition()` | Positie in het wereldcoördinatenstelsel min de positie van het hoofdobject van de avatar (die van het spelerobject zolang er geen avatar geladen is), zonder rotatie |
| `Quaternion GetPointRotation()` | Rotatie in het wereldcoördinatenstelsel |
| `Quaternion GetLocalPointRotation()` | Rotatie ten opzichte van het bovenliggende object van het punt |
| `Quaternion GetRelativePointRotation()` | Rotatie ten opzichte van de rotatie van het hoofdobject van de avatar (die van het spelerobject zolang er geen avatar geladen is) |
| `Vector3 GetPointForward()`, `GetPointRight()`, `GetPointUp()` | De assen van het punt in het wereldcoördinatenstelsel |

Bij het laden van een avatar plaatst het spel het kijkpunt op de bone van het hoofd, op de kijkpositie van de avatar. De voorwaartse richting komt overeen met die van de avatar in rust. Het stempunt ligt op de bij Voice Parent opgegeven bone, op de stempositie. Beide punten bewegen mee met hun bone, waardoor het kijkpunt omhoog of omlaag kantelt voor zover de bone van het hoofd dat doet. Gebruik `Camera.main` om een richting te bepalen die exact met het richtkruis in desktopmodus overeenkomt (zie [CVR-camera’s](cvr-camera.md#the-players-view-cameramain)).

Bij een niet-humanoïde avatar ontbreekt de bone van het hoofd. Het spel plaatst beide punten daarom onder het hoofdobject van de avatar, op de kijkpositie en de stempositie. `GetPointTransform()` geeft nog steeds een transform terug, maar het punt draait alleen met het hoofdobject mee, waardoor de voorwaartse vector nooit omhoog of omlaag kantelt.

Zolang de lokale client een andere speler als diens [Lookalike](/avatars/lookalikes) of als vervangende figuur weergeeft (de avatar laadt, is door afstand verborgen of is geblokkeerd of kon niet worden geladen), lezen alle getters behalve `GetPointTransform()` het kijkpunt of stempunt van dat vervangende model uit. Dat punt volgt het hoofd ervan en de lokale waarden zijn dan relatief aan dat hoofd. `GetPointTransform()` blijft het punt op de avatar zelf teruggeven, dus het punt op de verborgen avatar zolang die geladen blijft en `null` zodra er geen avatar meer geladen is.

Bij een speler van wie de avatar over het netwerk als Generic-avatar wordt doorgegeven, zien andere spelers het generieke vervangende model van het spel in plaats van een humanoïde Lookalike of de vervangende figuur. Na een mislukte laadpoging verschijnt wel de rode vervangende figuur. Het generieke model heeft geen kijkpunt of stempunt, dus de getters lezen het punt van de verborgen avatar zolang die geladen blijft. Anders gebruiken ze een punt 1,6 m boven het spelerobject met de rotatie van dat object. Hetzelfde punt op 1,6 m hoogte geldt voor een andere speler zonder geladen avatar, Lookalike of vervangende figuur.

Voor de lokale speler zijn de vervangende figuur die tijdens het laden of na een mislukte laadpoging of blokkering verschijnt, en de Lookalike tijdens de eigen voorvertoning, ingericht als een avatar. De punten en `GetPointTransform()` volgen deze dan ook. De transforms van de punten vallen buiten de eigen content en zijn uitsluitend leesbaar.

## Prop [#prop]

`CVR.Prop` vertegenwoordigt een prop die in de instantie is gespawnd.

| API-element | Retourwaarde of werking | Beschikbaar in | Opmerkingen |
| --- | --- | --- | --- |
| `static Prop[] GetAllProps()` | Alle props in de instantie | alle | Een element is `null` wanneer de prop op de lokale client geen geladen object heeft, bijvoorbeeld tijdens het downloaden of nadat de speler de prop heeft verborgen |
| `static Prop GetCurrentProp()` | In een propscript, de prop waarop het draait | alle | `null` in wereldscripts en avatarscripts |
| `Player GetSpawner()` | De speler die de prop heeft gespawnd | alle | `null` als die speler niet in de instantie is |
| `string GetName()` | De naam waaronder de prop is gepubliceerd | alle | |
| `string GetContentId()` | Het content-ID van de prop | alle | |
| `GameObject GetRootObject()` | Het hoofdobject van de prop | alle | Alleen-lezen, behalve bij de eigen prop |
| `Transform GetRootTransform()` | De transform van het hoofdobject van de prop | alle | Alleen-lezen, behalve bij de eigen prop |
| `void Destroy()` | Verwijdert de prop | wereld, prop | In een prop mag alleen de kopie op de client van de speler die de prop heeft gespawnd de functie aanroepen. Bij elke andere kopie leidt de aanroep tot een uitzondering. Zie hieronder |
| `void SetCollisionExcludeLayers(LayerMask layerMask)` | Laat elke collider van de prop de opgegeven lagen negeren | wereld, prop | Voor elke prop, uitsluitend op de lokale client. Vervangt de eigen uitgesloten lagen van elke collider |
| `LayerMask GetCollisionExcludeLayers()` | Het masker dat het laatst via deze API is ingesteld | alle | `0` totdat een aanroep het masker instelt |
| `void ResetCollisionExcludeLayers()` | Verwijdert de uitgesloten lagen van alle colliders van de prop | wereld, prop | Maakt de lijst leeg |

De werking van `Destroy()` hangt af van wie de prop heeft gespawnd. Heeft de lokale speler die gespawnd, dan verdwijnt de prop voor iedereen. Elke andere prop wordt alleen op de lokale client verborgen, net als bij de keuze Hide in het menu. Props die deel uitmaken van de wereld of die het spel zelf heeft gespawnd, blijven staan. Een wereldscript draait op elke client, dus als elke client `Destroy()` aanroept, wordt de prop verwijderd. De client van de speler die de prop heeft gespawnd verwijdert die voor iedereen.

Dit propscript verwijdert de eigen prop na een minuut. Alleen de kopie op de client van de speler die de prop heeft gespawnd voert de handeling uit, omdat alleen die kopie `Destroy()` mag aanroepen:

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

`CVR.Portal` vertegenwoordigt een portaal in de instantie. Het script ontvangt portalen in `OnPortalCreated(Portal portal)` en `OnPortalDestroyed(Portal portal)`. Zie [Gebeurtenissen](../events.md).

| API-element | Retourwaarde of werking | Beschikbaar in | Opmerkingen |
| --- | --- | --- | --- |
| `Player Spawner { get; }` | De speler die het portaal heeft geplaatst | alle | `null` zodra het portaal verdwenen is of als die speler niet in de instantie is |
| `GameObject RootObject { get; }` | Het hoofdobject van het portaal | alle | `null` zodra het portaal verdwenen is |
| `Transform RootTransform { get; }` | De transform van het hoofdobject van het portaal | alle | `null` zodra het portaal verdwenen is |
| `Vector3 GetPosition()` | De positie van het portaal | alle | `Vector3.zero` zodra het portaal verdwenen is |
| `Quaternion GetRotation()` | De rotatie van het portaal | alle | `Quaternion.identity` zodra het portaal verdwenen is |
| `void SetPosition(Vector3 position)` | Verplaatst het portaal | wereld, prop | Voor elk portaal, uitsluitend op de lokale client. Een aanroep heeft geen effect zodra het portaal verdwenen is |
| `void SetRotation(Quaternion rotation)` | Draait het portaal | wereld, prop | Dezelfde voorwaarden als bij `SetPosition` |
| `bool IsAnchored()` | Of het portaal vastzit aan een bovenliggend object | alle | Normaal alleen waar voor portalen die met de CCK in de wereld zijn geplaatst |

Anders dan de overige typen is een `Portal` na het sluiten van het portaal nooit gelijk aan `null`. Controleer in plaats daarvan `portal.RootObject == null`.

## Networking [#networking]

`Networking` verstuurt bytes tussen de kopieën van het script op verschillende clients. [Netwerkcommunicatie](../networking.md) behandelt de aflevering, budgetten en patronen om te bepalen welke client de toestand beheert.

| API-element | Retourwaarde of werking | Beschikbaar in | Opmerkingen |
| --- | --- | --- | --- |
| `static void SendMessage(Span<byte> message, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Zet een bericht voor dezelfde content op andere clients in de wachtrij | alle | Bij `playerIds` met de waarde `null` of een lege array gaat het bericht naar alle andere spelers. In een lijst worden het eigen ID en ID's van afwezige spelers overgeslagen. Blijft er geen ID over, dan wordt niets verstuurd |
| `static void SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` | Hetzelfde, met `writer.Span` als bericht | alle | Zie [BufferReader en BufferWriter](buffer-reader-writer.md) |
| `static OnReceiveMessageEvent OnReceiveMessage` | De afhandelingsfunctie, `void (Player sender, Span<byte> message)` | alle | Een gewoon delegateveld: voeg de afhandelingsfunctie toe met `+=`, want `=` vervangt de afhandelingsfuncties die andere scriptinstanties hebben toegevoegd. De span is alleen geldig tijdens de aanroep, dus kopieer de gegevens die behouden moeten blijven |
| `static bool WillMessageBeDropped(int messageSize)` | Of een bericht van die grootte op dit moment zou worden verworpen | alle | |
| `static float NetworkCloggedPercentage()` | Welk deel van het burstbudget voor verzending in gebruik is | alle | Een fractie van 0 tot 1, geen percentage |
| `static int Ping { get; }` | De heen- en teruglooptijd naar de spelserver, in milliseconden | alle | |
| `static Player GetInstanceOwner()` | Geen echte speler | alle | Voorlopige functie in deze build: de retourwaarde is nooit gelijk aan een speler. Gebruik het patroon met het laagste netwerk-ID uit [Netwerkcommunicatie](../networking.md) |
| `static long GetServerStartTime()` | `0` | alle | Voorlopige functie in deze build |
| `static long GetServerUptime()` | De huidige Unix-tijd in milliseconden | alle | Omdat de starttijd `0` is |

Het spel verwerpt zonder foutmelding elk bericht dat langer is dan 8113 bytes of waardoor de wachtrij groter dan 262144 bytes zou worden. Dit geldt ook voor alle berichten die worden verstuurd terwijl de client geen verbinding heeft. `SendType` omvat `Unreliable`, `UnreliableSequenced` en `Reliable`. De huidige spelbuild verstuurt `UnreliableSequenced` op dezelfde manier als `Unreliable`. Met `loopback: true` wordt ook de eigen `OnReceiveMessage` direct uitgevoerd, met de lokale speler als afzender en zonder netwerkverkeer.

## WasmUtils [#wasmutils]

`WasmScripting.WasmUtils` geeft informatie over het script zelf en over objecten. Geen van de API-elementen voert een toegangscontrole uit.

| API-element | Retourwaarde | Opmerkingen |
| --- | --- | --- |
| `static CVRScriptObjectContext GetObjectContext()` | `World`, `Prop` of `Avatar`: het contenttype waarvoor het script is gebouwd | Wordt tijdens de build bepaald en kost dus niets tijdens het uitvoeren |
| `static CVRScriptScopeContext GetScopeContext(UnityEngine.Object unityObject)` | `Self` voor eigen content, `ExternalContent` voor andere content, `None` voor een prefab-asset | Controleer deze waarde voordat een object wordt gewijzigd dat het script niet zelf heeft gemaakt. Een vernietigd object behoudt zijn eerdere waarde, dus controleer eerst `== null` |
| `static CVRScriptOwnerContext GetOwnerContext()` | Prop: `Self` op de client van de speler die de prop heeft gespawnd, `Other` op alle andere clients. Wereld: `Any`. Avatar: `None` in deze build | Een wereld krijgt `Any`, hoewel de opmerking in de CCK `Self` vermeldt. Gebruik in code voor zowel werelden als props de controle `(GetOwnerContext() & CVRScriptOwnerContext.Self) != 0` |

De waarden zijn `CVRScriptObjectContext.None` 0, `Avatar` 1, `Prop` 2, `World` 4, voor de scope `CVRScriptScopeContext.None` 0, `Self` 1, `ExternalContent` 2, `Any` 3, en voor de eigenaarscontext `CVRScriptOwnerContext.None` 0, `Self` 1, `Other` 2, `Any` 3.

`WasmScripting.ProxyExtensions` voegt `bool IsDestroyed(this object obj)` toe, dat waar is zodra het object niet meer bestaat. Dat is dezelfde controle als `obj == null`. Het lijkt mogelijk om een eigen klasse op basis van `WasmBehaviour` toe te voegen met `GameObject.AddComponent<T>()`, maar die aanroep leidt in de huidige spelbuild tot een uitzondering (zie [Niet beschikbaar](not-exposed.md#in-the-module-but-not-callable)). `CVR.CVRUtils.CrashVM()` werkt wel in het spel: de aanroep stopt alle scripts van de wereld of van die kopie van de prop of avatar op de lokale client totdat de content opnieuw wordt geladen. De functie bestaat alleen in de API voor de build. Plaats de aanroep daarom binnen `#if CVR_SCRIPTING_ENVIRONMENT`, anders mislukt de compilatie in Unity (zie [Limieten](../limits.md#what-a-call-that-runs-over-does)).

## World [#world]

`CVR.World` is bedoeld om de huidige wereld te beschrijven. Alle drie de API-elementen zijn uitsluitend beschikbaar voor wereldscripts en geen ervan is in de huidige spelbuild geïmplementeerd. De aanroep leidt tot een `WasmRemoteException` met de melding "The method or operation is not implemented." Met `catch (NotImplementedException)` is die nooit af te vangen. Vang `Exception` af.

| API-element | Beoogde retourwaarde |
| --- | --- |
| `static World GetCurrentWorld()` | De huidige wereld |
| `string Name { get; }` | De naam van de wereld |
| `string ContentId { get; }` | Het content-ID van de wereld |

## WorldSettings [#worldsettings]

`CVR.WorldSettings` verbergt props of andere spelers voor de lokale speler. Beide API-elementen werken uitsluitend in wereldscripts en hebben in props en avatars geen effect. [Wereldinstellingen](world-settings.md) beschrijft wat de speler ziet.

| API-element | Werking |
| --- | --- |
| `static void SetPropVisibility(bool visibility)` | `false` verwijdert de eigen props, verbergt die van andere spelers en verhindert het spawnen op de lokale client |
| `static void SetPlayerVisibility(bool visibility)` | `false` verbergt alle andere spelers op de lokale client |

## WorldPermissions [#worldpermissions]

`WasmScripting.WorldPermissions` vraagt de speler om toestemming voor toegang tot gebruikers-ID's en bestandsopslag. Alleen wereldscripts kunnen rechten aanvragen. [Wereldrechten](../world-permissions.md) toont het toestemmingsvenster en beschrijft waar de keuzes worden opgeslagen.

| API-element | Type en standaardwaarde | Betekenis |
| --- | --- | --- |
| `AccessUserIdentity` | `bool`, `false` | `Player.GetUserId()` geeft de werkelijke ID's terug |
| `FileStorageApiAllowed` | `bool`, `false` | De aanroepen van `FileStorage` werken |
| `FileStorageReadRawFiles` | `bool`, `false` | `FileStorage` kan bestanden lezen die de speler in de opslagmap van de wereld heeft geplaatst. In de huidige spelbuild is het recht ook nodig om nieuwe bestanden aan te maken. Zie [FileStorage](#filestorage) |
| `FileStorageStorageLimit` | `long`, `4194304` | Opslagquotum in bytes (4 MiB) |
| `HttpApiAllowed` | `bool`, `false` | Gereserveerd: de huidige spelbuild heeft geen HTTP-API |
| `HttpAllowedDomains` | `string[]`, `null` | Gereserveerd. Elk element moet met `https://` beginnen, anders leidt `Request` tot een uitzondering |
| `static WorldPermissions CurrentPermissions { get; }` | | De door de speler toegekende rechten, bijgewerkt voordat `OnWorldPermissionsChanged` wordt uitgevoerd |
| `static void Request(WorldPermissions permissions)` | | Toont het toestemmingsvenster, hoogstens eenmaal per keer dat de wereld wordt geladen en alleen als het verzoek afwijkt van de eerdere keuze van de speler |

Het antwoord van de speler komt binnen via `void OnWorldPermissionsChanged(WorldPermissions permissions)`, dat op elke scriptinstantie van de wereld wordt uitgevoerd, ook als die uitgeschakeld is. Als het argument overbodig is, werkt `void OnWorldPermissionsChanged()` ook.

## FileStorage [#filestorage]

`WasmScripting.FileStorage` leest en schrijft bestanden die bij de huidige wereld horen op de computer van de speler. De API werkt uitsluitend in wereldscripts. Zolang de speler geen toestemming voor bestandsopslag heeft gegeven, leidt elke aanroep behalve `GetTotalCapacity()` tot een uitzondering met de melding `File Storage API is currently not permitted.` [Bestandsopslag](../file-storage.md) behandelt bestandsnamen, opslagquota en fouten.

| API-element | Retourwaarde of werking |
| --- | --- |
| `static CVRFile ReadFile(string fileName)` | Het volledige bestand. Leidt tot een uitzondering als het bestand niet bestaat, dus controleer eerst `FileExists` |
| `static CVRFile ReadFile(string fileName, int offset, int length)` | `length` bytes vanaf `offset`, of een leeg bestand als het bereik voorbij het einde loopt |
| `static void WriteFile(string fileName, Span<byte> bytes)` | Vervangt het bestand door `bytes` of maakt het aan (zie hieronder) |
| `static void WriteFile(string fileName, Span<byte> bytes, int offset)` | Bedoeld om `bytes` vanaf `offset` in een bestaand bestand te schrijven. In de huidige spelbuild overschrijft `offset` 0 het begin van het bestand en blijft de rest behouden. Bij elke `offset` groter dan 0 wordt `bytes` aan het einde van het hele bestand toegevoegd. Leidt tot een uitzondering als er nog geen bestand met die naam bestaat. Lees het bestand om bytes in het midden te wijzigen, pas ze aan en schrijf het volledige bestand terug met `WriteFile(string, Span<byte>)` (zie [Bestandsopslag](../file-storage.md#differences-in-the-current-game-build)) |
| `static void DeleteFile(string fileName)` | Verwijdert het bestand |
| `static void RenameFile(string oldFileName, string newFileName)` | Wijzigt de bestandsnaam. Heeft geen effect als het oude bestand ontbreekt en leidt tot een uitzondering als de nieuwe naam al bestaat |
| `static bool FileExists(string fileName)` | Of het bestand bestaat |
| `static string[] GetFiles()` | De namen van de bestanden van de wereld |
| `static int GetFileSize(string fileName)` | De bestandsgrootte op schijf. Bij bestanden die de wereld heeft geschreven, telt een kleine header mee, waardoor het bestand groter is dan de gegevens |
| `static long GetTotalSize()` | Het aantal bytes dat de bestanden van de wereld op schijf innemen |
| `static long GetTotalCapacity()` | Het door de speler toegekende opslagquotum in bytes |

In de huidige spelbuild is een bestandsnaam waarvoor nog geen bestand bestaat alleen vindbaar als de speler ook `FileStorageReadRawFiles` heeft toegekend. Zonder dat recht leiden `WriteFile` en `RenameFile` met een nieuwe bestandsnaam en `ReadFile`, `GetFileSize` of `DeleteFile` met een ontbrekende bestandsnaam tot een `ArgumentNullException`. Vraag dus `FileStorageReadRawFiles` tegelijk met `FileStorageApiAllowed` aan en controleer `FileExists` voordat een bestand wordt gelezen. [Bestandsopslag](../file-storage.md) vermeldt alle afwijkingen.

`CVRFile` heeft `int Length` en `Bytes`. `Bytes` is een `Span<byte>` in de build en een `byte[]` in Unity. Gebruik de waarde daarom als span (`new BufferReader(file.Bytes)`, `file.Bytes.Length`), zodat de code in beide omgevingen compileert.

## CVRInput en overige typen [#cvrinput-and-the-rest]

`CVR.CVRInput` leest de beweging, kijkrichting en knoppen van de lokale speler uit en laat een wereldscript deze invoer vervangen. Zie de eigen pagina [CVR-invoer](cvr-input.md). `CVR.CVRClone` en `CVR.CVRCamera` komen in sommige versies van de API voor, maar zijn in deze build niet bruikbaar. Zie [Niet beschikbaar](not-exposed.md#in-the-module-but-not-callable) en [CVR-camera’s](cvr-camera.md).

## Verwante onderwerpen [#related]

De [API-naslag](index.md) legt de regel voor eigen content uit en beschrijft wat er gebeurt wanneer aanroepen mislukken. Het [typenoverzicht](/wasm/api/types/) bevat per type een pagina met beschikbaarheidsbadges en [Rechten](../permissions.md) gaat dieper in op toegangscontroles.
