---
title: "Ændring af avatarparametre"
description: "Alle ændringer af avatarers Animator-parametre under kørsel: Advanced Settings, OSC, triggere, parameterstrømme, Lua, WASM og hvilke der synkroniseres."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "a0b26afff082"
---

Animator-parametrene på din avatar kan ændres fra menuen Advanced Settings, OSC-programmer, CCK-komponenter på avataren og scripts. Om andre spillere ser en ændring, afhænger af metoden og selve parameteren. Brug denne side, hvis en værdi ændres på din skærm, men andre spillere ikke ser ændringen, eller hvis en skrivning til en parameter tilsyneladende ingen virkning har.

## Metoder til ændring af parametre [#who-can-change-a-parameter]

| Metode | Det, du skal sætte op | Ændringen er synlig for andre spillere |
| --- | --- | --- |
| Menuen Advanced Settings i Quick Menu eller Main Menu | En post på listen Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) | Ja |
| Profiler og menuens standardværdier | Ingenting. Spilleren gemmer profilerne, og standardværdierne kommer fra dine menuposter | Ja |
| OSC `/avatar/parameters/<name>` | Et OSC-program på computeren hos den spiller, der bruger avataren. Se [OSC](/avatars/osc/) | Ja |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | En triggerzone på avataren, som pointere kan bevæge sig ind i | Ja |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream) med Output sat til Avatar Animator | En post i en parameterstrøm på avataren. Se [Parameterstrømme](/avatars/parameter-streams/) | Ja |
| CVR Parameter Stream med Output sat til Sub Animator | En post i en parameterstrøm med en anden `Animator` i avataren som mål | Nej |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) med avatarens egen `Animator` som mål | En driver, hvor dine animationer ændrer værdierne i driverens pladser | Ja |
| [Animator Driver](/cck/state-behaviours/animator-driver) som tilstandsadfærd på avatarens controller | Opgaver ved indgang i og udgang af en tilstand | Ja, når den kører på din egen klient |
| Lua `SetParameter` | Et Lua-script. Se [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Ja på den lokale spillers egen avatar, nej på andres |
| WASM | Ikke muligt i det aktuelle build med scriptunderstøttelse. Se [WASM-scripts](#wasm-scripts) | |

»Ja« betyder, at værdien skrives på klienten hos den spiller, der bruger avataren, og derefter når frem til alle andre via synkroniseringen i Advanced Avatar Settings. Det sker kun for en parameter med en plads i synkroniseringslayoutet. Advanced Settings skal være markeret på CVR Avatar, navnet må ikke begynde med `#`, parameteren må ikke være en trigger, og der skal være plads til den inden for budgettet på 3200 bit ([Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/)). Uanset metoden ændres en parameter uden en plads kun på skærmen hos den spiller, der bruger avataren.

Parameter Stream og Advanced Avatar Settings Trigger kører kun på din egen kopi af avataren. Spillet fjerner begge komponenter fra andre spilleres kopier, når det indlæser dem, så en parameterstrøm med Sub Animator som mål kun ændrer den pågældende `Animator` på din skærm.

Tilstandsadfærden Animator Driver kører også på andre spilleres kopier, hvor den kun ændrer deres egen kopi, medmindre du markerer Local Only. Tabellen over [synkroniseringsregler](/cck/state-behaviours/animator-driver#sync-rules) dækker alle typer Animator-komponenter. En CVR Animator Driver med avatarens egen `Animator` som mål skriver ligeledes til parameteren på hver spillers kopi, når animationen på den pågældende kopi ændrer værdien i driverens plads.

## Fælles regler for alle metoder [#rules-every-path-shares]

Menuen, profiler, OSC, triggeren, parameterstrømme med Avatar Animator som mål, tilstandsadfærden Animator Driver og Lua bruger alle den samme metode i spillet til at skrive parameterværdier. Det gør en CVR Animator Driver med avatarens egen `Animator` som mål også, dog kun på klienten hos den spiller, der bruger avataren. Metoden følger disse regler.

1. Navnet skal svare nøjagtigt til en parameter på avatarens `Animator`, herunder brugen af store og små bogstaver. Spillet ignorerer skrivninger til parameternavne, der ikke er angivet i controlleren, uden at give besked.
2. De 25 [kerneparametre](/avatars/animator-parameters/), f.eks. `GestureLeft` og `Grounded`, samt alle parametre, som styres af en animationskurve, er skrivebeskyttede. Spillet ignorerer skrivninger til dem.
3. Spillet konverterer værdien til parameterens angivne type. En Float beholder værdien, en Int afrundes til nærmeste heltal, en Bool bliver `true` ved `0.5` eller derover, og en Trigger aktiveres ved `0.5` eller derover og nulstilles ved lavere værdier.
4. Spillet springer skrivninger af float-, int- og bool-værdier over, hvis værdien er den samme som den seneste, spillet skrev. Se [Gentagne værdier springes over](#repeated-values-are-skipped).
5. Kun en skrivning på klienten hos den spiller, der bruger avataren, kan nå frem til andre spillere, og kun hvis parameteren har en plads i synkroniseringslayoutet. Triggere synkroniseres aldrig.

To komponenter springer nogle af kontrollerne over. En CVR Animator Driver sætter kun en Bool-plads til `true` ved værdier over `0.5`, og en Trigger-plads udløser triggeren direkte på `Animator`, hver gang værdien ændres til en værdi over `0.5`, uden ovenstående kontroller. Med Sub Animator som mål skriver en parameterstrøm direkte til sin `Animator`. Ved Int-værdier fjernes decimalerne i stedet for at afrunde værdien, en Bool er `true` ved `0.5` eller derover, og komponenten springer altid Trigger-parametre og parametre styret af animationskurver over. På andre spilleres kopier skriver en CVR Animator Driver direkte til deres `Animator`. Float- og Int-pladser springer kun parametre styret af animationskurver over, mens Bool- og Trigger-pladser ikke springer nogen over. På disse kopier kan en driverplads derfor også ændre en kerneparameter som `Grounded` eller en bool-værdi styret af en animationskurve.

## Gentagne værdier springes over [#repeated-values-are-skipped]

Spillet husker den seneste float-, int- og bool-værdi, det skrev til hver parameter, og springer en ny skrivning af samme værdi over uden at læse den aktuelle værdi fra `Animator`. Spillet sender hverken den oversprungne skrivning til andre spillere eller via OSC. Triggere er undtaget og udløses ved hver skrivning.

Det giver kun problemer, når noget ændrer `Animator` uden om spillets metode, f.eks. et Lua-script, der kalder Unitys skrivemetoder på `Animator` direkte. Derefter har det ingen virkning at skrive den tidligere værdi igen via en af metoderne på denne side, før værdien er forskellig fra den huskede værdi. Undgå at blande de to skrivemåder på samme parameter. Spillet glemmer de huskede værdier, hver gang det sammensætter controlleren på ny. Det sker, når en sidde- eller dødsanimation sættes ind på en [plads til erstatningsklip](/avatars/override-slots-and-layers/), når en anden spillers skjulte avatar vises igen, og når en klient fjerner eller genindsætter Humanoid-rigget på en anden spillers avatar (Dehumanize Remote Avatars). Før 2026.4.0 nåede alle skrivninger frem til `Animator`.

## Visning i menuerne [#what-the-menus-show]

Kontrolelementerne i Advanced Settings i Quick Menu og Main Menu følger ændringer, der kommer fra menuerne selv, OSC, triggeren, parameterstrømme med Avatar Animator som mål, tilstandsadfærden Animator Driver og Lua. En CVR Animator Driver ændrer parameteren uden at give menuerne besked, så en menupost, som en driver også skriver til, kan vise en forældet værdi.

Siden med avatarindstillinger i Main Menu har indstillingen Auto Apply Changes ved siden af knappen Apply Changes (indstillingen `AvatarSettingsAutoApply`, som er slået til som standard). Når den er slået fra, vises en ændring på siden kun på avatarens forhåndsvisning, indtil spilleren trykker på Apply Changes. Først da når ændringen frem til den egentlige avatar og de andre spillere.

## WASM-scripts [#wasm-scripts]

I det aktuelle build med scriptunderstøttelse (public-scripting, build 27823568) kan WASM-scripts ikke skrive til avatarparametre. I et avatarscript kaster alle skrivemetoder på `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) en undtagelse, fordi spillet hverken giver avatarscripts en ejerkontekst eller deres eget indhold. I spillets log hedder fejlen `WasmAccessDeniedException`, men dit script modtager en `WasmScripting.WasmRemoteException` med spillets fejlmeddelelse, f.eks. `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Fang derfor undtagelsen som `Exception` (se [Undtagelser i dit script](/wasm/errors-and-debugging#exceptions-in-your-script)). Et verdensscript eller propscript må kun kalde disse skrivemetoder på Animator-komponenter i sin egen verden eller prop og kan derfor heller ikke skrive til avatarer. Brug en post i Advanced Settings eller Lua, som også kun kører i buildet med scriptunderstøttelse. Verdensscripts og propscripts kan godt læse parametre. Se [Animator-parametre](/avatars/animator-parameters/#scripting-view).

## Test [#testing]

Slå Settings > Implementation > OSC > Enable Verbose Logging til for at se, hvilke skrivninger der når frem. Spillet skriver derefter alle avatarparametre, det sender via OSC, til loggen. Spillet sender først en parameter, når en skrivning faktisk har ændret den, så en oversprunget eller ignoreret skrivning giver ingen linje i loggen (se [OSC](/avatars/osc/)). Gå ind i samme instans med en anden klient, eller bed en ven om at kontrollere, hvad andre spillere ser. Brug den uploadede avatar, da en avatar fra Build & Test ikke sender parameterværdier og vises som Incompatible for andre spillere. Deres kopi af din avatar viser kun de værdier, der er blevet synkroniseret.
