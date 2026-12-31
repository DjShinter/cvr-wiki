---
title: API-konventioner
description: "ChilloutVR:s WASM-API: Get- och Set-metoder på CVR-typer, egenskaper på Unity-typer, namnrymder att importera och listor som är kopior."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

CVR-typerna i WASM-API:t använder `Get`- och `Set`-metoder, medan Unity-typerna behåller sina vanliga Unity-egenskaper. Här beskrivs dessa konventioner, vilka namnrymder som behöver importeras, några beteenden som skiljer sig från vanlig Unity-kod och vilka namn som har ändrats i de senaste CCK-utgåvorna. API:t förändras fortfarande under den slutna testningen, så den här sidan kan hjälpa när ett anrop som tidigare gick att kompilera plötsligt ger kompileringsfel.

## Metoder på CVR-typer [#methods-on-cvr-types]

Nästan alla medlemmar på CVR-typerna (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` och övriga) som returnerar data från spelet är metoder. Därmed syns det i koden att varje anrop begär ett svar från spelet. Läs värdet en gång per bildruta och spara det i en lokal variabel i stället för att göra samma läsanrop i en loop.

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

Exemplet fungerar i världs- och propskript. I ett avatarskript kastar `GetUsername()` och `root.position` undantag (se [Avatarskript](permissions.md#avatar-scripts)).

Några egenskaper finns kvar. `LocalPlayer.PlayerObject` och `Networking.Ping` är egenskaper som hämtar ett svar från spelet vid varje läsning. `Portal` har fortfarande `Spawner`, `RootObject` och `RootTransform` som egenskaper vid sidan av metoderna `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` och `IsAnchored()`. `World` har metoden `World.GetCurrentWorld()` och egenskaperna `Name` och `ContentId`, men i den aktuella spelbuilden misslyckas alla tre i världsskript. Spelet kastar `NotImplementedException`, som når skriptet som ett `WasmRemoteException` med meddelandet `The method or operation is not implemented.`

## Egenskaper på Unity-typer [#properties-on-unity-types]

Unity-typer med bindningar behåller sina egenskaper och metoder, exempelvis `transform.position`, `rigidbody.mass`, `light.color` och `text.text` på en `TextMeshProUGUI`-komponent. Varje åtkomst innebär fortfarande ett anrop till spelet, och skrivmetoder fungerar bara på objekt som tillhör skriptets eget innehåll (se [Skriptets åtkomst](permissions.md#reading-and-changing)). Alla Unity-medlemmar har inte bindningar. Kontrollera [Typreferensen](/wasm/api/types/) innan en medlem används.

Värdetyper som `Vector3`, `Quaternion`, `Color`, `Matrix4x4` och `Mathf` hanteras helt inom modulen, så beräkningar med dem kräver inga anrop till spelet.

## Import av namnrymder [#namespaces-to-import]

Inled varje skript med både `using CVR;` och `using WasmScripting;` och ange API-typerna utan namnrymdsprefix. Vissa typer finns i en annan namnrymd i Unity-redigeraren än i modulen, till exempel `Networking` och `SendType`. Ett fullständigt kvalificerat namn som fungerar på det ena stället kan därför ge kompileringsfel på det andra.

| Typ | Användning |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` och motsvarande med `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` och delegaten `OnReceiveMessage`. I den aktuella spelbuilden returnerar `GetServerStartTime()` värdet 0, så `GetServerUptime()` ger bara aktuell Unix-tid i millisekunder, och `GetInstanceOwner()` returnerar ingen faktisk spelare. Se [Nätverk](networking.md). |
| `BufferWriter`, `BufferReader` | Packning och uppackning av nätverksmeddelanden. Se [BufferReader och BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Bara i världsskript efter att spelaren har gett sitt tillstånd. Se [Fillagring](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` och `CurrentPermissions`. Bara i världsskript. Se [Världsbehörigheter](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Bara i världsskript. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` och `GetObjectContext()`, som returnerar den innehållstyp som skriptet byggdes för utan att anropa spelet. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Den lokala spelarens rörelse, gravitation, hopp, teleportering och hastighet. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Den lokala spelarens insignaler och åsidosättning av insignaler i världar. Se [CVR:s insignaler](api/cvr-input.md). |

`Avatar` finns både som `CVR.Avatar` och som `UnityEngine.Avatar`. Om båda namnrymderna har importerats ger ett ensamt `Avatar` kompileringsfel (`CS0104`). Lägg till `using Avatar = CVR.Avatar;` som i exemplet ovan.

## Kopior av listor och arrayer [#lists-and-arrays-are-copies]

När en medlem med bindning returnerar en lista eller array, som `Dropdown.options`, `Mesh.vertices` eller `Renderer.materials`, får skriptet en ny kopia varje gång. Ändringar i kopian, som `dropdown.options.Add(...)` eller `mesh.vertices[0] = ...`, får ingen effekt i spelet. Läs in värdet i en variabel, ändra det och tilldela värdet på nytt (`renderer.materials = mats;`) eller använd typens egen metod för ändringen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Objekten i listan fungerar däremot annorlunda. Ett element som `Dropdown.OptionData` är en referens till det faktiska objektet, så direkta ändringar av det fungerar.

## Anrop utan effekt efter kompilering [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` och `Debug.DrawRay` går att kompilera men ritar ingenting. Anrop som bara fungerar i världar går att kompilera i prop- och avatarskript men returnerar standardvärden där (se [Skriptens körning](architecture.md#what-only-world-scripts-can-call)). Vissa medlemmar deklareras i CCK:s WASM-modul utan att spelet tillhandahåller bindningar för dem, exempelvis alla medlemmar i `CVR.CVRClone`. [API:er som saknas](api/not-exposed.md) listar dem.

## Flyttade och ändrade namn [#names-that-have-moved]

`BufferReaderWriter` har tagits bort. I stället används `BufferWriter` för skrivning och `BufferReader` för läsning. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` och övriga rörelseanrop har flyttats till `LocalPlayer.CharacterController`. Spelardata som tidigare lästes via egenskaper, exempelvis `player.Username`, läses nu via metoder som `player.GetUsername()`.

Användarnamnet kan läsas utan behörighet. Bara `GetUserId()` kräver världsbehörigheten `AccessUserIdentity` och returnerar ett ID med enbart nollor om behörigheten saknas.

Om ett anrop som tidigare gick att kompilera ger ett fel som `error CS1061: 'Player' does not contain a definition for 'Username'`, sök först efter metodformen av namnet (`GetUsername()`). Kontrollera sedan typens sida i [Typreferensen](/wasm/api/types/) eller klistra in skriptet i [Skriptvalideraren](validator.mdx), som listar de medlemmar som finns och föreslår den närmaste motsvarigheten.

## Vidare läsning [#related]

[CVR-API](api/cvr-bindings.md) listar alla CVR-anrop och deras regler, [Skriptarbete i WASM](authoring.md) beskriver reglerna för skriptklasser och [Skriptets åtkomst](permissions.md) förklarar varför anrop kan kasta undantag.
