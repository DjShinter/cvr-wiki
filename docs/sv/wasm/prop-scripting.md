---
title: "Guide till propskript"
description: "Anrop för WASM-skript i CVR-props, med exempel på sikte utifrån spelarens vy, avläsning av klick, stråltest, kod på ägarens klient och synkronisering."
tags: [wasm, prop, guide, physics, input, camera]
source: "WasmScripting.BindingManager (Assembly-CSharp.dll)"
sourceHash: "ed310eb22145"
---

Proplänkaren ger propskript tillgång till fysiktest och till `Camera.main`, `Player.GetViewPoint()`, `CVR.CVRInput` och `Networking`. Insignalerna är en vanlig fallgrop eftersom läsningar från `UnityEngine.Input` ger `0` eller `false` utan felmeddelande och spelet aldrig skickar `OnMouse*`-händelser till skripten. En fungerande lösning är att låta siktet utgå från `Camera.main` med `GetViewPoint()` som reserv. Skriptet läser då klick via `CVRInput.InteractRight` (vänster musknapp i skrivbordsläge) och `CVRInput.GripRight` (höger musknapp) och hanterar bara insignalerna när `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`.

Uppgifterna på sidan är kontrollerade mot den nuvarande spelbuilden (public-scripting 2026-12-08, build-ID 27217775, den stabila versionen 2026.4.0 med skriptstöd) och CCK 4.0.3-Preview.2-WASM (WASM-modul 0.0.86). Eftersom avatarskript använder samma proplänkare omfattas de också av begränsningarna i kolumnen ”Bindningar enbart för världar”. Nästan alla anrop i kolumnen ”Tillgängliga anrop i props” misslyckas på en avatar, eftersom avatarskript saknar ägarkontext i den här spelbuilden och varje medlem med åtkomstkontroll därför kastar ett undantag. Det gäller alla Unity-medlemmar utom `Debug.Log*`, `Object.ToString` och `Object.GetHashCode`. På avatarer fungerar bara de CVR-läsmetoder som saknar åtkomstkontroll, `Networking` och `WasmUtils.GetOwnerContext` (se avsnittet om avatarers ägarkontext i [Behörigheter](/wasm/permissions/)).

## Stubbar och åtkomstfel [#what-does-nothing-means]

`WasmScripting.BindingManager.BindProp` registrerar propskriptens bindningar. För varje import som proplänkaren saknar sätter `WasmScripting.WasmVM` in en tom stubb innan modulen startar. Stubben ger ett nollställt resultat i form av `0`, `false`, en nollvektor eller en tom sträng. För anrop som ska returnera ett objekt ger den det råa handtaget `0`. Modulen tolkar bara handtaget `-1` som `null`, vilket innebär att objektet från stubben inte är `null` och att felet märks först när skriptet försöker använda objektet. Själva stubben kastar inget undantag och skriver inget i loggen, så ett anrop från en prop till en funktion som bara stöds i världar kan se ut att sakna effekt.

Om skriptet anropar en medlem som har en bindning men nekas vid åtkomstkontrollen kastas `WasmAccessDeniedException` i skriptet och värden loggar felet i `Player.log` (se [Kompileringsfel och felsökning](/wasm/errors-and-debugging/)).

## Tillgängliga bindningar för props [#capability-matrix-for-props]

Läsningar omfattar läsmetoder och andra skrivskyddade metoder, som fungerar på alla objekt i scenen utom prefabresurser (åtkomstomfång `Self` eller `ExternalContent`). Skrivningar omfattar skrivmetoder och andra metoder som ändrar objekt och är begränsade till den prop där skriptet körs (åtkomstomfång `Self`). För medlemmar med en egen etikett finns den på respektive sida i [Typreferensen](/wasm/api/types/).

| Typ | Tillgängliga anrop i props | Bindningar enbart för världar (stubbar i props) | Medlemmar utan bindning i någon kontext |
| --- | --- | --- | --- |
| `UnityEngine.Physics` | Samtliga fysiktest (`Raycast`, `RaycastAll`, `RaycastNonAlloc`, `SphereCast*`, `BoxCast*`, `CapsuleCast*`, `Linecast`, `CheckSphere`, `CheckBox`, `CheckCapsule`, `OverlapSphere`, `OverlapBox`, `OverlapCapsule`, `ClosestPoint`, `ComputePenetration`, `GetIgnoreCollision`, `GetIgnoreLayerCollision`, `BakeMesh`). För `IgnoreCollision` måste båda berörda colliders finnas i propen där skriptet körs. `gravity` och övriga inställningar går att läsa. | Skrivning till `Physics.gravity` | `OverlapSphereNonAlloc`, `OverlapBoxNonAlloc`, `OverlapCapsuleNonAlloc`, `IgnoreLayerCollision`, `Simulate`, `SyncTransforms` (kompileringen misslyckas eftersom de saknas i CCK-modulen) |
| `UnityEngine.RaycastHit` | `point`, `normal`, `distance`, `collider`, `transform`, `rigidbody`, `articulationBody`, `triangleIndex`, `barycentricCoordinate`, `textureCoord`, `textureCoord2`, `lightmapCoord`. Varje avläsning innebär ett värdanrop. | | |
| `UnityEngine.Camera` | `Camera.main`, `Camera.current`, `Camera.allCameras`, samtliga läsmetoder, `ScreenPointToRay`, `ViewportPointToRay`, `WorldToScreenPoint` och övriga omvandlingar. En kamera kan bara ändras via skrivmetoderna om den finns i propen där skriptet körs. | `Render`, `RenderWithShader`, `RenderToCubemap`, `CopyFrom` samt kommandobuffertar | `CVR.CVRCamera` (se [CVR-kameror](/wasm/api/cvr-camera/)) |
| `UnityEngine.Transform`, `GameObject` | Skriptet får läsa alla scenobjekt (`position`, `rotation`, `forward`, `parent`, `Find`, `activeSelf`, `GetComponent`) och ändra objekt i den egna propen (`position`, `SetActive`, `SetParent`). | `Object.Instantiate`, `GameObject.AddComponent`, `new GameObject()` | |
| Konstruktorer | Värden och hjälpobjekt (`new MaterialPropertyBlock()`, `new Keyframe(...)`, `new AnimationCurve(...)`, `new Gradient()`, `new NavMeshPath()`). Via spelets kompatibilitetsimporter för Unity 2022 fungerar också `new PhysicMaterial(...)` och överlagringen av `new Texture2D(...)` med åtta argument. | `new Material(...)`, `new Mesh()`, övriga överlagringar av `new Texture2D(...)`, `new RenderTexture(...)`, `new Texture3D(...)`, `new Cubemap(...)`, `new AnimationClip()`, `new GameObject()`. En konstruktor som ersatts av en stubb returnerar ett objekt med handtaget `0`. Returvärdet är därmed skilt från null trots att handtaget inte refererar till ett faktiskt objekt. | |
| `UnityEngine.Rigidbody` | Skriptet kan läsa värden från alla fysikkroppar i scenen, även med `velocity`, `drag` och `angularDrag`, som spelet kopplar till `linearVelocity`, `linearDamping` respektive `angularDamping` i Unity 6. Skrivningar och anrop till `AddForce` är tillåtna på fysikkroppar i den egna propen. | | `linearVelocity`, `linearDamping` och övriga namn från Unity 6 saknas i CCK-modulen, så skript som använder dem går inte att kompilera. |
| `UnityEngine.Animator` | `GetFloat`, `GetBool`, `GetInteger` fungerar på alla Animator-komponenter i scenen, medan `SetFloat`, `SetBool`, `SetTrigger` bara fungerar på Animator-komponenter i skriptets prop. | | |
| `UnityEngine.Input` | | Samtliga medlemmar returnerar `0`, `false` eller en tom sträng. | |
| `CVR.CVRInput` | Samtliga läsningar (`InteractRight`, `GripRight`, `Movement`, `Look`, `GetButtonDown`, `WasButtonDown`). Begränsningarna beskrivs i [CVR:s insignaler](/wasm/api/cvr-input/). | Metoderna i gruppen `Set*` ändrar bara den egna kopian. | |
| `CVR.Player`, `CVR.LocalPlayer` | `LocalPlayer.PlayerObject`, `GetViewPoint`, `GetVoicePoint`, `GetNetworkId`, `GetUsername`, `GetCurrentHeight`, `GetSpawnedProps`, `LocalPlayer.Respawn`, `LocalPlayer.CharacterController` | | Det finns bindningar för `SetOriginPosition` och `SetOriginRotation`, men båda metoderna kastar `NotImplementedException`. |
| `CVR.AvatarPoint` | Samtliga tio läsmetoder, som beskrivs i [CVR:s värdfunktioner](/wasm/api/cvr-bindings/#avatarpoint) | | |
| `CVR.Prop` | `GetCurrentProp`, `GetSpawner`, `GetRootTransform`, `SetCollisionExcludeLayers`. `Destroy` fungerar bara på den klient där propen spawnades. | | |
| `WasmScripting.Networking` | `SendMessage`, `OnReceiveMessage`, `WillMessageBeDropped`, `NetworkCloggedPercentage`, `Ping` | | |
| Unity-händelser | `Start`, `Update`, `FixedUpdate`, händelser från utlösare och kollisioner, `OnInputReady` samt händelser för spelare och props | | Spelet skickar aldrig `OnMouseDown`, `OnMouseUp`, `OnMouseEnter` eller andra `OnMouse*`-händelser (se [Händelser](/wasm/events/#mouse-events)). |
| `CVR.World`, `WorldSettings`, `WorldPermissions`, `FileStorage` | | Samtliga medlemmar | |

Både överlagringar som tar en stråle, till exempel `Physics.Raycast(Ray, out RaycastHit, float, int, QueryTriggerInteraction)`, och varianter som tar en startpunkt och en riktning är tillgängliga. `Ray` och `RaycastHit` är vanliga strukturer som kopieras via det linjära minnet. Alla fysiktest som tar ett värde av typen `QueryTriggerInteraction` i Unity tar emot samma argument i WASM och för det vidare oförändrat.

## Sikte utifrån spelarens vy [#aim-from-the-players-view]

För props finns en bindning till `Camera.main` som ger spelets huvudkamera, det vill säga den lokala spelarens vy. I skrivbordsläge använder spelet `Camera.main` för att rikta sin egen pekare (`ABI_RC.Core.InteractionSystem.ControllerRay`), så kamerans framåtvektor går genom hårkorset. Eftersom kameran ligger utanför skriptets prop har den åtkomstomfånget `ExternalContent`. Skriptet får därför läsa `transform.position` och `transform.forward`, medan varje försök att ändra kameran kastar ett undantag.

Som reserv ger `LocalPlayer.PlayerObject.GetViewPoint()` tillgång till en Transform-komponent vid avatarens vypunkt. Huvudbenet är komponentens förälder, så framåtvektorn följer benets rotation. Om huvudbenet lutar lika mycket i höjdled som kameran i skrivbordsläge beror på avataren och IK, och någon exakt överensstämmelse har ännu inte bekräftats. Utan en humanoid avatar ligger vypunkten i stället 1,6 m ovanför spelarens rotobjekt och pekar i rotobjektets framåtriktning utan vertikal lutning. När siktet måste stämma med hårkorset behövs `Camera.main`.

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

Som standard motsvarar vänster musknapp Interact och höger musknapp Grab i skrivbordsläge (`ABI_RC.Systems.InputManagement.InputModules.CVRInputModule_Mouse`, med åtgärderna från `DesktopControls`). Dessa åtgärder ger värdena i `CVRInput.InteractRight` och `CVRInput.GripRight` samt flaggbitarna `CVRButton.InteractRight` och `CVRButton.GripRight`. I VR hämtas motsvarande värden från avtryckaren och greppknappen på höger handkontroll. Vid varje uppdatering av insignalerna skriver spelet `CVRInput` till alla virtuella maskiner, även dem som kör propskript.

Skriptet behöver jämföra knapptillståndet i den aktuella bildrutan med föregående bildruta för att avgöra när knappen trycks ned. I den nuvarande CCK-modulen ger både `WasPressedThisFrame` och `WasReleasedThisFrame` värdet true vid varje ändring, oavsett om knappen trycks ned eller släpps (se [CVR:s insignaler](/wasm/api/cvr-input/#caveats-in-module-0086)).

```csharp
bool leftDown  = CVRInput.GetButtonDown(CVRButton.InteractRight);   // held now
bool leftPress = leftDown && !CVRInput.WasButtonDown(CVRButton.InteractRight);
bool rightDown = CVRInput.GetButtonDown(CVRButton.GripRight);
```

`CVRInput` har inga flaggor som visar om en meny är öppen eller om spelaren skriver. För att skriptet ska kunna bortse från klick avsedda för en meny kan en `CVRParameterStream` i propen skriva `IsAnyMenuOpen`, `ChatBoxIsTyping` och `GrippedObjectRight` till en Animator-komponent, så att skriptet kan läsa värdena med `Animator.GetFloat`. Samma parameterström kan också skriva `TriggerRightValue` och `GripRightValue`, som spelet hämtar från samma fält i inmatningshanteraren som `CVRInput.InteractRight` och `CVRInput.GripRight`. Det är ännu inte bekräftat om spelet självt nollställer de här insignalerna så länge en meny har fokus.

`UnityEngine.Input.GetMouseButton` saknar effekt i en prop eftersom proplänkaren saknar bindningar för medlemmarna i `Input`. Metoden returnerar därför alltid `false`.

## Stråltest från en prop [#raycasting-from-a-prop]

I exemplet utgår siktet från spelarens vy, och bara skriptkopian hos spelaren som spawnade propen hanterar insignalerna. Skriptet kontrollerar varje träff innan det följer det träffade objektets hierarki.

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

Kontrollen av åtkomstomfånget fångar upp ovanliga träffar. I den nuvarande spelbuilden får alla scenobjekt som fortfarande finns, däribland spelare och spelets egna objekt med taggen `ABI_INTERNAL_OBJECT`, åtkomstomfånget `ExternalContent` (`WasmScripting.WasmAccessManager.GetWrappedObjectScope`). Skriptet kan därför läsa deras Transform-komponenter. Har handtaget däremot åtkomstomfånget `None`, som för en prefabresurs, nekas alla läsningar. Om en collider förstörs efter träffen kastar nästa anrop på den `WasmInvalidHandleException`, och `GetScopeContext` returnerar `None` för collidern. Kontrollen kostar ett värdanrop och hindrar en oväntad träff från att orsaka ett undantag i koden som hanterar insignalerna. Eftersom skrivningar fortfarande kräver `Self` behöver skriptet kontrollera den biten innan det flyttar det träffade objektet eller ändrar om objektet är aktivt.

Spelets uppräkningstyp för åtkomstomfång deklarerar även `GameInternal` (värde 4), men den nuvarande spelbuilden tilldelar aldrig värdet och det saknar namn i CCK-modulens kopia av typen. Vissa propskapare rapporterar åtkomstfel vid anrop till komponenten Transform på en spelare eller ett spelobjekt som har träffats av ett stråltest. Sådana läsningar ger inget åtkomstfel i den nuvarande spelbuilden. Om felet uppstår, kontrollera om anropet försökte ändra ett värde eller om objektet redan hade förstörts.

## Körning på ägarens klient [#owner-only-logic]

Ett propskript körs på varje klient som har läst in propen. `WasmUtils.GetOwnerContext()` ger `CVRScriptOwnerContext.Self` på klienten för spelaren som spawnade propen och `Other` på övriga klienter. Skriptet bör därför bara läsa insignaler, flytta propen och skicka meddelanden som styr det gemensamma tillståndet när ägarkontexten är `Self`. För `Prop.Destroy()` nekar spelet redan anrop från klienter med `Other`. Samtliga kontroller beskrivs i [Behörigheter](/wasm/permissions/).

## Synkronisering och spelare som ansluter senare [#syncing-state-and-late-joiners]

Spelet synkroniserar props separat från skriptens nätverkstrafik, utan kostnad för skriptet. Det är ännu inte bekräftat i koden om synkroniseringen omfattar ett rotobjekt som bara flyttas av skriptet, men skapare rapporterar att det fungerar när propen också kör en `CVRParameterStream` på klienten hos spelaren som spawnade den. Testa beteendet i en instans innan skriptet bygger på att synkroniseringen fungerar så.

Andra tillstånd som skriptet bestämmer, till exempel ett val, en poängställning eller en ordningsföljd, förblir lokala tills de skickas med `Networking.SendMessage`. Varje virtuell maskin för en prop har en egen budget på 8 KB/s över tid, med sändningstoppar på upp till 32 KB och en kö på 256 KB. Eftersom värden inte sparar någon historik får en klient som läser in propen senare inga tidigare meddelanden. Den nya skriptkopian behöver därför begära det aktuella tillståndet i `Start` från spelaren som spawnade propen, som i exemplet [Tärningskast](/wasm/examples/prop/dice-roller/). I [Nätverk](/wasm/networking/#props) beskrivs nätverksbudgeten närmare, inklusive när meddelanden kasseras utan felmeddelande.

## Varför får anropet ingen effekt och varför loggas inget? [#why-a-call-silently-does-nothing]

Felsökningen börjar med de vanligaste orsakerna.

1. Kontrollera om anropet bara fungerar i världar. Proplänkaren ersätter sådana anrop med stubbar (`Input`, skrivmetoden för `Physics.gravity`, `Instantiate`, `new Material(...)`, `FileStorage`).
2. Kontrollera om spelet över huvud taget skickar händelsen. Det skickar aldrig `OnMouse*`.
3. Leta i `Player.log` efter undantaget som kastas om en skrivmetod riktas mot ett objekt utanför skriptets prop.
4. Kontrollera om nätverksbudgeten gjorde att meddelandet kasserades. `Networking.WillMessageBeDropped` ger besked i förväg.
5. Kontrollera om koden körs på en skriptkopia hos en spelare som inte spawnade propen. I så fall avslutar ägarkontrollen anropet i förtid.

Problem som uppstår under byggprocessen behandlas i [Felsökning](/wasm/troubleshooting/).

## Kostnad per bildruta [#cost-per-frame]

Den virtuella maskinen för en prop får mellan 2 och 50 ms per anrop ur en tidspott på 500 ms som fylls på med 50 ms per sekund (se [Begränsningar](/wasm/limits/)). Varje anrop till en Unity-medlem går via värden, även för läsmetoderna på `RaycastHit`, så det räcker att läsa `hit.point` en gång och spara värdet i en lokal variabel. `Physics.OverlapSphere`, `OverlapBox` och `OverlapCapsule` allokerar en ny array vid varje anrop. Eftersom överlappningstesten saknar NonAlloc-varianter kan en timer styra anropen när de inte behöver göras varje bildruta. För test med många träffar per bildruta finns bindningar till `RaycastNonAlloc`, `SphereCastNonAlloc`, `BoxCastNonAlloc` och `CapsuleCastNonAlloc`.

Cacha `Camera.main`, `LocalPlayer.PlayerObject` och vypunkten och uppdatera värdena varje eller varannan sekund, eftersom huvudkameran kan bytas ut när spelaren växlar mellan skrivbordsläge och VR. Hela kostnadsmodellen beskrivs i [Prestanda](/wasm/performance/).

## Vidare läsning [#related]

[WASM-exempel för props](/wasm/examples/prop/) visar vilka arbetssätt som fungerar och vilka som bör undvikas. Samtliga medlemmar finns i den sökbara [Bindningsöversikten](/wasm/api/bindings-surface/), och [AI-stöd för WASM-skript](/wasm/ai-assisted-authoring/) innehåller ett underlag för kodassistenter.
