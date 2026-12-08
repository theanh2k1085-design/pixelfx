extends Control
## InventoryPopup — túi đồ lưới 4 cột (design/02 §3.4 "túi nhẫn cất giữ").

class_name InventoryPopup

var _detail: Label = null

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP

	var dim := ColorRect.new()
	dim.color = Color(0.04, 0.05, 0.09, 0.78)
	dim.set_anchors_preset(Control.PRESET_FULL_RECT)
	add_child(dim)

	var panel := PanelContainer.new()
	panel.set_anchors_preset(Control.PRESET_CENTER)
	panel.custom_minimum_size = Vector2(500, 300)
	panel.offset_left = -250
	panel.offset_right = 250
	panel.offset_top = -150
	panel.offset_bottom = 150
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(24, 32, 52, 245)
	sb.border_color = Color8(110, 170, 210)
	sb.set_border_width_all(2)
	sb.set_corner_radius_all(8)
	sb.content_margin_left = 12.0
	sb.content_margin_right = 12.0
	sb.content_margin_top = 8.0
	sb.content_margin_bottom = 8.0
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var vbox := VBoxContainer.new()
	vbox.add_theme_constant_override("separation", 8)
	panel.add_child(vbox)

	var header := HBoxContainer.new()
	vbox.add_child(header)
	var title := Label.new()
	title.text = "TÚI NHẪN CẤT GIỮ"
	title.add_theme_font_size_override("font_size", 15)
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(title)
	var close := Button.new()
	close.text = "✕"
	close.custom_minimum_size = Vector2(48, 44)
	close.pressed.connect(func(): queue_free())
	header.add_child(close)

	var grid := GridContainer.new()
	grid.columns = 4
	grid.add_theme_constant_override("h_separation", 8)
	grid.add_theme_constant_override("v_separation", 8)
	vbox.add_child(grid)

	var c: CharacterData = GameState.active
	if c:
		for e in c.inventory:
			grid.add_child(_make_cell(str(e.id), int(e.count)))
	for i in maxf(0.0, 12.0 - float(grid.get_child_count())):
		grid.add_child(_empty_cell())

	_detail = Label.new()
	_detail.text = "Chạm ô để xem chi tiết."
	_detail.add_theme_font_size_override("font_size", 11)
	vbox.add_child(_detail)

func _make_cell(id: String, n: int) -> Button:
	var row := ContentDB.item(id)
	var b := Button.new()
	b.text = "%s ×%d" % [str(row.get("name", id)), n]
	b.custom_minimum_size = Vector2(108, 56)
	b.add_theme_font_size_override("font_size", 10)
	var type := str(row.get("type", ""))
	b.pressed.connect(func():
		_detail.text = "%s · loại: %s · đẳng cấp: %s · giá: %s linh thạch" % [
			str(row.get("name", id)), type, str(row.get("rank", "—")),
			str(row.get("price", {}).get("value", "—"))])
	return b

func _empty_cell() -> Control:
	var r := ColorRect.new()
	r.color = Color(1, 1, 1, 0.05)
	r.custom_minimum_size = Vector2(108, 56)
	return r
