extends SceneTree

func solid_bounds(image: Image) -> Rect2i:
 var lo=image.get_size(); var hi=Vector2i(-1,-1)
 for y in range(image.get_height()):
  for x in range(image.get_width()):
   if image.get_pixel(x,y).a>=0.5:
    lo=lo.min(Vector2i(x,y));hi=hi.max(Vector2i(x,y))
 return Rect2i(lo,hi-lo+Vector2i.ONE)

func fit_rock(key: String, destination: String):
 var source=Image.load_from_file("res://Art/Sprite/背景与障碍物/场景1/Source/"+key+".png")
 var original=Image.load_from_file("res://Art/遗产/20261016/场景1/第六次调整前/Runtime-"+key+".png")
 var area=solid_bounds(original)
 var crop=source.get_region(solid_bounds(source))
 var factor=minf(float(area.size.x)/crop.get_width(),float(area.size.y)/crop.get_height())
 var size=Vector2i(roundi(crop.get_width()*factor),roundi(crop.get_height()*factor))
 crop.resize(size.x,size.y,Image.INTERPOLATE_LANCZOS)
 var result=Image.create(original.get_width(),original.get_height(),false,Image.FORMAT_RGBA8)
 result.blit_rect(crop,Rect2i(Vector2i.ZERO,size),area.position+(area.size-size)/2)
 result.save_png(destination)

func _initialize():
 for key in ["CommonRockA","CommonRockB","CommonRockC","MossRock"]:
  fit_rock(key,"res://Art/Sprite/背景与障碍物/场景1/"+key+".png")
 fit_rock("MineRock","res://Art/Sprite/背景与障碍物/场景2/石块/石头1.png")
 fit_rock("MineStoneSheet","res://Art/Sprite/背景与障碍物/场景2/石头.png")
 var arrow=Image.load_from_file("res://Art/Sprite/Weapons/Source/Arrow.png")
 var crop=arrow.get_region(solid_bounds(arrow))
 crop.resize(44,roundi(44.0*crop.get_height()/crop.get_width()),Image.INTERPOLATE_LANCZOS)
 crop.save_png("res://Art/Sprite/Weapons/Arrow.png")
 quit()
