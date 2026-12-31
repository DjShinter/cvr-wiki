---
title: "BodyControl"
description: "Tilstandsadfærd, der slår IK til eller fra for den lokale spillers hoved, bækken, arme, ben og lokomotion, når Animator går ind i eller forlader en tilstand."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

Med BodyControl kan en avataranimation overtage styringen af en kropsdel fra sporingen. Når Animator går ind i eller forlader en tilstand, ændrer BodyControl IK-vægten for en kropsdel hos den lokale spiller. På den måde kan en emote bevæge armene, en siddestilling holde benene på plads, og en dans forhindre lokomotionen i at flytte fødderne. Gendan vægten i en senere tilstand eller i opgaverne ved udgang, så sporingen igen styrer kropsdelen.

## Felter [#fields]

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | Tom | Opgaver, der kører ved indgang i tilstanden. |
| `ExitTasks` | `List<BodyControlTask>` | Tom | Opgaver, der kører ved udgang fra tilstanden. |

En kropsdel må højst forekomme én gang på hver liste. Editoren tilbyder kun de kropsdele, der endnu ikke er på listen, og fjerner dubletter.

## Opgavefelter [#task-fields]

Hver post på de to lister har følgende felter.

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kropsdelen: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` eller `Locomotion`. |
| `targetWeight` | `float` (0 til 1) | `1` | Den IK-vægt, opgaven skal sætte. I Inspector vises en rullemenu, hvor Enabled skriver `1`, og Disabled skriver `0`. |
| `transitionDuration` | `float` | `0` | Bruges ikke i det aktuelle spilbuild. |
| `isBlend` | `bool` | `false` | Reserveret til en blandingstilstand, som editoren skjuler. I det aktuelle spilbuild har en opgave med `isBlend` slået til ingen virkning. |

## IK pr. kropsdel [#what-each-part-controls]

Spillet gemmer den lokale spillers vægte, og IK-systemet læser dem for hvert billede. Kropsdelen følger kun sin tracker, hvis sporingen af kropsdelen er aktiv, og vægten er større end nul. Ved `0` styrer animationen kropsdelen.

| Mål | Virkning ved vægten `0` |
| --- | --- |
| `Head` | Hovedet følger ikke længere headsettet via IK. |
| `Pelvis` | Bækkenet følger ikke længere sin tracker. |
| `LeftArm`, `RightArm` | Armen følger ikke længere controllerens position. |
| `LeftLeg`, `RightLeg` | Benet følger ikke længere fodens tracker. |
| `Locomotion` | Spillet slår automatisk skridtberegning fra, så fødderne bliver, hvor animationen placerer dem. |

## Indgang og udgang [#enter-and-exit]

Ved indgang og udgang kører opgaverne i den rækkefølge, de står på listen, og sætter vægten med det samme. Vægtene nulstilles ikke automatisk, når tilstanden slutter, så en deaktiveret kropsdel forbliver deaktiveret, indtil en anden opgave eller et script aktiverer den igen. Når spillet fjerner din avatar, f.eks. ved avatarskift, sætter det alle vægte til `1`, så en fastlåst vægt aldrig følger med over på den næste avatar.

Lua-scripts kan ændre de samme vægte med metoderne `SetBodyControl...Weight` i [Player API](/lua/api/player-api). Den sidst skrevne værdi gælder.

## Regler for synkronisering [#sync-rules]

BodyControl har kun virkning, når den Animator, den sidder på, befinder sig under den lokale spiller, dvs. på din egen avatar på din egen klient. På alle andre klienter kontrollerer BodyControl dette første gang den kører, og udfører derefter ingen opgaver. De andre spillere ser alligevel resultatet, fordi BodyControl ændrer avatarens positur på din klient, og det er denne positur, de modtager. Indstillingen Local Only findes ikke, da tilstandsadfærden altid virker lokalt.

## Avatarer, props og verdener [#avatars-props-and-worlds]

| Indhold | Understøttelse |
| --- | --- |
| Avatarer | Ja, for spilleren, der bruger avataren, på avatarens hoved-Animator eller enhver anden Animator på avataren. |
| Props | Nej. En props Animator befinder sig ikke under den lokale spiller. |
| Verdener | Nej. Brug Luas [Player API](/lua/api/player-api) til at ændre disse vægte fra en verden. |
