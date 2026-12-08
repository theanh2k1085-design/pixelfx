extends Node2D
## SunMoon — mặt trời/mặt trăng đi cung trên nền trời theo TimeOfDay (design/01 §5.3).

func _process(_delta: float) -> void:
	queue_redraw()

func _draw() -> void:
	var h := TimeOfDay.hour
	var day := h >= 5.0 and h <= 21.0
	var t: float
	if day:
		t = clampf((h - 5.0) / 16.0, 0.0, 1.0)
	else:
		t = clampf(fposmod(h - 21.0, 24.0) / 8.0, 0.0, 1.0)
	var x := lerpf(50.0, 590.0, t)
	var y := 170.0 - sin(t * PI) * 118.0
	if day:
		draw_circle(Vector2(x, y), 28, Color(1.0, 0.93, 0.72, 0.16))
		draw_circle(Vector2(x, y), 15, Color(1.0, 0.96, 0.80))
	else:
		draw_circle(Vector2(x, y), 22, Color(0.82, 0.88, 1.0, 0.14))
		draw_circle(Vector2(x, y), 12, Color(0.93, 0.95, 1.0))
		draw_circle(Vector2(x + 5.0, y - 4.0), 10, Color(0.12, 0.15, 0.28))   # lưỡi liềm
