---
title: "BodyControl"
description: "Tilstandsadfærd, der slår IK til eller fra for den lokale spillers hoved, bækken, arme, ben og lokomotion ved indgang i eller udgang fra en Animator-tilstand."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl lader en animation styre en kropsdel, der ellers følger sporing. Ved indgang og udgang sætter den IK-vægten for en del af den lokale spillers krop, så en emote kan bevæge armene, en siddestilling kan holde benene på plads, eller en dans kan forhindre den procedurebaserede lokomotion i at flytte fødderne. Gendan vægten i en senere tilstand eller i opgaverne ved udgang for at lade sporingen overtage kropsdelen igen.

## Felter [#fields]

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | Tom | Opgaver, der kører i `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | Tom | Opgaver, der kører i `OnStateExit`. |

Hver kropsdel kan kun optræde én gang pr. liste. Editoren viser kun kropsdele, som mangler på listen, og `OnValidate` fjerner dubletter.

## Opgavefelter [#task-fields]

Hver post er en `ABI.CCK.Components.BodyControlTask`.

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kropsdelen `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` eller `Locomotion`. |
| `targetWeight` | `float` (0 til 1) | `1` | IK-vægten. Inspector viser et rullemenuvalg, hvor Enabled skriver `1`, og Disabled skriver `0`. |
| `transitionDuration` | `float` | `0` | Det aktuelle spilbuild bruger ikke feltet. |
| `isBlend` | `bool` | `false` | Reserveret til en blandingstilstand, som editoren skjuler. Opgaver med `isBlend` slået til har ingen virkning i det aktuelle spilbuild. |

## IK pr. kropsdel [#what-each-part-controls]

Spillet gemmer vægtene for den lokale spiller, og IK-systemet læser dem for hvert billede. En kropsdel følger kun sin tracker, når sporing for delen er aktiv, og vægten er over nul. Ved `0` overtager animationen.

| Mål | Virkning ved vægten `0` |
| --- | --- |
| `Head` | Hovedets IK følger ikke længere headsettet. |
| `Pelvis` | Bækkenet følger ikke længere sin tracker. |
| `LeftArm`, `RightArm` | Armen rækker ikke længere mod sin controller. |
| `LeftLeg`, `RightLeg` | Benet følger ikke længere fodens tracker. |
| `Locomotion` | Spillet slår procedurebaserede skridt fra, så fødderne bliver, hvor animationen placerer dem. |

## Indgang og udgang [#enter-and-exit]

Opgaverne kører i listerækkefølge ved indgang og udgang og sætter vægten med det samme. Når tilstanden slutter, bevarer hver kropsdel sin vægt, indtil en anden opgave eller et script ændrer den. Spillet sætter alle vægte til `1`, når det fjerner den aktuelle avatar, f.eks. ved avatarskift. En vægt kan derfor ikke hænge ved på den næste avatar.

Lua-scripts kan skrive de samme vægte med metoderne `SetBodyControl...Weight` i [Player API](/lua/api/player-api). Den senest skrevne værdi gælder.

## Regler for synkronisering [#sync-rules]

BodyControl virker kun, når dens Animator sidder under den lokale spiller, dvs. på din egen avatar på din klient. På andre spilleres klienter kontrollerer adfærden placeringen første gang og udfører ingen opgaver. De andre spillere ser stadig resultatet, fordi de modtager den positur, som BodyControl ændrer på din klient. Adfærden er altid lokal og har derfor ingen indstilling for Local Only.

## Avatarer, props og verdener [#avatars-props-and-worlds]

| Indhold | Understøttelse |
| --- | --- |
| Avatarer | Ja, for bæreren, på avatarens hoved-Animator eller enhver anden Animator på avataren. |
| Props | Nej. En props Animator sidder ikke under den lokale spiller. |
| Verdener | Nej. Brug Lua-grænsefladen [Player API](/lua/api/player-api) til at ændre vægtene fra en verden. |
