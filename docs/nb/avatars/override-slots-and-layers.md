---
title: "Overstyringsplasser og lag"
description: "Klippnavn ved emotes, vekslevalg, seter og dødsfall i kamp (Emote1 til Emote8, ToggleDefault, LocSitting) og Animator-lagene ChilloutVR bruker."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Emotes, de åtte tilstandsvalgene, sitteanimasjoner og dødsanimasjonen i kamp fungerer ved at spillet bytter ut klipp i kontrolleren angitt i Animation Overrides på [CVR Avatar](/cck/components/cvr-avatar). Spillet finner hver overstyringsplass ut fra navnet på et klipp i kontrolleren som ligger til grunn for overstyringene. Plassen fungerer derfor bare hvis denne kontrolleren inneholder et klipp med nøyaktig samme navn. Standardkontrolleren `AvatarAnimator` i CCK har alle plassene.

## Oppsett av Animator-kontrolleren [#how-the-game-sets-up-your-controller]

Når avataren lastes inn, setter spillet kontrolleren fra Animation Overrides i CVR Avatar på avatarens `Animator` på rotobjektet. Plasser du lar stå tomme, får spillets eget klipp med samme navn hvis det finnes. Hvis avataren mangler en overstyringskontroller og `Animator` har en vanlig Animator Controller, erstatter spillet den med standardkontrolleren for avatarer. Da forsvinner også dine egne lag.

Spillet angir også noen innstillinger for `Animator` på rotobjektet, uavhengig av hva du har lagret:

| Innstilling | Verdi |
|--------|-------|
| Apply Root Motion | Av, slik at rotbevegelse i klippene aldri flytter spilleren |
| Update Mode | Normal (CCK nekter å bygge med andre modi) |
| Keep Animator State On Disable | På, slik at tilstander og parametere beholdes når avataren skjules |
| Culling Mode | Always Animate, både på din egen avatar og på andre spilleres kopier |

Animasjoner kan ikke flytte eller rotere selve rotobjektet (GameObject-et med CVR Avatar og `Animator`). På din egen klient lagrer spillet rotobjektets lokale posisjon og rotasjon før `Animator` kjører, og gjenoppretter dem rett etterpå. Det samme gjelder når spillet selv tvinger frem oppdateringer av `Animator`. På andre spilleres klienter tilbakestiller spillet avatarens rotobjekt til spillerens posisjon og rotasjon for hvert bilde. Et klipp som animerer rotobjektets posisjon eller rotasjon, får derfor ingen synlig virkning. Animer heller et underordnet objekt, for eksempel skjelettet. Skaleringen av rotobjektet tilbakestilles ikke, så spillet oppdager fortsatt eldre skaleringsanimasjoner (se [Skalering og skjuling](/avatars/scaling-and-culling#legacy-scaling-animations)). Før 2026.6.0 gjenopprettet ikke spillet rotobjektets posisjon og rotasjon.

## Overstyringsplasser for emotes [#emote-slots]

| Overstyringsplass | Standardklipp |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, plassen brukes også midlertidig til dødsanimasjonen i kamp (se nedenfor) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

På siden for avatarhandlinger i Quick Menu har kategorien Emotes åtte knapper. Hver knapp viser navnet på klippet du har lagt på plassen, eller standardnavnet ovenfor hvis plassen står tom. Spillerne ser dermed klippnavnene dine. En knapp med et av standardnavnene beholder ikonet for den emoten, mens andre navn får ikonet for egendefinerte emotes. Et knappetrykk setter kjerneparameteren `Emote` til plassens nummer i 0,1 s, og kontrolleren må ha en overgang basert på denne verdien (se [Animator-parametere](/avatars/animator-parameters/)). Hvis spilleren beveger seg under en emote, setter spillet `CancelEmote`, slik at standardkontrolleren avslutter emoten. I skrivebordsmodus spiller talltastene 1 til 8 av de samme åtte emotene.

## Overstyringsplasser for vekslevalg [#toggle-slots]

| Overstyringsplass | Standardnavn på knappen | Verdi for `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

På samme side i Quick Menu har kategorien Toggles åtte knapper med klippnavnene for plassene du har overstyrt, og standardnavnene for de øvrige. Hver knapp setter kjerneparameteren `Toggle` til sin verdi, og verdien når andre spillere gjennom bevegelsesdataene dine. Tilstandsvalgene er uavhengige av Advanced Avatar Settings og bruker ingenting av synkroniseringsbudsjettet der. I skrivebordsmodus velger Ctrl sammen med en talltast fra 1 til 8 tilstandsvalg fra `0` til `7`.

## Sitteanimasjoner: `LocSitting` [#seat-animations-locsitting]

Når handlingen Sit At Position på en [CVR Interactable](/cck/components/cvr-interactable) i en verden eller prop har en Overwrite Sit Animation, setter spillet dette klippet inn på plassen `LocSitting` mens du sitter der. Når du reiser deg, gjenoppretter spillet ditt eget `LocSitting`-klipp. Dette skjer på alle kopier av avataren din. Andre klienter finner setet ut fra sittetilstanden din og setet du er knyttet til. Spillet legger også inn klippet på nytt hvis avataren lastes inn eller byttes mens du fortsatt sitter. Før 2026.4.0 fikk bare din egen avatarkopi setets animasjon.

## Dødsanimasjon i kamp: `Emote3` [#combat-death-animation-emote3]

I en verden med [Combat System](/cck/components/combat-system) ser andre spillere en dødsanimasjon på avataren din når du blir slått ut. Klientene deres setter spillets eget dødsklipp inn på plassen `Emote3`, spiller av klippet på plass 3 og gjenoppretter ditt eget `Emote3`-klipp etter tiden angitt i Respawn Time på Combat System. Verken verdenen eller avataren din bestemmer dødsklippet, og din egen avatarkopi spiller det ikke av. Under avspillingen ignorerer kopiene hos andre spillere verdiene for `Grounded` og `Emote` i bevegelsesdataene dine.

## Lagene spillet bruker [#layers-the-game-uses]

| Lagnavn | Bruk |
|------------|----------------------------|
| `Locomotion/Emotes` | Leser klippet som spilles av på laget for å avgjøre om en emote pågår |
| `LeftHand` | Setter lagvekten til `0` under en emote og til `1` når den avsluttes |
| `RightHand` | Samme som `LeftHand` |
| `Toggles` | Ingen funksjon i spillet. Navnet inngår bare i standardkontrolleren. |

Et klipp på `Locomotion/Emotes` regnes som en emote hvis navnet inneholder `Emote` eller samsvarer med ett av de åtte emote-navnene: navnene på klippene du har overstyrt, samt standardnavnene (`Wave`, `Bow` og så videre) for plasser du har latt stå tomme. Alle slike klipp, også dine egne, slår av de to håndlagene under avspilling, slik at håndbevegelsene ikke kommer i konflikt med emoten. Etter den første emoten lar spillet begge håndlagene stå med lagvekt `1`, selv om kontrolleren hadde en annen startvekt for dem.

Avatarkopiene hos andre spillere sjekker ikke selve klippet. Klienten din angir i bevegelsesdataene at en emote spilles av. De andre kopiene endrer da håndlagene på samme måte, slutter å følge posituren fra sporingen din og spiller av emoten med sin egen `Animator` til den avsluttes.

Hvis du vil legge et klipp på `Locomotion/Emotes` uten å slå av håndlagene, må du gi klippet et navn som verken inneholder `Emote` eller samsvarer med et emote-navn. En endring av klippnavnet kan lett bryte dette oppsettet, så det er tryggere å legge klippet på et eget lag.
