"""Derive cutout parts from approved art; source PNGs are never rewritten.

Prepared paths are reused so Unity sprite GUIDs survive a rerun. Cat 2's feet
are integral to its body illustration and remain there.
"""
import json
from pathlib import Path
from PIL import Image

ROOT = Path(__file__).resolve().parents[1] / "Assets/Art/SlapRound"
manifest = {}
for cat in (1, 2):
    folder = ROOT / "Characters" / f"Cat{cat}"
    originals = {
        "Body": folder / f"Cat{cat}_Body.png",
        "Head": folder / f"Cat{cat}_Head.png",
        "Tail": folder / ("Cat1_Tail.png" if cat == 1 else "Cat2_Tails.png"),
        "Arms": folder / ("Cat1_Arms.png" if cat == 1 else "Cat2_Arm.png"),
    }
    if cat == 1:
        originals["Legs"] = folder / "Cat1_Leg.png"
    for part, path in originals.items():
        source = Image.open(path).convert("RGBA")
        width, height = source.size
        expected = (1024, 1024) if cat == 1 else (1080, 1350)
        if source.size != expected:
            raise ValueError(f"Unexpected canvas: {path} {source.size}")
        if part == "Arms":
            middle = width // 2
            slices = {"LeftArm": (0, 0, middle, height),
                      "RightArm": (middle, 0, width, height)}
        elif part == "Legs":
            # The transparent gap between Cat 1's legs spans y=380..469.
            slices = {"LeftLeg": (0, 0, width, 425),
                      "RightLeg": (0, 425, width, height)}
        else:
            slices = {part: (0, 0, width, height)}
        for name, region in slices.items():
            sub = source.crop(region)
            alpha = sub.getchannel("A")
            bbox = alpha.getbbox()
            if bbox is None:
                raise ValueError(f"Empty part: {path} {name}")
            pad = 6
            box = (max(0, bbox[0] - pad), max(0, bbox[1] - pad),
                   min(sub.width, bbox[2] + pad), min(sub.height, bbox[3] + pad))
            output = folder / "Prepared" / f"{name}.png"
            output.parent.mkdir(exist_ok=True)
            sub.crop(box).save(output, optimize=True)
            absolute = [box[0] + region[0], box[1] + region[1],
                        box[2] + region[0], box[3] + region[1]]
            manifest[f"Cat{cat}/{name}"] = absolute
            print(f"{output.relative_to(ROOT)}: {absolute}")
(ROOT / "Characters" / "prepared-bounds.json").write_text(
    json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
