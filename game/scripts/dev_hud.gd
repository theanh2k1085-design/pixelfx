class_name DevHud
extends CanvasLayer
## Dev HUD — overlay hiệu năng (design/05 §5): fps, draw call, node, RAM, VRAM VFX, tier.
## Bật/tắt bằng F8 trong Main, luôn có trong Benchmark.

var label: Label = null

func _ready() -> void:
	layer = 20
	label = Label.new()
	label.position = Vector2(10, 34)
	label.add_theme_font_size_override("font_size", 11)
	label.add_theme_color_override("font_color", Color(0.65, 1.0, 0.7))
	label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(label)

func _process(_delta: float) -> void:
	if label == null:
		return
	label.text = "fps %d · draw %d · nodes %d · RAM %.1f MB · VFX VRAM %d KB · tier %s" % [
		int(Performance.get_monitor(Performance.TIME_FPS)),
		int(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME)),
		int(Performance.get_monitor(Performance.OBJECT_NODE_COUNT)),
		Performance.get_monitor(Performance.MEMORY_STATIC) / 1048576.0,
		VfxLibrary.vram_kb(),
		Quality.tier_name(),
	]
