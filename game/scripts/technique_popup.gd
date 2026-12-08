extends Control
## TechniquePopup — chọn công pháp đang tu: liệt kê content/techniques.json kèm
## điều kiện học (cảnh giới + linh căn) và passive. Đổi = giữ tier 1, áp dụng ngay.

class_name TechniquePopup

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.size = Vector2(1280, 720)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(540, 330)
	panel.position = Vector2(50, 16)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(30, 26, 48, 246)
	sb.border_color = Color8(170, 150, 220)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(6)
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 6)
	panel.add_child(v)

	var title := Label.new()
	title.text = "📖 TU LUYỆN CÔNG PHÁP"
	title.add_theme_font_size_override("font_size", 15)
	title.add_theme_color_override("font_color", Color8(200, 185, 245))
	v.add_child(title)

	var scroll := ScrollContainer.new()
	scroll.size_flags_vertical = Control.SIZE_EXPAND_FILL
	v.add_child(scroll)
	var list := VBoxContainer.new()
	list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	list.add_theme_constant_override("separation", 10)
	scroll.add_child(list)

	for id in ContentDB.techniques:
		var t: Dictionary = ContentDB.techniques[id]
		var row := VBoxContainer.new()
		row.add_theme_constant_override("separation", 2)
		var head := HBoxContainer.new()
		head.add_theme_constant_override("separation", 8)
		row.add_child(head)
		var name_l := Label.new()
		var active_now: bool = GameState.active != null and GameState.active.technique_id == id
		name_l.text = "%s  [%s · %s]" % ["★ " if active_now else "  ",
			str(t.get("name", id)), str(t.get("grade", ""))]
		name_l.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		name_l.add_theme_font_size_override("font_size", 12)
		name_l.add_theme_color_override("font_color",
			Color8(250, 220, 130) if active_now else Color8(225, 225, 245))
		head.add_child(name_l)
		var btn := Button.new()
		btn.text = "Đang tu" if active_now else "Tu luyện ▸"
		btn.custom_minimum_size = Vector2(110, 40)
		btn.disabled = active_now or not _can_learn(t)
		btn.pressed.connect(_on_learn.bind(str(id)))
		head.add_child(btn)

		var lines := PackedStringArray()
		lines.append("Ngũ hành: %s · Tầng hiện tại: %d" % [str(t.get("element", [])),
			GameState.active.technique_tier if active_now and GameState.active else 1])
		for p in t.get("passives", []):
			lines.append("  • %s +%.0f%%/tầng" % [str(p.get("stat", "")), float(p.get("per_tier", 0)) * 100])
		var learn: Dictionary = t.get("learn", {})
		lines.append("Điều kiện: cảnh giới %s · linh căn %s" % [
			str(ContentDB.realm(str(learn.get("realm", ""))).get("name", learn.get("realm", "?"))),
			str(learn.get("linh_can_any", []))])
		var desc := Label.new()
		desc.text = "\n".join(lines)
		desc.add_theme_font_size_override("font_size", 10)
		desc.add_theme_color_override("font_color", Color8(185, 185, 210))
		row.add_child(desc)
		list.add_child(row)

	var close := Button.new()
	close.text = "✕ Đóng"
	close.custom_minimum_size = Vector2(150, 44)
	close.pressed.connect(queue_free)
	v.add_child(close)

func _can_learn(t: Dictionary) -> bool:
	if GameState.active == null:
		return false
	var learn: Dictionary = t.get("learn", {})
	var need := ContentDB.realm(str(learn.get("realm", "")))
	var have := ContentDB.realm(GameState.active.realm_id)
	if int(have.get("order", 0)) < int(need.get("order", 0)):
		return false
	var any: Array = learn.get("linh_can_any", [])
	if any.is_empty():
		return true
	var c: Dictionary = GameState.active.linh_can
	return str(c.get("chinh", "")) in any or str(c.get("phu", "")) in any

func _on_learn(id: String) -> void:
	if GameState.active == null or not _can_learn(ContentDB.technique(id)):
		return
	GameState.active.technique_id = id
	GameState.active.technique_tier = 1
	Sfx.play("levelup", -6.0)
	get_parent().add_child(TechniquePopup.new())   # dựng lại trạng thái ★
	queue_free()
