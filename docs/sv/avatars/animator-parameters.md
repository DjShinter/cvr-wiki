---
title: "Animator-parametrar"
description: "Alla Animator-parametrar ChilloutVR läser eller skriver på avatarer: 25 kärnparametrar, överföring till andra spelare, lokalt prefix # och skriptning."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Spelet styr 25 parametrar på avatarens Animator. Om en parameter med motsvarande namn deklareras i kontrollern skriver spelet värdet automatiskt. Skript, OSC och menyn Advanced Settings kan inte skriva till dem. På andra spelares klienter hämtas värdena från bärarens rörelsedata eller beräknas av mottagarens klient. Övriga parametrar synkroniseras via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kärnparametrar [#core-parameters]

Samtliga 25 kärnparametrar är skrivskyddade för alla andra sätt att skriva parametervärden (se [Skrivning till parametrar](/avatars/parameter-setters/)). Kolumnen Typ anger vilken sorts värde spelet skriver. En kärnparameter kan deklareras med en annan typ, eftersom spelet konverterar värdet på samma sätt som vid andra skrivningar. Int avrundas, Bool blir `true` vid `0.5` eller högre och Trigger aktiveras vid `0.5` eller högre och återställs under den gränsen. CCK:s standardkontroller `AvatarAnimator` deklarerar `Emote` och `Toggle` som Float och `CancelEmote` som Trigger.

| Namn | Typ | Värdets källa hos andra spelare | Betydelse |
| --- | --- | --- | --- |
| `MovementX` | `float` | rörelsedata | Insignal för rörelse i sidled. För den lokala spelaren multipliceras insignalen med sprintmultiplikatorn och delas med världens sprintmultiplikator, så att gång ger ett värde under `1.0` och sprint når `1.0`. |
| `MovementY` | `float` | rörelsedata | Insignal för rörelse framåt, med samma skalning. |
| `Grounded` | `bool` | rörelseflagga | Sant vid markkontakt, simning, sittande eller paus. |
| `Crouching` | `bool` | rörelseflagga | Anger om spelaren är i hukläge. |
| `Prone` | `bool` | rörelseflagga | Anger om spelaren ligger ner. |
| `Flying` | `bool` | rörelseflagga | Sant vid flygning eller vid styrning i tyngdlöshet. |
| `Sitting` | `bool` | rörelseflagga | Sant när spelaren sitter på en sittplats. |
| `Swimming` | `bool` | rörelseflagga | Sant medan kontrollern använder simanimationen. |
| `GestureLeft` | `float` | rörelsedata | Vänster hands gestvärde, se [Handgester](/avatars/hand-gestures/). |
| `GestureRight` | `float` | rörelsedata | Höger hands gestvärde. |
| `GestureLeftIdx` | `int` | beräknas lokalt | `GestureLeft` avrundat till närmaste heltal. Värdet skrivs varje gång `GestureLeft` skrivs. |
| `GestureRightIdx` | `int` | beräknas lokalt | Motsvarande värde för höger hand. |
| `Toggle` | `int` | rörelsedata (byte) | Valt växlingsläge, `0` till `7`. |
| `Emote` | `int` | rörelsedata (byte) | `0` betyder ingen emote, medan `1` till `8` spelar upp `Emote1` till `Emote8`. För den lokala spelaren återgår värdet till `0` efter 0,1 s. |
| `CancelEmote` | `bool` | beräknas lokalt | Aktiveras när en emote ska avbrytas. För andra spelares avatarer beräknas värdet varje bildruta enligt villkoren nedan. |
| `AFK` | `bool` | rörelseflagga | Sant när AFK-detektering i VR är på och headsetet har tagits av, eller när AFK-läget aktiveras manuellt. |
| `IsLocal` | `bool` | beräknas lokalt | `true` på den lokala avataren, `false` på alla kopior hos andra spelare. |
| `IsFriend` | `bool` | beräknas lokalt | Anger om betraktaren är vän med avatarens bärare. Alltid `false` på den lokala avataren. |
| `DistanceTo` | `float` | beräknas lokalt | Avståndet i meter från den lokala spelaren till avataren. `0` på den lokala avataren. |
| `VisemeIdx` | `int` | beräknas lokalt | Aktuellt visem, `0` till `14`, från mottagarens egen läppsynk. |
| `VisemeLoudness` | `float` | beräknas lokalt | Visemets ljudstyrka. Vid läppsynk med visem används `1 - peak` medan visemet är `0` (tystnad). Invertera därför värdet för en kurva som stiger när spelaren talar. Vid läppsynk med en enda blendshape eller med käkben används vikten direkt. |
| `VelocityX` | `float` | beräknas lokalt | Hastighet längs X-axeln i världskoordinater, från kontrollern på den lokala avataren och från rotobjektets nätverkssynkroniserade hastighet på andra spelares avatarer. |
| `VelocityY` | `float` | beräknas lokalt | Hastighet längs Y-axeln (lodrätt) i världskoordinater. |
| `VelocityZ` | `float` | beräknas lokalt | Hastighet längs Z-axeln i världskoordinater. |
| `IsAnimatorEnabled` | `bool` | beräknas lokalt | `true` från konfigurationen. På andra spelares avatarer är värdet `false` när spelet döljer avataren på grund av synfält, avstånd eller rang. |

Kontrollerns standardvärden för kärnparametrarna skrivs över av spelet när avataren konfigureras, efter att en sitt- eller dödsanimation har bytts in på en [plats för ersättningsklipp](/avatars/override-slots-and-layers/), när betraktarens inställning Dehumanize Remote Avatars tar bort eller återställer avatarens humanoidrigg och när en dold avatar hos en annan spelare visas igen. Vid konfigurationen är `IsAnimatorEnabled` satt till `true` på alla avatarer, även den lokala, och `DistanceTo` har värdet `-1` fram till den första uppdateringen. I Lua rapporterar `Player.Core` värdena för `GestureLeftIdx` och `GestureRightIdx` även om parametrarna inte är deklarerade i kontrollern.

### Ändringar av kärnparametrarna [#what-changed]

`Swimming`, `AFK` och `IsAnimatorEnabled` är numera kärnparametrar. I äldre spelbuilds var `Swimming` och `AFK` skrivbara och enbart lokala. Nu är de skrivskyddade och når andra spelare via rörelseflaggorna. `IsAnimatorEnabled` är ny.

CCK 4.0.4 räknar inte in `IsAnimatorEnabled` i synkroniseringsbudgeten för Advanced Avatar Settings.

## Överföring av kärnvärden till andra spelare [#how-core-values-reach-other-players]

Bärarens rörelsedata innehåller `MovementX`, `MovementY`, `GestureLeft` och `GestureRight` som flyttal, `Emote` och `Toggle` som byte samt `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` och `AFK` som flaggbitar. Varje mottagande klient skriver dessa värden till sin kopia av avataren varje bildruta. Bärarens värde för `CancelEmote` tillämpas inte hos mottagarna, som i stället beräknar det enligt villkoren nedan.

Ett undantag gäller under dödsanimationer från stridssystemet. Då slutar mottagarna att tillämpa `Grounded` och `Emote` från rörelsedata tills animationen är klar.

Varje mottagare beräknar de övriga värdena utifrån sitt eget tillstånd. Det gäller `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` och `IsAnimatorEnabled`.

På den egna avataren är `CancelEmote` satt till `true` medan en emote spelas upp och spelaren ger en insignal för rörelse. På andra spelares avatarer sätts `CancelEmote` till `true` vid uppdateringen varje bildruta bara medan en emote spelas upp och spelaren ger en insignal för rörelse, förutsatt att ingen dödsanimation från stridssystemet pågår. Annars sätts värdet till `false`. Spelet tvingar också värdet till `true` när en dold avatar visas igen och när en dödsanimation börjar eller slutar, fram till nästa ordinarie uppdatering. Före 2026.4.0 tillämpade mottagarna bärarens eget värde för `CancelEmote` från rörelsedata.

## Prefixet `#` för lokala parametrar [#local-only--prefix]

En parameter vars namn börjar med `#` är lokal. Lokala parametrar och `Trigger`-parametrar synkroniseras aldrig och tar inga bitar ur AAS-budgeten. Använd ett namn med prefixet `#` för menytillstånd, felsökningsreglage eller annat som bara ska finnas på den egna klienten.

## Synkronisering av övriga parametrar via AAS [#everything-else-aas-sync]

Advanced Avatar Settings synkroniserar parametrar som varken är lokala parametrar, utlösarparametrar eller kärnparametrar och som inte styrs av en animationskurva. Det förutsätter att kryssrutan Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) är markerad och att parametern ryms inom budgeten på 3200 bitar. [Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/) beskriver villkoren närmare.

## Åtkomst från skript [#scripting-view]

Lua-skript kan läsa en del av dessa värden via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)), nämligen `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` och `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` och `VelocityX/Y/Z` saknas i `Player.Core`. Om parametrarna är deklarerade på avataren kan de läsas därifrån med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.

Världs- och propskript i WASM kan läsa kärnparametrarna för valfri spelare från avatarens `Animator` på rotobjektet, men kan inte ändra dem. Hämta avataren med `GetWornAvatar()` på en `CVR.Player` och rotobjektet med `GetRootObject()`. Anropa därefter `GetComponent<Animator>()` och `GetFloat`, `GetBool` eller `GetInteger`. Kontrollera vid varje steg om resultatet är `null`. Avatarens inläsning på klienten kan fortfarande pågå, avataren kan vara blockerad eller filtrerad, spelaren kan tvingas använda sin Lookalike eller avataren kan ha tagits ur minnet efter att ha varit dold en tid. En spelare som döljs enbart på grund av avstånd eller betraktarens Max Shown Avatar Limit visas som en [Lookalike](/avatars/lookalikes), men `GetWornAvatar()` fortsätter att returnera avataren tills spelet tar bort den ur minnet (Unload Hidden Avatars After, 60 sekunder som standard). Om spelaren döljs av Cull Avatars by View fortsätter anropet att returnera avataren eftersom synlighetsgallring utifrån synfält aldrig tar avatarer ur minnet. I båda fallen är rotobjektet inaktivt och kärnparametrarna slutar uppdateras tills avataren visas igen (se [Skalning och synlighetsbegränsning](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Hämta Animator på nytt i stället för att behålla referensen, eftersom komponenten ersätts när spelaren byter avatar eller en dold avatar läses in igen. Om en parameter inte finns i kontrollern returneras `0`. Skrivmetoderna kastar undantag eftersom avataren ligger utanför skriptets eget innehåll (`... requires Self scope, the target object is ExternalContent.`). I ett avatarskript kastar även `GetComponent` och läsmetoderna undantag, precis som alla anrop med åtkomstkontroll (se [Skrivning till parametrar](/avatars/parameter-setters/#wasm-scripts)).

Följande världs- eller propskript skriver en loggrad varje bildruta medan den lokala spelaren pekar med vänster hand och `Grounded` är sant.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Under testning kan värdena följas med ett OSC-övervakningsverktyg på spelets sändningsport. Spelet rapporterar varje deklarerad parameter via OSC när värdet ändras, inklusive kärnparametrar (se [OSC](/avatars/osc/)).
