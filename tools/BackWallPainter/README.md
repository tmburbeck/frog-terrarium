# Back wall painter

Paints the three realistic pictures for the back wall (sunken ship, city skyline, outer space) from maths alone, with no
photos or downloaded models. `ship.glsl`, `city.glsl` and `space.glsl` each say what light comes from every point of a
picture 48 units wide and 5 tall; `common.glsl` has the parts they share. The left edge meets the right edge.

Needs Node with Playwright and Python with numpy and Pillow. From this folder:

```
for s in ship city space; do node paint.js $s 8192 1024 2 /tmp/$s.raw; done      # several minutes each
W=../../Assets/Resources/FrogTerrarium/Walls
python3 finish.py /tmp/ship.raw 8192 1024 0.9 0.75 $W/SunkenShip.jpg
python3 finish.py /tmp/city.raw 8192 1024 1.1 0.88 $W/CitySkyline.jpg
python3 finish.py /tmp/space.raw 8192 1024 0.9 0.88 $W/OuterSpace.jpg
python3 depth.py 8192 1024 /tmp/ship.raw /tmp/city.raw /tmp/space.raw ../../Assets/Scripts/Simulation/Looks/BackWallPictures.Near.cs
```

For a quick look while changing a recipe, paint it small (`3072 320 1`), or paint one window of the full picture:
`node paint.js ship 8192 1024 1 /tmp/part.raw 4096,150,896,640` and then `finish.py /tmp/part.raw 896 640 0.9 0.75 part.jpg`.
See them on a tank with `tools/RoomPreview`.
