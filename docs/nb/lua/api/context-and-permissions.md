---
title: "Kontekst og tillatelser"
description: "Hvilke spillere som kjører et Lua-skript i ChilloutVR, hva skriptet kan lese og endre på avatarer, propper og verdener, og hvilke feil et avvist kall gir."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Hvert Lua-skript kjører i innholdet det ble lastet opp sammen med. For hvert kall sjekker spillet tre forhold: hvilken innholdstype skriptet er knyttet til (avatar, prop eller verden), om den lokale spilleren eier innholdet, og om objektet kallet gjelder, tilhører skriptets eget innhold. Lesing er tillatt nesten overalt. Skriptet kan stort sett bare endre eget innhold, og noen kall krever at den lokale spilleren er eier. Et avvist kall utløser en feil som stopper skriptet. Her finner du reglene du trenger for å unngå slike feil.

## Spillere som kjører skriptet [#which-players-run-your-script]

Lua har ingen nettverksfunksjoner, så alle spillere som kjører skriptet, kjører sin egen kopi på sin egen datamaskin. Innholdstypen og en avkrysningsboks på komponenten `CVR Lua ClientBehaviour` avgjør hvilke spillere som kjører skriptet.

| Innhold | Aktivert (standard) | Deaktivert |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Bare klienten til spilleren som bruker avataren, kjører skriptet. På alle andre klienter starter det aldri. | Alle klienter som laster avataren, kjører sin egen kopi. `IsWornByMe` er `true` bare på klienten til spilleren som bruker avataren. |
| Prop ("Run only for Prop's Spawner") | Bare klienten til spilleren som satte ut proppen, kjører skriptet. På andre klienter fjerner spillet komponenten når proppen lastes inn. | Alle klienter som laster proppen, kjører sin egen kopi. `IsSpawnedByMe` er `true` bare på klienten til spilleren som satte den ut. |

Verdensskript har ingen slik innstilling. Alle spillere i verdenen kjører sin egen kopi.

Behold innstillingen aktivert med mindre alle som ser innholdet, faktisk trenger å kjøre koden, for eksempel for å animere noe lokalt som avatarens Animator ikke kan håndtere. CCK viser en advarsel hvis du deaktiverer innstillingen på en avatar.

Spillere kan også blokkere skript. Innholdsfilteret i spillinnstillingene har ett Scripts-filter for avatarer og ett for propper. Begge tillater som standard bare skript på innhold som en venn bruker eller har satt ut. Spillerens egne avatarer og propper regnes også som innhold fra en venn. Når en spiller tvinger frem visning av en avatar ved hjelp av egenmoderering (Force Show under Avatar Visibility i spillerlisten i Quick Menu), kjører avatarens skript selv om filteret ellers ville ha blokkert dem. Dette gjelder ikke ved tvungen visning av en prop. Filtrene påvirker ikke verdensskript. [Innholdsfiltrering](/cck/content-filtering#filter-settings) viser filterverdiene.

Når et skript er blokkert, ser spilleren ingenting. Det kommer ingen melding, og skriptet starter aldri. Skript kjører dessuten bare på Steam-grenene public-scripting og public-nightly, som spilleren selv må velge. Standardgrenen public fjerner Lua-komponenter fra alt innhold. Lag avataren eller proppen slik at den fortsatt ser ut og fungerer på en akseptabel måte når skriptet ikke kjører.

Selv om Lua ikke kan sende meldinger mellom spillere, kan alle likevel se samme resultat. Behold avkrysningsboksen aktivert, slik at bare eierens skriptkopi tar avgjørelsene, og la den endre ting spillet allerede synkroniserer. Når skriptet flytter en propps rotobjekt (objektet med `CVR Spawnable`) eller et underordnet objekt med delsynkronisering, når endringen alle spillere. `SetValue(index, value)` på proppens `CVR Spawnable` endrer en av de synkroniserte verdiene (indeks `0` er den første i Inspector, og modulen `CVR.CCK` må lastes før du slår opp komponenten). Animator-parameteren som verdien styrer, endres da for alle spillere. På en avatar endrer `SetParameter` på avataren til spilleren som selv bruker den, en synkronisert parameter for alle spillere, på samme måte som menyen gjør ([AvatarAPI](./avatar-api#animator-parameters)).

## Lesing og endring av objekter [#reading-and-changing-objects]

Skriptet kan lese nesten alt det har tilgang til, blant annet en annen spillers avatar, en prop noen andre satte ut, objekter i verdenen og treff fra en raycast. Med unntak av metodene som er nevnt nedenfor tabellen, kan skriptet bare endre objekter i eget innhold.

| Skriptet er knyttet til | Objekter skriptet kan endre |
| --- | --- |
| En avatar | Alt under avatarens rotobjekt. |
| En prop | Alt under proppens rotobjekt (objektet med `CVR Spawnable`). |
| En verden | Objekter i verdensscenen. |

Alle kall til settere for egenskaper på objekter utenfor eget innhold utløser en feil. Det samme gjelder de fleste metoder som endrer noe, som `SetActive`, metodene på `Transform` og setterne på `Animator`. Noen metoder hopper over denne kontrollen og fungerer på alle objekter skriptet har tilgang til. Eksempler er `Rigidbody.AddForce` og de andre kraftmetodene, `AudioSource.Play` og `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` på TextMeshPro-tekst, `SetParameter` på en hvilken som helst avatar ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, de fleste metodene på `CVRPickupObject`, `CVRAttachment.DeAttach` og `CallGlobalFunction`, `Crash` og `Destroy` på et annet skripts `CVR Lua ClientBehaviour` ([Lua Behaviour](./lua-behaviour)). Skript på annet innhold kan også kalle disse metodene på objektene dine, så sørg for at innholdet tåler det. Spillet fjerner objekter du oppretter fra kode med `UnityEngine.GameObject("name")`, sammen med skriptets innhold. Objektene ligger imidlertid på øverste nivå i scenen i stedet for under innholdets rotobjekt, så avatar- og propskript regner også disse som eksternt innhold.

```lua
UnityEngine = require("UnityEngine")

function Update()
    local other = PlayerAPI.GetClosestPlayer(transform.position)
    -- The closest player can be you, so skip the local player.
    if other == nil or other.IsLocal then return end

    -- Reading another player's avatar is fine.
    local head = other.Avatar.GetBonePosition(UnityEngine.HumanBodyBones.Head)
    if head == nil then return end

    -- Changing your own objects is fine.
    transform.LookAt(head)

    -- Changing an object inside someone else's prop raises
    -- "Access to property position (set) denied in a EXTERNAL_CONTENT scope context."
    -- someoneElsesProp.RootTransform.position = head
end
```

Samme regel gjelder for [Bound Objects](./globals#bound-objects). En oppføring som peker utenfor skriptets eget innhold, gir verdien `nil`, og skriptloggen forklarer hvorfor. Bare verdensskript kan binde prefaber.

## Kall som krever eierskap [#calls-that-need-the-owner]

Eieren av en avatar er spilleren som bruker den, og eieren av en prop er spilleren som satte den ut. Verdensskript regnes alltid som eier. Når innstillingen for kjøring bare hos eieren er aktivert, er det uansett bare eieren som kjører skriptet. Disse kallene har derfor betydning når du deaktiverer innstillingen.

| Kall | Hvem som kan kalle |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | Eieren. Se [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` og de andre `SetBodyControl*`-vektene | Eieren. |
| `Storage.Private`, samt `Set*` og `Clear()` på begge lagrene | Eieren. Alle kan lese `Storage.Public`. Se [Storage](./storage). |

Kall for forflytning som `TeleportPlayerTo`, `AddForce` og `SetPosition` krever ikke eierskap, men spillet utfører dem bare hvis spillerens egen innstilling for forflytning og verdenen tillater det. Reglene står under [Tilgang til kall](./player-api#who-can-call-what).

## Kall som bare fungerer på én innholdstype [#calls-that-only-work-on-one-content-type]

Det meste av API-et fungerer i både avatar-, prop- og verdensskript. Følgende deler har et begrenset virkeområde.

| Bare i | Medlemmer |
| --- | --- |
| Verdensskript | Oppretting av mesher (`UnityEngine.Mesh()` eller `UnityEngine.NewMesh()`), samt alle medlemmer på `Mesh` og `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` og `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, CCK-komponenten `CVRVideoPlayer` med spillelister, `CVRVariableBuffer` og grensesnittet `RCC`. |
| Avatarskript | `AvatarAPI.CurrentAvatar` og `UnityEngine.AudioRenderer` (bare for spilleren som bruker avataren). |

Kall til et av disse medlemmene fra feil innholdstype utløser en feil som oppgir innholdstypen, for eksempel `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Avviste kall [#when-a-call-is-denied]

Et avvist kall utløser en Lua-feil med en melding som angir hvilken tilgangskontroll som mislyktes:

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

Feilen avslutter hendelsen som gjorde kallet, og stopper skriptet helt. Spillet logger feilen som `Script Runtime Exception (Deferred): ...` etterfulgt av feilmeldingen og linjenummeret, og deaktiverer komponenten. Skriptet forblir stoppet til innholdet lastes inn på nytt. Skript kan ikke fange feil fordi `pcall` og `xpcall` er utilgjengelige, så sjekk tilgangen før kallet. Rett før feilen skriver spillet også en linje som begynner med `<CVRLuaContext` i loggen. Den viser hvilken innholdstype og eier skriptet kjørte med.

| Tekst i feilmeldingen | Betydning | Løsning |
| --- | --- | --- |
| `AVATAR`, `PROP` eller `WORLD object context` | Medlemmet fungerer ikke i denne innholdstypen. | Bruk tabellen ovenfor, eller flytt koden til innhold av riktig type. Sjekk `RunningInAvatar`, `RunningInProp` eller `RunningInWorld` først hvis skriptet brukes på flere innholdstyper. |
| `OTHER owner context` | Den lokale spilleren bruker ikke avataren eller satte ikke ut proppen. | Avslutt funksjonen tidlig med mindre `IsWornByMe` eller `IsSpawnedByMe` er sann, eller behold innstillingen for kjøring bare hos eieren aktivert. |
| `EXTERNAL_CONTENT scope context` | Objektet tilhører en annen avatar, en annen prop eller verdenen. | Bruk objektet bare til lesing. Gjør endringer på skriptets egne objekter. |
| `INTERNAL scope context` | Objektet tilhører selve spillet, for eksempel spillerriggen eller menyene. | Bruk spillets API-er (`PlayerAPI`, `AvatarAPI`) for å få tilgang. |
| `NONE scope context` | Objektet er en prefab-ressurs utenfor scenen. | Lua kan verken lese eller endre prefab-ressursen. Alle medlemmene på den utløser denne feilen. Et verdensskript kan binde en prefab og sende den til `GameObject.Instantiate`, og deretter arbeide med kopien. |

## Tilgangskontroller i gjenbrukbar kode [#guarding-shared-code]

Et skript som kan kjøre på klientene til spillere som ser innholdet, eller som du gjenbruker på tvers av innholdstyper, bør sjekke tilgangen før det kaller medlemmer som krever eierskap eller en bestemt innholdstype:

```lua
UnityEngine = require("UnityEngine")
CVR = require("CVR")

local function IsOwner()
    if RunningInAvatar then return IsWornByMe end
    if RunningInProp then return IsSpawnedByMe end
    return true -- world scripts always count as owner
end

function OnTriggerEnter(other)
    if not IsOwner() then return end
    -- Only react to the local player's own collider.
    if other.gameObject.layer ~= CVR.CVRLayers.PlayerLocal then return end
    PlayerAPI.LocalPlayer.Respawn()
end
```

Innlasting av `UnityEngine` gjør at spillet kan sende collideren til `OnTriggerEnter` ([Hendelser](./events#how-the-game-finds-your-functions)). Sjekken av laget hindrer at collidere fra andre spillere og propper utløser gjenoppliving av den lokale spilleren.

Husk at disse kontrollene kjører på hver enkelt spillers datamaskin. De avgjør hva skriptet gjør på den aktuelle klienten, uten å håndheve hvem som kan gjøre hva i instansen. [Sikkerhet](../security) beskriver hva dette betyr for funksjoner der det har betydning.

## Se også [#related]

[Globale verdier](./globals) viser kontekstflaggene, [Hendelser](./events) viser hvilke funksjoner spillet kaller, og [Bindingsoversikt](./bindings) viser typene Lua har tilgang til. WASM-skript bruker en lignende modell, beskrevet under [Tillatelser](/wasm/permissions) for WASM.
