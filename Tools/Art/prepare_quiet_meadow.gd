extends SceneTree
func _initialize():
 var base = "res://Art/Sprite/背景与障碍物/场景1/"
 var ground = Image.load_from_file(base + "Source/GroundV3Source.png")
 ground.resize(1254, 1254, Image.INTERPOLATE_LANCZOS)
 ground.save_png(base + "QuietGround.png")
 for key in ["A", "B", "C"]:
  var art = Image.load_from_file(base + "Source/Bush" + key + "Source.png")
  var lo = Vector2i(art.get_width(), art.get_height())
  var hi = Vector2i(-1,-1)
  for y in range(art.get_height()):
   for x in range(art.get_width()):
    var c = art.get_pixel(x,y)
    if c.a >= 0.5:
     lo = lo.min(Vector2i(x,y)); hi = hi.max(Vector2i(x,y))
    elif c.a > 0:
     c.a = 0; art.set_pixel(x,y,c)
  var crop = art.get_region(Rect2i(lo, hi-lo+Vector2i.ONE))
  var size = Vector2(crop.get_size())
  var factor = float({"A": 112, "B": 136, "C": 144}[key]) / size.x
  crop.resize(roundi(size.x*factor), roundi(size.y*factor), Image.INTERPOLATE_LANCZOS)
  crop.save_png(base + "Grass" + key + ".png")
 quit()
