extends SceneTree

func clean_crop(image: Image) -> Image:
 for y in range(image.get_height()):
  for x in range(image.get_width()):
   var c = image.get_pixel(x,y)
   if c.a < 0.5:
    c.a = 0
    image.set_pixel(x,y,c)
 return image.get_region(image.get_used_rect())

func _initialize():
 var base = "res://Art/Effects/WorldFragments/"
 for kind in ["Stone", "Leaf"]:
  var sheet = Image.load_from_file(base + "Source/" + kind + "FragmentsSource.png")
  var cell = Vector2i(sheet.get_width()/3, sheet.get_height()/2)
  for i in range(6):
   var image = clean_crop(sheet.get_region(Rect2i(Vector2i(i%3, i/3)*cell,cell)))
   var size = Vector2(image.get_size())
   var factor = 64 / maxf(size.x,size.y)
   image.resize(roundi(size.x*factor),roundi(size.y*factor),Image.INTERPOLATE_LANCZOS)
   image.save_png(base+kind+str(i)+".png")
 var projectiles = "res://Art/Sprite/怪物/小怪/场景1 森林/Projectiles/"
 for kind in ["PurpleOrb", "MushroomSpore", "ForestSeed"]:
  var image = clean_crop(Image.load_from_file(projectiles+"Source/"+kind+"Source.png"))
  var width = 72 if kind=="ForestSeed" else 60
  var height = roundi(float(image.get_height())*width/image.get_width())
  image.resize(width,height,Image.INTERPOLATE_LANCZOS)
  image.save_png(projectiles+kind+".png")
 quit()
