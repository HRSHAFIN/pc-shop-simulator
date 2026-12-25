# 7. Risks and limits

What is not certain, how likely it is to matter, and what to do.

## Not tested

| What | Why | What to do |
|---|---|---|
| **Weaker graphics cards** | Only an RTX 5070 Ti was available. The first start measures the card and picks the quality; larger screens stood in for slower cards in the test (4K gave *Medium*) | If it stutters, choose *Low* or *Medium* in the settings |
| **AMD and Intel graphics, older Windows** | Not available | Same |
| **Two real computers, internet** | Co-op ran between two games on one computer | Try it in the home network first, then over the internet with port 27350 open |
| **Real controller, vibration** | All input was simulated | Play ten minutes with it |
| **Sound by ear** | Loudness was measured by the broadcast standard and every sound looked at as a spectrogram, but nobody has listened to it | Listen, and set the volumes in the settings |
| **Fun and difficulty** | The automatic shopkeeper shows that the economy works, not that it is exciting | Play a week in the game |

## Known limits

- **People** come from a free library of 2020 with own improvements. From very near they look dated.
- **Soft shadows** are slightly grainy in close-ups on *High*; *Ultra* is smoother.
- **Loading** takes some seconds at the first start, because shaders are prepared.
- **Co-op** needs the same version on all computers and ends when the host leaves.
- **Size:** 1.3 GB, mostly pictures of boxes and people.
- **English only.**

## Risks when going further

| Risk | Likely | Damage | Answer |
|---|---|---|---|
| Names of the game or brands already belong to somebody | medium | high | They were invented but not checked. Search for trademarks before publishing |
| Windows warns about the program | certain | small | Buy a certificate and sign it, or publish through a shop |
| Lost work: the project exists on one disk, and nothing is committed to Git yet | medium | high | Make a first commit and a backup. The folder holds large files; use Git LFS or a plain copy |
| A new version of Godot changes something | medium | medium | Stay on 4.8; it lies in `Tools/` and does not update itself |
| Co-op runs apart after a change in the rules | medium | medium | Follow the rules in the developer notes; the tests compare two shops, and the host repairs differences |
| Balance tips after new products or prices | medium | medium | Run `check.sh` and look at cash and bankruptcies |
| Old saves break | small | high | Add new things to `CatchUp()`. A test plays three days in a game from an older version |

## Solved on the way

| Risk of the first plan | How it was solved |
|---|---|
| No money for assets | Everything made by scripts, plus few free sources with clear licences |
| Real-time bounce light too slow or unstable | Baked in three layers that can be mixed |
| Customers get stuck in player-made layouts | Layouts that block the way are refused; people who cannot reach a goal choose another |
| Assembly becomes tedious | One key does the next step; equipment and technicians take work away |
| Goods doubled or lost | Every item is in one place; the books are checked during all tests |
| Co-op doubles the work | One command path for everybody from the first day |
