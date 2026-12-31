---
title: "Erstatningsklip og Animator-lag"
description: "Klipnavne til emotes, skift, sæder og dødsfald i kamp (Emote1 til Emote8, ToggleDefault, LocSitting) og de Animator-lag, ChilloutVR bruger."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Emotes, de otte skiftetilstande, siddeanimationer og dødsanimationen i kamp fungerer ved, at spillet udskifter klip i den controller på din [CVR Avatar](/cck/components/cvr-avatar), som er angivet i Animation Overrides. Spillet finder hver plads til erstatningsklip ud fra navnet på et klip i den controller, som override-controlleren bygger på. Derfor virker en plads kun, hvis den underliggende controller indeholder et klip med præcis det navn. CCK'ens standardcontroller `AvatarAnimator` indeholder dem alle.

## Spillets opsætning af controlleren [#how-the-game-sets-up-your-controller]

Når avataren indlæses, sætter spillet controlleren fra Animation Overrides på CVR Avatar som controller for avatarens `Animator` på rodobjektet. Tomme pladser i controlleren får spillets eget klip med samme navn, hvis der findes et. Hvis avataren ikke har en override-controller, og dens `Animator` har en almindelig Animator Controller, erstatter spillet den med sin standardcontroller til avatarer, så dine egne lag forsvinder.

Spillet indstiller også følgende på rodobjektets `Animator`, uanset hvad du har gemt.

| Indstilling | Værdi |
|--------|-------|
| Apply Root Motion | Fra, så root motion i dine klip aldrig flytter spilleren |
| Update Mode | Normal (CCK afviser build med alle andre tilstande) |
| Keep Animator State On Disable | Til, så tilstande og parametre bevares, når avataren skjules |
| Culling Mode | Always Animate, både for din egen avatar og for kopier på andre spilleres klienter |

Animationer kan ikke flytte eller rotere selve rodobjektet (det GameObject, der har CVR Avatar og `Animator`). På din egen klient gemmer spillet rodobjektets lokale position og rotation, før `Animator` kører, og gendanner dem umiddelbart efter. Det gælder også, når spillet selv fremtvinger opdateringer af `Animator`. På andre spilleres klienter nulstilles avatarens rodobjekt til spillerens position og rotation pr. billede. Et klip, der animerer rodobjektets position eller rotation, har derfor ingen synlig virkning. Animér i stedet et underordnet objekt, f.eks. skelettet. Spillet nulstiller ikke rodobjektets skalering, så det registrerer stadig skaleringsanimationer fra det ældre system (se [Skalering og frasortering](/avatars/scaling-and-culling#legacy-scaling-animations)). Før 2026.6.0 gendannede spillet ikke rodobjektets position og rotation.

## Pladser til erstatningsklip for emotes [#emote-slots]

| Plads til erstatningsklip | Standardklip |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, pladsen bruges også midlertidigt til dødsanimationen i kamp (se nedenfor) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

På hurtigmenuens side med avatarhandlinger har kategorien Emotes otte knapper. Hver knap viser navnet på det klip, du har lagt på pladsen, eller standardnavnet fra tabellen, hvis pladsen er tom. Spillerne ser dermed navnet på dit klip. Hvis knappens navn svarer til et af standardnavnene, beholder den den pågældende emotes ikon. Alle andre navne får ikonet for brugerdefinerede emotes. Et tryk på en knap sætter kerneparameteren `Emote` til pladsens nummer i 0,1 s. Din controller skal skifte tilstand ud fra den værdi (se [Animator-parametre](/avatars/animator-parameters/)). Bevægelse under afspilning af en emote sætter `CancelEmote`, som standardcontrolleren bruger til at afslutte emoten. I Desktop-tilstand afspiller taltasterne 1 til 8 de samme otte emotes.

## Pladser til erstatningsklip for skiftetilstande [#toggle-slots]

| Plads til erstatningsklip | Standardnavn på knap | Værdi for `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

På samme side i hurtigmenuen har kategorien Toggles otte knapper. De viser navnene på dine erstatningsklip til skiftetilstandene og standardnavnene for de øvrige pladser. En knap sætter kerneparameteren `Toggle` til den tilhørende værdi, som de andre spillere modtager i dine bevægelsesdata. Skiftetilstande fungerer uafhængigt af Advanced Avatar Settings og bruger ingen plads i dets synkroniseringsbudget. I Desktop-tilstand vælger Ctrl sammen med en taltast fra 1 til 8 skiftetilstanden `0` til `7`.

## Siddeanimationer: `LocSitting` [#seat-animations-locsitting]

Hvis en verden eller en prop har en [CVR Interactable](/cck/components/cvr-interactable) med handlingen Sit At Position og et klip i Overwrite Sit Animation, indsætter spillet klippet på pladsen `LocSitting`, mens du sidder der. Når du rejser dig, gendanner spillet dit eget `LocSitting`-klip. Spillet gør det på alle klienters kopier af avataren, fordi andre klienter kan identificere sædet ud fra din siddetilstand og det sæde, du er fastgjort til. Spillet indsætter også sædets klip igen, hvis avataren indlæses eller udskiftes, mens du bliver siddende. Før 2026.4.0 fik kun din egen kopi sædets animation.

## Dødsanimation i kamp: `Emote3` [#combat-death-animation-emote3]

I en verden med et [Combat System](/cck/components/combat-system) ser andre spillere en dødsanimation på din avatar, når du bliver nedkæmpet. Deres klient indsætter spillets eget dødsanimationsklip på din plads `Emote3`, afspiller plads 3 og gendanner dit eget `Emote3`-klip, når den tid, der er angivet i feltet Respawn Time på Combat System, er gået. Hverken verdenen eller avataren vælger klippet, og din egen kopi af avataren afspiller det ikke. Under afspilningen ignorerer de andre spilleres kopier værdierne for `Grounded` og `Emote` i dine bevægelsesdata.

## Lag, som spillet bruger [#layers-the-game-uses]

| Lagnavn | Spillets brug af laget |
|------------|----------------------------|
| `Locomotion/Emotes` | Undersøger det klip, der afspilles på laget, for at afgøre, om en emote afspilles |
| `LeftHand` | Sætter lagets vægt til `0` under en emote og til `1`, når den slutter |
| `RightHand` | Samme som `LeftHand` |
| `Toggles` | Ingen funktion i spillet. Navnet indgår kun i standardcontrolleren |

Et klip på `Locomotion/Emotes` tæller som en emote, hvis navnet indeholder `Emote` eller er identisk med et af de otte emotenavne, dvs. navnene på dine erstatningsklip og standardnavnene (`Wave`, `Bow` osv.) for de pladser, du har ladet stå tomme. Spillet slår begge håndlag fra, mens et sådant klip afspilles, også når det er dit eget klip, så håndgestusserne ikke forstyrrer emoten. Efter den første emote lader spillet begge håndlag have vægten `1`, også hvis din controller havde givet dem en anden startvægt.

Andre spilleres kopier undersøger ikke klippet. Din klient angiver i dine bevægelsesdata, at en emote afspilles. De andre klienter skifter derefter håndlagenes vægt på samme måde, holder op med at følge din sporede kropsstilling og afspiller emoten fra kopiens egen `Animator`, indtil den slutter.

Giv et klip på `Locomotion/Emotes` et navn, der hverken indeholder `Emote` eller svarer til et emotenavn, hvis klippet skal afspilles uden at slå håndlagene fra. Da en omdøbning let kan bryde reglen, er det sikrere at lægge klippet på sit eget lag.
