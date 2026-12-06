---
title: "Kontekst og tillatelser"
description: "BaseScriptedWrapper kontrollerer tilgangen langs fire akser (miljø × objekt × eier × tilgangsområde) ved lesing og skriving av egenskaper og ved metodekall."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

En generert metode i en Lua-innpakning kontrollerer tilgangen med `CheckIfCanAccess{Property,Method,Constructor}` før den bruker det innpakkede objektet. Langs hver av de fire aksene kombinerer kontrollen masken som kreves for kallet, med den gjeldende verdien i `CVRLuaContext` ved hjelp av bitvis OG.

Miljøkonteksten sier om den virtuelle maskinen kjører på klienten eller serveren, mens objektkonteksten angir om skriptet er knyttet til en avatar, en prop, en verden eller tillatelseslisten for hendelser. Eierkonteksten viser om den lokale spilleren bruker avataren eller satte ut proppen. Tilgangsområdet avhenger av om det innpakkede objektet tilhører skriptets eget innhold, eksternt innhold eller noe internt i motoren. Så snart resultatet på en av aksene er null, kaster innpakningen `ScriptRuntimeException` og oppgir i feilmeldingen hvilken akse som førte til at kallet ble avvist.

## De fire aksene i tilgangskontrollen [#the-four-axes]

De fire aksene bruker enum-typer med `[Flags]`, slik at én kontroll kan godta flere verdier samtidig.

### Miljøkontekst [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

En egen enum med miljøflagg angir hva skriptet har *lov* til å abonnere på, uavhengig av hvor det faktisk kjører i øyeblikket.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

I gjeldende spillbuild har alle reglene i `CVRLuaContextPolicy` verdiene `allowOnClient: true, allowOnServer: false`, slik at skriptene bare kjører på klienten. Serververdien gjør det mulig å legge til Lua-logikk som bare kjører på serveren, uten å gi ut innpakningene på nytt.

### Objektkontekst [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour` bestemmer objektkonteksten én gang, ut fra innholdet ved roten av hierarkiet når metoden oppretter `CVRLuaContext`.

| Innhold ved roten | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Verdensscene | `WORLD` |

Motoren setter bare `EVENT_WHITELIST` under kall via en reservert mekanisme for hendelser. Vanlige metoder i innpakningene bruker masken `ALL_BUT_EVENTS`, som utelater dette flagget.

### Eierkontekst [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Innhold | Eierverdi |
| --- | --- |
| Avatar | `LOCAL` akkurat når den lokale spilleren bruker avataren, etter samme vilkår som for den globale verdien `IsWornByMe`. |
| Prop | `LOCAL` akkurat når den lokale spilleren satte ut proppen, etter samme vilkår som for `IsSpawnedByMe`. |
| Verden | I praksis alltid `LOCAL`, siden den lokale spilleren alene styrer verdensskriptene. |

### Tilgangsområde [#scope-what-object-is-the-call-touching]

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

Når verten overfører et objekt til Lua, angir den tilgangsområdet på innpakningen. Lua-innpakningene implementerer `IScriptedWrapper`, der `ScopeContext` angir tilgangsområdet.

| Tilgangsområde | Betydning |
| --- | --- |
| `SELF` | Den vanligste verdien. En innpakket `GameObject`- eller `Component`-referanse har dette tilgangsområdet hvis objektet ligger under Transform-komponenten som markerer roten for skriptet. `gameObject`, `transform`, alt som nås via `BoundObjects` og alt innpakningen oppretter på vegne av skriptet, får alle `SELF` som utgangspunkt. |
| `EXTERNAL_CONTENT` | Referansen viser til noe utenfor skriptets eget innhold, som en annen spillers `Avatar`, en annen prop funnet via `SpawnableAPI.AllSpawnables` eller en Transform-komponent utenfor skriptets hierarki som et hjelpe-API for verdener returnerer. |
| `INTERNAL` | Reservert for innpakninger som motoren bruker internt. Skriptet skal ikke ha tilgang til dem. |
| `NONE` | Objektet tilhører en prefab-ressurs og finnes ikke som objekt i scenen. Bare verdensskript kan binde prefaber. |
| `NOT_AVAILABLE` | Spesialverdi for API-innpakninger med én felles instans, som `PlayerAPI` og `InstancesAPI`, der det ikke er relevant å angi et eget tilgangsområde. Når innpakningen har verdien `NOT_AVAILABLE`, *utelater* den sjekken av tilgangsområdet, slik koden nedenfor viser. |

## Tilgangskontrollen `CheckIfCanAccess` [#the-checkifcanaccess-gate]

De genererte innpakningene bruker én av tre hjelpemetoder i basisklassen for hvert kall.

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

`CheckIfCanAccessProperty` og `CheckIfCanAccessConstructor` følger samme mønster. Forskjellen er flagget `isSet` i kontrollen av egenskaper, som gjør at feilmeldingen kan oppgi `get` eller `set`.

Når `ScopeContext` er `NOT_AVAILABLE`, utelater innpakningen sjekken av tilgangsområdet. Kall til API-innpakninger med én felles instans, som `PlayerAPI` og `InstancesAPI`, er derfor uavhengige av tilgangsområdet.

## Kontekst og regler for kjøring [#context--policy]

`CVRLuaContext` inneholder tilstanden for hver enkelt virtuell maskin.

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

Objektkonteksten avgjør hvilken regel oppslaget for `Policy` gir, enten `CVRLuaContextPolicy.AVATAR`, `...PROP` eller `...WORLD`.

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

Alle tre reglene er like i dag og tillater bare kjøring på klienten. `CVRLuaContextTypeExtensions` kobler hver enum-verdi til riktig regel.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Hvis konteksten var `EVENT_WHITELIST`, ville oppslaget ha kastet et unntak, siden reglene bare gjelder de tre innholdstypene.

## Eksempler på tilgangskontroll [#worked-examples]

Eksemplene viser utdrag fra spillets innpakning for `Camera`, som heter `_LUAINSTANCE_ScriptedCamera`.

### Lesing av egenskapen `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

Kontrollen godtar alle miljø- og eierkontekster, og alle objektkontekster unntatt den som brukes for callbacks via tillatelseslisten for hendelser. Fordi tilgangsområdet som standard er `ANY`, kan skriptet lese `allowHDR` også når det nettopp har funnet et kamera i eksternt innhold via scenehierarkiet.

### Skriving til egenskapen `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

De tre første aksene har de samme verdiene som ved lesing, mens skriving krever tilgangsområdet `SELF`. Skriptet kan dermed lese HDR-flagget på alle kameraer, men for å *endre* det må kameraet ligge under rotobjektet til skriptets eget innhold.

Mønsteret med lesetilgang på tvers av tilgangsområder og skrivetilgang bare til `SELF` går igjen i hele `UnityEngine`-modulen.

### RenderTexture-håndtak fra `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

For enkelte egenskaper kontrollerer innpakningen tilgangsområdet også ved lesing. Lesing av `activeTexture` gir et håndtak til teksturen som er i bruk, så innpakningen krever `SELF`. Tilgangsområdet til det nye `_LUAINSTANCE_ScriptedRenderTexture`-objektet kommer fra `Context`.

## Skripttilgang etter kontekst [#how-a-script-is-narrowed-in-each-context]

| Skriptets tilknytning | `objContext` | Vanlig verdi for `ownerContext` | Merknader |
| --- | --- | --- | --- |
| Avataren den lokale spilleren bruker | `AVATAR` | `LOCAL` | `IsWornByMe == true`, og `PlayerAPI.LocalPlayer` viser til spilleren som bruker avataren. Innpakningene for visemer og AAS tillater skriving bare til `SELF`. |
| En annen spillers avatar | `AVATAR` | `OTHER` | `IsWornByMe == false`. Eierkontrollen avviser skrivetilgang til den lokale spillerens API, for eksempel kall til `SetFlight`. |
| En prop den lokale spilleren satte ut | `PROP` | `LOCAL` | Med `IsSpawnedByMe == true` kan skriptet endre proppens egne Transform-komponenter og materialer (tilgangsområde `SELF`). Det kan ikke flytte andre spilleres propper. |
| En prop en annen spiller satte ut | `PROP` | `OTHER` | Skriptet kan lese proppens tilstand, mens eierkontrollen avviser skriving til den skriptstyrte tilstanden. |
| Rotobjektet i en verden | `WORLD` | `LOCAL` | Verdien er alltid `LOCAL` for den lokale spilleren, og denne konteksten gir mest tilgang av de fem. |

Når verten oppretter den virtuelle maskinen, setter den alle disse verdiene i `CVRLuaContext` og lar dem stå uendret. Ved avatarbytte starter hele den virtuelle maskinen på nytt.

## Feilmeldinger ved avvist tilgang [#failure-mode]

`ScriptRuntimeException` er et vanlig MoonSharp-unntak som C#-innpakningen kaster, og som Lua mottar som en kjøretidsfeil. Siden CVR-skript mangler funksjonene for feilhåndtering (`pcall`, `xpcall`, `error`), kan de ikke fange unntaket. Sjekk derfor konteksten før kallet med `IsWornByMe`, `IsSpawnedByMe` eller `RunningIn*`. Spillet logger feilen sammen med skriptets stakkspor.

Feilmeldingen oppgir hvilken akse som førte til at kallet ble avvist, slik eksemplene nedenfor viser.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Rett før innpakningen kaster unntaket, kjører den `Debug.Log(Context)`, slik at de fullstendige kontekstverdiene også kommer med i spilloggen.

## Vanlige tilgangsmønstre [#rules-of-thumb]

Disse mønstrene dekker omtrent 95 % av bindingene, med rom for strengere regler i enkelte innpakninger.

| Type kall | Vanlig miljø × objekt × eier × tilgangsområde |
| --- | --- |
| Lesing av en egenskap på en verdi fra Unity (for eksempel `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` gir lesetilgang til alle objekter i scenen. |
| Skriving til en egenskap på en verdi fra Unity (for eksempel `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` gir skrivetilgang bare til skriptets eget innhold. |
| Instansmetode som endrer tilstand (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statiske hjelpefunksjoner (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Kallet har ingen `this`-referanse som innpakningen kan sjekke tilgangsområdet på. |
| Konstruktører for verdensskript (for eksempel `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` tillater kall bare fra verdensskript. |
| API-er med én felles instans (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Med `NOT_AVAILABLE` utelater innpakningen sjekken av tilgangsområdet helt. De fleste medlemmene er bare tilgjengelige i `CLIENT`. |

Som i WASM-sandkassen er lesetilgangen vid og skrivetilgangen begrenset. Skriptet kan lese fra hele scenen, for eksempel gjøre en raycast mot verdenen fra en avatar, hente posisjonen til en annen spiller eller liste opp propper. Skrivetilgangen gjelder bare skriptets eget innhold.

Hvis et kall til en innpakning gir `ScriptRuntimeException`, slå opp aksen fra feilmeldingen i tabellen.

| Akse i feilmeldingen | Betydning og løsning |
| --- | --- |
| `environment context` | Kallet er ikke tillatt i gjeldende miljø, enten `CLIENT` eller `SERVER`. Det får bare betydning hvis spillet får et kjøremiljø på serveren. |
| `object context` | API-et er bare tilgjengelig for verdener, avatarer eller propper, avhengig av kallet. Flytt logikken til et skript som er knyttet til den innholdstypen API-et krever. |
| `owner context` | Den lokale spilleren eier ikke innholdet. Sjekk eierskapet før kallet, for eksempel med `if IsWornByMe then ...` eller `if IsSpawnedByMe then ...`. |
| `scope context` | Kallet gjaldt et objekt utenfor skriptets eget innhold. Legg referansen under rotobjektet til skriptets eget innhold via `BoundObjects`, en underordnet Transform-komponent eller CCK-editoren, eller bruk et skrivebeskyttet API. |

## Kilde [#source]

Spillet definerer modellen i `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` og enum-typene `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` og `CVRLuaScopeContext`. `BaseScriptedWrapper` utfører kontrollene med `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod` og `CheckIfCanAccessProperty`.

## Relaterte sider [#related]

[Bindingsoversikten](./bindings) viser alle innpakkede typer, sortert etter modul, og siden om [sikkerhet](../security) gir overordnede råd til innholdsskapere. På siden [Tillatelser](/wasm/permissions) finner du varianten WASM bruker, med tre akser og uten en egen akse for miljø.
