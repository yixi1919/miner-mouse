extends SceneTree
func cutout(image: Image) -> Image:
 var lo=image.get_size();var hi=Vector2i(-1,-1)
 for y in range(image.get_height()):
  for x in range(image.get_width()):
   var c=image.get_pixel(x,y)
   if c.a<0.4:
    c.a=0;image.set_pixel(x,y,c)
   if c.a>=0.5:
    lo=lo.min(Vector2i(x,y));hi=hi.max(Vector2i(x,y))
 return image.get_region(Rect2i(lo,hi-lo+Vector2i.ONE))
func _initialize():
 var WoodCrate=Image.load_from_file("res://Art/Sprite/背景与障碍物/场景1/Source/WoodCrate.png")
 var cropWoodCrate=cutout(WoodCrate)
 var factorWoodCrate=minf(70.0/cropWoodCrate.get_width(),68.0/cropWoodCrate.get_height())
 var sizeWoodCrate=Vector2i(roundi(cropWoodCrate.get_width()*factorWoodCrate),roundi(cropWoodCrate.get_height()*factorWoodCrate))
 cropWoodCrate.resize(sizeWoodCrate.x,sizeWoodCrate.y,Image.INTERPOLATE_LANCZOS)
 var outWoodCrate=Image.create(78,76,false,Image.FORMAT_RGBA8)
 outWoodCrate.blit_rect(cropWoodCrate,Rect2i(Vector2i.ZERO,sizeWoodCrate),(Vector2i(78,76)-sizeWoodCrate)/2)
 outWoodCrate.save_png("res://Art/Sprite/背景与障碍物/场景1/WoodCrate.png")
 var WoodBarrel=Image.load_from_file("res://Art/Sprite/背景与障碍物/场景1/Source/WoodBarrel.png")
 var cropWoodBarrel=cutout(WoodBarrel)
 var factorWoodBarrel=minf(72.0/cropWoodBarrel.get_width(),96.0/cropWoodBarrel.get_height())
 var sizeWoodBarrel=Vector2i(roundi(cropWoodBarrel.get_width()*factorWoodBarrel),roundi(cropWoodBarrel.get_height()*factorWoodBarrel))
 cropWoodBarrel.resize(sizeWoodBarrel.x,sizeWoodBarrel.y,Image.INTERPOLATE_LANCZOS)
 var outWoodBarrel=Image.create(80,104,false,Image.FORMAT_RGBA8)
 outWoodBarrel.blit_rect(cropWoodBarrel,Rect2i(Vector2i.ZERO,sizeWoodBarrel),(Vector2i(80,104)-sizeWoodBarrel)/2)
 outWoodBarrel.save_png("res://Art/Sprite/背景与障碍物/场景1/WoodBarrel.png")
 var LargeStoneWall=Image.load_from_file("res://Art/Sprite/背景与障碍物/场景1/Source/LargeStoneWall.png")
 var cropLargeStoneWall=cutout(LargeStoneWall)
 var factorLargeStoneWall=minf(170.0/cropLargeStoneWall.get_width(),142.0/cropLargeStoneWall.get_height())
 var sizeLargeStoneWall=Vector2i(roundi(cropLargeStoneWall.get_width()*factorLargeStoneWall),roundi(cropLargeStoneWall.get_height()*factorLargeStoneWall))
 cropLargeStoneWall.resize(sizeLargeStoneWall.x,sizeLargeStoneWall.y,Image.INTERPOLATE_LANCZOS)
 var outLargeStoneWall=Image.create(178,150,false,Image.FORMAT_RGBA8)
 outLargeStoneWall.blit_rect(cropLargeStoneWall,Rect2i(Vector2i.ZERO,sizeLargeStoneWall),(Vector2i(178,150)-sizeLargeStoneWall)/2)
 outLargeStoneWall.save_png("res://Art/Sprite/背景与障碍物/场景1/LargeStoneWall.png")
 var LargeGoldBoulder=Image.load_from_file("res://Art/Sprite/背景与障碍物/场景1/Source/LargeGoldBoulder.png")
 var cropLargeGoldBoulder=cutout(LargeGoldBoulder)
 var factorLargeGoldBoulder=minf(162.0/cropLargeGoldBoulder.get_width(),132.0/cropLargeGoldBoulder.get_height())
 var sizeLargeGoldBoulder=Vector2i(roundi(cropLargeGoldBoulder.get_width()*factorLargeGoldBoulder),roundi(cropLargeGoldBoulder.get_height()*factorLargeGoldBoulder))
 cropLargeGoldBoulder.resize(sizeLargeGoldBoulder.x,sizeLargeGoldBoulder.y,Image.INTERPOLATE_LANCZOS)
 var outLargeGoldBoulder=Image.create(170,140,false,Image.FORMAT_RGBA8)
 outLargeGoldBoulder.blit_rect(cropLargeGoldBoulder,Rect2i(Vector2i.ZERO,sizeLargeGoldBoulder),(Vector2i(170,140)-sizeLargeGoldBoulder)/2)
 outLargeGoldBoulder.save_png("res://Art/Sprite/背景与障碍物/场景1/LargeGoldBoulder.png")
 quit()


