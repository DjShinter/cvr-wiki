---
title: "Kontekst og tillatelser"
description: "BaseScriptedWrapper kontrollerer fire akser (miljø × objekt × eier × tilgangsområde) hver gang du leser eller skriver en egenskap eller kaller en metode."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Hver genererte Lua-innpakningsmetode kjører `CheckIfCanAccess{Property,Method,Constructor}` før den bruker det innpakkede objektet. For hver av de fire aksene utfører kontrollen en bitvis OG-operasjon mellom masken som kreves for kallet, og den gjeldende verdien i `CVRLuaContext`. Miljøet angir om den virtuelle maskinen kjører på klienten eller serveren. Objektaksen angir om skriptet er knyttet til en avatar, en rekvisitt, en verden eller tillatelseslista for hendelser. Eieraksen angir om den lokale spilleren har på seg avataren eller satte ut rekvisitten. Tilgangsområdet angir om det innpakkede objektet tilhører skriptets eget innhold, eksternt innhold eller noe internt i motoren. Hvis resultatet blir null for en av aksene, kaster innpakningen `ScriptRuntimeException`. Feilmeldingen forteller deg hvilken akse som stoppet kallet.

## De fire aksene

Alle fire er enum-typer med `[Flags]`, så én kontroll kan tillate flere verdier samtidig.

### Miljøet den virtuelle maskinen kjører i

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Det finnes også en tilsvarende enum-type med miljøflagg. Den styrer hva skriptet har *lov* til å abonnere på, uavhengig av hva skriptet gjør i øyeblikket.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

I gjeldende spillbygg har alle `CVRLuaContextPolicy` verdiene `allowOnClient: true, allowOnServer: false`, så skript kjører bare på klienten. Miljøaksen gjør det mulig å legge til Lua-logikk som bare kjører på serveren, uten å levere innpakningene på nytt.

### Innholdet skriptet kjører i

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

Objektkonteksten settes én gang. Det skjer når `LuaScriptFactory.ForLuaBehaviour` undersøker rotinnholdet for å opprette `CVRLuaContext`.

| Rotinnhold | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Verdensscene | `WORLD` |

Motoren setter bare `EVENT_WHITELIST` mens den håndterer et kall via en reservert hendelsesbane. Vanlige innpakningsmetoder bruker masken `ALL_BUT_EVENTS`, som utelater dette flagget.

### Eieren som kontrollerer innholdet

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
| Avatar | `LOCAL` bare hvis den lokale spilleren har på seg avataren. Samsvarer med den globale verdien `IsWornByMe`. |
| Rekvisitt | `LOCAL` bare hvis den lokale spilleren satte den ut. Samsvarer med `IsSpawnedByMe`. |
| Verden | I praksis alltid `LOCAL`, fordi det bare er den lokale spilleren som bestemmer over verdensskript. |

### Tilgangsområdet til objektet kallet bruker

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

Verten setter tilgangsområdet på innpakningen når den overfører objektet til Lua. Lua-innpakningene implementerer `IScriptedWrapper`, som har en `ScopeContext`.

| Tilgangsområde | Betydning |
| --- | --- |
| `SELF` | Det innpakkede `GameObject`- eller `Component`-objektet ligger under skriptets rottransform i hierarkiet. Dette er det vanligste tilfellet. Både `gameObject`, `transform`, alt du når via `BoundObjects` og alt innpakningen oppretter på vegne av skriptet, starter med `SELF`. |
| `EXTERNAL_CONTENT` | Den innpakkede referansen kommer fra utenfor skriptets rot. Det kan for eksempel være en annen spillers `Avatar`, en annen rekvisitt du fant via `SpawnableAPI.AllSpawnables` eller en transform utenfor rota som et hjelpe-API for verdener returnerer. |
| `INTERNAL` | Reservert for innpakninger som motoren bruker internt, og som skriptet ikke skal bruke. |
| `NONE` | Objektet er del av en prefab-ressurs og ligger utenfor scenen. Bare verdensskript kan binde prefaber. |
| `NOT_AVAILABLE` | Spesialverdi for API-innpakninger med én felles instans (`PlayerAPI`, `InstancesAPI` og lignende), der et eget tilgangsområde ikke gir mening. Med `NOT_AVAILABLE` *hopper kontrollen over* tilgangsområdet, slik koden nedenfor viser. |

## Tilgangskontrollen `CheckIfCanAccess`

Hver genererte innpakning kaller én av tre hjelpemetoder fra basisklassen.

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

De to andre metodene, `CheckIfCanAccessProperty` og `CheckIfCanAccessConstructor`, fungerer på samme måte. Den eneste forskjellen er at egenskapsvarianten har flagget `isSet`, slik at feilmeldingen kan angi `get` eller `set`.

Tilgangsområdet sjekkes ikke når `ScopeContext` er `NOT_AVAILABLE`. Du kan derfor kalle API-innpakninger med én felles instans, som `PlayerAPI` og `InstancesAPI`, uansett tilgangsområde.

## Kontekst og tilgangsregler

Tilstanden til hver virtuelle maskin ligger i `CVRLuaContext`.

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

Oppslaget for `Policy` gir `CVRLuaContextPolicy.AVATAR`, `...PROP` eller `...WORLD`.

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

I dag har alle tre samme regler og tillater bare kjøring på klienten. Koblingen mellom enum-verdiene og reglene ligger i `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

En kontekst med `EVENT_WHITELIST` ville utløst et unntak i oppslaget, siden reglene bare gjelder de tre innholdstypene.

## Eksempler på tilgangskontroll

Alle eksemplene kommer fra spillets innpakning for `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Lese egenskapen `Camera.allowHDR` (get)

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

Kallet er tillatt for alle virtuelle maskiner, innholdstyper og eiere, unntatt under et tilbakekall via tillatelseslista for hendelser. Tilgangsområdet er `ANY` som standard. Du kan derfor lese `allowHDR` også på et kamera i eksternt innhold som du nettopp fant gjennom scenehierarkiet.

### Skrive til egenskapen `Camera.allowHDR` (set)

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

De tre første aksene har samme verdier, mens tilgangsområdet nå må være `SELF`. Du kan lese HDR-flagget på alle kameraer. Skal du *endre* flagget, må kameraet ligge under rota til ditt eget innhold.

Mønsteret med lesetilgang på tvers av tilgangsområdene og skrivetilgang bare til `SELF` går igjen i hele `UnityEngine`-modulen.

### Lese et RenderTexture-håndtak med `Camera.activeTexture`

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

Noen egenskaper har også områdebegrensninger ved lesing. Når du leser `activeTexture`, får du et håndtak til den aktive teksturen, så innpakningen krever `SELF`. Det nye `_LUAINSTANCE_ScriptedRenderTexture`-objektet arver tilgangsområdet fra `Context`.

## Hvordan konteksten begrenser skriptet

| Skriptet er knyttet til … | `objContext` | Vanlig verdi for `ownerContext` | Merknader |
| --- | --- | --- | --- |
| Avataren du har på deg | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` viser til deg. Innpakningene for visemer og AAS tillater bare skriving til `SELF`. |
| En annen spillers avatar | `AVATAR` | `OTHER` | `IsWornByMe == false`. Kall som endrer din egen spillertilstand (`SetFlight` og lignende), blir stoppet av eierkontrollen. |
| En rekvisitt du satte ut | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Du kan endre rekvisittens egne transformer og materialer (tilgangsområde `SELF`). Andre spilleres rekvisitter kan du ikke flytte på. |
| En rekvisitt en annen spiller satte ut | `PROP` | `OTHER` | Du kan lese tilstanden. Eierkontrollen stopper skriving til rekvisittens skriptstyrte tilstand. |
| Rota i en verden | `WORLD` | `LOCAL` | Alltid `LOCAL` for den lokale spilleren. Denne konteksten gir mest tilgang av de fem. |

Verten setter alle disse verdiene i `CVRLuaContext` når den oppretter den virtuelle maskinen. Verdiene ligger fast etterpå. Når du bytter avatar, starter hele den virtuelle maskinen på nytt.

## Når et kall blir avvist

`ScriptRuntimeException` er et vanlig MoonSharp-unntak. C#-innpakningen kaster det, og Lua får det som en kjøretidsfeil. CVR-skript har ikke tilgang til funksjonene for feilhåndtering (`pcall`, `xpcall`, `error`), så du kan ikke fange unntaket. Sjekk konteksten på forhånd med `IsWornByMe`, `IsSpawnedByMe` eller `RunningIn*`. Feilen logges sammen med skriptets stakkspor.

Feilmeldingen angir aksen som stoppet kallet, som i eksemplet under.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Rett før unntaket kastes, kjøres `Debug.Log(Context)`. Dermed havner alle kontekstverdiene også i spillerloggen.

## Tommelfingerregler

Disse mønstrene dekker omtrent 95 % av bindingene. Enkelte innpakninger kan ha strengere regler.

| Type kall | Vanlig miljø × objekt × eier × tilgangsområde |
| --- | --- |
| Lesing av en egenskap på en Unity-verdi (for eksempel `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Du kan lese fra alle objekter i scenen. |
| Skriving til en egenskap på en Unity-verdi (for eksempel `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Du kan bare endre ditt eget innhold. |
| Instansmetode som endrer tilstand (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statiske hjelpefunksjoner (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Det finnes ingen `this` å sjekke tilgangsområdet for. |
| Konstruktører for verdener (for eksempel `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Kan bare kalles fra et verdensskript. |
| API-er med én felles instans (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Tilgangsområdet er `NOT_AVAILABLE`, så områdekontrollen hoppes over. De fleste medlemmene er bare tilgjengelige i `CLIENT`. |

Samme prinsipp gjelder i WASM-sandkassa. Du kan undersøke hele scenen, men bare endre ditt eget innhold. Fra en avatar kan du for eksempel gjøre et strålekast mot verdenen, hente en annen spillers posisjon eller liste opp objekter som kan settes ut.

Når et kall til en innpakning gir `ScriptRuntimeException`, finner du aksen i feilmeldingen og slår den opp her.

| Akse i feilmeldingen | Betydning og løsning |
| --- | --- |
| `environment context` | Kallet er ikke tillatt i gjeldende miljø, `CLIENT` eller `SERVER`. Dette får bare betydning hvis det kommer et kjøremiljø på serveren. |
| `object context` | API-et er begrenset til én innholdstype, altså verden, avatar eller rekvisitt. Flytt logikken til et skript som kjører på riktig innholdstype. |
| `owner context` | Du eier ikke innholdet. Sjekk eierskapet før du kaller metoden, for eksempel med `if IsWornByMe then ...` eller `if IsSpawnedByMe then ...`. |
| `scope context` | Du brukte et objekt utenfor rota til ditt eget innhold. Legg referansen innenfor rota (via `BoundObjects`, en underordnet transform eller CCK-editoren), eller bruk et skrivebeskyttet API. |

## Kilde

Modellen er definert i spillets `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` og enum-typene `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` og `CVRLuaScopeContext`. Selve kontrollene ligger i `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Se også

[Bindingsoversikten](./bindings) lister opp alle de innpakkede typene etter modul. På siden om [sikkerhet](../security) finner du generelle råd for innholdsskapere. Kjøremiljøet for WASM bruker en variant av samme modell med tre akser, der miljøaksen er utelatt. Se [Tillatelser](/wasm/permissions) for WASM.
