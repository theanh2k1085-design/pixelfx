extends Node2D
## HillsLayer — dải đồi procedural cho parallax xa (design/01 §3.1). Vẽ 1 lần, rộng 20000 px.

class_name HillsLayer

@export var band_color := Color8(52, 74, 96)
@export var base_y := 240.0
@export var amplitude := 70.0
@export var width := 20000.0
@export var step := 64.0

func _draw() -> void:
	var pts := PackedVector2Array()
	pts.append(Vector2(-1000, 400))
	var x := -1000.0
	while x < width:
		var y := base_y + sin(x * 0.0022) * amplitude + sin(x * 0.0071 + 1.7) * amplitude * 0.45
		pts.append(Vector2(x, y))
		x += step
	pts.append(Vector2(width, 400))
	draw_colored_polygon(pts, band_color)
