---
title: "Animator Driver (state behaviour)"
description: "State behaviour dat Animator-parameters instelt, kopieert of van een willekeurige of berekende waarde voorziet bij het betreden of verlaten van een toestand."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Het state behaviour Animator Driver voert een lijst met parametertaken uit bij het betreden van een Animator-toestand en een andere lijst bij het verlaten ervan. Elke taak stelt één parameter in op basis van een constante, een andere parameter, een willekeurig getal of een eenvoudige berekening. Dit is geschikt voor tellers, willekeurige rustanimaties, menulogica en andere bewerkingen die eenmaal per toestandswijziging moeten plaatsvinden.

Dit state behaviour hoort bij een Animator-toestand. De afzonderlijke component [CVR Animator Driver](/cck/components/cvr-animator-driver) staat op een GameObject en kopieert elk frame geanimeerde floatslots naar andere Animators.

## Velden [#fields]

| Naam | Type | Standaardwaarde | Beschrijving |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | leeg | Taken die bij het betreden van de toestand in de volgorde van de lijst worden uitgevoerd. In de Inspector heet dit On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | leeg | Taken die bij het verlaten van de toestand in de volgorde van de lijst worden uitgevoerd. In de Inspector heet dit On Exit Tasks. |
| `localOnly` | `bool` | `false` | Slaat de taken over op avatarkopieën van andere spelers en op props die door andere spelers zijn gespawnd. Zie [Synchronisatieregels](#sync-rules). |

De Inspector toont elke taak als formule, bijvoorbeeld `Counter = Counter + 1`. Via menu-items is een enkele taak of de volledige takenlijst tussen de twee lijsten te verplaatsen. De driver is in Play Mode niet te bewerken.

## Taakvelden [#task-fields]

Elk item in de twee lijsten heeft de volgende velden.

| Naam | Type | Standaardwaarde | Beschrijving |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Type van de doelparameter: `None`, `Float`, `Int`, `Bool` of `Trigger`. De editor neemt het type bij selectie van de parameter over uit de controller. |
| `targetName` | `string` | leeg | Naam van de doelparameter. |
| `op` | `Operator` | `Set` | De bewerking, zie de tabel hieronder. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Herkomst van elke operand: `Static`, `Parameter` of `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | De constante voor `Static` of het minimum voor `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Het maximum voor `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Type van de bronparameter voor `Parameter`. |
| `aName`, `bName`, `cName` | `string` | leeg | Naam van de bronparameter voor `Parameter`. |

Een operand van het type `Random` gebruikt `Random.Range(min, max)` met floats. Een operand van het type `Parameter` leest een Bool uit als `1` of `0`, een Int met `GetInteger` en een Float met `GetFloat`. Een bron van het type Trigger of `None` levert `0` op.

## Operatoren [#operators]

De driver leest operand A altijd uit. B wordt bij elke operator uitgelezen behalve bij `Set`, `IPart` en `FPart`, en C alleen bij `Conditional`. Elk resultaat blijft een float totdat het naar de parameter wordt geschreven.

| Operator | Resultaat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (restbewerking voor floats in C#, met behoud van het teken van A) |
| `Power` | A tot de macht B |
| `Log` | Logaritme van A met grondtal B |
| `Equal`, `NotEqual` | `1` of `0`, met vergelijking via `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` of `0` |
| `IPart` | A naar beneden afgerond |
| `FPart` | A min de naar beneden afgeronde waarde van A |
| `LogicalAnd`, `LogicalOr` | `1` of `0`, waarbij waarden vanaf `0.5` als waar gelden |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A en B afgekapt tot `int` en vervolgens bitsgewijs gecombineerd |
| `LeftShift`, `RightShift` | A afgekapt tot `int` en bitsgewijs verschoven met B posities |
| `RotateLeft`, `RotateRight` | A afgekapt tot `int` en bitsgewijs geroteerd met B modulo 32 posities |
| `Conditional` | B als A minstens `0.5` is, anders C |

In de spelbuild heten twee operatoren `LessThen` en `MoreThen`. Omdat operatoren als getal worden opgeslagen, heeft dit geen gevolgen voor de controller.

Bij het schrijven van het resultaat wordt een Bool-doelparameter waar vanaf `0.5`. Een Int-doelparameter wordt afgerond op het dichtstbijzijnde gehele getal (precies halverwege, zoals `2.5`, wordt naar het even getal afgerond). Een Trigger-doelparameter wordt geactiveerd vanaf `0.5`. Een lager resultaat doet niets bij Animators van props en werelden of bij onderliggende Animators van avatars. Bij de hoofd-Animator van een avatar (de eigen avatar of de lokale kopie van een andere speler) wordt de trigger wel gereset. Daarmee vervalt een eerder ingestelde trigger die nog niet door een overgang is gebruikt.

## Betreden en verlaten van een toestand [#enter-and-exit]

Bij het betreden van de toestand voert de driver alle bijbehorende taken op volgorde uit. Daarna gebeurt er niets tot het verlaten van de toestand, wanneer alle vertrektaken op volgorde worden uitgevoerd. Taken lezen parameters uit op het moment van uitvoering, zodat een latere taak in dezelfde lijst de waarde van een eerdere taak ziet, mits die rechtstreeks naar de Animator is geschreven. In Play Mode in Unity schrijft de CCK-driver rechtstreeks naar de Animator zonder synchronisatieregels toe te passen.

## Synchronisatieregels [#sync-rules]

Wanneer het state behaviour voor het eerst wordt geactiveerd, bepaalt het op welk soort Animator het staat (zie [State behaviours](/cck/state-behaviours/)). Daarvan hangen zowel de uitvoering van de taken als de manier waarop het resultaat wordt geschreven af.

| Animator | Uitvoering | Schrijfwijze |
| --- | --- | --- |
| Hoofd-Animator van de eigen avatar | Altijd | Op dezelfde manier als via het menu Advanced Settings. Gesynchroniseerde parameters bereiken zoals gebruikelijk andere spelers en alleen-lezenparameters worden genegeerd (zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters)). |
| Hoofd-Animator van de avatar van een andere speler | Alleen als Local Only uitstaat | Uitsluitend op de lokale kopie van die avatar. De wijziging blijft op die client. |
| Prop-Animator op de client van de speler die de prop heeft gespawnd | Altijd | Als een synchronisatiewaarde van de [CVR Spawnable](/cck/components/cvr-spawnable) dezelfde parameternaam gebruikt, wordt die waarde ingesteld en gesynchroniseerd met anderen. Anders schrijft de driver rechtstreeks naar de Animator. |
| Prop-Animator op clients van andere spelers | Alleen als Local Only uitstaat | Rechtstreeks naar de Animator. De wijziging blijft op die client. |
| Animators van werelden en onderliggende Animators van avatars | Altijd, Local Only wordt genegeerd | Rechtstreeks naar de Animator op elke client. |

Schakel Local Only in als de driver een gesynchroniseerde parameter instelt. De eigenaar berekent de waarde eenmaal en de andere spelers ontvangen deze via synchronisatie, zodat clients geen tegenstrijdige waarden schrijven. Laat de instelling uit als elke client de waarde zelf moet berekenen, bijvoorbeeld een lokale `#`-parameter op een avatar. Elke client die een taak met willekeurige operanden uitvoert, kiest afzonderlijk een waarde. Die komt dus alleen bij alle spelers overeen als de eigenaar de willekeurige waarde in een gesynchroniseerde parameter schrijft.

Onderliggende Animators van avatars vallen onder de categorie overige Animators. Een driver daarop draait op elke client, ongeacht Local Only, en maakt nooit gebruik van de synchronisatie van avatarparameters.

## Avatars, props en werelden [#avatars-props-and-worlds]

| Content | Opmerkingen |
| --- | --- |
| Avatars | Werkt op de hoofd-Animator met volledige synchronisatie voor de speler die de avatar draagt. Zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters) voor de manier waarop de wijziging andere spelers bereikt. |
| Props | De speler die de prop heeft gespawnd, stuurt synchronisatiewaarden aan via de parameternaam. Andere spelers voeren de driver alleen uit als Local Only uitstaat, en hun wijzigingen blijven lokaal. |
| Werelden | Draait op elke client. De driver synchroniseert zelf niets. Gebruik daarom waarden die op alle clients al overeenkomen. |

## Verwante onderwerpen [#related]

Hetzelfde type is ook beschikbaar vanuit Lua, zie [CCK-bindings](/lua/api/bindings-cck).
