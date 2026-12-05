---
title: Ajonaikainen elinkaari
description: Miten CVR:n WASM-skripti ladataan WasmVMAnchor-komponentista, miten isäntä välittää sille tapahtumia ja miten skripti puretaan.
tags: [wasm, lifecycle]
source: "WasmScripting.WasmVM (Assembly-CSharp.dll)"
sourceHash: "a866cb8f0407"
---

Skriptin elinkaari alkaa sisältöjuuren `WasmVMAnchor`-komponentista, jossa on käännetty `WasmModuleAsset`. Kun sisältö latautuu, CVR lisää `WasmVM`-komponentin, lataa tai kääntää moduulin ja luo siitä instanssin maailman tai esineen linkittäjällä. Sitten se kutsuu vientejä `scripting_create_instance` ja `scripting_deserialize_instance` jokaiselle käyttäytymiskomponentille. Tämän jälkeen isäntä välittää Unityn tapahtumat, fysiikkatapahtumat ja pelitapahtumat skriptille kutsumalla `scripting_call_*`-vientejä.

## Vaiheet

1. Koonti. [Koontiprosessi](build-pipeline.md) kääntää C#-koodisi tiedostoon `Assets/WasmModule.wasm`, korvaa jokaisen `WasmBehaviour`-komponentin `WasmRuntimeBehaviour`-komponentilla ja täyttää `WasmVMAnchor`-komponentin kentät (`behaviourInfos`, `moduleAsset`, `definedGameEvents` ja `bindingVersion`).
2. Sisällön lataus. `WasmScriptingBridge` kytkeytyy kahteen latauspolkuun. Esineille ja avatareille sisällönlataajan tehtävä `SetupWasmOnGameObject` ajaa metodin `WasmVM.Setup` linkittäjällä `WasmManager.PropLinker`. Maailmassa skenen lataustapahtuman jälkeen ajetaan `SetupWasmInScene` linkittäjällä `WasmManager.WorldLinker` kaikille maailman suodatuksessa kerätyille `WasmRuntimeBehaviour`-komponenteille.
3. Virtuaalikoneen alustus. Moduuli ladataan, Store-instanssi ja moduuli-instanssi luodaan, alustusviennit ajetaan ja jokainen käyttäytymiskomponentti luodaan ja deserialisoidaan.
4. Tapahtumien välitys. Unityn takaisinkutsut komponenteissa `WasmVM` ja `WasmRuntimeBehaviour` sekä CVR:n pelitapahtumat johtavat kutsuun vierasmoduulissa.
5. Purku. `WasmVM.OnDestroy` vapauttaa Store-instanssin ja Module-instanssin. Pelin sulkeutuessa `WasmManager.OnDestroy` vapauttaa linkittäjät sekä Engine- ja Config-instanssit.

Jos maailma käsitellään liian myöhään (`FilteredInCVRWorldAwake` on epätosi), latauksen välittäjä kirjoittaa lokiin "World processing was done late, WASM will not be available for this world." ja ohittaa alustuksen kokonaan.

## Virtuaalikoneen alustus

Alla on `WasmVM.Setup` lyhennettynä. Se kuuluu luokkaan `WasmVM`.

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

Esineiden ja avatarien moduulit ladataan ja tyngät lisätään sisällönlataajan työtehtävässä. Instanssin luonti ja kaikki kutsut vierasmoduuliin tehdään pääsäikeessä. Jos alustuksessa tapahtuu poikkeus, se kirjataan lokiin ja virtuaalikone merkitään kaatuneeksi asettamalla `IsCrashed`.

### Moduulivälimuisti

`LoadCachedWasmModule` laskee moduulin tavuista FNV-1a-tiivisteen ja etsii serialisoitua moduulia sisällön välimuistipolusta. Jos moduuli löytyy, metodi lataa sen kutsulla `Module.DeserializeFile`. Winen tai Protonin kautta ajettava peliasiakas lataa moduulin tavutaulukosta kutsulla `Module.Deserialize`. Jos moduulia ei löydy, metodi kääntää sen kutsulla `Module.FromBytes` ja tallentaa kutsun `module.Serialize()` tuloksen välimuistiin. Moduuli käännetään myös silloin, kun välimuistin lukeminen epäonnistuu.

### Tynkien lisääminen

`FillNonLinkedWithEmptyStubs` käy läpi moduulin funktiotuonnit ja lisää jokaiselle linkittäjästä puuttuvalle tuonnille tyngän, joka nollaa palautusarvot. Siksi esinemoduuli latautuu, vaikka se tuo vain maailmoille tarkoitetun funktion. Samasta syystä uudemmalla CCK:lla koottu moduuli toimii vanhemmassakin peliasiakkaassa.

## Käyttäytymiskomponentin instanssin luonti

```csharp
long handle = _data.AccessManager.FromObject(behaviour, CVRScriptScopeContext.Self, overrideScope: true);
_createInstance(handle, behaviour.info.behaviourId);

int state = behaviour.serializationData.MarshalSerializedObject(_data);
_deserializeInstance(handle, state);
```

`behaviourId` on käyttäytymiskomponentin luokan indeksi koonnissa. `WasmBuildProcessor` järjestää luokat nimen FNV-1a-tiivisteen mukaan ja numeroi ne nollasta alkaen. Vierasmoduuli luo tunnisteen perusteella oikean aliluokan instanssin. Kumman tahansa kutsun WASM-suoritusvirhe tuottaa lokiviestin "WasmVM threw a trap exception", asettaa lipun `IsCrashed` ja poistaa `WasmVM`-komponentin käytöstä.

Jos käyttäytymiskomponentti lisätään ajon aikana kutsulla `WasmUtils.AddWasmBehaviour`, se alustetaan metodilla `WasmRuntimeBehaviour.LateInitialize`.

## Tapahtumaviennit

`WasmVM.InitializeEvents` hakee seuraavat vierasmoduulin viennit kerran ja tallentaa ne välimuistiin.

### Unityn elinkaari

Käyttäytymiskomponenttikohtaiset tapahtumat (`Awake`, `Start`, `OnEnable`, `OnDisable`, `OnDestroy`, renderöinti- ja hiiritapahtumat sekä muut) kulkevat yhden viennin kautta. Viennissä `scripting_call_event(handle, scriptEventId)` argumentti `scriptEventId` tulee luettelotyypistä `WasmScripting.Enums.ScriptEvent`.

Päivitystapahtumissa yksi kutsu välitetään kaikille aktiivisille käyttäytymiskomponenteille.

| Vierasmoduulin vienti | Kutsuja |
| --- | --- |
| `scripting_call_update(behavioursPtr, count)` | `WasmVM.Update` |
| `scripting_call_post_update(...)` | `CVRFrameDriver.OnPostUpdate` |
| `scripting_call_late_update(...)` | `WasmVM.LateUpdate` |
| `scripting_call_post_late_update(...)` | `CVRFrameDriver.OnPostLateUpdate` |
| `scripting_call_fixed_update(...)` | `WasmVM.FixedUpdate` |
| `scripting_call_post_fixed_update(...)` | `CVRFrameDriver.OnPostFixedUpdate` |

`behavioursPtr` osoittaa käyttäytymiskomponenttien kahvat sisältävään `long[count]`-taulukkoon, jonka isäntä varaa vierasmoduulin muistista jokaista kutsua varten.

### Fysiikka

| Vierasmoduulin vienti | Merkitys |
| --- | --- |
| `scripting_call_on_collision_enter(handle, collisionHandle)` | `OnCollisionEnter` |
| `scripting_call_on_collision_stay(handle, collisionHandle)` | `OnCollisionStay` |
| `scripting_call_on_collision_exit(handle, collisionHandle)` | `OnCollisionExit` |
| `scripting_call_on_trigger_enter(handle, colliderHandle, colliderTypeId)` | `OnTriggerEnter` |
| `scripting_call_on_trigger_stay(handle, colliderHandle, colliderTypeId)` | `OnTriggerStay` |
| `scripting_call_on_trigger_exit(handle, colliderHandle, colliderTypeId)` | `OnTriggerExit` |

`colliderTypeId` tulee `TypeMap`-tyyppikartasta, joten vierasmoduuli voi luoda törmäyttimen konkreettista tyyppiä vastaavan kääreen.

### Skriptitapahtumat

Uudelleenohjatut UnityEvents-tapahtumat ja `TriggerScriptEvent` käyttävät seuraavia vientejä.

| Vierasmoduulin vienti | Argumentti |
| --- | --- |
| `scripting_call_trigger_script_event(handle, namePtr, nameLen)` | Ei argumenttia |
| `scripting_call_trigger_script_event_string(handle, namePtr, nameLen, argPtr, argLen)` | Merkkijono |
| `scripting_call_trigger_script_event_int(handle, namePtr, nameLen, value)` | Kokonaisluku |
| `scripting_call_trigger_script_event_float(handle, namePtr, nameLen, value)` | Liukuluku |
| `scripting_call_trigger_script_event_bool(handle, namePtr, nameLen, value)` | Totuusarvo i32-muodossa |
| `scripting_call_trigger_script_event_object(handle, namePtr, nameLen, objHandle, objTypeId)` | Kääreeseen pakattu objekti |
| `scripting_call_on_delegate_invoke(delegateId, argsPtr)` | Isännän tapahtumatilaukset |

### Pelitapahtumat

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

Isäntä tilaa pelitapahtuman vain, jos jokin moduulin käyttäytymiskomponentti määrittelee sen (`WasmVMAnchor.definedGameEvents`). Kaikki skripteille tarjolla olevat tapahtumat on lueteltu sivulla [Tapahtumat](events.md).

## Kutsun vaiheet

Jokainen tapahtuma välitetään samassa neljässä vaiheessa.

1. Palaa heti, jos `IsCrashed` on asetettu. Palaa päivitys- ja pelitapahtumien kohdalla myös, jos yksikään käyttäytymiskomponentti ei ole aktiivinen.
2. Kutsu `StartEpochTimer()`. Se asettaa `VMData.Current`-arvon, täydentää aikavarantoa ja ottaa laskentabudjetin valvonnan käyttöön. Katso [Rajoitukset](limits.md#compute-budget).
3. Muunna argumentit vierasmoduulin muistiin sopivaan muotoon, kirjoita ne sinne ja kutsu vientiä.
4. Kutsu `StopEpochTimer()`. Se vähentää käytetyn ajan aikavarannosta ja siirtää ajastinsäikeen odottamaan.

Tässä koontiversiossa `TrapException` otetaan kiinni vain alustuksessa, instanssin luonnissa ja deserialisoinnissa. Tavallisen tapahtuman WASM-suoritusvirhe kirjataan Unityn lokiin, mutta virtuaalikonetta ei merkitä kaatuneeksi.

## Poikkeusten käsittely

Jokainen sidonta suorittaa koodinsa `try`/`catch`-rakenteessa ja välittää poikkeukset metodille `WasmBindingUtils.RaiseException`.

```csharp
catch (Exception exception) {
    WasmBindingUtils.RaiseException(current, exception, "Transform_set_position_1");
}
```

`RaiseException` kirjaa poikkeuksen virheenä lokiin, etsii poikkeustyypin numeerisen tunnisteen käymällä läpi sen kantatyypit, kirjoittaa UTF-8-viestin vierasmoduulin muistiin kutsulla `scripting_alloc` ja kutsuu vientiä `scripting_raise_exception(id, msgPtr, msgLen)`. Tässä koontiversiossa `BindingManager.Initialize` rekisteröi vain tyypin `System.Exception` tunnisteella 1. Skriptisi saa siis aina yleisen poikkeuksen, joka sisältää isännän viestin. Jos otat poikkeuksen kiinni, tunnista se viestin perusteella.

## Purku

`WasmRuntimeBehaviour` välittää `OnDestroy`-tapahtuman vierasmoduulille, jos käyttäytymiskomponentti on määritellyt sen. Sitten `WasmVM.OnDestroy` asettaa `Disposed`-tilan, peruu ruutuajurin, pelitapahtumien, syötteen ja maailman käyttöoikeuksien tilaukset, irrottaa isännän tapahtumakäsittelijät, tyhjentää arvon `VMData.Current`, vapauttaa Store- ja Module-instanssit ja kutsuu metodia `WasmNetworkManager.UnregisterVM`. Kun peli suljetaan, `WasmManager.OnDestroy` vapauttaa molemmat linkittäjät sekä Engine- ja Config-instanssit ja pysäyttää ajastinsäikeen.

Kun maailma poistetaan muistista, `WasmGlobalStateGuards.RestoreAll()` palauttaa lisäksi maailman skriptien muuttaman globaalin tilan. Katso [Rajoitukset](limits.md#guards).

## Lähde

| Lähde | Sisältö |
| --- | --- |
| `WasmVM` | Alustus, moduulivälimuisti, tapahtumat, aikavaranto ja purku |
| `WasmRuntimeBehaviour` | Käyttäytymiskomponenttikohtaiset Unityn takaisinkutsut |
| `VMData` | Virtuaalikonekohtaiset tiedot, joita sidonnat lukevat |
| `WasmBindingUtils` | `RaiseException` |
| `WasmScriptingBridge` | Kytkentä sisällön lataukseen ja linkittäjän valinta |

## Katso myös

[Tapahtumat](events.md) luettelee skripteille tarjolla olevat tapahtumat. [Arkkitehtuuri](architecture.md) kuvaa järjestelmän rakenteen. [Käyttöoikeudet](permissions.md) kertoo, mitä poikkeuksia sidonta voi aiheuttaa.
