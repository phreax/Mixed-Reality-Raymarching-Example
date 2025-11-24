# Mixed Reality Rymarching Example


This Unity project provides an example implementation of raymarching SDF (signed distance functions) in a mixed reality setup. 

This is allows for rendering a wide verity of 3d geometry, such as fractals and implicit surfaces with reasonable performance.

It is based on my [Cyberdelic\ Hackathon Unity OpenXR Boilerplate](https://github.com/phreax/cyberdelic_hackathon_boilerplate/tree/main/OpenXR_XRITK_Boilerplate)

---

## Overview

### Key Features
- **OpenXR Runtime** — Unity’s official, hardware-agnostic XR backend supporting a wide range of devices.  
- **XR Interaction Toolkit (XRITK)** — Handles controller input, grabbing, ray interaction, teleportation, and hand tracking.  
- **Meta Plugin (Optional)** — Enables passthrough rendering on Meta Quest headsets without Meta-exclusive SDK dependencies.  
- **Audio Reactivity System** — Real-time spectrum analysis and beat-driven animation for immersive audiovisual experiences.  
- **Lightweight Libraries** — Includes Kijiro’s Minis, OSCJack, and KlakNDI for real-time media and networked performance setups.

---

## Getting Started

### 1. Prerequisites
- **Unity 6 (2025.x)** or later  
- A **VR headset** supporting OpenXR (Quest, Pico, HTC, Varjo, Windows MR, etc.)  
- **Unity Hub** for project management  
- Optional: microphone or audio input for beat detection tests  

If you are new to Unity:
- Install [Unity Hub](https://unity.com/download)  
- Use it to install Unity 6 with the **Android Build Support** and **OpenXR** modules.  

---

### 2. Opening the Project
1. Launch **Unity Hub**.  
2. Click **Add Project from Disk** and select the `OpenXR_XRITK_Boilerplate` folder.  
3. Open the project.  
   Unity will import all assets and packages; this may take a few minutes the first time.

---

### 3. Switching to Android Platform (for Meta Quest)
If you are building for **Meta Quest (standalone)**:

1. Go to **File → Build Settings…**  
2. Select **Android** and click **Switch Platform**.  
3. Open **Edit → Project Settings → XR Plug-in Management → Android**.  
4. Enable **OpenXR** as the active loader.  

If you are testing through **Quest Link** or **PCVR**, you can stay on the **Windows** platform.

---

### 4. Configuring OpenXR and XR Interaction Toolkit
1. Open **Edit → Project Settings → XR Plug-in Management**.  
2. Enable **OpenXR** for the active platform (Windows or Android).  
3. In **Project Settings → XR Plug-in Management → OpenXR**, enable the following profiles:
   - *Oculus Touch Controller Profile* (for Meta)
   - *HTC Vive Controller Profile* (for Vive)
   - *Khronos Simple Controller Profile* (generic fallback)
   - *Hand Tracking* (optional)
   - *Eye Gaze Interaction* (optional)

For additional details:
- [Unity OpenXR Plugin Manual](https://docs.unity3d.com/Packages/com.unity.xr.openxr@latest/)
- [XR Interaction Toolkit Documentation](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@latest/)
- [Unity Input System Overview](https://docs.unity3d.com/Packages/com.unity.inputsystem@latest/)

---

### 5. Switching to Another Plugin Provider (Other Headset Brands)
To build for a headset brand other than Meta:

1. Open **Edit → Project Settings → XR Plug-in Management**.  
2. Disable the **Meta Plugin** (if enabled).  
3. Under **OpenXR**, select or enable the appropriate feature group:
   - *PicoXR Feature Group* for Pico headsets  
   - *HTC Vive Feature Group* for Vive / SteamVR  
   - *Varjo Feature Group* for Varjo devices  
4. In **Project Settings → Player**, ensure your **Package Name** and **Company Name** match your device requirements.  
5. Rebuild the project for the target platform (Android for Pico/Quest, Windows for PCVR).  

If the headset has its own runtime (like **VIVE Console** or **Varjo Base**), make sure it’s active before launching Play Mode or deploying the build.

---

### 6. Build and Run

1. Open the Scene `Scenes/4D Blob.unity` (if not already active)
2. In your **Build Profiles** make sure to only have this scene selected.
3. Connect your headset and allow _filetransfer_ and _ADB debugging_
3. Choose "Build and Run"

## Included Libraries

The following lightweight, production-proven libraries are preinstalled:

- **[Kijiro’s Minis](https://github.com/keijiro/Minis)** — Utility toolkit for math, time management, and general creative coding workflows.  
- **[OSCJack](https://github.com/keijiro/OscJack)** — Minimal OSC (Open Sound Control) implementation for networked input and control (e.g., from TouchDesigner, Ableton Live, or VCV Rack).  
- **[KlakNDI](https://github.com/keijiro/KlakNDI)** — Enables real-time NDI video streaming between Unity and external systems.

These are included to support interactive installations, VJing setups, and other live visual use cases.

---

## Raymarching Setup

The Raymarcher is implemented as a shader that is then applied to a FullScreenPassRendererFeature on the URP. This can be edited in the inspector by opening the `Render Pipeline Asset_Renderer.asset`.
It includes creating the geometry (two triangles for a quad), camera tracking, rendering, SDF, etc.

All shaders and materials related to the raymarcher are located in `Asssets/My Assets/Materials/Raymarching` .

The currently applied shader `RaymarchingBlob.shader` is based on my shadertoy: 

https://www.shadertoy.com/view/43VcD3

**Note:** currently the is setup to react to OSC audio input streamed to the headset on the `/audio/hits/bass` adress (as output by synesthesia.live softaware).
So to make it work you'd either have to stream this manually to the headsets IP (see the OSC setup section) or change that part to the provided audio-reactive system (see: AudioBeatController.cs section). It should be as simple, as changing the respective uniform in the raymarching shader. 


## OSC / OSCJack Integration Guide

### Repository
[OSCJack by Keijiro Takahashi](https://github.com/keijiro/OscJack)

---

### Setup (Headset ↔ Computer)
1. Install OSCJack in your Unity project (via Git URL or package import).  
2. Have [ADB](https://developer.android.com/tools/adb) installed on your computer for debugging.  
3. Ensure both your computer and headset are on the same Wi-Fi network.  
4. Get the headset’s IP address:  
   ```bash
   adb shell
   ifconfig
   ```
   Look for the IP of the `wlan0` interface (e.g., `192.168.1.42`).

---

### Sending OSC from Computer → Headset
1. In your OSC-sending app (e.g., Synesthesia, TouchDesigner, etc.):  
   - Output Address → headset’s IP (e.g., `192.168.1.42`)  
   - Output Port → `7000`  
2. In Unity (on the headset):  
   - Create an **OscConnection** asset (via *Assets → Create → OSCJack → Connection*).  
   - Set the **Port** to the same number (e.g., `7000`).  
3. Build and run the Unity app on the headset.  
   OSC messages sent to that IP/port will now arrive.

---

### Sending OSC from Headset → Computer
1. In the **OscConnection** asset on the headset, set:  
   - Remote Host → your computer’s IP (e.g., `192.168.1.10`)  
   - Remote Port → e.g., `7000`  
2. Run an OSC receiver on your computer (e.g., TouchDesigner, Max/MSP, or `netcat`) to confirm messages arrive.

---

### Testing Network Connection
1. Connect to the headset:
   ```bash
   adb shell
   ```
2. Check connectivity both ways:
   ```bash
   ping <computer_ip>
   # and from your computer:
   ping <headset_ip>
   ```

3. To check OSC packets arriving on the headset:
   ```bash
   while true; do
     nc -u -l -p 7000
   done
   ```
   This listens for incoming UDP (OSC) packets on port 7000.

---

If both devices can ping each other and the correct IP/port settings are used, OSC communication should work seamlessly between your computer and headset.

## Audio Reactivity System

The project includes an extensible system for **real-time audio analysis and beat synchronization** through two key scripts:  
`AudioBeatController.cs` and `BeatTransform.cs`.

### AudioBeatController.cs
Analyzes the incoming audio spectrum from either:
- an attached `AudioSource`, or  
- the global `AudioListener` (if no source is defined).

It divides the audio into **bass**, **mid**, and **high** bands, smooths them, detects beats, and predicts future hits to create responsive animations.

Outputs:
- `bass`, `mid`, `high` — Smoothed normalized amplitude of each band.  
- `beatTime` — Continuous time value, that speeds up in sync with the beat.

It can also expose these values to shaders globally:
```csharp
_BeatTime
_AudioBands   // (x=bass, y=mid, z=high)
```

These can drive Shader Graph properties or custom effects for glowing, pulsing, or motion-reactive visuals.

---

### BeatTransform.cs

The **BeatTransform** component takes audio-reactive data from an `AudioBeatController` and applies it to a GameObject’s transform in real time.  
This allows you to create pulsing, orbiting, or rotating objects synchronized with sound or external OSC input.

Attach `BeatTransform` to any object and link it to a `AudioBeatController`.

#### Public Fields

| Field | Type | Description |
|-------|------|--------------|
| **driver** | `AudioBeatController` | The controller providing beat and frequency data. |
| **baseScale** | `Vector3` | The original scale of the object, used as a baseline for scaling. |
| **bassAmount** | `float` | The intensity multiplier for scaling based on bass amplitude. |
| **move** | `bool` | Enables position motion (if `true`, object oscillates). |
| **circular** | `bool` | Enables circular motion pattern using both sine and cosine. |
| **rotate** | `bool` | Enables continuous rotation. |
| **useOsc** | `bool` | Allows the object to react to OSC input instead of audio. |
| **moveAmplitude** | `float` | Controls how far the object moves when motion is enabled. |
| **speed** | `float` | Controls how fast the object oscillates or rotates. |

#### Behavior

- **Scaling**:  
  The object scales relative to its base size according to the bass or OSC input:  
  ```csharp
  float s = 1f + bass * bassAmount;
  transform.localScale = baseScale * s;
  ```

- **Movement**:  
  When `move` is enabled, the object’s position shifts based on a sine wave synchronized with the beat:  
  ```csharp
  pos.z += Mathf.Sin(beatTime * speed) * moveAmplitude;
  if (circular)
      pos.x += Mathf.Cos(beatTime * speed) * moveAmplitude;
  ```

- **Rotation**:  
  When `rotate` is enabled, the object rotates smoothly at a set angular velocity:
  ```csharp
  transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);
  ```

#### Example Setup
1. Add an **AudioBeatController** to any GameObject.  
2. Add a **BeatTransform** to another object (e.g., a mesh or prefab).  
3. Drag the controller reference into the `driver` field of the transform.  
4. Enable **Move**, **Circular**, or **Rotate** as desired.  
5. Play an audio clip or feed microphone input to watch the object animate in sync with the beat.  

This setup works in Play Mode, Quest Link, and standalone builds.

---

## Notes for Developers

- The project uses the **Universal Render Pipeline (URP)** for lightweight, modern rendering.  
  Ensure URP is installed and set as the active pipeline (via *Graphics Settings*).  
- The **Meta Plugin** is optional; if present, it enables basic passthrough rendering on Quest devices.  
- The **Samples** folder contains example scenes demonstrating:  
  - OpenXR + XR Interaction Toolkit setup  
  - Grabbing and teleportation  
  - Audio-reactive object movement and scaling  
- **OSC** and **NDI** functionality are included but disabled by default; enable them for live or networked workflows.

---

## Testing the Project

1. Connect your headset
2. In Unity, open the (
3. Enter **Play Mode**.  
4. Move your hands or controllers to test interactions.  
5. Add an **Audio Source** playing music or use a microphone input — objects will begin reacting to the beat.

---

## License

### Shaders & Artistic Assets

Location: My Assets/Materials/Raymarching, and any visual/artistic content
**License: CC BY-NC 4.0**

Free for non-commercial use

Attribution required

Commercial use requires a separate commercial license

More info: https://creativecommons.org/licenses/by-nc/4.0/

### Source Code (C#, utilities, tools)

Location: My Assets/, and all non-artistic code
**License: MIT License**

Free to use, modify, and integrate into any project

No restrictions on commercial use

### Note on Licensing Scope

Only the files inside the `Assets/My Assets/` directory are covered by the licenses described here.
All other files in the Unity project — including engine files, package contents, auto-generated metadata, and third-party assets — are not licensed by me and remain subject to their original licenses and terms of use.


---

## Summary

This boilerplate offers a clean, portable foundation for developing interactive, audio-reactive XR experiences across major headset brands using Unity’s OpenXR and XR Interaction Toolkit.  
It balances clarity and flexibility, allowing both beginners and experienced developers to build, test, and deploy mixed-reality prototypes quickly.
