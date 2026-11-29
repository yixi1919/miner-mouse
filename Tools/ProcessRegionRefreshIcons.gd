extends SceneTree

func _initialize() -> void:
	for region in range(1, 7):
		var source := "res://Art/UI/图标/Source/怪物刷新/区域%d.png" % region
		var image := Image.load_from_file(source)
		if image.is_empty():
			push_error("Missing source icon: " + source)
			quit(1)
			return
		var left := image.get_width()
		var top := image.get_height()
		var right := 0
		var bottom := 0
		for y in image.get_height():
			for x in image.get_width():
				if image.get_pixel(x, y).a < 0.12:
					continue
				left = mini(left, x)
				top = mini(top, y)
				right = maxi(right, x + 1)
				bottom = maxi(bottom, y + 1)
		if right <= left or bottom <= top:
			push_error("Transparent source icon: " + source)
			quit(1)
			return
		var crop := image.get_region(Rect2i(left, top, right - left, bottom - top))
		var scale_factor := 230.0 / maxf(crop.get_width(), crop.get_height())
		var width := maxi(1, roundi(crop.get_width() * scale_factor))
		var height := maxi(1, roundi(crop.get_height() * scale_factor))
		crop.resize(width, height, Image.INTERPOLATE_LANCZOS)
		var result := Image.create(256, 256, false, Image.FORMAT_RGBA8)
		result.blit_rect(crop, Rect2i(0, 0, width, height),
			Vector2i((256 - width) / 2, (256 - height) / 2))
		var target := "res://Art/UI/图标/小怪刷新_区域%d.png" % region
		if result.save_png(target) != OK:
			push_error("Cannot save icon: " + target)
			quit(1)
			return
		print("REGION_REFRESH_ICON ", region)
	quit()
