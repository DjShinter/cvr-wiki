---
title: "Animator Driver (state behaviour)"
description: "State behaviour dat Animator-parameters instelt, kopieert, van een willekeurige waarde voorziet of berekent bij het betreden of verlaten van een toestand."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Het state behaviour Animator Driver voert een lijst met parametertaken uit bij het betreden van een Animator-toestand en een andere lijst bij het verlaten ervan. Elke taak schrijft één parameter op basis van een constante, een andere parameter, een willekeurige waarde of een berekening. Dit is geschikt voor tellers, willekeurig gekozen rustanimaties, menulogica en andere bewerkingen die eenmaal per toestandswijziging moeten draaien.

De component [CVR Animator Driver](/cck/components/cvr-animator-driver) staat op een GameObject en kopieert elk frame animeerbare floatslots naar andere Animators. Het state behaviour hoort bij een Animator-toestand.

## Velden [#fields]

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | leeg | Taken die in lijstvolgorde in `OnStateEnter` worden uitgevoerd. In de Inspector heet dit On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | leeg | Taken die in lijstvolgorde in `OnStateExit` worden uitgevoerd. In de Inspector heet dit On Exit Tasks. |
| `localOnly` | `bool` | `false` | Slaat taken over bij kopieën van avatars van andere spelers en bij props die een andere speler heeft gespawnd. Zie [Synchronisatieregels](#sync-rules). |

De Inspector toont elke taak als formule, bijvoorbeeld `Counter = Counter + 1`. Het menu biedt opties om één taak of alle taken tussen de lijsten te verplaatsen. In de afspeelmodus kan de driver niet worden bewerkt.

## Taakvelden [#task-fields]

Elk item is een `ABI.CCK.Components.AnimatorDriverTask`.

| Naam | Type | Standaard | Beschrijving |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Type van de doelparameter, met als opties `None`, `Float`, `Int`, `Bool` en `Trigger`. Bij selectie van een parameter neemt de editor het type over uit de controller. |
| `targetName` | `string` | leeg | Naam van de doelparameter. |
| `op` | `Operator` | `Set` | De bewerking. Zie de tabel hieronder. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Bron van elke operand, met als opties `Static`, `Parameter` en `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Constante voor `Static` of minimum voor `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maximum voor `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Type van de bronparameter voor `Parameter`. |
| `aName`, `bName`, `cName` | `string` | leeg | Naam van de bronparameter voor `Parameter`. |

Een operand van het type `Random` gebruikt `Random.Range(min, max)` met floats. Een operand van het type `Parameter` leest een Bool als `1` of `0`, een Int met `GetInteger` en een Float met `GetFloat`. Een Trigger of `None` levert `0` op.

## Operatoren [#operators]

De driver leest altijd operand A, leest B voor alle operatoren behalve `Set`, `IPart` en `FPart`, en leest C alleen voor `Conditional`. Tot het schrijven van de doelparameter blijft elk resultaat een float.

| Operator | Resultaat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (rest bij deling van floats in C#, met het teken van A) |
| `Power` | A tot de macht B |
| `Log` | Logaritme van A met grondtal B |
| `Equal`, `NotEqual` | `1` of `0`, op basis van `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` of `0` |
| `IPart` | A naar beneden afgerond op een geheel getal |
| `FPart` | A min de naar beneden afgeronde waarde van A |
| `LogicalAnd`, `LogicalOr` | `1` of `0`, waarbij waarden vanaf `0.5` als waar gelden |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | Bitsgewijze bewerking op A en B, beide afgekapt tot `int` |
| `LeftShift`, `RightShift` | A afgekapt tot `int` en B bits verschoven |
| `RotateLeft`, `RotateRight` | A afgekapt tot `int` en B modulo 32 bits geroteerd |
| `Conditional` | B als A minstens `0.5` is, anders C |

De spelbuild noemt twee van de operatoren `LessThen` en `MoreThen`. Voor de controller maakt dit geen verschil, omdat de operatoren als getallen worden opgeslagen.

Bij het schrijven wordt een Bool waar vanaf `0.5` en rondt `Mathf.RoundToInt` de waarde voor een Int af. Een Trigger gaat af bij `0.5` of hoger. Een lagere waarde heeft voor een Trigger geen effect.

## Betreden en verlaten van een toestand [#enter-and-exit]

Zodra de Animator de toestand betreedt, voert de driver alle bijbehorende taken in lijstvolgorde uit. Daarna wacht de driver tot de Animator de toestand verlaat en voert dan de tweede lijst in volgorde uit. Taken lezen parameters op het moment van uitvoering, zodat een volgende taak in dezelfde lijst een eerdere wijziging ziet als die rechtstreeks naar de Animator is geschreven. In de afspeelmodus van Unity schrijft de CCK-driver rechtstreeks naar de Animator, zonder synchronisatieregels toe te passen.

## Synchronisatieregels [#sync-rules]

Bij de eerste aanroep bepaalt het behaviour op welk type Animator het draait (zie [State behaviours](/cck/state-behaviours/)). Het type bepaalt zowel of de taken worden uitgevoerd als hoe het resultaat wordt geschreven.

| Animator | Uitvoering | Schrijfroute |
| --- | --- | --- |
| Hoofd-Animator van de lokale avatar | Altijd | `PlayerSetup.ChangeAnimatorParam`, dezelfde route als voor het menu. Gesynchroniseerde parameters gaan naar andere spelers en alleen-lezen parameters worden overgeslagen. |
| Hoofd-Animator van de avatar van een andere speler | Alleen als Local Only uitstaat | Via de Animator-manager van de kopie. De wijziging blijft op de lokale client. |
| Animator van een prop op de client van de speler die de prop heeft gespawnd | Altijd | Als een synchronisatiewaarde van de [CVR Spawnable](/cck/components/cvr-spawnable) dezelfde naam heeft als de parameter, stelt de driver die waarde in en ontvangen andere spelers die via synchronisatie. Anders schrijft de driver rechtstreeks naar de Animator. |
| Animator van een prop op andere clients | Alleen als Local Only uitstaat | Rechtstreeks naar de Animator. De wijziging blijft op die client. |
| Animators in werelden en onderliggende Animators op avatars | Altijd, ongeacht Local Only | Rechtstreeks naar de Animator op elke client. |

Schakel Local Only in als de driver een gesynchroniseerde parameter schrijft. De eigenaar berekent de waarde dan eenmaal en andere clients ontvangen die via synchronisatie, zodat ze geen tegenstrijdige waarden schrijven. Laat Local Only uit als elke client de waarde zelf moet bepalen, bijvoorbeeld voor een lokale `#`-parameter op een avatar. Elke client die een taak uitvoert, trekt afzonderlijk willekeurige operanden. Een willekeurige waarde komt dus alleen bij alle spelers overeen als de eigenaar die naar een gesynchroniseerde parameter schrijft.

Onderliggende Animators op avatars vallen onder de overige Animators. Een driver daarop draait op elke client, ongeacht Local Only, en gebruikt nooit de synchronisatie van avatarparameters.

## Avatars, props en werelden [#avatars-props-and-worlds]

| Content | Gedrag |
| --- | --- |
| Avatars | Werkt op de hoofd-Animator met volledige synchronisatie vanaf de client van de speler die de avatar draagt. Zie [Schrijfmogelijkheden voor avatarparameters](/avatars/parameter-setters) voor de route naar andere spelers. |
| Props | De speler die de prop heeft gespawnd, stuurt synchronisatiewaarden aan op parameternaam. Op andere clients draait de driver alleen als Local Only uitstaat en blijven wijzigingen lokaal. |
| Werelden | Draait op elke client zonder zelf waarden te synchroniseren. Gebruik invoerwaarden die al op alle clients gelijk zijn. |

## Verwante onderwerpen [#related]

Hetzelfde type is beschikbaar vanuit Lua. Zie [CCK-bindings](/lua/api/bindings-cck).
