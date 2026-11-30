# Underwater Environment (Sketchfab)

## Source and attribution

- Model: **Underwater environment**
- Creator: **Conrad Justin**
- Source: https://sketchfab.com/3d-models/underwater-environment-eb5f5bdc58714e098e3d3ca12c15eb32
- License: **Creative Commons Attribution 4.0 (CC BY 4.0)**
- License URL: https://creativecommons.org/licenses/by/4.0/

Required attribution:

> "Underwater environment" by Conrad Justin, from Sketchfab, licensed under CC BY 4.0.

## Import into this Unity project

The supplied download is an outer ZIP containing:
- `source/Underwater environment 2.zip` (the FBX and its original JPG textures)
- a `textures/` folder with JPEG copies of the textures.

The inner ZIP contains `Underwater environment 2.fbx` and its texture files. Extract the FBX and all accompanying JPG/JPEG textures together into:

`Assets/Environment/Underwater/Sketchfab_Underwater/`

Keep the texture files beside the FBX during the first import so Unity can resolve material texture references. Do not rename the texture files before import.

## Hook it to the Blue Whale target

1. Open the scene that contains `Target_01_BlueWhale`.
2. Drag the imported FBX prefab/model under that target as a child named `AR_Environment`.
3. Reset the environment child's local position and rotation, then scale it to fit the target's AR footprint.
4. Keep the Vuforia ImageTarget/Observer components enabled. The printed target image itself should not be rendered as an in-game plane; disable only any decorative target-image renderer if one exists.
5. Keep the Blue Whale character as a separate child of the same target, positioned above the seabed and within the reef.
6. Test target found/lost behaviour in Play Mode with the webcam and a printed target.

## Performance notes

This download is a high-detail environment. Before mobile/AR deployment:
- reduce mesh complexity where needed;
- use compressed textures and appropriate max texture sizes;
- enable mesh compression;
- check draw calls and overdraw;
- test on the actual target device.

The FBX and source textures are not copied into this repository by this documentation-only commit. Add the extracted model and textures to the path above to include the actual asset in a local Unity checkout.
