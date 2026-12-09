---
title: Behörigheter och åtkomstkontroll
description: Åtkomsten för WASM-skript i CVR styrs av världslänkaren eller proplänkaren och av hur varje bindning kontrollerar ägarkontext och åtkomstomfång.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "12ac8b74d05c"
---

Åtkomsten för ett WASM-skript avgörs i två steg. Först styr innehållstypen vilken länkare som används, vilket innebär att API:er som bara fungerar i världar saknas för props och avatarer. I nästa steg jämför `WasmAccessManager.CheckAccess` skriptets ägarkontext och målobjektets åtkomstomfång med bindningens hårdkodade masker. Om ägarkontexten eller åtkomstomfånget inte matchar sin mask kastas `WasmAccessDeniedException`.

## Lager 1. Länkaren [#layer-1-the-linker]

Från och med CCK 4.0.2 Preview.3 görs ingen kontroll av objektkontexten vid körning. Världar instansieras med världslänkaren, medan props och avatarer instansieras med proplänkaren (se [Arkitektur](architecture.md#two-linkers-world-and-prop)). Proplänkaren saknar bindningar för anrop som bara fungerar i världar, som `Object.Instantiate`, `FileStorage.WriteFile` och `RenderSettings.fog = ...`. Vid inläsning kopplas importen till en tom stubb, så i en prop eller avatar ger ett sådant anrop bara ett standardvärde. Eftersom inget undantag kastas kan orsaken vara svår att se första gången det händer.

| Innehållstyp | Länkare | Åtkomst till API:er som bara fungerar i världar |
| --- | --- | --- |
| Värld | Världslänkaren | Ja |
| Prop | Proplänkaren | Nej |
| Avatar | Proplänkaren | Nej |

Vid kompilering går det att välja vilken kod som ska ingå med hjälp av preprocessorsymbolerna `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` och `CVR_SCRIPTING_CONTEXT_AVATAR` (se [Skriptarbete i WASM](authoring.md#compile-defines)).

## Lager 2. Skriptets kontext [#layer-2-the-script-context]

`CVRScriptContext` utgår från vilken `ICleanableContent`-komponent som sitter på rotobjektet när den bestämmer VM:ens objektkontext och ägarkontext.

| Komponent på rotobjektet | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` på en prop som den lokala spelaren spawnade | `Prop` | `Self` |
| `CVRSpawnable` på en prop som en annan spelare spawnade | `Prop` | `Other` |
| Övriga fall, däribland `CVRAvatar` | `None` | `None` |

Kontexterna representeras av `CVRScriptObjectContext` och de tillhörande uppräkningstyperna. I CCK finns motsvarande typer i samma namnrymd som `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Värdet `Avatar` har tagits bort ur `CVRScriptObjectContext`, men objektkontexten avgör fortfarande vilken beräkningsbudget som gäller (se [Begränsningar](limits.md#compute-budget)).

:::caution[Avatarskript i den aktuella spelbuilden]
Avatarens rotobjekt ger skriptet ägarkontexten `None`. Värdet `None` matchar ingen ägarmask, inte ens `Any`, så i public-scripting från 2026-12-08 (build 27217775) misslyckas alla anrop från avatarskript till bindningar som kör `CheckAccess`. Bindningar utan den kontrollen går fortfarande att anropa från avatarskript. Dit hör nätverksanropen och de flesta av CVR:s läsmetoder, som `Player.GetAllPlayers` och `Avatar.GetWearer`. I de genererade Unity-bindningarna kastar även enkla läsmetoder som `Transform.position` undantaget `WasmAccessDeniedException`. Eftersom CCK:s testläge i Unity-redigeraren alltid använder `Self` / `Any` märks felet först vid test i spelklienten.
:::

## Målobjektets åtkomstomfång [#scope-of-a-target-object]

När värden skapar ett handtag för ett objekt registrerar `WasmAccessManager.GetWrappedObjectScope` objektets åtkomstomfång enligt den första av följande regler som gäller för objektet.

1. Objekt som ingår i en prefabresurs får `None`, som aldrig godtas vid en åtkomstkontroll.
2. Objekt som `ContentTools.IsInternalObject` identifierar som interna i CVR får `ExternalContent`.
3. Om VM:en tillhör en prop får barnobjekt under propens rotobjekt `Self`.
4. Om VM:en tillhör en värld och objektet ligger i världens scen utanför `DontDestroyOnLoad` får det `Self`.
5. Övriga objekt får `ExternalContent`. Hit hör till exempel andra spelare, avatarer och props.

När ett skript får ett handtag till en skriptkomponent har handtaget alltid åtkomstomfånget `Self`. Värdet `GameInternal` finns i uppräkningstypen och förekommer i felmeddelanden, men tilldelas aldrig i den aktuella spelbuilden.

Skriptet kan läsa av ett objekts åtkomstomfång med `WasmUtils.GetScopeContext(obj)` och sin egen ägarkontext med `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

Metoden i `WasmScripting.WasmAccessManager` tar emot maskerna och målobjektets åtkomstomfång.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metoden kontrollerar först åtkomstomfånget och kastar ett undantag om `scopeContextMask & targetScopeContext` är noll. Därefter kontrollerar den ägarkontexten och kastar ett undantag om `ownerContextMask & OwnerContext` är noll. En misslyckad kontroll av åtkomstomfånget kan ge felmeddelandet `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` En misslyckad kontroll av ägarkontexten kan ge `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Bindningarna gör kontrollen via `WasmBindingUtils.CheckAccess`. Om kontrollen kastar ett undantag fångar bindningen det och skickar det vidare till modulen via `WasmBindingUtils.RaiseException`, så att skriptet kan fånga det med `try`/`catch`. Värden loggar dessutom varje undantag som skickas vidare som ett fel.

## Exempel på åtkomstkontroller [#worked-examples]

### Transform.position [#transformposition]

`TransformLinks` använder olika åtkomstmasker för läsmetoden och skrivmetoden.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

Med ett handtag till en Transform-komponent kan skriptet läsa komponentens position så länge komponenten inte ingår i en prefabresurs. Skrivmetoden tillåter bara förflyttning av Transform-komponenter inom skriptets eget innehåll.

### Prop.Destroy [#propdestroy]

`PropBindings` kräver att ägarkontexten matchar `Self` och godtar alla åtkomstomfång som matchar åtkomstmasken. Ett världsskript med ägarkontexten `Any` kan anropa metoden. För ett propskript godtas anropet bara på klienten hos spelaren som spawnade propen.

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` gör kontrollen med `(Any, Any, Any)`. Eftersom funktionen finns i båda länkarna kan både världs- och propskript låta den lokala spelaren spawna igen.

## Vanliga åtkomstkrav [#rules-of-thumb]

Åtkomstkraven nedan gäller de flesta genererade bindningar, även om enskilda bindningar kan ha andra krav.

| Typ av anrop | Ägarkontext | Åtkomstomfång |
| --- | --- | --- |
| Läsmetoder för instanser | `Any` | `Self` eller `ExternalContent` |
| Skrivmetoder och andra metoder som ändrar en instans | `Any` | `Self` |
| Objektparametrar som skickas som handtag | `Any` | Kontrolleras vanligen mot samma mask som målobjektet |
| Statiska hjälpfunktioner för värdetyper (`Vector3`, `Mathf`, `Quaternion`) | Ingen kontroll | Ingen kontroll eftersom funktionerna körs i modulen |
| Läsmetoder i CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Vanligen ingen kontroll | Vanligen ingen kontroll |
| Metoder som ändrar något i CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` för `Prop.Destroy` | `Any` eller målets åtkomstomfång |

Som huvudregel får skript läsa fritt men bara skriva inom det egna innehållet. När ett anrop misslyckas visar symtomet vilken kontroll som stoppade anropet eller varför funktionen saknas.

| Symtom | Orsak och åtgärd |
| --- | --- |
| "requires Self scope" | Anropet gäller ett objekt utanför skriptets eget innehåll. Referensen behöver peka på ett barnobjekt under innehållets rotobjekt. |
| "requires Self owner context" | Anropet fungerar bara på klienten som äger innehållet. Skriptet kan först kontrollera ägarkontexten med `WasmUtils.GetOwnerContext()`. |
| Ingen effekt trots att inget undantag kastas | Funktionen finns bara i världslänkaren, medan skriptet körs i en prop eller avatar. |

## Källor [#source]

| Typ | Roll |
| --- | --- |
| `CVRScriptContext` | Objektkontext och ägarkontext utifrån komponenten på rotobjektet. |
| `WasmAccessManager` | Tabellen över handtag samt metoderna `GetWrappedObjectScope` och `CheckAccess`. |
| `WasmBindingUtils` | Omslag för `CheckAccess`, metoden `RaiseException` och namn på åtkomstomfång och ägarkontexter. |
| `WasmAccessDeniedException` | Undantagstypen. |
| `WasmScripting.CVRScriptContext` | CCK:s motsvarighet, med reservvärdena `Self` / `Any` som endast används i Unity-redigeraren. |

## Vidare läsning [#related]

[Världsbehörigheter](world-permissions.md) beskriver vilka funktioner användaren kan godkänna utöver de här åtkomstkontrollerna. [Arkitektur](architecture.md) förklarar hur uppgifterna fördelas mellan länkarna, och [CVR:s värdfunktioner](api/cvr-bindings.md) anger vilka masker varje funktion använder.
