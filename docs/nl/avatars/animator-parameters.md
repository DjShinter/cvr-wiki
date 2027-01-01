---
title: "Animator-parameters"
description: "Alle Animator-parameters die ChilloutVR op avatars leest of instelt: 25 kernparameters, overdracht naar andere spelers, lokaal voorvoegsel # en scripts."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Het spel stuurt 25 parameters op de Animator van een avatar aan. Zodra de controller een parameter met de bijbehorende naam declareert, stelt het spel die in. Scripts, OSC en het menu Advanced Settings kunnen deze parameters niet wijzigen. Op de clients van andere spelers komen de waarden uit de bewegingsgegevens of worden ze lokaal berekend. Voor de overige parameters verloopt de synchronisatie via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kernparameters [#core-parameters]

Voor alle andere schrijfmogelijkheden zijn de 25 kernparameters alleen-lezen (zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/)). De kolom Type geeft aan welk soort waarde het spel schrijft. Als een kernparameter met een ander type is gedeclareerd, zet het spel de waarde op dezelfde manier om als bij elke andere schrijfbewerking. Een Int wordt afgerond, een Bool wordt `true` vanaf `0.5` en een Trigger wordt geactiveerd vanaf `0.5` en daaronder gereset. De standaardcontroller `AvatarAnimator` van de CCK declareert `Emote` en `Toggle` als Float en `CancelEmote` als Trigger.

| Naam | Type | Bron op andere clients | Betekenis |
| --- | --- | --- | --- |
| `MovementX` | `float` | bewegingsgegevens | Invoer voor zijwaartse beweging. Bij de lokale speler wordt de invoer vermenigvuldigd met de sprintfactor en gedeeld door de sprintfactor van de wereld, zodat de waarde tijdens lopen onder `1.0` blijft en bij sprinten `1.0` bereikt. |
| `MovementY` | `float` | bewegingsgegevens | Invoer voor voorwaartse beweging, met dezelfde schaalberekening. |
| `Grounded` | `bool` | bewegingsvlag | Waar als de speler op de grond staat, zwemt, zit of het spel heeft gepauzeerd. |
| `Crouching` | `bool` | bewegingsvlag | Geeft aan of de speler hurkt. |
| `Prone` | `bool` | bewegingsvlag | Geeft aan of de speler platligt. |
| `Flying` | `bool` | bewegingsvlag | Waar tijdens het vliegen of het gebruik van de besturing voor gewichtloosheid. |
| `Sitting` | `bool` | bewegingsvlag | Waar zolang de speler een zitplaats gebruikt. |
| `Swimming` | `bool` | bewegingsvlag | Waar zolang de controller de zwemanimatie gebruikt. |
| `GestureLeft` | `float` | bewegingsgegevens | Gebaar van de linkerhand, zie [Handgebaren](/avatars/hand-gestures/). |
| `GestureRight` | `float` | bewegingsgegevens | Gebaar van de rechterhand. |
| `GestureLeftIdx` | `int` | lokale berekening | `GestureLeft` afgerond op het dichtstbijzijnde gehele getal. Het spel schrijft deze waarde telkens als het `GestureLeft` instelt. |
| `GestureRightIdx` | `int` | lokale berekening | Dezelfde berekening voor de rechterhand. |
| `Toggle` | `int` | bewegingsgegevens (byte) | Geselecteerde schakelstand, van `0` tot en met `7`. |
| `Emote` | `int` | bewegingsgegevens (byte) | Bij `0` speelt geen emote, bij `1` tot en met `8` spelen respectievelijk `Emote1` tot en met `Emote8`. Bij de lokale speler keert de waarde na 0,1 s terug naar `0`. |
| `CancelEmote` | `bool` | lokale berekening | Wordt ingesteld als een emote moet stoppen. Voor kopieën op andere clients gebeurt de berekening elk frame, zoals hieronder beschreven. |
| `AFK` | `bool` | bewegingsvlag | Waar als VR-AFK-detectie aanstaat en de headset is afgezet, of als de speler de AFK-schakelaar gebruikt. |
| `IsLocal` | `bool` | lokale berekening | Op de lokale avatar `true`, op elke kopie op een andere client `false`. |
| `IsFriend` | `bool` | lokale berekening | Geeft aan of de lokale speler bevriend is met de speler die de avatar draagt. Op de lokale avatar altijd `false`. |
| `DistanceTo` | `float` | lokale berekening | Afstand in meters van de lokale speler tot deze avatar. Op de lokale avatar `0`. |
| `VisemeIdx` | `int` | lokale berekening | Huidig viseem, van `0` tot en met `14`, op basis van de eigen lipsynchronisatie van de ontvanger. |
| `VisemeLoudness` | `float` | lokale berekening | Volume van het viseem. Bij lipsynchronisatie met visemen is de waarde `1 - peak` zolang het viseem `0` (stilte) is. Keer de waarde om voor een curve die bij spraak oploopt. In modi met één blendshape of met de kaakbone is dit het onbewerkte gewicht. |
| `VelocityX` | `float` | lokale berekening | Snelheid langs de X-as in het wereldcoördinatenstelsel. Op de lokale avatar de snelheid van de controller, op avatars van andere spelers de via het netwerk ontvangen snelheid van het hoofdobject. |
| `VelocityY` | `float` | lokale berekening | Snelheid langs de Y-as (verticaal) in het wereldcoördinatenstelsel. |
| `VelocityZ` | `float` | lokale berekening | Snelheid langs de Z-as in het wereldcoördinatenstelsel. |
| `IsAnimatorEnabled` | `bool` | lokale berekening | Vanaf de initialisatie `true`. Op avatars van andere spelers is de waarde `false` zolang het spel de avatar door culling op basis van beeld, afstand of rang verbergt. |

Vertrouw niet op de standaardwaarden van kernparameters in de controller. Het spel overschrijft ze bij de initialisatie van de avatar, na het vervangen van een zit- of sterfanimatie in een [override-slot](/avatars/override-slots-and-layers/), wanneer de instelling Dehumanize Remote Avatars van een kijker de Humanoid-rig van de avatar verwijdert of herstelt en wanneer een verborgen avatar van een andere speler weer wordt weergegeven. Bij de initialisatie is `IsAnimatorEnabled` op elke avatar, ook de lokale, `true`. De waarde van `DistanceTo` is tot de eerste update `-1`. In Lua geeft `Player.Core` ook `GestureLeftIdx` en `GestureRightIdx` terug als die niet in de controller zijn gedeclareerd.

### Wijzigingen aan de kernparameters [#what-changed]

`Swimming`, `AFK` en `IsAnimatorEnabled` behoren nu tot de kernparameters. In eerdere builds van het spel waren `Swimming` en `AFK` lokale, schrijfbare parameters. Ze zijn nu alleen-lezen en hun waarden bereiken andere spelers via de bewegingsvlaggen. `IsAnimatorEnabled` is nieuw.

In CCK 4.0.4 telt `IsAnimatorEnabled` niet mee voor het synchronisatiebudget van Advanced Avatar Settings.

## Overdracht van kernwaarden naar andere spelers [#how-core-values-reach-other-players]

De bewegingsgegevens van een speler bevatten `MovementX`, `MovementY`, `GestureLeft` en `GestureRight` als floats, `Emote` en `Toggle` als bytes en `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` en `AFK` als vlagbits. Elke ontvangende client schrijft die waarden elk frame naar de eigen kopie van de avatar. De ontvangers nemen de lokale waarde van `CancelEmote` niet over, maar berekenen deze zelf zoals hieronder beschreven.

Tijdens een sterfanimatie in een gevecht geldt een uitzondering. De ontvangende clients nemen `Grounded` en `Emote` pas weer over uit de bewegingsgegevens als de animatie is afgelopen.

Elke ontvanger berekent de overige waarden op basis van de eigen toestand, namelijk `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` en `IsAnimatorEnabled`.

Op de lokale avatar is `CancelEmote` gelijk aan `true` zolang er een emote speelt en de speler bewegingsinvoer geeft. Op avatars van andere spelers stelt de client bij de update per frame `CancelEmote` alleen in op `true` als diezelfde voorwaarden gelden en er geen sterfanimatie in een gevecht speelt. In alle andere gevallen is de waarde `false`. Het spel zet de waarde ook op `true` wanneer een verborgen avatar van een andere speler weer wordt weergegeven en aan het begin en einde van een sterfanimatie, tot de volgende reguliere update. Vóór 2026.4.0 namen de ontvangers de eigen waarde van `CancelEmote` van de speler over uit de bewegingsgegevens.

## Voorvoegsel `#` voor lokale parameters [#local-only--prefix]

Een parameter waarvan de naam met `#` begint, blijft lokaal. Lokale parameters en `Trigger`-parameters synchroniseren nooit en nemen geen AAS-budget in beslag. Gebruik een naam met `#` voor de toestand van een menu, schakelaars voor foutopsporing of andere zaken die op dezelfde client moeten blijven.

## Synchronisatie van overige parameters via AAS [#everything-else-aas-sync]

Een parameter synchroniseert via Advanced Avatar Settings als deze niet lokaal is, geen trigger of kernparameter is en niet door een animatiecurve wordt aangestuurd. Het selectievakje Advanced Settings op [CVR Avatar](/cck/components/cvr-avatar) moet daarvoor zijn aangevinkt en de parameter moet binnen het budget van 3200 bits passen. Zie [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/) voor de details.

## Kernparameters in scripts [#scripting-view]

Lua-scripts kunnen een deel van deze parameters uitlezen via `Player.Core` (zie [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` en `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` en `VelocityX/Y/Z` ontbreken in `Player.Core`. Als de avatar deze parameters declareert, zijn ze op de avatar uit te lezen met `Avatar.GetParameterAsBool` of `GetParameterAsFloat`.

WASM-scripts op werelden en props kunnen op de `Animator` van het hoofdobject van elke avatar kernparameters uitlezen, maar niet wijzigen. Haal de avatar op met `GetWornAvatar()` op een `CVR.Player` en het hoofdobject met `GetRootObject()`. Roep vervolgens `GetComponent<Animator>()` en `GetFloat`, `GetBool` of `GetInteger` aan. Controleer bij elke stap op `null`, want de avatar van de speler is mogelijk niet geladen op deze client. De avatar kan nog aan het laden zijn, geblokkeerd of uitgefilterd zijn, gedwongen als Lookalike worden weergegeven of na enige tijd verborgen te zijn geweest uit het geheugen zijn verwijderd. Bij een speler die alleen door de afstand of de instelling Max Shown Avatar Limit van de kijker verborgen is, verschijnt een [Lookalike](/avatars/lookalikes). Toch geeft `GetWornAvatar()` de avatar nog terug totdat het spel deze uit het geheugen verwijdert (Unload Hidden Avatars After, standaard 60 seconden). Bij een speler die door Cull Avatars by View is verborgen, blijft de functie de avatar teruggeven, omdat culling op basis van beeld de avatar nooit uit het geheugen verwijdert. In beide gevallen is het hoofdobject inactief en worden de kernparameters pas weer bijgewerkt zodra de avatar wordt weergegeven (zie [Schaling en culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Zoek de Animator telkens opnieuw op, want deze wordt vervangen wanneer de speler van avatar wisselt of een verborgen avatar opnieuw wordt geladen. Een parameter die niet in de controller is gedeclareerd, geeft bij het uitlezen `0` terug. Aanroepen van setters leiden tot een uitzondering, omdat de avatar buiten de eigen content van het script valt (`... requires Self scope, the target object is ExternalContent.`). In een avatarscript leiden ook `GetComponent` en de getters tot een uitzondering, net als elke aanroep met toegangscontrole (zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters/#wasm-scripts)).

Dit wereld- of propscript schrijft elk frame een logregel zolang de lokale speler met de linkerhand wijst en `Grounded` waar is.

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

Gebruik tijdens het testen een OSC-monitor op de verzendpoort van het spel om de waarden te volgen. Het spel meldt via OSC elke gedeclareerde parameter waarvan de waarde verandert, ook kernparameters (zie [OSC](/avatars/osc/)).
