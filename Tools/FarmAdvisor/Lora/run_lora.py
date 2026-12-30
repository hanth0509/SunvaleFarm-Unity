"""Run a paired tutorial evaluation before and after supervised LoRA."""
import argparse
import csv
import json
import random
from pathlib import Path

import torch
from peft import LoraConfig, PeftModel, get_peft_model
from transformers import AutoModelForCausalLM, AutoTokenizer


def read_rows(path):
    return [json.loads(line) for line in path.read_text(encoding="utf-8").splitlines()]


def responses(model, tokenizer, rows, device):
    model.eval()
    tokenizer.padding_side = "left"
    generated = []
    with torch.inference_mode():
        for start in range(0, len(rows), 8):
            prompts = [tokenizer.apply_chat_template(row["messages"][:-1], tokenize=False,
                                                     add_generation_prompt=True)
                       for row in rows[start:start + 8]]
            batch = tokenizer(prompts, return_tensors="pt", padding=True,
                              add_special_tokens=False).to(device)
            output = model.generate(**batch, do_sample=False, max_new_tokens=54)
            generated.extend(tokenizer.batch_decode(output[:, batch.input_ids.shape[1]:],
                                                    skip_special_tokens=True))
    return [answer.strip() for answer in generated]


def train(model, tokenizer, examples, device, args):
    model.train()
    optimizer = torch.optim.AdamW((p for p in model.parameters() if p.requires_grad), lr=2e-4)
    order = examples[:]
    random.Random(42).shuffle(order)
    if args.max_examples:
        order = order[:args.max_examples]
    order *= args.epochs

    total_loss = 0.0
    def tokenize(example):
        messages = example["messages"]
        prompt = tokenizer.apply_chat_template(messages[:-1], tokenize=True, add_generation_prompt=True)
        full = tokenizer.apply_chat_template(messages, tokenize=True)
        if full[:len(prompt)] != prompt or len(full) <= len(prompt):
            raise ValueError("Assistant boundary does not match the Qwen chat template.")
        return full[:-1], full[len(prompt):]

    for start in range(0, len(order), 4):
        group = order[start:start + 4]
        for offset in range(0, len(group), args.microbatch_size):
            pairs = [tokenize(example) for example in group[offset:offset + args.microbatch_size]]
            input_length = max(len(inputs) for inputs, _ in pairs)
            target_length = max(len(targets) for _, targets in pairs)
            inputs = torch.tensor([
                [tokenizer.pad_token_id] * (input_length - len(ids)) + ids for ids, _ in pairs
            ], device=device)
            mask = torch.tensor([
                [0] * (input_length - len(ids)) + [1] * len(ids) for ids, _ in pairs
            ], device=device)
            targets = torch.tensor([
                [-100] * (target_length - len(ids)) + ids for _, ids in pairs
            ], device=device)
            position_ids = (mask.cumsum(dim=1) - 1).clamp_min(0)
            result = model(input_ids=inputs, attention_mask=mask, position_ids=position_ids,
                           use_cache=False, logits_to_keep=target_length)
            token_loss = torch.nn.functional.cross_entropy(result.logits.float().transpose(1, 2), targets,
                                                           reduction="none")
            # Give each answer equal weight, regardless of its length.
            loss = (token_loss.sum(dim=1) / (targets != -100).sum(dim=1)).sum()
            total_loss += loss.item()
            (loss / len(group)).backward()
        torch.nn.utils.clip_grad_norm_(model.parameters(), 1.0)
        optimizer.step()
        optimizer.zero_grad(set_to_none=True)
        step = start + len(group)
        if step % 20 == 0 or step == len(order):
            print(f"Training {step}/{len(order)}; mean loss {total_loss / step:.4f}", flush=True)
    return len(order)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--base", default="Qwen/Qwen2.5-0.5B-Instruct")
    parser.add_argument("--data", type=Path, default=Path(__file__).parent)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--max-examples", type=int)
    parser.add_argument("--epochs", type=int, default=1, choices=range(1, 11))
    parser.add_argument("--initial-adapter", type=Path)
    parser.add_argument("--comparison-adapter", type=Path)
    parser.add_argument("--extra-test", type=Path)
    parser.add_argument("--threads", type=int, default=4)
    parser.add_argument("--microbatch-size", type=int, choices=(1, 2, 4), default=1)
    args = parser.parse_args()
    torch.manual_seed(42)
    torch.set_num_threads(args.threads)
    device = "cuda" if torch.cuda.is_available() else "cpu"
    args.output.mkdir(parents=True, exist_ok=True)
    examples = read_rows(args.data / "train.jsonl")
    test_groups = [("original", row) for row in read_rows(args.data / "tutorial_test.jsonl")]
    if args.extra_test:
        test_groups += [("new", row) for row in read_rows(args.extra_test)]
    test = [row for _, row in test_groups]
    tokenizer = AutoTokenizer.from_pretrained(args.base)
    model = AutoModelForCausalLM.from_pretrained(args.base, device_map={"": device},
                                                dtype=torch.float16 if device == "cuda" else torch.float32)
    model.generation_config.temperature = None
    model.generation_config.top_p = None
    model.generation_config.top_k = None
    if args.comparison_adapter:
        comparison_model = PeftModel.from_pretrained(model, args.comparison_adapter)
        baseline = responses(comparison_model, tokenizer, test, device)
        model = comparison_model.unload()
        # PEFT unload restores the original layers but leaves the adapter configuration.
        if hasattr(model, "peft_config"):
            del model.peft_config
        del comparison_model
    else:
        baseline = responses(model, tokenizer, test, device)
    (args.output / "baseline.json").write_text(json.dumps(baseline, ensure_ascii=False, indent=2),
                                               encoding="utf-8")
    print("Comparison model evaluation complete.", flush=True)
    if args.initial_adapter:
        model = PeftModel.from_pretrained(model, args.initial_adapter, is_trainable=True)
    else:
        model = get_peft_model(model, LoraConfig(task_type="CAUSAL_LM", r=8, lora_alpha=16,
                                               target_modules=["q_proj", "v_proj"]))
    used = train(model, tokenizer, examples, device, args)
    model.save_pretrained(args.output / "adapter", save_embedding_layers=False)
    tuned = responses(model, tokenizer, test, device)
    with (args.output / "comparison.tsv").open("w", encoding="utf-8-sig", newline="") as output:
        writer = csv.writer(output, delimiter="\t")
        if args.comparison_adapter or args.extra_test:
            writer.writerow(["split", "state", "question_and_facts", "reference", "comparison", "trained"])
            writer.writerows((split, row["state"], row["messages"][1]["content"], row["messages"][2]["content"],
                              before, after) for (split, row), before, after in zip(test_groups, baseline, tuned, strict=True))
        else:
            writer.writerow(["state", "question_and_facts", "reference", "base", "lora"])
            writer.writerows((row["state"], row["messages"][1]["content"], row["messages"][2]["content"],
                              before, after) for row, before, after in zip(test, baseline, tuned, strict=True))
    print(f"Compared {len(test)} cases after training on {used} rows. See comparison.tsv.", flush=True)


if __name__ == "__main__":
    main()
