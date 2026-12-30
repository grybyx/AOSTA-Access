# Third-party components

The release ZIP of AOSTAccess bundles the following components unchanged. They are not part of this repository's source code.

| Component | Version | License | Source |
| --- | --- | --- | --- |
| BepInEx (`BepInEx/core`) | 5.4.23.2 | LGPL-2.1 | https://github.com/BepInEx/BepInEx |
| UnityDoorstop (`winhttp.dll`, `doorstop_config.ini`) | 4.3.0 | LGPL-2.1 | https://github.com/NeighTools/UnityDoorstop |
| HarmonyX (`0Harmony.dll`) | shipped with BepInEx 5.4.23.2 | MIT | https://github.com/BepInEx/HarmonyX |
| MonoMod, Mono.Cecil | shipped with BepInEx 5.4.23.2 | MIT | https://github.com/MonoMod/MonoMod, https://github.com/jbevain/cecil |
| Prism by Ethin Probst (`AOSTAccess/prism.dll`, Windows x64) | 0.18.3 | MPL-2.0 | https://github.com/ethindp/prism |

The source code of these components is available at the links above. You can replace them with your own builds of the same versions.

Prism (prism.dll) is unmodified and licensed under the Mozilla Public License 2.0. Its source code is available at https://github.com/ethindp/prism (release v0.18.3). The release ZIP contains its license text and NOTICE, with the licenses of the libraries it contains, in `AOSTAccess/licenses/prism/`. AOSTAccess calls it from `speech/PrismOut.cs`.

## Scene description on demand

`AOSTAccess/AOSTAccessScene.exe` is by Grybyx (source: https://github.com/grybyx/SFRLD-Access, folder `src/Scene`, AGPL-3.0, licence text in `licenses/SceneHelper`). The mod files `src/Scene/SceneHelp.cs` and `src/Scene/ModMenuScene.cs` are adapted from the same project. `AOSTAccess/catalog.json` is an unchanged copy from https://github.com/grybyx/SceneAI (MIT). The following is not included; it is downloaded from the original source only if the player switches the feature on and accepts the licence of the model:

| Component | License | Source |
| --- | --- | --- |
| llama.cpp (AI program) | MIT | https://github.com/ggml-org/llama.cpp |
| LFM3-VL-2B (Liquid AI) | LFM Open License v1.0 | https://huggingface.co/LiquidAI/LFM3-VL-2B-GGUF |
| Qwen 3.5 4B (Alibaba Cloud, GGUF by Unsloth) | Apache License 2.0 | https://huggingface.co/unsloth/Qwen3.5-4B-GGUF |

Asterix & Obelix: Slap Them All! is © Mr. Nutz Studio / Microids; Asterix® - Obelix® © Les Éditions Albert René. AOSTAccess is an unofficial fan mod and contains no game files.
