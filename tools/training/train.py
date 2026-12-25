# /// script
# requires-python = "==3.12.*"
# dependencies = ["torch==2.16.0", "transformers==5.27.1", "peft==0.22.0", "accelerate==1.16.0", "safetensors==0.8.0"]
# [[tool.uv.index]]
# name = "pytorch"
# url = "https://download.pytorch.org/whl/cu132"
# explicit = true
# [tool.uv.sources]
# torch = { index = "pytorch" }
# ///
"""Tunes Qwen3.5 0.8B with LoRA on a card with 8 GB. Run it with: uv run train.py ...

  train.py <chats.jsonl> <work folder> [--steps N] [--epochs 2] [--batch 8] [--rate 2e-4] [--needed-gb 15]

The chats come from: Evaluate chat <examples.jsonl> <chats.jsonl>. The result is <work folder>/adapter.
"""
import argparse
import json
import math
import os
import random
import time
from pathlib import Path

import preflight

MODEL = "Qwen/Qwen3.5-0.8B"
REVISION = "2fc06364715b967f1860aea9cf38778875588b17"
LONGEST = 768  # tokens of prompt and answer
TOKENS_AT_ONCE = 256  # each one has 248 thousand outputs, about 0.25 GB for 256


def download(work, model, revision):
    """The model, always the same revision. No account or usage data is sent, and the libraries fetch no code to run."""
    os.environ.update(USE_HUB_KERNELS="NO", HF_HOME=str(work / "cache"), HF_HUB_DISABLE_TELEMETRY="1",
                      HF_HUB_DISABLE_IMPLICIT_TOKEN="1", HF_HUB_DISABLE_PROGRESS_BARS="1")
    from huggingface_hub import snapshot_download
    return Path(snapshot_download(model, revision=revision, local_dir=work / "base"))


def read(path, tokenizer):
    """Only the answer is learned: the tokens of the prompt have the label -100, which the loss ignores."""
    examples = []
    for line in Path(path).read_text(encoding="utf-8").splitlines():
        chat = json.loads(line)
        prompt = tokenizer(chat["prompt"], add_special_tokens=False)["input_ids"]
        answer = tokenizer(chat["answer"], add_special_tokens=False)["input_ids"]
        if len(prompt) + len(answer) <= LONGEST:
            examples.append((prompt + answer, [-100] * len(prompt) + answer))
    return examples


def batches(examples, size, rng):
    """Examples of similar length go together, so little is wasted with padding."""
    order = sorted(rng.sample(range(len(examples)), len(examples)), key=lambda i: len(examples[i][0]) // 16)
    grouped = [[examples[i] for i in order[at:at + size]] for at in range(0, len(order), size)]
    rng.shuffle(grouped)
    return grouped


def main():
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    parser.add_argument("data")
    parser.add_argument("work", type=Path)
    parser.add_argument("--steps", type=int)
    parser.add_argument("--epochs", type=int, default=2)
    parser.add_argument("--batch", type=int, default=8)
    parser.add_argument("--rate", type=float, default=2e-4)
    parser.add_argument("--needed-gb", type=float, default=preflight.NEEDED_GB)
    parser.add_argument("--model", default=MODEL)
    parser.add_argument("--revision", default=REVISION)
    options = parser.parse_args()

    preflight.require(options.work, options.needed_gb)
    options.work.mkdir(parents=True, exist_ok=True)
    base = download(options.work, options.model, options.revision)

    import torch
    from peft import LoraConfig, get_peft_model
    from torch.utils.checkpoint import checkpoint
    from transformers import AutoModelForCausalLM, AutoTokenizer

    torch.manual_seed(1)
    torch.cuda.set_per_process_memory_fraction(0.8)  # beyond the card, Windows uses the slow memory of the computer
    rng = random.Random(1)
    tokenizer = AutoTokenizer.from_pretrained(base)
    model = AutoModelForCausalLM.from_pretrained(base, dtype=torch.bfloat16).to("cuda")
    model.config.use_cache = False
    linear = sorted({name.split(".")[-1] for name, module in model.named_modules()
                     if isinstance(module, torch.nn.Linear) and "visual" not in name and "lm_head" not in name})
    model = get_peft_model(model, LoraConfig(r=16, lora_alpha=32, lora_dropout=0.05, target_modules=linear, task_type="CAUSAL_LM"))
    model.enable_input_require_grads()
    model.gradient_checkpointing_enable({"use_reentrant": False})  # keeps less in the card and computes it again
    model.train()
    causal = model.get_base_model()
    trainable = [p for p in model.parameters() if p.requires_grad]
    for parameter in trainable:
        parameter.data = parameter.data.float()
    print(f"Tuning {sum(p.numel() for p in trainable) / 1e6:.1f} million weights in {', '.join(linear)}", flush=True)

    examples = read(options.data, tokenizer)
    held, examples = examples[:100], examples[100:]
    plan = [batch for _ in range(options.epochs) for batch in batches(examples, options.batch, rng)][:options.steps]
    largest = max(range(len(plan)), key=lambda i: max(len(tokens) for tokens, _ in plan[i]))
    plan[0], plan[largest] = plan[largest], plan[0]  # if the card has too little memory, the first step shows it
    warmup = max(1, len(plan) // 20)
    optimizer = torch.optim.AdamW(trainable, lr=options.rate, weight_decay=0.01)
    schedule = torch.optim.lr_scheduler.LambdaLR(optimizer, lambda step: min(
        (step + 1) / warmup, 0.5 * (1 + math.cos(math.pi * step / len(plan)))))

    def loss_of_part(states, answers):
        with torch.autocast("cuda", dtype=torch.bfloat16):
            outputs = causal.lm_head(states)
        return torch.nn.functional.cross_entropy(outputs.float(), answers, reduction="sum")

    def loss_of(batch):
        longest = max(len(tokens) for tokens, _ in batch)
        pad = tokenizer.pad_token_id
        tokens = torch.tensor([t + [pad] * (longest - len(t)) for t, _ in batch], device="cuda")
        labels = torch.tensor([l + [-100] * (longest - len(l)) for _, l in batch], device="cuda")
        mask = torch.tensor([[1] * len(t) + [0] * (longest - len(t)) for t, _ in batch], device="cuda")
        with torch.autocast("cuda", dtype=torch.bfloat16):
            hidden = causal.model(input_ids=tokens, attention_mask=mask).last_hidden_state
        # The outputs of the vocabulary are large, so they are computed only for the answers, a part at a time,
        # and computed again when the weights are adjusted, instead of being kept.
        learned = labels[:, 1:] != -100
        states, answers = hidden[:, :-1][learned], labels[:, 1:][learned]
        parts = [checkpoint(loss_of_part, s, a, use_reentrant=False)
                 for s, a in zip(states.split(TOKENS_AT_ONCE), answers.split(TOKENS_AT_ONCE))]
        return torch.stack(parts).sum() / len(answers)

    def held_loss():
        model.eval()
        with torch.no_grad():
            losses = [loss_of(held[at:at + options.batch]).item() for at in range(0, len(held), options.batch)]
        model.train()
        return sum(losses) / len(losses)

    print(f"{len(examples)} examples, {len(plan)} steps. Loss before: {held_loss():.3f}", flush=True)
    started, recent = time.time(), []
    for step, batch in enumerate(plan, 1):
        loss = loss_of(batch)
        if not torch.isfinite(loss):
            raise SystemExit(f"The loss is not a number at step {step}. Nothing was saved after the last point.")
        loss.backward()
        torch.nn.utils.clip_grad_norm_(trainable, 1.0)
        optimizer.step()
        schedule.step()
        optimizer.zero_grad(set_to_none=True)
        recent.append(loss.item())
        if step % 50 == 0 or step == len(plan):
            each = (time.time() - started) / step
            print(f"step {step}/{len(plan)} | loss {sum(recent) / len(recent):.3f} | {each:.2f} s per step"
                  f" | {each * (len(plan) - step) / 60:.0f} min left", flush=True)
            recent.clear()
        if step % 500 == 0:
            model.save_pretrained(options.work / "adapter")  # only the last point is kept
    model.save_pretrained(options.work / "adapter")
    print(f"Loss after: {held_loss():.3f}. Card memory used: {torch.cuda.max_memory_allocated() / 1e9:.1f} GB."
          f" Saved in {options.work / 'adapter'}", flush=True)


if __name__ == "__main__":
    main()
