<p align="center">
  <img src="https://raw.githubusercontent.com/moongetsu/REPO-TruckCams/main/thunderstore/icon.png?v=2" width="180" alt="TruckCams Icon" />
</p>

<h1 align="center">TruckCams</h1>

<p align="center">
  Watch your teammates live from the truck on a retro CRT monitor in R.E.P.O.
</p>

> **Beta Notice:** This is an early beta version. Multiplayer has not been fully tested with friends yet, so if you run into any bugs or sync issues, please open an issue on GitHub.

---

## 📸 Screenshots

| Live CRT Helmet Cam | Shop Upgrades (Individual & Team) |
| :---: | :---: |
| ![Live CRT Helmet Cam](https://raw.githubusercontent.com/moongetsu/REPO-TruckCams/main/assets/screenshots/crt-live.jpg) | ![Shop Upgrades](https://raw.githubusercontent.com/moongetsu/REPO-TruckCams/main/assets/screenshots/shop-upgrades.jpg) |

| Offline CRT Monitor | 3D Strapped Head Camera |
| :---: | :---: |
| ![Offline CRT Monitor](https://raw.githubusercontent.com/moongetsu/REPO-TruckCams/main/assets/screenshots/crt-offline.jpg) | ![3D Strapped Head Camera](https://raw.githubusercontent.com/moongetsu/REPO-TruckCams/main/assets/screenshots/head-cam-prop.jpg) |

<details>
<summary>Blender 3D Models</summary>

| Retro PC & CRT Monitor | Strapped Head Camera |
| :---: | :---: |
| ![Blender CRT Model](https://raw.githubusercontent.com/moongetsu/REPO-TruckCams/main/assets/screenshots/blender-crt.png) | ![Blender Head Camera Model](https://raw.githubusercontent.com/moongetsu/REPO-TruckCams/main/assets/screenshots/blender-headcam.png) |

</details>

---

## ✨ Features

- **Retro CRT Workstation in the Truck**: A custom rusty desktop PC and CRT monitor on the right-side shelf inside the truck, with physical pressable Next/Prev buttons and native click sounds.
- **Shop Upgrades (`REPOLib`)**: Buy permanent **Helmet Cam** (individual) or **Team Helmet Cams** (team-wide) upgrades in the Service Station shop, complete with custom R.E.P.O.-style upgrade box art.
- **3D Strapped Head Cameras**: Unlocked players get a tiny strapped action camera mounted on top of their Semibot head (hidden in first-person, visible to teammates).
- **No-Spoiler Death Cam**: If a teammate dies, their feed stays live from their severed head (`playerDeathHead`) instead of spoiling it with a "NO SIGNAL" screen.
- **5-Tier Quality Scaling**: Stacking upgrades (Levels 1 to 5) improves framerate (10 to 30 FPS), draw distance (30m to 110m), low-light visibility, and FOV.
- **2x2 Quad View & CRT Polish**: Optional 2x2 split-screen mode for up to 4 teammates, 0.25s static burst when switching channels, and zero GPU cost when you are away from the truck.

## 🛒 Unlock Modes

Configurable in `REPOConfig` under `[Shop] -> UnlockMode`:

- `AnyMemberUnlocked` (default): The TV turns on as soon as at least one player buys a **Helmet Cam** upgrade. Teammates without one show `NO HELMET CAM`.
- `AllMembersUnlocked`: The TV stays offline until every player in the lobby has bought a **Helmet Cam** upgrade.
- `TeamShare`: Spawns the purple **Team Helmet Cams** upgrade in the shop. Buying it unlocks cameras for everyone, and stacking up to 5 upgrades improves the whole TV.
- `Free`: Always unlocked from Level 1 with no shop upgrade needed.

## ⚙️ Controls & Configuration

- **Switch Cameras**: Click the yellow (Next) or steel (Prev) button on the CRT with Left Click or `E`, or press `]` / `[` near the monitor.
- **REPOConfig**: Full in-game configuration under `[General]`, `[Shop]`, `[Display]`, `[Placement]`, and `[Hotkeys]`.

## 📦 Installation

1. Install **BepInExPack** and **REPOLib** via Thunderstore Mod Manager / r2modman.
2. Install **TruckCams** (or drop `TruckCams.dll` into `BepInEx/plugins/`).

## 🛠️ Building from Source

```bash
dotnet build TruckCams.csproj -c Release
```

## 📄 License

MIT License. See [LICENSE](LICENSE).
