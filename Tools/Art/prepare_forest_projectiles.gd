extends SceneTree

func _initialize():
 var base = "res://Art/Sprite/怪物/小怪/场景1 森林/Projectiles/"
 for key in ["PurpleOrb", "MushroomSpore", "ForestSeed"]:
  var art = Image.load_from_file(base + "Source/" + key + "Source.png")
  var lo = art.get_size()
  var hi = Vector2i(-1, -1)
  for y in range(art.get_height()):
   for x in range(art.get_width()):
    var c = art.get_pixel(x, y)
    if c.a >= 0.5:
     lo = lo.min(Vector2i(x,y)); hi = hi.max(Vector2i(x,y))
    elif c.a > 0:
     c.a = 0; art.set_pixel(x,y,c)
  var crop = art.get_region(Rect2i(lo, hi-lo+Vector2i.ONE))
  var width = 72 if key == "ForestSeed" else 60
  var height = roundi(float(crop.get_height()) * width / crop.get_width())
  crop.resize(width, height, Image.INTERPOLATE_LANCZOS)
  crop.save_png(base + key + ".png")
 quit()
