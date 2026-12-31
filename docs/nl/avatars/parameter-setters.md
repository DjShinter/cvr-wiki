---
title: "Schrijfmogelijkheden voor avatarparameters"
description: "Alle manieren waarop Animator-parameters van een avatar tijdens het spelen veranderen (het menu Advanced Settings, profielen, OSC, triggers, parameterstreams, Animator-drivers, Lua en WASM), welke wijzigingen andere spelers bereiken en welke regels daarbij gelden."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "7685783d392e"
---

De Animator-parameters van een avatar kunnen op allerlei manieren veranderen, via het menu Advanced Settings, OSC-apps, CCK-componenten op de avatar en scripts. Of andere spelers een wijziging zien, hangt af van de schrijfmogelijkheid en de parameter zelf. Raadpleeg deze pagina als een wijziging alleen op de lokale client zichtbaar is of als het instellen van een waarde geen effect lijkt te hebben.

## Schrijfmogelijkheden

| Schrijfmogelijkheid | Configuratie | Zichtbaar voor andere spelers |
| --- | --- | --- |
| Menu Advanced Settings in het Quick Menu of het Main Menu | Een item in de lijst Advanced Settings op de [CVR Avatar](/cck/components/cvr-avatar) | Ja |
| Profielen en standaardwaarden van het menu | Geen aparte configuratie. De speler slaat profielen op en de standaardwaarden komen uit de menu-items. | Ja |
| OSC `/avatar/parameters/<name>` | Een OSC-app op de pc van de speler die de avatar draagt, zie [OSC](/avatars/osc/) | Ja |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Een triggergebied op de avatar dat pointers kunnen binnengaan | Ja |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), Output ingesteld op Avatar Animator | Een koppeling op de avatar, zie [Parameterstreams](/avatars/parameter-streams/) | Ja |
| CVR Parameter Stream, Output ingesteld op Sub Animator | Een koppeling met een andere `Animator` binnen de avatar als doel | Nee |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) gericht op de eigen `Animator` van de avatar | Een driver met slotwaarden die door animaties worden gewijzigd | Ja |
| State behaviour [Animator Driver](/cck/state-behaviours/animator-driver) op de Animator Controller van de avatar | Taken bij het betreden en verlaten van een toestand | Ja, bij uitvoering op de client van de speler die de avatar draagt |
| Lua `SetParameter` | Een Lua-script, zie [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Ja op de avatar van de lokale speler, nee op avatars van andere spelers |
| WASM | Niet mogelijk in de huidige scriptingbuild, zie [WASM-scripts](#wasm-scripts) | |

Bij 'Ja' wordt de waarde ingesteld op de client van de speler die de avatar draagt en bereikt deze via de synchronisatie van de Advanced Avatar Settings alle andere spelers. Dit gebeurt alleen bij een parameter met een synchronisatieslot. Het selectievakje Advanced Settings op CVR Avatar is dan ingeschakeld, de naam begint niet met `#`, de parameter is geen trigger en past binnen het budget van 3200 bits ([Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping/)). Een wijziging aan een parameter zonder synchronisatieslot is alleen zichtbaar op de client van de speler die de avatar draagt, ongeacht de schrijfmogelijkheid.

De Parameter Stream en de Advanced Avatar Settings Trigger draaien uitsluitend op de lokale kopie van de eigen avatar. Tijdens het laden verwijdert het spel beide componenten uit de kopieën bij andere spelers. Een koppeling met Sub Animator als uitvoer stuurt die `Animator` dus alleen op de lokale client aan.

Het state behaviour Animator Driver draait ook op de kopieën bij andere spelers en wijzigt daar alleen de betreffende kopie, tenzij Local Only is ingeschakeld. De tabel met [synchronisatieregels](/cck/state-behaviours/animator-driver#sync-rules) behandelt alle soorten Animators. Ook een CVR Animator Driver die op de eigen `Animator` van de avatar is gericht, stelt de parameter in op de kopie bij elke speler zodra de animatie op die kopie de slotwaarde wijzigt.

## Gemeenschappelijke regels

Het menu, profielen, OSC, de trigger, de uitvoer Avatar Animator van een parameterstream, het state behaviour Animator Driver en Lua gebruiken allemaal dezelfde schrijffunctie van het spel. Een CVR Animator Driver die op de eigen `Animator` van de avatar is gericht, gebruikt deze functie alleen op de client van de speler die de avatar draagt. De functie past de volgende regels toe.

1. De naam moet exact overeenkomen met een parameter op de `Animator` van de avatar, inclusief hoofdletters en kleine letters. Als de parameternaam niet voorkomt in de Animator Controller, negeert het spel de schrijfactie zonder melding.
2. De 25 [kernparameters](/avatars/animator-parameters/), zoals `GestureLeft` en `Grounded`, en alle parameters die door een animatiecurve worden aangestuurd, zijn alleen-lezen. Het spel negeert schrijfacties naar deze parameters.
3. Het spel zet de waarde om naar het opgegeven type van de parameter. Een Float neemt de waarde ongewijzigd over, een Int rondt af op het dichtstbijzijnde gehele getal, een Bool wordt `true` vanaf `0.5` en een Trigger wordt vanaf `0.5` geactiveerd en onder die waarde gereset.
4. Een schrijfactie naar een float, int of bool wordt overgeslagen als de waarde gelijk is aan de laatste waarde die het spel heeft geschreven, zie [Herhaalde waarden](#repeated-values-are-skipped).
5. Alleen een schrijfactie op de client van de speler die de avatar draagt, kan andere spelers bereiken. Daarvoor moet de parameter een synchronisatieslot hebben. Triggers worden nooit gesynchroniseerd.

Twee componenten wijken gedeeltelijk af van deze regels. Een CVR Animator Driver maakt een Bool-slot alleen `true` bij een waarde groter dan `0.5`. Een Trigger-slot activeert de trigger rechtstreeks op de `Animator` telkens als de waarde verandert naar een getal groter dan `0.5`, zonder de bovenstaande controles. De uitvoer Sub Animator van een parameterstream schrijft rechtstreeks naar de gekoppelde `Animator`. Het breukdeel van Int-waarden vervalt zonder afronding, een Bool wordt `true` vanaf `0.5`, Trigger-parameters worden nooit ingesteld en parameters die door een animatiecurve worden aangestuurd, worden overgeslagen. Op de kopieën bij andere spelers schrijft een CVR Animator Driver rechtstreeks naar de `Animator`. Float- en Int-slots slaan alleen parameters over die door een animatiecurve worden aangestuurd. Voor Bool- en Trigger-slots gelden geen uitzonderingen, zodat een driverslot daar ook een kernparameter zoals `Grounded` of een door een animatiecurve aangestuurde bool kan wijzigen.

## Herhaalde waarden [#repeated-values-are-skipped]

Het spel onthoudt per parameter de laatst geschreven float-, int- of boolwaarde en slaat een schrijfactie met dezelfde waarde over zonder de huidige waarde in de `Animator` te controleren. Een overgeslagen schrijfactie wordt niet naar andere spelers verzonden en levert ook geen OSC-melding op. Voor triggers geldt deze beperking niet. Die worden bij elke schrijfactie geactiveerd.

Dit levert alleen problemen op als iets buiten de schrijffunctie van het spel om de `Animator` wijzigt, bijvoorbeeld een Lua-script dat rechtstreeks de setters van de Unity-component `Animator` aanroept. De eerdere waarde opnieuw instellen via een van de schrijfmogelijkheden op deze pagina heeft dan pas effect als de waarde afwijkt. Gebruik beide soorten schrijfacties daarom nooit voor dezelfde parameter. Het spel wist de onthouden waarden telkens als het de Animator Controller opnieuw opbouwt. Dat gebeurt als een zit- of sterfanimatie in een [override-slot](/avatars/override-slots-and-layers/) wordt geplaatst, als een verborgen avatar van een andere speler weer zichtbaar wordt of als de client van een andere speler de humanoïde rig van een avatar verwijdert of terugplaatst (Dehumanize Remote Avatars). Vóór 2026.4.0 bereikte elke schrijfactie de `Animator`.

## Weergave in de menu's

De bedieningselementen van Advanced Settings in het Quick Menu en het Main Menu volgen wijzigingen vanuit de menu's zelf, OSC, de trigger, de uitvoer Avatar Animator van een parameterstream, het state behaviour Animator Driver en Lua. Een CVR Animator Driver stelt de parameter in zonder de menu's daarover te informeren. Een menu-item waarvan een driver ook de parameter instelt, kan daardoor een verouderde waarde tonen.

De pagina met avatarinstellingen in het Main Menu heeft naast de knop Apply Changes de schakelaar Auto Apply Changes (instelling `AvatarSettingsAutoApply`, standaard ingeschakeld). Als die schakelaar uitstaat, is een wijziging op die pagina alleen zichtbaar op de voorbeeldavatar. Pas wanneer de speler op Apply Changes drukt, bereikt de wijziging de eigenlijke avatar en andere spelers.

## WASM-scripts [#wasm-scripts]

In de huidige scriptingbuild (public-scripting, build 27800895) kan een WASM-script geen avatarparameters instellen. Elke setter van `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) leidt in een avatarscript tot een uitzondering, omdat het spel avatarscripts geen eigenaarscontext en geen eigen content toewijst. In het logbestand van het spel staat de fout als `WasmAccessDeniedException`, maar het script ontvangt een `WasmScripting.WasmRemoteException` met de melding van het spel, bijvoorbeeld `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Vang de uitzondering daarom af als `Exception` (zie [Uitzonderingen in scripts](/wasm/errors-and-debugging#exceptions-in-your-script)). Een wereldscript of propscript mag deze setters alleen aanroepen op Animators binnen de eigen wereld of prop en kan dus evenmin parameters op een avatar instellen. Gebruik een item in Advanced Settings of Lua, dat eveneens alleen in de scriptingbuild werkt. Wereldscripts en propscripts kunnen parameters wel uitlezen, zie [Animator-parameters](/avatars/animator-parameters/#scripting-view).

## Testen

Schakel Settings > Implementation > OSC > Enable Verbose Logging in om te zien welke schrijfacties aankomen. Het spel houdt dan in het logbestand alle avatarparameters bij die het via OSC verzendt. Het verzendt een parameter alleen als een schrijfactie de waarde daadwerkelijk heeft gewijzigd. Een overgeslagen of genegeerde schrijfactie levert dus geen logregel op (zie [OSC](/avatars/osc/)). Open dezelfde instantie met een tweede client of vraag een vriend om te controleren wat andere spelers zien. Draag daarbij de geüploade avatar, want een Build & Test-avatar verzendt geen parameterwaarden en verschijnt bij andere spelers als Incompatible. Op de kopie bij andere spelers zijn uitsluitend de gesynchroniseerde waarden zichtbaar.
