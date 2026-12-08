extends Control
## ShopPopup — tiệm buôn: MUA vật phẩm (giá theo content/items.json) và BÁN
## chiến lợi phẩm (½ giá). Tiền tệ: Linh Thạch Hạ Phẩm. 2 cột, không .tscn.

class_name ShopPopup

const GEM := "linh_thach_ha"

var _gem_label: Label = null
var _buy_list: VBoxContainer = null
var _sell_list: VBoxContainer = null

func _ready() -> void:
	set_anchors_preset(Control.PRESET_FULL_RECT)
	var dim := ColorRect.new()
	dim.color = Color(0, 0, 0, 0.6)
	dim.size = Vector2(1280, 720)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.custom_minimum_size = Vector2(614, 330)
	panel.position = Vector2(13, 16)
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(28, 32, 26, 246)
	sb.border_color = Color8(150, 200, 130)
	sb.set_border_width_all(1)
	sb.set_corner_radius_all(6)
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var v := VBoxContainer.new()
	v.add_theme_constant_override("separation", 6)
	panel.add_child(v)

	var top := HBoxContainer.new()
	top.add_theme_constant_override("separation", 12)
	v.add_child(top)
	var title := Label.new()
	title.text = "🛒 TIỆM LÀNG VÂN KHÊ"
	title.add_theme_font_size_override("font_size", 14)
	title.add_theme_color_override("font_color", Color8(190, 230, 160))
	top.add_child(title)
	_gem_label = Label.new()
	_gem_label.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_gem_label.horizontal_alignment = HORIZONTAL_ALIGNMENT_RIGHT
	_gem_label.add_theme_font_size_override("font_size", 12)
	top.add_child(_gem_label)

	var cols := HBoxContainer.new()
	cols.add_theme_constant_override("separation", 16)
	v.add_child(cols)

	var buy_col := VBoxContainer.new()
	buy_col.custom_minimum_size = Vector2(290, 240)
	buy_col.add_theme_constant_override("separation", 4)
	cols.add_child(buy_col)
	var lb := Label.new()
	lb.text = "— MUA —"
	lb.add_theme_color_override("font_color", Color8(190, 230, 160))
	buy_col.add_child(lb)
	var bs := ScrollContainer.new()
	bs.size_flags_vertical = Control.SIZE_EXPAND_FILL
	buy_col.add_child(bs)
	_buy_list = VBoxContainer.new()
	_buy_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_buy_list.add_theme_constant_override("separation", 4)
	bs.add_child(_buy_list)

	var sell_col := VBoxContainer.new()
	sell_col.custom_minimum_size = Vector2(290, 240)
	sell_col.add_theme_constant_override("separation", 4)
	cols.add_child(sell_col)
	var ls := Label.new()
	ls.text = "— BÁN (½ giá) —"
	ls.add_theme_color_override("font_color", Color8(230, 200, 140))
	sell_col.add_child(ls)
	var ss := ScrollContainer.new()
	ss.size_flags_vertical = Control.SIZE_EXPAND_FILL
	sell_col.add_child(ss)
	_sell_list = VBoxContainer.new()
	_sell_list.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_sell_list.add_theme_constant_override("separation", 4)
	ss.add_child(_sell_list)

	var close := Button.new()
	close.text = "✕ Đóng tiệm"
	close.custom_minimum_size = Vector2(160, 42)
	close.pressed.connect(queue_free)
	v.add_child(close)

	_refresh()

func _price_of(id: String) -> int:
	return int(ContentDB.item(id).get("price", {}).get("value", 0))

func _refresh() -> void:
	for c in _buy_list.get_children():
		c.queue_free()
	for c in _sell_list.get_children():
		c.queue_free()
	var gems := GameState.count_item(GEM)
	_gem_label.text = "Linh Thạch Hạ: %d 💎" % gems

	for id in ContentDB.items:
		var sid := str(id)
		if sid == GEM:
			continue
		var p := _price_of(sid)
		if p <= 0:
			continue
		var item := ContentDB.item(sid)
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 6)
		var name_l := Label.new()
		name_l.text = "%s (%s)" % [str(item.get("name", sid)), str(item.get("rank", ""))]
		name_l.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		name_l.add_theme_font_size_override("font_size", 10)
		row.add_child(name_l)
		var buy := Button.new()
		buy.text = "%d 💎" % p
		buy.custom_minimum_size = Vector2(74, 34)
		buy.disabled = gems < p
		buy.pressed.connect(_on_buy.bind(sid, p))
		row.add_child(buy)
		_buy_list.add_child(row)

	var inv: Dictionary = GameState.active.inventory if GameState.active else {}
	for id in inv:
		var sid := str(id)
		if sid == GEM or int(inv[id]) <= 0:
			continue
		var p := _price_of(sid)
		if p <= 0:
			continue
		var sell_p: int = maxi(1, p / 2)
		var item := ContentDB.item(sid)
		var row := HBoxContainer.new()
		row.add_theme_constant_override("separation", 6)
		var name_l := Label.new()
		name_l.text = "%s ×%d" % [str(item.get("name", sid)), int(inv[id])]
		name_l.size_flags_horizontal = Control.SIZE_EXPAND_FILL
		name_l.add_theme_font_size_override("font_size", 10)
		row.add_child(name_l)
		var sell := Button.new()
		sell.text = "+%d 💎" % sell_p
		sell.custom_minimum_size = Vector2(74, 34)
		sell.pressed.connect(_on_sell.bind(sid, sell_p))
		row.add_child(sell)
		_sell_list.add_child(row)

func _on_buy(id: String, price: int) -> void:
	if GameState.count_item(GEM) < price:
		return
	GameState.add_item(GEM, -price)
	GameState.add_item(id, 1)
	Sfx.play("craft")
	_refresh()

func _on_sell(id: String, price: int) -> void:
	if GameState.count_item(id) <= 0:
		return
	GameState.add_item(id, -1)
	GameState.add_item(GEM, price)
	Sfx.play("pickup")
	_refresh()
