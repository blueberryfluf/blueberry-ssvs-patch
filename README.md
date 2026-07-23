# blueberry's_ fluf SSVS Patch

Unofficial Unity Editor helper for **SSVS** (Screen Space Vore System) on VRChat avatars.
aka https://slosh.dog/products/screen-space-vore-system-ssvs

**v0.1** · by [blueberry](https://github.com/blueberryfluf)

> **Not official SSVS.**  
> Not affiliated with or endorsed by the SSVS author.  
> Official SSVS support does not cover this tool. Use at your own risk.

## What this is

A small Editor window with:

- **Fixes** — separate one-click fixes for common SSVS Editor issues
- **Parts** — select/ping shortcuts for useful SSVS objects (select only, no toggles)

This package does **not** include SSVS. Import SSVS first.

## Install

1. Import **SSVS** into your Unity project
2. Import `BlueBerry-SSVSPatch-v0.1.unitypackage`
3. Open **Tools → BlueBerry → SSVS Patch**

## Fixes

1. **Fix the black thingies** — enables `NotOnHead` + `ShaderSpheres` on the SSVS prefab  
2. **Fix the throat** — applies stock `StomachMat HQ` to a Throat mesh (auto-find / hierarchy pick)  
3. **Create test camera** — HeadProxy camera helper for Editor testing  
4. **Enable POV for Editor test** — turns on POV-related meshes + reminds you about the animator param  
5. **Pink-mat scan** — scans Throat / stomach materials only (skips HUD / POV / backups)

## Parts (select only)

- Breath  
- SphereBreath  
- Back of head  
- ButtStuff  
- HUD  

Click **Select** to ping the object. These do not toggle anything on/off.

## Requirements

- Unity / VRChat avatar project
- SSVS already imported (`Assets/Cirrus Addons/SSVS`)
- For throat fix: Killer Kobold stock **StomachMat HQ**

## Usage

1. `Tools → BlueBerry → SSVS Patch`
2. Use **Fixes** / **Parts** as needed
3. Re-enter Play Mode to test
4. Re-run after updating / re-importing SSVS

## Links

- GitHub: https://github.com/blueberryfluf
- Discord: https://discord.gg/2s94q7hebm
- Instagram: https://www.instagram.com/blueberry_fluf/

## License / credit

Made by blueberry_fluf
SSVS belongs to its respective author — this is a community Editor patch only.
