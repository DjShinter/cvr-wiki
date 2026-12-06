---
title: Ajonaikainen elinkaari
description: CVR:n WASM-skriptin vaiheet WasmVMAnchor-komponenttiin tallennetun moduulin lataamisesta tapahtumien välitykseen ja virtuaalikoneen purkuun.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Skriptin elinkaari alkaa sisällön juuriobjektista, jonka `WasmVMAnchor`-komponentti sisältää käännetyn `WasmModuleAsset`-resurssin. Sisällön latautuessa CVR lisää `WasmVM`-komponentin, lataa tai kääntää moduulin ja luo moduulin instanssin maailman tai propin linkittäjällä. CVR luo sitten kunkin käyttäytymiskomponentin instanssin ja deserialisoi sen tilan vienneillä `scripting_create_instance` ja `scripting_deserialize_instance`. Alustuksen jälkeen isäntä välittää skriptille Unityn tapahtumat, fysiikkatapahtumat ja pelitapahtumat `scripting_call_*`-vientien kautta.

## Elinkaaren vaiheet [#stages]

1. [Koontiprosessi](build-pipeline.md) kääntää C#-koodin tiedostoon `Assets/WasmModule.wasm`, korvaa kunkin `WasmBehaviour`-komponentin `WasmRuntimeBehaviour`-komponentilla ja täyttää `WasmVMAnchor`-komponentin kentät `behaviourInfos`, `moduleAsset`, `definedGameEvents` ja `bindingVersion`.
2. Sisällön latauksessa `WasmScriptingBridge` kytkee WASM-alustuksen kahteen eri kohtaan. Propeja ja avatareja ladattaessa tehtävä `SetupWasmOnGameObject` kutsuu metodia `WasmVM.Setup` linkittäjällä `WasmManager.PropLinker`. Maailman skenen lataustapahtuman jälkeen `SetupWasmInScene` käyttää linkittäjää `WasmManager.WorldLinker` kaikkien maailman suodatuksessa kerättyjen `WasmRuntimeBehaviour`-komponenttien alustamiseen.
3. Virtuaalikoneen alustuksessa CVR lataa moduulin, luo Store- ja moduuli-instanssit ja kutsuu alustusvientejä. Sen jälkeen CVR luo käyttäytymiskomponenttien instanssit ja deserialisoi niiden tilan.
4. Unityn takaisinkutsut komponenteissa `WasmVM` ja `WasmRuntimeBehaviour` sekä CVR:n pelitapahtumat välittyvät kutsuina vierasmoduuliin.
5. Purun yhteydessä `WasmVM.OnDestroy` vapauttaa Store- ja Module-instanssit. Pelin sulkeutuessa `WasmManager.OnDestroy` vapauttaa myös linkittäjät sekä Engine- ja Config-instanssit.

Jos maailman käsittely tapahtuu liian myöhään eli `FilteredInCVRWorldAwake` on epätosi, latauksen välittäjä jättää alustuksen kokonaan tekemättä ja kirjoittaa lokiin viestin ”World processing was done late, WASM will not be available for this world.”

## Virtuaalikoneen alustus [#setup-per-vm]

Seuraavassa on lyhennetty versio `WasmVM.Setup`-metodista, joka kuuluu luokkaan `WasmVM`.

```csharp
LoadCachedWasmModule(assetInfo, moduleAsset, out _module);
_store = new Store(WasmManager.Engine);
FillNonLinkedWithEmptyStubs(linker, _store, _module);
MTJobManager.RunOnMainThread("InitializeVM", () => {
    _accessManager = new WasmAccessManager(rootTransform);
    StartEpochTimer();
    _instance = linker.Instantiate(_store, _module);
    _data = new VMData { VM = this, AccessManager = _accessManager,
        Memory = _instance.GetMemory("memory"),
        GuestAlloc = _instance.GetFunction<int, int>("scripting_alloc"),
        GuestRaiseException = _instance.GetAction<int, int, int>("scripting_raise_exception") };
    _instance.GetAction("_initialize")?.Invoke();
    _instance.GetAction("scripting_initialize")?.Invoke();
    // look up scripting_create_instance / scripting_deserialize_instance
    InitializeEvents();
    WasmNetworkManager.RegisterVM(this);
    // CreateInstance for every behaviour, then DeserializeInstance for every behaviour
    StopEpochTimer();
}, true);
```

Propin tai avatarin moduulin lataus ja tynkien lisääminen tapahtuvat sisällönlataajan taustatehtävässä. Moduuli-instanssi luodaan pääsäikeessä, jossa tehdään myös kaikki kutsut vierasmoduuliin. Jos alustuksessa syntyy poikkeus, CVR kirjaa sen lokiin ja merkitsee virtuaalikoneen kaatuneeksi asettamalla lipun `IsCrashed`.

### Moduulivälimuisti [#module-cache]

`LoadCachedWasmModule` laskee moduulin tavuista FNV-1a-tiivisteen ja etsii sen perusteella serialisoitua moduulia sisällön välimuistista. Löytynyt moduuli ladataan kutsulla `Module.DeserializeFile`. Kun peliasiakas toimii Winen tai Protonin kautta, moduuli ladataan tavutaulukosta kutsulla `Module.Deserialize`. Jos välimuistissa ei ole moduulia, metodi kääntää sen kutsulla `Module.FromBytes` ja tallentaa kutsun `module.Serialize()` tuloksen välimuistiin. Metodi turvautuu käännökseen myös silloin, kun välimuistin lukeminen epäonnistuu.

### Tynkien lisääminen [#stub-filling]

`FillNonLinkedWithEmptyStubs` käy läpi moduulin funktiotuonnit ja korvaa jokaisen linkittäjästä puuttuvan tuonnin tyngällä, joka nollaa kutsun tulokset. Näin propin moduuli latautuu silloinkin, kun se tuo vain maailmoissa käytettävän funktion, ja uudemmalla CCK:lla koottu moduuli toimii myös vanhemmassa peliasiakkaassa.

## Käyttäytymiskomponentin instanssin luonti [#per-behaviour-instantiation]

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` kertoo käyttäytymiskomponentin luokan indeksin buildissa. `WasmBuildProcessor` järjestää luokat niiden nimistä laskettujen FNV-1a-tiivisteiden mukaan ja numeroi ne nollasta alkaen, jotta vierasmoduuli voi luoda tunnisteen perusteella oikean aliluokan instanssin. Jos jompikumpi kutsu päättyy WASM-suoritusvirheeseen, CVR kirjaa lokiin viestin ”WasmVM threw a trap exception”, asettaa lipun `IsCrashed` ja poistaa `WasmVM`-komponentin käytöstä.

Ajon aikana kutsulla `WasmUtils.AddWasmBehaviour` lisätyt käyttäytymiskomponentit kulkevat eri reittiä, metodin `WasmRuntimeBehaviour.LateInitialize` kautta.

## Tapahtumaviennit [#event-export-table]

`WasmVM.InitializeEvents` hakee alla luetellut vierasmoduulin viennit vain kerran, sillä ne tallennetaan välimuistiin.

### Unityn elinkaaritapahtumat [#unity-lifecycle]

Yksittäisen käyttäytymiskomponentin tapahtumat, kuten `Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy` sekä renderöinti- ja hiiritapahtumat, välitetään saman viennin kautta. Viennin `scripting_call_event(handle, scriptEventId)` argumentti `scriptEventId` saa arvonsa luettelotyypistä `WasmScripting.Enums.ScriptEvent`.

Päivitystapahtuma välitetään yhdellä kutsulla kaikille aktiivisille käyttäytymiskomponenteille.

| Vierasmoduulin vienti | Kutsuja |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` osoittaa `long[count]`-taulukkoon, johon isäntä kokoaa käyttäytymiskomponenttien kahvat. Isäntä varaa taulukon vierasmoduulin muistista joka kutsulla.

### Fysiikka [#physics]

| Vierasmoduulin vienti | Merkitys |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` saadaan `TypeMap`-tyyppikartasta, jotta vierasmoduuli voi käyttää juuri kyseisen törmäytintyypin käärettä.

### Skriptitapahtumat [#script-events]

Uudelleenkytketyt Unity-tapahtumat ja `TriggerScriptEvent` välittyvät vierasmoduuliin seuraavien vientien kautta.

| Vierasmoduulin vienti | Argumentti |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Ei argumenttia |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Merkkijono |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | Kokonaisluku |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | Liukuluku |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | Totuusarvo i32-muodossa |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Kääreeseen pakattu objekti |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Isännän tapahtumatilaukset |

### Pelitapahtumat [#game-events]

| Vierasmoduulin vienti | Merkitys |
| --- | --- |
| `CVR_WasmBehaviour_OnPlayerEvent(behavioursPtr, count, playerHandle, scriptEventId)` | `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned` sekä pelaajien laukaisu- ja törmäystapahtumat |
| `CVR_WasmBehaviour_OnPropEvent(behavioursPtr, count, propHandle, scriptEventId)` | `OnPropSpawned`, `OnPropDespawned` |
| `CVR_WasmBehaviour_OnPropTriggerEvent(handle, propHandle, colliderHandle, scriptEventId)` | Esineiden laukaisutapahtumat |
| `CVR_WasmBehaviour_OnPropCollisionEvent(handle, propHandle, collisionHandle, scriptEventId)` | Esineiden törmäystapahtumat |
| `CVR_WasmBehaviour_OnPortalEvent(behavioursPtr, count, portalHandle, scriptEventId)` | `OnPortalCreated`, `OnPortalDestroyed` |
| `CVR_WasmBehaviour_OnInstanceOwnerChanged(behavioursPtr, count, playerHandle)` | `OnInstanceOwnerChange` välitetään vain omistajan vaihtuessa. `Networking.GetInstanceOwner()` ei palauta nykyisessä koontiversiossa todellista pelaajaa, joten valitse ohjaava pelaaja muulla tavalla. Katso [Verkkoliikenne](networking.md#authority-patterns). |
| `CVR_WasmBehaviour_OnInputReady(behavioursPtr, count)` | `OnInputReady` |
| `CVR_Networking_OnReceiveMessage(senderHandle, msgPtr, msgLen)` | Saapuva verkkoviesti |
| `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` | Vain maailman virtuaalikoneille |
| `CVR_Input_GetInputPointer() -> i32` | Luetaan kerran alustuksessa. Palauttaa osoitteen, johon isäntä kirjoittaa `CVRInputStruct`-tietuerakenteen. |

Isäntä tilaa vain pelitapahtumat, jotka vähintään yksi moduulin käyttäytymiskomponentti määrittelee (`WasmVMAnchor.definedGameEvents`). Skripteissä käytettävien tapahtumien koko luettelo on sivulla [Tapahtumat](events.md).

## Tapahtumakutsun vaiheet [#per-call-sequence]

Tapahtumien välityksessä toistuvat samat neljä vaihetta.

1. Isäntä lopettaa käsittelyn heti, jos `IsCrashed` on asetettu. Päivitys- ja pelitapahtumien käsittely päättyy myös, jos aktiivisia käyttäytymiskomponentteja ei ole.
2. Isännän kutsuma `StartEpochTimer()` asettaa arvon `VMData.Current`, täydentää aikavarantoa ja käynnistää [laskentabudjetin valvonnan](limits.md#compute-budget).
3. Isäntä muuntaa argumentit vierasmoduulin käyttämään muotoon, kirjoittaa ne vierasmoduulin muistiin ja kutsuu vientiä.
4. Isännän kutsuma `StopEpochTimer()` vähentää kuluneen ajan aikavarannosta ja jättää ajastinsäikeen odottamaan.

Tässä buildissa CVR sieppaa poikkeuksen `TrapException` vain alustuksen, instanssin luonnin tai deserialisoinnin aikana. Tavallisen tapahtuman aikana syntyneen WASM-suoritusvirheen CVR kirjaa Unityn lokiin merkitsemättä virtuaalikonetta kaatuneeksi.

## Poikkeusten käsittely [#exception-flow]

Sidonnat suorittavat koodinsa `try`/`catch`-rakenteessa, jotta poikkeukset voidaan välittää metodille `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` kirjaa poikkeuksen virheenä lokiin ja etsii poikkeustyypin numeerista tunnistetta käymällä läpi tyypin kantatyypit. Metodi kirjoittaa sitten UTF-8-viestin vierasmoduulin muistiin kutsun `scripting_alloc` avulla ja kutsuu vientiä `scripting_raise_exception(id, msgPtr, msgLen)`. Tässä buildissa `BindingManager.Initialize` rekisteröi ainoastaan `System.Exception`-tyypin tunnisteella 1, joten skripti saa aina yleisen poikkeuksen, joka sisältää isännän viestin. Tunnista skriptissä siepattu poikkeus viestin perusteella.

## Virtuaalikoneen purku [#teardown]

`WasmRuntimeBehaviour` välittää vierasmoduulille tapahtuman `OnDestroy`, jos käyttäytymiskomponentti on määritellyt sen. Sen jälkeen `WasmVM.OnDestroy` asettaa tilan `Disposed`, peruu ruutuajurin, pelitapahtumien, syötteen ja maailman käyttöoikeuksien tilaukset sekä irrottaa isännän tapahtumankäsittelijät. Metodi tyhjentää arvon `VMData.Current`, vapauttaa Store- ja Module-instanssit ja kutsuu lopuksi metodia `WasmNetworkManager.UnregisterVM`. Pelin sulkeutuessa `WasmManager.OnDestroy` vapauttaa molemmat linkittäjät sekä Engine- ja Config-instanssit ja pysäyttää ajastinsäikeen.

Maailman purkamisen yhteydessä `WasmGlobalStateGuards.RestoreAll()` palauttaa myös maailmaskriptien muuttaman globaalin tilan. Tilaa suojaavat toiminnot kuvataan sivulla [Rajoitukset](limits.md#guards).

## Lähde [#source]

| Lähde | Sisältö |
| --- | --- |
| `WasmVM` | Alustus, moduulivälimuisti, tapahtumat, aikavaranto ja purku |
| `WasmRuntimeBehaviour` | Käyttäytymiskomponenttikohtaiset Unityn takaisinkutsut |
| `VMData` | Virtuaalikonekohtaiset tiedot, joita sidonnat lukevat |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Kytkentä sisällön lataukseen ja linkittäjän valinta |

## Aiheesta lisää [#related]

Skriptien käytettävissä olevat tapahtumat löytyvät sivulta [Tapahtumat](events.md). [Arkkitehtuuri](architecture.md) käsittelee järjestelmän rakennetta ja [Käyttöoikeudet](permissions.md) sidontojen mahdollisia poikkeuksia.
