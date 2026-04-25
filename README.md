# Screenbound
![Screenbound Desktop Showcase](/Media/desktop_showcase.png)

A desktop tech demo I made back in around 2021 while I was learning the Unity Engine. I was recently able to dig it back up, and have decided to make the code a public archive.

According to the build settings, this is version `0.3.8`.

The project originally used an **unsafe** version of the Unity Engine, `2021.3.31f1`, and so has been updated to a safe `2022.6.32f3` version to prevent any security exploits.

The project was mostly inspired by the **[WindowsZone](https://info.sonicretro.org/WindowsZone)** Sonic fangame, which involved having a small Sonic sprite on your desktop that could interact with desktop windows.

## Features
This project includes:
- Fully transparent Unity window with clickthrough
    - Works as a full desktop overlay
    - Clickthrough threshold, and rendering supports full alpha transparency
- No icon in the taskbar
    - Application can be closed by using the integrated notify icon in the icons tray
- Windows XP-inspired desktop windows that can be moved around and resized
- A controllable Sonic on your desktop
    - No animations are present
    - Can interact with desktop windows, albeit with limited success
- Closely emulated genesis Sonic physics
    - Accurate 16-bit (no floating point) Genesis calculations
    - Genesis Sonic tile sensors and physics calculations
    - Lookup table sin/cosine
    - Bytes for sub-pixel positions
    - Lookup tables for tile collisions, each pixel mapped by a height, instead of using colliders
- Pixel-aligned graphics and camera set-up
- A custom shader that closely mimmics the graphical effects seen in Christian Whitehead's Retro Engine
    - Full engine rotation (256 possible angles)
    - Color palette animation
    - Sprite scaling

![Screenbound Editor Showcase](/Media/editor_showcase.png)

## Controls
Input        | Action
-------------|--------
Up           | Look Up (no visible impact)
Down         | Duck (no visible impact)
Left         | Move Sonic left
Right        | Move Sonic right
Space        | Jump
Down + Space | Charge Spindash (release Down to dash forwards)

The notify icon or cube can be clicked to bring up a context menu if you would like to close the application.

## Notes
This application is quite prone to crashing, especially when trying to close it through the notify icon.

The assets and code in this project are about ~5 years old at this point, and do not reflect my current abilities. The project is likely to be a bit rough around the edges.