"""Hip (white sash centre) and front foot (rightmost sandal on the ground) x per frame of a 512 sheet.
usage: python hip_measure.py <clip.png> [frames...]  -> prints frame, hip x, foot x, distance"""
import sys
import numpy as np
import scipy.ndimage as nd
from PIL import Image



def measure(fr):
    a = np.asarray(fr).astype(float); c = a[..., :3]; al = a[..., 3] / 255
    yy = np.arange(512)[:, None]
    foot = (yy >= 420) & (yy <= 478) & (al > 0.5) & (np.sqrt(((c - np.array([205, 160, 90])) ** 2).sum(2)) < 75)
    lab, n = nd.label(nd.binary_closing(foot, iterations=2))
    xs = [nd.center_of_mass(lab == i)[1] for i in range(1, n + 1) if (lab == i).sum() > 30]
    fx = max(xs) if xs else None
    sash = (al > 0.8) & (c.min(2) > 215) & (yy > 200) & (yy < 420)
    lab, n = nd.label(sash)
    # the sash: white pieces (knot + band + ends) that are not long and thin like the blade bevel; take the biggest cluster
    keep = np.zeros_like(sash)
    for i, sl in enumerate(nd.find_objects(lab), 1):
        m = lab == i; h = sl[0].stop - sl[0].start; w = sl[1].stop - sl[1].start
        if m.sum() >= 40 and w <= 60 and min(h, w) / max(h, w) >= 0.25:
            keep |= m
    cl, k = nd.label(nd.binary_dilation(keep, iterations=10))
    big = np.argmax(nd.sum(keep, cl, range(1, k + 1))) + 1
    hy, hx = nd.center_of_mass(keep & (cl == big))
    # hip mass = centre of the body pixels (no blade grey, no skin arms far out) in the band just below the sash centre
    band = (yy >= hy - 5) & (yy <= hy + 35) & (al > 0.6)
    blade = (np.ptp(c, axis=2) < 25) & (c.mean(2) > 110) & (c.mean(2) < 240) & ~nd.binary_dilation(keep, iterations=3)
    body = band & ~blade
    bx = np.nonzero(body)[1]
    lo, hi = np.percentile(bx, 5), np.percentile(bx, 95)
    hx = (lo + hi) / 2
    return hx, hy, fx


if __name__ == "__main__":
    im = Image.open(sys.argv[1]); fs = [int(x) for x in sys.argv[2:]] or range(im.width // 512)
    for i in fs:
        hx, hy, fx = measure(im.crop((512 * i, 0, 512 * i + 512, 512)))
        print(f"frame {i}: hip centre x {hx:.1f} (y {hy:.0f}), front foot x {fx:.1f}, foot - hip {fx - hx:.1f}")
