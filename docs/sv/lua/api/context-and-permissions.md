---
title: "Kontext och behörigheter"
description: "Vilka spelare som kör ett Lua-skript i ChilloutVR, vad skriptet får läsa och ändra på avatarer och props samt i världar, och vilka fel som uppstår vid nekade anrop."
tags: [lua, permissions, security]
source: "ABI.CCK.Components.CVRLuaClientBehaviour (Assembly-CSharp.dll)"
sourceHash: "fbaf00101ae7"
---

Varje Lua-skript körs inom det innehåll som det laddades upp tillsammans med. Vid varje anrop kontrollerar spelet vilken innehållstyp skriptet tillhör (avatar, prop eller värld), om den lokala spelaren äger innehållet och om objektet som anropet gäller ingår i skriptets eget innehåll. Läsning är tillåten nästan överallt. Ändringar får främst göras inom det egna innehållet, och vissa anrop kräver att den lokala spelaren är ägare. Ett nekat anrop ger ett fel som stoppar skriptet. Den här sidan beskriver framför allt hur sådana fel kan undvikas.

## Skriptkörning på spelarnas klienter [#which-players-run-your-script]

Lua saknar nätverksstöd, så varje spelare som kör skriptet kör en egen kopia på sin dator. Vilka spelare som kör det beror på innehållstypen och en kryssruta på komponenten `CVR Lua ClientBehaviour`.

| Innehåll | Kryssrutan markerad (standard) | Kryssrutan avmarkerad |
| --- | --- | --- |
| Avatar ("Run only for Avatar's Wearer") | Bara klienten för spelaren som bär avataren kör skriptet. På övriga klienter startas skriptet aldrig. | Varje klient som läser in avataren kör en egen kopia. `IsWornByMe` är `true` bara på klienten för spelaren som bär avataren. |
| Prop ("Run only for Prop's Spawner") | Bara klienten för spelaren som spawnade propen kör skriptet. På övriga klienter tas komponenten bort när propen läses in. | Varje klient som läser in propen kör en egen kopia. `IsSpawnedByMe` är `true` bara på klienten för spelaren som spawnade propen. |

Världsskript saknar motsvarande kryssruta. Varje spelare i världen kör en egen kopia.

Låt kryssrutan vara markerad om inte alla betraktare verkligen behöver köra koden, till exempel för att lokalt animera något som avatarens Animator inte kan hantera. CCK visar en varning om kryssrutan avmarkeras på en avatar.

Spelare kan också blockera skript. Innehållsfiltret i spelinställningarna har ett Scripts-filter för avatarer och ett för props. Som standard tillåter båda bara skript på innehåll som en vän bär eller har spawnat. Spelarens egen avatar och egna props räknas som en väns innehåll. När en spelare väljer Force Show för en avatar i den individuella modereringen (under Avatar Visibility i spelarlistan i Quick Menu) körs avatarens skript även om filtret annars skulle blockera dem. Force Show för en prop ger inget sådant undantag. Världsskript påverkas inte av filtren. [Innehållsfiltrering](/cck/content-filtering#filter-settings) listar filtervärdena.

När ett skript blockeras visas inget för spelaren. Skriptet startas aldrig och inget meddelande visas. Skript körs dessutom bara på Steam-grenarna public-scripting och public-nightly, som väljs aktivt. Standardgrenen public tar bort Lua-komponenter från allt innehåll. Bygg avatarer och props så att de har ett acceptabelt utseende och fungerar även när skriptet inte körs.

Lua kan inte skicka meddelanden mellan spelare, men samma resultat kan ändå visas för alla. Låt kryssrutan vara markerad så att bara ägarens skriptkopia styr resultatet och låt den ändra värden som spelet redan synkroniserar. På en prop syns en förflyttning av rotobjektet (objektet med `CVR Spawnable`) eller ett barnobjekt med delsynkning hos alla spelare. `SetValue(index, value)` på propens `CVR Spawnable` ändrar ett av propens synkvärden (index `0` avser det första värdet i Inspector. Ladda modulen `CVR.CCK` innan komponenten söks fram), och den Animator-parameter som värdet styr ändras hos alla. På en avatar ändrar `SetParameter` på spelarens egen avatar en synkroniserad parameter hos alla på samma sätt som menyn gör ([AvatarAPI](./avatar-api#animator-parameters)).

## Läsning och ändring av objekt [#reading-and-changing-objects]

Skriptet får läsa nästan allt som det kommer åt, som en annan spelares avatar, en prop som någon annan spawnade, objekt i världen och träffar från stråltest. Med undantag för de metoder som nämns under tabellen får bara objekt inom skriptets eget innehåll ändras.

| Skriptets innehållstyp | Objekt som får ändras |
| --- | --- |
| Avatar | Allt under avatarens rotobjekt. |
| Prop | Allt under propens rotobjekt (objektet med `CVR Spawnable`). |
| Värld | Objekt i världens scen. |

Alla skrivmetoder för egenskaper på objekt utanför skriptets eget innehåll ger ett fel, liksom de flesta metoder som ändrar något, exempelvis `SetActive`, metoderna på `Transform` och skrivmetoderna på `Animator`. Vissa metoder hoppar över kontrollen och fungerar på alla objekt som skriptet kommer åt. Exempel är `Rigidbody.AddForce` och övriga metoder för krafter, `AudioSource.Play` och `Stop`, `SkinnedMeshRenderer.SetBlendShapeWeight`, `SetText` på TextMeshPro-text, `SetParameter` på valfri avatar ([AvatarAPI](./avatar-api#animator-parameters)), `CVRSpawnable.SetValue`, de flesta metoder på `CVRPickupObject`, `CVRAttachment.DeAttach` samt `CallGlobalFunction`, `Crash` och `Destroy` på ett annat skripts `CVR Lua ClientBehaviour` ([Lua Behaviour](./lua-behaviour)). Skript på annat innehåll kan också anropa dessa metoder på objekten, så bygg innehållet så att det fungerar även då. Objekt som skapas från kod med `UnityEngine.GameObject("name")` tas bort tillsammans med skriptets innehåll, men de ligger högst upp i scenhierarkin i stället för under innehållets rotobjekt. Även dessa räknas därför som externa objekt för avatar- och propskript.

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

Samma regel gäller för [Bound Objects](./globals#bound-objects). En post som pekar utanför skriptets eget innehåll får värdet `nil` och orsaken anges i skriptloggen. Prefabs kan bara bindas i världsskript.

## Anrop som kräver lokal ägarkontext [#calls-that-need-the-owner]

Ägaren till en avatar är spelaren som bär den och ägaren till en prop är spelaren som spawnade den. Världsskript körs alltid i lokal ägarkontext. Så länge skriptkomponentens kryssruta för skriptkörning är markerad körs skriptet ändå bara av ägaren, så reglerna för de här anropen blir aktuella först när kryssrutan avmarkeras.

| Anrop | Vem får anropa |
| --- | --- |
| `Player.Respawn()`, `SetFlight(...)`, `SetImmobilized(...)`, `SwitchAvatar(...)` | Ägaren. Se [PlayerAPI](./player-api#who-can-call-what). |
| `Player.SetBodyControlHeadWeight(...)` och övriga vikter som anges med `SetBodyControl*` | Ägaren. |
| `Storage.Private` samt `Set*` och `Clear()` i båda lagringsutrymmena | Ägaren. Alla får läsa `Storage.Public`. Se [Storage](./storage). |

Rörelseanrop som `TeleportPlayerTo`, `AddForce` och `SetPosition` kräver ingen lokal ägarkontext, men spelet utför dem bara om både spelarens egen rörelseinställning och världen tillåter det. Reglerna finns under [Åtkomstvillkor för anrop](./player-api#who-can-call-what).

## Anrop för en viss innehållstyp [#calls-that-only-work-on-one-content-type]

Större delen av API:t fungerar likadant i avatar-, prop- och världsskript. Följande delar är begränsade till en viss innehållstyp.

| Bara i | Medlemmar |
| --- | --- |
| Världsskript | Skapande av meshar (`UnityEngine.Mesh()` eller `UnityEngine.NewMesh()`) och alla medlemmar i `Mesh` och `MeshFilter`, `CharacterController`, `RenderSettings`, `GameObject.Instantiate` och `GameObject.CreatePrimitive`, `Physics.IgnoreLayerCollision`, `Physics.RebuildBroadphaseRegions`, `Camera.GetSkyboxMaterial`, CCK-komponenten `CVRVideoPlayer` med dess spellistor, `CVRVariableBuffer` och gränssnittet till `RCC`. |
| Avatarskript | `AvatarAPI.CurrentAvatar` och `UnityEngine.AudioRenderer` (bara för spelaren som bär avataren). |

Anrop från fel innehållstyp ger ett fel där innehållstypen anges, till exempel `Access to property CurrentAvatar (get) denied in a PROP object context.`

## Fel vid nekade anrop [#when-a-call-is-denied]

Ett nekat anrop ger ett Lua-fel där felmeddelandet anger vilken kontroll som nekade åtkomst.

```text
Access to method Respawn denied in a OTHER owner context.
Access to property CurrentAvatar (get) denied in a WORLD object context.
Access to property position (set) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) .ctor() denied in a PROP object context.
```

Felet avbryter händelsen där anropet gjordes och stoppar hela skriptet. Spelet loggar felet som `Script Runtime Exception (Deferred): ...` följt av meddelandet och radnumret, och inaktiverar komponenten. Skriptet förblir stoppat tills innehållet läses in igen. Skript kan inte fånga fel eftersom `pcall` och `xpcall` är otillgängliga. Kontrollera därför behörigheten före anropet. Precis före felet skriver spelet även en rad som börjar med `<CVRLuaContext` till loggen. På raden framgår i vilken innehållstyp och ägarkontext skriptet kördes.

| Text i felmeddelandet | Betydelse | Åtgärd |
| --- | --- | --- |
| `AVATAR`, `PROP` eller `WORLD object context` | Medlemmen fungerar inte i den aktuella innehållstypen. | Utgå från tabellen ovan eller flytta koden till rätt innehållstyp. Kontrollera först `RunningInAvatar`, `RunningInProp` eller `RunningInWorld` om skriptet återanvänds. |
| `OTHER owner context` | Klienten tillhör inte spelaren som bär avataren eller spawnade propen. | Avsluta funktionen i förtid om varken `IsWornByMe` eller `IsSpawnedByMe` är sant, eller låt kryssrutan för skriptkörning vara markerad. |
| `EXTERNAL_CONTENT scope context` | Objektet tillhör en annan avatar, en annan prop eller världen. | Läs bara från objektet. Ändra objekt inom skriptets eget innehåll. |
| `INTERNAL scope context` | Objektet tillhör själva spelet, exempelvis spelarriggen eller menyerna. | Använd spel-API:erna (`PlayerAPI`, `AvatarAPI`) i stället för objekten. |
| `NONE scope context` | Objektet är en prefabresurs och inget scenobjekt. | Prefabresurser kan varken läsas eller ändras från Lua. Alla medlemmar på en sådan resurs ger det här felet. Ett världsskript kan binda resursen, skicka den till `GameObject.Instantiate` och sedan arbeta med kopian. |

## Behörighetskontroller i återanvänd kod [#guarding-shared-code]

Ett skript som kan köras på betraktarnas klienter eller som återanvänds för flera innehållstyper bör kontrollera kontexten innan det anropar medlemmar som kräver en viss ägare eller innehållstyp.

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

Genom att ladda `UnityEngine` kan spelet skicka collidern till `OnTriggerEnter` ([Händelser](./events#how-the-game-finds-your-functions)). Lagerkontrollen hindrar andra spelares colliders och props från att få den lokala spelaren att spawna igen.

Kontrollerna utförs på varje spelares egen dator och avgör vad skriptet gör på den klienten. De reglerar inte vem som får göra vad i själva instansen. Sidan [Säkerhetsråd för Lua-skript](../security) beskriver vilka följder det får för funktioner där säkerheten spelar roll.

## Vidare läsning [#related]

[Globala variabler och funktioner](./globals) listar kontextflaggorna, [Händelser](./events) listar de funktioner som spelet anropar och [Bindningskatalogen](./bindings) listar de typer som Lua kommer åt. WASM-skript har en liknande modell, som beskrivs under [Behörigheter](/wasm/permissions) för WASM.
