extends Control
## InventoryPopup — popup túi đồ đầy đủ (4 cột), bấm ô xem chi tiết & Dùng vật phẩm.
## Grid container + Label, không .tscn (design/02 §3.3).

class_name InventoryPopup

var _grid: GridContainer = null
var _detail_label: Label = null
var _use_btn: Button = null
var _selected := ""

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.size = Vector2(1280, 720)          # logical scale (viewport 640x360 × content_scale_factor 2)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(500, 300)
	panel.position = Vector2(70, 40)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(26, 22, 38, 240)
	sb.border_color = Color8(201, 162, 39)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(6)
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var vbox := VBoxContainer.new()
	vbox.add_theme_constant_override("separation", 8)
	panel.add_child(vbox)

	var title := Label.new()
	title.text = "TÚI ĐỒ"
	title.add_theme_font_size_override("font_size", 15)
	title.add_theme_color_override("font_color", Color8(230, 196, 120))
	vbox.add_child(title)

	_grid = GridContainer.new()
	_grid.columns = 4
	_grid.add_theme_constant_override("h_separation", 6)
	_grid.add_theme_constant_override("v_separation", 6)
	vbox.add_child(_grid)

	_detail_label = Label.new()
	_detail_label.custom_minimum_size = Vector2(480, 44)
	_detail_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_detail_label.add_theme_font_size_override("font_size", 11)
	_detail_label.text = "Chọn một ô để xem chi tiết."
	vbox.add_child(_detail_label)

	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 10)
	vbox.add_child(row)
	_use_btn = Button.new()
	_use_btn.text = "Dùng ▸"
	_use_btn.custom_minimum_size = Vector2(120, 44)
	_use_btn.disabled = true
	_use_btn.pressed.connect(_on_use_pressed)
	row.add_child(_use_btn)
	var close := Button.new()
	close.text = "✕ Đóng"
	close.custom_minimum_size = Vector2(120, 44)
	close.pressed.connect(queue_free)
	row.add_child(close)

	_rebuild_grid()

func _rebuild_grid() -> void:
	for c in _grid.get_children():
		c.queue_free()
	var inv: Dictionary = GameState.active.inventory if GameState.active else {}
	if inv.is_empty():
		var empty := Label.new()
		empty.text = "(trống)"
		_grid.add_child(empty)
		return
	for id in inv.keys():
		var n: int = inv[id]
		if n <= 0:
			continue
		var b := Button.new()
		b.custom_minimum_size = Vector2(112, 52)
		var item := ContentDB.item(str(id))
		b.text = "%s\n×%d" % [str(item.get("name", id)), n]
		b.add_theme_font_size_override("font_size", 10)
		b.pressed.connect(_on_cell_pressed.bind(str(id), b))
		_grid.add_child(b)

func _on_cell_pressed(id: String, _btn: Button) -> void:
	_selected = id
	var item := ContentDB.item(id)
	var inv: Dictionary = GameState.active.inventory if GameState.active else {}
	_detail_label.text = "%s — %s · %s\n%s\nSở hữu: %d" % [
		str(item.get("name", id)), str(item.get("type", "")),
		str(item.get("rank", "phàm")), str(item.get("desc", "")), int(inv.get(id, 0))]
	_use_btn.disabled = int(inv.get(id, 0)) <= 0

func _on_use_pressed() -> void:
	if _selected == "" or GameState.use_item(_selected) == false:
		return
	Sfx.play("craft")
	_rebuild_grid()
	_on_cell_pressed(_selected, null)
	_detail_label.text = "✅ Đã dùng.\n" + _detail_label.text
