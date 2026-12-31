---
title: Rajapinnan käytännöt
description: "ChilloutVR:n WASM-rajapinnan rakenne: CVR-tyyppien Get- ja Set-metodit, Unity-tyyppien ominaisuudet, tuotavat nimiavaruudet ja listoista saatavat kopiot."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

WASM-rajapinnan CVR-tyypit käyttävät `Get`- ja `Set`-metodeja, kun taas Unity-tyypeillä on Unitysta tutut ominaisuudet. Sivulla kuvataan rajapinnan rakenne, tarvittavat nimiavaruudet, tavallisesta Unity-koodista poikkeavat toimintatavat sekä viime CCK-julkaisuissa muuttuneet nimet. Rajapinta muuttuu edelleen suljetun testauksen aikana, joten tarkista tilanne tältä sivulta, jos aiemmin toiminut kutsu ei enää käänny.

## CVR-tyyppien metodit [#methods-on-cvr-types]

Lähes kaikki pelin tietoja palauttavat CVR-tyyppien (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` ja muut) jäsenet ovat metodeja. Koodista käy siten ilmi, että jokainen kutsu pyytää tietoja peliltä. Lue arvo kerran ruudussa ja tallenna se paikalliseen muuttujaan, jotta samaa lukumetodia ei tarvitse kutsua silmukassa.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

Esimerkki toimii maailman ja propin skripteissä. Avatarin skriptissä `GetUsername()` ja `root.position` aiheuttavat poikkeuksen (katso [Avatarin skriptit](permissions.md#avatar-scripts)).

Muutamia ominaisuuksia on edelleen käytössä. `LocalPlayer.PlayerObject` ja `Networking.Ping` hakevat tiedon peliltä jokaisella lukukerralla. Tyypillä `Portal` on yhä ominaisuudet `Spawner`, `RootObject` ja `RootTransform` metodien `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` ja `IsAnchored()` lisäksi. Tyypillä `World` on metodi `World.GetCurrentWorld()` sekä ominaisuudet `Name` ja `ContentId`. Pelin nykyisessä buildissa kaikki kolme kuitenkin epäonnistuvat maailmaskripteissä. Peli aiheuttaa `NotImplementedException`-poikkeuksen, jonka skripti saa `WasmRemoteException`-poikkeuksena viestillä `The method or operation is not implemented.`

## Unity-tyyppien ominaisuudet [#properties-on-unity-types]

Sidotuilla Unity-tyypeillä on ennallaan omat ominaisuutensa ja metodinsa, kuten `transform.position`, `rigidbody.mass`, `light.color` ja `text.text` tyypillä `TextMeshProUGUI`. Jokainen käyttökerta on silti kutsu peliin, ja kirjoitusmetodit toimivat vain oman sisällön objekteilla (katso [Skriptin pääsy objekteihin](permissions.md#reading-and-changing)). Kaikilla Unityn jäsenillä ei ole sidontaa. Tarkista jäsen [tyyppiviitteestä](/wasm/api/types/) ennen sen käyttöä.

Arvotyypit, kuten `Vector3`, `Quaternion`, `Color`, `Matrix4x4` ja `Mathf`, toimivat kokonaan moduulin sisällä, joten niillä tehtävät laskutoimitukset eivät edellytä kutsua peliin.

## Tuotavat nimiavaruudet [#namespaces-to-import]

Lisää jokaisen skriptin alkuun sekä `using CVR;` että `using WasmScripting;` ja käytä rajapinnan tyyppejä ilman nimiavaruuden etuliitettä. Osa tyypeistä, esimerkiksi `Networking` ja `SendType`, sijaitsee Unity-editorissa eri nimiavaruudessa kuin moduulissa. Toisessa ympäristössä toimiva täydellinen tyyppinimi ei siksi välttämättä käänny toisessa.

| Tyyppi | Käyttötarkoitus |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` ja vastaava `Span<byte>`-argumentin ottava metodi, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` sekä delegaatti `OnReceiveMessage`. Pelin nykyisessä buildissa `GetServerStartTime()` palauttaa arvon 0, joten `GetServerUptime()` palauttaa nykyisen Unix-ajan millisekunteina, eikä `GetInstanceOwner()` palauta todellista pelaajaa. Katso [Verkkoliikenne](networking.md). |
| `BufferWriter`, `BufferReader` | Verkkoviestien pakkaaminen ja purkaminen. Katso [BufferReader ja BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Vain maailmaskripteissä pelaajan myönnettyä käyttöoikeuden. Katso [Tiedostotallennus](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` ja `CurrentPermissions`. Vain maailmaskripteissä. Katso [Maailman käyttöoikeudet](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Vain maailmaskripteissä. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` ja `GetObjectContext()`, joka palauttaa käännöksen kohteena olleen sisältötyypin ilman kutsua peliin. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Paikallisen pelaajan liikkuminen, painovoima, hyppääminen, teleporttaus ja nopeus. Katso [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Paikallisen pelaajan syötteet ja syötteiden korvaaminen maailmoissa. Katso [CVR:n syötteet](api/cvr-input.md). |

`Avatar` on olemassa sekä tyyppinä `CVR.Avatar` että tyyppinä `UnityEngine.Avatar`. Kun molemmat nimiavaruudet on tuotu, pelkkä `Avatar` aiheuttaa käännösvirheen (`CS0104`). Lisää `using Avatar = CVR.Avatar;` yllä olevan esimerkin tapaan.

## Listojen ja taulukoiden kopiot [#lists-and-arrays-are-copies]

Listan tai taulukon palauttava sidottu jäsen, kuten `Dropdown.options`, `Mesh.vertices` tai `Renderer.materials`, antaa skriptille joka kerta uuden kopion. Kopion muokkaus esimerkiksi kutsulla `dropdown.options.Add(...)` tai lauseella `mesh.vertices[0] = ...` ei muuta mitään pelissä. Lue arvo muuttujaan, muokkaa sitä ja aseta se takaisin (`renderer.materials = mats;`) tai käytä muutokseen tyypin omaa metodia (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Listan sisältämät objektit puolestaan toimivat eri tavalla. Esimerkiksi `Dropdown.OptionData`-alkio on viite alkuperäiseen objektiin, joten alkion muokkaus suoraan toimii.

## Vaikutuksettomat kutsut [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` ja `Debug.DrawRay` kääntyvät, mutta eivät piirrä mitään. Vain maailmoissa käytettävät kutsut kääntyvät propin ja avatarin skripteissä ja palauttavat niissä oletusarvoja (katso [Skriptien suoritus](architecture.md#what-only-world-scripts-can-call)). Osa CCK:n WASM-moduulissa määritellyistä jäsenistä jää pelissä ilman sidontaa, esimerkiksi kaikki tyypin `CVR.CVRClone` jäsenet. Ne on lueteltu sivulla [Puuttuvat rajapinnat](api/not-exposed.md).

## Siirtyneet rajapinnan jäsenet [#names-that-have-moved]

`BufferReaderWriter` on poistunut. Käytä kirjoittamiseen `BufferWriter`-tyyppiä ja lukemiseen `BufferReader`-tyyppiä. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` ja muut liikkumiseen liittyvät kutsut ovat siirtyneet tyyppiin `LocalPlayer.CharacterController`. Aiemmin ominaisuuksina saatavat pelaajatiedot, kuten `player.Username`, luetaan nykyään metodeilla, kuten `player.GetUsername()`.

Käyttäjänimen lukemiseen ei tarvita käyttöoikeutta. Vain `GetUserId()` edellyttää maailman käyttöoikeutta `AccessUserIdentity`, ja ilman sitä metodi palauttaa pelkistä nollista koostuvan tunnisteen.

Jos aiemmin kääntynyt kutsu aiheuttaa esimerkiksi virheen `error CS1061: 'Player' does not contain a definition for 'Username'`, etsi ensin nimen metodimuotoa (`GetUsername()`). Tarkista sitten tyypin sivu [tyyppiviitteestä](/wasm/api/types/) tai liitä skripti [skriptien tarkistimeen](validator.mdx), joka luettelee käytettävissä olevat jäsenet ja ehdottaa lähinnä vastaavaa jäsentä.

## Aiheesta lisää [#related]

Sivulla [CVR-rajapinta](api/cvr-bindings.md) luetellaan kaikki CVR-kutsut ja niiden säännöt, sivulla [WASM-skriptin kirjoittaminen](authoring.md) kuvataan skriptiluokkien säännöt ja sivulla [Skriptin pääsy objekteihin](permissions.md) selitetään, miksi kutsu voi aiheuttaa poikkeuksen.
