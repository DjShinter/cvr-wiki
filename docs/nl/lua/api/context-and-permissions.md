---
title: "Context en rechten"
description: "BaseScriptedWrapper controleert op vier assen (omgeving, object, eigenaar en scope) of je een eigenschap mag lezen of schrijven of een methode mag aanroepen."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Elke gegenereerde Lua-wrappermethode voert `CheckIfCanAccess{Property,Method,Constructor}` uit voordat die het object in de wrapper gebruikt. De controle voert voor elk van de vier assen een bitsgewijze EN-bewerking uit op het vereiste masker en de actuele `CVRLuaContext`. De omgeving geeft aan of de VM op de client of server draait. Het object geeft aan of het script op een avatar of prop, in een wereld of op de toelatingslijst voor gebeurtenissen staat. De eigenaar geeft aan of de lokale speler de avatar draagt of de prop heeft gespawnd. De scope geeft aan of het object in de wrapper bij de eigen content van het script hoort, bij externe content hoort of intern is. Als de bewerking op een van de assen nul oplevert, werpt de wrapper een `ScriptRuntimeException` op met de naam van die as. Zo zie je bij een toegangsfout welke regel de aanroep blokkeert.

## De vier assen

Het zijn alle vier `[Flags]`-enums. Eén controle kan dus meerdere waarden tegelijk toestaan.

### Omgeving (waar draait de VM?)

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Daarnaast is er een enum voor omgevingsvlaggen. Die bepaalt op welke gebeurtenissen het script zich *mag* abonneren. De omgevingscontext geeft aan waar het script op dat moment draait.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

In de huidige build van het spel staat elke `CVRLuaContextPolicy` op `allowOnClient: true, allowOnServer: false`. Scripts draaien dus alleen op de client. Dankzij deze as kun je later Lua-logica toevoegen die alleen op de server draait, zonder de wrappers opnieuw uit te brengen.

### Object (in welk type content staat het script?)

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

De objectcontext wordt één keer ingesteld. Dat gebeurt wanneer `LuaScriptFactory.ForLuaBehaviour` bij het maken van de `CVRLuaContext` kijkt bij welke content het hoofdobject hoort.

| Content van het hoofdobject | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Wereldscène | `WORLD` |

De engine stelt `EVENT_WHITELIST` alleen in tijdens een aanroep via een gereserveerd pad voor gebeurtenissen. Gewone wrappermethoden gebruiken het masker `ALL_BUT_EVENTS`, dat die waarde uitsluit.

### Eigenaar (heeft de lokale speler zeggenschap over de content?)

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Content | Eigenaarswaarde |
| --- | --- |
| Avatar | Alleen `LOCAL` als de lokale speler de avatar draagt. Dit komt overeen met de globale variabele `IsWornByMe`. |
| Prop | Alleen `LOCAL` als de lokale speler de prop heeft gespawnd. Dit komt overeen met `IsSpawnedByMe`. |
| Wereld | In de praktijk altijd `LOCAL`, omdat alleen de lokale speler zeggenschap heeft over wereldscripts. |

### Scope (op welk object werkt de aanroep?)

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

De host geeft de wrapper een scope mee wanneer die een object doorgeeft aan Lua. De Lua-wrappers implementeren `IScriptedWrapper`, dat een `ScopeContext` bevat.

| Scope | Betekenis |
| --- | --- |
| `SELF` | Het `GameObject` of de `Component` in de wrapper is een afstammeling van de hoofdtransform van het script. Dit komt het vaakst voor. `gameObject`, `transform`, alles wat je via `BoundObjects` bereikt en alles wat de wrapper voor het script aanmaakt, begint met `SELF`. |
| `EXTERNAL_CONTENT` | De referentie in de wrapper komt van buiten de hiërarchie van het script. Denk aan de `Avatar` van een andere speler, een andere prop die je via `SpawnableAPI.AllSpawnables` vindt of een hulpfunctie van de wereld-API die een externe Transform teruggeeft. |
| `INTERNAL` | Gereserveerd voor interne wrappers van de engine waartoe het script geen toegang hoort te hebben. |
| `NONE` | Het object maakt deel uit van een prefabasset en staat buiten de scène. Alleen wereldscripts kunnen prefabs koppelen. |
| `NOT_AVAILABLE` | Speciale waarde voor singleton-wrappers van API's (zoals `PlayerAPI` en `InstancesAPI`) waarvoor een eigen scope geen betekenis heeft. Bij `NOT_AVAILABLE` slaat de toegangscontrole de scope *over*, zoals je hieronder in de code ziet. |

## De toegangscontrole met `CheckIfCanAccess`

Elke gegenereerde wrapper roept een van de drie hulpfuncties uit zijn basisklasse aan.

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

De twee andere methoden, `CheckIfCanAccessProperty` en `CheckIfCanAccessConstructor`, werken op dezelfde manier. De methode voor eigenschappen heeft daarnaast een vlag `isSet`, zodat je in de foutmelding `get` of `set` ziet.

Als `ScopeContext` gelijk is aan `NOT_AVAILABLE`, slaat de controle de scope over. Daarom kun je singleton-wrappers zoals `PlayerAPI` en `InstancesAPI` ongeacht de scope aanroepen.

## Context en beleid

De toestand van elke VM staat in `CVRLuaContext`.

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

`Policy` gebruikt afhankelijk van het contenttype `CVRLuaContextPolicy.AVATAR`, `...PROP` of `...WORLD`.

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

Momenteel zijn die drie beleidsregels gelijk en staan ze alleen uitvoering op de client toe. `CVRLuaContextTypeExtensions` koppelt de enumwaarden aan die regels.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Met een context van `EVENT_WHITELIST` geeft de switch een fout, omdat het beleid alleen voor de drie contenttypen geldt.

## Uitgewerkte voorbeelden

Deze voorbeelden komen uit de wrapper voor `Camera` in het spel (`_LUAINSTANCE_ScriptedCamera`).

### Een eigenschap lezen met `Camera.allowHDR` (get)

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

Deze controle staat elke VM, elk contenttype (behalve tijdens een callback via de toelatingslijst voor gebeurtenissen) en elke eigenaar toe. De standaardscope is `ANY`. Je kunt dus ook `allowHDR` uitlezen op een camera in externe content die je via de scènehiërarchie hebt gevonden.

### Een eigenschap schrijven met `Camera.allowHDR` (set)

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

Voor de eerste drie assen gelden dezelfde regels. Hier moet de scope `SELF` zijn. Je kunt de HDR-vlag van elke camera lezen. Om die vlag te *wijzigen*, moet de camera binnen je eigen content staan.

Dit patroon zie je in de hele module `UnityEngine`. Lezen kan overal, schrijven kan alleen binnen `SELF`.

### Een RenderTexture-handle lezen met `Camera.activeTexture`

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

Voor sommige getters geldt ook een scopecontrole. Als je `activeTexture` uitleest, krijg je een handle naar het actieve object. Daarom beperkt de wrapper de toegang tot `SELF`. De nieuwe `_LUAINSTANCE_ScriptedRenderTexture` neemt de scope over van `Context`.

## Welke beperkingen gelden per context?

| Het script zit op | `objContext` | Gebruikelijke `ownerContext` | Toelichting |
| --- | --- | --- | --- |
| De avatar die je draagt | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` verwijst naar jou. De wrappers voor visemen en AAS staan schrijven alleen toe binnen `SELF`. |
| De avatar van een andere speler | `AVATAR` | `OTHER` | `IsWornByMe == false`. Aanroepen die iets wijzigen via je eigen speler-API (`SetFlight` en vergelijkbare methoden) komen niet door de eigenaarscontrole. |
| Een prop die je hebt gespawnd | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Je kunt de Transforms en materialen van de prop wijzigen (scope `SELF`). Props van andere spelers kun je niet verplaatsen. |
| Een prop die iemand anders heeft gespawnd | `PROP` | `OTHER` | Je kunt waarden lezen. Aanroepen die de scripttoestand van de prop wijzigen, komen niet door de eigenaarscontrole. |
| Het hoofdobject van een wereld | `WORLD` | `LOCAL` | Altijd `LOCAL` voor de lokale speler. Deze context biedt van de vijf de meeste toegang. |

De host vult al deze waarden in `CVRLuaContext` in bij het aanmaken van de VM. Daarna blijven ze gelijk. Als je van avatar wisselt, start de VM helemaal opnieuw.

## Toegangsfouten

`ScriptRuntimeException` is een gewone uitzondering van MoonSharp. De C#-wrapper werpt die op en in Lua krijg je een runtimefout. CVR-scripts hebben geen functies voor foutafhandeling (`pcall`, `xpcall`, `error`), dus je kunt de uitzondering niet opvangen. Controleer vooraf de context met `IsWornByMe`, `IsSpawnedByMe` of `RunningIn*`. De fout komt samen met de stacktrace van het script in het logbestand.

De foutmelding noemt de as waarop de controle mislukte. Zo zien die meldingen eruit.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Vlak voordat de wrapper de uitzondering opwerpt, voert die `Debug.Log(Context)` uit. De volledige context komt daardoor ook in het logbestand van de speler terecht.

## Vuistregels

Deze patronen gelden voor ongeveer 95 procent van de bindings. Afzonderlijke wrappers kunnen strengere regels toepassen.

| Soort aanroep | Gebruikelijke combinatie van omgeving × object × eigenaar × scope |
| --- | --- |
| Getter voor een Unity-eigenschap (bijvoorbeeld `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Lezen kan overal in de scène. |
| Setter voor een Unity-eigenschap (bijvoorbeeld `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Je kunt alleen je eigen content wijzigen. |
| Instantiemethode die de toestand wijzigt (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statische hulpfuncties (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Er is geen `this` waarop je de scope kunt controleren. |
| Constructors voor werelden (bijvoorbeeld `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Alleen aan te roepen vanuit een wereldscript. |
| Singleton-API's (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | De scope is `NOT_AVAILABLE`, dus de scopecontrole vervalt. De meeste leden zijn alleen beschikbaar in `CLIENT`. |

Net als in de WASM-sandbox kun je overal in de scène gegevens uitlezen en alleen je eigen content wijzigen. Je kunt bijvoorbeeld vanuit een avatar een raycast in de wereld uitvoeren, de positie van een andere speler opvragen of de spawnables doorlopen. Schrijven naar externe content is niet toegestaan.

Mislukt een aanroep van een wrapper met `ScriptRuntimeException`, zoek dan in de foutmelding welke as wordt genoemd en kijk hieronder wat je kunt doen.

| As in de foutmelding | Betekenis en oplossing |
| --- | --- |
| `environment context` | De aanroep is in de huidige omgeving (`CLIENT` of `SERVER`) niet toegestaan. Dit speelt pas als er ooit een serverruntime uitkomt. |
| `object context` | De API is alleen beschikbaar voor werelden, avatars of props. Verplaats de logica naar een script in het juiste contenttype. |
| `owner context` | Je bent geen eigenaar van deze content. Controleer het eigenaarschap vóór de aanroep, bijvoorbeeld met `if IsWornByMe then ...` of `if IsSpawnedByMe then ...`. |
| `scope context` | Je probeert een object buiten je eigen content te gebruiken. Zorg dat de referentie binnen je eigen hiërarchie valt via `BoundObjects`, een onderliggende Transform of de CCK-editor. Je kunt ook een alleen-lezen API gebruiken. |

## Bron

Het spel definieert dit model in `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` en de enums `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` en `CVRLuaScopeContext`. De controles zelf staan in `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Zie ook

In het [bindingsoverzicht](./bindings) vind je per module alle typen met een wrapper. Onder [Beveiliging](../security) vind je algemene richtlijnen voor makers. De WASM-runtime gebruikt hetzelfde model met drie assen. De omgevingsas ontbreekt daar. Zie [Rechten](/wasm/permissions) bij WASM.
