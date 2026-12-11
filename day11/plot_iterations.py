import sys
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
import numpy as np

here = Path(__file__).parent
src = Path(sys.argv[1]) if len(sys.argv) > 1 else here / "input.iterations.txt"
dst = src.with_suffix(".png")

y = np.loadtxt(src, dtype=np.int64)
x = np.arange(len(y))
diff = np.diff(y)
residual = y - x

print(f"count={len(y)} min={y.min()} max={y.max()}")
print(f"residual (output - initial): min={residual.min()} max={residual.max()}")
bad = np.nonzero(diff != 1)[0]
print(f"non-unit steps: {len(bad)} (first indices: {bad[:10].tolist()})")


def minmax_decimate(x, y, bins=2000):
    # Keep min and max per bin so outliers survive decimation.
    edges = np.linspace(0, len(y), bins + 1, dtype=int)
    xs, ys = [], []
    for a, b in zip(edges[:-1], edges[1:]):
        if b > a:
            seg = y[a:b]
            xs += [x[a + seg.argmin()], x[a + seg.argmax()]]
            ys += [seg.min(), seg.max()]
    order = np.argsort(xs, kind="stable")
    return np.array(xs)[order], np.array(ys)[order]


fig, axes = plt.subplots(3, 1, figsize=(12, 10), sharex=True)

dx, dy = minmax_decimate(x, y)
axes[0].plot(dx, dy, lw=0.8)
axes[0].set_title("Final accumulator vs. initial accumulator")
axes[0].set_ylabel("final acc")

rx, ry = minmax_decimate(x, residual)
axes[1].plot(rx, ry, lw=0.8)
axes[1].set_title("Residual (final - initial)")
axes[1].set_ylabel("final - initial")
axes[1].ticklabel_format(useOffset=False, style="plain", axis="y")

fx, fy = minmax_decimate(x[1:], diff)
axes[2].plot(fx, fy, lw=0.8)
axes[2].set_title("First difference between consecutive iterations")
axes[2].set_ylabel("Δ final acc")
axes[2].set_xlabel("initial accumulator (iteration)")

for ax in axes:
    ax.grid(alpha=0.3)

fig.tight_layout()
fig.savefig(dst, dpi=130)
print(f"saved {dst}")
