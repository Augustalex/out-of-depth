# Levels

Each `.txt` file is a level. One thing per line, and `#` starts a comment. Positions are in world units with
(0, 0) in the lower left corner. The player is about four units long. Preview a level without Unity:

    python3 Tools/preview_level.py Assets/Levels/1_shelf.txt preview.png

## The shape

Everything is rock until it is carved out. Edges are roughened and tunnels bent a little, so nothing has to be exact.

| Line | Meaning |
| --- | --- |
| `size w h` | Size of the level |
| `surface y` | Height of the water's surface |
| `room x y rx ry` | An oval cave |
| `box x0 y0 x1 y1` | A square cave, or open sea if it reaches the top |
| `tunnel width x y x y ...` | A passage along a line |
| `rock x y rx ry` | An oval rock put back into open water |
| `wall width x y x y ...` | A ridge or ledge put back along a line |

## The looks

`name`, `subtitle`, `sun` (brightness), `night` (the sky behind the title: 0 at dawn, 0.5 at dusk, 1 at night), `water` and `stone` (red green blue), `seed`, `roughness`, `music`, and `flora`
followed by the plants that grow there.

## What lives there

| Line | Meaning |
| --- | --- |
| `start x y` | Where the player starts |
| `entrance x y` | In the tunnel that the player swims in through, on its way to the start. It has to be a straight way |
| `exit x y toX toY` | Where the level is left, and where the tunnel goes on to: the player swims there by itself while it gets dark |
| `grate x y angle width` | Bars across the way out, which are pulled up when everyone in the level is free |
| `shoal x y species count radius` | Wild fish |
| `reef x y species count` | A home of good fish. Others come when some have left, always from outside the view |
| `raiders x y species count radius` | Enemies on patrol |
| `camp x y species count` | An enemy home. More enemies come, from outside the view, until it is destroyed |
| `big x y` | A big fish that hunts everyone |
| `boss x y kind` | The guard of the exit: `crab`, `jelly` or `warden` |
| `gate x y radius` | A stone that breaks when the boss falls |
| `cage x y number` | One of the family is locked in there: 0 is the elder, 1 the sibling and 2 the little one. One in each level, behind the gate. The exit does not work before it is free |
| `berries x y bushes` | Berries that tanks and workers eat. Each bush has six, and grows one back at a time. Fighters only eat the dead |
| `food x y kind`, `item x y kind count` | Things to find |
| `pebbles x y count` | Pebbles to spit, picked up by swimming close. A few more are left here and there by themselves, and boulders break into them |
| `crack x y radius` | A wall that explosives open |
| `boulder x y radius strength` | A stone that needs this many followers to move |
| `hint x y word` | Where a hint is shown |

Things that stand on the ground are placed on the nearest floor below.

## Between the levels

`between_1.txt` and `between_2.txt` are the places that the player swims through by itself from one level to the next.
They are levels like the others, with a few things of their own. The big things in the distance are placed from the start.

| Line | Meaning |
| --- | --- |
| `path x y x y ...` | The way it swims. The first place is the start |
| `whale x y size distance`, `ray ...`, `jelly ...` | Somebody big far away. 0 is close by, and 1 so far away that it follows the view |
| `giant x y size` | A huge angler that lights up as the player passes. Placed in the level itself |
