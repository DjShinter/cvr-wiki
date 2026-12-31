---
title: "BodyControl"
description: "State behaviour dat bij het betreden of verlaten van een Animator-toestand de IK voor hoofd, bekken, armen, benen en voortbeweging van de lokale speler in- of uitschakelt."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

Met BodyControl kan een avataranimatie de aansturing van een lichaamsdeel overnemen van de tracking. Bij het betreden of verlaten van een toestand stelt het behaviour het IK-gewicht van dat lichaamsdeel in voor de lokale speler. Een emote kan zo de armen bewegen, een zithouding kan de benen op hun plaats houden en een dans kan voorkomen dat het voortbewegingssysteem de voeten laat stappen. Herstel het gewicht in een volgende toestand of in de taken bij het verlaten van de toestand om de tracking de aansturing weer te laten overnemen.

## Velden [#fields]

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | leeg | Taken die bij het betreden van de toestand worden uitgevoerd. |
| `ExitTasks` | `List<BodyControlTask>` | leeg | Taken die bij het verlaten van de toestand worden uitgevoerd. |

Een lichaamsdeel mag per lijst maar één keer voorkomen. De editor biedt alleen lichaamsdelen aan die nog niet in de lijst staan en verwijdert dubbele vermeldingen.

## Taakvelden [#task-fields]

Elk item in de twee lijsten heeft de volgende velden.

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Het lichaamsdeel: `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` of `Locomotion`. |
| `targetWeight` | `float` (0 tot 1) | `1` | Het in te stellen IK-gewicht. De Inspector toont een keuzemenu waarin Enabled de waarde `1` en Disabled de waarde `0` instelt. |
| `transitionDuration` | `float` | `0` | De huidige spelbuild gebruikt dit veld niet. |
| `isBlend` | `bool` | `false` | Gereserveerd voor een blendmodus die de editor verbergt. In de huidige spelbuild heeft een taak met `isBlend` ingeschakeld geen effect. |

## Aansturing per lichaamsdeel [#what-each-part-controls]

Het spel bewaart de gewichten voor de lokale speler en het IK-systeem leest ze elk frame uit. Een lichaamsdeel volgt de tracker alleen als de tracking voor dat deel actief is en het gewicht groter is dan nul. Bij `0` neemt de animatie de aansturing over.

| Doel | Effect bij gewicht `0` |
| --- | --- |
| `Head` | Het hoofd volgt de headset niet meer via IK. |
| `Pelvis` | Het bekken volgt de tracker niet meer. |
| `LeftArm`, `RightArm` | De arm reikt niet meer naar de controller. |
| `LeftLeg`, `RightLeg` | Het been volgt de voettracker niet meer. |
| `Locomotion` | Het systeem schakelt automatisch stappen uit, zodat de voeten blijven waar de animatie ze plaatst. |

## Betreden en verlaten van een toestand [#enter-and-exit]

Bij het betreden of verlaten van de toestand voert Unity de taken in lijstvolgorde uit en stelt elke taak het gewicht onmiddellijk in. Het aflopen van de toestand herstelt de gewichten niet automatisch. De tracking voor een uitgeschakeld lichaamsdeel blijft dus uit totdat een andere taak of een script deze weer inschakelt. Wanneer het spel de avatar van de lokale speler verwijdert, bijvoorbeeld bij een avatarwisseling, herstelt het alle gewichten naar `1`. Een achtergebleven gewicht heeft daardoor geen invloed op de volgende avatar.

Lua-scripts kunnen dezelfde gewichten instellen via de methoden `SetBodyControl...Weight` van de [Player API](/lua/api/player-api). De laatst ingestelde waarde geldt.

## Synchronisatieregels [#sync-rules]

BodyControl werkt uitsluitend wanneer de Animator onder de lokale speler staat, dus op de lokale avatar op de eigen client. Op de clients van andere spelers controleert het behaviour dit bij de eerste aanroep en onderneemt het verder geen actie. Andere spelers zien het resultaat wel, omdat de pose van de avatar op de eigen client verandert en hun clients die pose ontvangen. Er is geen optie Local Only, aangezien het behaviour altijd lokaal werkt.

## Avatars, props en werelden [#avatars-props-and-worlds]

| Content | Ondersteuning |
| --- | --- |
| Avatars | Ja, voor de speler die de avatar draagt, op de hoofd-Animator of een andere Animator van de avatar. |
| Props | Nee. De Animator van een prop staat niet onder de lokale speler. |
| Werelden | Nee. Gebruik de [Player API](/lua/api/player-api) in Lua om deze gewichten vanuit een wereld aan te passen. |
