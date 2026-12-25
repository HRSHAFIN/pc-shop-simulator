"""Exact text replacements in source files. Used from small scripts: from edit import sub. Keeps each file's line endings and reports texts that were not found once."""
import sys

def sub(path, pairs):
    s = open(path, encoding='utf8', newline='').read()
    crlf = '\r\n' in s
    s = s.replace('\r\n', '\n')
    for a, b in pairs:
        n = s.count(a)
        if n != 1: print(f'!! {path}: found {n} times: {a[:100]!r}'); continue
        s = s.replace(a, b, 1)
    open(path, 'w', encoding='utf8', newline='').write(s.replace('\n', '\r\n') if crlf else s)

def cut(path, start, end, new=''):
    """Replaces everything from the text start up to (not including) the text end."""
    s = open(path, encoding='utf8', newline='').read()
    crlf = '\r\n' in s
    s = s.replace('\r\n', '\n')
    i = s.find(start); j = s.find(end, i + len(start)) if i >= 0 else -1
    if i < 0 or j < 0: print(f'!! {path}: no range {start[:60]!r} … {end[:60]!r}'); return
    s = s[:i] + new + s[j:]
    open(path, 'w', encoding='utf8', newline='').write(s.replace('\n', '\r\n') if crlf else s)
