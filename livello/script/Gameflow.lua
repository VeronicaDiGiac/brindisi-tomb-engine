-- Place in this Lua script all the levels of your game
-- Title is mandatory and must be the first level.

-- Intro image is a splash screen which appears before actual loading screen.
-- If you don't want it to appear, just remove this line.

Flow.SetIntroImagePath("Screens\\intro.jpg")

-- Intro video plays right after or instead of intro image, if specified.
-- If you don't want it to appear, just remove this line.

Flow.SetIntroVideoPath("Fmv\\intro.mp4")

-- Set overall amount of secrets in game.
-- If set to 0, secrets won't be displayed in statistics.

Flow.SetTotalSecretCount(5)

-- Enable/Disable Point Filter (square, unsmoothed pixels).

Flow.EnablePointFilter(false)

-- Enable/Disable saving and loading of savegames.

Flow.EnableLoadSave(true)

-- Disable/enable flycheat globally

Flow.EnableFlyCheat(true)

-- Disable/enable Lara drawing in title level

Flow.EnableLaraInTitle(false)

-- Disable/enable level selection in title level

Flow.EnableLevelSelect(true)

-- Disable/enable mass pickup (collect all pickups at once)

Flow.EnableMassPickup(true)

--------------------------------------------------

-- Title level

title = Level.new()

title.ambientTrack = "108"
title.levelFile = "Data\\title.ten"
title.scriptFile = "Scripts\\Levels\\title.lua"
title.loadScreenFile = "Screens\\main.png"

Flow.AddLevel(title)

--------------------------------------------------
-- Brindisi level

Brindisi = TEN.Flow.Level()

Brindisi.nameKey = "Brindisi"
Brindisi.scriptFile = "Scripts\\Levels\\Brindisi.lua"
Brindisi.ambientTrack = "110"
-- Cielo mediterraneo (al posto dell'orizzonte viola predefinito)
Brindisi.horizon1.enabled = true -- senza orizzonte il cielo resta nero: lo teniamo finché non c'è un orizzonte nostro
Brindisi.lensFlare = TEN.Flow.LensFlare(12, 150, TEN.Color(255, 186, 110))
Brindisi.fog = TEN.Flow.Fog(TEN.Color(232, 168, 118), 70, 220) -- più lontana: il monumento è a circa 80 settori
Brindisi.levelFile = "Data\\Brindisi.ten"
Brindisi.loadScreenFile = "Screens\\loading.png"

TEN.Flow.AddLevel(Brindisi)
