extends Node2D
## FloatText — số liệu bay lên rồi mờ dần (sát thương, nhặt đồ, tu vi).
## Label thuần, không font binary; tự xoá sau LIFETIME giây.

class_name FloatText

const LIFETIME := 1.1

var _label: Label = null
var _life := 0.0

static func spawn(parent: Node, pos: Vector2, text: String, color: Color) -> void:
	if parent == null:
		return
	var f := FloatText.new()
	f.position = pos + Vector2(randf_range(-10, 10), 0)
	parent.add_child(f)
	f._label = Label.new()
	f._label.text = text
	f._label.add_theme_font_size_override("font_size", 13)
	f._label.add_theme_color_override("font_color", color)
	f._label.position = Vector2(-34, -44)
	f._label.size = Vector2(68, 20)
	f._label.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	f._label.mouse_filter = Control.MOUSE_FILTER_IGNORE
	f.add_child(f._label)

func _process(delta: float) -> void:
	_life += delta
	position.y -= 34.0 * delta
	if _label:
		_label.modulate.a = clampf(1.0 - _life / LIFETIME, 0.0, 1.0)
	if _life >= LIFETIME:
		queue_free()
