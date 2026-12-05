---
title: "Konteksti ja käyttöoikeudet"
description: "BaseScriptedWrapper tarkistaa käyttöoikeuden neljän tekijän perusteella (ajoympäristö × sisältötyyppi × omistajuus × käyttöalue) aina, kun luet tai asetat ominaisuuden tai kutsut metodia."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Jokainen Luaa varten luotu kääremetodi kutsuu `CheckIfCanAccess{Property,Method,Constructor}`-tarkistusta ennen käärityn objektin käsittelyä. Tarkistus tekee bitti-AND-operaation kutsun vaatimalle bittimaskille ja senhetkisen `CVRLuaContext`-kontekstin arvolle erikseen neljän tekijän osalta. Ajoympäristö kertoo, toimiiko virtuaalikone peliasiakkaassa vai palvelimella. Sisältötyyppi kertoo, kuuluuko skripti avatariin, esineeseen, maailmaan vai sallittujen tapahtumien luetteloon. Omistajuus kertoo, käyttääkö paikallinen pelaaja avataria tai onko hän tuonut esineen maailmaan. Käyttöalue kertoo, kuuluuko kääritty objekti skriptin omaan sisältöön, ulkoiseen sisältöön vai pelimoottorin sisäisiin objekteihin. Jos jonkin maskin tulos on nolla, kääre heittää `ScriptRuntimeException`-poikkeuksen. Virheilmoituksesta näet, mikä neljästä tarkistuksesta epäonnistui.

## Neljä tarkistettavaa tekijää

Kaikki neljä ovat `[Flags]`-luettelotyyppejä, joten voit sallia samassa tarkistuksessa useita arvoja.

### Ajoympäristö. Missä virtuaalikone toimii?

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Ajoympäristölle on myös erillinen lippujen luettelotyyppi. Se määrittää, missä ajoympäristöissä skripti *saa* tilata tapahtumia. Skriptin nykyinen ajoympäristö tarkistetaan erikseen.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Nykyisessä koontiversiossa jokaisen `CVRLuaContextPolicy`-käytännön asetukset ovat `allowOnClient: true, allowOnServer: false`, joten skriptejä ajetaan vain peliasiakkaassa. Palvelinarvon ansiosta vain palvelimella toimivaa Lua-logiikkaa voidaan myöhemmin lisätä julkaisematta kääreitä uudelleen.

### Sisältötyyppi. Millaiseen sisältöön skripti kuuluu?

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

Sisältötyyppi asetetaan kerran, kun `LuaScriptFactory.ForLuaBehaviour` tarkistaa juurisisällön luodessaan `CVRLuaContext`-kontekstin.

| Juurisisältö | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Maailman skene | `WORLD` |

Pelimoottori asettaa arvon `EVENT_WHITELIST` vain varatun tapahtumakutsun ajaksi. Tavalliset kääremetodit käyttävät maskia `ALL_BUT_EVENTS`, joka sulkee tämän arvon pois.

### Omistaja. Hallitseeko paikallinen pelaaja sisältöä?

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Sisältö | Omistajuuden arvo |
| --- | --- |
| Avatar | `LOCAL` vain, jos paikallinen pelaaja käyttää avataria. Vastaa globaalia muuttujaa `IsWornByMe`. |
| Esine | `LOCAL` vain, jos paikallinen pelaaja toi esineen maailmaan. Vastaa muuttujaa `IsSpawnedByMe`. |
| Maailma | Käytännössä aina `LOCAL`, koska maailmaskriptien toiminnasta päättää vain paikallinen pelaaja. |

### Käyttöalue. Mitä objektia kutsu käsittelee?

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

Kääre saa käyttöalueensa, kun isäntä välittää objektin Luaan. Lua-kääreet toteuttavat rajapinnan `IScriptedWrapper`, johon kuuluu `ScopeContext`.

| Käyttöalue | Merkitys |
| --- | --- |
| `SELF` | Kääritty `GameObject` tai `Component` on skriptin juuriobjektin Transformin alla hierarkiassa. Tämä on tavallisin tapaus. `gameObject`, `transform`, `BoundObjects`-taulun kautta saatavat objektit ja kääreen skriptille luomat objektit saavat aluksi käyttöalueen `SELF`. |
| `EXTERNAL_CONTENT` | Kääritty viite tulee skriptin juuriobjektin ulkopuolelta. Se voi olla toisen pelaajan `Avatar`, toinen esine, jonka löysit `SpawnableAPI.AllSpawnables`-kokoelmasta, tai maailman apurajapinnan palauttama Transform, joka kuuluu muuhun sisältöön. |
| `INTERNAL` | Varattu pelimoottorin sisäisille kääreille, joita skripti ei saa käsitellä. |
| `NONE` | Objekti kuuluu prefab-resurssiin eikä skeneen. Vain maailmaskriptit voivat sitoa prefabeja. |
| `NOT_AVAILABLE` | Erikoisarvo rajapintakääreille, joilla on vain yksi instanssi (esimerkiksi `PlayerAPI` ja `InstancesAPI`). Näillä kääreillä ei ole omaa käyttöaluetta. Jos kääreen arvo on `NOT_AVAILABLE`, käyttöalueen tarkistus *ohitetaan*, kuten alla olevasta koodista näkyy. |

## `CheckIfCanAccess`-tarkistus

Jokainen luotu kääre kutsuu yhtä kantaluokkansa kolmesta apumetodista.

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

Kaksi muuta metodia, `CheckIfCanAccessProperty` ja `CheckIfCanAccessConstructor`, toimivat samalla tavalla. Ainoa ero on ominaisuustarkistuksen `isSet`-lippu. Sen perusteella virheilmoituksessa lukee `get` tai `set`.

Kun `ScopeContext` on `NOT_AVAILABLE`, käyttöaluetta ei tarkisteta. Siksi voit kutsua esimerkiksi `PlayerAPI`- ja `InstancesAPI`-rajapinnan jäseniä käyttöalueesta riippumatta.

## Konteksti ja käyttöoikeuskäytäntö

Kunkin virtuaalikoneen tila on sen `CVRLuaContext`-kontekstissa.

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

Käytäntö `Policy` valitaan sisältötyypin mukaan arvoista `CVRLuaContextPolicy.AVATAR`, `...PROP` ja `...WORLD`.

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

Nykyisin kaikki kolme käytäntöä ovat samoja ja sallivat skriptit vain peliasiakkaassa. `CVRLuaContextTypeExtensions` yhdistää luettelotyypin arvon vastaavaan käytäntöön.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Arvo `EVENT_WHITELIST` aiheuttaisi poikkeuksen tässä valinnassa, sillä käytännöt on määritetty vain kolmelle sisältötyypille.

## Esimerkkejä käyttöoikeustarkistuksista

Kaikki alla olevat esimerkit ovat pelin `Camera`-kääreestä (`_LUAINSTANCE_ScriptedCamera`).

### Ominaisuuden lukeminen, `Camera.allowHDR` (get)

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

Luku sallitaan kaikissa ajoympäristöissä, kaikille sisältötyypeille ja kaikille omistajille. Poikkeuksena ovat sallittujen tapahtumien luettelon kautta kulkevat takaisinkutsut. Käyttöalueen oletusarvo on `ANY`, joten voit lukea `allowHDR`-ominaisuuden myös ulkoisen sisällön kamerasta, jonka löydät skenen hierarkiasta.

### Ominaisuuden asettaminen, `Camera.allowHDR` (set)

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

Kolme ensimmäistä tarkistusta ovat samat, mutta käyttöalueen on oltava `SELF`. Voit lukea minkä tahansa kameran HDR-asetuksen. Voit *muuttaa* sitä vain kamerassa, joka kuuluu oman sisältösi juuriobjektin alle.

Voit lukea arvoja käyttöalueesta riippumatta ja kirjoittaa vain käyttöalueella `SELF`. Sama käytäntö toistuu koko `UnityEngine`-moduulissa.

### RenderTexture-kahvan lukeminen, `Camera.activeTexture`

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

Joidenkin ominaisuuksien lukeminenkin on rajattu käyttöalueen mukaan. `activeTexture` palauttaa kahvan käytössä olevaan tekstuuriin, joten kääre sallii luvun vain käyttöalueella `SELF`. Uusi `_LUAINSTANCE_ScriptedRenderTexture` perii käyttöalueensa `Context`-kontekstista.

## Skriptin rajoitukset eri konteksteissa

| Skripti on liitetty tähän | `objContext` | Tyypillinen `ownerContext` | Huomioita |
| --- | --- | --- | --- |
| Käyttämäsi avatar | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` viittaa sinuun. Viseemien ja avatarin lisäasetusten kääreet sallivat kirjoittamisen vain käyttöalueella `SELF`. |
| Toisen pelaajan avatar | `AVATAR` | `OTHER` | `IsWornByMe == false`. Omistajuustarkistus estää oman pelaajasi tilaa muuttavat rajapintakutsut, kuten `SetFlight`. |
| Esine, jonka toit maailmaan | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Voit muuttaa esineen omia Transform-komponentteja ja materiaaleja (käyttöalue `SELF`). Et voi siirtää toisen pelaajan esinettä. |
| Esine, jonka joku muu toi maailmaan | `PROP` | `OTHER` | Voit lukea arvoja. Omistajuustarkistus estää kirjoittamisen esineen skriptin tilaan. |
| Maailman juuriobjekti | `WORLD` | `LOCAL` | Paikalliselle pelaajalle aina `LOCAL`. Käytössä on laajin rajapintavalikoima näistä viidestä tapauksesta. |

Isäntä asettaa nämä arvot `CVRLuaContext`-kontekstiin, kun se luo virtuaalikoneen. Arvot pysyvät samoina virtuaalikoneen koko käyttöiän. Kun vaihdat avataria, virtuaalikone käynnistyy kokonaan uudelleen.

## Mitä tapahtuu, kun käyttö estetään

`ScriptRuntimeException` on MoonSharp-poikkeus, jonka C#-kääre heittää ja Lua saa ajonaikaisena virheenä. CVR-skripteillä ei ole käytössään virheenkäsittelyfunktioita (`pcall`, `xpcall`, `error`), joten et voi siepata poikkeusta. Tarkista konteksti ennen kutsua muuttujilla `IsWornByMe`, `IsSpawnedByMe` tai `RunningIn*`. Lokiin kirjataan virhe ja skriptin pinonjälki.

Virheilmoitus kertoo, mikä tarkistus epäonnistui. Alla on esimerkkejä ilmoituksista.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Juuri ennen poikkeuksen heittämistä ajetaan `Debug.Log(Context)`, joten kaikki kontekstin arvot kirjataan myös pelaajan lokiin.

## Nyrkkisäännöt

Nämä käytännöt kattavat noin 95 prosenttia sidonnoista. Yksittäiset kääreet voivat asettaa tiukempia rajoja.

| Kutsun tyyppi | Tyypillinen ajoympäristö × sisältötyyppi × omistajuus × käyttöalue |
| --- | --- |
| Unity-ominaisuuden lukeminen (esimerkiksi `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Voit lukea minkä tahansa arvon skenestä. |
| Unity-ominaisuuden asettaminen (esimerkiksi `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Voit muuttaa vain omaa sisältöäsi. |
| Tilaa muuttava instanssimetodi (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Staattiset apumetodit (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Ei ole `this`-objektia, jonka käyttöalueen voisi tarkistaa. |
| Vain maailmoissa käytettävät konstruktorit (esimerkiksi `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Voit kutsua vain maailmaskriptistä. |
| Rajapinnat, joilla on vain yksi instanssi (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Käyttöalue on `NOT_AVAILABLE`, joten sen tarkistus ohitetaan kokonaan. Useimpia jäseniä voi käyttää vain ympäristössä `CLIENT`. |

Periaate on sama kuin WASM-hiekkalaatikossa. Lukuoikeudet ovat laajat ja kirjoitusoikeudet rajatut. Voit lukea skenen tietoja vapaasti. Voit esimerkiksi tehdä sädetestin avatariin liitetystä skriptistä, kysyä toisen pelaajan sijaintia tai käydä läpi maailmaan tuodut esineet. Ulkoiseen sisältöön et voi kirjoittaa.

Jos kääreen kutsu aiheuttaa `ScriptRuntimeException`-poikkeuksen, etsi virheilmoituksesta epäonnistunut tarkistus ja katso vastaava rivi alta.

| Tarkistus virheilmoituksessa | Merkitys ja korjaus |
| --- | --- |
| `environment context` | Kutsua ei sillä hetkellä sallita ympäristössä `CLIENT` tai `SERVER`. Tällä on merkitystä vain, jos palvelimen ajoympäristö joskus julkaistaan. |
| `object context` | Rajapinta on käytettävissä vain maailmassa, avatarissa tai esineessä. Siirrä toiminto oikeaan sisältötyyppiin liitettyyn skriptiin. |
| `owner context` | Et omista tätä sisältöä. Tarkista omistajuus ennen kutsua, esimerkiksi ehdolla `if IsWornByMe then ...` tai `if IsSpawnedByMe then ...`. |
| `scope context` | Kutsu käsitteli objektia oman sisältösi juuriobjektin ulkopuolella. Käytä viitettä oman juuriobjektisi alla olevaan objektiin. Saat viitteen esimerkiksi `BoundObjects`-taulun, lapsiobjektin Transformin tai CCK-editorin kautta. Voit myös käyttää rajapintaa, joka sallii vain lukemisen. |

## Lähde

Mallin määrittävät pelin `CVRLuaContext`, `CVRLuaContextPolicy` ja `CVRLuaContextTypeExtensions` sekä luettelotyypit `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` ja `CVRLuaScopeContext`. Tarkistukset ovat `BaseScriptedWrapper`-kääreen metodeissa `CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod` ja `CheckIfCanAccessProperty`.

## Katso myös

[Sidontaluettelo](./bindings) luettelee kaikki käärityt tyypit moduuleittain, ja [Tietoturva](../security) antaa yleisiä ohjeita sisällöntuottajille. WASM-ajoympäristö käyttää samaa mallia kolmella tarkistettavalla tekijällä, sillä se ei erottele ajoympäristöjä. Malli kuvataan WASM-sivulla [Käyttöoikeudet](/wasm/permissions).
