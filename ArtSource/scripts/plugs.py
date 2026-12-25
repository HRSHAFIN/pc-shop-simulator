"""Plugs of the leads on the workbench: screen, keyboard and mains. They go in along +x; the origin lies on the face of the socket, the lead leaves at the back."""
from gear import *


def ring(x, w, h, p=5.0, n=32): return [(x, a, b) for a, b in oval(0, 0, w, h, n, p)]


def body(steps, m, p=5.0): return loft([ring(x, w, h, p) for x, w, h in steps], m, 35)


def relief(x0, x1, d0, d1, m, ribs=4):
    """The bendy, ribbed sleeve where the lead leaves the plug."""
    q = []; n = ribs * 2 + 1
    for i in range(n):
        a, b = x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n; d = (d0 + (d1 - d0) * i / n) * (1 if i % 2 == 0 else .80); q += [ring(a, d, d, 2.0), ring(b, d, d, 2.0)]
    return loft(q, m, 30)


def plug_screen(name="PlugScreen"):
    m = G(); s = m["steel"]
    q = [body([(-.002, .0139, .0045), (.0100, .0139, .0045), (.0108, .0131, .0037)], s), body([(-.0004, .0186, .0088), (-.0016, .0204, .0104), (-.0190, .0208, .0108), (-.0270, .0180, .0098), (-.0310, .0120, .0086)], m["rubber"])]
    q += [B((.0100, .0009, .0002), (-.0105, y, .00545), m["satin"], 0) for y in (-.0045, -.0015, .0015, .0045)]
    q.append(relief(-.0300, -.0440, .0086, .0062, m["rubber"])); return join(name, q)


def plug_usb(name="PlugUsb"):
    m = G()
    q = [body([(-.002, .0120, .0045), (.0116, .0120, .0045)], m["steel"], 9), body([(-.0004, .0146, .0070), (-.0014, .0158, .0080), (-.0170, .0160, .0082), (-.0215, .0120, .0072), (-.0235, .0080, .0060)], m["rubber"])]
    q += [B((.0050, .0024, .0002), (-.0090, 0, .0041), m["satin"], 0), relief(-.0230, -.0330, .0060, .0040, m["rubber"], 3)]
    return join(name, q)


def plug_power(name="PlugPower"):
    m = G()
    q = [body([(.0060, .0236, .0160), (.0002, .0240, .0164)], m["rubber"], 7), body([(-.0002, .0268, .0194), (-.0014, .0280, .0206), (-.0150, .0280, .0206), (-.0165, .0250, .0180), (-.0300, .0226, .0168), (-.0340, .0140, .0126)], m["rubber"], 7)]
    q += [B((.0012, .0286, .0014), (-.0115, 0, 0), m["soft"], .0003), relief(-.0330, -.0540, .0122, .0080, m["rubber"], 5)]
    return join(name, q)


JOBS = [("Props", fn) for fn in (plug_screen, plug_usb, plug_power)]
