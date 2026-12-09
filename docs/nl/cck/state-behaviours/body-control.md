---
title: "BodyControl"
description: "State behaviour dat bij het betreden of verlaten van een Animator-toestand de IK voor hoofd, bekken, armen, benen en voortbeweging van de lokale speler in- of uitschakelt."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl laat een avataranimatie de aansturing van een lichaamsdeel overnemen van de tracking. Bij het betreden of verlaten van een toestand stelt het behaviour het IK-gewicht voor dat lichaamsdeel in bij de lokale speler. Zo kan een emote de armen bewegen, een zithouding de benen op hun plaats houden of een dans de automatische stappen onderdrukken. Herstel het gewicht in een latere toestand of in de taken bij het verlaten van de toestand om de aansturing terug te geven aan de tracking.

## Velden [#fields]

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | leeg | Taken die in `OnStateEnter` worden uitgevoerd. |
| `ExitTasks` | `List<BodyControlTask>` | leeg | Taken die in `OnStateExit` worden uitgevoerd. |

Elk lichaamsdeel mag maximaal één keer per lijst voorkomen. De editor toont alleen lichaamsdelen die nog ontbreken en `OnValidate` verwijdert dubbele vermeldingen.

## Taakvelden [#task-fields]

Elk item is een `ABI.CCK.Components.BodyControlTask`.

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Het lichaamsdeel, met als opties `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` en `Locomotion`. |
| `targetWeight` | `float` (0 tot 1) | `1` | Het in te stellen IK-gewicht. In het keuzemenu van de Inspector schrijft Enabled de waarde `1` en Disabled de waarde `0`. |
| `transitionDuration` | `float` | `0` | De huidige spelbuild gebruikt dit veld niet. |
| `isBlend` | `bool` | `false` | Gereserveerd voor een blendmodus die de editor verbergt. In de huidige spelbuild heeft een taak met `isBlend` aan geen effect. |

## Aansturing per lichaamsdeel [#what-each-part-controls]

Het IK-systeem leest elk frame de gewichten van de lokale speler uit. Een lichaamsdeel volgt de tracker alleen als de tracking voor dat lichaamsdeel actief is en het gewicht groter is dan nul. Bij `0` stuurt de animatie het lichaamsdeel aan.

| Doel | Effect bij gewicht `0` |
| --- | --- |
| `Head` | Het hoofd volgt de headset niet meer via IK. |
| `Pelvis` | Het bekken volgt de tracker niet meer. |
| `LeftArm`, `RightArm` | De arm reikt niet meer naar de controller. |
| `LeftLeg`, `RightLeg` | Het been volgt de voettracker niet meer. |
| `Locomotion` | Het systeem schakelt automatisch stappen uit, zodat de voeten blijven staan waar de animatie ze plaatst. |

## Betreden en verlaten van een toestand [#enter-and-exit]

De taken lopen in lijstvolgorde zodra de Animator de toestand betreedt of verlaat en stellen het gewicht direct in. Het einde van een toestand herstelt geen gewichten. Een uitgeschakeld lichaamsdeel blijft daarom uitgeschakeld totdat een andere taak of een script het opnieuw inschakelt. Wanneer het spel de lokale avatar verwijdert, bijvoorbeeld bij een avatarwisseling, herstelt het alle gewichten naar `1`. Achtergebleven waarden gaan dus niet mee naar de volgende avatar.

Lua-scripts kunnen dezelfde gewichten instellen met de methoden `SetBodyControl...Weight` van de [Player API](/lua/api/player-api). De laatst geschreven waarde geldt.

## Synchronisatieregels [#sync-rules]

BodyControl werkt alleen als de Animator onder de lokale speler staat, dus op de eigen avatar op de eigen client. Op andere clients voert het behaviour de controle bij de eerste aanroep uit en doet het verder niets. Andere spelers zien wel het resultaat, omdat ze de gewijzigde pose van de avatar ontvangen. Een optie Local Only is overbodig, omdat het behaviour altijd lokaal werkt.

## Avatars, props en werelden [#avatars-props-and-worlds]

| Content | Ondersteuning |
| --- | --- |
| Avatars | Ja, op de client van de speler die de avatar draagt, op de hoofd-Animator en op andere Animators van de avatar. |
| Props | Nee. De Animator van een prop staat niet onder de lokale speler. |
| Werelden | Nee. Gebruik de [Player API](/lua/api/player-api) in Lua om deze gewichten vanuit een wereld te wijzigen. |
