---
title: "Guide till propskript"
description: "WASM-propskript i ChilloutVR: möjligheter, ägare, vad som händer när spelaren som spawnade propen lämnar, exempel på sikte, klick, stråltest och synk."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "a3f527bf71e1"
---

Ett propskript körs på varje klient där propen är inläst och skriptkörning tillåts (som standard hos spelaren som spawnade propen och spelarens vänner). Skriptet har tillgång till fysiktest, `Camera.main`, spelarens vypunkt, `CVRInput` och `Networking` och får ändra objekt i den egna propen. Insignaler är en vanlig fallgrop eftersom läsningar från `UnityEngine.Input` ger `0` eller `false` utan felmeddelande och spelet aldrig skickar `OnMouse*`-händelser till skript. Ett fungerande sätt är att utgå från `Camera.main` för siktet, med `GetViewPoint()` som reserv, läsa klick via `CVRInput.InteractRight` (vänster musknapp i skrivbordsläge) och `CVRInput.GripRight` (höger musknapp) och bara hantera insignaler på skriptkopian hos spelaren som spawnade propen.

Uppgifterna på sidan är kontrollerade mot nuvarande spelbuild (public-scripting 2026-12-31, build 27800895) och CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Avatarskript har tillgång till samma anrop som propskript, men nuvarande spelbuild ger dem ingen ägare. Nästan alla Unity-anrop i avatarskript kastar därför undantag (bara `Debug.Log*`, `Object.ToString` och `Object.GetHashCode` fungerar). Utöver dessa fungerar bara CVR:s läsmetoder, `Networking` och `WasmUtils.GetOwnerContext` (se [Behörigheter](/wasm/permissions/)).

## Propens ägare [#who-owns-a-prop]

`WasmUtils.GetOwnerContext()` anger var varje skriptkopia körs.

| Skriptkopia | `GetOwnerContext()` | Tillåtna åtgärder |
| --- | --- | --- |
| Klienten hos spelaren som spawnade propen | `CVRScriptOwnerContext.Self` | Allt som beskrivs nedan, inklusive anrop som bara ägaren får göra, som `Prop.Destroy()`. |
| Alla övriga klienter | `CVRScriptOwnerContext.Other` | Samma läsningar och skrivningar på den egna kopian av propen. Anrop som är begränsade till ägaren kastar undantag med meddelandet `requires Self owner context, this script runs as Other`. |

Alla skriptkopior kör `Start`, `Update` och övriga metoder, och varje kopia kan flytta objekt eller ändra om de är aktiva i den lokala kopian av propen. Ändringarna stannar på den klienten om de inte överförs via spelets egen propsynkronisering eller skickas med `Networking`. Läs därför insignaler, ändra gemensamma tillstånd och skicka styrande meddelanden bara från skriptkopian hos spelaren som spawnade propen. Övriga kopior följer de meddelanden som den skickar. `Prop.GetCurrentProp().GetSpawner()` returnerar spelaren som spawnade propen som en `Player`, så övriga kopior kan jämföra meddelandets avsändare med den spelaren.

Ägaren fastställs när en kopia läses in och ändras aldrig under körningen. Det får betydelse när spelaren som spawnade propen lämnar instansen.

## När spelaren som spawnade propen lämnar instansen [#when-the-spawner-leaves]

Spelet tar bort en spelares props när servern begär det. Om en prop finns kvar efter att spelaren som spawnade den har lämnat instansen fortsätter de återstående kopiorna att köras som `Other`. Ingen kopia tar över ägarskapet, kod som kräver att skriptet är ägare upphör att köras på alla klienter och `GetSpawner()` returnerar en spelare som vid jämförelse är lika med `null`. Kopiorna får fortfarande `OnPlayerLeft` för spelaren som spawnade propen, så där går det att stanna propen eller dölja reglage som inte längre har någon funktion.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SpawnerLeft : WasmBehaviour
{
    Player spawner;

    void Start()
    {
        spawner = Prop.GetCurrentProp().GetSpawner();
    }

    public void OnPlayerLeft(Player player)
    {
        if (spawner != null && player == spawner)
            Debug.Log("[MyProp] the spawner left, so no copy can change this prop any more");
    }
}
```

## Tillgängliga anrop i props [#what-works-in-a-prop]

Läsningar omfattar läsmetoder och skrivskyddade metoder. De fungerar på alla objekt i scenen utom prefabresurser. Skrivningar omfattar skrivmetoder och andra metoder som ändrar objekt. De fungerar bara på objekt i den egna propen och kastar undantag på andra objekt. Ett anrop som bara fungerar i världar går att kompilera och läsa in i en prop men har ingen effekt. Det ger `0`, `false`, ett tomt värde eller ett objekt som inte är `null` men som ger fel vid första användningen, utan att kasta ett undantag eller skriva en loggrad vid anropet. För medlemmar med egna etiketter finns uppgifterna på respektive sida i [Typreferensen](/wasm/api/types/).

| Typ | Tillgängliga anrop i props | Bara i världar (ingen effekt i props) | Ej tillgängligt |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Samtliga fysiktest: `Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`. För `IgnoreCollision` måste båda berörda colliders finnas i den egna propen. Läsning av `gravity` och övriga inställningar | Skrivning till `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (saknas i CCK-modulen, så kompileringen misslyckas) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Varje läsning innebär ett separat anrop till spelet | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, samtliga läsmetoder, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` och övriga omvandlingar. Skrivmetoder bara på kameror i den egna propen | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom`, kommandobuffertar | `CVR.CVRCamera` (se [CVR-kameror](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Läsningar på alla scenobjekt (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`). Skrivningar i den egna propen (`position`, `SetActive`, `SetParent`) | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktorer | Värden och hjälpobjekt: `new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`, samt `new PhysicMaterial(...)` och en texturkonstruktor, `new Texture2D(int width, int height, TextureFormat textureFormat, int mipCount, bool linear, bool createUninitialized, bool ignoreMipmapLimit, string mipmapLimitGroupName)` (ange `false` för `createUninitialized`, eftersom spelet nekar oinitierade texturer) | `new Material(...)`, `new Mesh()`, övriga överlagringar av `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. De ger ett returvärde skilt från `null` trots att inget faktiskt objekt har skapats | |
| `UnityEngine.Rigidbody` | Läsningar på alla fysikkroppar i scenen, även `velocity`, `drag` och `angularDrag`, som spelet kopplar till `linearVelocity`, `linearDamping` respektive `angularDamping` i Unity 6. Skrivningar och `AddForce` på fysikkroppar i den egna propen | | `linearVelocity`, `linearDamping` och övriga namn från Unity 6 (saknas i CCK-modulen, så kompileringen misslyckas) |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` på alla Animator-komponenter i scenen. `SetFloat`, `SetBool`, `SetTrigger` på Animator-komponenter i den egna propen | | |
| `UnityEngine.AudioSource` | `Play`, `Stop`, `PlayOneShot`, `PlayClipAtPoint`, samtliga läsmetoder och skrivmetoder som `volume`, `pitch`, `spatialBlend` och `spread` på ljudkällor i den egna propen | Skrivning till `priority` och `spatialize`. Båda går att läsa | `SetSpatializerFloat` (returnerar `false` för alla innehållstyper) |
| `UnityEngine.Input` | | Samtliga medlemmar. Returnerar `0`, `false` eller en tom sträng | |
| `CVR.CVRInput` | Samtliga läsningar: `InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`. Begränsningarna beskrivs i [CVR:s insignaler](/wasm/api/cvr-input/) | Metoderna i gruppen `Set*` ändrar bara den egna kopian | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | `SetOriginPosition` och `SetOriginRotation` kastar `NotImplementedException` |
| `CVR.AvatarPoint` | Samtliga tio läsmetoder (se [CVR-API](/wasm/api/cvr-bindings/#avatarpoint)) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` bara på klienten hos spelaren som spawnade propen | | |
| `CVR.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-händelser | `Start`, `Update`, `FixedUpdate`, utlösare, kollisioner, `OnInputReady` samt spelar- och prophändelser | | `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` och övriga `OnMouse*`-händelser skickas aldrig (se [Händelser](/wasm/events/#mouse-events)) |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Samtliga medlemmar (se [Världsbehörigheter](world-permissions.md#props-and-avatars)) | |

Även överlagringar som tar en stråle fungerar. Både `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)` och varianter med startpunkt och riktning finns. Samtliga fysiktest som tar `QueryTriggerInteraction` i Unity tar emot argumentet även här och för det vidare oförändrat.

`Player.GetUserId()` finns inte i tabellen eftersom resultatet beror på den aktuella världen. Metoden returnerar riktiga användar-ID:n bara när världen har fått behörighet att använda dem, annars returneras ett ID som består av nollor.

## Sikte utifrån spelarens vy [#aim-from-the-players-view]

`Camera.main` fungerar i props och returnerar spelets huvudkamera, som ger den lokala spelarens vy. Spelet använder kameran för att rikta sin egen pekare i skrivbordsläge, där kamerans framåtvektor går genom hårkorset. Kameran ligger utanför den egna propen, så skriptet får läsa `transform.position` och `transform.forward`, men varje försök att ändra kameran kastar ett undantag.

Reservalternativet är `LocalPlayer.PlayerObject.GetViewPoint()`, en punkt på avatarens huvudben vid avatarens vypunkt. Punktens framåtvektor följer därför huvudbenets rotation. Utan en humanoid avatar används i stället en punkt 1,6 m ovanför spelarens rotobjekt som pekar i rotobjektets framåtriktning utan vertikal lutning. När siktet måste stämma med hårkorset behövs `Camera.main`.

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

## Knapptryckningar i skrivbordsläge och VR [#read-clicks-on-desktop-and-in-vr]

I skrivbordsläge motsvarar vänster musknapp Interact och höger musknapp Grab enligt spelets standardinställningar. Åtgärderna ger värdena i `CVRInput.InteractRight` och `CVRInput.GripRight` samt flaggbitarna `CVRButton.InteractRight` och `CVRButton.GripRight`. I VR hämtas motsvarande värden från avtryckaren och greppknappen på höger handkontroll. Alla skript, även propskript, får nya värden i `CVRInput` vid varje uppdatering av insignalerna.

Skriptet behöver själv identifiera knapptryckningar genom att jämföra den aktuella bildrutan med föregående. I nuvarande CCK-modul returnerar både `WasPressedThisFrame` och `WasReleasedThisFrame` värdet true vid varje ändring, så de kan inte skilja en nedtryckning från ett släpp (se [CVR:s insignaler](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har ingen flagga som visar om en meny är öppen eller om spelaren skriver. För att bortse från klick avsedda för en meny kan en `CVRParameterStream` i propen skriva `IsAnyMenuOpen`, `ChatBoxIsTyping` och `GrippedObjectRight` till en Animator-komponent. Skriptet kan sedan läsa värdena med `Animator.GetFloat`. Samma parameterström kan också skriva `TriggerRightValue` och `GripRightValue`, som hämtas från samma insignaler som `CVRInput.InteractRight` och `CVRInput.GripRight`. Spelet nollställer inte insignalerna när en meny är öppen, så ett klick på en meny når även `CVRInput.InteractRight`.

`UnityEngine.Input.GetMouseButton` har ingen effekt i en prop och returnerar alltid `false`.

## Stråltest från en prop [#raycasting-from-a-prop]

Följande exempel kombinerar delarna. Enbart skriptkopian hos spelaren som spawnade propen hanterar insignaler, siktet utgår från spelarens vy och varje träff kontrolleras innan skriptet följer det träffade objektets hierarki.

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

    static bool Readable(UnityEngine.Object o)
    {
        if (o == null) return false;
        CVRScriptScopeContext s = WasmUtils.GetScopeContext(o);
        return (s & (CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent)) != 0;
    }

    // GetAim from "Aim from the player's view" above
}
```

Skriv ut hela namnet `UnityEngine.Object` som i exemplet. Under byggprocessen lägger CCK till `using System;` och några andra namnrymder i varje skript, så enbart `Object` blir tvetydigt och kompileringen misslyckas.

Kontrollen av åtkomstomfånget fångar upp ovanliga fall. I nuvarande spelbuild rapporterar alla scenobjekt som fortfarande finns, även spelare och spelets egna objekt, `ExternalContent`, så skriptet får läsa deras transformkomponenter. En prefabresurs rapporterar `None` och varje läsning kastar ett undantag. En collider som förstörts efter träffen rapporterar fortfarande sitt tidigare åtkomstomfång från `GetScopeContext`. Nästa anrop på den kastar ett undantag (loggen anger `NullReferenceException`). `o == null` är sant för ett förstört objekt, vilket är anledningen till att `Readable` kontrollerar detta först. Kontrollen kostar ett anrop och hindrar oväntade träffar från att orsaka undantag mitt i koden som hanterar insignaler. Skrivningar kräver fortfarande `Self`, så kontrollera den biten innan det träffade objektet flyttas eller dess aktiva tillstånd ändras.

Vissa propskapare rapporterar åtkomstfel vid anrop till transformkomponenten på en spelare eller ett spelobjekt som träffats av ett stråltest. Nuvarande spelbuild ger inte detta fel vid läsning. Om det uppstår, kontrollera om anropet var en skrivning. Ett objekt som har förstörts efter träffen ger i stället `NullReferenceException`.

## Synkronisering och spelare som ansluter senare [#syncing-state-and-late-joiners]

Spelets egen propsynkronisering är skild från skriptens nätverkstrafik och kostar inget för skriptet. Innan skriptet förlitar sig på att den överför rörelser som skriptet utför bör beteendet kontrolleras med två klienter. Om andra spelare måste se var propen befinner sig kan positionen även skickas direkt med `Networking`.

Andra tillstånd som skriptet bestämmer (ett val, en poängställning, en ordningsföljd) stannar på en klient tills de skickas med `Networking.SendMessage`. Varje spawnad prop har en egen budget på 8 KB/s över tid, med sändningstoppar på upp till 32 KB och en kö på 256 KB. Meddelandena når bara kopiorna av just den spawnade propen. Inga meddelanden skickas på nytt, så en klient som läser in propen senare får inga tidigare meddelanden. Låt den nya kopian begära aktuellt tillstånd i `Start` från spelaren som spawnade propen och låt den spelarens skriptkopia ta emot förfrågningar och svara avsändaren. [Nätverk](networking.md#late-joiners) innehåller ett fullständigt propexempel och [Tärningskast](/wasm/examples/prop/dice-roller/) gör samma sak i ett större skript.

## Varför får anropet ingen effekt och varför loggas inget? [#why-a-call-silently-does-nothing]

Gå igenom de tänkbara orsakerna i följande ordning.

1. Kontrollera om anropet bara fungerar i världar och därmed saknar effekt i props (`Input`, skrivmetoden för `Physics.gravity`, skrivmetoderna för `AudioSource.priority` och `spatialize`, `Instantiate`, `new Material(...)`, `FileStorage`) eller saknas helt i spelet (`AudioSource.SetSpatializerFloat`).
2. Kontrollera om händelsen aldrig skickas (`OnMouse*`).
3. Kontrollera om skrivmetodens mål är ett objekt utanför den egna propen. Det kastar ett undantag, så leta i `Player.log`.
4. Kontrollera om meddelandet kasserades på grund av nätverksgränserna (`Networking.WillMessageBeDropped` ger besked i förväg).
5. Kontrollera om koden körs på en kopia där ägarkontrollen avbryter körningen i förtid, eller om spelaren som spawnade propen har lämnat instansen och ingen kopia längre är ägare.

Problem under byggprocessen behandlas i [Felsökning](/wasm/troubleshooting/).

## Kostnad per bildruta [#cost-per-frame]

Ett propskript får mellan 2 och 50 ms per anrop ur en tidspott på 500 ms som fylls på med 50 ms per sekund (se [Begränsningar](/wasm/limits/)). Varje åtkomst till en Unity-medlem innebär ett anrop till spelet, även för läsmetoderna i `RaycastHit`. Läs därför `hit.point` en gång och spara värdet i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` och `OverlapCapsule` allokerar en ny array vid varje anrop och saknar NonAlloc-varianter här. Styr därför anropen med en tidtagare när de inte behöver göras varje bildruta. För test med många träffar per bildruta fungerar `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` och `CapsuleCastNonAlloc`.

Cacha `Camera.main`, `LocalPlayer.PlayerObject` och vypunkten, men uppdatera referenserna varje eller varannan sekund, eftersom huvudkameran kan bytas ut när spelaren växlar mellan skrivbordsläge och VR. Mer information finns i [Prestanda](/wasm/performance/).

## Test av propskript [#testing-a-prop-script]

CCK:s testläge i Unity-redigeraren kör alla skript som ägare. Där är `GetOwnerContext()` alltid `Self`, så koden för övriga kopior körs aldrig. Testa de delarna i spelet med den uppladdade propen och en andra klient med ett annat konto i samma instans. Kontona måste vara vänner eller filtret Scripts för props på det andra kontot vara inställt på Show, eftersom standardfiltret innebär att en klient hos en obekant spelare saknar en kopia av propens skript.

1. Spawna propen på den första klienten och kontrollera att den andra klientens kopia följer spelaren som spawnade propen.
2. Spawna propen innan den andra klienten ansluter och kontrollera att den nya kopian begär och får det aktuella tillståndet.
3. Lämna instansen med spelaren som spawnade propen medan den andra klienten fortfarande har propen, om skriptet hanterar att spelaren lämnar instansen.

Logga `WasmUtils.GetOwnerContext()` i `Start` med en tagg, så att det framgår i varje klients `Player.log` vilken skriptkopia som kördes.

## Vidare läsning [#related]

[WASM-exempel för props](/wasm/examples/prop/) visar fungerande arbetssätt och sådana som bör undvikas. Samtliga medlemmar finns i den sökbara [Bindningsöversikten](/wasm/api/bindings-surface/), [Nätverk](networking.md) beskriver meddelanden mellan kopiorna och [AI-stöd för WASM-skript](/wasm/ai-assisted-authoring/) innehåller ett underlag för kodassistenter.
