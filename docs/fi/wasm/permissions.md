---
title: Käyttöoikeudet ja pääsynhallinta
description: CVR rajaa WASM-skriptin käyttöoikeuksia maailman tai propin linkittäjällä ja tarkistaa sidonnoissa skriptin omistajakontekstin sekä kohdeobjektin käyttöalueen.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

WASM-skriptin pääsyä rajapintoihin ja objekteihin rajataan kahdessa vaiheessa. Sisältötyyppi määrää ensin linkittäjän, joten vain maailmoille tarkoitetut rajapinnat puuttuvat propeista ja avatareista kokonaan. Sidonnassa `WasmAccessManager.CheckAccess` vertaa skriptin omistajakontekstia ja kohdeobjektin käyttöaluetta sidonnan koodissa määritettyihin maskeihin. Jos jompikumpi ei vastaa maskiaan, metodi aiheuttaa `WasmAccessDeniedException`-poikkeuksen.

## Kerros 1. Linkittäjän valinta [#layer-1-the-linker]

Versiosta CCK 4.0.2 Preview.3 lähtien peli ei tarkista objektikontekstia ajon aikana. Se luo maailmojen skripti-instanssit maailman linkittäjällä sekä propien ja avatarien skripti-instanssit propin linkittäjällä. Linkittäjät kuvataan sivulla [Arkkitehtuuri](architecture.md#two-linkers-world-and-prop). Propin linkittäjästä puuttuvat yksinomaan maailmoille tarkoitetut kutsut, kuten `Object.Instantiate`, `FileStorage.WriteFile` ja `RenderSettings.fog = ...`. Latauksen yhteydessä tällaisen kutsun tuonnin tilalle asetetaan tyhjä tynkä, joten propissa tai avatarissa kutsu palauttaa oletusarvon aiheuttamatta poikkeusta. Siksi voi aluksi olla vaikea huomata, ettei kutsu tee mitään.

| Sisältö | Linkittäjä | Vain maailmoissa käytettävät rajapinnat |
| --- | --- | --- |
| Maailma | Maailman linkittäjä | Käytössä |
| Esine | Esineen linkittäjä | Pois käytöstä |
| Avatar | Esineen linkittäjä | Pois käytöstä |

Valitse käännettävä koodi sisältötyypin mukaan käyttämällä esikääntäjän määrittelyjä `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` ja `CVR_SCRIPTING_CONTEXT_AVATAR`. Määrittelyt kuvataan sivulla [WASM-skriptin kirjoittaminen](authoring.md#compile-defines).

## Kerros 2. Skriptin konteksti [#layer-2-the-script-context]

`CVRScriptContext` päättelee virtuaalikoneen objekti- ja omistajakontekstin sisällön juuriobjektin `ICleanableContent`-komponentista.

| Juuriobjektin komponentti | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| Paikallisen pelaajan maailmaan tuoma `CVRSpawnable` | `Prop` | `Self` |
| Toisen pelaajan maailmaan tuoma `CVRSpawnable` | `Prop` | `Other` |
| Mikä tahansa muu, myös `CVRAvatar` | `None` | `None` |

Objektikontekstin luettelotyyppi on `CVRScriptObjectContext`. Omistajakontekstille ja käyttöalueelle on omat luettelotyyppinsä, ja CCK:ssa on vastine kullekin näistä tyypeistä, esimerkiksi `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Arvo `Avatar` on poistunut luettelotyypistä `CVRScriptObjectContext`, mutta laskentabudjetti määräytyy edelleen objektikontekstin mukaan. Budjetti kuvataan sivulla [Rajoitukset](limits.md#compute-budget).

:::caution[Avatarien skriptit tässä buildissa]
Avatarin juuriobjektin omistajakontekstiksi määräytyy `None`, johon yksikään omistajamaski ei täsmää. Maskikaan `Any` ei kata arvoa `None`. Siksi public-scripting-haaran buildissa 27001621 (2026-11-28) avatarin skriptin kutsut epäonnistuvat kaikissa sidonnoissa, jotka kutsuvat metodia `CheckAccess`. Skripti voi edelleen käyttää sidontoja, jotka ohittavat tarkistuksen. Näihin kuuluvat useimmat CVR:n lukumetodit, kuten `Player.GetAllPlayers` ja `Avatar.GetWearer`, sekä verkkokutsut. Generoidut Unity-sidonnat aiheuttavat `WasmAccessDeniedException`-poikkeuksen, vaikka skripti vain lukisi ominaisuutta, esimerkiksi `Transform.position`. Koska CCK:n testitila käyttää editorissa aina arvoja `Self` ja `Any`, ongelma ilmenee vasta peliasiakkaalla testattaessa.
:::

## Kohdeobjektin käyttöalue [#scope-of-a-target-object]

Kun isäntä luo objektille kahvan, `WasmAccessManager.GetWrappedObjectScope` tallentaa objektin käyttöalueen ensimmäisen soveltuvan säännön mukaan.

1. Prefab-resurssiin kuuluva objekti saa käyttöalueen `None`, jota mikään tarkistus ei hyväksy.
2. CVR:n sisäinen objekti (`ContentTools.IsInternalObject`) saa käyttöalueen `ExternalContent`.
3. Propin virtuaalikoneessa propin juuriobjektin lapsi saa käyttöalueen `Self`.
4. Jos virtuaalikone kuuluu maailmalle ja objekti on maailman skenessä (ei skenessä `DontDestroyOnLoad`), käyttöalue on `Self`.
5. Kaikissa muissa tapauksissa, esimerkiksi muiden pelaajien, avatarien ja propien kohdalla, käyttöalue on `ExternalContent`.

Kun skriptille välitetään käyttäytymiskomponentin kahva, sen käyttöalue on aina `Self`. Arvo `GameInternal` on määritetty luettelotyypissä ja näkyy virheilmoituksissa, mutta tässä buildissa mikään koodihaara ei anna sitä objektille käyttöalueeksi.

Skriptissä `WasmUtils.GetScopeContext(obj)` palauttaa objektin käyttöalueen ja `WasmUtils.GetOwnerContext()` skriptin oman omistajakontekstin.

## CheckAccess [#checkaccess]

Käyttöoikeustarkistuksen toteuttaa luokka `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metodi tarkistaa käyttöalueen ensin. Jos `scopeContextMask & targetScopeContext` on nolla, se aiheuttaa poikkeuksen. Muussa tapauksessa metodi tarkistaa omistajakontekstin ja aiheuttaa poikkeuksen, jos `ownerContextMask & OwnerContext` on nolla. Käyttöaluetarkistus voi epäonnistuessaan antaa ilmoituksen `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Omistajuustarkistuksesta voi vastaavasti tulla ilmoitus `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Sidonta tekee tarkistuksen metodin `WasmBindingUtils.CheckAccess` kautta. Jos tarkistus aiheuttaa poikkeuksen, sidonta sieppaa sen ja välittää sen vierasmoduulille metodilla `WasmBindingUtils.RaiseException`, jolloin skripti voi käsitellä poikkeuksen `try`/`catch`-rakenteella. Isäntä kirjaa lisäksi jokaisen välittämänsä poikkeuksen virheenä lokiin.

## Esimerkkejä käyttöoikeustarkistuksista [#worked-examples]

### Transform.position [#transformposition]

Luokassa `TransformLinks` sijainnin lukemiselle ja asettamiselle on eri käyttöaluemaskit.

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

Skripti voi lukea minkä tahansa sellaisen Transform-komponentin sijainnin, johon sillä on kahva, kunhan kyseessä ei ole prefab-resurssi. Sijaintia voi muuttaa vain skriptin omaan sisältöön kuuluvissa Transform-komponenteissa.

### Prop.Destroy [#propdestroy]

`PropBindings` edellyttää omistajamaskia `Self` vastaavaa omistajakontekstia ja sallii minkä tahansa käyttöalueen. Kutsu onnistuu maailman skriptissä (omistajakonteksti `Any`) sekä propin skriptissä sillä peliasiakkaalla, joka toi propin maailmaan. Muilla peliasiakkailla saman propin skripti ei voi tehdä kutsua.

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` käyttää tarkistuksessa arvoja `(Any, Any, Any)`, ja funktio on käytettävissä kummassakin linkittäjässä. Siksi sekä maailman että propin skripti voi palauttaa paikallisen pelaajan aloituspisteeseen.

## Sidontojen yleiset käyttöoikeudet [#rules-of-thumb]

Taulukko kuvaa useimpien generoitujen sidontojen toimintaa, mutta yksittäisten sidontojen tarkistukset voivat poiketa siitä.

| Kutsun tyyppi | Omistajakonteksti | Käyttöalue |
| --- | --- | --- |
| Instanssin lukumetodit | `Any` | `Self` tai `ExternalContent` |
| Instanssin kirjoitusmetodit ja tilaa muuttavat metodit | `Any` | `Self` |
| Kahvoiksi käärityt objektit parametreina | `Any` | Tarkistetaan yleensä samaa maskia vasten kuin kohde. |
| Arvotyyppien staattiset apumetodit (`Vector3`, `Mathf`, `Quaternion`) | Ei tarkistusta | Ei tarkistusta, koska metodit ajetaan vierasmoduulissa. |
| CVR:n lukumetodit (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Yleensä ei tarkistusta | Yleensä ei tarkistusta |
| Tilaa muuttavat CVR-metodit (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, metodille `Prop.Destroy` arvo `Self` | `Any` tai kohteen käyttöalue |

Skripti voi yleensä lukea tietoja vapaasti, mutta muutokset sallitaan vain skriptin omassa sisällössä. Jos kutsu epäonnistuu, oire kertoo, mikä rajoitus esti sen toiminnan.

| Oire | Syy ja korjaus |
| --- | --- |
| "requires Self scope" | Kutsu kohdistui sisältöjuuresi ulkopuoliseen objektiin. Käytä viitettä oman juuriobjektisi lapsiobjektiin. |
| "requires Self owner context" | Kutsu toimii vain sisältöä omistavalla peliasiakkaalla. Tarkista ensin `WasmUtils.GetOwnerContext()`. |
| Poikkeusta ei tule eikä mitään tapahdu | Kutsu on käytettävissä vain maailmassa, ja skripti ajetaan esineessä tai avatarissa. |

## Lähde [#source]

| Tyyppi | Tehtävä |
| --- | --- |
| `CVRScriptContext` | Päättelee objekti- ja omistajakontekstin juuriobjektin komponentista. |
| `WasmAccessManager` | Kahvataulukko sekä metodit `GetWrappedObjectScope` ja `CheckAccess`. |
| `WasmBindingUtils` | Metodin `CheckAccess` kääre, `RaiseException` sekä käyttöalueiden ja omistajakontekstien nimet. |
| `WasmAccessDeniedException` | Poikkeuksen tyyppi. |
| `WasmScripting.CVRScriptContext` | CCK:n kopio, jossa on myös editorin vara-arvot `Self` ja `Any`. |

## Aiheeseen liittyvät sivut [#related]

Toiminnot, joihin tarvitaan näiden tarkistusten lisäksi käyttäjän lupa, kuvataan sivulla [Maailman käyttöoikeudet](world-permissions.md). Linkittäjien työnjako selitetään sivulla [Arkkitehtuuri](architecture.md), ja kunkin funktion maskit löytyvät sivulta [CVR:n isäntäfunktiot](api/cvr-bindings.md).
