extends Control
## PauseMenu — menu tạm dừng (Esc / nút Back Android): Tiếp tục · Lưu · Cài đặt · Về tiêu đề.

class_name PauseMenu

signal resume_requested
signal title_requested

var _status: Label = null

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	set_anchors_preset(Control.PRESET_FULL_RECT)

	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.68)
	dim.size = Vector2(1280, 720)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var v := VBoxContainer.new()
	v.set_anchors_preset(Control.PRESET_CENTER)
	v.offset_left = -170
	v.offset_top = -160
	v.offset_right = 170
	v.offset_bottom = 160
	v.add_theme_constant_override("separation", 10)
	add_child(v)

	var title := Label.new()
	title.text = "⏸ TẠM DỪNG"
	title.add_theme_font_size_override("font_size", 20)
	title.add_theme_color_override("font_color", Color8(220, 220, 240))
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(title)

	var b_resume := _btn("▶  Tiếp tục")
	b_resume.pressed.connect(func():
		resume_requested.emit())
	v.add_child(b_resume)

	var b_save := _btn("💾  Lưu game (slot 1)")
	b_save.pressed.connect(func():
		SaveMgr.save_game("slot1")
		Sfx.play("quest", -6.0)
		_status.text = "Đã lưu vào slot 1")
	v.add_child(b_save)

	var b_settings := _btn("⚙  Cài đặt")
	b_settings.pressed.connect(func():
		var pop := SettingsPopup.new()
		pop.process_mode = Node.PROCESS_MODE_ALWAYS
		add_child(pop))
	v.add_child(b_settings)

	var b_title := _btn("🏠  Về màn hình tiêu đề")
	b_title.pressed.connect(func():
		title_requested.emit())
	v.add_child(b_title)

	_status = Label.new()
	_status.add_theme_font_size_override("font_size", 10)
	_status.add_theme_color_override("font_color", Color8(160, 220, 170))
	_status.text = " "
	_status.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(_status)

func _unhandled_input(e: InputEvent) -> void:
	# Esc/Back lần nữa = tiếp tục chơi
	if e.is_action_pressed("ui_cancel"):
		resume_requested.emit()
		get_viewport().set_input_as_handled()

func _btn(text: String) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(320, 48)
	b.add_theme_font_size_override("font_size", 13)
	return b
