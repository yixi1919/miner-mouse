extends SceneTree

func _initialize():
 for key in ["Coin", "Gem", "MagicParticle"]:
  var source=Image.load_from_file("res://Art/UI/Resources/Source/"+key+".png")
  var crop=source.get_region(source.get_used_rect())
  var factor=112.0/maxi(crop.get_width(),crop.get_height())
  var size=Vector2i(roundi(crop.get_width()*factor),roundi(crop.get_height()*factor))
  crop.resize(size.x,size.y,Image.INTERPOLATE_LANCZOS)
  var result=Image.create(128,128,false,Image.FORMAT_RGBA8)
  result.blit_rect(crop,Rect2i(Vector2i.ZERO,size),(Vector2i(128,128)-size)/2)
  result.save_png("res://Art/UI/Resources/"+key+".png")
 quit()
