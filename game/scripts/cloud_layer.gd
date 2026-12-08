extends Node2D
## CloudLayer — mây trôi procedural (parallax) — design/01 §3.1.

class_name CloudLayer

@export var speed := 6.0
@export var cloud_color := Color(1, 1, 1, 0.8)

var _drift := 0.0

func _process(delta: float) -> void:
	_drift = fposmod(_drift + speed * delta, 1600.0)
	position.x = -_drift
	queue_redraw()

func _draw() -> void:
	for i in 12:
		var x := i * 340.0 + 40.0
		var y := 34.0 + float((i * 7) % 3) * 34.0
		var s := 0.8 + float(i % 2) * 0.45
		draw_circle(Vector2(x, y), 20.0 * s, cloud_color)
		draw_circle(Vector2(x + 22.0 * s, y + 5.0 * s), 15.0 * s, cloud_color)
		draw_circle(Vector2(x - 20.0 * s, y + 4.0 * s), 13.0 * s, cloud_color)
		draw_rect(Rect2(x - 32.0 * s, y + 1.0 * s, 62.0 * s, 13.0 * s), cloud_color)
