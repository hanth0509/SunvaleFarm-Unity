# Farm Advisor LoRA pilot

This experiment uses Qwen2.5-0.5B-Instruct and keeps the Unity runtime assets separate. The 543 intent examples contribute one supervised answer each. The dataset adds 52 tutorial examples with repeated questions across different game states. General gameplay examples use the game's guidance as context. Tutorial examples use state fields without an answer hint.

Run from the project root:

    python Tools/FarmAdvisor/Lora/build_dataset.py Tools/FarmAdvisor/Lora
    python -m pip install "torch>=2.6" "transformers==4.57.3" "peft==0.18.0" "accelerate==1.12.0"
    python Tools/FarmAdvisor/Lora/run_lora.py --output Temp/FarmAdvisorLora

Use a CUDA-enabled PyTorch installation for GPU training. In Colab, select a GPU runtime, upload this folder including both JSONL files, install the dependencies, and run `python run_lora.py --output output` from that folder. Use `--base` to specify a local Transformers checkpoint directory. The Android GGUF asset is an inference artifact and the script expects the Transformers checkpoint. Use `--max-examples` only for a short smoke test.

The test set contains four unseen question phrasings crossed with 13 live tutorial states. Both runs use the same prompts and greedy generation. The script saves the raw replies and expected action in `comparison.tsv`. Score each reply by whether it describes the immediate action for that state, uses the question language, and avoids contradictory instructions. Equivalent wording is valid. Report the denominator as 52 scenarios across four question phrasings because the examples share wording and states.

The adapter produced here is for evaluation with the same base checkpoint. It has not been merged, converted to GGUF, or wired into the Android runtime by this experiment.
