extends SceneTree
func _initialize():
 var base = "res://Art/Sprite/背景与障碍物/场景1/Source/"
 var out = "res://Art/Sprite/怪物/小怪/场景1 森林/Animation/"
 DirAccess.make_dir_recursive_absolute(out)
 for key in ["Bee", "QueenBee"]:
  var src = Image.load_from_file(base + key + "FlightSource.png")
  var cell = src.get_size()/2
  var frames = []
  var centers = []
  var bounds = Rect2i()
  for i in range(4):
   var frame = src.get_region(Rect2i(Vector2i(i%2,i/2)*cell,cell))
   var total = Vector2.ZERO
   var n = 0
   for y in range(cell.y):
    for x in range(cell.x):
     var c = frame.get_pixel(x,y)
     if c.a>0.8 and c.r>0.65 and c.g>0.35 and c.g<0.85 and c.b<0.3:
      total+=Vector2(x,y);n+=1
   var center = Vector2i(total/maxi(1,n))
   centers.append(center)
   frames.append(frame)
   var used = frame.get_used_rect()
   used.position-=center
   bounds = used if i==0 else bounds.merge(used)
  var target = Vector2i(133,128) if key=="Bee" else Vector2i(256,239)
  var factor = minf(float(target.x-4)/bounds.size.x,float(target.y-4)/bounds.size.y)
  var fitted = Vector2i(Vector2(bounds.size)*factor)
  var sheet = Image.create(target.x*2,target.y*2,false,Image.FORMAT_RGBA8)
  for i in range(4):
   var canvas = Image.create(bounds.size.x,bounds.size.y,false,Image.FORMAT_RGBA8)
   canvas.blit_rect(frames[i],Rect2i(Vector2i.ZERO,cell),-centers[i]-bounds.position)
   canvas.resize(fitted.x,fitted.y,Image.INTERPOLATE_LANCZOS)
   sheet.blit_rect(canvas,Rect2i(Vector2i.ZERO,fitted),Vector2i(i%2,i/2)*target+(target-fitted)/2)
  sheet.save_png(out+"Forest"+key+"Flight.png")
 quit()
