# Farm Advisor

Farm Advisor ships with an offline intent classifier. On Android ARM64 and in the Windows Unity Editor it can also run Qwen2.5-0.5B-Instruct Q4_K_M using a native llama.cpp plugin. The existing chat prefab is shared across both paths.

## Install the local model before building

On Windows, with Unity 6000.0.26f1 and Android Build Support, SDK, NDK and CMake installed, run from the project root:

    powershell -File Tools/FarmAdvisor/prepare-local-model.ps1

Add `-IncludeWindowsEditor` to build the optional Editor plugin using Visual Studio 2022 C++ Build Tools. If Unity is already open, refresh Assets after the script finishes. Restart Unity before replacing an Editor DLL it has already loaded.

The preparation script uses the internet to download the pinned llama.cpp source and Qwen model, then verifies the model's SHA-256. It installs:

- `Assets/Plugins/Android/arm64-v8a/libsunvale_advisor.so`
- `Assets/StreamingAssets/FarmAdvisor/qwen2.5-0.5b-instruct-q4_k_m.gguf` (491,400,032 bytes)
- `Assets/Plugins/FarmAdvisor/Editor/x86_64/sunvale_advisor.dll` when requested

The tutorial and shop adapters are in `Assets/StreamingAssets/FarmAdvisor`.
`qwen2.5-0.5b-home-lora.gguf` comes from `Lora/home/results/adapter`,
`qwen2.5-0.5b-planting-lora.gguf` comes from `Lora/planting-expanded/results/adapter`, and
`qwen2.5-0.5b-trade-lora.gguf` comes from `Lora/trade/results/adapter`.
Export them with the pinned llama.cpp `convert_lora_to_gguf.py`, using `--base` for the
Qwen2.5-0.5B-Instruct Transformers checkpoint and `--outtype f16`.

The generated binaries are local build outputs and are ignored by Git. The Android build uses ARM64, IL2CPP, and Android 6.0 (API 23) or newer. Build an APK for sideload testing. The model adds about 491 MB of source data to the build. On Android, loading Home or Farm starts background preparation, which copies the model from the APK to app storage as needed and preloads it with the current scene's adapter. Build and copy require free disk space.

## Runtime behavior

Unity collects the current scene, tutorial guidance, date, gold, level, inventory and open quests. These facts and the player's question form a short prompt for Qwen. Inference uses the device CPU on a worker thread. The running game makes no external model or chat API calls. The local APK asset is opened through Unity's StreamingAssets interface.

The classifier supplies a related guide and handles replies if the model or plugin is unavailable. Qwen composes text for display only. Unity still enforces all game rules. To check a device, put it in airplane mode, ask about the current tutorial or why land is locked, and verify the answer against the in-game state. Allow extra time for the first question while the model is copied and loaded.

When asked for the next step at Home or during planting, Unity resolves the action from tutorial progress and the relevant scene or inventory state. The chat displays Unity's instruction immediately. The local model applies the adapter for that scene to produce a rewrite. When the rewrite is approved for the same step, it replaces the first text in the existing bubble. Other general Qwen requests use the base model.

For shop questions and after-tutorial suggestions, Unity checks inventory and the shop's seed prices. It sends the selected buying or selling instruction to the trade adapter. Quest progress can appear above the instruction and comes from the same tracked quest that the HUD uses.

## Retrain the fallback classifier

Edit `examples.tsv` using one line per example, with an intent ID, a tab, then the question. Keep examples for all ten supported intents and hold some questions aside to evaluate.

    python -m pip install matplotlib
    python Tools/FarmAdvisor/train.py

The script replaces `Assets/Resources/FarmAdvisor/demo.json` and writes reports to `Tools/FarmAdvisor/reports`:

- `confusion_matrix.png` shows counts with true labels on rows and predictions on columns.
- `intent_metrics.png` plots precision, recall and F1 per label.
- `metrics.json` records accuracy, macro F1, the matrix and model settings.
- `predictions.tsv` lists the prediction and score for each evaluation question.

Keep the questions in `evaluation.tsv` out of the training set. Rows labeled `unsupported` should trigger the classifier's fallback. Use `--report-dir` to change the report location or `--no-report` to export only the model. These reports evaluate the intent classifier. Qwen remains the pinned pretrained model and receives live game facts at runtime.

In Colab, upload `train.py`, `examples.tsv`, and `evaluation.tsv`, then run `!python train.py --examples examples.tsv --evaluation evaluation.tsv --output demo.json --report-dir reports`. Copy the resulting `demo.json` over the existing Unity asset.

The Qwen and llama.cpp licenses are included in `Assets/StreamingAssets/FarmAdvisor`.
