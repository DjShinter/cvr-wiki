---
title: "BodyControl"
description: "Tillståndsbeteende som aktiverar eller inaktiverar den lokala spelarens IK för huvud, bäcken, armar, ben och förflyttning vid inträde i eller utträde ur ett Animator-tillstånd."
tags: [cck, animator, state-behaviours, ik, avatars]
source: "ABI.CCK.Components.BodyControl (Assembly-CSharp.dll)"
sourceHash: "8a8d6f8807b1"
---

Med BodyControl kan en avataranimation överta styrningen av en kroppsdel från spårningen. Vid inträde eller utträde sätts den lokala spelarens IK-vikt för kroppsdelen, så att en emote kan styra armarnas rörelser, en sittpose kan hålla benen på plats eller en dans kan hindra automatiska fotsteg vid förflyttning. Återställ vikten i ett senare tillstånd eller bland utträdesuppgifterna så att spårningen återtar styrningen.

## Fält [#fields]

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `EnterTasks` | `List<BodyControlTask>` | tom | Uppgifter som körs vid inträde i tillståndet. |
| `ExitTasks` | `List<BodyControlTask>` | tom | Uppgifter som körs vid utträde ur tillståndet. |

En kroppsdel får förekomma högst en gång i vardera listan. Redigeraren erbjuder bara kroppsdelar som ännu saknas i listan och tar bort dubbletter.

## Uppgiftsfält [#task-fields]

Varje post i de båda listorna har följande fält.

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `target` | `BodyMask` | `Head` | Kroppsdel. Alternativen är `Head`, `Pelvis`, `LeftArm`, `RightArm`, `LeftLeg`, `RightLeg` och `Locomotion`. |
| `targetWeight` | `float` (0 till 1) | `1` | IK-vikten som ska sättas. Fältet visas som en rullgardinsmeny i Inspector där Enabled skriver `1` och Disabled skriver `0`. |
| `transitionDuration` | `float` | `0` | Används inte i den aktuella spelbuilden. |
| `isBlend` | `bool` | `false` | Reserverat för ett blandningsläge som är dolt i redigeraren. I den aktuella spelbuilden har en uppgift ingen effekt när `isBlend` är aktiverat. |

## Styrning per kroppsdel [#what-each-part-controls]

IK-systemet läser varje bildruta de vikter som sparats för den lokala spelaren. En kroppsdel följer sin spårare bara om spårningen för kroppsdelen är aktiv och vikten är större än noll. Vid `0` tar animationen över styrningen.

| Mål | Effekt vid vikten `0` |
| --- | --- |
| `Head` | Huvudet följer inte längre headsetets rörelser via IK. |
| `Pelvis` | Bäckenet följer inte längre sin spårare. |
| `LeftArm`, `RightArm` | Armen sträcks inte längre mot handkontrollen. |
| `LeftLeg`, `RightLeg` | Benet följer inte längre sin fotspårare. |
| `Locomotion` | Procedurstyrda fotsteg stängs av så att fötterna stannar där animationen placerar dem. |

## Inträde och utträde [#enter-and-exit]

Uppgifterna körs i listans ordning vid inträde eller utträde och sätter vikten omedelbart. När tillståndet upphör sker ingen automatisk återställning, så spårningen av en kroppsdel förblir avstängd tills en annan uppgift eller ett skript aktiverar den igen. När spelarens avatar tas bort, exempelvis vid avatarbyte, återställer spelet alla vikter till `1`. Kvarstående vikter kan därmed inte följa med till nästa avatar.

Lua-skript kan skriva till samma vikter med metoderna `SetBodyControl...Weight` i [Player API](/lua/api/player-api). Det senast skrivna värdet gäller.

## Synkroniseringsregler [#sync-rules]

BodyControl har bara effekt om dess Animator-komponent ligger under den lokala spelaren i hierarkin, alltså på spelarens egen avatar på den egna klienten. På alla andra klienter kontrollerar beteendet detta vid det första anropet och utför sedan inga uppgifter. Andra spelare ser ändå resultatet eftersom beteendet ändrar avatarens pose på bärarens klient och det är den posen som skickas till dem. Beteendet är alltid lokalt och har därför inget alternativ för Local Only.

## Avatarer, props och världar [#avatars-props-and-worlds]

| Innehåll | Stöd |
| --- | --- |
| Avatarer | Ja, för spelaren som bär avataren, på avatarens huvudsakliga Animator-komponent eller någon annan Animator-komponent på avataren. |
| Props | Nej. Animator-komponenten på en prop ligger inte under den lokala spelaren. |
| Världar | Nej. Vikterna kan i stället ändras från en värld via Luas [Player API](/lua/api/player-api). |
