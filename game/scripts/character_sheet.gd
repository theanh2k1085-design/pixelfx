extends Control
## CharacterSheet — bản thông tin nhân vật 3 tab (design/02 §3): Cơ bản / Tu luyện / Trang bị.
## UI chỉ BIND dữ liệu từ CharacterData, không tự tính toán.

class_name CharacterSheet

var character: CharacterData = null

var _rows := {}        # "tab/khoá" -> Label (giá trị)
var _bars := {}        # "tab/khoá" -> ProgressBar

func _ready() -> void:
	visible = false
	set_anchors_preset(Control.PRESET_FULL_RECT)
	mouse_filter = Control.MOUSE_FILTER_STOP      # chặn input thế giới khi mở

	var dim := ColorRect.new()
	dim.color = Color(0.04, 0.05, 0.09, 0.78)
	dim.set_anchors_preset(Control.PRESET_FULL_RECT)
	dim.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(dim)

	var panel := PanelContainer.new()
	panel.set_anchors_preset(Control.PRESET_CENTER)
	panel.custom_minimum_size = Vector2(580, 330)
	panel.offset_left = -290
	panel.offset_right = 290
	panel.offset_top = -165
	panel.offset_bottom = 165
	var sb := StyleBoxFlat.new()
	sb.bg_color = Color8(24, 32, 52, 245)
	sb.border_color = Color8(110, 170, 210)
	sb.set_border_width_all(2)
	sb.set_corner_radius_all(8)
	sb.content_margin_left = 14.0
	sb.content_margin_right = 14.0
	sb.content_margin_top = 10.0
	sb.content_margin_bottom = 10.0
	panel.add_theme_stylebox_override("panel", sb)
	add_child(panel)

	var vbox := VBoxContainer.new()
	vbox.add_theme_constant_override("separation", 8)
	panel.add_child(vbox)

	var header := HBoxContainer.new()
	vbox.add_child(header)
	var title := Label.new()
	title.text = "THÔNG TIN NHÂN VẬT"
	title.add_theme_font_size_override("font_size", 15)
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	header.add_child(title)
	var swap := Button.new()
	swap.text = "Đổi vai ⇄"
	swap.custom_minimum_size = Vector2(96, 44)
	swap.pressed.connect(func():
		GameState.switch_active()
		character = GameState.active
		bind(character))
	header.add_child(swap)
	var close := Button.new()
	close.text = "✕"
	close.custom_minimum_size = Vector2(48, 44)
	close.pressed.connect(func(): toggle())
	header.add_child(close)

	var tabs := TabContainer.new()
	tabs.custom_minimum_size = Vector2(550, 260)
	vbox.add_child(tabs)

	tabs.add_child(_build_tab_ban())
	tabs.add_child(_build_tab_tu_luyen())
	tabs.add_child(_build_tab_trang_bi())

func _make_row(parent: Control, tab: String, key: String, label: String) -> HBoxContainer:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	parent.add_child(row)
	var l := Label.new()
	l.text = label
	l.custom_minimum_size = Vector2(180, 0)
	l.add_theme_font_size_override("font_size", 12)
	row.add_child(l)
	var v := Label.new()
	v.text = "—"
	v.add_theme_font_size_override("font_size", 12)
	v.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(v)
	_rows[tab + "/" + key] = v
	return row

func _make_bar(parent: Control, tab: String, key: String, label: String) -> void:
	var row := HBoxContainer.new()
	row.add_theme_constant_override("separation", 8)
	parent.add_child(row)
	var l := Label.new()
	l.text = label
	l.custom_minimum_size = Vector2(180, 0)
	l.add_theme_font_size_override("font_size", 12)
	row.add_child(l)
	var bar := ProgressBar.new()
	bar.custom_minimum_size = Vector2(240, 22)
	bar.show_percentage = true
	bar.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	row.add_child(bar)
	_bars[tab + "/" + key] = bar

func _build_tab_ban() -> Control:
	var page := VBoxContainer.new()
	page.name = "Cơ bản"
	_make_row(page, "ban", "ten", "Tên / Đạo hiệu")
	_make_row(page, "ban", "gioi", "Giới tính · Xuất thân")
	_make_row(page, "ban", "canh", "Cảnh giới")
	_make_bar(page, "ban", "tuvi", "Tu vi")
	_make_row(page, "ban", "tho", "Thọ nguyên")
	_make_row(page, "ban", "cancơ", "Căn cơ / Linh căn")
	_make_row(page, "ban", "mon", "Tông môn")
	return page

func _build_tab_tu_luyen() -> Control:
	var page := VBoxContainer.new()
	page.name = "Tu luyện"
	_make_row(page, "tl", "congphap", "Công pháp đang tu")
	_make_row(page, "tl", "congphap_he", "Hệ công pháp")
	_make_bar(page, "tl", "linhluc", "Linh lực")
	_make_bar(page, "tl", "khihuyet", "Khí huyết")
	_make_row(page, "tl", "thanthuc", "Thần thức")
	_make_row(page, "tl", "thephach", "Thể phách")
	_make_row(page, "tl", "ngukiem", "Tốc độ ngự kiếm")
	return page

func _build_tab_trang_bi() -> Control:
	var page := VBoxContainer.new()
	page.name = "Trang bị"
	_make_row(page, "tb", "bmt", "Bản mệnh pháp bảo")
	_make_row(page, "tb", "dangdung", "Pháp bảo đang dùng")
	_make_row(page, "tb", "tui", "Đan dược / Linh thạch")
	var open_bag := Button.new()
	open_bag.text = "Mở túi đồ đầy đủ ▸"
	open_bag.custom_minimum_size = Vector2(200, 44)
	open_bag.pressed.connect(func():
		var pop := InventoryPopup.new()
		get_parent().add_child(pop))
	page.add_child(open_bag)
	var open_tech := Button.new()
	open_tech.text = "Tu luyện công pháp ▸"
	open_tech.custom_minimum_size = Vector2(200, 44)
	open_tech.pressed.connect(func():
		var pop := TechniquePopup.new()
		get_parent().add_child(pop))
	page.add_child(open_tech)
	_make_row(page, "tb", "danhvong", "Danh vọng")
	_make_row(page, "tb", "thienac", "Thiện – Ác")
	_make_row(page, "tb", "nhanqua", "Nhân quả")
	return page

func toggle() -> void:
	visible = not visible
	if visible:
		character = GameState.active
		bind(character)

func bind(c: CharacterData) -> void:
	if c == null:
		return
	character = c
	_set_field("ban", "ten", "%s · \"%s\"" % [c.display_name, c.dao_hieu])
	_set_field("ban", "gioi", "%s · %s" % ["Nam" if c.gender == "nam" else "Nữ", str(c.faction).replace("tan_tu", "Tán tu")])
	_set_field("ban", "canh", c.realm_label())
	_bar("ban", "tuvi", c.tu_vi_percent())
	_set_field("ban", "tho", "%s năm" % c.tho_nguyen_label())
	_set_field("ban", "cancơ", c.linh_can_label())
	_set_field("ban", "mon", "Vân Kiếm Tông · Nội môn")

	var lm := float(c.stats.get("linh_luc_max", 100))
	_bar("tl", "linhluc", float(c.stats.get("linh_luc", 0)) / lm * 100.0)
	_set_field("tl", "linhluc", "")   # phần trăm do ProgressBar hiển thị
	var kh := float(c.stats.get("khi_huyet_max", 100))
	_bar("tl", "khihuyet", float(c.stats.get("khi_huyet", 0)) / kh * 100.0)
	_set_field("tl", "congphap", c.technique_label())
	_set_field("tl", "congphap_he", c.technique_element_label())
	_set_field("tl", "thanthuc", str(c.stats.get("than_thuc", 0)))
	_set_field("tl", "thephach", str(c.stats.get("the_phach", 0)))
	_set_field("tl", "ngukiem", "%.1f" % float(c.stats.get("toc_do_ngu_kiem", 1.0)))

	_set_field("tb", "bmt", c.first_phap_bao_label())
	_set_field("tb", "dangdung", "Hộ Tâm Kính · Phù Tốc")
	var dan := 0
	var thach := 0
	for e in c.inventory:
		var row := ContentDB.item(str(e.id))
		if str(row.get("type", "")) == "dan_duoc":
			dan += int(e.count)
		elif str(row.get("type", "")) == "linh_thach":
			thach += int(e.count)
	_set_field("tb", "tui", "Đan dược ×%d · Linh thạch ×%d" % [dan, thach])
	_set_field("tb", "danhvong", "+%d" % int(GameState.flags.get("danh_vong", 320)))
	_set_field("tb", "thienac", "Chính đạo")
	_set_field("tb", "nhanqua", "Nhẹ")

func _set_field(tab: String, key: String, value: String) -> void:
	var l = _rows.get(tab + "/" + key)
	if l and value != "":
		l.text = value

func _bar(tab: String, key: String, percent: float) -> void:
	var b = _bars.get(tab + "/" + key)
	if b:
		b.max_value = 100.0
		b.value = percent
