extends Control
## TitleMenu — màn hình tiêu đề mở game: Chơi mới / Tiếp tục (nếu có save) /
## Cài đặt / Thoát. Đóng băng thế giới sau lưng (get_tree().paused).

class_name TitleMenu

signal start_pressed

func _ready() -> void:
	process_mode = Node.PROCESS_MODE_ALWAYS
	set_anchors_preset(Control.PRESET_FULL_RECT)

	# nền gradient 2 dải + vòng rune quay sau tiêu đề
	var top := ColorRect.new()
	top.color = Color8(16, 14, 34)
	top.size = Vector2(1280, 420)
	add_child(top)
	var bottom := ColorRect.new()
	bottom.color = Color8(30, 26, 52)
	bottom.position = Vector2(0, 420)
	bottom.size = Vector2(1280, 300)
	add_child(bottom)

	var vfx := VfxLibrary.play(self, "rune-circle", Vector2(320, 150))
	if vfx:
		vfx.modulate = Color(1, 1, 1, 0.5)

	var v := VBoxContainer.new()
	v.set_anchors_preset(Control.PRESET_CENTER)
	v.offset_left = -170
	v.offset_top = -150
	v.offset_right = 170
	v.offset_bottom = 170
	v.add_theme_constant_override("separation", 12)
	add_child(v)

	var title := Label.new()
	title.text = "TU TIÊN"
	title.add_theme_font_size_override("font_size", 34)
	title.add_theme_color_override("font_color", Color8(230, 196, 120))
	title.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(title)

	var sub := Label.new()
	sub.text = "Tử Khí Tông · bản demo pixel HD-2D"
	sub.add_theme_font_size_override("font_size", 12)
	sub.add_theme_color_override("font_color", Color8(170, 170, 200))
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(sub)

	var btn_new := _btn("▶  Chơi mới")
	btn_new.pressed.connect(_start)
	v.add_child(btn_new)

	var btn_continue := _btn("↻  Tiếp tục (bản lưu mới nhất)")
	btn_continue.disabled = SaveMgr.latest_slot() == ""
	btn_continue.pressed.connect(func():
		var s := SaveMgr.latest_slot()
		if s != "" and SaveMgr.load_game(s) == OK:
			_start())
	v.add_child(btn_continue)

	var btn_settings := _btn("⚙  Cài đặt")
	btn_settings.pressed.connect(func():
		var pop := SettingsPopup.new()
		pop.process_mode = Node.PROCESS_MODE_ALWAYS
		add_child(pop))
	v.add_child(btn_settings)

	var btn_quit := _btn("✕  Thoát")
	btn_quit.pressed.connect(func():
		get_tree().quit())
	v.add_child(btn_quit)

	var credit := Label.new()
	credit.text = "design/ + game/ — Godot 4 · Android · dữ liệu JSON"
	credit.add_theme_font_size_override("font_size", 9)
	credit.add_theme_color_override("font_color", Color8(120, 120, 150))
	credit.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	v.add_child(credit)

func _unhandled_input(e: InputEvent) -> void:
	# Back/Esc ở màn hình tiêu đề = thoát game
	if e.is_action_pressed("ui_cancel"):
		get_tree().quit()

func _btn(text: String) -> Button:
	var b := Button.new()
	b.text = text
	b.custom_minimum_size = Vector2(320, 52)
	b.add_theme_font_size_override("font_size", 14)
	return b

func _start() -> void:
	start_pressed.emit()
	queue_free()
