extends SceneTree
func _initialize():
 var atlas=Image.load_from_file("res://Art/Effects/WorldFragments/Source/WoodFragments.png")
 var cell=Vector2i(atlas.get_width()/3,atlas.get_height()/2)
 for i in range(6):
  var image=atlas.get_region(Rect2i(Vector2i(i%3,i/3)*cell,cell))
  var lo=image.get_size();var hi=Vector2i(-1,-1)
  for y in range(image.get_height()):
   for x in range(image.get_width()):
    var c=image.get_pixel(x,y)
    if c.a<0.4:
     c.a=0;image.set_pixel(x,y,c)
    if c.a>=0.5:
     lo=lo.min(Vector2i(x,y));hi=hi.max(Vector2i(x,y))
  var crop=image.get_region(Rect2i(lo,hi-lo+Vector2i.ONE))
  var factor=88.0/maxi(crop.get_width(),crop.get_height())
  var size=Vector2i(roundi(crop.get_width()*factor),roundi(crop.get_height()*factor))
  crop.resize(size.x,size.y,Image.INTERPOLATE_LANCZOS)
  var result=Image.create(96,96,false,Image.FORMAT_RGBA8)
  result.blit_rect(crop,Rect2i(Vector2i.ZERO,size),(Vector2i(96,96)-size)/2)
  result.save_png("res://Art/Effects/WorldFragments/Wood"+str(i)+".png")
 quit()
