---
title: Rechten en toegangscontrole
description: Hoe CVR de toegang van WASM-scripts beperkt via de wereldlinker of proplinker, de eigenaarscontext, de scopecontext en toegangscontroles per binding.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Wat een WASM-script kan benaderen, wordt op twee niveaus bepaald. Het contenttype bepaalt eerst de linker. API's die alleen voor werelden beschikbaar zijn, ontbreken daardoor bij props en avatars. Daarna vergelijkt `WasmAccessManager.CheckAccess` in elke binding de eigenaarscontext van het script en de scope van het doelobject met de maskers die in die binding zijn vastgelegd. Voldoet een van beide controles niet, dan volgt een `WasmAccessDeniedException`.

## Laag 1: de linker

Sinds CCK 4.0.2 Preview.3 wordt de objectcontext tijdens het uitvoeren niet meer gecontroleerd. Werelden worden geïnstantieerd met de wereldlinker, props en avatars met de proplinker (zie [Architectuur](architecture.md#two-linkers-world-and-prop)). Een aanroep die alleen in werelden beschikbaar is, zoals `Object.Instantiate`, `FileStorage.WriteFile` of `RenderSettings.fog = ...`, is in de proplinker nergens gedefinieerd. Bij het laden komt er een lege stub voor die import in de plaats. Roep je die aan in een prop of avatar, dan krijg je een standaardwaarde terug zonder uitzondering. Dat kan de eerste keer verwarrend zijn.

| Content | Linker | API's die alleen in werelden beschikbaar zijn |
| --- | --- | --- |
| Wereld | Wereldlinker | Ja |
| Prop | Proplinker | Nee |
| Avatar | Proplinker | Nee |

Gebruik de definitiesymbolen `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` en `CVR_SCRIPTING_CONTEXT_AVATAR` om bij het compileren per context andere code op te nemen (zie [Een WASM-script schrijven](authoring.md#compile-defines)).

## Laag 2: de scriptcontext

`CVRScriptContext` bepaalt de context van de VM aan de hand van de component `ICleanableContent` op het hoofdobject:

| Component op het hoofdobject | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` gespawnd door de lokale speler | `Prop` | `Self` |
| `CVRSpawnable` gespawnd door een andere speler | `Prop` | `Other` |
| Al het overige, waaronder `CVRAvatar` | `None` | `None` |

Dit zijn de enums `CVRScriptObjectContext` en de bijbehorende contextenums. In de CCK vind je kopieën, zoals `WasmScripting.CVRScriptObjectContext`:

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` is geen waarde meer van `CVRScriptObjectContext`. De objectcontext bepaalt nog wel het rekenbudget (zie [Limieten](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
Een hoofdobject van een avatar krijgt eigenaarscontext `None`. Geen enkel eigenaarsmasker accepteert `None`, ook `Any` niet. In public-scripting 2026-11-28 (build 27001621) mislukt daarom in avatarscripts elke aanroep van een binding die `CheckAccess` gebruikt. Bindings die de controle overslaan blijven beschikbaar. Daaronder vallen de meeste CVR-getters, zoals `Player.GetAllPlayers` en `Avatar.GetWearer`, en de netwerkaanroepen. Gegenereerde Unity-bindings, ook eenvoudige getters als `Transform.position`, geven een `WasmAccessDeniedException`. De testmodus in de CCK-editor gebruikt altijd `Self` / `Any`. Je merkt het verschil dus pas als je in de client test.
:::

## Scope van een doelobject

Wanneer de host een object in een handle verpakt, legt `WasmAccessManager.GetWrappedObjectScope` de scope vast volgens de eerste regel die van toepassing is:

1. Het object is onderdeel van een prefabasset. De scope is `None`, die door geen enkele controle wordt geaccepteerd.
2. Het is een intern CVR-object (`ContentTools.IsInternalObject`). De scope is `ExternalContent`.
3. De VM hoort bij een prop en het object hangt onder het hoofdobject van de prop. De scope is `Self`.
4. De VM hoort bij een wereld en het object staat in de wereldscène, buiten `DontDestroyOnLoad`. De scope is `Self`.
5. Voor alle overige objecten, zoals andere spelers, avatars en props, is de scope `ExternalContent`.

De handles van behaviours die je script binnenkrijgt, worden altijd verpakt met scope `Self`. `GameInternal` staat in de enum en kan in foutmeldingen verschijnen. In deze build kent geen enkel codepad die waarde toe.

Met `WasmUtils.GetScopeContext(obj)` vraag je in je script de scope van een object op. Met `WasmUtils.GetOwnerContext()` vraag je de eigenaarscontext van je script op.

## CheckAccess

De controle staat in `WasmScripting.WasmAccessManager`:

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

De methode controleert eerst de scope en werpt een uitzondering op als `scopeContextMask & targetScopeContext` nul is. Daarna controleert de methode de eigenaarscontext en volgt een uitzondering als `ownerContextMask & OwnerContext` nul is. Bij een mislukte scopecontrole krijg je bijvoorbeeld `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`. Bij een mislukte controle van de eigenaarscontext ziet de melding eruit als `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`.

Bindings roepen de controle aan via `WasmBindingUtils.CheckAccess`. De binding vangt de uitzondering af en stuurt die via `WasmBindingUtils.RaiseException` door naar de gast. Daar kun je de uitzondering met `try`/`catch` afhandelen. De host schrijft elke doorgestuurde uitzondering ook als fout naar het logbestand.

## Uitgewerkte voorbeelden

### Transform.position

In `TransformLinks` gebruiken de getter en de setter verschillende scopemaskers:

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

Je kunt dus de positie uitlezen van elke Transform waarvoor je een handle hebt, met uitzondering van prefabassets. Een Transform verplaatsen kan alleen binnen je eigen content.

### Prop.Destroy

`PropBindings` vereist eigenaarscontext `Self` en staat elke scope toe. Wereldscripts (met eigenaarscontext `Any`) mogen deze methode aanroepen. Voor een prop mag dat alleen op de client van de speler die de prop heeft gespawnd.

### LocalPlayer.Respawn

`LocalPlayerBindings` controleert met `(Any, Any, Any)`. De functie staat in beide linkers, dus zowel wereldscripts als propscripts kunnen de lokale speler laten respawnen.

## Vuistregels

De tabel geldt voor de meeste gegenereerde bindings. Een afzonderlijke binding kan afwijken.

| Soort aanroep | Eigenaarscontext | Scope |
| --- | --- | --- |
| Getters van een instantie | `Any` | `Self` of `ExternalContent` |
| Setters en wijzigende methoden van een instantie | `Any` | `Self` |
| Parameters met verpakte objecten | `Any` | Meestal gecontroleerd met hetzelfde masker als het doelobject. |
| Statische hulpfuncties op waardetypen (`Vector3`, `Mathf`, `Quaternion`) | Geen controle | Geen controle. Ze draaien in de gastmodule. |
| CVR-getters (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Meestal geen controle | Meestal geen controle |
| CVR-methoden die iets wijzigen (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, `Self` voor `Prop.Destroy` | `Any` of de scope van het doelobject |

Je kunt doorgaans overal lezen, maar je mag alleen binnen je eigen content schrijven. Als een aanroep mislukt, kun je aan het gedrag aflezen welke controle hem tegenhield:

| Symptoom | Oorzaak en oplossing |
| --- | --- |
| "requires Self scope" | Je hebt een object buiten het hoofdobject van je content aangesproken. Gebruik een object dat onder je eigen hoofdobject hangt. |
| "requires Self owner context" | De aanroep werkt alleen op de client van de eigenaar van de content. Controleer eerst `WasmUtils.GetOwnerContext()`. |
| Geen uitzondering, maar er gebeurt niets | De functie is alleen beschikbaar in werelden en je roept haar aan in een prop of avatar. |

## Bron

| Type | Rol |
| --- | --- |
| `CVRScriptContext` | Bepaalt de objectcontext en eigenaarscontext aan de hand van de component op het hoofdobject. |
| `WasmAccessManager` | Tabel met handles, `GetWrappedObjectScope`, `CheckAccess`. |
| `WasmBindingUtils` | Wrapper voor `CheckAccess`, `RaiseException` en de namen van scopes en eigenaarscontexten. |
| `WasmAccessDeniedException` | Het type van de uitzondering. |
| `WasmScripting.CVRScriptContext` | De CCK-kopie, met `Self` / `Any` als terugvalwaarden in de editor. |

## Zie ook

[Wereldrechten](world-permissions.md) beschrijft de mogelijkheden waarvoor de gebruiker boven op deze controles toestemming moet geven. [Architectuur](architecture.md) legt de verdeling over de twee linkers uit. In [CVR-hostfuncties](api/cvr-bindings.md) staan de maskers per functie.
