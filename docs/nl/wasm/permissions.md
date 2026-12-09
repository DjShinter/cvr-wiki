---
title: Rechten en toegangscontrole
description: De wereldlinker of proplinker bepaalt welke API's beschikbaar zijn. Per binding controleert CVR de eigenaarscontext van het WASM-script en de scope van het doelobject.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "12ac8b74d05c"
---

CVR bepaalt op twee niveaus waartoe een WASM-script toegang heeft. Het contenttype bepaalt eerst welke linker het script gebruikt, waardoor API's die uitsluitend voor werelden bedoeld zijn bij props en avatars ontbreken. Vervolgens toetst `WasmAccessManager.CheckAccess` in elke binding de eigenaarscontext van het script en de scope van het doelobject aan de maskers die in de binding zijn vastgelegd. Valt de eigenaarscontext of de scope buiten het bijbehorende masker, dan leidt de aanroep tot een `WasmAccessDeniedException`.

## Eerste laag (linker) [#layer-1-the-linker]

Sinds CCK 4.0.2 Preview.3 voert CVR tijdens het uitvoeren geen controle van de objectcontext meer uit. Voor wereldscripts maakt CVR een instantie van de module met de wereldlinker. Voor props en avatars gebruikt CVR de proplinker (zie [Architectuur](architecture.md#two-linkers-world-and-prop)). De proplinker bevat geen definities voor API's die uitsluitend voor werelden beschikbaar zijn, zoals `Object.Instantiate`, `FileStorage.WriteFile` of `RenderSettings.fog = ...`. Bij het laden vult CVR de import in met een lege stub, waardoor de aanroep in een prop of avatar een standaardwaarde teruggeeft zonder uitzondering. Dat gedrag kan bij het eerste gebruik onverwacht zijn.

| Contenttype | Linker | Toegang tot API's voor werelden |
| --- | --- | --- |
| Wereld | Wereldlinker | Ja |
| Prop | Proplinker | Nee |
| Avatar | Proplinker | Nee |

Gebruik de preprocessorsymbolen `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` en `CVR_SCRIPTING_CONTEXT_AVATAR` om per context andere code te compileren (zie [Ontwikkeling van WASM-scripts](authoring.md#compile-defines)).

## Tweede laag (scriptcontext) [#layer-2-the-script-context]

`CVRScriptContext` leidt de context van de VM af uit de component `ICleanableContent` op het hoofdobject.

| Component op het hoofdobject | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` die de lokale speler heeft gespawnd | `Prop` | `Self` |
| `CVRSpawnable` die een andere speler heeft gespawnd | `Prop` | `Other` |
| Alle andere gevallen, waaronder `CVRAvatar` | `None` | `None` |

Voor deze contexten gebruikt de runtime `CVRScriptObjectContext` en de bijbehorende enums. De CCK bevat kopieën van die enums, waaronder `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

De waarde `Avatar` is uit `CVRScriptObjectContext` verdwenen. De objectcontext bepaalt nog steeds het rekenbudget (zie [Limieten](limits.md#compute-budget)).

:::caution[Avatarscripts in deze build]
Het hoofdobject van een avatar krijgt de eigenaarscontext `None`. Geen enkel eigenaarsmasker laat `None` toe, ook `Any` niet. In public-scripting 2026-12-08 (build 27217775) kan een avatarscript daarom geen bindings gebruiken die `CheckAccess` aanroepen. Bindings die deze controle overslaan, blijven beschikbaar, waaronder de meeste CVR-getters, zoals `Player.GetAllPlayers` en `Avatar.GetWearer`, en de netwerkaanroepen. Bij de gegenereerde Unity-bindings leidt zelfs een aanroep van een eenvoudige getter als `Transform.position` tot een `WasmAccessDeniedException`. Omdat de testmodus van de CCK-editor altijd `Self` / `Any` gebruikt, wordt dit gedrag pas zichtbaar bij een test in de gameclient.
:::

## Scope van een doelobject [#scope-of-a-target-object]

Wanneer de host een object in een handle verpakt, legt `WasmAccessManager.GetWrappedObjectScope` de relatie tussen het script en dat object vast als scope. De eerste toepasselijke regel bepaalt de waarde.

1. Een onderdeel van een prefabasset krijgt `None`, een scope die geen enkele controle accepteert.
2. Een intern CVR-object (`ContentTools.IsInternalObject`) krijgt `ExternalContent`.
3. Bij een prop-VM krijgt een object onder het hoofdobject van die prop de scope `Self`.
4. Bij een wereld-VM krijgt een object in de wereldscène, buiten `DontDestroyOnLoad`, de scope `Self`.
5. Voor alle overige objecten, zoals andere spelers, avatars en props, geldt `ExternalContent`.

Handles van scriptinstanties die een script ontvangt, krijgen bij het verpakken altijd de scope `Self`. De waarde `GameInternal` staat in de enum en komt voor in foutmeldingen, maar wordt in deze build nergens toegekend.

Vanuit een script is de scope van een object op te vragen met `WasmUtils.GetScopeContext(obj)`. De eigen eigenaarscontext van het script is beschikbaar via `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

De toegangscontrole is gedefinieerd in `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

De methode toetst eerst de scope. Als `scopeContextMask & targetScopeContext` nul oplevert, volgt een uitzondering. Daarna toetst de methode de eigenaarscontext en volgt een uitzondering als `ownerContextMask & OwnerContext` nul oplevert. Een fout bij de scopecontrole geeft bijvoorbeeld de melding `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`. Bij een fout in de eigenaarscontrole verschijnt bijvoorbeeld `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`.

Een binding voert de controle uit via `WasmBindingUtils.CheckAccess`. De binding vangt de uitzondering af en stuurt die via `WasmBindingUtils.RaiseException` door naar de gastmodule, waar het script die met `try`/`catch` kan afhandelen. Bij elke doorgestuurde uitzondering neemt de host bovendien een foutmelding op in het logbestand.

## Uitgewerkte voorbeelden [#worked-examples]

### Transform.position [#transformposition]

De getter en de setter in `TransformLinks` gebruiken elk een eigen scopemasker.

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

Een script kan de positie van een Transform uitlezen zodra het over een bijbehorende handle beschikt, behalve bij prefabassets. Voor het verplaatsen van een Transform blijft de toegang beperkt tot de eigen content van het script.

### Prop.Destroy [#propdestroy]

`PropBindings` vereist de eigenaarscontext `Self` en laat elke scope toe. De methode is beschikbaar voor wereldscripts (met eigenaarscontext `Any`) en voor een propscript op de client van de speler die de prop heeft gespawnd. Op andere clients heeft het script van diezelfde prop geen toegang tot de methode.

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` toetst met `(Any, Any, Any)`. Aangezien de functie in beide linkers beschikbaar is, kunnen zowel wereldscripts als propscripts de lokale speler laten respawnen.

## Vuistregels [#rules-of-thumb]

De onderstaande regels gelden voor de meeste gegenereerde bindings. Afzonderlijke bindings kunnen andere maskers gebruiken.

| Soort aanroep | Eigenaarscontext | Scope |
| --- | --- | --- |
| Getters van een instantie | `Any` | `Self` of `ExternalContent` |
| Setters en methoden die de toestand van een instantie wijzigen | `Any` | `Self` |
| Parameters met verpakte objecten | `Any` | De binding toetst doorgaans aan hetzelfde masker als bij het doelobject. |
| Statische hulpfuncties op waardetypen (`Vector3`, `Mathf`, `Quaternion`) | Geen controle | Geen controle, omdat de functies in de gastmodule draaien. |
| CVR-getters (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Doorgaans geen controle | Doorgaans geen controle |
| CVR-methoden die de toestand wijzigen (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, of `Self` bij `Prop.Destroy` | `Any` of de scope van het doelobject |

Een script kan doorgaans overal waarden uitlezen, terwijl het alleen binnen de eigen content waarden mag wijzigen. Mislukt een aanroep, dan is aan het gedrag te zien welke toegangsregel de aanroep tegenhoudt.

| Symptoom | Oorzaak en oplossing |
| --- | --- |
| "requires Self scope" | De aanroep gebruikt een object buiten het hoofdobject van de eigen content. Gebruik een object dat onder dat hoofdobject hangt. |
| "requires Self owner context" | De aanroep werkt uitsluitend op de client van de eigenaar van de content. Roep eerst `WasmUtils.GetOwnerContext()` aan om de eigenaarscontext te controleren. |
| Aanroep zonder effect en zonder uitzondering | Een script in een prop of avatar roept een functie aan die alleen voor werelden beschikbaar is. |

## Bron [#source]

| Type | Rol |
| --- | --- |
| `CVRScriptContext` | Leidt de objectcontext en eigenaarscontext af uit de component op het hoofdobject. |
| `WasmAccessManager` | Bevat de tabel met handles en de methoden `GetWrappedObjectScope` en `CheckAccess`. |
| `WasmBindingUtils` | Levert de wrapper voor `CheckAccess`, de methode `RaiseException` en de namen van scopes en eigenaarscontexten. |
| `WasmAccessDeniedException` | Uitzondering bij geweigerde toegang. |
| `WasmScripting.CVRScriptContext` | CCK-kopie met terugvalwaarden `Self` / `Any`, die alleen in de editor gelden. |

## Verwante onderwerpen [#related]

[Wereldrechten](world-permissions.md) behandelt de mogelijkheden waarvoor gebruikers naast deze controles toestemming moeten geven. [Architectuur](architecture.md) legt uit hoe de API over de twee linkers is verdeeld. [CVR-hostfuncties](api/cvr-bindings.md) vermeldt de maskers per functie.
