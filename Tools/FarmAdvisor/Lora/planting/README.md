# Planting tutorial rewrite experiment

Unity resolves the active tutorial step using saved progress, the held item, and whether the bag is open. On Farm during the planting phase, Farm Advisor sends the current instruction to local Qwen for a short rewrite. It accepts the approved wording for that step only. An unavailable model, a different reply, or changed tutorial state falls back to the latest instruction from Unity. Other tutorial steps use their existing Unity replies.

The focused dataset contains 20 questions crossed with four steps (80 rows). The comparison contains eight new phrasings crossed with the same steps (32 rows). The training answers are approved rewrites. Both models receive the exact same Unity instruction, so this experiment measures adherence when rewriting rather than selecting an action from a save state.

From the project root, with the dependencies described in the parent README:

    python Tools/FarmAdvisor/Lora/build_planting_dataset.py Tools/FarmAdvisor/Lora/planting
    python Tools/FarmAdvisor/Lora/run_lora.py --base Temp/FarmAdvisorQwenBase --initial-adapter Tools/FarmAdvisor/Lora/results/adapter --data Tools/FarmAdvisor/Lora/planting --output Tools/FarmAdvisor/Lora/planting/results --epochs 2 --threads 6

The training continues from the first experiment's adapter. For the comparison, the original model runs before the adapter is loaded. The resulting Transformers adapter is also exported to GGUF for the Unity runtime. Unity applies it to the existing quantized Qwen only for planting tutorial rewrites.

In Unity Test Runner, run `FarmAdvisorPlantingPlayMode.OfflineAdapterRewritesAllFourPlantingSteps` under PlayMode. The test creates an isolated Farm scene, sets the four inventory states, and sends Vietnamese and English questions through the real Farm Advisor prefab. It asserts the approved LoRA wording for each reply. See [the recorded replies](results/unity-play-mode-replies.txt) and [the Unity test result](results/unity-play-mode.xml).
