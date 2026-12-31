---
title: "Override-slots en Animator-lagen"
description: "Clipnamen voor emotes, schakelstanden, zitplaatsen en sterfte in gevechten (Emote1 t/m Emote8, ToggleDefault, LocSitting) en Animator-lagen in ChilloutVR."
tags: [avatars, animator, emotes, layers]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "78ce6c0ae1ce"
---

Emotes, de acht schakelstanden, zitanimaties en de sterfanimatie in gevechten werken allemaal door clips in de controller bij Animation Overrides op de [CVR Avatar](/cck/components/cvr-avatar) te vervangen. Het spel zoekt elk slot op aan de hand van een clipnaam in de controller waarop de overridecontroller is gebaseerd. Een slot werkt dus alleen als die basiscontroller een clip met exact die naam bevat. De standaardcontroller `AvatarAnimator` van de CCK bevat alle slots.

## Initialisatie van de controller [#how-the-game-sets-up-your-controller]

Bij het laden van de avatar wijst het spel de controller uit Animation Overrides op de CVR Avatar toe aan de `Animator` op het hoofdobject van de avatar. Voor lege slots gebruikt het spel zijn eigen clip met dezelfde naam, als die beschikbaar is. Als de avatar geen overridecontroller heeft en de `Animator` een gewone Animator Controller bevat, vervangt het spel die controller door de standaardcontroller voor avatars, waardoor de eigen lagen verdwijnen.

Het spel stelt daarnaast enkele opties van de `Animator` op het hoofdobject in, ongeacht de opgeslagen instellingen.

| Optie | Waarde |
|--------|-------|
| Apply Root Motion | Uit, zodat root motion in de clips de speler nooit verplaatst |
| Update Mode | Normal (de CCK weigert een build met een andere modus) |
| Keep Animator State On Disable | Aan, zodat toestanden en parameters behouden blijven wanneer de avatar verborgen wordt |
| Culling Mode | Always Animate, zowel op de eigen avatar als op de kopieën bij andere spelers |

Animaties kunnen het hoofdobject zelf (het GameObject met CVR Avatar en de `Animator`) niet verplaatsen of draaien. Op de eigen client slaat het spel de lokale positie en rotatie van het hoofdobject op voordat de `Animator` wordt bijgewerkt en zet beide direct daarna terug, ook bij updates van de `Animator` die het spel zelf afdwingt. Op de clients van andere spelers zet het spel het hoofdobject van de avatar elk frame terug op de positie en rotatie van de speler. Een clip die de positie of rotatie van het hoofdobject animeert, heeft dus geen zichtbaar effect. Animeer in plaats daarvan een onderliggend object, zoals het armatuur. De schaal van het hoofdobject wordt niet teruggezet, zodat legacy-schaalanimaties nog steeds worden herkend (zie [Schaling en culling](/avatars/scaling-and-culling#legacy-scaling-animations)). Vóór 2026.6.0 zette het spel het hoofdobject niet terug.

## Override-slots voor emotes [#emote-slots]

| Slot | Standaardclip |
|------|--------------|
| `Emote1` | `Wave` |
| `Emote2` | `Bow` |
| `Emote3` | `Die`, ook tijdelijk gebruikt voor de sterfanimatie in gevechten (zie hieronder) |
| `Emote4` | `Backflip` |
| `Emote5` | `Point` |
| `Emote6` | `Sad` |
| `Emote7` | `Salute` |
| `Emote8` | `Dance` |

De pagina met avataracties in het Quick Menu bevat de categorie Emotes met acht knoppen. Elke knop toont de naam van de clip in het betreffende slot, of de standaardnaam uit de tabel als het slot leeg is. Spelers lezen dus de naam van de eigen clip. Een knop met een van de standaardnamen behoudt het pictogram van die emote, terwijl elke andere naam het pictogram voor een aangepaste emote krijgt. Bij het indrukken van een knop krijgt de kernparameter `Emote` gedurende 0,1 s het slotnummer. De controller moet op die waarde een overgang maken (zie [Animator-parameters](/avatars/animator-parameters/)). Als de speler tijdens een emote beweegt, stelt het spel `CancelEmote` in. De standaardcontroller beëindigt zo de emote. In desktopmodus spelen de cijfertoetsen 1 tot en met 8 dezelfde acht emotes af.

## Override-slots voor schakelstanden [#toggle-slots]

| Slot | Standaardnaam van de knop | Waarde van `Toggle` |
|------|---------------------|----------------|
| `ToggleDefault` | Default | `0` |
| `ToggleState1` | State 1 | `1` |
| `ToggleState2` | State 2 | `2` |
| `ToggleState3` | State 3 | `3` |
| `ToggleState4` | State 4 | `4` |
| `ToggleState5` | State 5 | `5` |
| `ToggleState6` | State 6 | `6` |
| `ToggleState7` | State 7 | `7` |

Op dezelfde pagina in het Quick Menu staat de categorie Toggles met acht knoppen. De labels zijn de namen van de vervangende clips voor de ingevulde override-slots en de standaardnamen voor de overige slots. Elke knop stelt de kernparameter `Toggle` in op de bijbehorende waarde, die via de bewegingsgegevens van de speler bij andere spelers terechtkomt. Schakelstanden staan los van Advanced Avatar Settings en gebruiken niets van het bijbehorende synchronisatiebudget. In desktopmodus selecteert Ctrl in combinatie met een cijfertoets van 1 tot en met 8 de schakelstanden `0` tot `7`.

## Zitanimaties: `LocSitting` [#seat-animations-locsitting]

Als bij de actie Sit At Position van een [CVR Interactable](/cck/components/cvr-interactable) in een wereld of prop een Overwrite Sit Animation is ingesteld, plaatst het spel die clip in het slot `LocSitting` zolang de speler daar zit. Bij het opstaan zet het spel de eigen clip voor `LocSitting` terug. Dit gebeurt bij alle kopieën van de avatar. De andere clients leiden de zitplaats af uit de zittende toestand van de speler en de zitplaats waaraan de speler gekoppeld is. Het spel stelt de clip ook opnieuw in als de avatar wordt geladen of gewisseld terwijl de speler blijft zitten. Vóór 2026.4.0 kreeg alleen de eigen kopie de animatie van de zitplaats.

## Sterfanimatie in gevechten: `Emote3` [#combat-death-animation-emote3]

In een wereld met een [Combat System](/cck/components/combat-system) zien andere spelers een sterfanimatie op de avatar zodra de speler is uitgeschakeld. Hun client plaatst de sterfanimatieclip van het spel in het slot `Emote3` van die avatar, speelt slot 3 af en zet na de Respawn Time van het Combat System de eigen clip voor `Emote3` van de avatar terug. De wereld en de avatar hebben geen invloed op de keuze van die clip. De lokale kopie van de avatar speelt de animatie niet af. Zolang de animatie speelt, negeren de kopieën bij andere spelers de waarden van `Grounded` en `Emote` in de bewegingsgegevens.

## Animator-lagen die het spel gebruikt [#layers-the-game-uses]

| Laagnaam | Werking |
|------------|----------------------------|
| `Locomotion/Emotes` | Leest de actieve clip uit om te bepalen of er een emote speelt |
| `LeftHand` | Stelt het gewicht in op `0` zolang een emote speelt en op `1` zodra die eindigt |
| `RightHand` | Dezelfde werking als `LeftHand` |
| `Toggles` | Geen bijzondere werking. De naam is alleen onderdeel van de standaardcontroller |

Een clip op `Locomotion/Emotes` telt als emote als de naam `Emote` bevat of gelijk is aan een van de acht emotenamen: de namen van de vervangende clips en de standaardnamen (`Wave`, `Bow` enzovoort) van de lege slots. Zolang zo'n clip speelt, schakelt het spel beide handlagen uit, ook bij eigen clips, zodat de handgebaren de emote niet verstoren. Na de eerste emote laat het spel beide handlagen op gewicht `1` staan, zelfs als de controller met een ander gewicht begon.

De kopieën bij andere spelers controleren de clip niet. De client van de speler die de avatar draagt, geeft via de bewegingsgegevens door dat er een emote speelt. De ontvangende clients schakelen de handlagen op dezelfde manier om. Hun kopieën volgen de getrackte pose van de speler niet meer en spelen de emote af vanuit hun eigen `Animator` totdat die eindigt.

Om een clip op `Locomotion/Emotes` te gebruiken zonder de handlagen uit te schakelen, moet de clipnaam vrij zijn van `Emote` en mag die niet overeenkomen met een emotenaam. Bij het hernoemen van een clip kan dat gemakkelijk misgaan. Een aparte laag voor de clip is daarom de veiligere keuze.
