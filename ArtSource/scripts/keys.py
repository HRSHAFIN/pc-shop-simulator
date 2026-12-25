"""Key positions of the three keyboard layouts, in key units: (x, y, width, height, legend)."""
MAIN = [
    [("`", 1)] + [(c, 1) for c in "1234567890-="] + [("Back", 2)],
    [("Tab", 1.5)] + [(c, 1) for c in "QWERTYUIOP[]"] + [("\\", 1.5)],
    [("Caps", 1.75)] + [(c, 1) for c in "ASDFGHJKL;'"] + [("Enter", 2.25)],
    [("Shift", 2.25)] + [(c, 1) for c in "ZXCVBNM,./"] + [("Shift", 2.75)],
    [("Ctrl", 1.25), ("Win", 1.25), ("Alt", 1.25), ("", 6.25), ("Alt", 1.25), ("Win", 1.25), ("Menu", 1.25), ("Ctrl", 1.25)]]


def layout(kind):
    k = []
    if kind == "65":
        rows = [[("Esc", 1)] + MAIN[0][1:], MAIN[1], MAIN[2], MAIN[3][:-1] + [("Shift", 1.75)],
                [("Ctrl", 1.25), ("Win", 1.25), ("Alt", 1.25), ("", 6.25), ("Alt", 1), ("Fn", 1), ("Ctrl", 1)]]
        for r, row in enumerate(rows):
            x = 0
            for t, w in row: k.append((x, r, w, 1, t)); x += w
            k.append((15, r, 1, 1, ("Del", "PgUp", "PgDn", "End", "\u2192")[r]))
        return k + [(14, 3, 1, 1, "\u2191"), (13, 4, 1, 1, "\u2190"), (14, 4, 1, 1, "\u2193")], (16, 5)
    x = 0
    for i, t in enumerate(["Esc"] + [f"F{i}" for i in range(1, 13)]): k.append(([0, 2, 3, 4, 5, 6.5, 7.5, 8.5, 9.5, 11, 12, 13, 14][i], 0, 1, 1, t))
    for r, row in enumerate(MAIN):
        x = 0
        for t, w in row: k.append((x, r + 1.25, w, 1, t)); x += w
    for i, t in enumerate(("Prt", "Scr", "Pau")): k.append((15.25 + i, 0, 1, 1, t))
    for i, t in enumerate(("Ins", "Home", "PgUp", "Del", "End", "PgDn")): k.append((15.25 + i % 3, 1.25 + i // 3, 1, 1, t))
    k += [(16.25, 4.25, 1, 1, "\u2191"), (15.25, 5.25, 1, 1, "\u2190"), (16.25, 5.25, 1, 1, "\u2193"), (17.25, 5.25, 1, 1, "\u2192")]
    if kind == "tkl": return k, (18.25, 6.25)
    for i, t in enumerate(("Num", "/", "*", "-")): k.append((18.5 + i, 1.25, 1, 1, t))
    for r, row in enumerate(("789", "456", "123")): k += [(18.5 + i, 2.25 + r, 1, 1, t) for i, t in enumerate(row)]
    return k + [(21.5, 2.25, 1, 2, "+"), (21.5, 4.25, 1, 2, "Ent"), (18.5, 5.25, 2, 1, "0"), (20.5, 5.25, 1, 1, ".")], (22.5, 6.25)
