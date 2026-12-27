"""Convert Unity's UnearthlyRed4k.hdr (Radiance RGBE equirectangular) into
OpenGL cubemap face PNGs matching Unity's Cubemap import (sRGB, max 2048).

Output: model/textures/skybox/UnearthlyRed_{px,nx,py,ny,pz,nz}.png
"""
import math
import os
import struct
import sys

import numpy as np
from PIL import Image

HDR_SOURCE = r"D:/UnityProjects/AnUnfinishedScene/Assets/SkySeries Freebie/FreebieHdri/UnearthlyRed4k.hdr"
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT_DIR = os.path.join(ROOT, "model", "textures", "skybox")
FACE_SIZE = 1024
EXPOSURE = 1.0


def read_radiance_hdr(path):
    with open(path, "rb") as f:
        data = f.read()

    pos = 0
    # Radiance header: metadata lines, blank line, then resolution line
    while True:
        end = data.index(b"\n", pos)
        line = data[pos:end].rstrip(b"\r")
        pos = end + 1
        if not line:
            break
    end = data.index(b"\n", pos)
    parts = data[pos:end].split()
    pos = end + 1
    height = int(parts[1])
    width = int(parts[3])

    rgbe = np.empty((height, width, 4), dtype=np.uint8)
    for y in range(height):
        first = data[pos:pos + 4]
        pos += 4
        if width >= 8 and first[0] == 2 and first[1] == 2 and (first[2] << 8 | first[3]) == width:
            # new RLE format: 4 channels, each run-length encoded
            for c in range(4):
                out = bytearray()
                while len(out) < width:
                    code = data[pos]
                    pos += 1
                    if code > 128:
                        count = code - 128
                        val = data[pos]
                        pos += 1
                        out.extend([val] * count)
                    else:
                        count = code
                        out.extend(data[pos:pos + count])
                        pos += count
                rgbe[y, :, c] = np.frombuffer(out, dtype=np.uint8, count=width)
        else:
            # old raw format
            raw = np.frombuffer(first + data[pos:pos + width * 4 - 4], dtype=np.uint8, count=width * 4)
            pos += width * 4 - 4
            rgbe[y] = raw.reshape(width, 4)

    e = rgbe[..., 3].astype(np.float32)
    scale = np.where(e > 0, np.exp2(e - 136.0), 0.0)
    rgb = (rgbe[..., :3].astype(np.float32) + 0.5) * scale[..., None]
    return rgb


def linear_to_srgb(x):
    x = np.clip(x, 0.0, 1.0)
    return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(x, 1.0 / 2.4) - 0.055)


def sample_equirect(rgb, dx, dy, dz):
    h, w, _ = rgb.shape
    u = np.arctan2(dz, dx) / (2.0 * math.pi) + 0.5
    v = np.arcsin(np.clip(dy, -1.0, 1.0)) / math.pi + 0.5
    x = np.mod(u, 1.0) * w - 0.5
    y = (1.0 - v) * h - 0.5
    x0 = np.floor(x).astype(np.int32) % w
    x1 = (x0 + 1) % w
    y0 = np.clip(np.floor(y).astype(np.int32), 0, h - 1)
    y1 = np.clip(y0 + 1, 0, h - 1)
    fx = (x - np.floor(x)).astype(np.float32)[..., None]
    fy = (y - np.floor(y)).astype(np.float32)[..., None]
    c00 = rgb[y0, x0]
    c10 = rgb[y0, x1]
    c01 = rgb[y1, x0]
    c11 = rgb[y1, x1]
    return (c00 * (1 - fx) + c10 * fx) * (1 - fy) + (c01 * (1 - fx) + c11 * fx) * fy


def main():
    hdr = read_radiance_hdr(HDR_SOURCE)
    print(f"HDR {hdr.shape}, min={hdr.min():.4f} max={hdr.max():.4f} mean={hdr.mean():.4f}")
    print("p50/p90/p99:", np.percentile(hdr, [50, 90, 99]))

    s = FACE_SIZE
    # PNG row 0 is the top of the face (v = +1); OpenGL uploads flipped to put row 0 at v = 0.
    axis = np.linspace(1.0, -1.0, s, dtype=np.float32)
    u, v = np.meshgrid(axis, axis)
    ones = np.ones_like(u)
    faces = {
        "px": (ones, -v, -u),
        "nx": (-ones, -v, u),
        "py": (u, ones, v),
        "ny": (u, -ones, -v),
        "pz": (u, -v, ones),
        "nz": (-u, -v, -ones),
    }

    os.makedirs(OUT_DIR, exist_ok=True)
    for name, (dx, dy, dz) in faces.items():
        inv_len = 1.0 / np.sqrt(dx * dx + dy * dy + dz * dz)
        sampled = sample_equirect(hdr, dx * inv_len, dy * inv_len, dz * inv_len) * EXPOSURE
        srgb = (linear_to_srgb(sampled) * 255.0 + 0.5).astype(np.uint8)
        out = os.path.join(OUT_DIR, f"UnearthlyRed_{name}.png")
        Image.fromarray(srgb, "RGB").save(out)
        print("wrote", out, "mean", srgb.mean(axis=(0, 1)).round(1))


if __name__ == "__main__":
    main()
