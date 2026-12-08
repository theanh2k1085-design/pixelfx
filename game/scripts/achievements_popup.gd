extends Control
## AchievementsPopup — sổ thành tựu: đã mở khoá (✅) / còn khoá, kèm thưởng.

class_name AchievementsPopup

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.size = Vector2(1280, 720)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(520, 320)
	panel.position = Vector2(60, 22)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(40, 32, 26, 246)
	sb.border_color = Color8(220, 180, 110)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(6)
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 6)
	panel.add_child(v)

	var title := Label.new()
	title.text = "🏆 THÀNH TỰU"
	title.add_theme_font_size_override("font_size", 15)
	title.add_theme_color_override("font_color", Color8(240, 205, 130))
	v.add_child(title)

	var scroll := ScrollContainer.new()
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	v.add_child(scroll)
	var list := VBoxContainer.new()
	list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	list.add_theme_constant_override("separation", 8)
	scroll.add_child(list)

	for id in ContentDB.achievements:
		var a: Dictionary = ContentDB.achievements[id]
		var done: bool = GameState.ach_done.has(id)
		var row := VBoxContainer.new()
		row.add_theme_constant_override("separation", 2)
		var head := Label.new()
		head.text = "%s %s" % ["✅" if done else "🔒", str(a.get("name", id))]
		head.add_theme_font_size_override("font_size", 12)
		head.add_theme_color_override("font_color",
			Color8(240, 210, 130) if done else Color8(170, 170, 185))
		row.add_child(head)
		var desc := Label.new()
		desc.text = "    %s" % str(a.get("desc", ""))
		desc.add_theme_font_size_override("font_size", 10)
		desc.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
		row.add_child(desc)
		var rw := _reward_text(a.get("reward", {}))
		if rw != "":
			var rl := Label.new()
			rl.text = "    Thưởng: " + rw
			rl.add_theme_font_size_override("font_size", 9)
			rl.add_theme_color_override("font_color", Color8(210, 190, 130))
			row.add_child(rl)
		list.add_child(row)

	var close := Button.new()
	close.text = "✕ Đóng"
	close.custom_minimum_size = Vector2(150, 44)
	close.pressed.connect(queue_free)
	v.add_child(close)

func _reward_text(reward: Dictionary) -> String:
	var parts := PackedStringArray()
	if float(reward.get("tu_vi", 0)) > 0:
		parts.append("+%d tu vi" % int(reward.get("tu_vi", 0)))
	for it in reward.get("items", []):
		var item := ContentDB.item(str(it.get("id", "")))
		parts.append("%s ×%d" % [str(item.get("name", it.get("id"))), int(it.get("count", 1))])
	return " · ".join(parts)
