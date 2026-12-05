---
title: "Guide till propskript"
description: "Vilka anrop du kan göra från ett WASM-skript i en prop i CVR, med recept för att sikta från spelarens vy, läsa klick, göra stråltest, köra kod på ägarens klient och synkronisera tillstånd."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "3d8b09ce8629"
---

Propskript använder prop-länkaren för att göra fysiktest och komma åt `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` och `Networking`. Det är lätt att fastna när du ska läsa insignaler. Läsningar via `UnityEngine.Input` ger `0` eller `false` utan felmeddelande, och spelet skickar aldrig `OnMouse*`-händelser till skripten. Sikta med `Camera.main` och använd `GetViewPoint()` som reserv. Läs klick med `CVRInput.InteractRight` (vänster musknapp i skrivbordsläge) och `CVRInput.GripRight` (höger musknapp). Hantera insignalerna bara när `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Allt på den här sidan har kontrollerats mot det nuvarande spelbygget (public-scripting 2026-11-28, bygge 27001621) och CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Avatarskript använder samma prop-länkare, så kolumnen för anrop som bara fungerar i världar gäller även dem. Nästan inget i kolumnen ”Fungerar i en prop” går däremot att köra på en avatar. I det nuvarande spelbygget får avatarskript ingen ägarkontext, så varje medlem som gör en åtkomstkontroll kastar ett undantag. Det gäller alla Unity-medlemmar utom `Debug.Log*`, `Object.ToString` och `Object.GetHashCode`. På avatarer fungerar bara CVR:s läsmetoder som saknar åtkomstkontroll, `Networking` och `WasmUtils.GetOwnerContext`. Se avsnittet om avatarers ägarkontext på [Behörigheter](/wasm/permissions/).

## Vad ”ingenting händer” betyder

`WasmScripting.BindingManager.BindProp` registrerar de bindningar som finns för props. Innan modulen startar fyller `WasmScripting.WasmVM` varje import som prop-länkaren saknar med en tom stubb. Stubben returnerar ett nollställt värde, som `0`, `false`, en nollvektor eller en tom sträng. Om anropet returnerar ett objekt får du det råa handtaget `0`. Modulen tolkar bara handtaget `-1` som `null`, så objektet från stubben är inte `null`. Felet uppstår först när du försöker använda objektet. Stubben kastar inget undantag och skriver inget till loggen. Därför ser anropet ut att göra ingenting när du använder en världsfunktion från en prop.

Om en medlem har en bindning men åtkomstkontrollen säger nej kastas `WasmAccessDeniedException` i skriptet, och värden skriver felet till `Player.log`. Se [Kompileringsfel och felsökning](/wasm/errors-and-debugging/).

## Vad som fungerar i props

Med läsningar menas läsmetoder och andra skrivskyddade metoder. De kan användas på alla objekt i scenen utom prefabresurser (åtkomstomfång `Self` eller `ExternalContent`). Med skrivningar menas sättmetoder och andra metoder som ändrar något. De fungerar bara för objekt i din egen prop (åtkomstomfång `Self`). Enskilda medlemmars etiketter hittar du på respektive typsida i [Typreferensen](/wasm/api/types/).

| Typ | Fungerar i en prop | Fungerar bara i världar (stubb i en prop) | Saknar bindning överallt |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Alla fysiktest (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). `IgnoreCollision` kräver att båda berörda colliders finns i din prop. Läsning av `gravity` och övriga inställningar. | Ändra `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (saknas i CCK-modulen, så koden går inte att kompilera) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Var och en gör ett värdanrop. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, alla läsmetoder, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` och övriga omvandlingar. Sättmetoder fungerar bara på kameror i din prop. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, kommandobuffertar | `CVR.CVRCamera` (se [CVR-kameror](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Läsningar på alla scenobjekt (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivningar i din prop (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktorer | Värden och hjälpobjekt (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`) | `new Material(...)`, `new Mesh()`, alla varianter av `new Texture2D(...)`, `new PhysicMaterial(...)` (saknar numera bindning helt), `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. En konstruktor med en stubb returnerar ett objekt med handtaget `0`. Värdet är inte null, men handtaget pekar inte på något riktigt objekt. | |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` på alla Animator-komponenter i scenen. `SetFloat`, `SetBool`, `SetTrigger` på Animator-komponenter i din prop. | | |
| `UnityEngine.Input` | | Alla medlemmar. De returnerar `0`, `false` eller en tom sträng. | |
| `CVR.CVRInput` | Alla läsningar (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Se undantagen på [CVR:s insignaler](/wasm/api/cvr-input/). | `Set*`-metoderna ändrar bara din egen kopia. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` och `SetOriginRotation` har bindningar men kastar `NotImplementedException`. |
| `CVR.AvatarPoint` | Alla tio läsmetoder (se [CVR:s värdfunktioner](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` fungerar bara på klienten för spelaren som spawnade propen. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-händelser | `Start`, `Update`, `FixedUpdate`, utlösar- och kollisionshändelser, `OnInputReady` samt spelar- och prophändelser | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` och övriga `OnMouse*`-händelser skickas aldrig (se [Händelser](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Alla medlemmar | |

Överlagringarna som tar en stråle fungerar också. Både `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` och varianterna med startpunkt och riktning finns. `Ray` och `RaycastHit` är vanliga strukturer som kopieras via det linjära minnet. Alla fysiktest som tar `QueryTriggerInteraction` i Unity tar också emot värdet här och skickar det vidare oförändrat.

## Sikta från spelarens vy

`Camera.main` har en bindning för props och returnerar spelets huvudkamera, alltså den lokala spelarens vy. Spelet riktar sin egen pekare i skrivbordsläge med `Camera.main` (`ABI_RC.Core.InteractionSystem.ControllerRay`). I det läget går kamerans framåtvektor genom hårkorset. Kameran ligger utanför din prop och har därför åtkomstomfånget `ExternalContent`. Du kan läsa `transform.position` och `transform.forward`, men om du försöker ändra något på kameran kastas ett undantag.

Reservlösningen är `LocalPlayer.PlayerObject.GetViewPoint()`, en transformkomponent som ligger vid avatarens blickpunkt och har huvudbenet som förälder. Framåtvektorn följer alltså huvudbenets rotation. Om huvudbenets vertikala vinkel motsvarar skrivbordskamerans exakt beror på avataren och IK och har ännu inte verifierats. Utan en humanoid avatar hamnar blickpunkten 1,6 m ovanför spelarens rotobjekt. Den pekar rakt fram i rotobjektets riktning utan vertikal lutning. Använd `Camera.main` när siktet måste stämma med hårkorset.

```csharp
bool GetAim(out Vector3 origin, out Vector3 forward)
{
    Camera cam = Camera.main;
    if (cam != null)
    {
        Transform t = cam.transform;
        origin = t.position;
        forward = t.forward;
        return true;
    }
    Player me = LocalPlayer.PlayerObject;
    AvatarPoint view = me != null ? me.GetViewPoint() : null;
    if (view != null)
    {
        origin = view.GetPointPosition();
        forward = view.GetPointForward();
        return true;
    }
    origin = forward = Vector3.zero;
    return false;
}
```

## Läs klick i skrivbordsläge och i VR

I skrivbordsläge kopplar spelets standardbindningar vänster musknapp till Interact och höger musknapp till Grab (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, med åtgärderna från `DesktopControls`). Knapparna styr `CVRInput.InteractRight` och `CVRInput.GripRight` samt bitarna `CVRButton.InteractRight` och `CVRButton.GripRight`. I VR kommer samma värden från höger handkontrolls avtryckare och greppknapp. `CVRInput` skrivs till varje virtuell maskin, även för props, en gång per uppdatering av insignalerna.

Upptäck knapptryckningar genom att jämföra knappens tillstånd i den aktuella bildrutan med tillståndet i den föregående. I den nuvarande CCK-modulen returnerar både `WasPressedThisFrame` och `WasReleasedThisFrame` true vid varje ändring, så de kan inte skilja på om du trycker ned knappen eller släpper den (se [CVR:s insignaler](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` saknar flaggor för om en meny är öppen eller om användaren skriver. Om du behöver ignorera klick som är avsedda för en meny kan du lägga en `CVRParameterStream` i propen som skriver `IsAnyMenuOpen`, `ChatBoxIsTyping` och `GrippedObjectRight` till en Animator. Läs sedan av dem i skriptet med `Animator.GetFloat`. Samma parameterström kan också skriva `TriggerRightValue` och `GripRightValue`. Spelet hämtar de värdena från samma fält i inmatningshanteraren som `CVRInput.InteractRight` och `CVRInput.GripRight`. Det är ännu inte bekräftat om spelet redan nollställer insignalerna när en meny har fokus.

`UnityEngine.Input.GetMouseButton` gör ingenting i en prop. Prop-länkaren binder inga medlemmar i `Input`, så anropet returnerar alltid `false`.

## Gör stråltest från en prop

Här används delarna tillsammans. Bara kopian hos spelaren som spawnade propen hanterar insignalerna. Siktet följer spelarens vy, och skriptet kontrollerar varje träff innan det går igenom det träffade objektets hierarki.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class ClickPicker : WasmBehaviour
{
    public float range = 300f;
    private bool _isOwner;
    private bool _wasDown;

    void Start()
    {
        _isOwner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
    }

    void Update()
    {
        if (!_isOwner) return;
        bool down = CVRInput.GetButtonDown(CVRButton.InteractRight);
        if (down && !_wasDown) Pick();
        _wasDown = down;
    }

    void Pick()
    {
        if (!GetAim(out Vector3 origin, out Vector3 forward)) return;
        if (!Physics.Raycast(origin, forward, out RaycastHit hit, range, -1, QueryTriggerInteraction.Ignore))
            return;
        Collider c = hit.collider;
        if (!Readable(c)) return;
        bool mine = (WasmUtils.GetScopeContext(c) & CVRScriptScopeContext.Self) != 0;
        Debug.Log("[ClickPicker] hit " + c.gameObject.name + " at " + hit.point + (mine ? " (this prop)" : ""));
    }

    static bool Readable(Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Kontrollen av åtkomstomfånget fångar undantagsfallen. I det nuvarande spelbygget får alla scenobjekt som fortfarande finns kvar, även spelare och spelets egna objekt med taggen `ABI_INTERNAL_OBJECT`, åtkomstomfånget `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Skriptet får därför läsa deras transformkomponenter. Alla läsningar nekas för ett handtag med åtkomstomfånget `None`, som för en prefabresurs. Om en collider förstörs efter träffen kastar nästa anrop på den `WasmInvalidHandleException`, och `GetScopeContext` returnerar `None` för den. Kontrollen kostar ett värdanrop och hindrar en oväntad träff från att kasta ett undantag mitt i inmatningskoden. Skrivningar kräver fortfarande `Self`. Kontrollera därför den biten innan du flyttar det du träffade eller ändrar om det är aktivt.

Spelets uppräkningstyp för åtkomstomfång deklarerar också `GameInternal` (värde 4), men ingen kod i det nuvarande spelbygget tilldelar värdet och värdet har inget namn i CCK-modulens kopia av typen. Vissa propskapare rapporterar åtkomstfel när de försöker komma åt transformkomponenten på en spelare eller ett spelobjekt som träffats av ett stråltest. I det nuvarande spelbygget ger läsningar inget sådant fel. Om du ser det, kontrollera om anropet försökte skriva ett värde eller om objektet redan hade förstörts.

## Kod som bara körs hos ägaren

Ett propskript körs på alla klienter som har laddat propen. `WasmUtils.GetOwnerContext()` returnerar `CVRScriptOwnerContext.Self` på klienten för spelaren som spawnade propen och `Other` på alla andra klienter. Läs insignalerna, flytta propen och skicka meddelanden som bestämmer det gemensamma tillståndet bara när ägarkontexten är `Self`. `Prop.Destroy()` nekas ändå på klienter med `Other`. Alla åtkomstkontroller finns på [Behörigheter](/wasm/permissions/).

## Synkronisera tillstånd för spelare som ansluter senare

Spelets egen synkronisering av props sker separat från skriptens nätverkstrafik och belastar inte skriptet. Det är ännu inte verifierat i koden om synkroniseringen fångar upp ett rotobjekt som bara flyttas av ditt skript. Skapare rapporterar att det fungerar när propen även kör en `CVRParameterStream` på klienten för spelaren som spawnade den. Testa därför i en instans innan du förlitar dig på det.

Allt annat som skriptet bestämmer, till exempel ett val, en poängställning eller en ordningsföljd, stannar lokalt tills du skickar det med `Networking.SendMessage`. Varje virtuell maskin för en prop har en egen budget på 8 KB/s över tid, upp till 32 KB i en sändningstopp och en kö på 256 KB. Värden sparar ingen historik, så en klient som laddar propen senare får inga tidigare meddelanden. Låt den kopian begära det aktuella tillståndet i `Start` från spelaren som spawnade propen, som i exemplet [Tärningskast](/wasm/examples/prop/dice-roller/). På [Nätverk](/wasm/networking/#props) finns detaljerna och reglerna för när meddelanden kasseras utan felmeddelande.

## Varför ett anrop inte gör något och inget fel visas

Gå igenom de troligaste orsakerna i den här ordningen.

1. Anropet fungerar bara i världar, så prop-länkaren ger det en stubb (`Input`, sättmetoden för `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Händelsen skickas aldrig (`OnMouse*`).
3. Sättmetoden riktar sig till ett objekt utanför din prop. Då kastas ett undantag. Leta efter det i `Player.log`.
4. Meddelandet kasserades för att nätverksbudgeten tog slut (`Networking.WillMessageBeDropped` ger besked i förväg).
5. Koden körs på en kopia hos en spelare som inte spawnade propen, så ägarkontrollen avslutar anropet i förtid.

Om felet uppstår vid bygget, se [Felsökning](/wasm/troubleshooting/).

## Kostnad per bildruta

En virtuell maskin för en prop får 2 till 50 ms per anrop ur en pott på 500 ms som fylls på med 50 ms per sekund (se [Begränsningar](/wasm/limits/)). Varje Unity-medlem gör ett värdanrop, även varje läsmetod på `RaycastHit`. Läs därför `hit.point` en gång och spara det i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` och `OverlapCapsule` allokerar en ny array vid varje anrop. Det finns ingen NonAlloc-variant för överlappningstest, så kör dem med en timer när du kan undvika att göra dem varje bildruta. För många träffar per bildruta finns bindningar till `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` och `CapsuleCastNonAlloc`.

Cacha `Camera.main`, `LocalPlayer.PlayerObject` och blickpunkten, men hämta om dem varje eller varannan sekund. Huvudkameran kan bytas ut när spelaren växlar mellan skrivbordsläge och VR. På [Prestanda](/wasm/performance/) finns hela kostnadsmodellen.

## Relaterat

[Exempel för propkontexten](/wasm/examples/prop/) visar vad som fungerar i props och vad du bör undvika. I [Bindningsöversikten](/wasm/api/bindings-surface/) kan du söka bland alla medlemmar. På [Skriv WASM-skript med AI-stöd](/wasm/ai-assisted-authoring/) hittar du ett underlag för kodassistenter.
