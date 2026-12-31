---
title: "02: Kliktæller"
description: En knap i brugerfladen, der øger en tæller i et TextMeshPro-tekstfelt og er knyttet til scriptet via knappens On Click-liste.
tags: [wasm, examples, ui]
source: docs/examples/02_ClickCounter.cs
sourceHash: "c3506eb6581b"
---

I dette eksempel opretter du en knap i verdensrummet, der tæller klik og viser det samlede antal i et TextMeshPro-tekstfelt. Eksemplet viser, hvordan en knap i brugerfladen eller en anden UnityEvent kalder en metode på dit script. Vælg metoden i knappens On Click-liste. Metoden skal være `public` og markeret med `[ExternallyVisible]`. Scriptet er skrevet til en verden og fungerer også på en prop.

## Sceneopsætning [#scene-setup]

1. Opret et `Canvas` i verdenen med World Space som renderingstilstand.
2. Tilføj en `Button` (`UnityEngine.UI.Button`) og et `TextMeshProUGUI`-tekstfelt som underobjekter. Tilføj eventuelt endnu en `Button` til nulstilling.
3. Opret et GameObject, tilføj komponenten `ClickCounter`, og træk tekstfeltet til `Display`.
4. Tilføj en post i knappens liste On Click (), træk GameObject med `ClickCounter` ind, og vælg `ClickCounter > OnClicked`. Gør det samme for nulstillingsknappen med `OnResetClicked`.

Scriptet har ingen reference til knappen. `UnityEngine.UI.Button` er ikke tilgængelig for scripts, så du kan ikke tilføje hændelseslyttere fra koden. Tilknytningen sker i Inspector.

## Kode [#code]

Scriptet kører i en verden eller på en prop.

```csharp
using TMPro;
using UnityEngine;
using WasmScripting;

public partial class ClickCounter : WasmBehaviour
{
    public TextMeshProUGUI display;

    [WasmSerialized] private int count;

    void Start()
    {
        Refresh();
    }

    [ExternallyVisible]
    public void OnClicked()
    {
        count++;
        Refresh();
    }

    [ExternallyVisible]
    public void OnResetClicked()
    {
        count = 0;
        Refresh();
    }

    [ExternallyVisible]
    public void AddAmount(int amount)
    {
        count += amount;
        Refresh();
    }

    [ExternallyVisible]
    public void SetLabel(string label)
    {
        if (display != null) display.text = $"{label}: {count}";
    }

    private void Refresh()
    {
        if (display != null) display.text = $"Clicks: {count}";
    }
}
```

Du kan også hente scriptet som [/assets/examples/02_ClickCounter.cs](/assets/examples/02_ClickCounter.cs).

## Metodekald ved klik [#how-the-click-reaches-your-method]

Under build omlægger CCK alle UnityEvent-poster, der peger på et af dine scripts, så spillet kan kalde metoden ved navn. Unitys Console viser en linje med `[RewireUnityEvents]` for hver post, CCK har behandlet. I spillet kalder et klik derefter metoden på samme måde som enhver anden hændelse.

Der gælder to krav. Metoden skal være `public`, ellers viser Unity den ikke i rullemenuen. Den skal også have `[ExternallyVisible]`. CCK gør kun metoder med den attribut tilgængelige for hændelser, så et klik på en post, hvor metoden mangler attributten, har ingen effekt.

| Metode | Tilknytning |
| --- | --- |
| `OnClicked()`, `OnResetClicked()` | Uden argument. Vælg metoden på listen On Click (). |
| `AddAmount(int)` | Vælg metoden, og indtast tallet i posten (et statisk argument), f.eks. `5`. |
| `SetLabel(string)` | Brug samme fremgangsmåde med en statisk streng som argument. |

En metode kan tage nul argumenter eller ét argument af typen `int`, `float`, `string`, `bool` eller `UnityEngine.Object`. Ud over en statisk værdi, der indtastes i posten, kan argumentet komme fra selve hændelsen, f.eks. en `float` fra On Value Changed på en `Slider` eller en `string` fra et inputfelt. Se alle reglerne under [Hændelser](../events.md#calling-your-methods-from-unity-events).

## Understøttede indholdstyper [#where-it-works]

I en verden er tekstfeltet en del af verdenens scene, så scriptet kan skrive til det. På en prop gælder det samme, så længe tekstfeltet ligger i proppen. Hvis scriptet skriver til `text` på et tekstfelt, der tilhører andet indhold, udløses en undtagelse med en besked om, at målet ikke er dit eget indhold. På en avatar udløser skrivning til tekstfeltet en undtagelse i det aktuelle spilbuild ([Eksempler på avatarscripts](avatar/index.md)).

Tælleren er lokal på hver klient. Hver spiller har sin egen, og andre spillere ser ikke dine klik. [06: Netværkssynkroniseret tæller](06-networked-counter.md) viser, hvordan tælleren deles.

## Afprøvning [#test-it]

Brug Build & Test i CCK's buildpanel. Klik på knappen i spillet med laseren eller musen, se tallet i tekstfeltet stige, og tryk derefter på nulstillingsknappen. Hvis et klik ingen effekt har, skal du kontrollere, at posten i On Click () stadig peger på `ClickCounter`, og at metoden har `[ExternallyVisible]`. Se derefter efter en undtagelse i spillets log ([Spillets log](/logs/)).

## Forslag til afprøvning [#things-to-try]

Tilføj endnu en `TextMeshProUGUI`, der viser tiden siden sidste klik beregnet ud fra `Time.time` i `Update`. Knyt On Value Changed (Single) på en `Slider` til en ny `public` metode med `[ExternallyVisible]` og signaturen `void SetStep(float)`. Vælg den dynamiske post, så skyderens værdi overføres. Hvis tælleren skal bevare værdien mellem sessioner, kan du kombinere eksemplet med [05: Notesblok med fillager](05-file-storage-notepad.md).

[Omlægning af Unity-hændelser](../unity-events-rewiring.md) gennemgår buildtrinnet nærmere.
