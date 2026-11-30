@echo off
cd /d c:\Users\pc\Desktop\gamescaracters
del /f /q ".git\index.lock" 2>nul
timeout /t 1 /nobreak >nul
git add -A
git commit -m "fix: Fix all 12 character orientations + improve Main Menu + add procedural audio

CHARACTER ORIENTATION FIXES:
- ARCharacter.cs Awake(): Now correctly sets child(0).localRotation for ALL 12 characters
  - Group A (BlueWhale, Crocodile, Crow, PhoenixBird, ToonCat, Zombie): Euler(0,0,0) identity
    clears glTFast's -90 X import rotation on child node
  - Wolf: Euler(90,0,0) for rig/spine alignment
  - HoverCar: Euler(-90,0,0) for Z-up mesh
  - Group B (CartoonCar, Dragon, SportCar, TRex): Euler(-90,0,0) for Z-up FBX mesh data
- ARGameManager.cs: ALWAYS applies childXRotation (not only when non-zero)
- MainMenuController.cs: ALWAYS applies childXRotation in menu preview (not only when non-zero)
- Char_CartoonCar/Dragon/SportCar/TRex assets: childXRotation updated to -90
- Duplicate Editor scripts removed (CheckCharacterRotationsOnLoad, InspectModelHierarchies)

MAIN MENU VISUAL IMPROVEMENTS:
- MenuAnimator.cs: Animated platform ring rotation, pulsing glow, star field drift, character bob
- MainMenuSceneBuilder.cs: Editor tool (Tools > AR Adventure > Rebuild Main Menu Visual Scene)
  - Professional deep-blue gradient render settings with fog
  - Glossy metallic platform with glowing ring and point light
  - 3-point rim lighting (blue, orange, fill)
  - 60-star procedural star field background
  - Cinematic camera with gentle drift

CHARACTER AUDIO:
- CharacterProceduralAudio.cs: 12 unique procedural sound generators
  - BlueWhale: low-frequency sweep whale song
  - Crocodile: hiss + growl with noise
  - Crow: pitch-swept harsh caw
  - Dragon: multi-harmonic roar + fire breath crackle
  - PhoenixBird: vibrato cry + wing flap
  - ToonCat: frequency-swept meow + purr
  - Wolf: sweeping howl + growl
  - Zombie: frequency-modulated groan
  - TRex: massive multi-harmonic roar
  - CartoonCar: engine rev + idle loop
  - SportCar: high-rpm rev + idle
  - HoverCar: whine startup + hover hum
- Sounds play on appear, loop on interval, respect ARCharacter.IsSoundMuted

EDITOR TOOLS:
- FixAllOrientations.cs: Tools > AR Adventure > Fix All Character Orientations
- FixAllOrientations.cs: Tools > AR Adventure > Report Character Rotations

UNDERWATER ENVIRONMENT:
- Underwater environment 2.fbx + 34 texture JPGs added to Assets/Environment/Underwater/

Fixes: upside-down characters, silent characters, empty/dark Main Menu"
git push origin main
echo Done.
