---
title: "Kakaibang Cube"
description: "Script ng prop na nagpapaikot sa cube sa random na axis at naglilipat nito sa random na puwestong malapit kada 10 segundo."
tags: [lua, example]
sourceHash: "c2ffbb3623db"
---

Umiikot ang prop sa random na axis, at kada 10 segundo, bigla itong lumilipat sa random na puwesto malapit sa panimulang posisyon nito at pumipili ng bagong axis. Ito ang unang test case ng scripting team at ipinapakita nito ang karaniwang ayos ng mga script. Sa `Start` ginagawa ang paghahanda, at sa `Update` bahagyang binabago ang sariling transform sa bawat frame.

## Pag-set up [#setup]

1. Gumawa ng cube at dagdagan ito ng `CVR Spawnable` upang ang cube ang maging root ng prop.
2. Idagdag ang `CVR Lua ClientBehaviour` sa parehong cube. Panatilihing naka-on ang "Run only for Prop's Spawner".
3. Gumawa ng CVR Lua Script na may pangalang `funnycube.lua` gamit ang code sa ibaba at i-drag ito sa field na Script Asset.
4. I-upload ang cube bilang prop.

## Code [#code]

```lua
-- First use case from the scripting team's notes: a cube that spins on a random
-- axis and jumps to a random spot near its start every 10 seconds.
UnityEngine = require("UnityEngine")

local Time = UnityEngine.Time
local UnityRandom = UnityEngine.Random

local SPIN_DEGREES_PER_SECOND = 90
local AXES = {
    UnityEngine.Vector3(1, 0, 0), UnityEngine.Vector3(0, 1, 0), UnityEngine.Vector3(0, 0, 1),
    UnityEngine.Vector3(-1, 0, 0), UnityEngine.Vector3(0, -1, 0), UnityEngine.Vector3(0, 0, -1),
}

local originalPosition = nil
local rotationAxis = nil
local nextChange = 0.0

function Start()
    math.randomseed(math.floor(Time.realtimeSinceStartup))
    -- Reading a position gives a copy, so this keeps the starting point.
    originalPosition = transform.position
    print("Funny Cube started")
end

function Update()
    if Time.realtimeSinceStartup > nextChange then
        rotationAxis = AXES[math.random(1, #AXES)]
        transform.position = originalPosition + UnityRandom.insideUnitSphere
        nextChange = Time.realtimeSinceStartup + 10.0
    end
    -- Scale by deltaTime so the cube spins at the same speed at any frame rate.
    transform.Rotate(rotationAxis * (SPIN_DEGREES_PER_SECOND * Time.deltaTime))
end
```

## Pag-andar ng script [#how-it-works]

Nasa root ng prop ang component, kaya ang `transform` ay tumutukoy sa buong prop. Dahil kabilang ang root sa mismong content na kinaroroonan ng script, maaaring galawin ito ng script. Kung ilalagay ang component sa isang child, ang child na iyon lamang ang gagalaw.

Value ang `transform.position`. Kopya ang nakukuha sa pagbasa nito, kaya nananatili sa `originalPosition` ang panimulang posisyon habang gumagalaw ang cube. Sinusuportahan ng mga vector ang `+` at `*`, kaya ang bagong posisyon ay ang panimulang posisyon na dinagdagan ng random na offset sa loob ng sphere na 1 m, at ang rotation sa bawat frame ay ang axis na pinarami sa bilang ng degree para sa frame na iyon.

`local` ang lahat maliban sa mga event function, na kailangang mahanap ng laro, at sa `UnityEngine`. Dahil dito, hindi mababasa o mababago ng ibang script ang state ng cube.

Sa mga lumang bersiyon ng halimbawa, tinatawag ang `ForceUpdate()` sa `CVRSpawnable` ng prop kada frame para mag-sync ito. Sa kasalukuyang build ng laro, wala nang epekto ang method na iyon at naroon na lamang ito para ma-load pa rin ang mga lumang script, kaya hindi na ito isinama.

## Pag-test [#test-it]

I-spawn ang prop. Magsisimula itong umikot, biglang lilipat kada 10 segundo, at ipapakita ng Lua console sa main menu ang `print: Funny Cube started` para sa `funnycube`.

Sa client lamang ng nag-spawn ng prop tumatakbo ang script dahil naka-on ang "Run only for Prop's Spawner", pero nakikita ng lahat ang paggalaw ng cube. Ginagalaw ng client ng nag-spawn ang root ng prop at ipinapadala ng pag-sync ng posisyon ng prop ang bawat pag-ikot at biglang paglipat sa ibang manlalaro. Magpatulong sa isang kaibigan na obserbahan ang prop para makumpirma ito. Panatilihing naka-on ang toggle para sa ganitong script. Kapag naka-off ito, gagalawin ng kopya ng script ng bawat manlalaro ang parehong prop na naka-sync sa network ayon sa sarili nitong mga random na pagpili, at patuloy na mapapatungan ng mga kopya ang mga pagbabago ng isa't isa.
