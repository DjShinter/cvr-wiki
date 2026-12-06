---
title: "Konteksti ja käyttöoikeudet"
description: "BaseScriptedWrapper tarkistaa ajoympäristön, sisältötyypin, omistajuuden ja käyttöalueen aina, kun skripti lukee tai asettaa ominaisuuden tai kutsuu metodia."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Jokainen Lua-kääreen automaattisesti luotu metodi tarkistaa käyttöoikeuden kutsulla `CheckIfCanAccess{Property,Method,Constructor}` ennen kohdeobjektin käsittelyä. Tarkistus yhdistää kutsun vaatiman bittimaskin ja `CVRLuaContext`-kontekstin senhetkisen arvon bittikohtaisella JA-operaatiolla kullekin neljästä tekijästä.

Ajoympäristö kertoo, toimiiko virtuaalikone peliasiakkaassa vai palvelimella, ja sisältötyyppi kertoo, kuuluuko skripti avatariin, propiin tai maailmaan vai onko kyse varatusta tapahtumakutsusta. Omistajuus ilmaisee, onko paikallinen pelaaja avatarin käyttäjä tai propin maailmaan tuonut pelaaja. Käyttöalue puolestaan kertoo, kuuluuko kääreen kohde skriptin omaan sisältöön, ulkoiseen sisältöön vai pelimoottorin sisäiseen toteutukseen.

Jos jonkin tekijän tulos on nolla, kääre heittää `ScriptRuntimeException`-poikkeuksen, jonka viestistä ilmenee, mikä tarkistus esti kutsun.

## Käyttöoikeustarkistuksen neljä tekijää [#the-four-axes]

Kunkin tekijän arvot määritellään `[Flags]`-luettelotyypillä, joten tarkistus voi sallia useita arvoja kerralla.

### Ajoympäristö [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Ajoympäristön rinnalla on erillinen ajoympäristölippujen luettelotyyppi. Liput kertovat, missä ympäristöissä skripti *saa* tilata tapahtumia, kun taas varsinainen ajoympäristö kertoo, missä skripti parhaillaan toimii.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Nykyisessä buildissa jokaisella `CVRLuaContextPolicy`-käytännöllä on asetukset `allowOnClient: true, allowOnServer: false`, joten skriptit toimivat vain peliasiakkaassa. Palvelinvaihtoehto mahdollistaa myöhemmin Lua-logiikan lisäämisen pelkästään palvelimelle ilman, että kääreitä tarvitsee julkaista uudelleen.

### Sisältötyyppi [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour` määrittää sisältötyypin kerran sisällön juuriobjektin perusteella, kun se luo `CVRLuaContext`-kontekstin.

| Sisällön juurityyppi | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Maailman skene | `WORLD` |

Pelimoottori käyttää arvoa `EVENT_WHITELIST` vain varatun tapahtumakutsun ajan. Tavallisten kääremetodien maski `ALL_BUT_EVENTS` sulkee arvon pois.

### Omistajuus [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Sisältö | Omistajuus |
| --- | --- |
| Avatar | `LOCAL` täsmälleen silloin, kun paikallinen pelaaja käyttää avataria. Arvo vastaa globaalia muuttujaa `IsWornByMe`. |
| Prop | `LOCAL` täsmälleen silloin, kun paikallinen pelaaja on tuonut propin maailmaan. Arvo vastaa muuttujaa `IsSpawnedByMe`. |
| Maailma | Käytännössä aina `LOCAL`, sillä maailmaskriptien toiminnasta päättää vain paikallinen pelaaja. |

### Käyttöalue [#scope-what-object-is-the-call-touching]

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

Kun isäntä välittää objektin Luaan, se asettaa käyttöalueen objektin kääreelle. Lua-kääreet toteuttavat `IScriptedWrapper`-rajapinnan, johon kuuluu käyttöalueen ilmaiseva `ScopeContext`.

| Käyttöalue | Merkitys |
| --- | --- |
| `SELF` | Kääreen kohteena oleva `GameObject` tai `Component` on hierarkiassa skriptin juuriobjektin Transform-komponentin alla. Tämä on tavallisin tapaus, sillä `gameObject`, `transform`, kaikki `BoundObjects`-taulun kautta käytettävät objektit sekä kääreen skriptille luomat objektit saavat aluksi käyttöalueen `SELF`. |
| `EXTERNAL_CONTENT` | Kääreen viite osoittaa skriptin juuriobjektin ulkopuolelle. Kohde voi olla esimerkiksi toisen pelaajan `Avatar`, `SpawnableAPI.AllSpawnables`-kokoelmasta löytynyt toinen prop tai maailman apurajapinnan palauttama Transform, joka kuuluu ulkoiseen sisältöön. |
| `INTERNAL` | Varattu pelimoottorin sisäisille kääreille, joita skripti ei saa käsitellä lainkaan. |
| `NONE` | Objekti kuuluu prefab-resurssiin eikä ole skenen objekti. Prefabeja voi sitoa vain maailmaskripteihin. |
| `NOT_AVAILABLE` | Erikoisarvo yhden instanssin rajapintakääreille, kuten `PlayerAPI` ja `InstancesAPI`, joilla ei ole omaa käyttöaluetta. Kun kääreellä on arvo `NOT_AVAILABLE`, käyttöaluetarkistus *ohitetaan* alla olevan koodin mukaisesti. |

## `CheckIfCanAccess`-tarkistus [#the-checkifcanaccess-gate]

Jokainen automaattisesti luotu kääre kutsuu yhtä kantaluokkansa kolmesta apumetodista.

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

Myös `CheckIfCanAccessProperty` ja `CheckIfCanAccessConstructor` toimivat samoin. Ainoa ero on, että ominaisuustarkistus saa lisäksi `isSet`-lipun, jonka perusteella virheilmoitus kertoo, oliko kyseessä `get` vai `set`.

Kun `ScopeContext` on `NOT_AVAILABLE`, tarkistus ohittaa käyttöalueen. Siksi yhden instanssin rajapintakääreiden, kuten `PlayerAPI` ja `InstancesAPI`, jäseniä voi kutsua käyttöalueesta riippumatta.

## Konteksti ja käyttöoikeuskäytäntö [#context--policy]

`CVRLuaContext` sisältää kunkin virtuaalikoneen oman tilan.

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

`Policy` palauttaa sisältötyypin mukaisen käytännön, joka on jokin arvoista `CVRLuaContextPolicy.AVATAR`, `...PROP` ja `...WORLD`.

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

Kaikki kolme käytäntöä ovat nykyisin samanlaiset ja sallivat skriptien suorittamisen vain peliasiakkaassa. `CVRLuaContextTypeExtensions` valitsee käytännön luettelotyypin arvon perusteella.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Valinta aiheuttaisi poikkeuksen arvolla `EVENT_WHITELIST`, koska käyttöoikeuskäytäntö on määritetty vain kolmelle varsinaiselle sisältötyypille.

## Esimerkkejä käyttöoikeustarkistuksista [#worked-examples]

Esimerkit ovat pelin `Camera`-kääreestä (`_LUAINSTANCE_ScriptedCamera`).

### Ominaisuuden lukeminen (`Camera.allowHDR`, get) [#read-a-property-cameraallowhdr-get]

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

Ominaisuuden voi lukea virtuaalikoneesta, sisältötyypistä ja omistajasta riippumatta, paitsi sallittujen tapahtumien luettelon kautta välitetyn takaisinkutsun aikana. Käyttöalueen oletusarvo on `ANY`, joten skripti voi lukea `allowHDR`-ominaisuuden myös skenen hierarkiasta löytämästään ulkoisen sisällön kamerasta.

### Ominaisuuden asettaminen (`Camera.allowHDR`, set) [#write-a-property-cameraallowhdr-set]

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

Kolme ensimmäistä tarkistusta ovat samat kuin luettaessa, mutta käyttöalueen on oltava `SELF`. Skripti voi siis lukea HDR-asetuksen minkä tahansa kameran tiedoista, mutta muuttaa sitä vain kamerassa, joka on skriptin oman sisällön juuriobjektin alla.

Lukeminen onnistuu käyttöalueesta riippumatta, mutta kirjoittaminen edellyttää käyttöaluetta `SELF`. Sama käytäntö toistuu koko `UnityEngine`-moduulissa.

### RenderTexture-kahvan lukeminen (`Camera.activeTexture`) [#read-a-rendertexture-handle-cameraactivetexture]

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

Käyttöalue rajaa myös joidenkin ominaisuuksien lukemista. `activeTexture` palauttaa kahvan käytössä olevaan renderöintitekstuuriin, joten kääre sallii lukemisen vain käyttöalueella `SELF`. Uusi `_LUAINSTANCE_ScriptedRenderTexture` perii käyttöalueensa `Context`-kontekstista.

## Skriptin rajoitukset eri konteksteissa [#how-a-script-is-narrowed-in-each-context]

| Skriptin sijainti | `objContext` | Tyypillinen `ownerContext` | Huomioita |
| --- | --- | --- | --- |
| Paikallisen pelaajan käytössä oleva avatar | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` viittaa paikalliseen pelaajaan. Viseemejä ja avatarin lisäasetuksia käsittelevät kääreet sallivat kirjoittamisen vain käyttöalueella `SELF`. |
| Toisen pelaajan avatar | `AVATAR` | `OTHER` | `IsWornByMe == false`. Omistajuustarkistus estää paikallisen pelaajan tilaa muuttavat rajapintakutsut, kuten `SetFlight`. |
| Paikallisen pelaajan maailmaan tuoma prop | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Skripti voi muuttaa propin omia Transform-komponentteja ja materiaaleja (käyttöalue `SELF`), mutta se ei voi siirtää toisen pelaajan propia. |
| Toisen pelaajan maailmaan tuoma prop | `PROP` | `OTHER` | Skripti voi lukea arvoja, mutta omistajuustarkistus estää muutokset propin skriptin tilaan. |
| Maailman juuriobjekti | `WORLD` | `LOCAL` | Paikalliselle pelaajalle aina `LOCAL`. Näistä viidestä tapauksesta maailmaskriptillä on käytössään laajin valikoima rajapintatoimintoja. |

Isäntä asettaa nämä arvot `CVRLuaContext`-kontekstiin virtuaalikonetta luodessaan, ja ne säilyvät samoina koko virtuaalikoneen käyttöiän. Avatarin vaihto käynnistää virtuaalikoneen kokonaan uudelleen.

## Estetyn kutsun virheilmoitus [#failure-mode]

`ScriptRuntimeException` on MoonSharpin tavallinen poikkeus, jonka C#-kääre heittää ja joka välittyy Luaan ajonaikaisena virheenä. CVR-skriptit eivät voi käsitellä poikkeusta, koska niillä ei ole käytössään virheenkäsittelyfunktioita (`pcall`, `xpcall`, `error`). Tarkista siksi konteksti ennen kutsua muuttujalla `IsWornByMe`, `IsSpawnedByMe` tai `RunningIn*`. Lokiin kirjataan virheen lisäksi skriptin kutsupinon tuloste.

Seuraavissa esimerkeissä virheilmoitus kertoo, mikä tarkistus esti kutsun.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Kääre suorittaa kutsun `Debug.Log(Context)` juuri ennen poikkeuksen heittämistä, joten myös kaikki kontekstin arvot päätyvät pelaajan lokiin.

## Tavallisimmat käyttöoikeusrajaukset [#rules-of-thumb]

Alla kuvatut käytännöt kattavat noin 95 prosenttia sidonnoista, mutta yksittäiset kääreet voivat rajata käyttöä tiukemmin.

| Kutsun tyyppi | Tyypillinen ajoympäristö × sisältötyyppi × omistajuus × käyttöalue |
| --- | --- |
| Unity-ominaisuuden lukeminen (esimerkiksi `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Arvoja voi lukea mistä tahansa skenen objektista. |
| Unity-ominaisuuden asettaminen (esimerkiksi `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Skripti voi muuttaa vain omaan sisältöönsä kuuluvia objekteja. |
| Tilaa muuttava instanssimetodi (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Staattiset apumetodit (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Kutsulla ei ole `this`-objektia, jonka käyttöalue pitäisi tarkistaa. |
| Vain maailmoissa käytettävät konstruktorit (esimerkiksi `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Konstruktoria voi kutsua vain maailmaskriptistä. |
| Yhden instanssin rajapinnat (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Arvo `NOT_AVAILABLE` ohittaa käyttöaluetarkistuksen kokonaan. Useimmat jäsenet ovat käytettävissä vain ympäristössä `CLIENT`. |

Kuten WASM-hiekkalaatikossa, lukuoikeudet ovat laajat ja kirjoitusoikeudet rajatut. Skripti voi lukea mitä tahansa skenestä, esimerkiksi tehdä sädetestin maailmaan avatarista, kysyä toisen pelaajan sijaintia tai käydä läpi propit. Ulkoiseen sisältöön skripti ei voi kirjoittaa.

Jos kääreen kutsu aiheuttaa `ScriptRuntimeException`-poikkeuksen, etsi virheilmoituksessa mainittu tarkistus alla olevasta taulukosta.

| Tarkistus virheilmoituksessa | Merkitys ja korjaus |
| --- | --- |
| `environment context` | Kutsua ei sallita nykyisessä ajoympäristössä (`CLIENT` tai `SERVER`). Tällä on merkitystä vain, jos palvelimen ajoympäristö joskus julkaistaan. |
| `object context` | Rajapinta on rajattu tiettyyn sisältötyyppiin eli maailmaan, avatariin tai propiin. Siirrä toiminto skriptiin, joka kuuluu oikeaan sisältötyyppiin. |
| `owner context` | Paikallinen pelaaja ei omista sisältöä. Salli kutsu vain, jos omistajuustarkistus onnistuu, esimerkiksi ehdolla `if IsWornByMe then ...` tai `if IsSpawnedByMe then ...`. |
| `scope context` | Kutsu kohdistui objektiin, joka on skriptin oman sisällön juuriobjektin ulkopuolella. Käytä viitettä sisällön juuriobjektin alla olevaan objektiin. Hae viite esimerkiksi `BoundObjects`-taulusta tai lapsiobjektin Transform-komponentin kautta tai määritä se CCK-editorissa. Vaihtoehtoisesti käytä rajapintaa, joka sallii vain lukemisen. |

## Lähde [#source]

Pelin käyttöoikeusmallin määrittävät `CVRLuaContext`, `CVRLuaContextPolicy` ja `CVRLuaContextTypeExtensions` sekä luettelotyypit `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` ja `CVRLuaScopeContext`. Tarkistukset tekee `BaseScriptedWrapper` metodeillaan `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod` ja `CheckIfCanAccessProperty`.

## Aiheesta lisää [#related]

[Sidontaluettelo](./bindings) luettelee moduuleittain kaikki tyypit, joilla on Lua-sidonta, ja [Tietoturva](../security) sisältää yleisiä ohjeita sisällöntuottajille. WASM-ajoympäristö käyttää mallin kolmen tekijän versiota, jossa ajoympäristöä ei tarkisteta erikseen. Se kuvataan WASM-osion sivulla [Käyttöoikeudet](/wasm/permissions).
