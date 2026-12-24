---
title: "BodyControl"
description: "Tillståndsbeteende som slår på eller av den lokala spelarens IK för huvud, bäcken, armar, ben och förflyttning vid inträde i eller utträde ur ett Animator-tillstånd."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "ae29a925ffb2"
---

BodyControl låter en avataranimation ta över styrningen av en kroppsdel från spårningen. Vid inträde eller utträde ändras den lokala spelarens IK-vikt för kroppsdelen, så att en emote kan röra armarna, en sittpose kan hålla benen på plats eller en dans kan hindra de procedurstyrda fotstegen. Spårningen återtar styrningen när vikten återställs i en utträdesuppgift eller i ett senare tillstånd.

## Fält [#fields]

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | tom | Uppgifter som körs i `OnStateEnter`. |
| `ExitTasks` | `List<BodyControlTask>` | tom | Uppgifter som körs i `OnStateExit`. |

Varje kroppsdel får förekomma högst en gång per lista. Redigeraren erbjuder bara kroppsdelar som ännu saknas i listan och `OnValidate` tar bort dubbletter.

## Uppgiftsfält [#task-fields]

Varje post är en `ABI.CCK.Components.BodyControlTask`.

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kroppsdel. Välj mellan `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` och `Locomotion`. |
| `targetWeight` | `float` (0 till 1) | `1` | IK-vikt. I Inspector skriver alternativet Enabled värdet `1` och Disabled värdet `0`. |
| `transitionDuration` | `float` | `0` | Används inte i den aktuella spelbuilden. |
| `isBlend` | `bool` | `false` | Reserverat för ett blandningsläge som redigeraren döljer. I den aktuella spelbuilden har en uppgift med `isBlend` aktiverat ingen effekt. |

## Styrning per kroppsdel [#what-each-part-controls]

Vikterna sparas för den lokala spelaren och läses av IK-systemet varje bildruta. En kroppsdel följer sin spårare bara när spårningen är aktiv för kroppsdelen och vikten är större än noll. Vid `0` styr animationen kroppsdelen.

| Mål | Effekt vid vikten `0` |
| --- | --- |
| `Head` | Huvudet följer inte längre headsetet via IK. |
| `Pelvis` | Bäckenet följer inte längre sin spårare. |
| `LeftArm`, `RightArm` | Armen sträcks inte längre mot handkontrollen. |
| `LeftLeg`, `RightLeg` | Benet följer inte längre sin fotspårare. |
| `Locomotion` | Procedurstyrda fotsteg stängs av, så fötterna stannar där animationen placerar dem. |

## Inträde och utträde [#enter-and-exit]

Vid inträde och utträde körs uppgifterna i listordning och vikten ändras omedelbart. När ett tillstånd upphör av sig självt återställs ingen vikt, så en inaktiverad kroppsdel förblir inaktiverad tills en annan uppgift eller ett skript aktiverar den. Spelet återställer alla vikter till `1` när spelarens avatar tas bort, exempelvis vid avatarbyte. Kvarstående vikter kan därför inte påverka nästa avatar.

Lua-skript kan skriva samma vikter med metoderna `SetBodyControl...Weight` i [Player API](/lua/api/player-api). Den senaste skrivningen gäller.

## Synkroniseringsregler [#sync-rules]

BodyControl har bara effekt när dess Animator-komponent ligger under den lokala spelaren, alltså på den egna avataren på den egna klienten. Varje annan klient kontrollerar detta första gången beteendet anropas och utför sedan inga uppgifter. Resultatet syns ändå för andra spelare eftersom den ändrade posen skickas från bärarens klient. Beteendet är alltid lokalt och saknar därför alternativet Local Only.

## Avatarer, props och världar [#avatars-props-and-worlds]

| Innehåll | Stöd |
| --- | --- |
| Avatarer | Ja, för bäraren, på huvudkomponenten Animator eller någon annan Animator-komponent på avataren. |
| Props | Nej. En props Animator-komponent ligger inte under den lokala spelaren. |
| Världar | Nej. Vikterna kan ändras från en värld via Lua-gränssnittet [Player API](/lua/api/player-api). |
