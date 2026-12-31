---
title: "Kontekst og tilladelser"
description: "Hvilke spillere der kører et Lua-script i ChilloutVR, hvad det må læse og ændre på avatarer, props og i verdener, og hvilke fejl der opstår ved kald, som ikke er tilladt."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Hvert Lua-script kører i det indhold, det blev uploadet sammen med. Ved hvert kald kontrollerer spillet indholdstypen (avatar, prop eller verden), om den lokale spiller ejer indholdet, og om det objekt, scriptet tilgår, hører til scriptets eget indhold. Scriptet må læse næsten overalt, men må som regel kun ændre sit eget indhold, og enkelte kald kræver, at den lokale spiller er ejer. Et kald, der ikke er tilladt, udløser en fejl, som stopper scriptet. Reglerne på denne side hjælper dig med at undgå den slags fejl.

## Klienter, der kører scriptet [#which-players-run-your-script]

Lua har ingen netværksfunktioner, så hver spiller, der kører dit script, kører sin egen kopi på sin egen computer. Hvilke spillere der overhovedet kører scriptet, afhænger af indholdstypen og et afkrydsningsfelt på komponenten `CVR Lua ClientBehaviour`.

| Indhold | Slået til (standard) | Slået fra |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Kun klienten hos spilleren, der bruger avataren, kører scriptet. Hos alle andre starter scriptet aldrig. | Alle klienter, der indlæser avataren, kører deres egen kopi. `IsWornByMe` er kun `true` på klienten hos spilleren, der bruger avataren. |
| Prop ("Run only for Prop's Spawner") | Kun klienten hos spilleren, der spawnede proppen, kører scriptet. På andre klienter fjernes komponenten, når proppen indlæses. | Alle klienter, der indlæser proppen, kører deres egen kopi. `IsSpawnedByMe` er kun `true` på klienten hos spilleren, der spawnede proppen. |

Verdensscripts har intet afkrydsningsfelt. Hver spiller i verdenen kører sin egen kopi.

Lad indstillingen være slået til, medmindre alle spillere, der ser indholdet, har brug for at køre koden, f.eks. for at animere noget lokalt, som avatarens Animator ikke kan håndtere. CCK viser en advarsel, hvis du slår indstillingen fra på en avatar.

Spillere kan også blokere scripts. Indholdsfiltrene i spillets indstillinger har et filter ved navn Scripts for avatarer og et for props. Som standard tillader begge filtre kun scripts på indhold, som en ven bruger eller har spawnet. Spillerens egne avatarer og props regnes også som en vens indhold. Hvis en spiller vælger at gennemtvinge visning af en avatar via personlig moderation (Force Show under Avatar Visibility på spillerlisten i Quick Menu), kører avatarens scripts, selvom filtret ellers ville blokere dem. Gennemtvunget visning af en prop har ingen tilsvarende virkning på dens scripts. Filtrene påvirker ikke verdensscripts. [Indholdsfiltrering](/cck/content-filtering#filter-settings) viser filtrenes mulige værdier.

Når et script blokeres, ser spilleren ingenting. Der vises ingen besked, og scriptet starter ganske enkelt aldrig. Scripts kører desuden kun på Steam-grenene public-scripting og public-nightly, som spilleren aktivt skal vælge. Den offentlige standardgren fjerner Lua-komponenter fra alt indhold. Opbyg din avatar eller prop, så den stadig ser acceptabel ud og fungerer tilfredsstillende, når dens script ikke kører.

Selvom Lua ikke kan sende beskeder mellem spillere, kan du stadig vise alle det samme resultat. Lad indstillingen være slået til, så kun ejerens kopi af scriptet træffer beslutningerne, og lad den ændre værdier, som spillet allerede synkroniserer. På en prop synkroniseres bevægelse af rodobjektet (objektet med `CVR Spawnable`) eller et underobjekt, der er konfigureret med delsynkronisering, til alle spillere. `SetValue(index, value)` på proppens `CVR Spawnable` ændrer en af dens synkroniseringsværdier (indeks `0` er den første i Inspector, og modulet `CVR.CCK` skal indlæses inden komponentopslaget). Det ændrer den tilhørende Animator-parameter hos alle spillere. På en avatar ændrer `SetParameter` på spillerens egen avatar en synkroniseret parameter hos alle spillere, på samme måde som en ændring via menuen ([AvatarAPI](./avatar-api#animator-parameters)).

## Læsning og ændring af objekter [#reading-and-changing-objects]

Scriptet må læse næsten alt, det har adgang til, f.eks. en anden spillers avatar, en prop, som en anden spiller har spawnet, objekter i verdenen og træffere fra raycasts. Med undtagelse af de få metoder, der er beskrevet under tabellen, må scriptet kun ændre objekter i sit eget indhold.

| Scriptets placering | Objekter, scriptet må ændre |
| --- | --- |
| En avatar | Alt under avatarens rodobjekt. |
| En prop | Alt under proppens rodobjekt (objektet med `CVR Spawnable`). |
| En verden | Objekter i verdensscenen. |

Alle skrivemetoder for egenskaber på objekter uden for scriptets eget indhold udløser en fejl. Det samme gør de fleste metoder, der ændrer noget, f.eks. `SetActive`, metoderne på `Transform` og skrivemetoderne på `Animator`. Nogle metoder springer kontrollen over og virker på alle objekter, scriptet har adgang til. Eksempler er `Rigidbody.AddForce` og de øvrige metoder til at påføre kraft, `AudioSource.Play` og `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` på tekst fra TextMeshPro, `SetParameter` på enhver avatar ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, de fleste metoder på `CVRPickupObject`, `CVRAttachment.DeAttach` samt `CallGlobalFunction`, `Crash` og `Destroy` på komponenten `CVR Lua ClientBehaviour` for et andet script ([Lua-komponenten](./lua-behaviour)). Scripts på andet indhold kan også kalde disse metoder på dine objekter, så opbyg dit indhold, så det fortsat virker, hvis det sker. Spillet fjerner objekter, som du opretter fra kode med `UnityEngine.GameObject("name")`, sammen med dit indhold. De ligger dog øverst i scenens hierarki og ikke under dit rodobjekt, så et avatar- eller propscript betragter også dem som objekter uden for sit indhold.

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

Samme regel gælder [Bound Objects](./globals#bound-objects). Hvis en post henviser til et objekt uden for dit indhold, får scriptet værdien `nil`, og scriptloggen forklarer hvorfor. Kun verdensscripts kan binde prefabs.

## Kald, der kræver ejerskab [#calls-that-need-the-owner]

Ejeren af en avatar er spilleren, der bruger avataren, og ejeren af en prop er spilleren, der spawnede proppen. Verdensscripts har altid ejerens tilladelser. Når indstillingen for kørsel kun hos ejeren er slået til, kører kun ejeren scriptet, så disse begrænsninger har først betydning, når indstillingen slås fra.

| Kald | Hvem må foretage kaldet |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | Ejeren. Se [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` og de øvrige vægte, der angives med `SetBodyControl*` | Ejeren. |
| `Storage.Private` samt `Set*` og `Clear()` på begge lagre | Ejeren. Alle må læse `Storage.Public`. Se [Lager](./storage). |

Kald til bevægelse som `TeleportPlayerTo`, `AddForce` og `SetPosition` kræver ikke ejerskab, men spillet udfører dem kun, når både spillerens egen bevægelsesindstilling og verdenen tillader det. Se reglerne under [Adgang til metoder](./player-api#who-can-call-what).

## Kald forbeholdt bestemte indholdstyper [#calls-that-only-work-on-one-content-type]

Det meste af API'et virker i både avatar-, prop- og verdensscripts. Følgende dele har en begrænset anvendelse.

| Kun i | Medlemmer |
| --- | --- |
| Verdensscripts | Oprettelse af mesh (`UnityEngine.Mesh()` eller `UnityEngine.NewMesh()`) og alle medlemmer på `Mesh` og `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` og `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, CCK-komponenten `CVRVideoPlayer` med dens afspilningslister, `CVRVariableBuffer` og API-grænsefladen til `RCC`. |
| Avatarscripts | `AvatarAPI.CurrentAvatar` og `UnityEngine.AudioRenderer` (kun for spilleren, der bruger avataren). |

Et kald fra en anden indholdstype udløser en fejl, som angiver indholdstypen, f.eks. `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Afviste kald [#when-a-call-is-denied]

Et afvist kald udløser en Lua-fejl med en besked, der angiver, hvilken kontrol kaldet ikke bestod:

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

Fejlen afbryder den hændelsesfunktion, der foretog kaldet, og stopper scriptet helt. Spillet skriver `Script Runtime Exception (Deferred): ...` til loggen efterfulgt af fejlmeddelelsen og linjen og deaktiverer komponenten. Scriptet forbliver stoppet, indtil indholdet indlæses igen. Scripts kan ikke opfange fejl, fordi `pcall` og `xpcall` ikke er tilgængelige, så kontrollér adgangen inden kaldet. Lige inden fejlen skriver spillet desuden en linje til loggen, der begynder med `<CVRLuaContext` og viser scriptets indholdstype og ejerkontekst under kørslen.

| Fejlmeddelelse | Betydning | Løsning |
| --- | --- | --- |
| `AVATAR`, `PROP` eller `WORLD object context` | Medlemmet virker ikke i denne indholdstype. | Brug tabellen ovenfor, eller flyt koden til indhold af den rette type. Kontrollér først `RunningInAvatar`, `RunningInProp` eller `RunningInWorld`, hvis scriptet bruges på flere indholdstyper. |
| `OTHER owner context` | Den lokale spiller bruger ikke avataren eller har ikke spawnet proppen. | Afslut funktionen tidligt, medmindre `IsWornByMe` eller `IsSpawnedByMe` er sand, eller lad indstillingen for kørsel kun hos ejeren være slået til. |
| `EXTERNAL_CONTENT scope context` | Objektet hører til en anden avatar, prop eller verdenen. | Læs kun objektet. Ændr i stedet dine egne objekter. |
| `INTERNAL scope context` | Objektet hører til selve spillet, f.eks. spillerens rig eller menuerne. | Brug spillets API'er (`PlayerAPI`, `AvatarAPI`) i stedet for objekterne. |
| `NONE scope context` | Objektet er et prefabasset og ikke et objekt i scenen. | Lua kan hverken læse eller ændre et prefabasset, da alle dets medlemmer udløser denne fejl. Et verdensscript kan binde et prefabasset og give det som argument til `GameObject.Instantiate` for derefter at arbejde med kopien. |

## Adgangskontrol i fælles kode [#guarding-shared-code]

Et script, der kan køre på klienterne hos spillere, som ser indholdet, eller som du genbruger på flere indholdstyper, bør kontrollere adgangen inden kald til medlemmer, der kræver ejerskab eller en bestemt indholdstype:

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

Indlæsning af `UnityEngine` gør det muligt for spillet at overføre collideren til `OnTriggerEnter` ([Hændelser](./events#how-the-game-finds-your-functions)). Kontrollen af laget forhindrer collidere fra andre spillere og props i at få dig til at respawne.

Kontrollerne udføres på hver spillers egen computer. De afgør, hvad dit script gør på den enkelte klient, men styrer ikke, hvem der må foretage bestemte handlinger i instansen. [Sikkerhed](../security) beskriver, hvad det betyder for funktioner, der kræver pålidelig styring.

## Relaterede sider [#related]

[Globale værdier](./globals) viser kontekstflagene, [Hændelser](./events) viser de funktioner, spillet kalder, og [Bindingskataloget](./bindings) viser de typer, Lua har adgang til. WASM-scripts bruger en tilsvarende model, som er beskrevet under [Tilladelser](/wasm/permissions) for WASM.
