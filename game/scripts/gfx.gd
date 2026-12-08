class_name Gfx
extends RefCounted
## Tiện ích đồ họa không asset: texture đèn radial, v.v.

static func radial_light(size := 256, color := Color(1, 1, 1)) -> GradientTexture2D:
	var g := Gradient.new()
	g.offsets = PackedFloat32Array([0.0, 0.35, 1.0])
	g.colors = PackedColorArray([color, Color(color.r, color.g, color.b, color.a * 0.45), Color(color.r, color.g, color.b, 0.0)])
	var tex := GradientTexture2D.new()
	tex.gradient = g
	tex.fill = GradientTexture2D.FILL_RADIAL
	tex.fill_from = Vector2(0.5, 0.5)
	tex.fill_to = Vector2(0.5, 0.0)
	tex.width = size
	tex.height = size
	return tex
