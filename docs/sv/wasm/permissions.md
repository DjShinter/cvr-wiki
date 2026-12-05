---
title: Behörigheter och åtkomstkontroll
description: Så begränsar CVR vad ett WASM-skript kommer åt med världslänkaren eller prop-länkaren, ägarkontexten, åtkomstomfånget och åtkomstkontroller i varje bindning.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Vad ett WASM-skript kommer åt avgörs i två lager. Innehållstypen väljer först länkare. API:er som bara fungerar i världar saknas därför för props och avatarer. I varje bindning jämför sedan `WasmAccessManager.CheckAccess` skriptets ägarkontext och målobjektets åtkomstomfång med de masker som är hårdkodade i bindningen. Om någon av kontrollerna misslyckas kastas `WasmAccessDeniedException`.

## Lager 1. Länkaren

Sedan CCK 4.0.2 Preview.3 kontrolleras objektkontexten inte längre vid körtid. Världar instansieras med världslänkaren, och props och avatarer med prop-länkaren (se [Arkitektur](architecture.md#two-linkers-world-and-prop)). Funktioner som bara fungerar i världar, till exempel `Object.Instantiate`, `FileStorage.WriteFile` och `RenderSettings.fog = ...`, saknar definition i prop-länkaren. Vid laddning fylls importen med en tom stubb. I en prop eller avatar returnerar anropet därför ett standardvärde utan att kasta något undantag.

| Innehåll | Länkare | API:er som bara fungerar i världar |
| --- | --- | --- |
| Värld | Världslänkaren | Ja |
| Prop | Prop-länkaren | Nej |
| Avatar | Prop-länkaren | Nej |

Använd preprocessorsymbolerna `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` och `CVR_SCRIPTING_CONTEXT_AVATAR` för att välja kod vid kompilering (se [Arbeta med skript](authoring.md#compile-defines)).

## Lager 2. Skriptets kontext

`CVRScriptContext` klassificerar VM:en utifrån rotobjektets `ICleanableContent`-komponent.

| Rotkomponent | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` som den lokala spelaren spawnade | `Prop` | `Self` |
| `CVRSpawnable` som någon annan spawnade | `Prop` | `Other` |
| Allt annat, inklusive `CVRAvatar` | `None` | `None` |

Uppräkningstyperna är `CVRScriptObjectContext` och de närbesläktade typerna. CCK:s motsvarigheter är `WasmScripting.CVRScriptObjectContext` och de närbesläktade typerna i samma namnrymd.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` är inte längre ett värde i `CVRScriptObjectContext`. Objektkontexten avgör fortfarande beräkningsbudgeten (se [Begränsningar](limits.md#compute-budget)).

:::caution[Avatarskript i det här bygget]
En avatarrot får ägarkontexten `None`. Ingen ägarmask matchar `None`, inte ens `Any`. I spelbygget public-scripting 2026-11-28 (bygge 27001621) misslyckas därför varje anrop från ett avatarskript till en bindning som kör `CheckAccess`. Avatarskript kan fortfarande anropa bindningar som hoppar över kontrollen. Det gäller de flesta av CVR:s läsmetoder, till exempel `Player.GetAllPlayers` och `Avatar.GetWearer`, samt nätverksanropen. Även enkla läsmetoder som `Transform.position` kastar `WasmAccessDeniedException` i de genererade Unity-bindningarna. Testläget i CCK:s redigerare använder alltid `Self` / `Any`, så felet märks först när du testar i klienten.
:::

## Målobjektets åtkomstomfång

När värden omsluter ett objekt i ett handtag sparar `WasmAccessManager.GetWrappedObjectScope` objektets åtkomstomfång enligt den första regel som stämmer.

1. Objektet ingår i en prefabresurs. Det får `None` och godtas aldrig i en åtkomstkontroll.
2. Objektet är internt i CVR enligt `ContentTools.IsInternalObject`. Det får `ExternalContent`.
3. VM:en tillhör en prop och objektet är ett barnobjekt under propens rot. Det får `Self`.
4. VM:en tillhör en värld och objektet ligger i världens scen utanför `DontDestroyOnLoad`. Det får `Self`.
5. Alla andra objekt, till exempel andra spelare, avatarer och props, får `ExternalContent`.

Handtag till skriptkomponenter som skickas till ditt skript får alltid `Self`. `GameInternal` finns i uppräkningstypen och syns i felmeddelanden. I det här bygget tilldelas värdet aldrig.

I skriptet kan du läsa ett objekts åtkomstomfång med `WasmUtils.GetScopeContext(obj)` och skriptets egen ägarkontext med `WasmUtils.GetOwnerContext()`.

## CheckAccess

Kontrollen finns i `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Först kontrolleras åtkomstomfånget. Om `scopeContextMask & targetScopeContext` är noll kastas ett undantag. Sedan kontrolleras ägarkontexten och ett undantag kastas om `ownerContextMask & OwnerContext` är noll. Vid en misslyckad kontroll av åtkomstomfånget kan du få `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Vid en misslyckad ägarkontroll kan du få `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Bindningar anropar kontrollen via `WasmBindingUtils.CheckAccess`. Bindningen fångar undantaget och skickar det vidare till modulen med `WasmBindingUtils.RaiseException`, så du kan fånga det med `try`/`catch`. Värden loggar också varje vidarebefordrat undantag som ett fel.

## Exempel på åtkomstkontroller

### Transform.position

I `TransformLinks` använder läsmetoden och sättmetoden olika åtkomstmasker.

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

Du kan läsa positionen för en transformkomponent om du har ett handtag till den och den ligger utanför en prefabresurs. Du kan bara flytta transformkomponenter inom ditt eget innehåll.

### Prop.Destroy

`PropBindings` kräver ägarkontexten `Self` och tillåter alla åtkomstomfång som matchar masken. Världsskript med ägarkontexten `Any` kan anropa metoden. För en prop går anropet bara igenom på klienten hos spelaren som spawnade den.

### LocalPlayer.Respawn

`LocalPlayerBindings` kontrollerar `(Any, Any, Any)` och funktionen finns i båda länkarna. Både världs- och propskript kan därför spawna den lokala spelaren igen.

## Tumregler

Tabellen gäller för de flesta genererade bindningar. Enskilda bindningar kan ha andra krav.

| Typ av anrop | Ägarkontext | Åtkomstomfång |
| --- | --- | --- |
| Läsmetoder på instanser | `Any` | `Self` eller `ExternalContent` |
| Sättmetoder och andra metoder som ändrar en instans | `Any` | `Self` |
| Parametrar där objekt skickas som handtag | `Any` | Kontrolleras oftast mot samma mask som målet |
| Statiska hjälpfunktioner för värdetyper (`Vector3`, `Mathf`, `Quaternion`) | Ingen kontroll | Ingen kontroll, de körs i modulen |
| Läsmetoder i CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Oftast ingen kontroll | Oftast ingen kontroll |
| Metoder som ändrar något i CVR (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` för `Prop.Destroy` | `Any` eller målets åtkomstomfång |

I regel kan du läsa fritt och bara skriva inom ditt eget innehåll. När ett anrop misslyckas kan du se vilken kontroll som stoppade det.

| Symtom | Orsak och åtgärd |
| --- | --- |
| "requires Self scope" | Du försökte komma åt ett objekt utanför din innehållsrot. Använd en referens till ett barnobjekt under din egen rot. |
| "requires Self owner context" | Anropet fungerar bara på klienten som äger innehållet. Kontrollera `WasmUtils.GetOwnerContext()` först. |
| Inget undantag och ingen effekt | Funktionen finns bara för världar och skriptet körs i en prop eller avatar. |

## Källor

| Typ | Roll |
| --- | --- |
| `CVRScriptContext` | Objektkontext och ägarkontext från rotkomponenten. |
| `WasmAccessManager` | Handtagstabell, `GetWrappedObjectScope` och `CheckAccess`. |
| `WasmBindingUtils` | Omslag för `CheckAccess`, `RaiseException` samt namn på åtkomstomfång och ägarkontexter. |
| `WasmAccessDeniedException` | Undantagstypen. |
| `WasmScripting.CVRScriptContext` | CCK:s kopia, inklusive reservvärdena `Self` / `Any` som bara används i redigeraren. |

## Läs mer

[Världsbehörigheter](world-permissions.md) beskriver vilka funktioner användaren kan godkänna utöver de här kontrollerna. [Arkitektur](architecture.md) förklarar uppdelningen mellan länkarna. [CVR:s värdfunktioner](api/cvr-bindings.md) visar maskerna för varje funktion.
