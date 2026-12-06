---
title: "Context en rechten"
description: "De toegangscontrole waarmee BaseScriptedWrapper het lezen en schrijven van eigenschappen en het aanroepen van methoden toetst aan vier assen (omgeving, object, eigenaar en scope)."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Voordat een gegenereerde Lua-wrappermethode het object in de wrapper aanspreekt, roept die methode `CheckIfCanAccess{Property,Method,Constructor}` aan. Voor elk van de vier assen vergelijkt de controle het vereiste masker met de actuele `CVRLuaContext` via een bitsgewijze EN-bewerking. De omgevingscontext geeft aan of de VM op de client of de server draait, terwijl de objectcontext aangeeft of het script bij een avatar, prop, wereld of de toelatingslijst voor gebeurtenissen hoort. De eigenaarscontext geeft aan of de lokale speler de avatar draagt of de prop heeft gespawnd. De scope beschrijft de relatie tussen het script en het object in de wrapper. Dat object kan tot de eigen content van het script behoren, tot externe content of tot de interne objecten van het spel. Levert de bewerking bij een van de assen nul op, dan geeft de wrapper een `ScriptRuntimeException` met de naam van die as, zodat uit de foutmelding blijkt welke regel de aanroep blokkeert.

## De vier assen van de toegangscontrole [#the-four-axes]

Omdat alle vier de assen als `[Flags]`-enums zijn gedefinieerd, kan één controle meerdere waarden tegelijk toestaan.

### Uitvoeringsomgeving van de VM [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Naast de omgevingscontext is er een enum met omgevingsvlaggen. De vlaggen bepalen op welke gebeurtenissen het script zich *mag* abonneren, terwijl de omgevingscontext aangeeft waar het script op dat moment draait.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

In de huidige build draaien scripts alleen op de client, omdat voor elke `CVRLuaContextPolicy` de instelling `allowOnClient: true, allowOnServer: false` geldt. Dankzij de serverwaarde kan later Lua-logica worden toegevoegd die uitsluitend op de server draait, zonder dat de wrappers opnieuw hoeven te worden uitgebracht.

### Objectcontext van het script [#object-what-kind-of-content-hosts-the-script]

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

`LuaScriptFactory.ForLuaBehaviour` bepaalt de objectcontext eenmalig bij het aanmaken van de `CVRLuaContext`, aan de hand van het hoofdobject van de content.

| Hoofdobject van de content | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Wereldscène | `WORLD` |

De engine gebruikt `EVENT_WHITELIST` uitsluitend tijdens aanroepen via een speciaal daarvoor gereserveerd gebeurtenispad. Voor gewone wrappermethoden geldt het masker `ALL_BUT_EVENTS`, waarin die waarde ontbreekt.

### Eigenaarscontext van de content [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Content | Waarde van de eigenaarscontext |
| --- | --- |
| Avatar | De waarde is alleen `LOCAL` wanneer de lokale speler de avatar draagt, zoals ook de globale variabele `IsWornByMe` aangeeft. |
| Prop | De waarde is alleen `LOCAL` wanneer de lokale speler de prop heeft gespawnd, zoals ook `IsSpawnedByMe` aangeeft. |
| Wereld | In de praktijk is de waarde altijd `LOCAL`, omdat alleen de lokale speler de toestand van wereldscripts bepaalt. |

### Scope van het doelobject [#scope-what-object-is-the-call-touching]

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

Zodra de host een object omzet voor Lua, krijgt de wrapper een scope. Lua-wrappers implementeren daarvoor `IScriptedWrapper`, dat de `ScopeContext` bevat.

| Scope | Betekenis |
| --- | --- |
| `SELF` | Het `GameObject` of de `Component` in de wrapper is een afstammeling van de Transform aan het hoofd van de scripthiërarchie. Dit is de meest voorkomende scope. `gameObject`, `transform`, alles wat via `BoundObjects` bereikbaar is en alles wat de wrapper namens het script aanmaakt, krijgen aanvankelijk scope `SELF`. |
| `EXTERNAL_CONTENT` | De referentie in de wrapper komt van buiten de scripthiërarchie, bijvoorbeeld van de `Avatar` van een andere speler, een andere prop die via `SpawnableAPI.AllSpawnables` is gevonden of een hulpfunctie van de wereld-API die een externe Transform teruggeeft. |
| `INTERNAL` | Deze scope is voorbehouden aan interne wrappers van de engine waartoe scripts geen toegang horen te hebben. |
| `NONE` | Het object hoort bij een prefabasset en is geen scèneobject. Alleen wereldscripts kunnen prefabs koppelen. |
| `NOT_AVAILABLE` | Deze speciale waarde is bedoeld voor singleton-wrappers van API’s zoals `PlayerAPI` en `InstancesAPI`, waarvoor een eigen scope geen betekenis heeft. Bij `NOT_AVAILABLE` slaat de wrapper de scopecontrole *over*, zoals in het volgende codevoorbeeld te zien is. |

## Toegangscontrole met `CheckIfCanAccess` [#the-checkifcanaccess-gate]

De basisklasse biedt drie hulpfuncties voor toegangscontrole. Elke gegenereerde wrapper roept er één aan.

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

Dezelfde controle geldt voor `CheckIfCanAccessProperty` en `CheckIfCanAccessConstructor`. Alleen de methode voor eigenschappen heeft een extra vlag, `isSet`, zodat de foutmelding kan aangeven of het om `get` of `set` gaat.

Bij `ScopeContext` met de waarde `NOT_AVAILABLE` vervalt de scopecontrole, waardoor het script singleton-wrappers als `PlayerAPI` en `InstancesAPI` ongeacht de scope kan aanroepen.

## Context en contextbeleid [#context--policy]

In `CVRLuaContext` staat de toestand van de afzonderlijke VM.

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

Voor `Policy` kiest de objectcontext uit de beleidsregels `CVRLuaContextPolicy.AVATAR`, `...PROP` en `...WORLD`.

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

Alle drie de beleidsregels staan in de huidige build uitsluitend uitvoering op de client toe. In `CVRLuaContextTypeExtensions` is vastgelegd welke enumwaarde bij welke beleidsregel hoort.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

De switch geeft een fout bij de context `EVENT_WHITELIST`, omdat er alleen beleidsregels voor de drie contenttypen zijn.

## Voorbeelden van toegangscontroles [#worked-examples]

Alle voorbeelden zijn afkomstig uit de wrapper van `Camera` in het spel (`_LUAINSTANCE_ScriptedCamera`).

### Getter voor `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

De getter is beschikbaar voor elke VM, elk contenttype en elke eigenaar, behalve tijdens een callback via de toelatingslijst voor gebeurtenissen. De scope is standaard `ANY`, waardoor een script `allowHDR` ook kan uitlezen op een camera die het via de scènehiërarchie in externe content heeft gevonden.

### Setter voor `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

Voor de eerste drie assen gelden dezelfde maskers als bij de getter, maar voor de setter is scope `SELF` vereist. Een script kan de HDR-vlag dus op elke camera uitlezen, maar kan die alleen *wijzigen* op camera’s binnen de hiërarchie van de eigen content.

In de hele module `UnityEngine` kunnen scripts overal in de scène waarden uitlezen, maar ze kunnen alleen binnen `SELF` waarden wijzigen.

### Handle naar een rendertextuur via `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

Ook sommige getters hebben een scopecontrole. Omdat `activeTexture` een handle naar een bestaand object teruggeeft, beperkt de wrapper de toegang tot `SELF`. De nieuwe `_LUAINSTANCE_ScriptedRenderTexture` erft de scope van `Context`.

## Beperkingen per context [#how-a-script-is-narrowed-in-each-context]

| Plaats van het script | `objContext` | Gebruikelijke `ownerContext` | Toelichting |
| --- | --- | --- | --- |
| Avatar die de lokale speler draagt | `AVATAR` | `LOCAL` | `IsWornByMe == true`, waarbij `PlayerAPI.LocalPlayer` naar de lokale speler verwijst. De wrappers voor visemen en AAS staan wijzigingen alleen binnen `SELF` toe. |
| Avatar van een andere speler | `AVATAR` | `OTHER` | `IsWornByMe == false`. Aanroepen die via de speler-API de lokale speler proberen te wijzigen (`SetFlight` en vergelijkbare methoden), komen niet door de eigenaarscontrole. |
| Prop die de lokale speler heeft gespawnd | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Het script kan de Transforms en materialen van deze prop wijzigen (scope `SELF`), maar kan de prop van een andere speler niet verplaatsen. |
| Prop die een andere speler heeft gespawnd | `PROP` | `OTHER` | Het script kan waarden uitlezen, maar aanroepen die de scripttoestand van de prop wijzigen, komen niet door de eigenaarscontrole. |
| Hoofdobject van een wereld | `WORLD` | `LOCAL` | Voor de lokale speler geldt altijd `LOCAL`. Van de vijf situaties biedt deze de meeste toegang tot de API. |

De host legt al deze waarden bij het aanmaken van de VM vast in `CVRLuaContext` en wijzigt ze daarna niet meer. Een wissel van avatar start de volledige VM opnieuw.

## Toegangsfouten [#failure-mode]

De C#-wrapper werpt een gewone MoonSharp-uitzondering van het type `ScriptRuntimeException` op, die in Lua als runtimefout aankomt. Omdat CVR-scripts geen functies voor foutafhandeling krijgen (`pcall`, `xpcall`, `error`), kunnen ze de uitzondering niet opvangen. Controleer daarom vóór de aanroep de context met `IsWornByMe`, `IsSpawnedByMe` of `RunningIn*`. Het logbestand bevat de foutmelding en de stacktrace van het script.

In de foutmelding staat op welke as de controle is mislukt, zoals in deze voorbeelden.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Vlak voordat de wrapper de uitzondering opwerpt, roept die `Debug.Log(Context)` aan, waardoor ook de volledige context in het logbestand van het spel terechtkomt.

## Vuistregels voor toegangscontroles [#rules-of-thumb]

Deze patronen gelden voor ongeveer 95 procent van de beschikbare bindings, al kunnen afzonderlijke wrappers strengere regels toepassen.

| Soort aanroep | Gebruikelijke combinatie van omgeving × object × eigenaar × scope |
| --- | --- |
| Getter voor een Unity-eigenschap (bijvoorbeeld `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Het script kan overal in de scène waarden uitlezen. |
| Setter voor een Unity-eigenschap (bijvoorbeeld `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Het script kan alleen de eigen content wijzigen. |
| Instantiemethode die de toestand wijzigt (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statische hulpfuncties (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Er is geen `this` waarvan de scope kan worden gecontroleerd. |
| Constructors voor werelden (bijvoorbeeld `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Alleen wereldscripts kunnen deze aanroepen. |
| Singleton-API’s (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Bij scope `NOT_AVAILABLE` vervalt de scopecontrole volledig. De meeste API-elementen zijn alleen beschikbaar in `CLIENT`. |

Net als in de WASM-sandbox mogen scripts overal in de scène gegevens uitlezen, maar alleen de eigen content wijzigen. Zo kan een avatarscript een raycast in de wereld uitvoeren, en kunnen scripts de positie van een andere speler opvragen of de spawnables doorlopen. Schrijven naar externe content is niet toegestaan.

Zoek bij een `ScriptRuntimeException` na een wrapperaanroep in de foutmelding welke as de aanroep blokkeert en raadpleeg de tabel.

| As in de foutmelding | Betekenis en oplossing |
| --- | --- |
| `environment context` | De aanroep is in de huidige omgeving niet toegestaan (`CLIENT` of `SERVER`). Dit onderscheid wordt pas relevant als er ooit een serverruntime beschikbaar komt. |
| `object context` | De API is uitsluitend beschikbaar in werelden, uitsluitend op avatars of uitsluitend op props. Verplaats de logica naar een script bij het juiste contenttype. |
| `owner context` | De lokale speler is geen eigenaar van de content. Controleer het eigenaarschap vóór de aanroep, bijvoorbeeld met `if IsWornByMe then ...` of `if IsSpawnedByMe then ...`. |
| `scope context` | Het script spreekt een object buiten het hoofdobject van de eigen content aan. Gebruik via `BoundObjects`, een onderliggende Transform of de CCK-editor een referentie die binnen de eigen hiërarchie valt, of gebruik een API die alleen leest. |

## Bron [#source]

In het spel ligt het model vast in `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` en de enums `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` en `CVRLuaScopeContext`. De toegangscontroles staan in `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Verwante onderwerpen [#related]

Het [bindingsoverzicht](./bindings) vermeldt per module alle typen met een wrapper. [Beveiliging](../security) bevat algemene richtlijnen voor makers. De WASM-runtime gebruikt een variant van hetzelfde model met drie assen, zonder onderscheid naar uitvoeringsomgeving. Zie [Rechten](/wasm/permissions) bij WASM.
