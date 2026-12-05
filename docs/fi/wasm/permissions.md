---
title: Käyttöoikeudet ja pääsynhallinta
description: Miten CVR rajoittaa WASM-skriptin pääsyä maailman tai esineen linkittäjällä sekä omistajakontekstiin ja käyttöalueeseen perustuvilla sidontakohtaisilla käyttöoikeustarkistuksilla.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

WASM-skriptin käyttöoikeudet määräytyvät kahdessa kerroksessa. Ensin sisältötyyppi määrää linkittäjän. Vain maailmoissa käytettävät rajapinnat puuttuvat kokonaan esineiltä ja avatareilta. Sidonnan sisällä `WasmAccessManager.CheckAccess` tarkistaa sitten skriptin omistajakontekstin ja kohdeobjektin käyttöalueen sidontaan määritettyjä maskeja vasten. Jos jompikumpi tarkistus epäonnistuu, metodi aiheuttaa `WasmAccessDeniedException`-poikkeuksen.

## Ensimmäinen kerros eli linkittäjä

CCK 4.0.2 Preview.3:sta alkaen objektikontekstia ei tarkisteta ajon aikana. Maailmat instansoidaan maailman linkittäjällä, esineet ja avatarit esineen linkittäjällä. Katso [Arkkitehtuuri](architecture.md#two-linkers-world-and-prop). Vain maailmoissa käytettäviä kutsuja, kuten `Object.Instantiate`, `FileStorage.WriteFile` tai `RenderSettings.fog = ...`, ei määritellä esineen linkittäjässä. Latauksen yhteydessä tuonti korvataan tyhjällä tyngällä. Esineessä tai avatarissa tällainen kutsu palauttaa oletusarvon aiheuttamatta poikkeusta, joten käyttäytyminen voi yllättää ensimmäisellä kerralla.

| Sisältö | Linkittäjä | Vain maailmoissa käytettävät rajapinnat |
| --- | --- | --- |
| Maailma | Maailman linkittäjä | Käytössä |
| Esine | Esineen linkittäjä | Pois käytöstä |
| Avatar | Esineen linkittäjä | Pois käytöstä |

Jos haluat valita käännettävän koodin sisältötyypin perusteella, käytä esikääntäjän määrittelyjä `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` ja `CVR_SCRIPTING_CONTEXT_AVATAR`. Katso [WASM-skriptin kirjoittaminen](authoring.md#compile-defines).

## Toinen kerros eli skriptin konteksti

`CVRScriptContext` luokittelee virtuaalikoneen juuriobjektin `ICleanableContent`-komponentin perusteella.

| Juuriobjektin komponentti | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| Paikallisen pelaajan maailmaan tuoma `CVRSpawnable` | `Prop` | `Self` |
| Toisen pelaajan maailmaan tuoma `CVRSpawnable` | `Prop` | `Other` |
| Mikä tahansa muu, myös `CVRAvatar` | `None` | `None` |

Luettelotyyppi on `CVRScriptObjectContext`, ja omistajuudelle ja käyttöalueelle on omat luettelotyyppinsä. CCK:ssa on näitä vastaavat tyypit, kuten `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` ei enää ole luettelotyypin `CVRScriptObjectContext` arvo. Objektikonteksti määrää edelleen laskentabudjetin. Katso [Rajoitukset](limits.md#compute-budget).

:::caution[Avatarin skriptit tässä koontiversiossa]
Avatarin juuriobjektin omistajakontekstiksi tulee `None`, johon mikään omistajamaski ei täsmää. Maskikaan `Any` ei hyväksy arvoa `None`. Siksi public-scripting-haaran 2026-11-28 koontiversiossa 27001621 avatarin skripti ei voi käyttää sidontoja, jotka kutsuvat metodia `CheckAccess`. Skripti voi edelleen käyttää sidontoja, jotka ohittavat tarkistuksen. Näihin kuuluvat useimmat CVR:n lukumetodit, kuten `Player.GetAllPlayers` ja `Avatar.GetWearer`, sekä verkkokutsut. Generoidut Unity-sidonnat aiheuttavat `WasmAccessDeniedException`-poikkeuksen myös silloin, kun vain luet esimerkiksi ominaisuuden `Transform.position`. CCK:n editorin testitila käyttää aina arvoja `Self` ja `Any`, joten näet tämän vasta peliasiakkaalla testatessasi.
:::

## Kohdeobjektin käyttöalue

Kun isäntä käärii objektin kahvaksi, `WasmAccessManager.GetWrappedObjectScope` tallentaa objektin käyttöalueen ensimmäisen sopivan säännön mukaan.

1. Objekti kuuluu prefab-resurssiin. Käyttöalue on `None`, jota mikään tarkistus ei hyväksy.
2. Objekti on CVR:n sisäinen (`ContentTools.IsInternalObject`). Käyttöalue on `ExternalContent`.
3. Kyseessä on esineen virtuaalikone ja objekti on esineen juuriobjektin lapsi. Käyttöalue on `Self`.
4. Kyseessä on maailman virtuaalikone ja objekti on maailman skenessä (muu kuin `DontDestroyOnLoad`). Käyttöalue on `Self`.
5. Muissa tapauksissa, kuten muiden pelaajien, avatarien ja esineiden kohdalla, käyttöalue on `ExternalContent`.

Skriptille annettujen käyttäytymiskomponenttien kahvojen käyttöalueeksi asetetaan aina `Self`. `GameInternal` on mukana luettelotyypissä ja näkyy virheilmoituksissa, mutta tässä koontiversiossa mikään koodihaara ei aseta sitä käyttöalueeksi.

Skriptissä saat objektin käyttöalueen kutsulla `WasmUtils.GetScopeContext(obj)` ja skriptin oman omistajakontekstin kutsulla `WasmUtils.GetOwnerContext()`.

## CheckAccess

Tarkistus tehdään luokassa `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metodi tarkistaa ensin käyttöalueen ja aiheuttaa poikkeuksen, jos `scopeContextMask & targetScopeContext` on nolla. Sitten se tarkistaa omistajuuden ja aiheuttaa poikkeuksen, jos `ownerContextMask & OwnerContext` on nolla. Epäonnistunut käyttöaluetarkistus näkyy esimerkiksi ilmoituksena `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Epäonnistuneesta omistajuustarkistuksesta saat esimerkiksi ilmoituksen `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Sidonnat kutsuvat tarkistusta metodin `WasmBindingUtils.CheckAccess` kautta. Sidonta ottaa poikkeuksen kiinni ja välittää sen vierasmoduulille metodilla `WasmBindingUtils.RaiseException`, joten voit käsitellä sen rakenteella `try`/`catch`. Isäntä kirjaa jokaisen välitetyn poikkeuksen myös virheenä lokiin.

## Käytännön esimerkkejä

### Transform.position

Luokassa `TransformLinks` luku- ja kirjoitusmetodit käyttävät eri käyttöaluemaskeja.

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

Voit lukea sijainnin kaikista Transform-komponenteista, joihin saat kahvan, lukuun ottamatta prefab-resursseja. Voit siirtää vain oman sisältösi Transform-komponentteja.

### Prop.Destroy

`PropBindings` vaatii omistajakontekstin `Self` ja sallii minkä tahansa käyttöalueen. Maailman skripti (omistajakonteksti `Any`) ja esineen skripti esineen maailmaan tuoneen pelaajan peliasiakkaalla voivat tehdä kutsun. Saman esineen skripti muilla peliasiakkailla ei voi tehdä kutsua.

### LocalPlayer.Respawn

`LocalPlayerBindings` tarkistaa arvot `(Any, Any, Any)`, ja funktio on käytettävissä molemmissa linkittäjissä. Sekä maailman että esineen skriptit voivat siis palauttaa paikallisen pelaajan aloituspisteeseen.

## Nyrkkisäännöt

Taulukko pätee useimpiin generoituihin sidontoihin. Yksittäisissä sidonnoissa voi olla poikkeuksia.

| Kutsun tyyppi | Omistajakonteksti | Käyttöalue |
| --- | --- | --- |
| Instanssin lukumetodit | `Any` | `Self` tai `ExternalContent` |
| Instanssin kirjoitusmetodit ja tilaa muuttavat metodit | `Any` | `Self` |
| Kahvoiksi käärityt objektit parametreina | `Any` | Tarkistetaan yleensä samaa maskia vasten kuin kohde. |
| Arvotyyppien staattiset apumetodit (`Vector3`, `Mathf`, `Quaternion`) | Ei tarkistusta | Ei tarkistusta, koska metodit ajetaan vierasmoduulissa. |
| CVR:n lukumetodit (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Yleensä ei tarkistusta | Yleensä ei tarkistusta |
| Tilaa muuttavat CVR-metodit (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, metodille `Prop.Destroy` arvo `Self` | `Any` tai kohteen käyttöalue |

Voit yleensä lukea tietoja vapaasti ja kirjoittaa vain oman sisältösi sisällä. Jos kutsu epäonnistuu, oire kertoo, missä se pysähtyi.

| Oire | Syy ja korjaus |
| --- | --- |
| "requires Self scope" | Kutsu kohdistui sisältöjuuresi ulkopuoliseen objektiin. Käytä viitettä oman juuriobjektisi lapsiobjektiin. |
| "requires Self owner context" | Kutsu toimii vain sisältöä omistavalla peliasiakkaalla. Tarkista ensin `WasmUtils.GetOwnerContext()`. |
| Poikkeusta ei tule eikä mitään tapahdu | Kutsu on käytettävissä vain maailmassa, ja skripti ajetaan esineessä tai avatarissa. |

## Lähde

| Tyyppi | Tehtävä |
| --- | --- |
| `CVRScriptContext` | Päättelee objekti- ja omistajakontekstin juuriobjektin komponentista. |
| `WasmAccessManager` | Kahvataulukko sekä metodit `GetWrappedObjectScope` ja `CheckAccess`. |
| `WasmBindingUtils` | Metodin `CheckAccess` kääre, `RaiseException` sekä käyttöalueiden ja omistajakontekstien nimet. |
| `WasmAccessDeniedException` | Poikkeuksen tyyppi. |
| `WasmScripting.CVRScriptContext` | CCK:n kopio, jossa on myös editorin vara-arvot `Self` ja `Any`. |

## Aiheeseen liittyvää

[Maailman käyttöoikeudet](world-permissions.md) käsittelee toimintoja, joihin tarvitaan näiden tarkistusten lisäksi käyttäjän lupa. [Arkkitehtuuri](architecture.md) kertoo, miksi linkittäjiä on kaksi. [CVR:n isäntäfunktiot](api/cvr-bindings.md) luettelee kunkin funktion maskit.
