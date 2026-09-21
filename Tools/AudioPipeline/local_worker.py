"""Model/NumPy work runs in the existing model environment, never the Unity process."""
import argparse
import json
import math
import os
from pathlib import Path


def tango_wave(engine, job):
    # The installed public generate() wrapper does not expose seed and its
    # inference_flow defaults to zero. Pass the seed to the actual sampler.
    latents = engine.model.inference_flow(job["prompt"], duration=job["duration"],
        num_inference_steps=job["steps"], guidance_scale=job["guidance"], seed=job["seed"])
    return engine.vae.decode(latents.transpose(2, 1)).sample.cpu()[0]


def generate(job, destination):
    # Cached models only. Do not unexpectedly download weights or use a remote service.
    os.environ["HF_HUB_OFFLINE"] = "1"
    os.environ["TRANSFORMERS_OFFLINE"] = "1"
    import torch
    import soundfile as sf
    import numpy as np

    if not torch.cuda.is_available():
        raise RuntimeError("CUDA unavailable in this model environment")
    torch.manual_seed(job["seed"])
    np.random.seed(job["seed"])
    if job["backend"] == "tangoflux":
        from tangoflux import TangoFluxInference
        engine = TangoFluxInference(device="cpu")
        engine.model.eval().to(dtype=torch.bfloat16, device="cuda")
        engine.vae.eval().to(dtype=torch.bfloat16, device="cuda")
        with torch.inference_mode(), torch.autocast("cuda", dtype=torch.bfloat16):
            output = tango_wave(engine, job)
        rate = int(engine.vae.config.sampling_rate)
    else:
        from stable_audio_tools import get_pretrained_model
        from stable_audio_tools.inference.generation import generate_diffusion_cond
        engine, config = get_pretrained_model(job["model"])
        rate = int(config["sample_rate"])
        engine.eval().to(dtype=torch.bfloat16, device="cuda")
        # stable_audio_tools stores the frozen T5 in __dict__, outside registered
        # modules. engine.to() leaves its FP16 position bias behind; Transformers
        # SDPA then overflows converting the BF16 mask sentinel to FP16.
        engine.conditioner.conditioners["prompt"].model.to(dtype=torch.bfloat16)
        # VAE needs an aligned sample count; crop only the extra alignment samples.
        samples = math.ceil(rate * job["duration"] / 2048) * 2048
        with torch.inference_mode(), torch.autocast("cuda", dtype=torch.bfloat16):
            output = generate_diffusion_cond(engine, steps=job["steps"], cfg_scale=job["guidance"],
                conditioning=[{"prompt": job["prompt"], "seconds_start": 0, "seconds_total": job["duration"]}],
                batch_size=1, sample_size=samples, seed=job["seed"], sigma_min=.3, sigma_max=500,
                sampler_type="dpmpp-3m-sde", device="cuda")[0]
    audio = output.float().cpu().numpy().T[:round(rate * job["duration"])]
    if not np.isfinite(audio).all() or len(audio) == 0 or float(np.abs(audio).max()) < 1e-5:
        raise RuntimeError("Model returned invalid or silent audio")
    # FLOAT retains the untouched model output, including peaks outside [-1, 1].
    sf.write(str(destination), audio, rate, subtype="FLOAT")


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("command", choices=["generate", "doctor"])
    parser.add_argument("--job", type=Path)
    parser.add_argument("--source", type=Path)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--report", type=Path)
    args = parser.parse_args()
    if args.command == "doctor":
        import importlib.metadata
        import torch
        print(json.dumps({"cuda": torch.cuda.is_available(), "torch": torch.__version__,
            "gpu": torch.cuda.get_device_name(0) if torch.cuda.is_available() else None,
            "packages": {p: importlib.metadata.version(p) for p in ["numpy", "soundfile", "transformers", "diffusers"]}}))
        return
    job = json.loads(args.job.read_text(encoding="utf-8"))
    generate(job, args.output)


if __name__ == "__main__":
    main()
