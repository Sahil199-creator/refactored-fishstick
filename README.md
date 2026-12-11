# Himachal Highways — Android Unity starter

An unofficial, original-art 3D bus-driving prototype inspired by Himachal Pradesh mountain routes. It is not affiliated with or endorsed by HRTC. The prototype uses placeholder scenery and a simplified road rather than surveyed map data.

## Open and run

1. Open this folder with Unity **2022.3 LTS** and allow the UGUI package to install.
2. Open `Assets/Scenes/Main.unity` and press Play. Choose a route, hold the on-screen accelerator, and steer with the left/right controls. In the Editor, WASD or the arrow keys also work.

## Android build

Install Unity's Android Build Support module (including Android SDK & NDK tools and OpenJDK), select **Android** in Build Settings, and build an APK. The launch scene is already registered. The project is set up for Unity's built-in renderer and does not require external art assets.

## Included gameplay

- Three fictionalized routes inspired by Shimla–Kufri, Manali–Naggar, and Rampur–Sangla.
- Touch-and-hold steering, acceleration, and braking; keyboard controls for Editor testing.
- Route completion rewards, a safe-driving bonus, route unlocks, credits, and reputation saved with `PlayerPrefs`.
- Procedurally generated placeholder bus, winding road, pine trees, and mobile HUD.

This is a gameplay starter, not a production-ready simulator: replace the generated scenery and route geometry with licensed assets and verified map data before release.
