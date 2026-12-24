# /// script
# requires-python = "==3.12.*"
# dependencies = ["torch==2.16.0", "transformers==5.27.1", "safetensors==0.8.0", "numpy", "sentencepiece", "protobuf"]
# [[tool.uv.index]]
# name = "pytorch"
# url = "https://download.pytorch.org/whl/cu132"
# explicit = true
# [tool.uv.sources]
# torch = { index = "pytorch" }
# ///
"""Joins the tuning to the model and writes the Q4 file that the app opens. Run it with: uv run export.py ...

  export.py <work folder of train.py> <output.gguf>

The tuned weights go into a copy of the original model, so the converter sees the names and the tokenizer it knows.
"""
import json
import shutil
import subprocess
import sys
import urllib.request
import zipfile
from pathlib import Path

LLAMA_CPP = "7b923e60af99239b876f33c192b736623ab573cf"  # v1.2.0
EVALUATE = Path(__file__).resolve().parent.parent / "Evaluate"


def name_in_base(name):
    """base_model.model.model.layers.0.mlp.up_proj -> model.language_model.layers.0.mlp.up_proj.weight"""
    prefix = "base_model.model.model."
    if not name.startswith(prefix):
        raise SystemExit(f"Unknown weight in the tuning: {name}")
    return "model.language_model." + name[len(prefix):] + ".weight"


def merge(base, adapter, merged):
    import torch
    from safetensors.torch import load_file, save_file

    settings = json.loads((adapter / "adapter_config.json").read_text(encoding="utf-8"))
    scale = settings["lora_alpha"] / settings["r"]
    tuning = load_file(adapter / "adapter_model.safetensors")
    shutil.rmtree(merged, ignore_errors=True)
    shutil.copytree(base, merged, ignore=shutil.ignore_patterns(".cache", "*.safetensors"))
    pending = {key.removesuffix(".lora_A.weight") for key in tuning if key.endswith(".lora_A.weight")}
    count = len(pending)
    for file in sorted(base.glob("*.safetensors")):
        weights = load_file(file)
        for name in sorted(pending):
            target = name_in_base(name)
            if target in weights:
                change = tuning[f"{name}.lora_B.weight"].float() @ tuning[f"{name}.lora_A.weight"].float() * scale
                weights[target] = (weights[target].float() + change).to(torch.bfloat16)
                pending.discard(name)
        save_file(weights, merged / file.name, metadata={"format": "pt"})
    if pending or not count:
        raise SystemExit(f"{len(pending)} of {count} tuned weights have no place in the model: {sorted(pending)[:3]}")
    print(f"{count} tuned weights joined to the model.", flush=True)


def converter(work):
    """The converter of llama.cpp, always from the same commit."""
    folder = work / f"llama.cpp-{LLAMA_CPP}"
    if not folder.exists():
        package = work / "llama.cpp.zip"
        urllib.request.urlretrieve(f"https://github.com/ggml-org/llama.cpp/archive/{LLAMA_CPP}.zip", package)
        with zipfile.ZipFile(package) as content:
            wanted = ("convert_hf_to_gguf.py", "conversion/", "gguf-py/")
            content.extractall(work, [n for n in content.namelist() if n.split("/", 1)[1].startswith(wanted)])
        package.unlink()
    return folder / "convert_hf_to_gguf.py"


def main():
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    work, output = Path(sys.argv[1]).resolve(), Path(sys.argv[2]).resolve()
    for needed in (work / "base", work / "adapter"):
        if not needed.exists():
            sys.exit(f"{needed} does not exist. Run train.py first.")
    whole = work / "whole.gguf"
    merge(work / "base", work / "adapter", work / "merged")
    subprocess.run([sys.executable, converter(work), work / "merged", "--outfile", whole, "--outtype", "bf16", "--no-mtp"], check=True)
    subprocess.run(["dotnet", "run", "--project", EVALUATE, "-c", "Release", "--", "quantize", whole, output], check=True)
    shutil.rmtree(work / "merged")
    whole.unlink()
    print(f"{output}: {output.stat().st_size / 1e6:.0f} MB")


if __name__ == "__main__":
    main()
