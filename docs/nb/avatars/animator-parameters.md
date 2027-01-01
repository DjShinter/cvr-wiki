---
title: "Animator-parametere"
description: "Alle Animator-parametere ChilloutVR leser eller skriver på avatarer: 25 kjerneparametere, overføring til andre spillere, lokalt #-prefiks og skripting."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

Spillet styrer 25 parametere på avatarens Animator. Deklarer en parameter med riktig navn i kontrolleren, så skriver spillet verdien automatisk. Skript, OSC og menyen Advanced Settings kan ikke skrive til disse parameterne. På andre spilleres klienter kommer verdiene enten fra bevegelsesdataene dine eller fra klientens egne beregninger. Alle øvrige parametere synkroniseres via [Advanced Avatar Settings](/avatars/aas-bookkeeping/).

## Kjerneparametere [#core-parameters]

Alle de 25 kjerneparameterne er skrivebeskyttet for alle andre måter å sette parametere på (se [Parametersettere](/avatars/parameter-setters/)). Kolonnen Type angir hva slags verdi spillet skriver. Hvis du deklarerer en kjerneparameter med en annen type, konverterer spillet verdien som ved andre skriveoperasjoner. For Int avrunder det til nærmeste heltall, for Bool blir verdien `true` ved `0.5` eller høyere, og en Trigger aktiveres ved `0.5` eller høyere og tilbakestilles under denne grensen. CCKs standardkontroller `AvatarAnimator` deklarerer `Emote` og `Toggle` som Float og `CancelEmote` som Trigger.

| Navn | Type | Kilde på mottakerklienten | Merknader |
| --- | --- | --- | --- |
| `MovementX` | `float` | Bevegelsesdata | Inndata for sideveis bevegelse. For den lokale spilleren ganger spillet inndataene med sprintfaktoren og deler på verdenens sprintfaktor, slik at verdien holder seg under `1.0` ved gange og når `1.0` ved sprint. |
| `MovementY` | `float` | Bevegelsesdata | Inndata for bevegelse fremover, med samme skalering. |
| `Grounded` | `bool` | Bevegelsesflagg | Sann når spilleren har bakkekontakt, svømmer eller sitter, eller spillet står på pause. |
| `Crouching` | `bool` | Bevegelsesflagg | Angir om spilleren sitter på huk. |
| `Prone` | `bool` | Bevegelsesflagg | Angir om spilleren ligger på magen. |
| `Flying` | `bool` | Bevegelsesflagg | Sann under flyging eller ved bruk av styring i vektløshet. |
| `Sitting` | `bool` | Bevegelsesflagg | Sann når spilleren sitter i et sete. |
| `Swimming` | `bool` | Bevegelsesflagg | Sann mens kontrolleren bruker svømmeanimasjonen. |
| `GestureLeft` | `float` | Bevegelsesdata | Håndbevegelse med venstre hånd, se [Håndbevegelser](/avatars/hand-gestures/). |
| `GestureRight` | `float` | Bevegelsesdata | Håndbevegelse med høyre hånd. |
| `GestureLeftIdx` | `int` | Lokal beregning | `GestureLeft` avrundet til nærmeste heltall. Spillet skriver verdien hver gang det skriver til `GestureLeft`. |
| `GestureRightIdx` | `int` | Lokal beregning | Tilsvarende verdi for høyre hånd. |
| `Toggle` | `int` | Bevegelsesdata (byte) | Valgt tilstand for vekslevalget, fra `0` til `7`. |
| `Emote` | `int` | Bevegelsesdata (byte) | `0` betyr ingen emote, mens `1` til `8` spiller av `Emote1` til `Emote8`. For den lokale spilleren går verdien tilbake til `0` etter 0,1 s. |
| `CancelEmote` | `bool` | Lokal beregning | Spillet setter flagget når en emote skal avbrytes. Mottakerklientene beregner verdien for hvert bilde, se nedenfor. |
| `AFK` | `bool` | Bevegelsesflagg | Sann når AFK-registrering i VR er aktiv og spilleren har tatt av hodesettet, eller når spilleren har brukt vekslevalget for AFK. |
| `IsLocal` | `bool` | Lokal beregning | `true` på den lokale avataren og `false` på alle kopier av andre spilleres avatarer. |
| `IsFriend` | `bool` | Lokal beregning | Angir om den som ser avataren, er venn med spilleren som bruker den. Alltid `false` på den lokale avataren. |
| `DistanceTo` | `float` | Lokal beregning | Avstanden i meter fra den lokale spilleren til avataren. `0` på den lokale avataren. |
| `VisemeIdx` | `int` | Lokal beregning | Gjeldende visem fra `0` til `14`, fra mottakerklientens egen leppesynkronisering. |
| `VisemeLoudness` | `float` | Lokal beregning | Visemets lydstyrke. Med visembasert leppesynkronisering er verdien `1 - peak` når visemet er `0` (stillhet), så inverter verdien hvis du vil ha en kurve som stiger når spilleren snakker. I modusene med én blendshape eller kjevebein brukes vekten direkte. |
| `VelocityX` | `float` | Lokal beregning | Hastighet langs X-aksen i verdenskoordinater: kontrollerens hastighet på den lokale avataren og rotobjektets hastighet fra nettverket på andre spilleres avatarer. |
| `VelocityY` | `float` | Lokal beregning | Hastighet langs Y-aksen (vertikalt) i verdenskoordinater. |
| `VelocityZ` | `float` | Lokal beregning | Hastighet langs Z-aksen i verdenskoordinater. |
| `IsAnimatorEnabled` | `bool` | Lokal beregning | `true` fra oppsettet av. På andre spilleres avatarer er verdien `false` mens spillet skjuler avataren på grunn av synsfelt, avstand eller rang. |

Unngå å basere oppsettet på kontrollerens standardverdier for kjerneparameterne. Spillet overskriver dem med egne verdier når det setter opp avataren, etter at en sitte- eller dødsanimasjon er satt inn i en [overstyringsplass](/avatars/override-slots-and-layers/), når innstillingen Dehumanize Remote Avatars hos den som ser avataren, fjerner eller gjenoppretter avatarens humanoidrigg, og når en skjult kopi av en annen spillers avatar vises igjen. Ved oppsett er `IsAnimatorEnabled` satt til `true` på alle avatarer, inkludert din egen, og `DistanceTo` er `-1` frem til første oppdatering. I Lua rapporterer `Player.Core` verdiene for `GestureLeftIdx` og `GestureRightIdx` selv om kontrolleren ikke deklarerer dem.

### Endringer i kjerneparameterne [#what-changed]

`Swimming`, `AFK` og `IsAnimatorEnabled` er nå kjerneparametere. I tidligere spillbuilds var `Swimming` og `AFK` lokale parametere som kunne endres. Nå er de skrivebeskyttet og overføres som bevegelsesflagg til andre spillere. `IsAnimatorEnabled` er ny.

I CCK 4.0.4 teller ikke `IsAnimatorEnabled` med i synkroniseringsbudsjettet for Advanced Avatar Settings.

## Nettverkssynkronisering av kjerneparametere [#how-core-values-reach-other-players]

Bevegelsesdataene dine inneholder `MovementX`, `MovementY`, `GestureLeft` og `GestureRight` som flyttall, `Emote` og `Toggle` som byte og `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` og `AFK` som flaggbiter. For hvert bilde skriver alle mottakerklientene disse verdiene til sin kopi av avataren din. Mottakerklientene bruker ikke din egen verdi for `CancelEmote`, men beregner den selv som beskrevet nedenfor.

Et unntak gjelder under avspilling av en dødsanimasjon fra kampsystemet. Da slutter mottakerklientene å bruke `Grounded` og `Emote` fra bevegelsesdataene dine til animasjonen er ferdig.

Hver mottakerklient beregner resten ut fra sin egen tilstand: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` og `IsAnimatorEnabled`.

På din egen avatar er `CancelEmote` satt til `true` når en emote spilles av og du gir inndata for bevegelse. På andre spilleres avatarer setter oppdateringen for hvert bilde `CancelEmote` til `true` bare hvis en emote spilles av og spilleren gir inndata for bevegelse, unntatt under dødsanimasjoner fra kampsystemet. Ellers settes verdien til `false`. Spillet tvinger også verdien til `true` når en skjult avatar vises igjen, og ved starten og slutten av en dødsanimasjon, frem til neste vanlige oppdatering. Før 2026.4.0 brukte mottakerklientene verdien for `CancelEmote` fra bevegelsesdataene til spilleren som brukte avataren.

## Prefikset `#` for lokale parametere [#local-only--prefix]

En parameter er lokal hvis navnet begynner med `#`. Spillet synkroniserer aldri lokale parametere eller parametere av typen `Trigger`, og ingen av dem tar plass i bitbudsjettet for AAS. Bruk et navn med `#` for menytilstander, vekslevalg for feilsøking og annet som skal forbli på din egen klient.

## AAS-synkronisering av øvrige parametere [#everything-else-aas-sync]

Spillet synkroniserer en parameter via Advanced Avatar Settings hvis den verken er lokal, av typen Trigger, en kjerneparameter eller styrt av en animasjonskurve. Avkrysningsboksen Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) må være merket av, og parameteren må få plass i bitbudsjettet på 3200 biter. Se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/) for detaljer.

## Tilgang fra skript [#scripting-view]

Lua-skript kan lese følgende parametere via `Player.Core` (se [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` og `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` og `VelocityX/Y/Z` mangler i `Player.Core`. Hvis avataren deklarerer dem, kan du lese dem direkte fra avataren med `Avatar.GetParameterAsBool` eller `GetParameterAsFloat`.

WASM-skript i verdener og propper kan lese kjerneparameterne til alle spillere fra `Animator` på avatarens rotobjekt. Skriptene kan ikke endre dem. Hent avataren med `GetWornAvatar()` på en `CVR.Player` og rotobjektet med `GetRootObject()`. Kall deretter `GetComponent<Animator>()` og `GetFloat`, `GetBool` eller `GetInteger`. Kontroller om resultatet er `null` i hvert trinn, siden spillerens avatar kanskje ikke er lastet inn på klienten. Den kan fortsatt være under innlasting, være blokkert eller filtrert, være tvunget til å vises som Lookalike eller ha blitt fjernet fra minnet etter å ha vært skjult en stund. Hvis en spiller er skjult bare på grunn av avstand eller innstillingen Max Shown Avatar Limit hos den som ser avataren, vises spilleren som en [Lookalike](/avatars/lookalikes), men `GetWornAvatar()` returnerer fortsatt avataren frem til spillet fjerner den fra minnet (Unload Hidden Avatars After, 60 sekunder som standard). Hvis avataren skjules av Cull Avatars by View, fortsetter metoden å returnere avataren, siden skjuling utenfor synsfeltet aldri fjerner den fra minnet. I begge tilfeller er rotobjektet inaktivt, og kjerneparameterne oppdateres ikke før avataren vises igjen (se [Skalering og skjuling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Hent Animator på nytt ved behov, siden komponenten erstattes når spilleren bytter avatar eller en skjult avatar lastes inn på nytt. Hvis kontrolleren ikke deklarerer parameteren, får du verdien `0`. Setterne kaster unntak fordi avataren ikke er ditt eget innhold (`... requires Self scope, the target object is ExternalContent.`). I avatarskript kaster også `GetComponent` og lesemetodene unntak, som alle kall med tilgangskontroll (se [Parametersettere](/avatars/parameter-setters/#wasm-scripts)).

Dette verdens- eller propskriptet skriver en logglinje for hvert bilde mens den lokale spilleren peker med venstre hånd og `Grounded` er sann:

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

Bruk en OSC-monitor på spillets utgående port hvis du vil følge med på verdiene under testing. Spillet rapporterer alle deklarerte parametere via OSC når verdiene endres, inkludert kjerneparameterne (se [OSC](/avatars/osc/)).
