extends SceneTree

const NAMES := ["EnergyPotion", "HealthPack", "Shield", "AttackSpeedBuff", "Stimulant", "LifeSteal", "SpinningFire", "MixedPickup", "InvincibleDashUnlock", "ArrowTower"]

func _initialize() -> void:
	for item_name in NAMES:
		var source := "res://Art/Sprite/Pickups/Source/%s.png" % item_name
		var image := Image.load_from_file(source)
		if image.is_empty():
			push_error("Missing pickup source: " + source)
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
			push_error("Transparent pickup source: " + source)
			quit(1)
			return
		var cropped := image.get_region(Rect2i(left, top, right - left, bottom - top))
		var scale_factor := 116.0 / maxf(cropped.get_width(), cropped.get_height())
		var width := maxi(1, roundi(cropped.get_width() * scale_factor))
		var height := maxi(1, roundi(cropped.get_height() * scale_factor))
		cropped.resize(width, height, Image.INTERPOLATE_LANCZOS)
		var output := Image.create(128, 128, false, Image.FORMAT_RGBA8)
		output.blit_rect(cropped, Rect2i(0, 0, width, height), Vector2i((128 - width) / 2, (128 - height) / 2))
		var target := "res://Art/Sprite/Pickups/%s.png" % item_name
		var error := output.save_png(target)
		if error != OK:
			push_error("Could not save: " + target)
			quit(1)
			return
		print("PICKUP_ART ", item_name)
	quit()
